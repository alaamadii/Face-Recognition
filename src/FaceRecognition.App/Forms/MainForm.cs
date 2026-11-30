using System.Threading.Channels;
using System.Diagnostics;
using FaceRecognition.App.Lifecycle;
using FaceRecognition.App.Presentation;
using FaceRecognition.Core.Interfaces;
using FaceRecognition.Core.Models;
using FaceRecognition.Core.States;
using FaceRecognition.Core.Validation;
using FaceRecognition.Infrastructure.Camera;
using FaceRecognition.Infrastructure.Dataset;
using FaceRecognition.Infrastructure.Detection;
using FaceRecognition.Infrastructure.Imaging;
using FaceRecognition.Infrastructure.Recognition;

namespace FaceRecognition.App.Forms;

/// <summary>Main application interface and presentation-state owner.</summary>
public partial class MainForm : Form
{
    private const int DefaultCameraIndex = 0;
    private const string CascadeFileName = "haarcascade_frontalface_default.xml";

    private readonly ICameraService cameraService;
    private readonly ImageService imageService;
    private readonly IFaceDetectionService faceDetectionService;
    private readonly DatasetStore datasetStore;
    private readonly EnrollmentService enrollmentService;
    private readonly LbphTrainingService trainingService;
    private readonly LbphRecognitionService recognitionService;
    private readonly CancellationTokenSource formLifetimeCancellation = new();
    private readonly ActiveOperationRegistry activeOperations = new();
    private readonly LatestOperationTracker sourceOperations = new();
    private readonly object cameraPipelineLock = new();
    private ApplicationState applicationState = ApplicationState.Idle;
    private Channel<PreviewFrame>? cameraFrameChannel;
    private CancellationTokenSource? cameraDetectionCancellation;
    private Task? cameraDetectionTask;
    private volatile bool modelAvailable;
    private bool shutdownInProgress;
    private bool shutdownComplete;

    public MainForm()
        : this(CreateComposition())
    {
    }

    private MainForm(AppComposition composition)
        : this(
            composition.CameraService,
            composition.ImageService,
            composition.FaceDetectionService,
            composition.DatasetStore,
            composition.EnrollmentService,
            composition.TrainingService,
            composition.RecognitionService)
    {
    }

    internal MainForm(
        ICameraService cameraService,
        ImageService imageService,
        IFaceDetectionService faceDetectionService,
        DatasetStore datasetStore,
        EnrollmentService enrollmentService,
        LbphTrainingService trainingService,
        LbphRecognitionService recognitionService)
    {
        this.cameraService = cameraService ?? throw new ArgumentNullException(nameof(cameraService));
        this.imageService = imageService ?? throw new ArgumentNullException(nameof(imageService));
        this.faceDetectionService = faceDetectionService ?? throw new ArgumentNullException(nameof(faceDetectionService));
        this.datasetStore = datasetStore ?? throw new ArgumentNullException(nameof(datasetStore));
        this.enrollmentService = enrollmentService ?? throw new ArgumentNullException(nameof(enrollmentService));
        this.trainingService = trainingService ?? throw new ArgumentNullException(nameof(trainingService));
        this.recognitionService = recognitionService ?? throw new ArgumentNullException(nameof(recognitionService));

        InitializeComponent();
        InitializeDatasetPage();
        cameraService.FrameReady += CameraService_FrameReady;
        cameraService.Faulted += CameraService_Faulted;
        ShowSection(ApplicationSection.Recognition);
        ResetRecognitionDisplay();
        ApplyApplicationState(applicationState);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using ActiveOperationRegistry.OperationLease? operation = activeOperations.TryBegin("dataset-refresh");
        if (operation is null)
        {
            return;
        }

        await RefreshDatasetViewAsync();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (shutdownComplete)
        {
            base.OnFormClosing(e);
            return;
        }

        e.Cancel = true;
        if (!shutdownInProgress)
        {
            shutdownInProgress = true;
            Enabled = false;
            _ = CompleteShutdownAsync();
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ReplacePreviewImage(null);
        base.OnFormClosed(e);
    }

    private void RecognitionNavigationButton_Click(object? sender, EventArgs e) =>
        ShowSection(ApplicationSection.Recognition);

    private async void DatasetNavigationButton_Click(object? sender, EventArgs e)
    {
        ShowSection(ApplicationSection.Dataset);
        using ActiveOperationRegistry.OperationLease? operation = activeOperations.TryBegin("dataset-refresh");
        if (operation is null)
        {
            return;
        }

        await RefreshDatasetViewAsync();
    }

    private void SettingsNavigationButton_Click(object? sender, EventArgs e) =>
        ShowSection(ApplicationSection.Settings);

    private async void StartCameraButton_Click(object? sender, EventArgs e)
    {
        if (applicationState.Mode is not (ApplicationMode.Idle or ApplicationMode.ImageLoaded))
        {
            return;
        }

        using ActiveOperationRegistry.OperationLease? operation = activeOperations.TryBegin("camera-start");
        if (operation is null)
        {
            return;
        }

        ApplicationMode previousMode = applicationState.Mode;
        long sourceTicket = sourceOperations.Begin();
        ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.CameraStarting));
        SetFeedback("Kamera başlatılıyor. Cihaz erişimi bekleniyor.", FeedbackTone.Information);
        StartCameraDetectionPipeline(sourceTicket);

