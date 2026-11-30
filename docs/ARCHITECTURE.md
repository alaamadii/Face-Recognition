# Architecture

## 1. System context

```mermaid
flowchart LR
    U[Student or informed volunteer] -->|visible actions| A[Face Recognition Studio]
    A --> C[Local webcam]
    A --> F[User-selected local images]
    A --> D[(Ignored local-data directory)]
    A -. no upload .-> X[No cloud or remote service]
```

The application is a single-user desktop process. The camera and user-selected
files are external inputs; voluntary samples and the trained model remain local.

## 2. Layers and dependencies

```mermaid
flowchart TB
    App[FaceRecognition.App<br/>net10.0-windows<br/>WinForms + composition]
    Infra[FaceRecognition.Infrastructure<br/>net10.0-windows<br/>OpenCV + filesystem]
    Core[FaceRecognition.Core<br/>net10.0<br/>domain + contracts + state]
    CoreTests[Core.Tests<br/>deterministic]
    Integration[IntegrationTests<br/>Windows/native, no camera in CI]

    App --> Core
    App --> Infra
    Infra --> Core
    CoreTests --> Core
    Integration --> Infra
    Integration --> Core
```

Core cannot expose `Mat`, `Bitmap`, WinForms controls, native handles, paths, or
other infrastructure concerns. Infrastructure converts between OpenCV objects
and Core-owned results. App converts presentation images and updates controls.

## 3. Responsibilities

| Component | Responsibility | Status |
|---|---|---|
| MainForm | Responsive recognition view, navigation, commands, UI dispatch, status, preview ownership, coordinated shutdown | Implemented and hardened |
| MetricCard | Repeated accessible result/status presentation | Implemented |
| Dataset view | Consent, label/sample management, training, deletion/reset | Implemented |
| Settings view | Truthful local camera/model/storage information | Implemented as informational view |
| ApplicationState | Valid high-level operation transitions | Implemented |
| ApplicationCapabilities | UI-independent valid-command mapping | Implemented and tested |
| CameraService | Open/read/stop camera and own VideoCapture/capture worker | Implemented and hardware-free tested |
| ImageService | Validate/decode user-selected images | Implemented and integration tested |
| FaceDetectionService | Decode previews, preprocess, load cascade, and return all bounded face regions | Implemented and integration tested |
| LbphRecognitionService | Normalize face ROIs and return Known/Unknown plus distance | Implemented and integration tested |
| DatasetStore | Generated-ID local metadata, samples, invalidation, deletion | Implemented and integration tested |
| EnrollmentService | Require exactly one detection and normalize the crop | Implemented and integration tested |
| LbphTrainingService | Validate and train/save local LBPH model | Implemented and integration tested |
| ActiveOperationRegistry | Reject duplicate logical UI work and let shutdown await active operations | Implemented and tested |
| LatestOperationTracker | Reject results from superseded source and dataset requests | Implemented and tested |

`ICameraService` exists in Core because App consumes it and Infrastructure
implements it. The concrete image service stays in Infrastructure until another
consumer requires a Core-facing contract.

### Implemented presentation structure

```mermaid
flowchart LR
    Sidebar[Turkish navigation] --> Host[MainForm page host]
    Host --> Recognition[Recognition workspace]
    Host --> Dataset[Consent-gated Dataset view]
    Host --> Settings[Local processing information]
    Recognition --> Actions[Start / Stop / Select / Clear]
    Recognition --> Preview[PictureBox preview owner]
    Recognition --> Metrics[MetricCard status and results]
    Recognition --> Feedback[Operation/error feedback]
    State[ApplicationState] --> Capabilities[ApplicationCapabilities]
    Capabilities --> Actions
```

The form uses WinForms layout containers and font-based autoscaling. It owns and
disposes every PictureBox bitmap when replaced, cleared, or closed. Camera
events carry immutable copied PNG bytes and dimensions. MainForm retains only
the latest pending frame, posts one UI-thread callback, and drops superseded
frames so capture cannot build an unbounded UI queue.

PR #03 extends that boundary with `IFaceDetectionService`. Infrastructure
decodes the managed payload, converts it to grayscale, equalizes the histogram,
and runs the native classifier away from the UI thread. Core exposes only
`FaceRegion` and `FaceDetectionResult`. App creates the presentation bitmap,
draws all green rectangles, and transfers ownership to PictureBox on the UI
thread.

The live path uses a bounded channel with capacity one and `DropOldest` mode:

```mermaid
flowchart LR
    Capture[Camera worker] -->|managed PreviewFrame| Latest[Latest-frame channel\ncapacity 1]
    Latest --> Detect[Infrastructure detection worker]
    Detect --> Result[FaceDetectionResult]
    Result --> Render[App overlay renderer]
    Render -->|single awaited dispatch| UI[PictureBox + region count]
```

Stop and form close first prevent new frames, cancel the detection session,
await its worker, then dispose the classifier and presentation image.

PR #05 adds two App-owned lifecycle boundaries. Named operation leases reject a
duplicate command and allow shutdown to await work that already owns services.
Monotonic source/dataset tickets make delayed results disposable rather than
allowing them to overwrite a newer screen state.

## 4. Implemented recognition sequence

