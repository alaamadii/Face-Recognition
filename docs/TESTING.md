# Testing Strategy and Evidence

## Principles

Tests are split by dependency boundary. Core tests are deterministic and
platform-independent. Integration tests may load the pinned Windows native
runtime or use isolated temporary storage. Physical camera and consented-face
checks are manual/hardware-dependent and never block ordinary CI.

Do not infer recognition quality from unit tests and never invent accuracy or
performance figures.

## Automated suites

### FaceRecognition.Core.Tests

Current coverage verifies:

- initial Idle state;
- valid camera start/active/stop transitions;
- rejection of a conflicting image operation while camera is active;
- required understandable message for Faulted state;
- message normalization and recovery to Idle;
- Idle, CameraStarting, CameraActive, ImageLoading, ImageLoaded, and Faulted
  command availability for Start, Stop, Select, and Clear;
- valid image-loading transitions and immutable preview-frame copying;
- supported extensions plus empty and oversized image rejection.

Core tests also cover label validation, training prerequisites, prediction
interpretation, Unknown handling, and immutable result semantics.

PR #03 Core tests additionally verify valid face-region construction, safe
intersection with image bounds (including integer-overflow inputs), rejection
of invalid regions, and immutable detection-result ownership.

PR #04 Core tests verify display-label normalization/validation, dataset
training prerequisites, finite non-negative distances, deterministic
Known/Unknown decisions, immutable recognition results, and Training state.

### FaceRecognition.IntegrationTests

The PR #00 native smoke test is camera-free. It loads the OpenCV runtime, obtains
the runtime version, allocates/disposes a `Mat`, and creates/disposes
`LBPHFaceRecognizer`. Passing proves native core and contrib face bindings load
on the tested Windows x64 environment; it does not prove camera support or
recognition quality.

PR #02 adds hardware-free camera tests through an internal capture test seam.
They cover frames, repeated and idempotent stop, concurrent start rejection,
open/read failures, and disposal. Image tests generate non-biometric synthetic
pixels in temporary directories and cover JPEG/PNG/BMP decoding plus missing,
empty, unsupported, corrupt, and oversized files. Camera-index tests remain
excluded from CI.

PR #03 detection integration tests use an internal classifier seam to return
multiple, invalid, and out-of-bounds rectangles without a real face. Separate
tests verify missing/invalid cascade errors, cancellation, disposal, the exact
reviewed SHA-256, real-cascade loading with a generated uniform no-face image,
and deterministic overlay rendering. No face photograph enters CI.

PR #04 integration tests use isolated temporary `local-data` roots and generated
pixel patterns. They cover generated IDs, path containment, duplicate/corrupt/
inconsistent metadata, normalized crop storage, model invalidation, label
deletion, complete reset, zero/multiple-face enrollment rejection, LBPH
training/save/load, label mapping, Known/Unknown results, missing/corrupt model,
cancellation, and known/unknown overlay drawing.

## Final scenario matrix

| Scenario | Method | Phase |
|---|---|---|
| Camera unavailable/already in use | Service test double passed; unavailable default camera observed manually | PR #02/#05 |
| Repeated start/stop and form close | Automated service lifecycle passed; real hardware pending | PR #02/#05 |
| Invalid/unsupported image | Automated integration passed | PR #02 |
| Image with no face | Real cascade + generated uniform image passed | PR #03 |
| Multiple returned face regions | Classifier seam + overlay test passed; real multi-face visual check not run | PR #03 |
| Missing/invalid cascade | Integration tests passed | PR #03 |
| Too few labels/samples | Core + storage integration | PR #04 |
| Missing/corrupt trained model | integration | PR #04/#05 |
| Known, unknown, ambiguous observations | Synthetic algorithm tests passed; consented manual evaluation Not run | PR #04/#06 |
| UI responsiveness/cancellation | manual and service-level tests | PR #05 |
| Local sample/model deletion | temporary-directory integration + manual UI | PR #04/#05 |
| Git privacy exclusions | repository review | Every PR |

