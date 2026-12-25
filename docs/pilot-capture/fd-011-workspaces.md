# FD-011 native workspace preview.2 — visual integration phase
Baseline: VolumePilot `07f3ab5df0406471cad3a3a3abbb477a3eeff42e` (PR 28).
Approved layout reference: FlightDeck Studio 0.6.0, FlightDeck PR 9,
`854ca38533a79c2674c1b4b4c40fdff4cf9709bf`. The native adapter stays pinned to
`0.1.0-preview.5` (design 0.3.0); the base palette, semantic themes, sizing and
type tokens are identical between these revisions. 0.6 adds studio theme
metadata, not a native adapter upgrade. The header differentiates layout reference
from the actual native theme version.

## Implemented
- Native five-workspace redesign with actual existing commands and named controls.
- Print-on-site team & individual: team search and player slots on left, large
  center preview and horizontally virtualized recent filenames, right monitor,
  framing, color and image role controls. Team-only removes player controls but
  preserves team selection and rejection. Action remains available with all
  verification and routing controls, with a vertical virtualized image list.
- Team Volume: team/subject search and roster on left, image and filmstrip in
  center, framing, roles, reject/restore, edit and completion on right.
- Session and files: compact two-column organization; setup and destination
  paths remain read-only, with original folder pickers, exports and actions.
- Job selection: compact cards and utilities, with reset in its own disclosure
  and original confirmation dialog unchanged. Unavailable workflows stay disabled.
- Existing app local dark/light, density and preview preferences stay intact.
  No production service, camera handler, DB, filename or metadata logic rewritten.
- Layout bounds assertions for touch at representative logical sizes.

## Limitations / next phase
This is a native fixed-layout workspace preview, **not yet a complete FlightDeck
template renderer**. No catalog requests, published template caching, nested
split/tab rendering, per-studio permissions, station assignments or custom
panel reordering are active. The current shared native adapter is still 0.3.0.
These need a separate native runtime milestone before FD-011 is complete.
No physical Windows touchscreen / camera testing was performed here. The image
strip for the Print workflows shows names/status rather than decoded thumbnails
to avoid adding new image decoding work to rapid capture.

## Rollback
Keep the previous `PilotCapture-0.1.0-flightdeck-preview.1-win-x64.zip` extracted
separately. Close the newer app before launching the older one; do not run both
against the same hot folder or database simultaneously. No data migration or
operational reset is necessary for this UI-only preview. For source rollback,
use the PR 28 branch/commit above. Never reset local capture data just to change
the interface.
