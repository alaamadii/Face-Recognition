using FaceRecognition.App.Presentation;
using FaceRecognition.Core.Interfaces;
using FaceRecognition.Core.Models;
using FaceRecognition.Core.States;
using FaceRecognition.Core.Validation;
using FaceRecognition.Infrastructure.Camera;
using FaceRecognition.Infrastructure.Imaging;

namespace FaceRecognition.App.Forms;

/// <summary>Main application interface and presentation-state owner.</summary>
public partial class MainForm : Form
{
    private const int DefaultCameraIndex = 0;

    private readonly ICameraService cameraService;
    private readonly ImageService imageService;
    private readonly object pendingFrameLock = new();
    private ApplicationState applicationState = ApplicationState.Idle;
    private PreviewFrame? pendingCameraFrame;
    private bool frameDispatchScheduled;
    private bool shutdownInProgress;
    private bool shutdownComplete;

    public MainForm()
        : this(new CameraService(), new ImageService())
    {
    }

    internal MainForm(ICameraService cameraService, ImageService imageService)
    {
        this.cameraService = cameraService ?? throw new ArgumentNullException(nameof(cameraService));
        this.imageService = imageService ?? throw new ArgumentNullException(nameof(imageService));

        InitializeComponent();
        cameraService.FrameReady += CameraService_FrameReady;
        cameraService.Faulted += CameraService_Faulted;
        ShowSection(ApplicationSection.Recognition);
        ResetRecognitionDisplay();
        ApplyApplicationState(applicationState);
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

    private void DatasetNavigationButton_Click(object? sender, EventArgs e) =>
        ShowSection(ApplicationSection.Dataset);

    private void SettingsNavigationButton_Click(object? sender, EventArgs e) =>
        ShowSection(ApplicationSection.Settings);

    private async void StartCameraButton_Click(object? sender, EventArgs e)
    {
        if (applicationState.Mode is not (ApplicationMode.Idle or ApplicationMode.ImageLoaded))
        {
            return;
        }

        ApplicationMode previousMode = applicationState.Mode;
        ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.CameraStarting));
        SetFeedback("Kamera başlatılıyor. Cihaz erişimi bekleniyor.", FeedbackTone.Information);

