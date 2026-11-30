using FaceRecognition.App.Lifecycle;

namespace FaceRecognition.IntegrationTests.Lifecycle;

public sealed class LatestOperationTrackerTests
{
    [Fact]
    public void NewTicket_InvalidatesEveryEarlierResult()
    {
        var tracker = new LatestOperationTracker();
        long stale = tracker.Begin();
        long current = tracker.Begin();

        Assert.False(tracker.IsCurrent(stale));
        Assert.True(tracker.IsCurrent(current));

        tracker.Invalidate();
        Assert.False(tracker.IsCurrent(current));
    }
}
