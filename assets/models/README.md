# Detection model assets

PR #03 includes OpenCV's official frontal-face Haar cascade:

- **File:** `haarcascade_frontalface_default.xml`
- **Upstream version:** OpenCV `4.13.0`
- **Source:** <https://github.com/opencv/opencv/blob/4.13.0/data/haarcascades/haarcascade_frontalface_default.xml>
- **Raw source:** <https://raw.githubusercontent.com/opencv/opencv/4.13.0/data/haarcascades/haarcascade_frontalface_default.xml>
- **SHA-256:** `0F7D4527844EB514D4A4948E822DA90FBB16A34A0BBBBC6ADC6498747A5AAFB0`
- **Embedded cascade notice:** Intel Open Source Computer Vision Library terms,
  retained verbatim at the top of the XML file.
- **OpenCV repository license:** Apache License 2.0 at the pinned `4.13.0` tag.

The file is committed for offline use and copied to the application output at
build time. The application never downloads a detector dynamically.

Locally trained recognition models do not belong here; they remain under the
ignored `local-data/` boundary.
