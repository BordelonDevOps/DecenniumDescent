from pathlib import Path
import json,hashlib,zipfile,sys,subprocess
r=Path.cwd();o=r/'engine/artifacts/admitted-command-surface/immediate-state-results';c=sys.argv[1]
p=r/'engine/com.decennium.foundation';files=sorted(f for pattern in ['Runtime/Core/*.cs','Runtime/Persistence/*.cs','Laboratory/Model/*.cs','Tests/EditMode/*Cases.cs'] for f in p.glob(pattern))
with zipfile.ZipFile(o/(c+'-sources.zip'),'x',zipfile.ZIP_DEFLATED) as z:
 for f in files:z.writestr(f.relative_to(r).as_posix(),f.read_bytes())
rows=[{'path':f.relative_to(r).as_posix(),'sha256':hashlib.sha256(f.read_bytes()).hexdigest()} for f in files]
(o/(c+'-sources.json')).write_text(json.dumps(rows,indent=2)+'\n')
(o/(c+'-tracked.patch')).write_bytes(subprocess.check_output(['git','diff','--binary']))
print(c,len(files),'frozen sources')
