# Architecture Decision Records

## ADR-001 — Use layered .NET 10 Windows architecture

- **Status:** Accepted
- **Context:** The assignment requires C#, Windows Forms, OpenCV, OOP, and
  testable organization without recreating a large business system.
- **Alternatives:** single WinForms project; full clean-architecture solution;
  lightweight App/Core/Infrastructure layers.
- **Decision:** Use App, Core, and Infrastructure plus separate Core and native
  integration tests.
- **Rationale:** This isolates native/UI dependencies while remaining small
  enough to explain in a course review.
- **Consequences:** Mapping is required at layer boundaries; Core can run without
  Windows or OpenCV.

## ADR-002 — Retain OpenCvSharp4 full Windows package

- **Status:** Accepted for this assignment
- **Context:** OpenCvSharp5 is recommended upstream for many new applications,
  but the project brief and verified examples use OpenCvSharp4/LBPH. The deadline
  favors a stable, known API.
- **Alternatives:** OpenCvSharp5; Emgu CV; OpenCvSharp4.Windows Slim; full
  OpenCvSharp4.Windows.
- **Decision:** Pin `OpenCvSharp4.Windows` 4.13.0.20261107.
- **Rationale:** It supports .NET 10 through its .NET 8+ assets and bundles the
  Windows x64 runtime, video I/O, GDI extensions, and OpenCV contrib face module.
  Slim omits video I/O and contrib and therefore cannot meet camera/LBPH needs.
- **Consequences:** Windows x64 is the supported deployment boundary. Upgrading
  package family requires a dedicated compatibility decision and tests.

## ADR-003 — Haar cascade plus LBPH

- **Status:** Accepted and implemented; real-person threshold evaluation Not run
- **Context:** The assignment needs understandable offline detection and basic
  recognition for a small voluntary dataset.
- **Alternatives:** DNN detector/embedding model; Eigenfaces/Fisherfaces; Haar +
  LBPH.
- **Decision:** Use Haar frontal-face detection and local LBPH recognition.
- **Rationale:** Both are available in the selected OpenCV runtime, run locally
  on CPU, and are appropriate for an educational demonstration.
- **Consequences:** Accuracy is limited; normalization and unknown thresholds
  need local evaluation. No score may be called probability.

## ADR-004 — Local filesystem without a database

- **Status:** Accepted
- **Context:** Samples, label metadata, and one model need simple local storage.
- **Alternatives:** SQLite; cloud storage; local files and JSON.
- **Decision:** Use ignored local directories and System.Text.Json metadata.
- **Rationale:** This minimizes scope and makes consented data easy to inspect and
  delete.
- **Consequences:** Later code must validate paths, write atomically, handle
  corruption, and delete related files consistently.

## ADR-005 — Explicit application state

- **Status:** Accepted
- **Context:** Camera, image, and training actions can conflict and native
  resources require ordered cleanup.
- **Alternatives:** infer state from enabled controls; mutable flags; immutable
  state transitions.
- **Decision:** Keep a UI-independent immutable `ApplicationState` and reject
  invalid transitions.
- **Rationale:** State rules can be tested without a camera or UI and later map
  directly to command availability.
- **Consequences:** New modes require transition and test updates.

## ADR-006 — Windows CI without camera hardware

- **Status:** Accepted
- **Context:** WinForms and the native Windows package must build in CI, but
  hosted runners do not provide a reliable physical webcam.
- **Alternatives:** Ubuntu CI with Windows cross-targeting; Windows CI; skip
  native tests.
- **Decision:** Run restore, format, Release build, Core tests, and a camera-free
  OpenCV/LBPH smoke test on `windows-latest`.
- **Rationale:** This validates the real native runtime without unreliable
  hardware assumptions.
- **Consequences:** Camera lifecycle acceptance remains a separately recorded
  manual/hardware test.

## ADR-007 — No license selected in PR #00

- **Status:** Accepted
- **Context:** Selecting a repository license is an ownership decision not
  provided by the user.
- **Decision:** Do not add a license until the repository owner chooses one.
- **Consequences:** Public visibility alone does not grant reuse rights; a later
  decision should address the project and third-party model notices.

## ADR-008 — Turkish presentation with English code

- **Status:** Accepted
- **Context:** The professor-facing assignment and mandatory operation names are
  Turkish, while the codebase and technical documentation use English.
- **Alternatives:** entirely English UI; bilingual labels; Turkish visible UI
  with English identifiers and documentation.
- **Decision:** Use concise Turkish labels and feedback in the desktop interface
  while keeping C# identifiers and technical documentation in English.
- **Rationale:** This matches the course context without duplicating every label
  or reducing code readability.
- **Consequences:** Future UI text must remain consistent and should be prepared
  for resource-based localization if a second language is later required.

## ADR-009 — Built-in responsive WinForms controls

- **Status:** Accepted
- **Context:** PR #01 needs a polished, scalable interface without adding a UI
  framework or coupling Core to WinForms.
- **Alternatives:** third-party component library; absolute-positioned controls;
  built-in layout containers plus a small repeated MetricCard control.
- **Decision:** Use TableLayoutPanel, FlowLayoutPanel, docking, font-based
  autoscaling, built-in controls, and one repository-owned MetricCard.
- **Rationale:** This keeps dependencies unchanged, supports the tested display
  scaling, and makes the interface explainable.
- **Consequences:** Visual behavior needs manual Windows validation; pixel-level
  UI tests remain intentionally excluded.

