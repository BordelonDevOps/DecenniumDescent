"""Bind the current Engine package and the single Unity host test to Build13.
No source, user project, cache or build output is modified by this script.
"""
import sys,hashlib,re,subprocess,json
from pathlib import Path as P
here=P(__file__).resolve().parent
engine=here.parent.parent
repo=engine.parent
cache=here.parent/'strideWin'
parent='27ed7de5dc9d86f5f3dfa7f53ca54795ec570bb9'
host='Assets/DecenniumCampfireTests/CampfireSourceHostTests.cs'
prefix='com.decennium.foundation/'
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
read=lambda f:json.loads(f.read_text(encoding='utf-8-sig'))
def git(*args):return subprocess.check_output(['git',*args],cwd=repo)
def directory(run):
 assert re.fullmatch(r'[A-Za-z0-9_-]+',run)
 return here/(run+'-Source')
def check(run):
 sealed=directory(run)
 assert git('rev-parse','HEAD').decode().strip()==parent
 assert git('branch','--show-current').decode().strip()=='Engine'
 prior=cache/'Build13/source-package.json'
 assert sha(prior)=='b3e38f9e3aeef78c082073571a6629ae537df6121495f67bc06140688ca86df1'
 assert sha(here/'project-original.json')=='6286a461d8f606801a16d8c2f25c631fb2f6ecd99e8bf4e70871719664343564'
 old=read(prior)
 data={p.relative_to(engine/prefix).as_posix():sha(p) for p in (engine/prefix).rglob('*') if p.is_file() and not p.name.endswith('~')}
 assert set(old)<=set(data),'Package removals require explicit staging review'
 source={prefix+k:h for k,h in sorted(data.items()) if old.get(k)!=h}
 assert source and all(k.endswith(('.cs','.cs.meta','.uss','.uss.meta')) for k in source),source
 asset=engine/'UnityLaboratory'/host
 if sha(asset)!=read(here/'project-original.json')[host]:source[host]=sha(asset)
 listed={('engine/UnityLaboratory/'+k if k==host else 'engine/'+k):h for k,h in source.items()}
 paths=['engine/'+prefix,'engine/UnityLaboratory/'+host]
 diffs=git('diff','--no-ext-diff','--no-textconv','--binary','--full-index',parent,'--',*paths)
 untracked=git('ls-files','-z','--others','--exclude-standard','--',*paths).decode().split('\0')[:-1]
 tracked=git('diff','--name-only','-z',parent,'--',*paths).decode().split('\0')[:-1]
 assert set(untracked+tracked)==set(listed),('Git and source inventories disagree',set(untracked+tracked)^set(listed))
 for path in sorted(untracked):
  p=subprocess.run(['git','diff','--no-index','--full-index','--binary','--','/dev/null',path],cwd=repo,stdout=subprocess.PIPE)
  assert p.returncode==1 and p.stdout.startswith(b'diff --git '),path
  diffs+=p.stdout
 assert diffs.count(b'diff --git ')==len(listed)
 controls=(here/'controls.list').read_text(encoding='utf-8-sig').splitlines()
 for name in re.findall(rb'^\+.*?cases\.Add\("([a-zA-Z0-9_]+)"',diffs,re.M):
  if name.decode() not in controls:controls.append(name.decode())
 assert len(set(controls))==len(controls)
 files={'source.json':(json.dumps(source,indent=2)+'\n').encode(),'source.patch':diffs,
 'controls.list':('\n'.join(controls)+'\n').encode(),
 'files.json':(json.dumps(listed,indent=2)+'\n').encode()}
 if sealed.exists():
  for n,b in files.items():assert (sealed/n).read_bytes()==b,('Frozen candidate changed, select a new -Run name',n)
 else:
  sealed.mkdir()
  for n,b in files.items():(sealed/n).write_bytes(b)
 print('Engine',parent,'| package',len(data),'| tests',len(controls),'| source SHA256',sha(sealed/'source.json'),'| patch SHA256',sha(sealed/'source.patch'))
 print(*listed,sep='\n')
 return source
if __name__=='__main__':check(sys.argv[1])

