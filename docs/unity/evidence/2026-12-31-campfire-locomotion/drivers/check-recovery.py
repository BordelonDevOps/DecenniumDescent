import csv,json,math
from pathlib import Path

def at_rest(folder, name):
    rows=[{k:float(v) for k,v in r.items()} for r in csv.DictReader(
        (folder/(name+'.tsv')).read_text().splitlines(),delimiter='\t')]
    feet=['footL','footR']
    def point(r,k=''):return r[k+'x'],r[k+'z']
    floor={k:min(r[k+'y'] for r in rows) for k in feet}
    last=max(j for j in range(1,len(rows)) if math.dist(point(rows[j-1]),point(rows[j]))>.000215)
    # Start at the first stationary position. Include any subsequent
    # adjustment through the recorded tail, even if above the ground.
    tail=rows[last:]
    assert len(tail)>=2
    slide={k:0 for k in feet}
    both=0
    for a,b in zip(tail,tail[1:]):
        d={}
        for k in feet:
            d[k]=math.dist(point(a,k),point(b,k))
            if max(a[k+'y'],b[k+'y'])<floor[k]+.003:
                slide[k]+=d[k]
        both+=min(d.values())
    return dict(frames=len(tail),durationMs=round(tail[-1]['ms']-tail[0]['ms'],2),
        lowAnkleTravel={k:round(slide[k],5) for k in feet},
        peakLift={k:round(max(r[k+'y'] for r in tail)-floor[k],5) for k in feet},
        simultaneousTravel=round(both,5))

def recoveries(root):
    return {c:{n:at_rest(root/c,n) for n in ('soldier','thief','thief2','cleric','paladin','reverse')}
        for c in ('c4','c5','c6','c7')}

if __name__=='__main__':
    root=Path(__file__).resolve().parents[1]/'play-mode'
    results=recoveries(root)
    assert results==json.loads((root/'recovery.json').read_text())
    for name,run in results.items():
        print(name,run)
