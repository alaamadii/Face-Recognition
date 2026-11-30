using System.Text.Json.Nodes;
using FaceRecognition.Core.Models;
using FaceRecognition.Infrastructure.Dataset;
using FaceRecognition.Infrastructure.Recognition;
using OpenCvSharp;

namespace FaceRecognition.IntegrationTests.Recognition;

public sealed class LbphRecognitionTests : IDisposable
{
    private readonly string temporaryDirectory = Path.Combine(
        Path.GetTempPath(),
        $"FaceRecognition.LbphTests.{Guid.NewGuid():N}");
    private readonly DatasetStore store;

    public LbphRecognitionTests()
    {
        store = new DatasetStore(Path.Combine(temporaryDirectory, "local-data"));
    }

    [Fact]
    public async Task TrainAndRecognize_MapsExactSyntheticPatternToKnownLabel()
    {
        (DatasetLabelSummary first, _) = await CreateTrainingDatasetAsync();
        var training = new LbphTrainingService(store);

        TrainingResult trainingResult = await training.TrainAsync();
        await using var recognition = new LbphRecognitionService(store);
        RecognitionResult result = await recognition.RecognizeAsync(CreateDetection(pattern: 0));

        Assert.Equal(2, trainingResult.LabelCount);
        Assert.Equal(2, trainingResult.SampleCount);
        Assert.True((await store.GetSnapshotAsync()).HasTrainedModel);
        RecognitionPrediction prediction = Assert.Single(result.Predictions);
        Assert.True(prediction.IsKnown);
        Assert.Equal(first.DisplayLabel, prediction.DisplayLabel);
        Assert.True(double.IsFinite(prediction.Distance.Value));
    }

    [Fact]
    public async Task Recognize_UsesProvisionalThresholdForUnknownPattern()
    {
        await CreateTrainingDatasetAsync();
        await new LbphTrainingService(store).TrainAsync();
        await SetThresholdAsync(0);
        await using var recognition = new LbphRecognitionService(store);

        RecognitionPrediction prediction = Assert.Single(
            (await recognition.RecognizeAsync(CreateDetection(pattern: 2))).Predictions);

        Assert.False(prediction.IsKnown);
        Assert.Null(prediction.DisplayLabel);
        Assert.True(prediction.Distance.Value > 0);
    }

    [Fact]
    public async Task Recognize_ReportsMissingAndCorruptModel()
    {
        await using (var missingService = new LbphRecognitionService(store))
        {
            RecognitionException missing = await Assert.ThrowsAsync<RecognitionException>(
                () => missingService.RecognizeAsync(CreateDetection(pattern: 0)));
            Assert.Equal(RecognitionFailureKind.ModelUnavailable, missing.Kind);
        }

        await CreateTrainingDatasetAsync();
        await new LbphTrainingService(store).TrainAsync();
        await File.WriteAllTextAsync(store.ModelFilePath, "not-an-opencv-model");
        await using var corruptService = new LbphRecognitionService(store);

        RecognitionException corrupt = await Assert.ThrowsAsync<RecognitionException>(
            () => corruptService.RecognizeAsync(CreateDetection(pattern: 0)));

        Assert.Equal(RecognitionFailureKind.ModelInvalid, corrupt.Kind);
    }

    [Fact]
    public async Task Recognize_ReportsMissingNumericLabelMapping()
    {
        await CreateTrainingDatasetAsync();
        await new LbphTrainingService(store).TrainAsync();
        JsonObject metadata = (JsonNode.Parse(await File.ReadAllTextAsync(store.ModelMetadataPath)) as JsonObject)!;
        JsonArray labels = metadata["Labels"]!.AsArray();
        labels[0]!["NumericId"] = 10;
        labels[1]!["NumericId"] = 11;
        await File.WriteAllTextAsync(store.ModelMetadataPath, metadata.ToJsonString());
        await using var recognition = new LbphRecognitionService(store);

        RecognitionException error = await Assert.ThrowsAsync<RecognitionException>(
            () => recognition.RecognizeAsync(CreateDetection(pattern: 0)));

        Assert.Equal(RecognitionFailureKind.LabelMappingMissing, error.Kind);
    }

