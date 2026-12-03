import hashlib
import io
import json
from pathlib import Path
import subprocess
import sys

artifact = Path(__file__).resolve().parent
repo = artifact.parents[2]
build = artifact / sys.argv[1]
read = lambda p: json.loads(p.read_text(encoding='utf-8-sig'))
sha = lambda b: hashlib.sha256(b).hexdigest()
git = lambda *args: subprocess.check_output(['git', *args], cwd=repo)
compiled = read(build / 'results.json')
expected = {'engine/' + entry['path'].replace('\\', '/'): entry['sha256'] for entry in compiled['sourceHashes']}
staged = [p.decode('utf-8') for p in git('diff', '--cached', '--name-only', '-z').split(b'\0') if p]
for name in staged:
    raw_hash = sha((repo / name).read_bytes())
    assert name not in expected or raw_hash == expected[name], name
    expected[name] = raw_hash
payload = ('\n'.join(':' + name for name in expected) + '\n').encode('utf-8')
output = subprocess.run(['git', 'cat-file', '--batch'], cwd=repo, input=payload,
                        stdout=subprocess.PIPE, stderr=subprocess.PIPE, check=True).stdout
stream = io.BytesIO(output)
entries = []
for name, expected_hash in expected.items():
    header = stream.readline().decode('utf-8').strip().split()
    assert len(header) == 3 and header[1] == 'blob', (name, header)
    data = stream.read(int(header[2]))
    assert stream.read(1) == b'\n'
    actual_hash = sha(data)
    assert actual_hash == expected_hash, (name, expected_hash, actual_hash)
    entries.append({'path': name, 'sha256': actual_hash, 'gitBlob': header[0]})
assert stream.read() == b''
report = {'status': 'PASS', 'head': git('rev-parse', 'HEAD').decode().strip(),
          'branch': git('branch', '--show-current').decode().strip(),
          'compiledSourcesVerified': len(compiled['sourceHashes']), 'stagedPaths': staged,
          'scope': 'All compiler inputs match staged/unchanged index blobs; all currently staged paths match working bytes. No commit, push or runtime acceptance is inferred.',
          'entries': entries}
(build / 'INDEX_SOURCE_VERIFICATION.json').write_text(json.dumps(report, indent=2)+'\n', encoding='utf-8')
print(json.dumps({'status': report['status'], 'compiledSourcesVerified': report['compiledSourcesVerified'],
                  'stagedPaths': len(staged), 'uniqueIndexBlobsVerified': len(entries)}))
