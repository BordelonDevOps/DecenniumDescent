from pathlib import Path as P
import os,hashlib,json,shutil
v=P(__file__).resolve().parent
engine=v.parents[2]
pkg=engine/'com.decennium.foundation'
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
assert (pkg/'Runtime/Core/CampfireRampartProfile.cs').is_file()
runner=P('Laboratory/Unity/ColdPlayTrial.cs')
extra={runner,runner.with_suffix('.cs.meta')}
from concurrent.futures import ThreadPoolExecutor
def inventory_for(base):
 files=[k for k in base.rglob('*') if k.is_file()]
 with ThreadPoolExecutor(max_workers=8) as pool:
  return {path.relative_to(base):value for path,value in zip(files,pool.map(sha,files))}
inventory=inventory_for(pkg)
assert not any('SimpleBuildLocal' in str(k) or 'SimplePlayLocal' in str(k) for k in inventory)
assert not (set(inventory)&extra)
scene=P('Assets/DecenniumTestOnly/CampfireAmbush3D.unity')
inputs={path:sha(engine/'UnityLaboratory'/path) for path in [scene,P('Packages/manifest.json'),P('Packages/packages-lock.json'),P('ProjectSettings/ProjectVersion.txt')]}
for lane in ['A','B']:
 root=v/'_u'/lane
 target=root/pkg.name
 assert not (root/'P/Temp/UnityLockfile').exists()
 assert target.resolve().is_relative_to(v) and target.is_dir()
 copied=inventory_for(target)
 assert not set(copied)-set(inventory)-extra
 updates=[]
 for path,value in inventory.items():
  dst=target/path
  if copied.get(path)!=value:
   assert path.suffix in ('.cs','.meta','.uss','.asmdef','.json')
   dst.parent.mkdir(parents=True,exist_ok=True)
   shutil.copyfile(pkg/path,dst)
   assert sha(dst)==value,(lane,path,'hash drift')
   updates.append(str(path))
 for path,value in inputs.items():
  assert sha(root/'P'/path)==value,path
 shutil.copyfile(v/'RampartTrial.cs.txt',target/runner)
 print(lane, len(updates),'source files copied,',len(inventory),'checked')
assert inventory==inventory_for(pkg),'candidate changed during synchronization'
report=dict(package={path.as_posix():val for path,val in sorted(inventory.items())},sceneInputs={path.as_posix():val for path,val in inputs.items()},probes={f.name:sha(f) for f in v.iterdir() if f.is_file() and f.name in ('RampartTrial.cs.txt','cold-stage.tsv','lanes.ps1','full.cs.txt','fullBirth.cs.txt','full.ps1','headless.ps1','sync.py','extract.ps1','stall-input.tsv','stall-origin.json')})
output=json.dumps(report,indent=2)+'\n'
dest=v/'verified.json'
if dest.is_file() and dest.read_text()!=output:
 old=dest.with_name('verified-'+sha(dest)[:12]+'.json')
 if not old.exists():shutil.copyfile(dest,old)
dest.write_bytes(output.encode())
print('source verification',sha(dest),'C# scripts',sum(k.suffix=='.cs' for k in inventory))
