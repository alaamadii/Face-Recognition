# User Guide

## Current availability

PR #03 provides visible camera start/stop, local image selection, and offline
face detection. Valid detected regions are outlined in green and counted.
Dataset management, training, and identity recognition remain unavailable, so
the label and LBPH distance fields stay empty.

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
- **Veri Seti:** planned-feature information for voluntary samples and training.
- **Ayarlar:** planned camera/model/storage information and privacy boundary.

Use Tab to move through navigation and available actions. While Idle,
**Kamerayı Durdur** and **Önizlemeyi Temizle** are disabled.

## Planned recognition workflow

### Prepare voluntary samples — planned PR #04

Open Veri Seti, choose a label, and explicitly select clear images belonging to
you or an informed volunteer. The application will validate supported formats
and usable faces. At least two sample classes/labels are required. Choose Train
Model only after validation succeeds.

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
Turkish message. Identity recognition remains planned for PR #04.

### Understand detection results

A green rectangle means the Haar cascade returned a face-like region. Haar can
miss profiles, small faces, difficult lighting, or occlusion and can produce
false positives. The count is the number of valid returned regions, not a count
of verified people or identities.

### Understand results — planned PR #04

“Unknown” means no acceptable local match was produced. A displayed LBPH value
is distance: lower generally means closer under the trained local model, but it
is not a probability, accuracy score, or verified identity.

### Remove local data — planned PR #04

Use Dataset deletion for selected samples and Reset Local Data for all samples,
label metadata, and the trained model. Confirm the operation. The application
cannot guarantee secure erasure from filesystem backups or SSD history.

## Responsible use

Keep the camera visible, obtain consent, do not upload or commit samples, and do
not use a prediction for attendance, access, discipline, safety, or any other
high-impact decision.
