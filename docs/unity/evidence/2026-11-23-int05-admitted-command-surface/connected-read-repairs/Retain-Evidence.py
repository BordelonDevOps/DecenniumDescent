from pathlib import Path
import hashlib,json,zipfile,subprocess
root=Path.cwd(); artifact=root/'engine/artifacts/admitted-command-surface'; packet=Path(__file__).resolve().parent
work=artifact/'connected-read-repairs'; run=work/'candidate04/run-20261201T212615595Z-918554e5'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for b in iter(lambda:f.read(1048576),b''):h.update(b)
 return h.hexdigest()
build=read(run/'results.json')
assert build['status']=='PASS' and build['passed']==1
for row in build['sourceHashes']:assert sha(root/'engine'/row['path'].replace('\\','/'))==row['sha256'],row['path']
focused=read(work/'focused04/results.json'); denials=read(work/'denials04/results.json'); console=read(work/'console04/results.json')
assert focused['status']=='PASS' and focused['passed']==5 and denials['status']=='PASS' and denials['cases']==86
assert denials['prohibitedAttempts']==0 and all(x['status']=='PASS' for x in console['cases'])
files=set()
for folder in (run,work/'focused04',work/'denials04',work/'console04',work/'package04'):
 files.update(p for p in folder.rglob('*') if p.is_file())
for folder in (work,artifact/'read-audit',artifact/'conviction-applicability'):
 files.update(p for p in folder.iterdir() if p.is_file() and p.suffix in ('.json','.zip','.patch','.diff','.py','.ps1','.txt','.jpg'))
 if folder!=work:files.update(folder.rglob('results.json'))
for candidate in ('candidate01','candidate02','candidate03'):
 files.update((work/candidate).rglob('results.json'))
for category in ('principal-v1','profile-v1'):
 for folder in (artifact/category).iterdir():
  if not folder.is_dir():continue
  for name in ('results.json','interruption.json','driver-interrupted.ps1'):
   p=folder/name
   if p.exists():files.add(p)
# The large raw failed-development streams remain intact locally, with exact pins.
local=[]
for folder in (artifact/'principal-v1/development04-typed',artifact/'profile-v1/development04'):
 for p in folder.iterdir():
  if p.is_file() and p.suffix in ('.jsonl','.gz','.ddsave'):
   local.append(dict(path=p.relative_to(root).as_posix(),bytes=p.stat().st_size,sha256=sha(p)))
archive=packet/'evidence.zip'
assert not archive.exists()
members=[]
with zipfile.ZipFile(archive,'x',zipfile.ZIP_DEFLATED) as z:
 for p in sorted(files):
  name=p.relative_to(root).as_posix();z.write(p,name)
  members.append(dict(path=name,bytes=p.stat().st_size,sha256=sha(p)))
manifest=dict(status='IMPLEMENTED_INCREMENT_FINAL_INT05_ACCEPTANCE_OPEN',sourceBaseline='eded3e696ff3c32925afa31c85f933fe2a52b3af',
 currentBuild=str(run.relative_to(root)),sourceCount=len(build['sourceHashes']),
 currentEvidence=dict(compilation='PASS',focusedCases=6,representativeDenials=86,genuineStates=22,distinctOrigins=46,
  readScopeEntries=denials['scopeEntries'],prohibitedAttempts=0,consoleCases=len(console['cases']),
  consoleAssertions=sum(c['assertions'] for c in console['cases']),staticPackage='PASS'),
 failedBroadDevelopment=dict(principalCommands=244,principalCheckpoints=28,principalStatus='FAIL',profileContexts=46,profileStatus='FAIL',
  reason='Nested diagnostic mappings; subsequent 86 origin/kind representatives pass. No full-route/profile pass transfer.',
  principalFinalSaveSha256='5aa7069569e7a18d29fa6bb3f2292707f2061dce0babe3a29cf1cf643076fa86'),
 archive=dict(path='evidence.zip',bytes=archive.stat().st_size,sha256=sha(archive)),members=members,localRetainedRaw=local,
 remaining=['Mandatory initial/continuation arithmetic coverage under GPT ef5ceedb disposition',
 'Final frozen full regression, compatibility and five paths','Final GPT acceptance/Codex concurrence and accepted push; then stop'])
(packet/'MANIFEST.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(members=len(members),archiveBytes=archive.stat().st_size,currentEvidence=manifest['currentEvidence'])))
