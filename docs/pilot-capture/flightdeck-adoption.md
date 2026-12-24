# Pilot FlightDeck adoption for Capture

Status: design intake started 24 December 2026; full visual implementation awaits
the finalized FlightDeck specification and assets. This document records the
known direction and the Capture integration requirements. It does not declare
the older September Brand Style Guide v2 to be the new design system.

## Confirmed direction

The 12 December discussion approved the Pilot FlightDeck v0.1.0 direction:
Signature Dark Matte and Executive Light, Inter, orange main actions, blue
selection, semantic status colors, subtle surface depth, clear hierarchy and
visual flow without decorative clutter. Accessibility, touch use, responsive
layouts, persistent version visibility and future white-label support are
cross-application requirements.

The finished design-system artifact, authoritative tokens, component states,
font/logo assets and visual samples have not been located in the connected
repository or saved files. The suggested `Pilot-FlightDeck` repository has not
been verified. Preliminary palette examples are not a complete component
contract. Obtain the actual guide/link before treating values as final.

## Capture application requirements

Preserve the existing event-tested capture workflows while applying the system.
Keep the 4:5 portrait closeup and athlete-only history for portrait capture.
Team, athlete, photographed status, active color and transfer state must remain
visible. Search returns all matching teams and shows team context for athletes.
Keep Add Team/Add Player and participant editing reachable without scrolling.
Next Player skips staff; revisiting a person preserves their existing choices.

Action remains focused on routing and transfer status, without image previews
or face processing. Present incoming, pending output and held review counts
separately, and distinguish archived photos from the camera's invisible buffer.
Changing teams must preserve capture-time routing for late photos.

Keep touch targets at least the existing 48-pixel minimum, adequate text size,
visible keyboard focus, meaningful disabled states and text alongside color.
Keep the selected image filename legible alongside pose/rejection markers.
Do not hide working controls behind new animation or decorative effects.

## Design handoff needed

The visual implementation needs the versioned source and exact light/dark
semantic tokens, typography/font distribution, spacing/density rules, control
states (focus, hover, selected, disabled, validation), status contrast, and
approved desktop/touch examples. Record their version and location here when
provided. Confirm the default theme and how an operator changes it from that
source rather than guessing.

Then implement shared Avalonia resources and components, apply them to the job
chooser, fast capture, Team Volume and supporting dialogs, and add a persistent
application/build version. Validate contrast, keyboard/touch use, preview
geometry and critical controls on CAPTURE-10 at Windows scaling settings used
at events. Capture throughput and queue/routing behavior are acceptance gates.

The filename/export work in [file naming](file-naming.md) is independent of this
visual handoff. Current controls retain the existing theme until the finalized
FlightDeck contract is available.
