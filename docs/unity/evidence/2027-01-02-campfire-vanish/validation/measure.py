import sys,re,hashlib,json,statistics,math
from pathlib import Path
folder=Path(__file__).resolve().parent
build=folder/sys.argv[1]
text=(build/"manual.log").read_text(encoding="utf-8", errors="replace")
lines=text.splitlines()
markers=[s for s in lines if s.startswith("CampfireInfiltration ")]
records=[s for s in lines if s.startswith("CampfireCommit ")]
assert len(markers)==1 and "seed=1 revision=1 time=0" in markers[0]
assert records
assert all(re.fullmatch(r"[a-zA-Z0-9=. ]+",s) for s in records)
rows=[dict(t.split("=") for t in s.split()[1:]) for s in records]
def metric(rows,name):
 data=sorted(float(x[name]) for x in rows)
 return dict(medianMs=round(statistics.median(data),2),p95Ms=data[math.ceil(.95*len(data))-1],maxMs=max(data))
def stats(rows):
 return dict(count=len(rows),**{k:metric(rows,k) for k in ["uiMs","totalMs","optionsMs","commandMs"]}) if rows else None
changes=[(int(x['from']),int(x['to'])) for x in rows]
errors=[s.split(':')[0][:64] for s in lines if re.match(r'^(?:\w*Exception:|Error:|Assertion failed)',s)]
meta=json.loads((build/"windows.json").read_text(encoding="utf-8-sig"))
d=dict(launch=markers[0],exeSha256=meta['exeSha256'],start=changes[0][0],end=changes[-1][1],
 contiguous=all(y==x+1 and (i==0 or changes[i-1][1]==x) for i,(x,y) in enumerate(changes)),
 exceptions=len(errors),units="milliseconds, local instrumented Windows session through Finish fight, excluding decision time",
 sides={side:stats([r for r in rows if r['side']==side]) for side in sorted(set(r['side'] for r in rows))})
print(json.dumps(d,indent=2))
(build/"manual-summary.json").write_text(json.dumps(d,indent=2)+"\n")
(build/"manual-commits.txt").write_text("\n".join(markers+records)+"\n")