    [Fact]
    public async Task Training_HonorsPreCancelledToken()
    {
        await CreateTrainingDatasetAsync();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new LbphTrainingService(store).TrainAsync(cancellation.Token));

        Assert.False((await store.GetSnapshotAsync()).HasTrainedModel);
    }

    [Fact]
    public async Task CachedRecognizer_RejectsModelInvalidatedByDatasetMutation()
    {
        (DatasetLabelSummary first, _) = await CreateTrainingDatasetAsync();
        await new LbphTrainingService(store).TrainAsync();
        await using var recognition = new LbphRecognitionService(store);
        _ = await recognition.RecognizeAsync(CreateDetection(pattern: 0));

        await store.AddSampleAsync(first.InternalId, NormalizePattern(pattern: 0));
        RecognitionException error = await Assert.ThrowsAsync<RecognitionException>(
            () => recognition.RecognizeAsync(CreateDetection(pattern: 0)));

        Assert.Equal(RecognitionFailureKind.ModelUnavailable, error.Kind);
    }

    [Fact]
    public async Task RecognitionDisposal_IsIdempotentAndRejectsLaterWork()
    {
        var recognition = new LbphRecognitionService(store);

        await recognition.DisposeAsync();
        await recognition.DisposeAsync();

        await Assert.ThrowsAsync<ObjectDisposedException>(
            () => recognition.RecognizeAsync(CreateDetection(pattern: 0)));
    }

    public void Dispose()
    {
        if (Directory.Exists(temporaryDirectory))
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    private async Task<(DatasetLabelSummary First, DatasetLabelSummary Second)> CreateTrainingDatasetAsync()
    {
        DatasetLabelSummary first = await store.CreateLabelAsync(DisplayLabel.Create("Pattern A"));
        DatasetLabelSummary second = await store.CreateLabelAsync(DisplayLabel.Create("Pattern B"));
        await store.AddSampleAsync(first.InternalId, NormalizePattern(pattern: 0));
        await store.AddSampleAsync(second.InternalId, NormalizePattern(pattern: 1));
        return (first, second);
    }

    private async Task SetThresholdAsync(double threshold)
    {
        JsonObject metadata = (JsonNode.Parse(await File.ReadAllTextAsync(store.ModelMetadataPath)) as JsonObject)!;
        metadata["UnknownDistanceThreshold"] = threshold;
        await File.WriteAllTextAsync(store.ModelMetadataPath, metadata.ToJsonString());
    }

    private static NormalizedFaceSample NormalizePattern(int pattern)
    {
        PreviewFrame frame = CreatePatternFrame(pattern);
        return FaceNormalizer.Normalize(frame, new FaceRegion(0, 0, frame.Width, frame.Height));
    }

    private static FaceDetectionResult CreateDetection(int pattern)
    {
        PreviewFrame frame = CreatePatternFrame(pattern);
        return new FaceDetectionResult(frame, [new FaceRegion(0, 0, frame.Width, frame.Height)]);
    }

    private static PreviewFrame CreatePatternFrame(int pattern)
    {
        using var image = new Mat(100, 100, MatType.CV_8UC3, new Scalar(30, 30, 30));
        switch (pattern)
        {
            case 0:
                Cv2.Rectangle(image, new Rect(15, 10, 20, 80), new Scalar(230, 230, 230), -1);
                break;
            case 1:
                Cv2.Rectangle(image, new Rect(10, 15, 80, 20), new Scalar(230, 230, 230), -1);
                break;
            default:
                Cv2.Circle(image, new Point(50, 50), 28, new Scalar(230, 230, 230), -1);
                break;
        }

        Cv2.ImEncode(".png", image, out byte[] bytes);
        return new PreviewFrame(bytes, 100, 100);
    }
}
