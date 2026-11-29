namespace FaceRecognition.Core.Models;

public sealed class DatasetSnapshot
{
    public DatasetSnapshot(IEnumerable<DatasetLabelSummary> labels, bool hasTrainedModel)
    {
        ArgumentNullException.ThrowIfNull(labels);
        Labels = Array.AsReadOnly(labels.ToArray());
        HasTrainedModel = hasTrainedModel;
    }

    public IReadOnlyList<DatasetLabelSummary> Labels { get; }

    public bool HasTrainedModel { get; }

    public int TotalSampleCount => Labels.Sum(static label => label.SampleCount);
}
