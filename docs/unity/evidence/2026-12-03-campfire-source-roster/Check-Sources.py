import hashlib
import json
import pathlib
import re
import subprocess

root = pathlib.Path(__file__).resolve().parents[3]
source = root / 'engine/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs'
bindings = re.findall(r'new CampfireSourceBinding\("([^"]+)","([a-f0-9]{40})","([^"]+)","([a-f0-9]{64})"\)', source.read_text(encoding='utf-8'))
rows = []
for identity, revision, path, expected in bindings:
    result = subprocess.run(['git', 'show', revision + ':' + path], cwd=root, capture_output=True)
    actual = hashlib.sha256(result.stdout).hexdigest() if result.returncode == 0 else None
    rows.append({'id': identity, 'revision': revision, 'path': path, 'expectedSha256': expected,
                 'actualGitFileSha256': actual, 'matches': actual == expected,
                 'gitBlob': subprocess.check_output(['git','rev-parse',revision+':'+path],cwd=root,text=True).strip()
                    if result.returncode == 0 else None})
report = {'status': 'PASS' if bindings and all(row['matches'] for row in rows) else 'FAIL',
          'scope': 'Independent exact raw Git file hashes for every compiled source binding',
          'projectionSha256': hashlib.sha256(source.read_bytes()).hexdigest(), 'bindings': rows}
destination = pathlib.Path(__file__).parent / 'SOURCE_BINDING_VERIFICATION.json'
destination.write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
print(json.dumps({'status':report['status'],'count':len(bindings),'mismatches':[row for row in rows if not row['matches']]}))
raise SystemExit(0 if report['status'] == 'PASS' else 1)
