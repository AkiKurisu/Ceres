# Screenshot Capture

| Field | Value |
|---|---|
| Version | 1.1.2 |
| Status | Living |
| Date | 2026-11-30 |

Screenshot capture owns camera submission and delivery of a readable image. The requesting host selects the source and output extent.

## Offscreen Capture

A dedicated, unscheduled camera copies the source view and renders to the capture target. The source camera keeps its output, settings and existing frame state. A capture renders a final image either directly or after one renderer-requested preparation submission. Both submissions use the same camera, scene update and output extent. A renderer that does not participate receives one submission.

Preparation and completion are submission outcomes. Capture does not infer readiness from game-frame count. The camera remains unscheduled while the submitted image is read back. A failure returns no image and releases capture ownership. Resources that the GPU still needs remain valid through readback or submission completion.

## Other screenshot paths

Immediate camera capture uses one manual render without requesting Offscreen Capture from the pipeline. It returns the readback format corresponding to the requested render target.

Screen capture reads the presented output and does not render a second camera.
