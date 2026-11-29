using System.Text.Json;
using FaceRecognition.Core.Models;
using FaceRecognition.Core.Validation;
using FaceRecognition.Infrastructure.Dataset;
using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition.Infrastructure.Recognition;

public sealed class LbphTrainingService(DatasetStore datasetStore)
{
    public const int Radius = 1;
    public const int Neighbors = 8;
    public const int GridX = 8;
    public const int GridY = 8;
    public const double ProvisionalUnknownDistanceThreshold = 70.0;

    private const int ModelSchemaVersion = 1;
    private readonly DatasetStore datasetStore = datasetStore ?? throw new ArgumentNullException(nameof(datasetStore));

    public async Task<TrainingResult> TrainAsync(CancellationToken cancellationToken = default)
    {
        TrainingDataset dataset = await datasetStore.LoadTrainingDatasetAsync(cancellationToken).ConfigureAwait(false);
        DatasetLabelSummary[] summaries = dataset.Labels
            .Select(static label => new DatasetLabelSummary(label.InternalId, label.DisplayLabel, label.Samples.Count))
            .ToArray();

        try
        {
            DatasetTrainingPolicy.Validate(summaries);
        }
        catch (InvalidOperationException exception)
        {
            throw new DatasetException(DatasetFailureKind.InsufficientData, exception.Message, exception);
        }

        return await Task.Run(() => Train(dataset, cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    private TrainingResult Train(TrainingDataset dataset, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(datasetStore.RootPath);
        string temporaryModelDirectory = datasetStore.ResolveInsideRoot($".model-{Guid.NewGuid():N}.tmp");
        Directory.CreateDirectory(temporaryModelDirectory);
        string temporaryModelPath = Path.Combine(temporaryModelDirectory, "lbph.yml");
        string temporaryMetadataPath = Path.Combine(temporaryModelDirectory, "model.json");
        var images = new List<Mat>();

        try
        {
            var numericLabels = new List<int>();
            var mappings = new List<LbphLabelMapping>();
            for (int numericId = 0; numericId < dataset.Labels.Count; numericId++)
            {
                TrainingLabel label = dataset.Labels[numericId];
                mappings.Add(new LbphLabelMapping(numericId, label.InternalId, label.DisplayLabel.Value));
                foreach (byte[] sampleBytes in label.Samples)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Mat image = Cv2.ImDecode(sampleBytes, ImreadModes.Grayscale);
                    if (image.Empty() || image.Width != FaceNormalizer.NormalizedWidth || image.Height != FaceNormalizer.NormalizedHeight)
                    {
                        image.Dispose();
                        throw new DatasetException(DatasetFailureKind.MetadataCorrupt, "A stored normalized sample is invalid.");
                    }

                    images.Add(image);
                    numericLabels.Add(numericId);
                }
            }

            using LBPHFaceRecognizer recognizer = LBPHFaceRecognizer.Create(
                Radius,
                Neighbors,
                GridX,
                GridY,
                double.MaxValue);
            recognizer.Train(images, numericLabels);
            cancellationToken.ThrowIfCancellationRequested();
            recognizer.Write(temporaryModelPath);

            var metadata = new LbphModelMetadata(
                ModelSchemaVersion,
                FaceNormalizer.NormalizedWidth,
                FaceNormalizer.NormalizedHeight,
                ProvisionalUnknownDistanceThreshold,
                mappings);
            File.WriteAllText(temporaryMetadataPath, JsonSerializer.Serialize(metadata, new JsonSerializerOptions
            {
                WriteIndented = true,
            }));

            cancellationToken.ThrowIfCancellationRequested();
            if (Directory.Exists(datasetStore.ModelPath))
            {
                Directory.Delete(datasetStore.ModelPath, recursive: true);
            }

            Directory.Move(temporaryModelDirectory, datasetStore.ModelPath);
            return new TrainingResult(dataset.Labels.Count, images.Count);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (DatasetException)
        {
            throw;
        }
        catch (Exception exception) when (exception is OpenCVException or IOException or UnauthorizedAccessException or JsonException)
        {
            throw new DatasetException(DatasetFailureKind.StorageFailure, "The LBPH model could not be trained or stored.", exception);
        }
        finally
        {
            foreach (Mat image in images)
            {
                image.Dispose();
            }

            if (Directory.Exists(temporaryModelDirectory))
            {
                Directory.Delete(temporaryModelDirectory, recursive: true);
            }
        }
    }
}
