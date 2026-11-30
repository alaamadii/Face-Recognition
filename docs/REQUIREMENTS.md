# Software Requirements Specification

## 1. Purpose and scope

Face Recognition Studio is a local Windows desktop demonstration for YMH219.
It will display camera or image input, detect and mark faces, and predict labels
from a small voluntary local dataset. It is not a production biometric system.

The final implementation includes duplicate-operation guards, stale-result
rejection, cancellation-aware shutdown, retry-safe deletion, and deterministic
disposal. Status values distinguish automated evidence, manual evidence,
hardware-dependent checks, and checks that remain unverified.

## 2. Actors and scenarios

The single actor is a student or informed volunteer operating the application
in the foreground.

- **S-01 Camera demonstration:** the user starts a visible camera, observes face
  rectangles/results, and stops it.
- **S-02 Image demonstration:** the user selects a supported local image and
  reviews all detected faces.
- **S-03 Dataset preparation:** the user explicitly adds voluntary samples under
  at least two labels and trains a local model.
- **S-04 Data removal:** the user removes samples and the trained local model.
- **S-05 Recovery:** the user receives an understandable message when the
  camera, image, cascade, or trained model is unavailable.

## 3. Functional requirements

| ID | Requirement | Acceptance criterion | Current status |
|---|---|---|---|
| FR-001 | Display a webcam frame or selected image in a PictureBox. | Foreground preview visibly matches the chosen source. | Implemented and automated-test verified for generated images; physical-camera preview hardware-dependent and Not run |
| FR-002 | Detect every visible face and draw rectangles. | A verified image with multiple faces shows one rectangle per detected face. | Implemented and automated-test verified for returned regions/overlays; real-face and real multi-face visual acceptance Not run |
| FR-003 | Recognize at least two voluntary labels. | A locally trained model accepts two valid classes and produces experimental predictions. | Implemented and synthetic-pattern automated-test verified; real two-person acceptance Not run |
| FR-004 | Display predicted label and score where available. | Each prediction shows a label and LBPH distance clearly identified as distance. | Implemented PR #04; per-face overlays plus single/multiple summaries |
| FR-005 | Provide Camera Start. | User action opens an available camera once and shows active state. | Implemented and service-test verified; successful physical open hardware-dependent and Not run |
| FR-006 | Provide Camera Stop. | Stop ends capture and releases native resources without closing the app. | Implemented and lifecycle/disposal-test verified; repeated hardware stop Not run |
| FR-007 | Provide Select Image. | Supported image selection stops conflicting capture and displays the image. | Implemented and integration-test verified; final interactive file-dialog display Not run |
| FR-008 | Show understandable camera/model errors. | Missing/busy camera and missing/invalid model produce actionable feedback without a crash. | Typed camera/image/cascade/dataset/LBPH failures and Turkish recovery messages implemented and tested through PR #05 |
| FR-009 | Use a C# OpenCV library. | Full OpenCvSharp Windows runtime loads in an automated smoke test. | Implemented; camera, decoding, cascade, and LBPH binding tests use OpenCvSharp |
| FR-010 | Use Windows Forms and PictureBox. | Application is WinForms; the recognition screen uses PictureBox. | Implemented and manually verified PR #01 |
| FR-011 | Clear the preview. | Clear returns to a safe idle display and disposes the prior image. | Implemented PR #02; camera-fault recovery manually verified |
| FR-012 | Manage voluntary samples explicitly. | Add/delete actions require user choice; no background collection occurs. | Implemented PR #04 with consent confirmation and normalized crops only |
| FR-013 | Delete local biometric state. | User can remove samples, metadata, and trained model with confirmation. | Implemented; retry-safe label deletion and full reset tested through PR #05 |
| FR-014 | Prevent conflicting operations. | Camera/image/training commands are enabled only in valid states. | State mapping, duplicate-operation rejection, serialized training/mutation, and stale-result rejection tested through PR #05 |

## 4. Non-functional requirements

| ID | Requirement | Verification |
|---|---|---|
| NFR-001 | UI remains responsive during capture/training. | Bounded pipeline, cancellation/stale-work tests, and visible non-camera responsiveness check; physical-camera check pending. |
| NFR-002 | Native resources are disposed deterministically. | Integration tests cover active shutdown and idempotent disposal; repeated physical-camera check pending. |
| NFR-003 | Application targets Windows x64 and .NET 10. | Project inspection and Release build. |
| NFR-004 | Core remains independent of UI/OpenCV. | Project-reference inspection and automated build. |
| NFR-005 | CI does not require camera or private data. | Windows GitHub Actions run. |
| NFR-006 | Errors are actionable and do not disclose private data. | Unit/manual error scenarios. |
| NFR-007 | Dependencies and SDK versions are pinned. | `global.json` and `Directory.Packages.props`. |
| NFR-008 | Documentation distinguishes plans from evidence. | Documentation review in every PR. |

## 5. Privacy and security requirements

