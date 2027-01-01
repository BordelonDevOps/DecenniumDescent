from pathlib import Path
from collections import defaultdict
import csv,json
base=Path(__file__).parent
results={}
for group,selector in [('all',lambda actor:True),('enemy',lambda actor:actor.startswith("camp.deep-")),('staging',lambda actor:True)]:
 d=base/('diag-staging' if group=='staging' else 'diag-late')
 matching={r["revision"]:r for r in csv.DictReader((d/'times.tsv').open(),delimiter='\t') if r['repeat']=='1' and selector(r['actor'])}
 total=sum(int(r['submitUs']) for r in matching.values())
 t=defaultdict(lambda:[0,0,0])
 for line in (d/'stages.tsv').read_text().splitlines():
    run,rev,kind,key,us,size=line.split('\t')
    if run!='1' or rev not in matching:continue
    row=t[key]
    row[0]+=int(us);row[1]+=int(size);row[2]+=1
 stats={k:dict(submitPct=round(100*u/total,2),bytesPerAction=n//len(matching),n=z) for k,(u,n,z) in sorted(t.items(),key=lambda w:-w[1][0])}
 results[group]=dict(count=len(matching),submitUs=total,stages=stats)
 print(group,len(matching),total,[(k,v['submitPct'],v['bytesPerAction']//1000) for k,v in list(stats.items())[:16]])
(base/'diagnostic.json').write_text(json.dumps(results,indent=2))

