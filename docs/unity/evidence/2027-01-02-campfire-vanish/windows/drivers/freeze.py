"""Stage the sealed package into the existing isolated Win64 cache. The Unity host is untouched."""
from manifest import *
import shutil
def stage(run,editor_only=False):
 out=here/run
 assert not (cache/'P/Temp/UnityLockfile').exists()
 assert not cache.is_symlink() and cache.resolve()==cache
 project=cache/'P'
 package=cache/prefix
 runner=package/'Editor/Builder/SimpleBuildLocal.cs'
 assert not runner.exists(),'Busy or incomplete previous build'
 source=check(run)
 seal=directory(run)/'source.json'
 if not editor_only:
  assert (here/'stride-source.json').read_bytes()==seal.read_bytes()
  out.mkdir(exist_ok=False)
  shutil.copy2(seal,out/'frozen.json')
 assert sha(repo/'docs/unity/evidence/2027-01-01-campfire-contact/windows/compiled-source.json')=='69150a8fa305c1ceb27337fa33448d771de51914d4362d97e374f3ed840c0e5c'
 src=engine/prefix
 inputs={p.relative_to(src).as_posix():sha(p) for p in src.rglob('*') if p.is_file() and not p.name.endswith('~')}
 baseline=read(cache/'Build13/source-package.json')
 assert {prefix+k:h for k,h in inputs.items() if h!=baseline.get(k)}=={k:h for k,h in source.items() if k.startswith(prefix)}
 assert not any('SimpleBuildLocal.cs' in n or 'ColdPlayTrial.cs' in n or 'SimplePlayLocal.cs' in n for n in inputs)
 assert 'Runtime/Core/CampfireBastionProfile.cs' in inputs
 original=read(here/'project-original.json')
 for k,h in original.items():
  if k==host:continue
  assert sha(project/k)==h,('Build13 isolated host changed',k)
 assert sha(engine/'UnityLaboratory'/host)==source.get(host,original[host])
 if sha(project/host)!=sha(engine/'UnityLaboratory'/host):shutil.copy2(engine/'UnityLaboratory'/host,project/host)
 original[host]=sha(project/host)
 for k,h in inputs.items():
  f=package/k
  f.parent.mkdir(parents=True,exist_ok=True)
  if not f.exists() or sha(f)!=h:shutil.copy2(src/k,f)
  assert sha(f)==h==sha(src/k),k
 extra=[p.relative_to(package).as_posix() for p in package.rglob('*') if p.is_file() and not p.name.endswith('.meta') and p.relative_to(package).as_posix() not in inputs]
 assert not extra,extra
 if not editor_only:
  (out/'source-package.json').write_text(json.dumps(inputs,indent=2))
  (out/'project-original.json').write_text(json.dumps(original,indent=2))
  shutil.copy2(here/'build.cs.txt',out/'build.cs.txt')
  shutil.copy2(here/'build.cs.txt',runner)
 print('Staged',len(inputs),'package plus isolated host test',original[host],'editor-only' if editor_only else 'build')
if __name__=='__main__':stage(sys.argv[1],'--edit' in sys.argv[2:])

