# Canon USB hardware test — 0.1.0-canon-test.1

This is an experimental Windows x64 test build, not a production release and not
the completed FlightDeck integration. It provides an isolated Canon SDK test
window. Do not use it for a paid session. Physical R6 Mark II compatibility,
transfer performance, reconnect behavior and card retention are not yet verified.

## Start

1. Extract the entire versioned build ZIP to a new folder. Run
   `PilotCapture.Desktop.exe`; no .NET installation is required. Windows may warn
   that the development executable is unsigned.
2. Extract your Canon SDK ZIP separately. Keep `EDSDK_64/Dll/EDSDK.dll` and
   `EDSDK_64/Dll/EdsImage.dll` together. The application ZIP does not include Canon
   SDK binaries or manuals.
3. Close Smart Shooter and EOS Utility. Use one R6 Mark II, a working USB cable,
   a charged battery/external power and a memory card with free space. Set JPEG
   capture for this first test. Leave RAW/HEIF and multi-camera testing for later.
4. In the job chooser, open **Canon USB tethering test · experimental**. Select
   **Choose EDSDK.dll** and choose `EDSDK_64/Dll/EDSDK.dll` from your extracted SDK.
5. Select **Discover cameras**, choose the reported camera, then **Connect**.

## Check

- Press the camera's physical shutter once. Confirm one JPEG is shown in the
  preview, the receive count advances once, and the original remains on the card.
- Press **Take test photo** once. Confirm a new exposure and JPEG reception.
- Take ten deliberately spaced JPEGs. Compare exposures, card files and received
  count. Note missing/duplicate frames, error messages, lag or a frozen window.
- Use **Disconnect**, then **Discover cameras** and **Connect** again. Verify one
  new frame. With no transfer active, test unplugging/replugging USB and perform
  the same reconnect sequence. Record whether restarting the test window or
  application is necessary; automatic reconnect is not implemented.
- Close the test window after transfers finish. Check the camera save-destination
  setting: the test requests card-and-host output and attempts to restore its
  previous setting on disconnect. Confirm card files are still present.

The window displays its separate test folder under
`%LOCALAPPDATA%/VolumePilot/PilotCapture/CanonTetherTests/`. JPEGs have unique
generated names; JSON sidecars retain original camera filenames and the raw SDK
camera timestamp. No team/athlete is assigned and no production print output is
generated. Interrupted or rejected transfers may remain as `.pending` files;
keep them for troubleshooting. There is no automatic recovery/replay or cleanup.

If preview decoding fails, check whether the saved JPEG opens in another image
viewer. If an operation stalls, do not repeatedly click Capture. Retain card
originals and report the last log entry. Do not test disconnect during a transfer
until ordinary reception and idle reconnect have passed.

Report Windows version, camera firmware, SDK DLL path/version, camera settings,
USB setup, which steps passed, any count mismatch, and the exact visible error.
The initial build was cross-compiled on Linux; native Windows startup, Canon DLL
execution and physical-camera behavior require these tests. Simulated connection
and transfer tests establish application logic only.
