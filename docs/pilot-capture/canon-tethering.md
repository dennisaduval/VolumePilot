# Direct Canon tethering

Status: experimental isolated Canon USB test window implemented in
`0.1.0-canon-test.2`. See [hardware test instructions](canon-hardware-test.md).
It includes SDK object/state callbacks, physical/software shutter reception,
card-and-host destination requests, JPEG validation, unassigned test-folder
publication, original-name sidecars and preview. Production job assignment,
automatic recovery/reconnect, deduplication, full FlightDeck integration and
verified camera compatibility remain unfinished.

The acceptance window now shares one preview intake queue between Canon USB and
a read-only JPEG folder source. It automatically locates the bundled x64 runtime
under the application directory; users do not select DLLs. The private runtime
bundle includes EDSDK.dll, EdsImage.dll, the supplied Canon agreement, restricted
rights and third-party notices, plus a SHA-256 runtime manifest. Vendor binaries
and license material remain outside Git. The bundle script takes a separately
provided SDK ZIP and agreement and rejects non-x64 PE files.

`CameraConnectionHost` serializes SDK commands and event polling on a dedicated
thread (STA on Windows). `CanonConnectionSdk` loads an explicitly supplied local
EDSDK.dll, initializes COM, discovers reported camera models, opens/closes a
session and releases references during shutdown. Its connection IDs are ephemeral
selection tokens, not persistent camera identity or subject-assignment keys.
The bindings compile on the development host but have not executed against the
Windows DLL or a camera. Shutter control is exposed only in the isolated test
window; its photos never enter an operational job or print folder. The test
callback currently handles download/publication synchronously on the SDK thread,
independently of the UI, and preserves pending bytes on failures. The more general
transfer publisher remains separate from this first native acceptance surface.

Target: Canon EOS R6 Mark II over USB on Windows x64, using the user-supplied
EDSDK 13.21.10. Preserve existing watched-folder and Smart Shooter integration.
Do not change buffered Action routing until native camera identity, capture-time
metadata and late-transfer handling meet the same acceptance requirements.

## SDK handling

Dennis supplied the Canon U.S.A. SDK agreement separately from the SDK ZIP.
Section 1 describes development for compatible Canon products; section 4
expressly permits SDK DLLs to accompany Developer Software. Sections 2 and 5
require downstream license conditions and notices when distributing it.
These observations record the supplied document, rather than certify legal
compliance or approve a shipping EULA.

Keep Canon's SDK ZIP, headers, sample source and reference documentation outside
Git. Implement our integration code separately; do not publish copied SDK samples
or manuals. Before a distributable includes Canon DLLs, prepare the required
end-user terms, restricted-rights/warranty notices and applicable third-party
acknowledgments, and review the exact runtime file manifest. Keep vendor binaries
out of FlightDeck, which must remain independent of camera integration.

## Native provider requirements

- Enumerate actual attached cameras, expose their reported identity and connect
  deliberately; never display a simulated camera as connected hardware.
- Serialize SDK work on a dedicated initialized Windows COM apartment with its
  event pump, retaining callback delegates and releasing native references.
- Support the physical shutter and, where verified, an explicit software shutter.
- Download to a unique temporary file, finish and validate the transfer, then
  atomically publish a completed file to the existing ingest boundary. Never let
  folder intake see an incomplete SDK download.
- Preserve original filenames and capture metadata; use internal stable IDs for
  storage. Do not acknowledge a failed transfer as successfully received, and do
  not delete camera originals as an implicit part of receiving a photo.
- Preserve the subject context recorded for a capture/transfer; a delayed frame
  must not silently follow a later subject selection. Hold ambiguous frames for
  deliberate correction, especially after disconnects or restarts.
- Surface busy, disconnected, transfer-failed and storage-full states accurately.
  SDK operations must not block the Avalonia UI thread.
- Keep licensed runtime loading explicit and report missing/incompatible DLLs as
  unavailable functionality; retain folder intake as an operational alternative.

## Verification gates

Use a fake SDK boundary for ordering, cancellation, duplicate callbacks, failed
downloads, late frames and disconnect/reconnect tests. These establish application
behavior only. Physical R6 Mark II, USB cable, camera firmware and Windows station
tests are required before claiming compatibility. Measure shutter-to-durable-file
and shutter-to-visible-preview timing against Smart Shooter with identical JPEG
settings, bursts and storage; SDK support does not establish a speed improvement.