```mermaid
sequenceDiagram
    actor User
    participant UI as MainForm
    participant Camera as CameraService
    participant Detect as FaceDetectionService
    participant Recognize as FaceRecognitionService

    User->>UI: Start Camera
    UI->>Camera: StartAsync(cameraIndex, token)
    loop while active
        Camera-->>UI: Owned frame
        UI->>Detect: Detect(frame)
        Detect-->>UI: Face regions
        UI->>Recognize: Predict(normalized face)
        Recognize-->>UI: label or Unknown + distance
        UI->>UI: render frame and overlays on UI thread
    end
    User->>UI: Stop Camera
    UI->>Camera: StopAsync()
    Camera->>Camera: cancel, await loop, release capture
```

## 5. State transitions

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> CameraStarting: start requested
    CameraStarting --> CameraActive: open succeeded
    CameraStarting --> Idle: cancelled/stopped
    CameraActive --> Idle: stop/close
    Idle --> ImageLoading: image selected
    ImageLoading --> ImageLoaded: decode succeeded
    ImageLoading --> Idle: cancelled/recovered
    ImageLoading --> Faulted: failure
    ImageLoaded --> ImageLoading: replace image
    ImageLoaded --> CameraStarting: start camera
    ImageLoaded --> Idle: clear
    Idle --> Training: train requested
    ImageLoaded --> Training: clear preview and train
    Training --> Idle: complete/cancel/fail recovery
    Idle --> Faulted: failure
    CameraStarting --> Faulted: failure
    CameraActive --> Faulted: failure
    ImageLoaded --> Faulted: failure
    Faulted --> Idle: acknowledge/recover
```

`ApplicationState` implements these transitions without UI or hardware.
`ApplicationCapabilities` maps every mode, including ImageLoading, to Start,
Stop, Select, and Clear availability; MainForm applies that mapping to controls.

## 6. Native resource lifecycle

```mermaid
flowchart TD
    Start[User starts camera] --> Create[Create cancellation source + VideoCapture]
    Create --> Open{Camera opened?}
    Open -->|no| DisposeFail[Dispose capture/source and report error]
    Open -->|yes| Loop[Capture and process frames]
    Loop --> Replace[Clone/transfer frame; dispose previous frame]
    Replace --> Loop
    Loop -->|stop, error, form close| Cancel[Cancel and await worker]
    Cancel --> Release[Release VideoCapture, Mats, bitmaps, token source]
    Release --> Idle[Return to Idle]
```

Ownership must be explicit. A service never returns an OpenCV object through a
Core contract. When App replaces a PictureBox image, it disposes the previous
bitmap after detaching it.

Shutdown order is: stop accepting UI operations, cancel the form lifetime,
await registered operations, stop and await the camera pipeline, detach camera
events, dispose camera capture, dispose the cached LBPH recognizer, dispose the
Haar classifier, dispose the dataset serialization gate, dispose the form
cancellation source, and finally release the PictureBox image.

## 7. Error handling

- Expected failures become typed results or documented exceptions at the
  infrastructure boundary.
- App shows concise actions such as “Camera 0 is unavailable or already in use.”
- Diagnostic exceptions are retained for logs/debugging without exposing sample
  names or paths unnecessarily.
- Partially created native resources are disposed in `finally`/`using` paths.
- Invalid or missing models yield “model unavailable”; they do not silently
  label a face.
- Recognition failures retain their exception chain for debugger diagnostics
  while the UI continues showing face detection without a claimed identity.
- Local images are limited to `.jpg`, `.jpeg`, `.png`, and `.bmp`, are rejected
  when empty or over 25 MiB, and must decode successfully before display.

## 8. Storage boundary

`assets/models/` is for reviewed, distributable detector assets only.
`local-data/` is ignored and will hold samples, label metadata, and trained
models. PR #04 uses generated IDs rather than display labels in paths:

```text
local-data/
├── dataset.json
├── samples/<label-guid>/<sample-guid>.png
└── model/
    ├── lbph.yml
    └── model.json
```

Only normalized 100 × 100 grayscale crops are stored. Dataset JSON writes use a
same-directory temporary file and replacement. Training is serialized with
dataset mutations, and model files are prepared in a temporary directory before
an old-model backup/replacement/rollback sequence. Dataset mutations invalidate
the model. Label deletion publishes consistent metadata before removing crops
and can retry orphan cleanup. Reset removes the entire configured root after
containment validation.

## 9. Design approach

The architecture applies dependency inversion at the native boundary, immutable
result/state models, explicit state transitions, and deterministic disposal.
There is no database, mediator, event bus, generic repository, or elaborate DI
container because the application does not need them.

## 10. Final boundary and ownership audit

Reviewed on 2026-11-30. Project references still point App and Infrastructure
toward Core only. Core contains no WinForms, System.Drawing, OpenCvSharp,
filesystem, JSON, path, or native dependency. Nullable reference types,
implicit usings, deterministic builds, and warnings-as-errors remain enabled.

Camera, image, detection, training, and recognition work remains asynchronous.
App marshals presentation updates to the UI thread, rejects duplicate/stale
operations, and awaits active operations before disposal. Recognition/model
failure preserves Haar detection. Dataset paths are generated and containment
checked below local-data; display labels never become paths; mutations
invalidate the model; selected-label deletion and complete reset remain
available.

This audit establishes implementation structure and ownership, not physical
camera behavior, real-person recognition quality, or threshold quality.
