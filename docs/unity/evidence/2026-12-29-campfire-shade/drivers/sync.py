import sys,hashlib,json,subprocess,shutil
from pathlib import Path as P
def git(*args):return subprocess.check_output(['git',*args]).decode().splitlines()
z=P('artifacts/shade')
p='com.decennium.foundation'
fs=git('diff','--name-only','--relative','HEAD','--',p)+git('ls-files','--others','--exclude-standard','--',p)
fs=[x for x in fs if 'SimplePlayLocal' not in x and 'SimpleBuildLocal' not in x]
assert all(x.startswith(p+'/') and x.endswith(('.cs','.cs.meta')) and P(x).is_file() for x in fs),fs
def sha(f):return hashlib.sha256(P(f).read_bytes()).hexdigest()
manifest={x:sha(x) for x in sorted(fs)}
name=sys.argv[1]
index=z/(name+'-source.json')
if index.exists():assert json.loads(index.read_text())==manifest,'Drift!'
else:index.write_text(json.dumps(manifest,indent=2)+'\n')
print(name,len(fs),'files',sha(index))
for lane in sys.argv[2:]:
 assert lane in ['A','B']
 target=P('artifacts/ward/_u')/lane
 assert not (target/'P/Temp/UnityLockfile').exists()
 for x in fs:
  shutil.copyfile(x,target/x)
  assert sha(target/x)==manifest[x],x
 print('synced',target)
