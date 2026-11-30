# Local private data

This ignored directory contains only user-created local state:

```text
dataset.json
samples/<generated-label-guid>/<generated-sample-guid>.png
model/lbph.yml
model/model.json
```

Samples are 100 × 100 normalized grayscale face crops created only from images
the user explicitly selects after confirming ownership or informed consent.
Original images and camera frames are not saved. Display labels are metadata;
generated GUIDs are used for every directory and filename.

Adding or deleting dataset content invalidates the trained model. The Dataset
view can delete a selected label and its crops or reset this entire directory.
Training is serialized with dataset mutations. Metadata/model replacement uses
temporary local paths, and label deletion keeps a consistent retry state if a
filesystem cleanup fails.
Never commit, copy, or share any content from this directory. Filesystem reset
does not guarantee secure erasure from backups or SSD history.

Final submission review on 2026-11-30 confirmed zero generated sample, label,
metadata, capture, export, or model entries. This README is the only tracked
file in local-data. Public application screenshots contain no biometric/private
data and are stored separately under docs/screenshots.