## Manual hardware record template

Record date, Windows version, x64 CPU, camera model/index, permission state,
scenario, expected result, observed result, pass/fail, and tester. Do not include
sample images or volunteer names. A test not performed must remain “Not run.”

## PR #00 actual results

Validated locally on 2026-11-27 using Windows 10.0.22631 x64, .NET SDK
10.0.402, and the pinned package set:

```powershell
dotnet restore FaceRecognition.slnx
dotnet format FaceRecognition.slnx --verify-no-changes --no-restore
dotnet build FaceRecognition.slnx --configuration Release --no-restore
dotnet test FaceRecognition.slnx --configuration Release --no-build
```

| Check | Result |
|---|---|
| Restore | Passed; all five projects restored |
| Format verification | Passed, exit code 0 |
| Release build | Passed with 0 warnings and 0 errors |
| Core tests | Passed: 5, failed: 0, skipped: 0 |
| Native integration tests | Passed: 1, failed: 0, skipped: 0 |
| OpenCV/LBPH native load | Passed on Windows x64 |
| Privacy ignore probes | Local face, LBPH model, dataset, and draft screenshot paths ignored |
| GitHub Actions | Passed on Windows x64: run 45962670667 |

Camera lifecycle, image loading, detection, recognition quality,
responsiveness, and deletion tests are **Not run** because those features are
outside PR #00.

## PR #01 actual results

Validated locally on 2026-11-27 using Windows 10.0.22631 x64 and .NET SDK
10.0.402:

| Check | Result |
|---|---|
| Restore | Passed; all projects up to date |
| Format verification | Passed, exit code 0 |
| Release build | Passed with 0 warnings and 0 errors |
| Core tests | Passed: 10, failed: 0, skipped: 0 |
| Native integration tests | Passed: 1, failed: 0, skipped: 0 |
| Initial Release launch | Passed; responsive `Face Recognition Studio` window |
| Idle controls | Start/Select enabled; Stop/Clear disabled |
| Navigation | Recognition, Dataset, and Settings headings verified through Windows accessibility APIs |
| Keyboard navigation | Logical order verified; disabled actions skipped |
| Responsive layout | Window remained responsive at minimum and larger sizes; window-only DPI-aware visual inspection performed |
| Shutdown | Close request succeeded and process exited |
| GitHub Actions | Passed on Windows x64: run 45974776845 |

The interface test used no webcam, photograph, private data, model, or network
service. Temporary window captures were deleted and are not submission evidence.
Camera lifecycle, image loading, detection, recognition quality, and deletion
tests remain **Not run** because those features are outside PR #01.

## PR #02 actual results

Final automated validation ran on 2026-11-29 using Windows 10.0.22631 x64 and
.NET SDK 10.0.402. The visible manual failure/recovery check ran on 2026-11-27.
The final command set is recorded in the development journal.

| Check | Result |
|---|---|
| Restore | Passed; all projects up to date |
| Format verification | Passed; exit code 0 |
| Release build | Passed with 0 warnings and 0 errors |
| Core tests | Passed: 21, failed: 0, skipped: 0 |
| Integration tests | Passed: 14, failed: 0, skipped: 0 |
| Camera service lifecycle | Passed with fake captures; no physical camera required |
| JPEG/PNG/BMP decode | Passed with generated non-biometric temporary images |
| Invalid image cases | Missing, empty, unsupported, corrupt, and oversized cases passed |
| Visible default-camera start | Camera could not open; Turkish error shown, application remained responsive |
| Recovery after camera error | Passed; Clear returned the UI to usable Idle controls |
| Successful physical-camera preview | **Not run/unavailable**; default camera did not open |
| Interactive selected-image display | **Not run**; common-file-dialog automation could not complete selection |
| Temporary test material | Deleted; no photographs, captures, or screenshots retained |
| GitHub Actions | Passed on Windows x64: run 46235470606 |

