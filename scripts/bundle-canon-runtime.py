"""Bundle only licensed Windows x64 runtime DLLs and notices into a private test build.

Usage: python scripts/bundle-canon-runtime.py PUBLISH_DIR SDK_ZIP CANON_AGREEMENT
Never writes vendor material into the source tree. Canon samples/manuals are excluded.
"""
import hashlib
import json
import pathlib
import struct
import sys
import zipfile

publish, archive, agreement = map(pathlib.Path, sys.argv[1:])
if not (publish / 'PilotCapture.Desktop.exe').is_file():
    raise SystemExit('A published Windows application directory is required.')
terms = agreement.read_text(encoding='utf-8').strip().strip('`').strip()
if 'CANON U.S.A., INC. SOFTWARE DEVELOPMENT KIT LICENSE AGREEMENT' not in terms:
    raise SystemExit('The supplied Canon agreement is required.')
runtime = publish / 'runtimes' / 'canon' / 'win-x64'
runtime.mkdir(parents=True, exist_ok=True)
manifest = {}
with zipfile.ZipFile(archive) as sdk:
    for name in ('EDSDK.dll', 'EdsImage.dll'):
        data = sdk.read('EDSDK_64/Dll/' + name)
        pe_offset = struct.unpack_from('<I', data, 0x3c)[0]
        if data[:2] != b'MZ' or data[pe_offset:pe_offset+4] != b'PE\x00\x00' or struct.unpack_from('<H', data, pe_offset+4)[0] != 0x8664:
            raise SystemExit('The Canon runtime is not Windows x64: ' + name)
        (runtime / name).write_bytes(data)
        manifest[name] = hashlib.sha256(data).hexdigest()
    (runtime / 'THIRD-PARTY-NOTICES.txt').write_bytes(sdk.read('readme.txt'))
(runtime / 'CANON-SDK-LICENSE.txt').write_text(terms + '\n', encoding='utf-8')
(runtime / 'RESTRICTED-RIGHTS.txt').write_text(
    'RESTRICTED RIGHTS\nCanon SDK runtime remains owned by Canon.\n'
    'Use is subject to the accompanying Canon agreement, including its Canon-product restrictions, '
    'warranty and liability disclaimers.\nThis software is based in part on the work of the Independent JPEG Group.\n', encoding='utf-8')
(runtime / 'runtime-manifest.json').write_text(json.dumps({'architecture': 'win-x64', 'files': manifest}, indent=2) + '\n', encoding='utf-8')
print('Bundled Canon x64 runtime and required notices:', runtime)
