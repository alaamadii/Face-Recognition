using FaceRecognition.Core.States;

namespace FaceRecognition.Core.Tests.States;

public sealed class ApplicationStateTests
{
    [Fact]
    public void IdleState_IsNotCameraActive()
    {
        Assert.Equal(ApplicationMode.Idle, ApplicationState.Idle.Mode);
        Assert.False(ApplicationState.Idle.IsCameraActive);
    }

    [Fact]
    public void CameraLifecycle_UsesValidTransitions()
    {
        ApplicationState starting = ApplicationState.Idle.TransitionTo(ApplicationMode.CameraStarting);
        ApplicationState active = starting.TransitionTo(ApplicationMode.CameraActive);
        ApplicationState stopped = active.TransitionTo(ApplicationMode.Idle);

        Assert.True(starting.IsCameraActive);
        Assert.True(active.IsCameraActive);
        Assert.Equal(ApplicationMode.Idle, stopped.Mode);
    }

    [Fact]
    public void ConflictingImageLoad_IsRejectedWhileCameraIsActive()
    {
        ApplicationState active = ApplicationState.Idle
            .TransitionTo(ApplicationMode.CameraStarting)
            .TransitionTo(ApplicationMode.CameraActive);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => active.TransitionTo(ApplicationMode.ImageLoaded));

        Assert.Contains("CameraActive", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FaultedState_RequiresMessage()
    {
        Assert.Throws<ArgumentException>(
            () => ApplicationState.Idle.TransitionTo(ApplicationMode.Faulted, "  "));
    }

    [Fact]
    public void FaultMessage_IsTrimmedAndCanBeCleared()
    {
        ApplicationState faulted = ApplicationState.Idle
            .TransitionTo(ApplicationMode.Faulted, "  Camera unavailable.  ");
        ApplicationState recovered = faulted.TransitionTo(ApplicationMode.Idle);

        Assert.Equal("Camera unavailable.", faulted.Message);
        Assert.Null(recovered.Message);
    }

    [Fact]
    public void ImageLifecycle_LoadsReplacesAndClears()
    {
        ApplicationState loading = ApplicationState.Idle.TransitionTo(ApplicationMode.ImageLoading);
        ApplicationState loaded = loading.TransitionTo(ApplicationMode.ImageLoaded);
        ApplicationState replacing = loaded.TransitionTo(ApplicationMode.ImageLoading);
        ApplicationState replaced = replacing.TransitionTo(ApplicationMode.ImageLoaded);
        ApplicationState cleared = replaced.TransitionTo(ApplicationMode.Idle);

        Assert.Equal(ApplicationMode.ImageLoading, loading.Mode);
        Assert.Equal(ApplicationMode.ImageLoaded, loaded.Mode);
        Assert.Equal(ApplicationMode.ImageLoading, replacing.Mode);
        Assert.Equal(ApplicationMode.ImageLoaded, replaced.Mode);
        Assert.Equal(ApplicationMode.Idle, cleared.Mode);
    }

    [Fact]
    public void TrainingLifecycle_ReturnsToIdle()
    {
        ApplicationState training = ApplicationState.Idle.TransitionTo(ApplicationMode.Training);
        ApplicationState idle = training.TransitionTo(ApplicationMode.Idle);

        Assert.Equal(ApplicationMode.Training, training.Mode);
        Assert.Equal(ApplicationMode.Idle, idle.Mode);
    }

    [Fact]
    public void CancelledBusyOperations_ReturnToIdleCapabilities()
    {
        ApplicationState cancelledImageLoad = ApplicationState.Idle
            .TransitionTo(ApplicationMode.ImageLoading)
            .TransitionTo(ApplicationMode.Idle);
        ApplicationState cancelledTraining = ApplicationState.Idle
            .TransitionTo(ApplicationMode.Training)
            .TransitionTo(ApplicationMode.Idle);

        Assert.Equal(ApplicationCapabilities.From(ApplicationState.Idle), ApplicationCapabilities.From(cancelledImageLoad));
        Assert.Equal(ApplicationCapabilities.From(ApplicationState.Idle), ApplicationCapabilities.From(cancelledTraining));
    }
}
