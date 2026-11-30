using System.Text.Json;
using FaceRecognition.Core.Models;
using FaceRecognition.Core.Validation;
using FaceRecognition.Infrastructure.Dataset;
using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition.Infrastructure.Recognition;

public sealed class LbphRecognitionService(DatasetStore datasetStore) : IAsyncDisposable
{
    private const int ModelSchemaVersion = 1;
    private readonly DatasetStore datasetStore = datasetStore ?? throw new ArgumentNullException(nameof(datasetStore));
    private readonly SemaphoreSlim gate = new(1, 1);
    private LBPHFaceRecognizer? recognizer;
    private LbphModelMetadata? metadata;
    private bool disposed;

    public async Task<RecognitionResult> RecognizeAsync(
        FaceDetectionResult detection,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(detection);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return await Task.Run(() => Recognize(detection, cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task InvalidateAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            ClearLoadedModel();
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            disposed = true;
            ClearLoadedModel();
        }
        finally
        {
            gate.Release();
            gate.Dispose();
        }
    }

    private RecognitionResult Recognize(FaceDetectionResult detection, CancellationToken cancellationToken)
    {
        try
        {
            EnsureModelLoaded();
            var predictions = new List<RecognitionPrediction>(detection.Regions.Count);
            foreach (FaceRegion region in detection.Regions)
            {
                cancellationToken.ThrowIfCancellationRequested();
                using Mat normalized = FaceNormalizer.NormalizeToMat(detection.Frame, region);
                recognizer!.Predict(normalized, out int numericId, out double rawDistance);
                var distance = new LbphDistance(rawDistance);
                LbphLabelMapping? mapping = metadata!.Labels.SingleOrDefault(item => item.NumericId == numericId);
                if (mapping is null)
                {
                    throw new RecognitionException(
                        RecognitionFailureKind.LabelMappingMissing,
                        "The LBPH model returned a label that is absent from its metadata.");
                }

                predictions.Add(RecognitionDecision.Decide(
                    region,
                    DisplayLabel.Create(mapping.DisplayName),
                    distance,
                    new LbphDistance(metadata.UnknownDistanceThreshold)));
            }

            return new RecognitionResult(detection.Frame, predictions);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (RecognitionException)
        {
            throw;
        }
        catch (Exception exception) when (exception is OpenCVException or EnrollmentException or ArgumentException)
        {
            throw new RecognitionException(
                RecognitionFailureKind.ProcessingFailed,
                "The detected face could not be processed by the LBPH model.",
                exception);
        }
    }

    private void EnsureModelLoaded()
    {
        if (recognizer is not null && metadata is not null)
        {
            if (File.Exists(datasetStore.ModelFilePath) && File.Exists(datasetStore.ModelMetadataPath))
            {
                return;
            }

            ClearLoadedModel();
        }

        if (!File.Exists(datasetStore.ModelFilePath) || !File.Exists(datasetStore.ModelMetadataPath))
        {
            throw new RecognitionException(RecognitionFailureKind.ModelUnavailable, "No trained LBPH model is available.");
        }

        try
        {
            LbphModelMetadata? loadedMetadata = JsonSerializer.Deserialize<LbphModelMetadata>(
                File.ReadAllText(datasetStore.ModelMetadataPath));
            ValidateMetadata(loadedMetadata);

            LBPHFaceRecognizer loadedRecognizer = LBPHFaceRecognizer.Create(
                LbphTrainingService.Radius,
                LbphTrainingService.Neighbors,
                LbphTrainingService.GridX,
                LbphTrainingService.GridY,
                double.MaxValue);
            try
            {
                loadedRecognizer.Read(datasetStore.ModelFilePath);
                recognizer = loadedRecognizer;
                metadata = loadedMetadata;
            }
            catch
            {
                loadedRecognizer.Dispose();
                throw;
            }
        }
        catch (RecognitionException)
        {
            throw;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException or OpenCVException or ArgumentException)
        {
            throw new RecognitionException(RecognitionFailureKind.ModelInvalid, "The trained LBPH model or metadata is invalid.", exception);
        }
    }

    private static void ValidateMetadata(LbphModelMetadata? modelMetadata)
    {
        if (modelMetadata is null ||
            modelMetadata.SchemaVersion != ModelSchemaVersion ||
            modelMetadata.NormalizedWidth != FaceNormalizer.NormalizedWidth ||
            modelMetadata.NormalizedHeight != FaceNormalizer.NormalizedHeight ||
            !double.IsFinite(modelMetadata.UnknownDistanceThreshold) ||
            modelMetadata.UnknownDistanceThreshold < 0 ||
            modelMetadata.Labels is null ||
            modelMetadata.Labels.Count < 2 ||
            modelMetadata.Labels.Select(static mapping => mapping.NumericId).Distinct().Count() != modelMetadata.Labels.Count ||
            modelMetadata.Labels.Select(static mapping => mapping.InternalId).Distinct(StringComparer.Ordinal).Count() != modelMetadata.Labels.Count ||
            modelMetadata.Labels.Select(static mapping => mapping.DisplayName).Distinct(StringComparer.CurrentCultureIgnoreCase).Count() != modelMetadata.Labels.Count)
        {
            throw new RecognitionException(RecognitionFailureKind.ModelInvalid, "The trained model metadata is inconsistent.");
        }

        foreach (LbphLabelMapping mapping in modelMetadata.Labels)
        {
            if (mapping.NumericId < 0 || !Guid.TryParseExact(mapping.InternalId, "N", out _))
            {
                throw new RecognitionException(RecognitionFailureKind.ModelInvalid, "The trained model label mapping is invalid.");
            }

            _ = DisplayLabel.Create(mapping.DisplayName);
        }
    }

    private void ClearLoadedModel()
    {
        recognizer?.Dispose();
        recognizer = null;
        metadata = null;
    }
}
