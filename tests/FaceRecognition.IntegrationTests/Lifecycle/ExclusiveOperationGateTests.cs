using FaceRecognition.Infrastructure.Lifecycle;

namespace FaceRecognition.IntegrationTests.Lifecycle;

public sealed class ExclusiveOperationGateTests
{
    [Fact]
    public void Enter_RejectsDuplicateAndAllowsLaterOperationAfterRelease()
    {
        var gate = new ExclusiveOperationGate();
        IDisposable first = gate.Enter(static () => new InvalidOperationException("duplicate"));

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => gate.Enter(static () => new InvalidOperationException("duplicate")));

        Assert.Equal("duplicate", error.Message);
        first.Dispose();
        using IDisposable second = gate.Enter(static () => new InvalidOperationException("duplicate"));
    }
}
