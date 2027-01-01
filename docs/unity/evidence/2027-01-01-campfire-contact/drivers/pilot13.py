from pathlib import Path
import sys,json,hashlib
r=Path(__file__).resolve().parent
name=sys.argv[1];sys.argv=sys.argv[:1]
from routes13 import metric
from paths13 import row
q=r/name;subject=q/'play.txt'; text=subject.read_text()
assert text.count(' PASS ')==17 and 'END OF PROBE'in text
a={}
for k in ('warm','thief','soldier','stop','thief2','reverse','cleric','paladin'):
 m=metric(q,k);p=row(q/(k+'.tsv'))
 assert p['passed'] and m['payment']['maximumPrecommitDrift']==0 and m['payment']['noTranslationBeforeCommittedCell']
 assert (q/(k+'.ddsave')).read_bytes()==(r/'l3ordinary'/(k+'.ddsave')).read_bytes()
 a[k]=dict(metrics=m,path=p)
(q/'ordinary-report.json').write_text(json.dumps(dict(probe=hashlib.sha256((q/'OrdinaryProbe.cs.txt').read_bytes()).hexdigest(),checks=17,lanes=a),indent=2)+'\n')