The manual check used a visible foreground application and explicit Start
action. It proves the unavailable-camera recovery path, not successful capture,
frame rate, image-display acceptance, or hardware disposal. Detection,
recognition quality, and local-data deletion remain outside PR #02.

## PR #03 actual results

Validated locally on 2026-11-29 using Windows 10.0.22631 x64 and .NET SDK
10.0.402.

| Check | Result |
|---|---|
| Restore | Passed; all five projects restored/up to date |
| Format verification | Passed, exit code 0 |
| Release build | Passed with 0 warnings and 0 errors |
| Core tests | Passed: 31, failed: 0, skipped: 0 |
| Integration tests | Passed: 22, failed: 0, skipped: 0 |
| Region validation/clamping | Passed with multiple, invalid, outside, and overflow cases |
| Official cascade provenance | OpenCV 4.13.0 source/license recorded; SHA-256 test added |
| Generated no-face image | Real cascade loaded and returned zero regions |
| Overlay renderer | Two supplied regions produced two tested rectangle borders |
| Visible Release launch | Passed; responsive window, cascade copied, expected idle controls, clean close |
| Physical camera/real face | **Not run**; no authorization or consented sample supplied |
| Positive real-face detection | **Not run** |
| Real multi-face visual acceptance | **Not run** |
| GitHub Actions | Passed on Windows x64: run 46237558425, including exact cascade checksum |

Automated rectangle tests prove that all classifier outputs are preserved after
safe clamping and rendered; they do not establish real-world detection quality,
false-positive rate, performance, or compliance with the professor's final
multi-face visual acceptance criterion.

## PR #04 actual results

Validated locally on 2026-11-29 using Windows 10.0.22631 x64 and .NET SDK
10.0.402.

