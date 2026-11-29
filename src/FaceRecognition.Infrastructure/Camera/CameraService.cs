using FaceRecognition.Core.Interfaces;
using FaceRecognition.Core.Models;
using OpenCvSharp;

namespace FaceRecognition.Infrastructure.Camera;

public sealed class CameraService : ICameraService
{
    private readonly ICameraCaptureFactory captureFactory;
    private readonly SemaphoreSlim lifecycleGate = new(1, 1);
    private readonly object stateLock = new();
    private CancellationTokenSource? sessionCancellation;
    private Task? captureTask;
    private bool disposed;

    public CameraService()
        : this(new OpenCvCameraCaptureFactory())
    {
    }

    internal CameraService(ICameraCaptureFactory captureFactory)
    {
        this.captureFactory = captureFactory ?? throw new ArgumentNullException(nameof(captureFactory));
    }

    public event EventHandler<CameraFrameEventArgs>? FrameReady;

    public event EventHandler<CameraFaultedEventArgs>? Faulted;

    public bool IsRunning
    {
        get
        {
            lock (stateLock)
            {
                return captureTask is { IsCompleted: false };
            }
        }
    }

    public async Task StartAsync(int cameraIndex, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cameraIndex);
        await lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);

            lock (stateLock)
            {
                if (captureTask is not null)
                {
                    throw new InvalidOperationException("A camera session is already active or awaiting cleanup.");
                }
            }

            ICameraCapture capture = captureFactory.Create();
            bool opened;

            try
            {
                opened = await Task.Run(() => capture.Open(cameraIndex), cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
            }
            catch
            {
                capture.Dispose();
                throw;
            }

            if (!opened || !capture.IsOpened)
            {
                capture.Dispose();
                throw new CameraException(
                    CameraFailureKind.OpenFailed,
                    $"Camera index {cameraIndex} could not be opened.");
            }

            var cancellation = new CancellationTokenSource();
            Task loopTask = Task.Run(
                () => CaptureLoopAsync(capture, cancellation.Token),
                CancellationToken.None);

            lock (stateLock)
            {
                sessionCancellation = cancellation;
                captureTask = loopTask;
            }
        }
        finally
        {
            lifecycleGate.Release();
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        await lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            CancellationTokenSource? cancellation;
            Task? runningTask;

            lock (stateLock)
            {
                cancellation = sessionCancellation;
                runningTask = captureTask;
            }

            if (runningTask is null)
            {
                return;
            }

            cancellation?.Cancel();
            await runningTask.ConfigureAwait(false);

            lock (stateLock)
            {
                if (ReferenceEquals(captureTask, runningTask))
                {
                    captureTask = null;
                    sessionCancellation = null;
                }
            }

            cancellation?.Dispose();
        }
        finally
        {
            lifecycleGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        await StopAsync().ConfigureAwait(false);
        disposed = true;
        lifecycleGate.Dispose();
    }

    private async Task CaptureLoopAsync(ICameraCapture capture, CancellationToken cancellationToken)
    {
        CameraException? failure = null;

        try
        {
            using var nativeFrame = new Mat();

            while (!cancellationToken.IsCancellationRequested)
            {
                if (!capture.Read(nativeFrame) || nativeFrame.Empty())
                {
                    throw new CameraException(
                        CameraFailureKind.FrameReadFailed,
                        "The camera stopped returning readable frames.");
                }

                Cv2.ImEncode(".png", nativeFrame, out byte[] encodedFrame);
                var previewFrame = new PreviewFrame(encodedFrame, nativeFrame.Width, nativeFrame.Height);
                FrameReady?.Invoke(this, new CameraFrameEventArgs(previewFrame));

                await Task.Yield();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Expected cooperative shutdown.
        }
        catch (CameraException exception)
        {
            failure = exception;
        }
        catch (Exception exception)
        {
            failure = new CameraException(
                CameraFailureKind.Unexpected,
                "An unexpected camera capture failure occurred.",
                exception);
        }
        finally
        {
            capture.Dispose();
        }

        if (failure is not null)
        {
            Faulted?.Invoke(this, new CameraFaultedEventArgs(failure));
        }
    }
}
