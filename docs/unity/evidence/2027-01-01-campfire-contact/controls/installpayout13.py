from pathlib import Path
import hashlib,json,difflib,sys,csv
from stage13 import composed,sha
r=Path(__file__).resolve().parent
arm=sys.argv[1]
key='com.decennium.foundation/Laboratory/Unity/CampfireAmbushView.cs'
source,digest=composed(arm)[key]
assert sha(source)==digest
old=source.read_text()
needle='System.Threading.Volatile.Write(ref paidStep,publishedState.Copy());'
assert old.count(needle)==1
new=old.replace(needle,'{if(automaticStep)RelayProbe.BeforeHandoff();'+needle+'if(automaticStep)RelayProbe.AfterHandoff();}')
out=r/(arm+'PaymentSource')
p=out/key;p.parent.mkdir(parents=True,exist_ok=True);p.write_text(new)
(out/'payout.patch.txt').write_text(''.join(difflib.unified_diff(old.splitlines(True),new.splitlines(True),fromfile=key,tofile=key)))
(out/'source.json').write_text(json.dumps({key:sha(p)},indent=2)+'\n')
base=(r/'OrdinaryProbe.cs.txt').read_text()
driver=base[:base.index('        var key=InputSystem.AddDevice<Keyboard>();')]+(r/'payout13.inc').read_text()+base[base.index('namespace Decennium.Foundation.Laboratory {'):]
(r/'PayoutProbe.cs.txt').write_text(driver)
(r/'runPayout.ps1').write_text((r/'runOrdinary.ps1').read_text().replace('OrdinaryProbe.cs.txt','PayoutProbe.cs.txt'))
with (r/'l3fight/commits.tsv').open()as stream:rows=list(csv.DictReader(stream,delimiter='\t'))[:28]
assert rows[-1]['revision']=='150'
fields=['revision','actor','kind','id']
(r/'prefix13.tsv').write_text('\t'.join(fields)+'\n'+''.join('\t'.join(row[k]for k in fields)+'\n'for row in rows))
print(arm,sha(p))
