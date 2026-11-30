# Submission Checklist

Status is truthful as of PR #06 local validation on 2026-11-30. `[ ]` means incomplete or unverified; `[x]`
means supported by repository evidence.

## Professor requirements

- [ ] FR-001 camera or selected image displayed in PictureBox
- [ ] FR-002 final real-face/multi-face visual acceptance (implementation and automated region/overlay tests complete)
- [ ] FR-003 final real-person two-label acceptance (implementation and synthetic LBPH tests complete)
- [x] FR-004 per-face experimental label/Unknown and LBPH distance display implemented
- [x] FR-005 Camera Start operation implemented and service-tested
- [x] FR-006 Camera Stop operation and resource release service-tested
- [x] FR-007 Select Image operation implemented and integration-tested
- [x] FR-008 understandable camera/image/cascade/dataset/model errors implemented and tested
- [x] FR-009 C# OpenCV dependency and camera-free native compatibility test
- [x] FR-010 WinForms PictureBox presentation

## Engineering foundation

- [x] .NET 10 solution with App, Core, Infrastructure, and test projects
- [x] Correct one-way project references
- [x] Core independent of WinForms and OpenCV
- [x] Windows x64 boundary documented
- [x] SDK and NuGet versions pinned
- [x] Full OpenCvSharp package selected; Slim excluded
- [x] State foundation and deterministic Core tests
- [x] Responsive main interface and Turkish navigation
- [x] State-driven Start/Stop/Select/Clear availability
- [x] Managed preview boundary keeps OpenCV/drawing/filesystem details out of Core
- [x] Hardware-free camera lifecycle and local-image integration tests
- [x] Offline Haar detection service and bounded latest-frame pipeline
- [x] Every valid classifier region clamped, counted, and rendered
- [x] Consent-gated normalized sample enrollment with generated internal IDs
- [x] Local LBPH training, model invalidation, label deletion, and complete reset
- [x] Windows CI workflow created
- [x] GitHub CI confirmed green for PR #00

## Validation and quality

- [x] Release restore/build completed and recorded for PR #01
- [x] Automated tests completed and recorded for PR #01
- [x] Formatting verification completed and recorded for PR #01
- [ ] Physical camera start/stop manually tested
- [x] Camera unavailable scenario manually tested with responsive recovery
- [x] Invalid/unsupported/corrupt/oversized image scenarios tested automatically
- [x] No-face and multiple-region automated scenarios tested; real multi-face visual acceptance remains pending
- [x] Missing/invalid Haar cascade scenarios tested
- [x] Missing/corrupt/invalidated trained recognition model tested
- [x] Repeated stop and active-operation shutdown disposal tested without hardware
- [x] PR #01 interface navigation/resizing/keyboard behavior validated
- [x] Local data deletion/reset validated in isolated temporary directories
- [ ] Final visible reset-confirmation interaction (Windows input isolation blocked safe automation)
- [ ] Successful physical-camera preview and repeated hardware start/stop
- [ ] Positive real-face and real multi-face detection
- [ ] Real-person enrollment, two-person recognition, and Unknown-person rejection
- [ ] Camera recognition and threshold-quality evaluation

## Privacy and documentation

- [x] Biometric data and trained models excluded by `.gitignore`
- [x] Consent, local-only storage, limitations, and prohibited uses documented
- [x] LBPH output documented as distance, not probability
- [x] Required initial technical documents created
- [x] Implemented, automated, manual, hardware-dependent, and Not run evidence distinguished
- [x] Official Haar asset source, tag, embedded notice, and SHA-256 recorded and tested
- [x] Three authentic consent-safe Release-window screenshots reviewed
- [x] Final README reflects completed behavior and remaining Not run checks

## Repository and identity

- [x] Public GitHub repository
- [x] Development performed on a feature branch through a pull request
- [x] PR #00 opened and CI confirmed
- [x] PR #01 opened
- [x] PR #01 CI confirmed
- [x] PR #02 opened
- [x] PR #02 CI confirmed on its implementation/documentation head
- [x] PR #03 opened and implementation/documentation-head CI confirmed
- [x] PR #04 merged after final-head CI
- [x] PR #05 merged after final-head CI
- [ ] PR #06 reviewed and final-head CI confirmed
- [x] Meaningful phase commit history reviewed
- [x] Student name: Alaa Madi
- [ ] Student number: Not yet provided
- [ ] Repository license decision made by owner

## Final hand-in

- [x] Clean temporary checkout restore/format/Release build/tests passed
- [x] Application runs on the submission machine in a non-biometric check
- [x] Requirement traceability matches actual evidence
- [x] Known limitations are documented for explanation
- [x] Documentation covers architecture, detection vs recognition, LBPH distance,
      state transitions, disposal, and privacy choices
- [ ] Final GitHub URL and required submission artifacts delivered
