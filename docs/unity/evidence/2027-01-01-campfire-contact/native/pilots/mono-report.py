from pathlib import Path
import csv,sys,statistics as st,collections,json,hashlib
base=Path(__file__).parent/sys.argv[1]
report={}
def digest(path):return hashlib.sha256(path.read_bytes()).hexdigest()
for item in sorted(base.glob('*.tsv')):
    test,index,arm=item.stem.split('-')
    if not item.stat().st_size:continue
    rows=list(csv.DictReader(item.open(),delimiter='\t'))
    for kind in dict.fromkeys(r['kind'] for r in rows):
        group=[r for r in rows if r['kind']==kind and int(r['sample'])>0]
        times=[int(r['us'])/int(r['count']) for r in group]
        sizes=[int(r['bytes'])/int(r['count']) for r in group]
        k=f'{test}.{kind}'
        out=report.setdefault(k,{}).setdefault(arm,dict(t=[],b=[],n=0))
        out['t']+=times;out['b']+=sizes;out['n']+=1
for k,arms in sorted(report.items()):
    for arm,d in arms.items():
        d.update(medianUs=round(st.median(d['t']),1),meanUs=round(st.mean(d['t']),1),medianBytes=round(st.median(d['b'])),meanBytes=round(st.mean(d['b'])))
    print(k,[(a,d['medianUs'],d['meanUs'],d['meanBytes'],d['n']) for a,d in arms.items()])
for name in ['late','early']:
 hashes={f.name:digest(f) for f in base.glob(f'{name}-*.tsv.trace')}
 if hashes:
    print(name,len(hashes),'traces',len(set(hashes.values())),'unique')
    assert len(set(hashes.values()))==1
(base/'summary.json').write_text(json.dumps(report,indent=2))