| ID | Requirement |
|---|---|
| SEC-001 | Camera starts only after a visible user action and active state is visible. |
| SEC-002 | Images, labels, captures, and trained models remain local and Git-ignored. |
| SEC-003 | Samples require informed voluntary participation. |
| SEC-004 | Users can delete stored samples and models. |
| SEC-005 | No network transmission, telemetry, scraping, or remote identification. |
| SEC-006 | Results are experimental; distance is not reported as probability. |
| SEC-007 | The product is not used for attendance, access, discipline, or safety decisions. |

## 6. Constraints

- Windows 10/11 x64 and .NET 10.
- Windows Forms with PictureBox.
- OpenCvSharp full Windows runtime with implemented Haar detection and LBPH recognition.
- Local files only; no database or cloud dependency.
- No physical-camera dependency in ordinary automated tests.
- Private or third-party face datasets may not enter the repository.

## 7. Traceability matrix

| Requirement | Implemented component | Verification evidence |
|---|---|---|
| FR-001, FR-005–007, FR-011 | MainForm, CameraService, ImageService | PR #02 Core/integration tests; manual unavailable-camera recovery; live hardware/image display Not run |
| FR-002 | FaceDetectionService and overlay renderer | PR #03 region/clamping, real-cascade no-face, checksum, and overlay tests; real-face visual checks Not run |
| FR-003, FR-004 | DatasetStore, LbphTrainingService, LbphRecognitionService | PR #04 generated-pattern tests; consented manual acceptance not run |
| FR-008 | Service result/error mapping, retained diagnostic exceptions, and Turkish UI feedback | PRs #02–#05 negative tests |
| FR-009 | Infrastructure package and native smoke test | `OpenCvRuntimeCompatibilityTests` |
| FR-010 | WinForms App and recognition PictureBox | Release build and PR #01 manual UI inspection |
| FR-012, FR-013 | Consent-gated Dataset view and ignored local storage | PR #04 storage tests plus PR #05 retry-safe deletion/reset/disposal tests |
| FR-014 | `ApplicationState`, `ApplicationCapabilities`, operation registry, latest-result tickets | Core and integration lifecycle tests plus visible UI review |
| SEC-001–007 | UI behavior, ignored local-data, deletion workflow, documentation | Privacy review and manual acceptance checklist |

## 8. PR #00 acceptance

- Solution and dependency directions build in Release mode.
- Core application-state tests pass.
- Camera-free OpenCV/LBPH native compatibility test passes on Windows x64.
- CI executes restore, format verification, build, and tests on Windows.
- Required documentation is substantive and truthful.
- No biometric sample, trained model, capture, or secret is tracked.

## 9. PR #01 acceptance

- Recognition, Dataset, and Settings views navigate without exceptions.
- Recognition view contains the required PictureBox, commands, status cards,
  result fields, feedback, and local-processing notice.
- Idle state enables Start/Select and disables Stop/Clear.
- UI-independent operation availability has deterministic Core tests.
- Minimum and larger window sizes remain responsive without overlapping
  controls during manual validation.
- Camera/image requests explain that integration is deferred and never display a
  fabricated active or successful state.
- Camera, image loading, detection, training, and recognition remain incomplete.

## 10. PR #02 acceptance

- Camera opening and frame reads run away from the UI thread; UI updates are
  marshalled to the form thread through a latest-frame-only queue.
- Stop and form close cancel work, await capture completion, and release native
  camera/frame resources deterministically.
- JPEG, PNG, and BMP files up to 25 MiB are validated and decoded locally;
  missing, empty, unsupported, oversized, and corrupt inputs are rejected.
- Core contracts use copied managed PNG bytes and dimensions, never OpenCV,
  drawing, WinForms, native handles, or filesystem paths.
- Camera service tests use test doubles and never require CI camera hardware.
- Detection, rectangles, dataset storage, training, and recognition are absent.
- The 2026-11-27 manual check confirmed understandable default-camera failure,
  responsive recovery, and no crash. A successful live preview and interactive
  image-display acceptance check remain pending.

## 11. PR #03 acceptance

- The official OpenCV 4.13.0 cascade is committed for offline use with source,
  license review, embedded notice, and verified SHA-256.
- Camera and selected-image previews run grayscale conversion, histogram
  equalization, and Haar detection away from the UI thread.
- Every valid returned region is clamped to the source bounds, drawn in green,
  and included in the displayed count; zero is a valid result.
- The live pipeline holds at most one pending frame and awaits one UI dispatch,
  so superseded frames are dropped rather than queued.
- Stop and form close cancel and await detection before disposing the cascade,
  camera, frames, bitmaps, and cancellation sources.
- Core contains only managed preview/result/region contracts and primitives.
- Hardware-free tests cover multiple regions, invalid/out-of-bounds regions,
  missing/invalid cascade, the pinned checksum, real-cascade no-face behavior,
  cancellation, disposal, and overlay drawing.
- Positive real-face and real multi-face visual acceptance are not run because
  no explicitly authorized consented sample was supplied.

## 12. PR #04 acceptance

- Display labels are metadata only; generated GUIDs own every directory and
  filename under the caller-supplied ignored `local-data` root.
