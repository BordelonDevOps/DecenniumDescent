"""Stage a verified M overlay in the isolated disposable Unity copy only."""
import hashlib,sys,json,re,shutil
from pathlib import Path
r=Path(__file__).resolve().parent
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
def layers(arm):
 names=['r0','r3','q3','s1','j1','k2','l3']
 if arm!='l3':
  assert re.fullmatch(r'm[0-9]+(?:Held|Start|Payment)?',arm)
  names.append(arm.removesuffix('Held').removesuffix('Start').removesuffix('Payment'))
  if arm.endswith(('Held','Start','Payment')):names.append(arm)
 return names
def composed(arm):
 files={}
 for src in layers(arm):
  folder=r/(src+'Source')
  for key,h in json.loads((folder/'source.json').read_text()).items():
   assert key.startswith('com.decennium.foundation/') and '..'not in key
   files[key]=folder/key,h
 return files
def stage(arm):
 assert not (r/'P/Temp/UnityLockfile').exists(),'Editor active'
 files=composed(arm)
 for key,(path,h) in files.items():
  assert sha(path)==h,path
  if not(r/key).exists()or sha(r/key)!=h:
   shutil.copyfile(path,r/key)
  assert sha(r/key)==h
 extra=[str(f)for f in (r/'com.decennium.foundation').rglob('*.cs')if f.relative_to(r).as_posix()not in files and f.name!='RelayProbe.cs']
 assert not extra, extra
 print('Staged',arm,len(files),'package files',sum(k.endswith('.cs')for k in files),'C#')
def capture(arm,expected):
 assert re.fullmatch(r'm[0-9]+',arm)
 origin=r.parent/'glide'/arm
 src=origin/'source.json'
 assert sha(src)==expected
 target=r/(arm+'Source')
 target.mkdir(exist_ok=True)
 d=json.loads(src.read_text(encoding='utf-8-sig'))
 for key,h in d.items():
  assert key.startswith('com.decennium.foundation/')and '..'not in key
  source=origin/Path(key).name
  assert sha(source)==h
  dst=target/key
  dst.parent.mkdir(parents=True,exist_ok=True)
  if dst.exists():assert sha(dst)==h
  else:shutil.copyfile(source,dst)
 if(target/'source.json').exists():assert sha(target/'source.json')==expected
 else:shutil.copyfile(src,target/'source.json')
 print('Verified',arm,len(d),'inputs',expected)
if __name__=='__main__':
 arm=sys.argv[1]
 if len(sys.argv)>2:capture(arm,sys.argv[2])
 stage(arm)
