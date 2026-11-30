# Final Submission Overview

## Project and status

Face Recognition Studio is Alaa Madi's YMH219 Windows Forms demonstration of
local image/camera input, Haar face detection, and experimental LBPH
recognition. Implementation is complete. Physical-camera and consented
real-person acceptance listed below remains **Not run**, so the repository does
not claim that all assignment acceptance evidence is complete.

The student number was not provided. The repository owner has not selected a
license; no license is inferred from public visibility.

## Architecture

- FaceRecognition.Core targets net10.0 and owns domain models, validation,
  state, and contracts without UI, drawing, OpenCV, JSON, path, or native types.
- FaceRecognition.Infrastructure targets net10.0-windows and owns OpenCV,
  camera capture, decoding, Haar/LBPH operations, and contained local storage.
- FaceRecognition.App targets net10.0-windows and owns WinForms, composition,
  control events, UI-thread dispatch, bitmap presentation, and shutdown order.

Native owners dispose Mat, VideoCapture, CascadeClassifier,
LBPHFaceRecognizer, Bitmap/Image, streams, semaphores, timers, and cancellation
sources deterministically. Shutdown rejects new work, cancels and awaits active
operations, stops the bounded pipeline, detaches handlers, and then disposes
resources in ownership order.

## Implemented workflow

1. The user visibly starts camera 0 or selects a supported local image.
2. Infrastructure decodes the source, creates grayscale/equalized input, and
   runs the pinned offline Haar cascade.
3. App renders every valid bounded region as a green rectangle.
4. The Dataset view accepts only explicit owned/consented sample selection.
   Exactly one detected face is normalized to a 100 × 100 grayscale crop under
   generated identifiers inside local-data.
5. At least two labels can train a local LBPH model. Prediction returns an
   experimental mapped label or Unknown plus raw distance.
6. Label deletion invalidates the model; complete reset removes labels,
   normalized samples, metadata, model, and temporary state.

Haar detection locates face-like regions; it does not determine identity. LBPH
distance is a dissimilarity value, not probability, confidence, accuracy, or a
verified identity. The Unknown threshold 70.0 is provisional and unevaluated.
Recognition failure never suppresses detection; the UI falls back to rectangles
and an unavailable-model state.

## Privacy and consent

Camera use is visible and user initiated. No frame is saved automatically and
there is no upload, telemetry, cloud API, database, scraping, attendance,
surveillance, access-control, or production-identity feature. Only the
student's own images or informed volunteers' images may be used. Runtime labels,
normalized crops, metadata, models, captures, and exports are ignored below
local-data. Display labels never become paths.

## Evidence

Automated tests use fake cameras, generated non-biometric pixels, and isolated
temporary directories. They verify Core state/validation, native OpenCV/LBPH
loading, image validation, camera lifecycle, cascade checksum/loading, region
clamping/overlays, generated-ID containment, normalization, training,
Known/Unknown decisions, invalid models, deletion/reset, concurrency,
cancellation, stale-result prevention, and disposal.

Final working-tree and clean-checkout validation passed 45 Core tests and 49
integration tests (94 total), with zero failures/skips and a Release build with
zero warnings/errors. The official Haar checksum and Windows x64 OpenCV/LBPH
native compatibility checks are included in the integration suite. This is
implementation evidence, not accuracy evidence.

The 2026-11-30 visible Release check verified launch, Recognition/Dataset/
Settings navigation, eight keyboard-focusable controls, responsive resizing at
the configured minimum and a 1400 × 900 window, truthful empty state, clean
exit, and zero generated private entries before/after. Safe automation of the
reset confirmation dialog was blocked by Windows input isolation and is
therefore not claimed as manually verified; reset/confirmation behavior remains
covered by implementation inspection and isolated automated tests.

Reviewed screenshots:

- [Recognition idle state](screenshots/recognition-idle.png)
- [Empty voluntary dataset](screenshots/dataset-empty.png)
- [Local-processing information](screenshots/settings-local-processing.png)

The screenshots prove only real Release-window presentation and truthful empty
states. They are not recognition-success or accuracy evidence.

## Not run and limitations

- successful physical-camera preview;
- repeated physical-camera start/stop;
- positive real-face detection;
- real multi-face detection;
- real-person enrollment;
- two-person recognition;
- Unknown-person rejection;
- camera recognition;
- threshold evaluation;
- manual reset-confirmation interaction in the final environment.

No accuracy, false-match, performance, timing, or coverage figure is claimed.
Haar and LBPH are sensitive to pose, lighting, occlusion, alignment, resolution,
and dataset balance. There is no liveness or spoof detection.

## Demonstration and cleanup

Build and run Release using the commands in the repository README. Begin on the
idle Recognition view, explain the difference between detection and recognition,
then use only authorized samples. Train two labels, demonstrate an image/camera
source if the hardware and consent conditions are satisfied, and interpret the
result as experimental. Stop the camera before closing.

To delete local data, use **Seçili Etiketi Sil** for one label or **Yerel Veriyi
Sıfırla** for the complete dataset/model root and confirm the warning. Deletion
does not guarantee secure erasure from SSD history or backups.
