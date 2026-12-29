from pathlib import Path
import csv,json,math,sys
base=Path(__file__).parent
runs=sys.argv[1:]
def measure(run):
 d=base/'FreshCombat'/run/'d1-3'
 ft=[{k:float(v) for k,v in r.items()} for r in csv.DictReader((d/'foot.tsv').read_text().splitlines(),delimiter='\t')]
 def support(r,k):return (r['cycle']+(.5 if k=='right' else 0))%1
 rows=list(csv.DictReader((d/'walk.tsv').read_text().splitlines(),delimiter='\t'))
 def point(r,k):return (float(r[k+'X']),float(r[k+'Z']))
 corners=[]
 cells=[]
 for r in rows:
    if not cells or cells[-1]!=point(r,'paid'):cells.append(point(r,'paid'))
 def yaw(a,b):return math.degrees(math.atan2(b[0]-a[0],b[1]-a[1]))
 def gap(a,b):return abs((b-a+180)%360-180)
 for i in range(1,len(cells)-1):
    direction=yaw(cells[i],cells[i+1])
    if gap(direction,yaw(cells[i-1],cells[i]))<1:continue
    window=[r for r in rows if i-.40<float(r['progressCells'])<i+.05]
    lead=[90-gap(float(r['rootYaw']),direction) for r in window]
    peak=0;reverse=0
    for n in lead:
        if peak>=5: reverse=max(reverse,peak-n)
        peak=max(peak,n)
    corners.append(dict(index=i,maxBackturnDeg=round(reverse,3),peakLeadDeg=round(peak,3)))
 total=0;idle=0;low=0
 for k in ('left','right'):
    standing=min(row[k+'Y'] for row in ft)
    for a,b in zip(ft,ft[1:]):
        p,q=support(a,k),support(b,k)
        shift=math.dist(point(a,k),point(b,k))
        if max(a['stride'],b['stride'])==0:idle+=shift
        if p<=a['contact'] and q<=b['contact'] and q>=p:total+=shift
        if max(a[k+'Y'],b[k+'Y'])<standing+.005:low+=shift
 return dict(name=run,corners=corners,allSupportIncludingIdleXZ=total,bothFullyIdleXZ=idle,lowAnkleDriftXZ=low)
reports=[measure(r) for r in runs]
print(json.dumps(reports,indent=1))
(base/(runs[-1]+'-turns.json')).write_text(json.dumps(dict(method='All terms in world XZ units. Nominal support drift additionally checks any nonmoving samples including idle. Low-ankle test also sums displacement on adjacent frames where a given ankle is within .005 of its per-run minimum height. Backturn is maximum lost yaw after reaching 5 degrees lead in the final 40 percent of an incoming cell through 5 percent of the outgoing cell.',measurements=reports),indent=2))
