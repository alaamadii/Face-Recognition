using FaceRecognition.App.Lifecycle;
using FaceRecognition.App.Presentation;
using FaceRecognition.Core.Models;
using FaceRecognition.Core.States;
using FaceRecognition.Core.Validation;

namespace FaceRecognition.App.Forms;

public partial class MainForm
{
    private TextBox datasetLabelTextBox = null!;
    private CheckBox datasetConsentCheckBox = null!;
    private ListBox datasetLabelsListBox = null!;
    private Button addDatasetLabelButton = null!;
    private Button addDatasetSamplesButton = null!;
    private Button deleteDatasetLabelButton = null!;
    private Button trainDatasetButton = null!;
    private Button resetDatasetButton = null!;
    private Label datasetStatusLabel = null!;
    private readonly LatestOperationTracker datasetRefreshOperations = new();
    private bool datasetBusy;

    private void InitializeDatasetPage()
    {
        datasetPanel.Controls.Clear();
        var layout = new TableLayoutPanel
        {
            BackColor = AppTheme.PageBackground,
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 8, 0, 0),
            RowCount = 4,
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));

        var inputPanel = new FlowLayoutPanel
        {
            AutoScroll = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 8, 0, 8),
            WrapContents = false,
        };
        datasetLabelTextBox = new TextBox
        {
            AccessibleName = "Gönüllü kişi etiketi",
            MaxLength = DisplayLabel.MaximumLength,
            PlaceholderText = "Takma ad veya görüntü etiketi",
            Width = 240,
        };
        datasetConsentCheckBox = new CheckBox
        {
            AccessibleName = "Onay ve sahiplik doğrulaması",
            AutoSize = true,
            Text = "Görüntülerin bana ait olduğunu veya bilgilendirilmiş onay bulunduğunu doğruluyorum.",
            Width = 510,
        };
        addDatasetLabelButton = CreateDatasetButton("Etiket Ekle", AddDatasetLabelButton_Click, 120);
        inputPanel.Controls.Add(datasetLabelTextBox);
        inputPanel.Controls.Add(datasetConsentCheckBox);
        inputPanel.Controls.Add(addDatasetLabelButton);

        datasetLabelsListBox = new ListBox
        {
            AccessibleName = "Yerel etiketler ve örnek sayıları",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10F),
            IntegralHeight = false,
        };
        datasetLabelsListBox.SelectedIndexChanged += (_, _) => UpdateDatasetControls();

        var actions = new FlowLayoutPanel
        {
            AutoScroll = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 8, 0, 8),
            WrapContents = false,
        };
        addDatasetSamplesButton = CreateDatasetButton("Örnek Görüntü Seç", AddDatasetSamplesButton_Click, 168);
        deleteDatasetLabelButton = CreateDatasetButton("Seçili Etiketi Sil", DeleteDatasetLabelButton_Click, 154);
        trainDatasetButton = CreateDatasetButton("LBPH Modelini Eğit", TrainDatasetButton_Click, 166);
        resetDatasetButton = CreateDatasetButton("Yerel Veriyi Sıfırla", ResetDatasetButton_Click, 166);
        actions.Controls.Add(addDatasetSamplesButton);
        actions.Controls.Add(deleteDatasetLabelButton);
        actions.Controls.Add(trainDatasetButton);
        actions.Controls.Add(resetDatasetButton);

        datasetStatusLabel = new Label
        {
            AccessibleName = "Veri seti işlem durumu",
            AutoEllipsis = true,
            BackColor = AppTheme.InfoBackground,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9F),
            ForeColor = AppTheme.Info,
            Padding = new Padding(12, 0, 12, 0),
            Text = "Yerel veri özeti yükleniyor.",
            TextAlign = ContentAlignment.MiddleLeft,
        };

        layout.Controls.Add(inputPanel, 0, 0);
        layout.Controls.Add(datasetLabelsListBox, 0, 1);
        layout.Controls.Add(actions, 0, 2);
        layout.Controls.Add(datasetStatusLabel, 0, 3);
        datasetPanel.Controls.Add(layout);
        UpdateDatasetControls();
    }

    private static Button CreateDatasetButton(string text, EventHandler handler, int width)
    {
        var button = new Button
        {
            AutoSize = false,
            BackColor = AppTheme.Surface,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
            ForeColor = AppTheme.Text,
            Height = 38,
            Margin = new Padding(0, 0, 10, 0),
            Text = text,
            Width = width,
        };
        button.FlatAppearance.BorderColor = AppTheme.Border;
        button.Click += handler;
        return button;
    }

    private async void AddDatasetLabelButton_Click(object? sender, EventArgs e)
    {
        using ActiveOperationRegistry.OperationLease? operation = activeOperations.TryBegin("dataset-command");
        if (operation is null)
        {
            return;
        }

        if (!EnsureDatasetConsent())
        {
            return;
        }

        try
        {
            SetDatasetBusy(true, "Etiket yerel veri setine ekleniyor.");
            DisplayLabel label = DisplayLabel.Create(datasetLabelTextBox.Text);
            await datasetStore.CreateLabelAsync(label, formLifetimeCancellation.Token);
            await recognitionService.InvalidateAsync(formLifetimeCancellation.Token);
            datasetLabelTextBox.Clear();
            await RefreshDatasetViewAsync("Etiket eklendi. Model yeniden eğitim gerektirir.");
        }
        catch (Exception exception)
        {
            RecordDiagnostic(exception);
            ShowDatasetError(GetDatasetErrorMessage(exception));
        }
        finally
        {
            SetDatasetBusy(false);
        }
    }

    private async void AddDatasetSamplesButton_Click(object? sender, EventArgs e)
    {
        using ActiveOperationRegistry.OperationLease? operation = activeOperations.TryBegin("dataset-command");
        if (operation is null)
        {
            return;
        }

        if (!EnsureDatasetConsent() || datasetLabelsListBox.SelectedItem is not DatasetListItem selected)
        {
            return;
        }

        using var dialog = new OpenFileDialog
        {
            CheckFileExists = true,
            CheckPathExists = true,
            Filter = "Desteklenen görüntüler|*.jpg;*.jpeg;*.png;*.bmp|JPEG|*.jpg;*.jpeg|PNG|*.png|Bitmap|*.bmp",
            Multiselect = true,
            RestoreDirectory = true,
            Title = "Açık onaylı örnek görüntüleri seç",
        };
        if (dialog.ShowDialog(this) is not DialogResult.OK)
        {
            return;
        }

        int added = 0;
        try
        {
            SetDatasetBusy(true, "Örnekler doğrulanıyor; yalnızca normalize edilmiş yüz kırpımları saklanacak.");
            foreach (string fileName in dialog.FileNames)
            {
                PreviewFrame frame = await imageService.LoadAsync(fileName, formLifetimeCancellation.Token);
                NormalizedFaceSample sample = await enrollmentService.PrepareAsync(frame, formLifetimeCancellation.Token);
                await datasetStore.AddSampleAsync(selected.Summary.InternalId, sample, formLifetimeCancellation.Token);
                added++;
            }

            await recognitionService.InvalidateAsync(formLifetimeCancellation.Token);
            await RefreshDatasetViewAsync($"{added} normalize edilmiş örnek eklendi. Eğitim yeniden gereklidir.");
        }
        catch (Exception exception)
        {
            RecordDiagnostic(exception);
            await RefreshDatasetViewAsync($"{added} örnek eklendi; işlem durdu. {GetDatasetErrorMessage(exception)}");
        }
        finally
        {
            SetDatasetBusy(false);
        }
    }

    private async void DeleteDatasetLabelButton_Click(object? sender, EventArgs e)
    {
        using ActiveOperationRegistry.OperationLease? operation = activeOperations.TryBegin("dataset-command");
        if (operation is null)
        {
            return;
        }

        if (datasetLabelsListBox.SelectedItem is not DatasetListItem selected)
        {
            return;
        }

        DialogResult confirmation = MessageBox.Show(
            this,
            $"'{selected.Summary.DisplayLabel.Value}' etiketi, normalize edilmiş örnekleri ve mevcut model silinsin mi?",
            "Yerel etiketi sil",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (confirmation is not DialogResult.Yes)
        {
            return;
        }

        try
        {
            SetDatasetBusy(true, "Seçili yerel etiket ve örnekleri siliniyor.");
            await datasetStore.DeleteLabelAsync(selected.Summary.InternalId, formLifetimeCancellation.Token);
            await recognitionService.InvalidateAsync(formLifetimeCancellation.Token);
            await RefreshDatasetViewAsync("Seçili etiket ve model yerel olarak silindi.");
        }
        catch (Exception exception)
        {
            RecordDiagnostic(exception);
            ShowDatasetError(GetDatasetErrorMessage(exception));
        }
        finally
        {
            SetDatasetBusy(false);
        }
    }

    private async void TrainDatasetButton_Click(object? sender, EventArgs e)
    {
        using ActiveOperationRegistry.OperationLease? operation = activeOperations.TryBegin("dataset-command");
        if (operation is null)
        {
            return;
        }

        if (applicationState.Mode is not (ApplicationMode.Idle or ApplicationMode.ImageLoaded))
        {
            return;
        }

        if (applicationState.Mode is ApplicationMode.ImageLoaded)
        {
            sourceOperations.Invalidate();
            ReplacePreviewImage(null);
            ResetRecognitionDisplay();
        }

        ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.Training));
        try
        {
            SetDatasetBusy(true, "LBPH modeli yerel örneklerden eğitiliyor.");
            TrainingResult result = await trainingService.TrainAsync(formLifetimeCancellation.Token);
            await recognitionService.InvalidateAsync(formLifetimeCancellation.Token);
            ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.Idle));
            await RefreshDatasetViewAsync(
                $"Model eğitildi: {result.LabelCount} etiket, {result.SampleCount} örnek. Eşik deneyseldir.");
        }
        catch (Exception exception)
        {
            RecordDiagnostic(exception);
            if (applicationState.Mode is ApplicationMode.Training)
            {
                ApplyApplicationState(applicationState.TransitionTo(ApplicationMode.Idle));
            }

            ShowDatasetError(GetDatasetErrorMessage(exception));
        }
        finally
        {
            SetDatasetBusy(false);
        }
    }

    private async void ResetDatasetButton_Click(object? sender, EventArgs e)
    {
        using ActiveOperationRegistry.OperationLease? operation = activeOperations.TryBegin("dataset-command");
        if (operation is null)
        {
            return;
        }

        DialogResult confirmation = MessageBox.Show(
            this,
            "Tüm yerel etiketler, normalize edilmiş örnekler, metadata ve LBPH modeli kalıcı olarak silinsin mi?",
            "Yerel veriyi sıfırla",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (confirmation is not DialogResult.Yes)
        {
            return;
        }

        try
        {
            SetDatasetBusy(true, "Tüm yerel veri ve model siliniyor.");
            await recognitionService.InvalidateAsync(formLifetimeCancellation.Token);
            await datasetStore.ResetAsync(formLifetimeCancellation.Token);
            await RefreshDatasetViewAsync("Tüm yerel örnekler, metadata ve model silindi.");
        }
        catch (Exception exception)
        {
            RecordDiagnostic(exception);
            ShowDatasetError(GetDatasetErrorMessage(exception));
        }
        finally
        {
            SetDatasetBusy(false);
        }
    }

    private async Task RefreshDatasetViewAsync(string? successMessage = null)
    {
        if (shutdownInProgress)
        {
            return;
        }

        long refreshTicket = datasetRefreshOperations.Begin();
        try
        {
            DatasetSnapshot snapshot = await datasetStore.GetSnapshotAsync(formLifetimeCancellation.Token);
            if (shutdownInProgress || !datasetRefreshOperations.IsCurrent(refreshTicket))
            {
                return;
            }

            datasetLabelsListBox.BeginUpdate();
            try
            {
                datasetLabelsListBox.Items.Clear();
                foreach (DatasetLabelSummary label in snapshot.Labels)
                {
                    datasetLabelsListBox.Items.Add(new DatasetListItem(label));
                }
            }
            finally
            {
                datasetLabelsListBox.EndUpdate();
            }

            modelAvailable = snapshot.HasTrainedModel;
            modelStatusCard.UpdateValue(modelAvailable ? "Kullanılabilir" : "Kullanılamıyor");
            datasetStatusLabel.ForeColor = AppTheme.Info;
            datasetStatusLabel.BackColor = AppTheme.InfoBackground;
            datasetStatusLabel.Text = successMessage ??
                $"{snapshot.Labels.Count} etiket, {snapshot.TotalSampleCount} normalize edilmiş örnek. Model: {(snapshot.HasTrainedModel ? "hazır" : "yok veya eski")}";
        }
        catch (OperationCanceledException) when (shutdownInProgress)
        {
            // Shutdown owns cleanup.
        }
        catch (Exception exception)
        {
            RecordDiagnostic(exception);
            if (!shutdownInProgress && datasetRefreshOperations.IsCurrent(refreshTicket))
            {
                ShowDatasetError(GetDatasetErrorMessage(exception));
            }
        }
        finally
        {
            UpdateDatasetControls();
        }
    }

    private bool EnsureDatasetConsent()
    {
        if (datasetConsentCheckBox.Checked)
        {
            return true;
        }

        ShowDatasetError("Devam etmek için görüntü sahipliğini veya bilgilendirilmiş onayı doğrulayın.");
        return false;
    }

    private void SetDatasetBusy(bool busy, string? message = null)
    {
        datasetBusy = busy;
        if (message is not null)
        {
            datasetStatusLabel.Text = message;
            datasetStatusLabel.ForeColor = AppTheme.Info;
            datasetStatusLabel.BackColor = AppTheme.InfoBackground;
        }

        UpdateDatasetControls();
    }

    private void UpdateDatasetControls()
    {
        if (datasetLabelTextBox is null)
        {
            return;
        }

        bool stateAllowsDatasetWork = applicationState.Mode is ApplicationMode.Idle or ApplicationMode.ImageLoaded;
        bool enabled = !datasetBusy && !shutdownInProgress && stateAllowsDatasetWork;
        bool hasSelection = datasetLabelsListBox.SelectedItem is DatasetListItem;
        datasetLabelTextBox.Enabled = enabled;
        datasetConsentCheckBox.Enabled = enabled;
        addDatasetLabelButton.Enabled = enabled;
        addDatasetSamplesButton.Enabled = enabled && hasSelection;
        deleteDatasetLabelButton.Enabled = enabled && hasSelection;
        trainDatasetButton.Enabled = enabled;
        resetDatasetButton.Enabled = enabled;
    }

    private void ShowDatasetError(string message)
    {
        datasetStatusLabel.Text = message;
        datasetStatusLabel.ForeColor = AppTheme.Danger;
        datasetStatusLabel.BackColor = AppTheme.DangerBackground;
    }

    private static string GetDatasetErrorMessage(Exception exception) => exception switch
    {
        ArgumentException => "Etiket 1–80 karakter olmalı ve denetim karakteri içermemelidir.",
        DatasetException datasetException when datasetException.Kind is DatasetFailureKind.DuplicateLabel =>
            "Bu görünen etikete sahip bir kayıt zaten var.",
        DatasetException datasetException when datasetException.Kind is DatasetFailureKind.InsufficientData =>
            "Eğitim için en az iki etiket ve her etikette en az bir geçerli örnek gerekir.",
        DatasetException datasetException when datasetException.Kind is DatasetFailureKind.MetadataCorrupt =>
            "Yerel veri metadata dosyası geçersiz veya örneklerle tutarsız.",
        DatasetException datasetException when datasetException.Kind is DatasetFailureKind.LabelNotFound =>
            "Seçilen etiket artık yerel veri setinde bulunmuyor. Listeyi yenileyin.",
        DatasetException datasetException when datasetException.Kind is DatasetFailureKind.OperationInProgress =>
            "Aynı yerel veri veya eğitim işlemi zaten devam ediyor.",
        DatasetException datasetException when datasetException.Kind is DatasetFailureKind.StorageFailure =>
            "Yerel örnekler veya model okunamadı, yazılamadı ya da silinemedi. Dosya izinlerini kontrol edin.",
        EnrollmentException enrollmentException when enrollmentException.Kind is EnrollmentFailureKind.NoFace =>
            "Örnek görüntüde yüz bölgesi bulunamadı.",
        EnrollmentException enrollmentException when enrollmentException.Kind is EnrollmentFailureKind.MultipleFaces =>
            "Kayıt örneğinde tam olarak bir yüz bölgesi bulunmalıdır.",
        ImageLoadException imageException => GetImageErrorMessage(imageException),
        OperationCanceledException => "İşlem iptal edildi.",
        _ => $"Yerel veri işlemi tamamlanamadı: {exception.Message}",
    };

    private sealed record DatasetListItem(DatasetLabelSummary Summary)
    {
        public override string ToString() => $"{Summary.DisplayLabel.Value} — {Summary.SampleCount} örnek";
    }
}
