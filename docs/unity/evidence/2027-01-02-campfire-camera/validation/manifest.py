"""Bind the current Engine package and the Unity host tests to Build15.
No source, user project, cache or build output is modified by this script.
"""
import sys,hashlib,re,subprocess,json
from pathlib import Path as P
here=P(__file__).resolve().parent
engine=here.parent.parent
repo=engine.parent
cache=here.parent/'strideWin'
parent='f44d801d10eb4b60e88155faf817e213ac223a01'
host='Assets/DecenniumCampfireTests/CampfireSourceHostTests.cs'
prefix='com.decennium.foundation/'
hostRoot='Assets/DecenniumCampfireTests/'
def hostPath(k):return k.startswith(hostRoot) and re.fullmatch(r'[A-Za-z0-9_/-]+\.cs(?:\.meta)?',k) is not None
def sourceFile(k):
 assert hostPath(k) or k.startswith(prefix),k
 return (engine/'UnityLaboratory' if hostPath(k) else engine)/k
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
 prior=here.parent/'pulse/Build15/source-package.json'
 assert sha(prior)=='33346a28f7137c0701a86a3b1ba031166ee5640d6fe9e78da1452dfaa5ac320a'
 assert sha(here/'project-original.json')=='72aa8127481677a389ed4e353a071e32c8e81d39d40a4142620b7ccf1a3eb494'
 old=read(prior)
 data={p.relative_to(engine/prefix).as_posix():sha(p) for p in (engine/prefix).rglob('*') if p.is_file() and not p.name.endswith('~')}
 assert set(old)<=set(data),'Package removals require explicit staging review'
 source={prefix+k:h for k,h in sorted(data.items()) if old.get(k)!=h}
 assert all(k.endswith(('.cs','.cs.meta','.uss','.uss.meta')) for k in source),source
 for k in source:
  key=k.removeprefix(prefix)
  assert (key[:-5] if key.endswith('.meta') else key+'.meta') in data,('Missing package asset or metadata',key)

 base=read(here/'project-original.json')
 hosts={p.relative_to(engine/'UnityLaboratory').as_posix():sha(p) for p in sorted((engine/'UnityLaboratory'/hostRoot).rglob('*')) if p.is_file() and p.name.endswith(('.cs','.cs.meta'))}
 assert all(k in hosts for k in base if hostPath(k)),'Host test removals require explicit staging review'
 for k,h in hosts.items():
  if h!=base.get(k):
   assert hostPath(k)
   assert (k[:-5] if k.endswith('.meta') else k+'.meta') in hosts,('Missing test source or metadata',k)
   source[k]=h
 assert source,'No relevant Engine changes'
 listed={sourceFile(k).relative_to(repo).as_posix():h for k,h in source.items()}
 paths=['engine/'+prefix,'engine/UnityLaboratory/'+hostRoot]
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

