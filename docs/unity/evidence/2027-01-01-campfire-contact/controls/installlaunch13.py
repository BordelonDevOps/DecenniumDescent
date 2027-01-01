from pathlib import Path
import hashlib,json,difflib,sys
from stage13 import composed,sha
r=Path(__file__).resolve().parent
arm=sys.argv[1]
key='com.decennium.foundation/Laboratory/Unity/CampfireAmbushView.cs'
source,digest=composed(arm)[key]
assert sha(source)==digest
old=source.read_text()
needle='return owner.SubmitPlayer(command);'
assert old.count(needle)==1,old.count(needle)
new=old.replace(needle,'return route?RelayProbe.SubmitFirst(owner,command):owner.SubmitPlayer(command);')
out=r/(arm+'StartSource')
p=out/key;p.parent.mkdir(parents=True,exist_ok=True);p.write_text(new)
(out/'launch.patch.txt').write_text(''.join(difflib.unified_diff(old.splitlines(True),new.splitlines(True),fromfile=key,tofile=key)))
(out/'source.json').write_text(json.dumps({key:sha(p)},indent=2)+'\n')
base=(r/'OrdinaryProbe.cs.txt').read_text()
driver=base[:base.index('        var key=InputSystem.AddDevice<Keyboard>();')]+(r/'launch13.inc').read_text().rsplit('#endif',1)[0]+base[base.index('namespace Decennium.Foundation.Laboratory {'):]
(r/'LaunchProbe.cs.txt').write_text(driver)
(r/'runLaunch.ps1').write_text((r/'runOrdinary.ps1').read_text().replace('OrdinaryProbe.cs.txt','LaunchProbe.cs.txt'))
print(arm,sha(p))
