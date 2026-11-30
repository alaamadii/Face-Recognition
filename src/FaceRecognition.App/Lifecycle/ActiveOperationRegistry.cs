namespace FaceRecognition.App.Lifecycle;

/// <summary>
/// Tracks user-interface operations so shutdown can stop accepting new work and
/// await every operation that already owns application services.
/// </summary>
internal sealed class ActiveOperationRegistry
{
    private readonly object syncRoot = new();
    private readonly HashSet<string> activeKeys = new(StringComparer.Ordinal);
    private TaskCompletionSource? idleCompletion;
    private bool accepting = true;

    public OperationLease? TryBegin(string operationKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operationKey);

        lock (syncRoot)
        {
            if (!accepting || !activeKeys.Add(operationKey))
            {
                return null;
            }

            idleCompletion ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            return new OperationLease(this, operationKey);
        }
    }

    public Task StopAcceptingAndWaitAsync()
    {
        lock (syncRoot)
        {
            accepting = false;
            return activeKeys.Count == 0 ? Task.CompletedTask : idleCompletion!.Task;
        }
    }

    private void Complete(string operationKey)
    {
        TaskCompletionSource? completion = null;
        lock (syncRoot)
        {
            if (!activeKeys.Remove(operationKey))
            {
                return;
            }

            if (activeKeys.Count == 0)
            {
                completion = idleCompletion;
                idleCompletion = null;
            }
        }

        completion?.TrySetResult();
    }

    internal sealed class OperationLease : IDisposable
    {
        private ActiveOperationRegistry? owner;
        private readonly string operationKey;

        internal OperationLease(ActiveOperationRegistry owner, string operationKey)
        {
            this.owner = owner;
            this.operationKey = operationKey;
        }

        public void Dispose() => Interlocked.Exchange(ref owner, null)?.Complete(operationKey);
    }
}
