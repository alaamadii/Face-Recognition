namespace FaceRecognition.Infrastructure.Lifecycle;

internal sealed class ExclusiveOperationGate
{
    private int active;

    public IDisposable Enter(Func<Exception> duplicateExceptionFactory)
    {
        ArgumentNullException.ThrowIfNull(duplicateExceptionFactory);
        if (Interlocked.CompareExchange(ref active, 1, 0) != 0)
        {
            throw duplicateExceptionFactory();
        }

        return new Lease(this);
    }

    private sealed class Lease(ExclusiveOperationGate owner) : IDisposable
    {
        private ExclusiveOperationGate? owner = owner;

        public void Dispose()
        {
            ExclusiveOperationGate? current = Interlocked.Exchange(ref owner, null);
            if (current is not null)
            {
                Volatile.Write(ref current.active, 0);
            }
        }
    }
}