        try
        {
            await cameraService.StartAsync(DefaultCameraIndex);
            if (shutdownInProgress)
            {
                return;
            }

            if (applicationState.Mode is not ApplicationMode.CameraStarting)
            {
                await cameraService.StopAsync();
                return;
            }

            if (previousMode is ApplicationMode.ImageLoaded)
            {
                ReplacePreviewImage(null);
                ResetRecognitionDisplay();
            }

            ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.CameraActive));
            SetFeedback("Kamera aktif. Önizleme yalnızca bu uygulama penceresinde gösteriliyor.", FeedbackTone.Success);
        }
        catch (OperationCanceledException) when (shutdownInProgress)
        {
            // Application shutdown owns the final state.
        }
        catch (CameraException exception)
        {
            EnterFaultedState(GetCameraErrorMessage(exception));
        }
        catch (Exception exception)
        {
            EnterFaultedState($"Kamera başlatılamadı: {exception.Message}");
        }
    }

    private async void StopCameraButton_Click(object? sender, EventArgs e)
    {
        await StopCameraAsync(showFeedback: true);
    }

    private async void SelectImageButton_Click(object? sender, EventArgs e)
    {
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

        ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.ImageLoading));
        SetFeedback("Seçilen görüntü doğrulanıyor ve yükleniyor.", FeedbackTone.Information);

        try
        {
            PreviewFrame frame = await imageService.LoadAsync(dialog.FileName);
            if (shutdownInProgress)
            {
                return;
            }

            Bitmap bitmap = PreviewFrameBitmapConverter.CreateBitmap(frame);
            ReplacePreviewImage(bitmap);
            ResetRecognitionDisplay();
            ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.ImageLoaded));
            SetFeedback(
                $"Görüntü yüklendi ({frame.Width} × {frame.Height}). Algılama PR #03 kapsamında eklenecek.",
                FeedbackTone.Success);
        }
        catch (OperationCanceledException) when (shutdownInProgress)
        {
            // Application shutdown owns the final state.
        }
        catch (ImageLoadException exception)
        {
            EnterFaultedState(GetImageErrorMessage(exception));
        }
        catch (Exception exception)
        {
            EnterFaultedState($"Görüntü yüklenemedi: {exception.Message}");
        }
    }

    private void ClearPreviewButton_Click(object? sender, EventArgs e)
    {
        ClearPendingCameraFrame();
        ReplacePreviewImage(null);
        ResetRecognitionDisplay();

        if (applicationState.Mode is not ApplicationMode.Idle)
        {
            applicationState = applicationState.TransitionTo(ApplicationMode.Idle);
        }

        ApplyApplicationState(applicationState);
        SetFeedback("Önizleme ve geçici sonuçlar temizlendi.", FeedbackTone.Success);
    }

    private void CameraService_FrameReady(object? sender, CameraFrameEventArgs e)
    {
        bool shouldSchedule;

        lock (pendingFrameLock)
        {
            if (shutdownInProgress || applicationState.Mode is not (ApplicationMode.CameraStarting or ApplicationMode.CameraActive))
            {
                return;
            }

            pendingCameraFrame = e.Frame;
            shouldSchedule = !frameDispatchScheduled;
            frameDispatchScheduled = true;
        }

        if (!shouldSchedule)
        {
            return;
        }

        try
        {
            BeginInvoke(ProcessLatestCameraFrame);
        }
        catch (InvalidOperationException)
        {
            ClearPendingCameraFrame();
        }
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

    private void ProcessLatestCameraFrame()
    {
        PreviewFrame? frame;

        lock (pendingFrameLock)
        {
            frame = pendingCameraFrame;
            pendingCameraFrame = null;
        }

        if (frame is not null &&
            !shutdownInProgress &&
            applicationState.Mode is ApplicationMode.CameraStarting or ApplicationMode.CameraActive)
        {
            try
            {
                ReplacePreviewImage(PreviewFrameBitmapConverter.CreateBitmap(frame));
            }
            catch (ArgumentException)
            {
                _ = HandleCameraFaultAsync(new CameraException(
                    CameraFailureKind.Unexpected,
                    "The camera returned an invalid preview frame."));
            }
        }

        bool scheduleNext;
        lock (pendingFrameLock)
        {
            scheduleNext = pendingCameraFrame is not null && !shutdownInProgress;
            if (!scheduleNext)
            {
                frameDispatchScheduled = false;
            }
        }

        if (scheduleNext)
        {
            BeginInvoke(ProcessLatestCameraFrame);
        }
    }

    private async Task HandleCameraFaultAsync(CameraException exception)
    {
        await cameraService.StopAsync();
        ClearPendingCameraFrame();
        ReplacePreviewImage(null);
        ResetRecognitionDisplay();

        if (applicationState.Mode is ApplicationMode.CameraStarting or ApplicationMode.CameraActive)
        {
            EnterFaultedState(GetCameraErrorMessage(exception));
        }
    }

    private async Task StopCameraAsync(bool showFeedback)
    {
        await cameraService.StopAsync();
        ClearPendingCameraFrame();
        ReplacePreviewImage(null);
        ResetRecognitionDisplay();

        if (applicationState.Mode is ApplicationMode.CameraStarting or ApplicationMode.CameraActive)
        {
            ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.Idle));
        }

        if (showFeedback)
        {
            SetFeedback("Kamera durduruldu ve cihaz serbest bırakıldı.", FeedbackTone.Success);
        }
    }

    private async Task CompleteShutdownAsync()
    {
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
                ClearPendingCameraFrame();
                ReplacePreviewImage(null);
                shutdownComplete = true;
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(Close);
                }
            }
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

    private void ClearPendingCameraFrame()
    {
        lock (pendingFrameLock)
        {
            pendingCameraFrame = null;
            frameDispatchScheduled = false;
        }
    }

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
                "Kamera veya yerel görüntü üzerinden deneysel, tamamen yerel işleme."),
            ApplicationSection.Dataset => (
                "GÖNÜLLÜ YEREL ÖRNEKLER",
                "Veri Seti",
                "Örnek yönetimi ve LBPH eğitimi PR #04 kapsamında eklenecek."),
            ApplicationSection.Settings => (
                "UYGULAMA BİLGİLERİ",
                "Ayarlar",
                "Kamera, model ve yerel depolama seçenekleri sonraki aşamalarda eklenecek."),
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
        modelStatusCard.UpdateValue("Kullanılamıyor");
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

    private static string GetCameraErrorMessage(CameraException exception) => exception.Kind switch
    {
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
}
