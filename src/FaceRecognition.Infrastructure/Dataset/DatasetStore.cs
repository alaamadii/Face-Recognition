using System.Text.Json;
using FaceRecognition.Core.Models;

namespace FaceRecognition.Infrastructure.Dataset;

public sealed class DatasetStore : IAsyncDisposable
{
    private const int SchemaVersion = 1;
    private const string MetadataFileName = "dataset.json";
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly JsonSerializerOptions jsonOptions = new() { WriteIndented = true };
    private readonly TaskCompletionSource disposalCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int disposalState;

    public DatasetStore(string storageRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageRoot);
        RootPath = Path.GetFullPath(storageRoot);
        string? pathRoot = Path.GetPathRoot(RootPath);
        if (pathRoot is null || string.Equals(
                RootPath.TrimEnd(Path.DirectorySeparatorChar),
                pathRoot.TrimEnd(Path.DirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The dataset root cannot be a filesystem root.", nameof(storageRoot));
        }

        SamplesPath = ResolveInsideRoot("samples");
        ModelPath = ResolveInsideRoot("model");
        MetadataPath = ResolveInsideRoot(MetadataFileName);
    }

    internal string RootPath { get; }

    internal string SamplesPath { get; }

    internal string ModelPath { get; }

    internal string MetadataPath { get; }

    internal string ModelFilePath => Path.Combine(ModelPath, "lbph.yml");

    internal string ModelMetadataPath => Path.Combine(ModelPath, "model.json");

    public async Task<DatasetSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposing();
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposing();
            DatasetDocument document = await LoadDocumentAsync(cancellationToken).ConfigureAwait(false);
            DatasetLabelSummary[] labels = document.Labels
                .Select(static label => new DatasetLabelSummary(
                    label.Id,
                    DisplayLabel.Create(label.DisplayName),
                    label.SampleIds.Count))
                .OrderBy(static label => label.DisplayLabel.Value, StringComparer.CurrentCultureIgnoreCase)
                .ToArray();
            bool hasModel = File.Exists(ModelFilePath) && File.Exists(ModelMetadataPath);
            return new DatasetSnapshot(labels, hasModel);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<DatasetLabelSummary> CreateLabelAsync(
        DisplayLabel displayLabel,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(displayLabel);
        ThrowIfDisposing();
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposing();
            DatasetDocument document = await LoadDocumentAsync(cancellationToken).ConfigureAwait(false);
            if (document.Labels.Any(label => string.Equals(
                    label.DisplayName,
                    displayLabel.Value,
                    StringComparison.CurrentCultureIgnoreCase)))
            {
                throw new DatasetException(DatasetFailureKind.DuplicateLabel, "A label with this display name already exists.");
            }

            string id = Guid.NewGuid().ToString("N");
            document.Labels.Add(new LabelDocument(id, displayLabel.Value, []));
            DeleteModelDirectory();
            await SaveDocumentAsync(document, cancellationToken).ConfigureAwait(false);
            return new DatasetLabelSummary(id, displayLabel, sampleCount: 0);
        }
        catch (DatasetException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new DatasetException(DatasetFailureKind.StorageFailure, "The local label could not be stored.", exception);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task AddSampleAsync(
        string labelId,
        NormalizedFaceSample sample,
        CancellationToken cancellationToken = default)
    {
        ValidateId(labelId, nameof(labelId));
        ArgumentNullException.ThrowIfNull(sample);
        if (sample.Width != FaceNormalizer.NormalizedWidth || sample.Height != FaceNormalizer.NormalizedHeight)
        {
            throw new ArgumentException("The sample does not use the configured normalization dimensions.", nameof(sample));
        }

        ThrowIfDisposing();
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposing();
            DatasetDocument document = await LoadDocumentAsync(cancellationToken).ConfigureAwait(false);
            LabelDocument label = document.Labels.SingleOrDefault(item => item.Id == labelId)
                ?? throw new DatasetException(DatasetFailureKind.LabelNotFound, "The selected label no longer exists.");
            string sampleId = Guid.NewGuid().ToString("N");
            string labelDirectory = ResolveInsideRoot("samples", labelId);
            Directory.CreateDirectory(labelDirectory);
            string finalPath = ResolveInsideRoot("samples", labelId, $"{sampleId}.png");
            string temporaryPath = $"{finalPath}.{Guid.NewGuid():N}.tmp";

            try
            {
                await File.WriteAllBytesAsync(temporaryPath, sample.PngBytes.ToArray(), cancellationToken)
                    .ConfigureAwait(false);
                File.Move(temporaryPath, finalPath);
                label.SampleIds.Add(sampleId);
                DeleteModelDirectory();
                await SaveDocumentAsync(document, cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                DeleteFileIfPresent(temporaryPath);
                DeleteFileIfPresent(finalPath);
                throw;
            }
        }
        catch (DatasetException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new DatasetException(DatasetFailureKind.StorageFailure, "The normalized sample could not be stored.", exception);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task DeleteLabelAsync(string labelId, CancellationToken cancellationToken = default)
    {
        ValidateId(labelId, nameof(labelId));
        ThrowIfDisposing();
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposing();
            DatasetDocument document = await LoadDocumentAsync(cancellationToken).ConfigureAwait(false);
            LabelDocument? label = document.Labels.SingleOrDefault(item => item.Id == labelId);
            string labelDirectory = ResolveInsideRoot("samples", labelId);
            if (label is null)
            {
                if (Directory.Exists(labelDirectory))
                {
                    DeleteModelDirectory();
                    Directory.Delete(labelDirectory, recursive: true);
                    return;
                }

                throw new DatasetException(DatasetFailureKind.LabelNotFound, "The selected label no longer exists.");
            }

            // Invalidate the model before publishing metadata that removes the
            // label. If saving fails, the old metadata and samples remain
            // consistent and only retraining is required.
            DeleteModelDirectory();
            document.Labels.Remove(label);
            await SaveDocumentAsync(document, cancellationToken).ConfigureAwait(false);

            if (Directory.Exists(labelDirectory))
            {
                Directory.Delete(labelDirectory, recursive: true);
            }
        }
        catch (DatasetException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new DatasetException(DatasetFailureKind.StorageFailure, "The selected local label could not be deleted.", exception);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposing();
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposing();
            cancellationToken.ThrowIfCancellationRequested();
            if (Directory.Exists(RootPath))
            {
                Directory.Delete(RootPath, recursive: true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new DatasetException(DatasetFailureKind.StorageFailure, "Local samples and model could not be deleted.", exception);
        }
        finally
        {
            gate.Release();
        }
    }

    internal async Task<TResult> ExecuteWithTrainingDatasetAsync<TResult>(
        Func<TrainingDataset, CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ThrowIfDisposing();
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposing();
            DatasetDocument document = await LoadDocumentAsync(cancellationToken).ConfigureAwait(false);
            var labels = new List<TrainingLabel>(document.Labels.Count);
            foreach (LabelDocument label in document.Labels)
            {
                var samples = new List<byte[]>(label.SampleIds.Count);
                foreach (string sampleId in label.SampleIds)
                {
                    string samplePath = ResolveInsideRoot("samples", label.Id, $"{sampleId}.png");
                    if (!File.Exists(samplePath))
                    {
                        throw new DatasetException(DatasetFailureKind.MetadataCorrupt, "Dataset metadata references a missing sample.");
                    }

                    samples.Add(await File.ReadAllBytesAsync(samplePath, cancellationToken).ConfigureAwait(false));
                }

                labels.Add(new TrainingLabel(label.Id, DisplayLabel.Create(label.DisplayName), samples));
            }

            return await operation(new TrainingDataset(labels), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.CompareExchange(ref disposalState, 1, 0) != 0)
        {
            await disposalCompletion.Task.ConfigureAwait(false);
            return;
        }

        try
        {
            await gate.WaitAsync().ConfigureAwait(false);
            gate.Release();
            gate.Dispose();
            Volatile.Write(ref disposalState, 2);
            disposalCompletion.TrySetResult();
        }
        catch (Exception exception)
        {
            disposalCompletion.TrySetException(exception);
            throw;
        }
    }

    internal string ResolveInsideRoot(params string[] segments)
    {
        string combined = segments.Aggregate(RootPath, Path.Combine);
        string fullPath = Path.GetFullPath(combined);
        string prefix = RootPath.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new DatasetException(DatasetFailureKind.StorageFailure, "A dataset path escaped the configured local-data root.");
        }

        return fullPath;
    }

    private async Task<DatasetDocument> LoadDocumentAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(MetadataPath))
        {
            return new DatasetDocument(SchemaVersion, []);
        }

        try
        {
            await using FileStream stream = File.OpenRead(MetadataPath);
            DatasetDocument? document = await JsonSerializer.DeserializeAsync<DatasetDocument>(
                stream,
                jsonOptions,
                cancellationToken).ConfigureAwait(false);
            ValidateDocument(document);
            ValidateStoredSamples(document!);
            return document!;
        }
        catch (DatasetException)
        {
            throw;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            throw new DatasetException(DatasetFailureKind.MetadataCorrupt, "Local dataset metadata is unreadable or invalid.", exception);
        }
    }

    private async Task SaveDocumentAsync(DatasetDocument document, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(RootPath);
        string temporaryPath = ResolveInsideRoot($".{MetadataFileName}.{Guid.NewGuid():N}.tmp");
        try
        {
            await using (FileStream stream = new(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await JsonSerializer.SerializeAsync(stream, document, jsonOptions, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            File.Move(temporaryPath, MetadataPath, overwrite: true);
        }
        finally
        {
            DeleteFileIfPresent(temporaryPath);
        }
    }

    private static void ValidateDocument(DatasetDocument? document)
    {
        if (document is null || document.SchemaVersion != SchemaVersion || document.Labels is null)
        {
            throw new DatasetException(DatasetFailureKind.MetadataCorrupt, "Local dataset metadata has an unsupported schema.");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        foreach (LabelDocument label in document.Labels)
        {
            if (!Guid.TryParseExact(label.Id, "N", out _))
            {
                throw new DatasetException(DatasetFailureKind.MetadataCorrupt, "Local dataset metadata contains an invalid label identifier.");
            }

            try
            {
                _ = DisplayLabel.Create(label.DisplayName);
            }
            catch (ArgumentException exception)
            {
                throw new DatasetException(DatasetFailureKind.MetadataCorrupt, "Local dataset metadata contains an invalid display label.", exception);
            }

            if (!ids.Add(label.Id) || !names.Add(label.DisplayName) || label.SampleIds is null)
            {
                throw new DatasetException(DatasetFailureKind.MetadataCorrupt, "Local dataset metadata contains duplicate or invalid labels.");
            }

            var sampleIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (string sampleId in label.SampleIds)
            {
                if (!Guid.TryParseExact(sampleId, "N", out _) || !sampleIds.Add(sampleId))
                {
                    throw new DatasetException(DatasetFailureKind.MetadataCorrupt, "Local dataset metadata contains duplicate samples.");
                }
            }
        }
    }

    private void ValidateStoredSamples(DatasetDocument document)
    {
        foreach (LabelDocument label in document.Labels)
        {
            foreach (string sampleId in label.SampleIds)
            {
                string samplePath = ResolveInsideRoot("samples", label.Id, $"{sampleId}.png");
                if (!File.Exists(samplePath))
                {
                    throw new DatasetException(DatasetFailureKind.MetadataCorrupt, "Local dataset metadata references a missing sample.");
                }
            }
        }
    }

    private void DeleteModelDirectory()
    {
        if (Directory.Exists(ModelPath))
        {
            Directory.Delete(ModelPath, recursive: true);
        }
    }

    private static void ValidateId(string value, string parameterName)
    {
        if (!Guid.TryParseExact(value, "N", out _))
        {
            throw new ArgumentException("Internal identifiers must use the generated GUID format.", parameterName);
        }
    }

    private void ThrowIfDisposing() =>
        ObjectDisposedException.ThrowIf(Volatile.Read(ref disposalState) != 0, this);

    private static void DeleteFileIfPresent(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private sealed record DatasetDocument(int SchemaVersion, List<LabelDocument> Labels);

    private sealed record LabelDocument(string Id, string DisplayName, List<string> SampleIds);
}

internal sealed record TrainingDataset(IReadOnlyList<TrainingLabel> Labels);

internal sealed record TrainingLabel(string InternalId, DisplayLabel DisplayLabel, IReadOnlyList<byte[]> Samples);
