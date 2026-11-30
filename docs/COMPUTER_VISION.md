# Computer Vision Design

## Detection and recognition are different

**Face detection** answers “where are face-like regions?” and returns
rectangles. **Face recognition** compares a normalized detected region with a
small trained local set and returns a label candidate. A detector does not know
identity, and recognition must not run on an arbitrary full frame.

Face detection is implemented in PR #03 and experimental LBPH recognition in
PR #04. A detected rectangle or predicted label never establishes identity.

## Implemented input pipeline

Infrastructure owns `VideoCapture`, `Mat`, file metadata, and OpenCV decoding.
It converts each accepted source into a copied, managed PNG payload plus width
and height before crossing into Core/App. App creates and owns the display
bitmap, marshals camera updates to the UI thread, and keeps only the latest
pending frame. This boundary prevents Core from depending on OpenCV,
`System.Drawing`, WinForms, paths, or native handles.

Accepted local inputs are JPEG, PNG, and BMP files no larger than 25 MiB.
Extension, existence, length, and actual decodability are checked. The original
file is never modified, copied into project storage, or uploaded. Camera and
image previews are passed to the PR #03 detection pipeline without persistence.

## Implemented detection: Haar cascade

OpenCV's frontal-face Haar cascade applies a sequence of learned rectangular
intensity features at different image scales. It is lightweight, explainable,
offline, and sufficient for a course demonstration. It is less robust than
modern neural detectors for rotated faces, occlusion, strong pose, or difficult
lighting.

The implemented pipeline is:

1. Decode a BGR frame or image.
2. Convert to grayscale.
3. Equalize the grayscale histogram.
4. Call `CascadeClassifier.DetectMultiScale` with `scaleFactor = 1.1`,
   `minNeighbors = 5`, `minSize = 30 × 30`, and `ScaleImage`.
5. clamp returned regions to image bounds.
6. draw every valid rectangle on a presentation copy.

The committed `haarcascade_frontalface_default.xml` is pinned to the official
OpenCV `4.13.0` tag. Its embedded Intel cascade notice is retained, the OpenCV
repository is Apache-2.0 licensed, and its SHA-256 is
`0F7D4527844EB514D4A4948E822DA90FBB16A34A0BBBBC6ADC6498747A5AAFB0`.
CI verifies this checksum and loads the real cascade against a generated
non-biometric no-face image. Full provenance is recorded in
`assets/models/README.md`.

Every classifier rectangle is intersected with the source dimensions. Empty or
non-intersecting regions are discarded; all valid regions are preserved and
rendered on an App-owned copy. Camera processing uses a one-frame bounded queue
so slow detection drops superseded frames instead of accumulating work.

## Implemented recognition: LBPH

Local Binary Patterns Histograms describes each grayscale face through local
texture comparisons, divides the image into a grid, and compares histograms.
OpenCV's `LBPHFaceRecognizer` supports small local datasets and incremental
educational demonstrations without a GPU or cloud service.

Training samples are detected, cropped, converted to grayscale, resized to
100 × 100, and histogram-equalized. A generated numeric-label map is stored
separately as local JSON.
Prediction returns an integer model label and a numeric distance. Lower distance
generally means closer under this model; the value is **not** a probability,
accuracy percentage, or verified identity.

LBPH uses radius 1, 8 neighbors, and an 8 × 8 grid. PR #04 isolates a provisional
Unknown threshold of 70.0: distances at or below it are shown with the mapped
label and larger distances as `Bilinmiyor`. This threshold is intentionally
marked unevaluated because no representative consented dataset has been tested;
it is not a probability, accuracy, or universal operating point.

## Dataset and model lifecycle

```mermaid
flowchart LR
    Select[User explicitly selects samples] --> Validate[Validate file + one usable face]
    Validate --> Normalize[Grayscale, crop, resize]
    Normalize --> Local[(Ignored local sample store)]
    Local --> Train[Train LBPH]
    Train --> Model[(Ignored model + label metadata)]
    Model --> Predict[Experimental local prediction]
    Local --> Delete[Confirmed deletion]
    Model --> Delete
```

PR #05 serializes training with dataset mutations, replaces the model through a
temporary directory plus rollback backup, and makes a cached recognizer verify
that both model files still exist. If a mutation invalidates them, recognition
reports model unavailable and the application continues rendering detection.

At least two voluntary labels are required for the professor demonstration.
Samples should vary modestly in expression and lighting while remaining clear.
Only the student's own samples or informed volunteers may be used.

## Evaluation status

The implementation and synthetic-pattern wiring are verified, but a consented
real-person evaluation was not authorized during PR #06. A future separately
authorized manual session must separate training from evaluation samples and
cover:

- known-label predictions under ordinary lighting;
- unknown rejection using a consented non-enrolled sample or permitted
  alternative samples;
- multiple detected faces;
- no-face and multiple-face enrollment rejection;
- pose, illumination, and camera-quality sensitivity;
- observed distances without converting them to percentages.

Successful camera preview, positive real-face/multi-face detection, real-person
enrollment, two-person recognition, Unknown-person rejection, camera
recognition, and threshold evaluation remain **Not run**. No accuracy,
false-match rate, timing, or threshold-quality result exists.

## Limitations

- Haar detection may miss profiles, small faces, or occluded faces and may
  produce false positives.
- LBPH can overfit small datasets and is sensitive to alignment, pose, lighting,
  resolution, and dataset imbalance.
- There is no liveness detection; a photograph could be presented to a camera.
- A prediction does not establish legal or real-world identity.
- The educational dataset is too small for demographic or production claims.

## Difference from the Python attendance reference

The reference used Python, Streamlit, `face_recognition`/dlib embeddings, and a
database-backed attendance workflow. This independent project uses C#,
WinForms, OpenCvSharp, Haar detection, and implemented local LBPH. It
intentionally omits
employees, attendance rules, persistence databases, reports, and exports. Only
the reference project's separation, validation, unknown-result handling,
local-first privacy, testing, and cleanup lessons are retained.
