# Face Recognition Studio

[![.NET CI](https://github.com/alaamadii/Face-Recognition/actions/workflows/dotnet.yml/badge.svg)](https://github.com/alaamadii/Face-Recognition/actions/workflows/dotnet.yml)

An educational Windows desktop application for **YMH219 Object-Oriented
Programming** at Fırat University. The finished application will display a
webcam or selected image, mark detected faces, and demonstrate local recognition
against voluntary samples.

**Student:** Alaa Madi

**Student number:** Not yet provided

**Current phase:** PR #05 — Lifecycle, error, and quality hardening

> This is a local classroom demonstration, not an identity-verification,
> surveillance, attendance, access-control, or safety system. Predictions are
> experimental and the application has no liveness detection.

## Status

PR #05 hardens the implemented camera, image, detection, dataset, training, and
recognition workflows. Active UI work is awaited during shutdown, stale results
are rejected, duplicate operations are blocked, storage/model replacement is
retry-safe, and native resources are disposed deterministically. No camera
frame is saved automatically.

| Capability | Status |
|---|---|
| Layered .NET 10 solution | Implemented |
| Responsive Windows Forms interface | Implemented and manually validated |
| PictureBox preview and truthful result/status display | Implemented for camera and local images |
| Core state and operation availability | Implemented and unit tested |
| Native OpenCV and LBPH loading | Compatibility test implemented |
| Camera start/stop and preview | Implemented; real-camera preview still needs hardware validation |
| Local image validation and preview | Implemented and integration tested |
| Offline face detection and rectangles | Implemented and hardware-free tested; real-face visual acceptance pending |
| Voluntary dataset, deletion, and LBPH recognition | Implemented and synthetic-test verified; real-face acceptance not run |
| Cancellation, stale-result prevention, and deterministic shutdown | Implemented and automated-test verified |
| Authentic screenshots | Planned for PR #06 |

## Technology

- C# and .NET 10
- Windows Forms on Windows x64
- OpenCvSharp4.Windows 4.13.0.20261107 (full runtime)
- Haar detection and LBPH recognition implemented locally
- xUnit and GitHub Actions
- System.Text.Json for versioned local metadata

The full OpenCvSharp Windows package is intentional: its native runtime includes
video input and OpenCV contrib modules required by LBPH. The Slim runtime is not
suitable for this project.

## Prerequisites

- Windows 10 or 11, x64
- .NET SDK 10.0.402 (pinned by `global.json`)
- Git
- A webcam only for manual camera-preview validation

No Python, database, cloud API, paid service, GPU, or webcam is needed to build
and run the automated tests.

## Build and test

```powershell
git clone https://github.com/alaamadii/Face-Recognition.git
cd Face-Recognition
dotnet restore FaceRecognition.slnx
dotnet format FaceRecognition.slnx --verify-no-changes --no-restore
dotnet build FaceRecognition.slnx --configuration Release --no-restore
dotnet test FaceRecognition.slnx --configuration Release --no-build
```

Run the application interface:

```powershell
dotnet run --project src/FaceRecognition.App/FaceRecognition.App.csproj
```

## Architecture

```text
FaceRecognition.App (WinForms)
    ├── FaceRecognition.Core
    └── FaceRecognition.Infrastructure ──> FaceRecognition.Core

FaceRecognition.Core.Tests ──> FaceRecognition.Core
FaceRecognition.IntegrationTests ──> Infrastructure + Core
```

Core is platform-independent and must not reference WinForms, `System.Drawing`,
OpenCvSharp, or native resources. Infrastructure owns OpenCV and filesystem
integration. App owns controls, UI-thread dispatch, and presentation.

See [Architecture](docs/ARCHITECTURE.md),
[Requirements](docs/REQUIREMENTS.md), and
[Computer Vision](docs/COMPUTER_VISION.md) for the planned design.

## User workflow

On **Tanıma**, choose **Kamerayı Başlat** for a visible camera preview, stop it with
**Kamerayı Durdur**, or choose **Görüntü Seç** to load a local `.jpg`, `.jpeg`,
`.png`, or `.bmp` file up to 25 MiB. **Önizlemeyi Temizle** releases the current
display. Detection rectangles and experimental recognition values update when
their local models are available.

The implemented workflow is:

1. Add clear, voluntary local samples under a label and give informed consent.
2. Train a local LBPH model after dataset validation.
3. Start the visible camera preview or select a local image.
4. Review face rectangles, experimental labels, and LBPH distance values.
5. Stop the camera and delete local samples/model when finished.

Source input, detection, voluntary sample management, deletion, training, and
experimental recognition are implemented through PR #04 and hardened in PR #05.

## Private data

Photographs, labels, camera captures, and trained models remain in ignored
`local-data/` storage. Never commit them. Only use your own face or samples from
informed volunteers. See [Security and Privacy](docs/SECURITY_PRIVACY.md).

## Known limitations

- The camera service is implemented, but the available test machine could not
  open its default camera; a successful live hardware preview is not yet recorded.
- Image file decoding is automated-test verified; interactive file selection
  still needs a final human acceptance check.
- The Haar detector can miss faces or produce false positives; no detection
  accuracy claim has been established.
- The provisional Unknown threshold is unevaluated and is not an accuracy claim.
- Real two-person recognition and Unknown-person acceptance have not been run.
- Green rectangles are experimental face-like regions, not identities.
- LBPH quality will depend on lighting, pose, camera, and sample diversity.
- There is no liveness or spoof detection.

## Documentation

- [Requirements](docs/REQUIREMENTS.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Computer vision design](docs/COMPUTER_VISION.md)
- [Development journal](docs/DEVELOPMENT.md)
- [Architecture decisions](docs/DECISIONS.md)
- [Testing](docs/TESTING.md)
- [Security and privacy](docs/SECURITY_PRIVACY.md)
- [User guide](docs/USER_GUIDE.md)
- [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Roadmap](docs/ROADMAP.md)
- [Submission checklist](docs/SUBMISSION_CHECKLIST.md)
