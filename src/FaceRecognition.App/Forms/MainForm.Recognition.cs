using System.Globalization;
using FaceRecognition.App.Presentation;
using FaceRecognition.Core.Models;

namespace FaceRecognition.App.Forms;

public partial class MainForm
{
    private async Task<ProcessedFrame> AnalyzeFrameAsync(
        FaceDetectionResult detection,
        CancellationToken cancellationToken)
    {
        if (!modelAvailable || detection.Regions.Count == 0)
        {
            Bitmap detectionBitmap = await Task.Run(
                () => FaceOverlayRenderer.CreateBitmap(detection),
                cancellationToken).ConfigureAwait(false);
            return new ProcessedFrame(detectionBitmap, detection.Regions.Count, Predictions: null, RecognitionError: null);
        }

        try
        {
            RecognitionResult recognition = await recognitionService
                .RecognizeAsync(detection, cancellationToken)
                .ConfigureAwait(false);
            Bitmap recognizedBitmap = await Task.Run(
                () => RecognitionOverlayRenderer.CreateBitmap(recognition),
                cancellationToken).ConfigureAwait(false);
            return new ProcessedFrame(
                recognizedBitmap,
                detection.Regions.Count,
                recognition.Predictions,
                RecognitionError: null);
        }
        catch (RecognitionException exception)
        {
            RecordDiagnostic(exception);
            modelAvailable = false;
            Bitmap detectionBitmap = await Task.Run(
                () => FaceOverlayRenderer.CreateBitmap(detection),
                cancellationToken).ConfigureAwait(false);
            return new ProcessedFrame(
                detectionBitmap,
                detection.Regions.Count,
                Predictions: null,
                GetRecognitionErrorMessage(exception));
        }
    }

    private void ApplyProcessedFrame(ProcessedFrame processed)
    {
        ReplacePreviewImage(processed.Bitmap);
        detectedFacesCard.UpdateValue(processed.DetectedFaceCount.ToString(CultureInfo.CurrentCulture));
        modelStatusCard.UpdateValue(modelAvailable ? "Kullanılabilir" : "Kullanılamıyor");

        if (processed.Predictions is null || processed.Predictions.Count == 0)
        {
            predictedLabelCard.UpdateValue("—");
            distanceCard.UpdateValue("—");
        }
        else if (processed.Predictions.Count == 1)
        {
            RecognitionPrediction prediction = processed.Predictions[0];
            predictedLabelCard.UpdateValue(prediction.IsKnown ? prediction.DisplayLabel!.Value : "Bilinmiyor");
            distanceCard.UpdateValue(prediction.Distance.Value.ToString("F2", CultureInfo.CurrentCulture));
        }
        else
        {
            predictedLabelCard.UpdateValue($"{processed.Predictions.Count} sonuç");
            distanceCard.UpdateValue("Kaplamada");
        }

        if (processed.RecognitionError is not null)
        {
            SetFeedback(processed.RecognitionError, FeedbackTone.Error);
        }
    }

    private static string GetRecognitionErrorMessage(RecognitionException exception) => exception.Kind switch
    {
        RecognitionFailureKind.ModelUnavailable => "Eğitilmiş LBPH modeli kullanılamıyor; yüz algılama devam ediyor.",
        RecognitionFailureKind.ModelInvalid => "LBPH modeli veya etiketi geçersiz; yüz algılama devam ediyor.",
        RecognitionFailureKind.LabelMappingMissing => "Model etiketi metadata ile eşleşmiyor; yüz algılama devam ediyor.",
        _ => "Deneysel tanıma tamamlanamadı; yüz algılama devam ediyor.",
    };

    private sealed record ProcessedFrame(
        Bitmap Bitmap,
        int DetectedFaceCount,
        IReadOnlyList<RecognitionPrediction>? Predictions,
        string? RecognitionError);
}
