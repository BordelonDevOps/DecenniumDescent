from pathlib import Path
import subprocess,json,hashlib
root=Path.cwd();local=root/'engine/artifacts/admitted-command-surface/immediate-state-results'
out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/immediate-state-results'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(b):return hashlib.sha256(b).hexdigest()
head=subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip()
manifest=read(out/'MANIFEST.json');expected=read(local/'exact-files.json')
actual=subprocess.check_output(['git','diff-tree','--no-commit-id','--name-only','-r',head],text=True).splitlines()
assert sorted(actual)==sorted(expected),(actual,expected)
assert subprocess.check_output(['git','rev-parse','HEAD^'],text=True).strip()==manifest['baseline']
compiled=read(out/manifest['sourceInventory']);paths=[r['path'] for r in compiled]
proc=subprocess.Popen(['git','cat-file','--batch'],stdin=subprocess.PIPE,stdout=subprocess.PIPE)
raw,_=proc.communicate(('\n'.join(head+':'+p for p in paths)+'\n').encode());assert proc.returncode==0
at=0
for row in compiled:
 end=raw.index(b'\n',at);header=raw[at:end].split();assert header[1]==b'blob',header
 size=int(header[2]);start=end+1;blob=raw[start:start+size];at=start+size+1
 assert sha(blob)==row['sha256'],row['path']
for row in manifest['files']:assert sha((root/row['path']).read_bytes())==row['sha256'],row['path']
review=read(out/'INDEPENDENT_REVIEW.json');pins=[]
for group in [key for key in review if key.endswith('Pins')]:
 for pin in review[group]:assert (sha(subprocess.check_output(['git','show',pin['commit']+':'+pin['path']])) if 'commit' in pin else sha((root/pin['path']).read_bytes()))==pin['sha256'];pins.append(pin)
for row in manifest['assemblies']:assert sha((root/manifest['build']/row['path']).read_bytes())==row['sha256']
assert not subprocess.check_output(['git','status','--porcelain','--untracked-files=no'],text=True).strip()
record={'commit':head,'exactChangedFiles':len(expected),'compiledGitBlobsVerified':len(compiled),'reviewPinsVerified':len(pins),'dllsVerified':len(manifest['assemblies']),'trackedCheckout':'clean'}
(local/'commit-verification.json').write_text(json.dumps(record,indent=2)+'\n');print(json.dumps(record))
