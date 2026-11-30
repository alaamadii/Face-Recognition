# Security and Privacy

## Boundary and data classification

Face photographs, cropped faces, labels linked to people, and trained LBPH
models are sensitive biometric-related data. This educational application keeps
them on the user's machine under the ignored `local-data/` boundary. Source
code, public documentation, and a reviewed detector cascade are non-private.

PR #03 processes user-selected images and transient camera frames in memory and
adds temporary face-like region coordinates. It does not save, upload, log,
train on, or automatically retain frames or regions. No biometric image,
capture, label, or trained model is tracked in the repository. The reviewed
Haar cascade is a distributable detector asset, not biometric user data.

## Threat model

| Threat | Impact | Required control |
|---|---|---|
| Accidental Git commit | Public biometric disclosure | Ignore rules, status review, PR privacy checklist |
| Covert/background camera use | Loss of consent/privacy | Visible user start, active indicator, foreground-only lifecycle |
| Unauthorized local file access | Sample/model disclosure | Clear storage path, OS account permissions, no secret copies |
| Path traversal through labels | File overwrite/read | Treat labels as metadata; generate internal IDs; validate paths |
| Corrupt or replaced model | Crash or misleading output | Validate metadata/version, handle load failure, fail closed |
| False match or spoof | Harmful reliance | Unknown threshold, experimental wording, no high-impact use, no liveness claims |
| Residual data after deletion | Continued retention | Confirmed deletion of samples, metadata, model, and temporary files |

## Consent requirements

- Use only the student's own face or an informed volunteer's samples.
- Explain the educational purpose, local storage, limitations, retention, and
  deletion before collecting a sample.
- Participation must be voluntary and revocable.
- Do not scrape social media, public cameras, class lists, or third-party
  datasets.

## Camera safety

Camera activation must require a visible click. The UI must show when capture is
active and expose Stop. Closing the form must cancel capture and release the
device. The application must not start with Windows, run a hidden background
camera, upload frames, or track a person across locations.

The implemented camera opens index 0 only from **Kamerayı Başlat**. Captured
frames are transient managed preview payloads; superseded frames are dropped
and no automatic screenshot or sample saving exists. Local-image selection is
explicit, limited by type and size, and does not copy the original into
`local-data/`.

Green rectangles represent experimental face-like detections only. They are not
stored, linked across frames, assigned identities, uploaded, or used for access,
attendance, discipline, safety, or another decision. No real-face manual test
is performed without explicit authorization and informed consent.

PR #04 enrollment requires a visible ownership/consent confirmation and explicit
file selection. Original images and camera frames are never copied to storage;
only 100 × 100 normalized grayscale face crops are retained. Display labels stay
in metadata and generated GUIDs own filesystem names. Adding or deleting data
invalidates the model. Confirmed label deletion removes its crops and model;
confirmed Reset removes samples, metadata, model, and temporary state below the
validated local-data root.

PR #05 prevents delayed camera/image/dataset results from replacing newer UI
state and awaits active operations before service disposal. Training and dataset
mutations share one serialization boundary. Label deletion invalidates the
model before publishing metadata changes, preserves a consistent retry state on
failure, and removes orphaned generated directories on retry.

## Local storage and deletion

Runtime local data is placed below `local-data/`, never `assets/`. The folder is
Git-ignored. Versioned metadata contains only generated IDs, display labels, and
sample IDs. Delete removes selected samples and the stale model; Reset removes
the entire configured dataset/model root after confirmation.

The project does not promise secure erasure from SSD media or backups. Users
must manage OS backups and device access appropriately.

## Result presentation

- Display “Unknown” when the model is unavailable or distance exceeds the
  provisional unevaluated threshold.
- Call the numeric output “LBPH distance,” never confidence percentage,
  probability, accuracy, or identity proof.
- State that predictions are experimental and affected by light, pose, camera,
  sample quality, false matches, and lack of liveness detection.

## Prohibited use

Do not use or extend this repository for covert surveillance, public-space
identification, stranger tracking, social-media scraping, attendance, access
control, examinations, discipline, employment decisions, policing, financial
decisions, medical decisions, or production identity verification.

## Incident response

If private data is accidentally committed, stop distribution, notify the owner,
remove the data from current history using an explicitly approved process,
rotate any exposed secrets, and treat prior clones/caches as potentially
retaining it. Ordinary feature work must never rewrite history without explicit
authorization.

## Final submission privacy review

Reviewed on 2026-11-30:

- local-data contained zero generated samples, labels, metadata, captures, or
  models before and after the non-biometric UI checks;
- Git ignore probes covered dataset metadata, normalized crops, trained models,
  captures, and temporary exports;
- the three committed PNG files show only the real Release application in
  idle/empty/informational states;
- visual inspection found no face, volunteer name, personal path, secret,
  notification, or unrelated desktop content;
- documentation contains no absolute developer path;
- no attendance, employee management, database, cloud, telemetry, surveillance,
  scraping, access-control, or production-identity feature was added.

Public screenshots are intentionally not stored below local-data because they
contain no private or biometric material and are submission documentation.
Recognition-success screenshots remain excluded without explicit authorization,
appropriate hardware, and informed consent.
