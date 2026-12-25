# Pilot Capture — FlightDeck native integration preview

Build `0.1.0-flightdeck-preview.1` retains the existing .NET 10 / Avalonia native
application and all four job routes. It consumes the exact private native
`VolumePilot.FlightDeck.Avalonia` adapter **0.1.0-preview.4** of approved design
contract **0.3.0**, independently versioned in the FlightDeck repository (PR6).
No React, web view or Component Studio is embedded.

`vendor/flightdeck/provenance.json` records source commit and package SHA-256.
`NuGet.config` resolves the committed package locally; central package management
pins its version. Shared generated tokens, both themes, local Inter, original
VolumePilot logo treatments, aircraft forward actions, native controls and view
preferences come from the adapter. Do not edit the package or copy its resources
into Capture. For upgrades, build an approved exact FlightDeck source revision,
verify it, replace the versioned artifact and update provenance + central pin in
one reviewed change. Restore the previous pin/artifact to roll back.

Capture owns window composition, camera and folder input, domain services,
rosters, original preservation, assignment, processing and status. Existing
workflow-specific column arrangements and job configurations remain. No schema,
subject identifier, original-image write or assignment rule changes are included.

## Review this build

1. Extract the complete Windows x64 ZIP into a new folder and run
   `PilotCapture.Desktop.exe`. This is an unsigned self-contained preview.
2. Choose Signature Dark / Executive Light and Compact / Desktop / Touch in the
   shared header. Close/reopen Capture and confirm preferences are retained.
3. Open Print on Site Team Only, Team and Individuals, Team Volume and Action.
   Confirm recognizable workflow tools, readable labels and accessible return
   controls. Action retains its existing routing-focused layout.
4. In a portrait workflow, select an image and adjust **Left / right**, **Up /
   down**, and **Zoom**. Use Reset or Fit; keyboard arrows work on focused sliders.
   Drag with one pointer; pinch/expand with two touch contacts. The single 4:5
   display is view-only: originals, export/print roles and assignments are not
   changed. Fit shows the largest centered 4:5 area. New images take priority over
   a previously selected image and retain the view framing.
5. Use the experimental **Camera / folder input test** for direct Canon input or
   a folder of JPEGs. The licensed Canon x64 runtime is bundled in the private
   ZIP and discovered automatically; no DLL picker or separate runtime setup.
   This input window remains isolated from production subject assignments and
   printing. See `canon-hardware-test.md`; physical R6 Mark II support is pending.
6. Check a known roster job, participant correction, image roles/rejection and
   existing output workflow before paid use. Report screenshots, window size,
   density/theme, camera source and exact error text if anything is clipped.

Preferences are separate from job data at
`%LOCALAPPDATA%/VolumePilot/PilotCapture/interface.json`. Missing or malformed
preferences fall back safely. Window geometry/panel resizing and a complete
operational diagnostics shell are subsequent work, not simulated here. The
footer accurately states that cloud synchronization is not configured.

## Validation

- Native adapter: both themes/all densities, 640 and 1000px layout bounds,
  rendered frames, corrupt/missing preferences and roundtrip, touch pan/pinch,
  keyboard zoom, fit and retained framing pass headless checks.
- Actual Capture chooser, both Print workflows, Action and roster windows render
  in both themes; minimum-size preview/Reject checks pass. Desktop test project
  builds; full Windows/WinRT workflow suite and physical touch require Windows.
- Application tests: 37 pass. SQLite migration tests: 17 pass. Native Windows
  CI remains the authority for file-sharing and WinRT workflow tests; Linux does
  not enforce the Windows exclusive file-handle behavior.
- FlightDeck web build, 10 token/contrast tests, package build and independent
  consumer build pass. The full FlightDeck web/browser CI job also passes;
  local browser launch is unavailable.
- Windows package is cross-compiled. Camera DLL execution and actual R6 Mark II
  capture/card/reconnect behavior must be verified on the operator's hardware.
