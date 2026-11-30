using FaceRecognition.Core.Models;
using FaceRecognition.Infrastructure.Dataset;
using OpenCvSharp;

namespace FaceRecognition.IntegrationTests.Dataset;

public sealed class DatasetStoreTests : IDisposable
{
    private readonly string temporaryDirectory = Path.Combine(
        Path.GetTempPath(),
        $"FaceRecognition.DatasetTests.{Guid.NewGuid():N}");
    private readonly DatasetStore store;

    public DatasetStoreTests()
    {
        store = new DatasetStore(Path.Combine(temporaryDirectory, "local-data"));
    }

    [Fact]
    public async Task LabelAndSample_UseGeneratedIdsNotDisplayNamePaths()
    {
        DatasetLabelSummary created = await store.CreateLabelAsync(DisplayLabel.Create("../Gönüllü A"));
        await store.AddSampleAsync(created.InternalId, CreateNormalizedSample());

        DatasetSnapshot snapshot = await store.GetSnapshotAsync();
        DatasetLabelSummary label = Assert.Single(snapshot.Labels);

        Assert.True(Guid.TryParseExact(label.InternalId, "N", out _));
        Assert.Equal("../Gönüllü A", label.DisplayLabel.Value);
        Assert.Equal(1, label.SampleCount);
        Assert.True(Directory.Exists(Path.Combine(store.SamplesPath, label.InternalId)));
        Assert.False(Directory.Exists(Path.Combine(store.SamplesPath, "Gönüllü A")));
    }

    [Fact]
    public async Task DatasetMutation_InvalidatesExistingModel()
    {
        DatasetLabelSummary label = await store.CreateLabelAsync(DisplayLabel.Create("A"));
        Directory.CreateDirectory(store.ModelPath);
        await File.WriteAllTextAsync(store.ModelFilePath, "model");
        await File.WriteAllTextAsync(store.ModelMetadataPath, "{}");

        await store.AddSampleAsync(label.InternalId, CreateNormalizedSample());

        Assert.False((await store.GetSnapshotAsync()).HasTrainedModel);
        Assert.False(Directory.Exists(store.ModelPath));
    }

    [Fact]
    public async Task DeleteLabel_RemovesSamplesAndModel()
    {
        DatasetLabelSummary label = await store.CreateLabelAsync(DisplayLabel.Create("A"));
        await store.AddSampleAsync(label.InternalId, CreateNormalizedSample());
        Directory.CreateDirectory(store.ModelPath);
        await File.WriteAllTextAsync(store.ModelFilePath, "model");
        await File.WriteAllTextAsync(store.ModelMetadataPath, "{}");

        await store.DeleteLabelAsync(label.InternalId);

        Assert.Empty((await store.GetSnapshotAsync()).Labels);
        Assert.False(Directory.Exists(Path.Combine(store.SamplesPath, label.InternalId)));
        Assert.False(Directory.Exists(store.ModelPath));
    }

    [Fact]
    public async Task Reset_RemovesCompleteLocalDataRoot()
    {
        DatasetLabelSummary label = await store.CreateLabelAsync(DisplayLabel.Create("A"));
        await store.AddSampleAsync(label.InternalId, CreateNormalizedSample());

        await store.ResetAsync();

        Assert.False(Directory.Exists(store.RootPath));
        Assert.Empty((await store.GetSnapshotAsync()).Labels);
    }

    [Fact]
    public async Task Snapshot_RejectsCorruptMetadata()
    {
        Directory.CreateDirectory(store.RootPath);
        await File.WriteAllTextAsync(store.MetadataPath, "{not-json");

        DatasetException error = await Assert.ThrowsAsync<DatasetException>(() => store.GetSnapshotAsync());

        Assert.Equal(DatasetFailureKind.MetadataCorrupt, error.Kind);
    }

    [Fact]
    public async Task Snapshot_RejectsMetadataThatReferencesMissingSample()
    {
        string labelId = Guid.NewGuid().ToString("N");
        string sampleId = Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(store.RootPath);
        await File.WriteAllTextAsync(
            store.MetadataPath,
            $$"""
            {"SchemaVersion":1,"Labels":[{"Id":"{{labelId}}","DisplayName":"A","SampleIds":["{{sampleId}}"]}]}
            """);

        DatasetException error = await Assert.ThrowsAsync<DatasetException>(() => store.GetSnapshotAsync());

        Assert.Equal(DatasetFailureKind.MetadataCorrupt, error.Kind);
    }

    [Fact]
    public void ResolveInsideRoot_RejectsTraversal()
    {
        DatasetException error = Assert.Throws<DatasetException>(
            () => store.ResolveInsideRoot("..", "escape.txt"));

        Assert.Equal(DatasetFailureKind.StorageFailure, error.Kind);
    }

    [Fact]
    public async Task CreateLabel_RejectsDuplicateDisplayNameIgnoringCase()
    {
        await store.CreateLabelAsync(DisplayLabel.Create("Volunteer"));

        DatasetException error = await Assert.ThrowsAsync<DatasetException>(
            () => store.CreateLabelAsync(DisplayLabel.Create(" volunteer ")));

        Assert.Equal(DatasetFailureKind.DuplicateLabel, error.Kind);
    }

    [Fact]
    public async Task DeleteLabel_RetryRemovesOrphanedGeneratedDirectory()
    {
        string generatedLabelId = Guid.NewGuid().ToString("N");
        string orphanedDirectory = store.ResolveInsideRoot("samples", generatedLabelId);
        Directory.CreateDirectory(orphanedDirectory);
        await File.WriteAllTextAsync(Path.Combine(orphanedDirectory, "orphan.tmp"), "temporary");

        await store.DeleteLabelAsync(generatedLabelId);

        Assert.False(Directory.Exists(orphanedDirectory));
    }

    [Fact]
    public async Task DisposeAsync_IsIdempotentAndRejectsLaterOperations()
    {
        await store.DisposeAsync();
        await store.DisposeAsync();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => store.GetSnapshotAsync());
    }

    [Fact]
    public async Task TrainingSnapshot_SerializesConcurrentDatasetMutation()
    {
        var enteredTraining = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseTraining = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<int> training = store.ExecuteWithTrainingDatasetAsync(
            async (_, _) =>
            {
                enteredTraining.SetResult();
                await releaseTraining.Task;
                return 1;
            },
            CancellationToken.None);
        await enteredTraining.Task;

        Task<DatasetLabelSummary> mutation = store.CreateLabelAsync(DisplayLabel.Create("After training"));
        Assert.False(mutation.IsCompleted);

        releaseTraining.SetResult();
        Assert.Equal(1, await training);
        Assert.Equal("After training", (await mutation).DisplayLabel.Value);
    }

    public void Dispose()
    {
        store.DisposeAsync().AsTask().GetAwaiter().GetResult();
        if (Directory.Exists(temporaryDirectory))
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    private static NormalizedFaceSample CreateNormalizedSample()
    {
        using var image = new Mat(100, 100, MatType.CV_8UC1, new Scalar(128));
        Cv2.Line(image, new Point(10, 10), new Point(90, 90), new Scalar(255), 4);
        Cv2.ImEncode(".png", image, out byte[] bytes);
        return new NormalizedFaceSample(bytes, 100, 100);
    }
}
