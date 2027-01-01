"""Compare the same Thief reversal. Include planted turns before forward movement."""
import csv,json,math
from pathlib import Path
def pivot(path):
    rows=[{k:float(v)for k,v in r.items()}for r in csv.DictReader(path.read_text().splitlines(),delimiter='\t')]
    def p(r,k=''):return r[k+'x'],r[k+'z']
    sides=['footL','footR']
    floor={k:min(r[k+'y'] for r in rows) for k in sides}
    def dv(a,b,k=''):return math.dist(p(a,k),p(b,k))
    def angle(a,b):return abs((b['yaw']-a['yaw']+180)%360-180)
    initial=rows[0]
    extent=angle(initial,rows[-1])
    turning=next(r for r in rows if angle(initial,r)>.5)
    aligned=next(r for r in rows if angle(r,rows[-1])<5)
    moved=next(r for r in rows if dv(initial,r)>.01)
    def interval(end):
        span=[(a,b)for a,b in zip(rows,rows[1:]) if b['ms']>=turning['ms']and b['ms']<=end]
        def low(a,b):
            return [dv(a,b,k)for k in sides if max(a[k+'y'],b[k+'y'])<floor[k]+.003]
        ankle=[min(low(a,b))for a,b in span if low(a,b)]
        return dict(frames=len(span),rootTravel=sum(dv(a,b)for a,b in span),
                    maxYawStep=max(angle(a,b)for a,b in span),
                    lowCount=len(ankle),nearGroundTravel=sum(ankle),maxAnkleStep=max(ankle or [0]))
    return dict(turn=extent,turnStartMs=turning['ms'],rootStartMs=moved['ms'],
                rootAfterTurnMs=moved['ms']-turning['ms'],alignedMs=aligned['ms'],
                initialPivot=interval(aligned['ms']),toFirstCell=interval(next(r['ms']for r in rows if dv(r,initial)>2.15)),
                overall=interval(rows[-1]['ms']))
if __name__=='__main__':
    print(json.dumps({s:pivot(Path(__file__).parent/s/'reverse.tsv') for s in ['l3', 'm1', 'm2', 'm3', 'm5']},indent=2))
