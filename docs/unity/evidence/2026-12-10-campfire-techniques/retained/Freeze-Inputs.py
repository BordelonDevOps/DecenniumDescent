import hashlib
import json
import pathlib
import subprocess
import zipfile
from datetime import datetime, timezone

root = pathlib.Path(__file__).resolve().parents[3]
engine = root / 'engine'
package = engine / 'com.decennium.foundation'
stamp = datetime.now(timezone.utc).strftime('%Y%m%dT%H%M%S%fZ')
destination = pathlib.Path(__file__).parent / ('inputs-' + stamp)
destination.mkdir()
patterns = ['Runtime/Core/*.cs', 'Runtime/Persistence/*.cs', 'Laboratory/Model/*.cs', 'Tests/EditMode/*Cases.cs']
expanded_package = pathlib.Path('\\\\?\\' + str(package.resolve()))
files = sorted({package/p.relative_to(expanded_package) for pattern in patterns for p in expanded_package.glob(pattern)})
rows = []
with zipfile.ZipFile(destination / 'compiler-inputs.zip', 'w', zipfile.ZIP_DEFLATED) as archive:
    for path in files:
        data = pathlib.Path('\\\\?\\' + str(path.resolve())).read_bytes()
        relative = path.relative_to(engine).as_posix()
        rows.append({'path': relative, 'bytes': len(data), 'sha256': hashlib.sha256(data).hexdigest()})
        archive.writestr(relative, data)
report = {'schemaVersion': 1, 'scope': 'Exact raw compiler inputs before invocation, for Campfire source-built Covering Fire and Warning Shot, including failed build candidates',
          'baselineCommit': subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=root, text=True).strip(),
          'capturedUtc': datetime.now(timezone.utc).isoformat(), 'sources': rows,
          'archiveSha256': hashlib.sha256((destination / 'compiler-inputs.zip').read_bytes()).hexdigest()}
(destination / 'source-inventory.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
print(json.dumps({'sources': len(rows), 'directory': str(destination), 'archiveSha256': report['archiveSha256']}))
