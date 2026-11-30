# Roadmap

Mandatory functionality takes priority over optional polish. A phase is complete
only after implementation, relevant documentation, local validation, and CI.

| Phase | Branch | Objective | Dependencies | Status |
|---|---|---|---|---|
| PR #00 | `chore/initialize-project` | Solution, boundaries, dependency pins, tests, CI, documentation | Empty repository | Complete: PR #1 merged |
| PR #01 | `feat/application-ui` | Recognition layout, PictureBox, navigation, state-driven commands and feedback | PR #00 | Complete: PR #2 merged |
| PR #02 | `feat/camera-and-images` | Visible camera lifecycle, image selection, preview, cancellation and errors | PR #01 | Complete: PR #3 merged; live hardware/image-display acceptance remains pending |
| PR #03 | `feat/face-detection` | Reviewed Haar asset, all-face detection, rectangles, no-face handling | PR #02 | Complete: PR #4 merged; real-face/multi-face visual acceptance remains pending |
| PR #04 | `feat/face-recognition` | Voluntary dataset management, LBPH training, labels, distance, Unknown, deletion | PR #03 | Complete: PR #5 merged; consented real-person acceptance not run |
| PR #05 | `fix/quality-and-errors` | Edge cases, disposal, responsiveness, privacy and acceptance testing | PR #04 | Complete: PR #6 merged as `3072dd1`; hardware/real-person checks Not run |
| PR #06 | `docs/final-submission` | Authentic screenshots, final evidence, explanation and submission review | PR #05 | In review: PR #7; CI run 46375758321 passed on submission head; hardware/real-person checks Not run |

## Milestone gates

### Foundation gate

- Release build and camera-free tests pass locally and in Windows CI.
- Core has no native/UI dependency.
- Private-data exclusions and documentation are reviewed.

### Mandatory feature gate

- Camera and selected image display in PictureBox.
- Start, Stop, and Select Image work with understandable failure messages.
- Multiple detected faces receive rectangles.
- At least two voluntary labels can be trained and predicted locally.
- Labels and LBPH distance/Unknown are displayed honestly.

### Submission gate

- Repeated camera lifecycle and form-close disposal pass on real hardware, or
  remain explicitly Not run without claiming the submission gate complete.
- Local deletion works and no private data is tracked.
- Two authentic consent-safe screenshots are included.
- Traceability and checklist link each claim to evidence.
- Student number is supplied; currently unresolved and not invented.

## Optional work

Dataset/training UI and multiple-face detection support the assignment and are
implemented. Automatic face-image saving remains excluded. More advanced
models, cloud sync, attendance, and surveillance are outside scope.

Implementation phases are complete. Remaining work is evidence/metadata only:
physical-camera and consented real-person acceptance, student number, owner
license decision, PR #06 review, and final-head GitHub Actions.
