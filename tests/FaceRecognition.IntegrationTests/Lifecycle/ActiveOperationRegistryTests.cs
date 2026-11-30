using FaceRecognition.App.Lifecycle;

namespace FaceRecognition.IntegrationTests.Lifecycle;

public sealed class ActiveOperationRegistryTests
{
    [Fact]
    public void TryBegin_RejectsDuplicateUntilOriginalOperationCompletes()
    {
        var registry = new ActiveOperationRegistry();
        using ActiveOperationRegistry.OperationLease? first = registry.TryBegin("training");

        ActiveOperationRegistry.OperationLease? duplicate = registry.TryBegin("training");

        Assert.NotNull(first);
        Assert.Null(duplicate);
    }

    [Fact]
    public async Task StopAcceptingAndWaitAsync_WaitsForActiveWorkAndRejectsNewWork()
    {
        var registry = new ActiveOperationRegistry();
        ActiveOperationRegistry.OperationLease? operation = registry.TryBegin("image-load");
        Assert.NotNull(operation);

        Task shutdown = registry.StopAcceptingAndWaitAsync();
        Assert.False(shutdown.IsCompleted);
        Assert.Null(registry.TryBegin("camera-start"));

        operation.Dispose();
        await shutdown;
    }
}
