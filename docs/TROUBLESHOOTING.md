# Troubleshooting

## SDK selected incorrectly

**Symptom:** `A compatible .NET SDK was not found.`

**Check:** run `dotnet --info` and inspect `global.json`.

**Recovery:** install .NET SDK 10.0.402 or a permitted patch in its feature band.
Do not change the target framework merely to hide an environment problem.

## NuGet restore fails

**Symptom:** packages cannot be downloaded or resolved.

**Check:** network access, NuGet source configuration, and the exact versions in
`Directory.Packages.props`.

**Recovery:** restore connectivity to `https://api.nuget.org/v3/index.json`, then
run `dotnet nuget locals all --list` and retry. Clear caches only when corruption
is evidenced; do not remove package pins.

## OpenCvSharp native DLL does not load

**Symptom:** `DllNotFoundException`, `TypeInitializationException`, or a native
load failure.

**Check:** Windows x64 process, full `OpenCvSharp4.Windows` package, Release
output runtimes, and integration smoke test.

**Recovery:** restore/build for x64, confirm antivirus did not quarantine native
files, and avoid the Slim or wrong-architecture runtime. Record the complete
inner exception.

## Camera unavailable

**Symptom:** Start cannot open the selected index.

**Check:** Windows Settings > Privacy & security > Camera, another application
using the device, camera index, driver, and physical connection.

**Recovery:** close competing software, grant desktop-app permission, reconnect
the camera, select **Önizlemeyi Temizle**, and retry. PR #02 opens default index
0; selectable camera indices are deferred.

## Camera frame cannot be read

Stop capture, release the device, and retry once after checking the connection.
Do not leave the application in an active state after read failure.

## Selected image is invalid

Choose a readable local `.jpg`, `.jpeg`, `.png`, or `.bmp` file no larger than
25 MiB. Renaming a non-image file does not make it valid because content is
decoded before display. Confirm the file still exists and your Windows account
can read it.

## Detection model missing or invalid

The official reviewed Haar XML must exist at
`assets/models/haarcascade_frontalface_default.xml` below the application output
and match the SHA-256 recorded in `assets/models/README.md`. Rebuild the App to
copy the committed asset. Do not download a random replacement or disable the
checksum test.

## No rectangle or unexpected rectangle

Haar detection is sensitive to face size, frontal pose, lighting, contrast, and
occlusion. Use an evenly lit frontal view with a face at least 30 × 30 source
pixels. A zero result is not an application error, and a rectangle is not proof
of identity. Record repeatable false positives or misses for later parameter
review; do not silently tune parameters against one private image.

## Trained model unavailable or stale

Add at least two voluntary labels with one valid sample each and train again.
Adding or deleting any label/sample intentionally removes the stale model. If
model metadata and files disagree, reset/retrain rather than attempting
recognition with unknown mappings.

## No face or multiple faces during enrollment

Use a clear, front-facing sample containing exactly one participating person.
Improve even lighting, reduce occlusion, and avoid small faces. Detection during
normal recognition may show multiple faces, but an enrollment sample should be
unambiguous.

## Local dataset metadata is invalid

Do not edit `dataset.json`, GUID directories, `model.json`, or `lbph.yml`
manually. Use confirmed **Yerel Veriyi Sıfırla** to remove inconsistent local
state, then enroll consented samples again. Never copy another person's model or
metadata into this directory.

## A dataset or training operation is already running

Wait for the visible operation status to finish. PR #05 rejects a duplicate
dataset command or a second LBPH training call rather than allowing concurrent
writes. If the window is closing, let shutdown complete instead of starting a
new operation.

## Local label or reset deletion fails

Close software that may be scanning or locking `local-data/`, verify the current
Windows account owns the directory, and retry the same confirmed action. Label
metadata is published consistently before crop cleanup, so a retry can remove an
orphaned generated directory. Do not manually redirect or move the configured
root outside `local-data/`.

## The model becomes unavailable while faces are still outlined

This is the safe fallback. A dataset mutation removes the stale model, and a
cached recognizer rechecks that model files still exist. Detection continues;
review the Dataset counts and retrain only after the intended samples are ready.

## Prediction is unexpectedly Unknown or incorrect

LBPH distance is sensitive to lighting, pose, crop alignment, and sample
variation. The threshold 70.0 is provisional and unevaluated. Add only consented
clear samples and retrain; do not reinterpret distance as probability or tune a
threshold to make one private example appear successful.

## CI differs from local results

Confirm the committed `global.json`, package lock/pins, x64 target, clean Release
build, format check, and absence of machine-local files. CI intentionally has no
camera and no private dataset.

## A manual check cannot control a confirmation dialog

Windows input isolation, elevation differences, or the secure desktop can block
UI automation even when the foreground application is responsive. Do not
disable Windows security or confirm destructive deletion merely to satisfy an
automation script. Record the interaction as Not run, use a normal visible
human check when authorized, and keep isolated deletion/reset tests as separate
implementation evidence.

## A screenshot contains desktop or personal content

Do not commit it. Re-capture the real Release application window only, using an
idle or empty state with no face, volunteer label, personal path, notification,
or secret. Review the complete PNG before staging it. Never edit successful
recognition values into a submission image.
