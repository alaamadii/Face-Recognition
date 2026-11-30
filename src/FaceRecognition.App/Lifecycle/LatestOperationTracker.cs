namespace FaceRecognition.App.Lifecycle;

/// <summary>Issues monotonic tickets so delayed results cannot replace newer UI state.</summary>
internal sealed class LatestOperationTracker
{
    private long latestTicket;

    public long Begin() => Interlocked.Increment(ref latestTicket);

    public void Invalidate() => _ = Begin();

    public bool IsCurrent(long ticket) => Volatile.Read(ref latestTicket) == ticket;
}
