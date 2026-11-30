# User Guide

## Current availability

PR #05 retains the PR #04 voluntary enrollment and local LBPH workflow while
hardening cancellation, stale-result rejection, deletion, and shutdown cleanup.

## Install and launch the application

1. Use Windows 10 or 11 x64.
2. Install the .NET 10 SDK matching `global.json`.
3. Clone the repository.
4. Run:

```powershell
dotnet restore FaceRecognition.slnx
dotnet build FaceRecognition.slnx --configuration Release --no-restore
dotnet run --project src/FaceRecognition.App/FaceRecognition.App.csproj
```

The application opens on **Tanıma**. The initial status is truthful: zero
detected faces, no predicted label or LBPH distance, camera stopped, and model
unavailable. A webcam is not opened and no personal data is created.

## Current navigation

- **Tanıma:** preview surface, source controls, result/status cards, and feedback.
- **Veri Seti:** consent, labels, sample counts, training, label deletion, and complete reset.
- **Ayarlar:** local camera/model/storage information and privacy boundary.

Use Tab to move through navigation and available actions. While Idle,
**Kamerayı Durdur** and **Önizlemeyi Temizle** are disabled.

## Current recognition workflow

### Prepare voluntary samples

1. Open **Veri Seti** and enter a nickname or display label.
2. Confirm that you own the images or have informed voluntary consent.
3. Add the label, select it, and choose local sample images explicitly.
4. Each enrollment image must contain exactly one detected face. Only a
   normalized 100 × 100 grayscale crop is stored; the original is not copied.
5. Create at least two labels with at least one valid sample each, then choose
   **LBPH Modelini Eğit**. Multiple varied samples are recommended, but no
   quality or accuracy level is promised.

### Use the camera

1. Open **Tanıma** and select **Kamerayı Başlat**. Camera index 0 is opened only
   after this visible action.
2. If available, the preview appears and the camera status becomes active.
   Green rectangles mark experimental face-like regions and the count updates.
3. Select **Kamerayı Durdur** to cancel capture and release the device. Closing
   the form performs the same cleanup.

If the camera is missing, busy, disconnected, or blocked by Windows privacy
settings, the application shows a Turkish error and enables recovery. Select
**Önizlemeyi Temizle**, correct the device/permission problem, and retry. No
frame is saved automatically.

### Select an image

1. Select **Görüntü Seç**.
2. Choose a readable `.jpg`, `.jpeg`, `.png`, or `.bmp` file no larger than
   25 MiB. Cancelling the dialog leaves the current state unchanged.
3. The decoded image is checked locally. Every valid returned region is outlined
   in green and included in **Algılanan yüz**. Zero is a valid no-face result.
   The image is not copied into the project or uploaded.
4. Select **Önizlemeyi Temizle** to dispose the display and return to Idle.

An invalid extension, empty file, oversized file, missing file, permission
failure, corrupt image, or missing/invalid cascade produces an actionable
Turkish message. If the recognition model is missing or invalid, face detection
continues and the model status becomes unavailable.

### Understand detection results

A green rectangle means the Haar cascade returned a face-like region. Haar can
miss profiles, small faces, difficult lighting, or occlusion and can produce
false positives. The count is the number of valid returned regions, not a count
of verified people or identities.

### Understand recognition results

`Bilinmiyor` means the nearest candidate exceeded the provisional distance
threshold. A displayed LBPH value is distance: lower generally means closer
under this local model, but it is not probability, confidence, accuracy, or
verified identity. Multiple faces show individual overlay labels/distances.

### Remove local data

Use **Seçili Etiketi Sil** to remove that label, all its normalized crops, and
the now-stale model. Use **Yerel Veriyi Sıfırla** to remove all labels, crops,
metadata, and the trained model after confirmation. The application cannot
guarantee secure erasure from backups or SSD history.

During image loading, training, deletion, or shutdown, conflicting controls are
temporarily disabled. Cancellation restores a usable state; closing the form
waits for active operations and releases camera, OpenCV, model, storage, token,
and display resources before exit.

## Responsible use

Keep the camera visible, obtain consent, do not upload or commit samples, and do
not use a prediction for attendance, access, discipline, safety, or any other
high-impact decision.
