# Face Recognition Studio

[![.NET CI](https://github.com/alaamadii/Face-Recognition/actions/workflows/dotnet.yml/badge.svg)](https://github.com/alaamadii/Face-Recognition/actions/workflows/dotnet.yml)

An educational Windows Forms application for **YMH219 Object-Oriented
Programming** at Fırat University. It demonstrates local camera/image input,
Haar face detection, and experimental LBPH recognition using voluntary samples.

**Student:** Alaa Madi

**Student number:** Not provided

**Repository license:** No owner decision supplied

**Submission status:** implementation complete; specified physical-camera and
real-person acceptance checks remain **Not run**.

> This is not identity verification, surveillance, attendance, access control,
> or a safety system. A rectangle is a face-like detection. An LBPH label is an
> experimental prediction, and LBPH distance is not probability or confidence.

## Final status

| Capability | Evidence |
|---|---|
| Layered .NET 10 Windows solution | Release build and boundary audit |
| WinForms PictureBox interface | Implemented; launch/navigation/resize/keyboard checks passed |
| Camera and selected-image input | Implemented and hardware-free tested; successful physical preview Not run |
| Offline Haar detection and rectangles | Implemented; cascade/checksum/region/overlay tests passed; positive real-face check Not run |
| Voluntary dataset and deletion | Implemented; generated-ID storage, invalidation, deletion, and reset tests passed |
| Local LBPH training and Known/Unknown output | Implemented and synthetic-pattern tested; real two-person/Unknown evaluation Not run |
| Cancellation, stale-result prevention, and shutdown | Automated lifecycle tests passed |
| Authentic screenshots | Three reviewed Release-window captures included |
| Private runtime data | No generated sample, label, metadata, capture, or model tracked |

## Screenshots

These images prove that the real Release application launches and presents
truthful empty/idle states. They do **not** prove camera operation, real-face
detection, recognition accuracy, or threshold quality.

![Recognition view in truthful idle state](docs/screenshots/recognition-idle.png)

![Empty voluntary dataset view](docs/screenshots/dataset-empty.png)

![Local-processing information view](docs/screenshots/settings-local-processing.png)

Detailed captions are in [docs/screenshots/README.md](docs/screenshots/README.md).

## Technology and architecture

- C# and .NET 10 (global.json pins SDK 10.0.402)
- Windows Forms on Windows x64
- OpenCvSharp4.Windows 4.13.0.20261107, full runtime
- Offline Haar cascade detection and local LBPH recognition
- xUnit and Windows GitHub Actions
- Ignored local JSON/sample/model storage; no database or cloud service

    FaceRecognition.App (WinForms)
        ├── FaceRecognition.Core
        └── FaceRecognition.Infrastructure ──> FaceRecognition.Core

    FaceRecognition.Core.Tests ──> FaceRecognition.Core
    FaceRecognition.IntegrationTests ──> Infrastructure + Core

Core is platform-independent and contains domain models, contracts, validation,
and state. Infrastructure owns OpenCV, camera, decoding, training, recognition,
and local storage. App owns WinForms controls, UI-thread dispatch, composition,
and presentation.

## Build, test, and run

Prerequisites are Windows 10/11 x64, Git, and .NET SDK 10.0.402. A webcam is
needed only for the separate hardware acceptance session.

    git clone https://github.com/alaamadii/Face-Recognition.git
    cd Face-Recognition
    dotnet restore FaceRecognition.slnx
    dotnet format FaceRecognition.slnx --verify-no-changes --no-restore
    dotnet build FaceRecognition.slnx --configuration Release --no-restore
    dotnet test FaceRecognition.slnx --configuration Release --no-build
    dotnet run --project src/FaceRecognition.App/FaceRecognition.App.csproj --configuration Release

No Python, paid service, GPU, database, private image, network service, or
physical camera is needed for the automated tests.

## Demonstration workflow

1. Launch the Release application and explain the truthful idle **Tanıma** view.
2. In **Veri Seti**, add only owned or informed-volunteer images and confirm
   consent. Each enrollment image must contain exactly one detected face.
3. Create at least two labels and train the local LBPH model.
4. Return to **Tanıma**, explicitly start camera 0 or choose a supported local
   image, then discuss rectangles, experimental labels, and raw LBPH distance.
5. Stop capture and use **Seçili Etiketi Sil** or **Yerel Veriyi Sıfırla** to
   remove local samples and the trained model.

Photographs, normalized crops, labels, and models remain under ignored
local-data/. Original images and camera frames are not saved automatically.

## Known limitations

- Successful physical-camera preview and repeated hardware start/stop are Not run.
- Positive real-face and real multi-face visual checks are Not run.
- Real-person enrollment, two-person recognition, Unknown-person rejection,
  camera recognition, and threshold evaluation are Not run.
- The threshold 70.0 is provisional and unevaluated.
- Haar may miss faces or return false positives; LBPH is sensitive to pose,
  lighting, alignment, resolution, and dataset balance.
- No accuracy, false-match, timing, coverage, liveness, or spoof-resistance
  claim is made.
- Student number and repository license decision remain unresolved.

## Documentation

- [Final submission overview](docs/FINAL_SUBMISSION.md)
- [Requirements and traceability](docs/REQUIREMENTS.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Computer vision](docs/COMPUTER_VISION.md)
- [Testing evidence](docs/TESTING.md)
- [Security and privacy](docs/SECURITY_PRIVACY.md)
- [User guide](docs/USER_GUIDE.md)
- [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Decisions](docs/DECISIONS.md)
- [Development journal](docs/DEVELOPMENT.md)
- [Roadmap](docs/ROADMAP.md)
- [Submission checklist](docs/SUBMISSION_CHECKLIST.md)