## ADR-010 — Managed encoded preview boundary

- **Status:** Accepted
- **Context:** Camera and image frames originate as native OpenCV objects, but
  Core must remain independent of OpenCV, drawing, WinForms, paths, and native
  ownership rules.
- **Alternatives:** expose `Mat`; expose `Bitmap`; copy raw pixel buffers; carry
  encoded managed bytes and dimensions.
- **Decision:** Copy frames into immutable managed PNG payloads with width and
  height before crossing the Core-facing contract.
- **Rationale:** Ownership is explicit, payloads are easy to test, and native
  resources can be disposed entirely within Infrastructure.
- **Consequences:** PNG encoding costs CPU per camera frame. PR #02 accepts this
  educational tradeoff and bounds UI work by keeping only the latest frame.

## ADR-011 — Bounded source input and latest-frame UI dispatch

- **Status:** Accepted
- **Context:** Camera callbacks can outpace WinForms painting, and arbitrarily
  large or malformed local images can harm responsiveness.
- **Alternatives:** queue every frame; use a timer; latest-frame replacement;
  accept any decoder-supported file size.
- **Decision:** Capture on a cancellable worker, retain only one pending frame,
  and marshal one callback at a time to the UI thread. Accept `.jpg`, `.jpeg`,
  `.png`, and `.bmp` files up to 25 MiB after content decoding succeeds.
- **Rationale:** Work remains bounded and failure messages can be specific while
  keeping the implementation small and explainable.
- **Consequences:** Intermediate camera frames may be dropped by design; other
  formats and oversized files are rejected rather than guessed or downsampled.

## ADR-012 — Pinned offline Haar cascade and bounded detection pipeline

- **Status:** Accepted
- **Context:** Face detection must work offline for camera and image sources,
  remain explainable, and never make CI depend on a webcam or network download.
- **Alternatives:** runtime model download; bundle an unversioned cascade;
  process every captured frame; pin a reviewed cascade and drop stale frames.
- **Decision:** Commit the official OpenCV 4.13.0 frontal-face cascade with its
  source, embedded notice, and SHA-256. Decode and preprocess in Infrastructure,
  return Core `FaceRegion` values, and render in App. Live processing uses a
  one-item `DropOldest` channel and one awaited UI dispatch.
- **Rationale:** Builds remain offline and reproducible, native ownership stays
  inside Infrastructure, and processing cannot create an unbounded backlog.
- **Consequences:** Frames may be intentionally skipped. Haar detection remains
  sensitive to pose, lighting, scale, and occlusion, and needs consent-safe
  manual positive/multi-face acceptance before the assignment claim is final.

## ADR-013 — Generated-ID local dataset and provisional LBPH decision

- **Status:** Accepted for the educational demonstration
- **Context:** Voluntary samples must remain deletable and private, while display
  labels must never become filesystem paths. Recognition also needs an honest
  Unknown result without pretending that LBPH distance is probability.
- **Decision:** Store only 100 × 100 normalized grayscale crops below generated
  label/sample GUIDs. Keep minimal versioned JSON metadata and an atomically
  replaced LBPH model directory. Use radius 1, 8 neighbors, an 8 × 8 grid, and
  isolate a provisional Unknown distance threshold of 70.0.
- **Rationale:** Generated IDs prevent path traversal through labels; normalized
  crops minimize retention; model invalidation prevents stale mappings; the
  explicit threshold avoids always reporting the nearest label.
- **Consequences:** Any dataset mutation removes the model and requires
  retraining. The threshold remains unevaluated until consent-safe manual tests
  and must not be described as confidence, probability, or accuracy.

## ADR-014 — Awaited operation registry and transactional local mutations

- **Status:** Accepted
- **Context:** UI state disabled conflicting buttons, but form close still needed
  a deterministic way to await in-flight image, dataset, and training work.
  Delayed callbacks and storage failures also needed explicit stale-result and
  consistency behavior.
- **Alternatives:** depend only on disabled controls; use a global service
  locator/task list; block form close synchronously; track named leases and
  latest-result tickets while keeping storage serialization local.
- **Decision:** App owns named active-operation leases and monotonic result
  tickets. Shutdown stops new leases, cancels, awaits existing leases and the
  bounded camera worker, then disposes services in ownership order. DatasetStore
  serializes training with mutations; deletion invalidates the model before
  metadata publication, and model replacement keeps a rollback backup.
- **Rationale:** The policy is small, deterministic, testable without hardware,
  and preserves existing layer boundaries without adding a framework.
- **Consequences:** A duplicate command is ignored or reported instead of
  running concurrently. Dataset mutations wait for training. Physical camera
  drivers can still have platform-specific blocking behavior, so repeated
  hardware shutdown remains a separately recorded manual check.

## ADR-015 — Public screenshots use truthful empty states

- **Status:** Accepted
- **Context:** Final submission evidence needs authentic application images, but
  recognition-success captures would require private biometric data and could
  overstate unperformed hardware/accuracy checks.
- **Decision:** Commit unedited Release-window captures of Recognition idle,
  empty Dataset, and local-processing information views only.
- **Rationale:** These images prove real UI presentation without retaining a
  face, volunteer label, path, secret, notification, or unrelated desktop
  content.
- **Consequences:** Screenshots are not camera, detection, recognition, or
  accuracy evidence. Such evidence remains Not run until separately authorized
  hardware and informed-consent conditions are satisfied.