| Check | Result |
|---|---|
| Restore | Passed; all projects up to date |
| Format verification | Passed; exit code 0 |
| Release build | Passed with 0 warnings and 0 errors |
| Core tests | Passed: 44, failed: 0, skipped: 0 |
| Integration tests | Passed: 38, failed: 0, skipped: 0 |
| Storage/deletion | Generated-ID paths, invalidation, label deletion, reset, traversal resistance passed |
| Enrollment | Zero/multiple detection rejection and 100 × 100 grayscale normalization passed |
| LBPH | Two generated labels trained, saved, loaded, mapped, predicted, and rejected as Unknown by threshold tests |
| Visible Dataset UI | Passed: all required accessible controls present, responsive, clean close |
| Private data after UI inspection | Zero entries; no sample/model/metadata created |
| Positive real-face training | **Not run**; no authorized consented sample |
| Two-person recognition | **Not run** |
| Unknown-person rejection | **Not run** |
| Camera recognition | **Not run** |
| GitHub Actions | Passed on Windows x64: [run 46304240239](https://github.com/alaamadii/Face-Recognition/actions/runs/46304240239) |

Generated patterns prove storage and algorithm wiring only. They do not establish
recognition accuracy, demographic behavior, real-person separation, threshold
quality, or production identity performance.

## PR #05 actual results

Validated locally on 2026-11-30 using Windows 10.0.22631 x64 and .NET SDK
10.0.402. Automated tests use fake captures, generated pixel patterns, and
isolated temporary directories only.

| Check | Result |
|---|---|
| Restore | Passed; all projects up to date |
| Format verification | Passed; exit code 0 |
| Release build | Passed with 0 warnings and 0 errors |
| Core tests | Passed: 45, failed: 0, skipped: 0 |
| Integration tests | Passed: 49, failed: 0, skipped: 0 |
| Repeated lifecycle and active shutdown | Passed with fake capture and operation leases |
| Duplicate/stale work | Duplicate registry/training gates and latest-ticket invalidation passed |
| Dataset/training concurrency | Concurrent mutation waited for the guarded training snapshot |
| Disposal | Camera, classifier, recognizer, dataset gate, native captures, and operation leases passed idempotent cleanup tests where directly owned |
| Model invalidation | A cached recognizer rejected a model removed by dataset mutation |
| Deletion/reset | Retry orphan cleanup, label deletion, model invalidation, complete reset, and traversal rejection passed |
| Visible Release UI | Passed: responsive window, Recognition/Dataset/Settings navigation and all Dataset controls discoverable, clean close |
| Private local-data after UI check | Zero generated entries before and after |
| Core dependency scan | Passed; no UI, drawing, OpenCV, JSON, filesystem, or native dependency |
| `git diff --check` | Passed; no whitespace errors |
| Successful physical-camera preview/repeated stop | **Not run** |
| Positive real-face detection/training | **Not run**; no authorized consented sample |
| Two-person recognition | **Not run** |
| Unknown-person rejection | **Not run** |
| Camera recognition | **Not run** |
| GitHub Actions | Passed on Windows x64: [run 46368328068](https://github.com/alaamadii/Face-Recognition/actions/runs/46368328068) |

The visible check did not activate a camera, select a photograph, train a model,
or create a screenshot. It proves only foreground UI responsiveness, control
availability, clean close, and absence of generated private state.

## PR #06 final local evidence

Validated on 2026-11-30 using Windows 10.0.22631 x64 and .NET SDK 10.0.402.
No result is inferred from a prior phase.

| Check | Result |
|---|---|
| Working-tree restore | Passed; all projects up to date |
| Working-tree format verification | Passed; exit code 0 |
| Working-tree Release build | Passed; 0 warnings, 0 errors |
| Working-tree Core tests | Passed: 45, failed: 0, skipped: 0 |
| Working-tree integration tests | Passed: 49, failed: 0, skipped: 0 |
| Official Haar checksum/native LBPH | Included in the passing integration suite |
| Working-tree git diff check | Passed |
| Clean-checkout restore | Passed after NuGet network access was permitted |
| Clean-checkout format verification | Passed; exit code 0 |
| Clean-checkout Release build | Passed; 0 warnings, 0 errors |
| Clean-checkout Core tests | Passed: 45, failed: 0, skipped: 0 |
| Clean-checkout integration tests | Passed: 49, failed: 0, skipped: 0 |
| Clean-checkout Git status/diff | Clean |
| GitHub Actions submission head | Passed on Windows x64: run 46375758321 for commit `583d91b` |
| Real Release launch | Passed |
| Navigation | Recognition, Dataset, and Settings passed through Windows accessibility APIs |
| Keyboard accessibility | Eight enabled keyboard-focusable controls discovered in the idle Recognition view |
| Responsive layout | Configured logical minimum requested; Windows reported its DPI-adjusted supported minimum, and 1400 × 900 passed |
| Truthful initial state | Passed: stopped camera, zero regions, no label/distance, unavailable model, no preview |
| Clean close | Passed; process exited normally |
| Generated private state | Zero entries before and after visible checks |
| Reset confirmation dialog | **Not run manually**; Windows input isolation blocked safe automation; isolated reset/deletion tests remain passed |
| Authentic screenshots | Three unedited application-window captures reviewed; no private/biometric or desktop content |
| Successful physical-camera preview | **Not run** |
| Repeated physical-camera start/stop | **Not run** |
| Positive real-face detection | **Not run** |
| Real multi-face detection | **Not run** |
| Real-person enrollment | **Not run** |
| Two-person recognition | **Not run** |
| Unknown-person rejection | **Not run** |
| Camera recognition | **Not run** |
| Threshold evaluation | **Not run** |

The screenshots and visible checks prove launch/presentation behavior only.
Automated generated-pattern tests prove implementation wiring only. Neither is
real-person accuracy evidence.
