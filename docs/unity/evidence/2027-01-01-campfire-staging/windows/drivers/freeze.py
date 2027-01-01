from pathlib import Path as P
import hashlib,json,re,shutil,subprocess,sys
here=P(__file__).resolve().parent
engine=here.parent.parent
version=sys.argv[1]
assert re.fullmatch(r'[A-Za-z0-9_-]+',version)
out=here/version
out.mkdir(exist_ok=False)
source=engine/'com.decennium.foundation'
target=here/source.name
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
def hash_files(root):
 return {str(f.relative_to(root)).replace(chr(92),'/'):sha(f) for f in root.rglob('*') if f.is_file() and not f.name.endswith('~')}
manifest=hash_files(source)
frozen=here/'stride-source.json'
assert frozen.is_file(), 'The exact Stride source manifest is required.'
if frozen.is_file():
 approved=json.loads(frozen.read_text(encoding='utf-8-sig'))
 assert approved and all(k.startswith('com.decennium.foundation/') and '..' not in P(k).parts for k in approved)
 assert all(re.fullmatch('[0-9a-fA-F]{64}',v) for v in approved.values())
 assert any(k.endswith('.cs') for k in approved)
 previous=here.parent.parent.parent/'docs/unity/evidence/2027-01-01-campfire-responsiveness/windows/compiled-source.json'
 assert sha(previous)=='1f0c47cf8d2af26ee54985e671eaac5cafb46e8b70dd0a6def283dcfc0d8ff1d'
 invalid=[k for k,h in json.loads(previous.read_text(encoding='utf-8-sig')).items()
  if k.startswith('com.decennium.foundation/') and k not in approved and h!=manifest.get(k.split('/',1)[1])]
 assert not invalid,('Unexpected baseline change',invalid)
 assert all(manifest[k.split('/',1)[1]]==v.lower() for k,v in approved.items() if k.startswith('com.decennium.foundation/'))
 shutil.copy2(frozen,out/'frozen.json')

assert not any('SimpleBuildLocal.cs' in n or 'ColdPlayTrial.cs' in n or 'SimplePlayLocal.cs' in n for n in manifest)
assert 'Runtime/Core/CampfireBastionProfile.cs' in manifest
assert not (here/'P/Temp/UnityLockfile').exists()
for relative,sig in manifest.items():
 f=target/relative
 f.parent.mkdir(parents=True,exist_ok=True)
 if not f.exists() or sha(f)!=sig:shutil.copy2(source/relative,f)
 for k in [source,target]:assert sha(k/relative)==sig
extra=[k for k in hash_files(target) if k not in manifest and not k.endswith('.meta')]
assert not extra,extra
(out/'source-package.json').write_text(json.dumps(manifest,indent=2))
runner=target/'Editor/Builder/SimpleBuildLocal.cs'
assert not runner.exists()
shutil.copy2(here/'build.cs.txt',runner)
shutil.copy2(here/'build.cs.txt',out/'build.cs.txt')
shutil.copy2(here/'project-original.json',out/'project-original.json')
print('Staged',len(manifest),'files',sum(1 for k in manifest if k.endswith('.cs')),'C# + isolated editor-only runner')