        try
        {
            await cameraService.StartAsync(DefaultCameraIndex, formLifetimeCancellation.Token);
            if (shutdownInProgress || !sourceOperations.IsCurrent(sourceTicket))
            {
                await cameraService.StopAsync();
                await StopCameraDetectionPipelineAsync();
                return;
            }

            if (applicationState.Mode is not ApplicationMode.CameraStarting)
            {
                await cameraService.StopAsync();
                await StopCameraDetectionPipelineAsync();
                return;
            }

            if (previousMode is ApplicationMode.ImageLoaded)
            {
                ReplacePreviewImage(null);
                ResetRecognitionDisplay();
            }

            ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.CameraActive));
            SetFeedback(
                "Kamera aktif. Yeşil çerçeveler deneysel yüz algılama bölgeleridir.",
                FeedbackTone.Success);
        }
        catch (OperationCanceledException) when (shutdownInProgress)
        {
            // Application shutdown owns the final state.
        }
        catch (CameraException exception)
        {
            RecordDiagnostic(exception);
            await StopCameraDetectionPipelineAsync();
            if (shutdownInProgress || !sourceOperations.IsCurrent(sourceTicket))
            {
                return;
            }

            EnterFaultedState(GetCameraErrorMessage(exception));
        }
        catch (Exception exception)
        {
            RecordDiagnostic(exception);
            await StopCameraDetectionPipelineAsync();
            if (shutdownInProgress || !sourceOperations.IsCurrent(sourceTicket))
            {
                return;
            }

            EnterFaultedState($"Kamera başlatılamadı: {exception.Message}");
        }
    }

    private async void StopCameraButton_Click(object? sender, EventArgs e)
    {
        using ActiveOperationRegistry.OperationLease? operation = activeOperations.TryBegin("camera-stop");
        if (operation is null)
        {
            return;
        }

        try
        {
            await StopCameraAsync(showFeedback: true);
        }
        catch (Exception exception)
        {
            RecordDiagnostic(exception);
            EnterFaultedState($"Kamera durdurulamadı: {exception.Message}");
        }
    }

    private async void SelectImageButton_Click(object? sender, EventArgs e)
    {
        using ActiveOperationRegistry.OperationLease? operation = activeOperations.TryBegin("image-load");
        if (operation is null)
        {
            return;
        }

        using var dialog = new OpenFileDialog
        {
            AddExtension = true,
            CheckFileExists = true,
            CheckPathExists = true,
            Filter = "Desteklenen görüntüler|*.jpg;*.jpeg;*.png;*.bmp|JPEG|*.jpg;*.jpeg|PNG|*.png|Bitmap|*.bmp",
            Multiselect = false,
            RestoreDirectory = true,
            Title = "Yerel görüntü seç",
        };

        if (dialog.ShowDialog(this) is not DialogResult.OK)
        {
            return;
        }

        long sourceTicket = sourceOperations.Begin();
        ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.ImageLoading));
        SetFeedback("Görüntü yükleniyor ve yerel olarak yüz bölgeleri aranıyor.", FeedbackTone.Information);

        try
        {
            CancellationToken cancellationToken = formLifetimeCancellation.Token;
            PreviewFrame frame = await imageService.LoadAsync(dialog.FileName, cancellationToken);
            FaceDetectionResult detection = await faceDetectionService.DetectAsync(frame, cancellationToken);
            ProcessedFrame processed = await AnalyzeFrameAsync(detection, cancellationToken);

            if (shutdownInProgress || !sourceOperations.IsCurrent(sourceTicket))
            {
                processed.Bitmap.Dispose();
                return;
            }

            ApplyProcessedFrame(processed);
            ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.ImageLoaded));
            if (processed.RecognitionError is null)
            {
                SetFeedback(
                    CreateDetectionFeedback(detection.Regions.Count, frame.Width, frame.Height),
                    FeedbackTone.Success);
            }
        }
        catch (OperationCanceledException) when (shutdownInProgress)
        {
            // Application shutdown owns the final state.
        }
        catch (ImageLoadException exception)
        {
            RecordDiagnostic(exception);
            EnterFaultedState(GetImageErrorMessage(exception));
        }
        catch (FaceDetectionException exception)
        {
            RecordDiagnostic(exception);
            EnterFaultedState(GetFaceDetectionErrorMessage(exception));
        }
        catch (Exception exception)
        {
            RecordDiagnostic(exception);
            EnterFaultedState($"Görüntü işlenemedi: {exception.Message}");
        }
    }

    private void ClearPreviewButton_Click(object? sender, EventArgs e)
    {
        sourceOperations.Invalidate();
        ReplacePreviewImage(null);
        ResetRecognitionDisplay();

        if (applicationState.Mode is not ApplicationMode.Idle)
        {
            applicationState = applicationState.TransitionTo(ApplicationMode.Idle);
        }

        ApplyApplicationState(applicationState);
        SetFeedback("Önizleme ve geçici algılama sonuçları temizlendi.", FeedbackTone.Success);
    }

    private void CameraService_FrameReady(object? sender, CameraFrameEventArgs e)
    {
        ChannelWriter<PreviewFrame>? writer;

        lock (cameraPipelineLock)
        {
            if (shutdownInProgress ||
                applicationState.Mode is not (ApplicationMode.CameraStarting or ApplicationMode.CameraActive))
            {
                return;
            }

            writer = cameraFrameChannel?.Writer;
        }

        writer?.TryWrite(e.Frame);
    }

    private void CameraService_Faulted(object? sender, CameraFaultedEventArgs e)
    {
        if (shutdownInProgress || IsDisposed)
        {
            return;
        }

        try
        {
            BeginInvoke(() => _ = HandleCameraFaultAsync(e.Exception));
        }
        catch (InvalidOperationException)
        {
            // The window is already closing and will dispose the service.
        }
    }

    private void StartCameraDetectionPipeline(long sourceTicket)
    {
        lock (cameraPipelineLock)
        {
            if (cameraDetectionTask is not null)
            {
                throw new InvalidOperationException("A camera detection pipeline is already active.");
            }

            Channel<PreviewFrame> channel = Channel.CreateBounded<PreviewFrame>(new BoundedChannelOptions(1)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false,
            });
            CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(
                formLifetimeCancellation.Token);
            cameraFrameChannel = channel;
            cameraDetectionCancellation = cancellation;
            cameraDetectionTask = Task.Run(
                () => ProcessCameraFramesAsync(channel.Reader, sourceTicket, cancellation.Token),
                CancellationToken.None);
        }
    }

    private async Task ProcessCameraFramesAsync(
        ChannelReader<PreviewFrame> reader,
        long sourceTicket,
        CancellationToken cancellationToken)
    {
        try
        {
            await foreach (PreviewFrame frame in reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                FaceDetectionResult detection = await faceDetectionService
                    .DetectAsync(frame, cancellationToken)
                    .ConfigureAwait(false);
                ProcessedFrame processed = await AnalyzeFrameAsync(detection, cancellationToken).ConfigureAwait(false);
                await ApplyCameraDetectionAsync(processed, sourceTicket, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Expected when capture stops or the form closes.
        }
        catch (FaceDetectionException exception)
        {
            PostFaceDetectionFault(exception);
        }
        catch (Exception exception)
        {
            PostFaceDetectionFault(new FaceDetectionException(
                FaceDetectionFailureKind.ProcessingFailed,
                "The camera frame could not be processed.",
                exception));
        }
    }

    private Task ApplyCameraDetectionAsync(
        ProcessedFrame processed,
        long sourceTicket,
        CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            BeginInvoke(() =>
            {
                try
                {
                    if (cancellationToken.IsCancellationRequested ||
                        shutdownInProgress ||
                        !sourceOperations.IsCurrent(sourceTicket) ||
                        applicationState.Mode is not (ApplicationMode.CameraStarting or ApplicationMode.CameraActive))
                    {
                        processed.Bitmap.Dispose();
                    }
                    else
                    {
                        ApplyProcessedFrame(processed);
                    }

                    completion.TrySetResult();
                }
                catch (Exception exception)
                {
                    processed.Bitmap.Dispose();
                    completion.TrySetException(exception);
                }
            });
        }
        catch (InvalidOperationException exception)
        {
            processed.Bitmap.Dispose();
            completion.TrySetException(exception);
        }

        return completion.Task;
    }

    private void PostFaceDetectionFault(FaceDetectionException exception)
    {
        if (shutdownInProgress || IsDisposed)
        {
            return;
        }

        try
        {
            BeginInvoke(() => _ = HandleFaceDetectionFaultAsync(exception));
        }
        catch (InvalidOperationException)
        {
            // The window is already closing and will dispose the pipeline.
        }
    }

    private async Task HandleFaceDetectionFaultAsync(FaceDetectionException exception)
    {
        RecordDiagnostic(exception);
        using ActiveOperationRegistry.OperationLease? operation = activeOperations.TryBegin("camera-fault");
        if (operation is null)
        {
            return;
        }

        await cameraService.StopAsync();
        await StopCameraDetectionPipelineAsync();
        ReplacePreviewImage(null);
        ResetRecognitionDisplay();

        if (applicationState.Mode is ApplicationMode.CameraStarting or ApplicationMode.CameraActive)
        {
            EnterFaultedState(GetFaceDetectionErrorMessage(exception));
        }
    }

    private async Task HandleCameraFaultAsync(CameraException exception)
    {
        RecordDiagnostic(exception);
        using ActiveOperationRegistry.OperationLease? operation = activeOperations.TryBegin("camera-fault");
        if (operation is null)
        {
            return;
        }

        await cameraService.StopAsync();
        await StopCameraDetectionPipelineAsync();
        ReplacePreviewImage(null);
        ResetRecognitionDisplay();

        if (applicationState.Mode is ApplicationMode.CameraStarting or ApplicationMode.CameraActive)
        {
            EnterFaultedState(GetCameraErrorMessage(exception));
        }
    }

    private async Task StopCameraAsync(bool showFeedback)
    {
        sourceOperations.Invalidate();
        try
        {
            await cameraService.StopAsync();
        }
        finally
        {
            await StopCameraDetectionPipelineAsync();
        }

        ReplacePreviewImage(null);
        ResetRecognitionDisplay();

        if (applicationState.Mode is ApplicationMode.CameraStarting or ApplicationMode.CameraActive)
        {
            ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.Idle));
        }

        if (showFeedback)
        {
            SetFeedback("Kamera durduruldu; görüntü ve algılama kaynakları serbest bırakıldı.", FeedbackTone.Success);
        }
    }

    private async Task StopCameraDetectionPipelineAsync()
    {
        Channel<PreviewFrame>? channel;
        CancellationTokenSource? cancellation;
        Task? processingTask;

        lock (cameraPipelineLock)
        {
            channel = cameraFrameChannel;
            cancellation = cameraDetectionCancellation;
            processingTask = cameraDetectionTask;
            cameraFrameChannel = null;
            cameraDetectionCancellation = null;
            cameraDetectionTask = null;
        }

        if (processingTask is null)
        {
            return;
        }

        channel?.Writer.TryComplete();
        cancellation?.Cancel();

        try
        {
            await processingTask;
        }
        catch (OperationCanceledException) when (cancellation?.IsCancellationRequested is true)
        {
            // Expected cooperative shutdown.
        }
        finally
        {
            cancellation?.Dispose();
        }
    }

    private async Task CompleteShutdownAsync()
    {
        try
        {
            sourceOperations.Invalidate();
            formLifetimeCancellation.Cancel();
            await activeOperations.StopAcceptingAndWaitAsync();

            try
            {
                await StopCameraAsync(showFeedback: false);
            }
            finally
            {
                cameraService.FrameReady -= CameraService_FrameReady;
                cameraService.Faulted -= CameraService_Faulted;

                try
                {
                    await cameraService.DisposeAsync();
                }
                finally
                {
                    try
                    {
                        await recognitionService.DisposeAsync();
                    }
                    finally
                    {
                        try
                        {
                            await faceDetectionService.DisposeAsync();
                        }
                        finally
                        {
                            try
                            {
                                await datasetStore.DisposeAsync();
                            }
                            finally
                            {
                                formLifetimeCancellation.Dispose();
                                ReplacePreviewImage(null);
                                shutdownComplete = true;
                                if (!IsDisposed && IsHandleCreated)
                                {
                                    BeginInvoke(Close);
                                }
                            }
                        }
                    }
                }
            }
        }
        catch (Exception exception)
        {
            RecordDiagnostic(exception);
        }
    }

    private void EnterFaultedState(string message)
    {
        if (applicationState.Mode is ApplicationMode.Faulted)
        {
            SetFeedback(message, FeedbackTone.Error);
            return;
        }

        ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.Faulted, message));
    }

    private static void RecordDiagnostic(Exception exception) => Debug.WriteLine(exception);

    private void ApplyApplicationState(ApplicationState state)
    {
        applicationState = state;
        ApplicationCapabilities capabilities = ApplicationCapabilities.From(state);

        startCameraButton.Enabled = capabilities.CanStartCamera;
        stopCameraButton.Enabled = capabilities.CanStopCamera;
        selectImageButton.Enabled = capabilities.CanSelectImage;
        clearPreviewButton.Enabled = capabilities.CanClearPreview;

        cameraStatusCard.UpdateValue(state.Mode switch
        {
            ApplicationMode.CameraStarting => "Başlatılıyor",
            ApplicationMode.CameraActive => "Aktif",
            ApplicationMode.Faulted => "Hata",
            _ => "Durduruldu",
        });

        if (state.Mode is ApplicationMode.Faulted)
        {
            SetFeedback(state.Message ?? "Beklenmeyen bir uygulama hatası oluştu.", FeedbackTone.Error);
        }

        UpdateDatasetControls();
    }

    private void ShowSection(ApplicationSection section)
    {
        recognitionPanel.Visible = section is ApplicationSection.Recognition;
        datasetPanel.Visible = section is ApplicationSection.Dataset;
        settingsPanel.Visible = section is ApplicationSection.Settings;

        Panel selectedPanel = section switch
        {
            ApplicationSection.Recognition => recognitionPanel,
            ApplicationSection.Dataset => datasetPanel,
            ApplicationSection.Settings => settingsPanel,
            _ => throw new ArgumentOutOfRangeException(nameof(section), section, null),
        };
        selectedPanel.BringToFront();

        SetNavigationButtonState(recognitionNavigationButton, section is ApplicationSection.Recognition);
        SetNavigationButtonState(datasetNavigationButton, section is ApplicationSection.Dataset);
        SetNavigationButtonState(settingsNavigationButton, section is ApplicationSection.Settings);

        (pageEyebrowLabel.Text, pageTitleLabel.Text, pageSubtitleLabel.Text) = section switch
        {
            ApplicationSection.Recognition => (
                "YÜZ ALGILAMA VE TANIMA",
                "Tanıma",
                "Kamera veya yerel görüntü üzerinde deneysel, tamamen yerel yüz algılama."),
            ApplicationSection.Dataset => (
                "GÖNÜLLÜ YEREL ÖRNEKLER",
                "Veri Seti",
                "Açık onaylı örnekleri yönetin; LBPH modelini tamamen yerel olarak eğitin veya silin."),
            ApplicationSection.Settings => (
                "UYGULAMA BİLGİLERİ",
                "Ayarlar",
                "Kamera, Haar algılama, LBPH ve yerel depolama durumu uygulama içinde görünür tutulur."),
            _ => throw new ArgumentOutOfRangeException(nameof(section), section, null),
        };
    }

    private static void SetNavigationButtonState(Button button, bool isActive)
    {
        button.BackColor = isActive ? AppTheme.Accent : AppTheme.Sidebar;
        button.ForeColor = Color.White;
    }

    private void ResetRecognitionDisplay()
    {
        detectedFacesCard.UpdateValue("0");
        predictedLabelCard.UpdateValue("—");
        distanceCard.UpdateValue("—");
        modelStatusCard.UpdateValue(modelAvailable ? "Kullanılabilir" : "Kullanılamıyor");
        previewPlaceholderLabel.Visible = previewPictureBox.Image is null;
    }

    private void ReplacePreviewImage(Image? nextImage)
    {
        if (ReferenceEquals(previewPictureBox.Image, nextImage))
        {
            return;
        }

        Image? previousImage = previewPictureBox.Image;
        previewPictureBox.Image = nextImage;
        previewPlaceholderLabel.Visible = nextImage is null;
        previousImage?.Dispose();
    }

    private void SetFeedback(string message, FeedbackTone tone)
    {
        feedbackMessageLabel.Text = message;
        feedbackPanel.BackColor = tone switch
        {
            FeedbackTone.Information => AppTheme.InfoBackground,
            FeedbackTone.Success => AppTheme.SuccessBackground,
            FeedbackTone.Error => AppTheme.DangerBackground,
            _ => AppTheme.InfoBackground,
        };
        feedbackMessageLabel.ForeColor = tone switch
        {
            FeedbackTone.Information => AppTheme.Info,
            FeedbackTone.Success => AppTheme.Success,
            FeedbackTone.Error => AppTheme.Danger,
            _ => AppTheme.Info,
        };
    }

    private static string CreateDetectionFeedback(int faceCount, int width, int height) => faceCount switch
    {
        0 => $"Görüntü yüklendi ({width} × {height}); yüz bölgesi bulunamadı.",
        1 => $"Görüntü yüklendi ({width} × {height}); 1 deneysel yüz bölgesi işaretlendi.",
        _ => $"Görüntü yüklendi ({width} × {height}); {faceCount} deneysel yüz bölgesi işaretlendi.",
    };

    private static string GetCascadePath() => Path.Combine(
        AppContext.BaseDirectory,
        "assets",
        "models",
        CascadeFileName);

    private static AppComposition CreateComposition()
    {
        var cameraService = new CameraService();
        var imageService = new ImageService();
        var faceDetectionService = new FaceDetectionService(GetCascadePath());
        var datasetStore = new DatasetStore(Path.Combine(Directory.GetCurrentDirectory(), "local-data"));
        var enrollmentService = new EnrollmentService(faceDetectionService);
        var trainingService = new LbphTrainingService(datasetStore);
        var recognitionService = new LbphRecognitionService(datasetStore);
        return new AppComposition(
            cameraService,
            imageService,
            faceDetectionService,
            datasetStore,
            enrollmentService,
            trainingService,
            recognitionService);
    }

    private static string GetCameraErrorMessage(CameraException exception) => exception.Kind switch
    {
        CameraFailureKind.InvalidIndex =>
            "Kamera dizini geçersiz. Sıfır veya daha büyük bir cihaz dizini seçin.",
        CameraFailureKind.OpenFailed =>
            "Kamera açılamadı. Cihaz kullanımda, devre dışı veya erişim izni kapalı olabilir.",
        CameraFailureKind.FrameReadFailed =>
            "Kameradan görüntü alınamadı. Bağlantıyı ve kamera sürücüsünü kontrol edin.",
        _ => "Beklenmeyen bir kamera hatası oluştu.",
    };

    private static string GetImageErrorMessage(ImageLoadException exception) => exception.Kind switch
    {
        ImageLoadFailureKind.NotFound => "Seçilen görüntü artık mevcut değil.",
        ImageLoadFailureKind.Empty => "Seçilen görüntü dosyası boş.",
        ImageLoadFailureKind.TooLarge => "Görüntü 25 MB sınırını aşıyor.",
        ImageLoadFailureKind.UnsupportedFormat => "Yalnızca JPEG, PNG ve BMP görüntüleri destekleniyor.",
        ImageLoadFailureKind.InvalidContent => "Dosya geçerli veya desteklenen bir görüntü içermiyor.",
        ImageLoadFailureKind.AccessDenied => "Seçilen görüntüyü okumak için erişim izni yok.",
        _ => "Seçilen görüntü okunamadı.",
    };

    private static string GetFaceDetectionErrorMessage(FaceDetectionException exception) => exception.Kind switch
    {
        FaceDetectionFailureKind.CascadeMissing =>
            "Yüz algılama modeli bulunamadı. Uygulamayı yeniden derleyin veya model dosyasını geri yükleyin.",
        FaceDetectionFailureKind.CascadeInvalid =>
            "Yüz algılama modeli geçersiz. Resmî Haar model dosyasını geri yükleyin.",
        FaceDetectionFailureKind.FrameInvalid =>
            "Önizleme karesi yüz algılama için çözülemedi.",
        _ => "Yüz algılama sırasında beklenmeyen bir hata oluştu.",
    };

    private enum ApplicationSection
    {
        Recognition,
        Dataset,
        Settings,
    }

    private enum FeedbackTone
    {
        Information,
        Success,
        Error,
    }

    private sealed record AppComposition(
        ICameraService CameraService,
        ImageService ImageService,
        IFaceDetectionService FaceDetectionService,
        DatasetStore DatasetStore,
        EnrollmentService EnrollmentService,
        LbphTrainingService TrainingService,
        LbphRecognitionService RecognitionService);
}