- Enrollment requires visible consent confirmation and exactly one detected
  face; only a 100 × 100 equalized grayscale crop is stored.
- Training requires at least two labels and one sample per label and writes an
  atomic LBPH model/metadata directory.
- Dataset mutations remove the existing model; selected-label deletion and
  confirmed reset remove local samples and model state.
- LBPH uses radius 1, 8 neighbors, an 8 × 8 grid, and an explicitly provisional
  unevaluated Unknown distance threshold of 70.0.
- Every detected face receives an experimental label or `Bilinmiyor` plus raw
  LBPH distance; multiple results remain visible on their overlays.
- Generated-pattern tests cover storage, traversal protection, metadata,
  normalization, training, model loading/mapping, Known/Unknown decisions,
  deletion, reset, cancellation, and corrupt/missing model failures.
- Real-face training, two-person recognition, Unknown-person rejection, and
  camera recognition are not run because no consented samples were authorized.

## 13. PR #05 acceptance

- Form close stops new work, cancels the form lifetime, awaits registered UI
  operations and the bounded camera pipeline, detaches handlers, then disposes
  camera, recognizer, classifier, dataset gate, cancellation source, and bitmap.
- Duplicate source/dataset/training operations are rejected and monotonic
  tickets prevent stale image, camera, or dataset results replacing newer UI
  state.
- Training holds the dataset mutation boundary until its model commit completes;
  model directory replacement restores the previous model if replacement fails.
- Label deletion invalidates the model before publishing new metadata, keeps old
  metadata/samples consistent on save failure, and can remove a retry orphan.
- Cached recognition detects an on-disk model invalidated by a dataset mutation
  and falls back to face detection instead of using stale label mappings.
- Automated tests cover repeated lifecycle calls, active shutdown, duplicate
  rejection, stale tickets, cancellation recovery, serialized mutation,
  idempotent disposal, corrupt/missing model paths, deletion, and reset.
- A visible non-camera check confirms responsive navigation, Dataset controls,
  clean close, and zero private local-data entries. Physical-camera and
  consented real-person acceptance remain not run.

## 14. PR #06 final requirement classification

Classification date: 2026-11-30. “Automated-test verified” refers to local
camera-free/synthetic validation, not recognition-quality evidence.

| Requirement | Final classification |
|---|---|
| FR-001 | Implemented and automated-test verified for image payload/display wiring; physical camera hardware-dependent and Not run |
| FR-002 | Implemented and automated-test verified for cascade/no-face, multiple regions, clamping, and overlays; positive real-face acceptance Not run |
| FR-003 | Implemented and synthetic-pattern automated-test verified; real two-person recognition Not run |
| FR-004 | Implemented and automated-test verified for per-face label/Unknown and raw LBPH distance presentation |
| FR-005 | Implemented and automated service-test verified; successful physical open Not run |
| FR-006 | Implemented and automated lifecycle/disposal-test verified; repeated hardware stop Not run |
| FR-007 | Implemented and automated decoder/integration-test verified; final interactive selected-image display Not run |
| FR-008 | Implemented and automated-test verified; unavailable-camera recovery was also manually verified in PR #02 |
| FR-009 | Implemented and automated native compatibility-test verified |
| FR-010 | Implemented and manually verified in the real Release window |
| FR-011 | Implemented and automated/manual unavailable-camera recovery verified |
| FR-012 | Implemented and automated storage/enrollment-test verified; real-person enrollment Not run |
| FR-013 | Implemented and automated deletion/reset-test verified; final confirmation dialog not manually verified due input isolation |
| FR-014 | Implemented and automated concurrency/stale-result-test verified |
| NFR-001 | Implemented and automated bounded/cancellation-test verified; non-camera UI manually responsive; hardware responsiveness Not run |
| NFR-002 | Implemented and automated disposal-test verified; repeated physical-camera disposal Not run |
| NFR-003 | Implemented and Release-build verified |
| NFR-004 | Implemented and source/project-reference audit verified |
| NFR-005 | Implemented; prior PR final-head Windows CI verified, PR #06 final-head CI must still pass |
| NFR-006 | Implemented and automated negative-path verified; screenshots/privacy review found no disclosure |
| NFR-007 | Implemented and file inspection verified |
| NFR-008 | Implemented and final documentation audit verified |
| SEC-001 | Implemented; visible user action and stopped initial state manually verified; successful hardware activation Not run |
| SEC-002 | Implemented; ignore probes, Git status, local-data, and screenshot review verified |
| SEC-003 | Implemented in UI/documentation; use with real volunteers Not run |
| SEC-004 | Implemented and automated deletion/reset verified; final confirmation dialog manual check Not run |
| SEC-005 | Implemented and repository scope/source audit verified |
| SEC-006 | Implemented and UI/documentation/screenshot review verified |
| SEC-007 | Implemented as an intentional product-scope exclusion and documentation control |

No requirement is classified as not applicable. The product intentionally
excludes attendance, employee management, database, cloud, telemetry,
surveillance, scraping, access control, and production identity verification.
