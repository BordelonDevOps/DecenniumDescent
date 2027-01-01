"""Recalculate route measures from Unity Play Mode transform samples and logged paths."""
import json, statistics, math
from pathlib import Path as P
def metrics(v):
 return dict(n=len(v),medianMs=round(statistics.median(v),4),p95Ms=round(sorted(v)[math.ceil(len(v)*.95)-1],4),maxMs=max(v))
import math, csv, re, statistics
from pathlib import Path

def movement(folder, name):
    info=(folder/'play.txt').read_text(encoding='utf-8-sig')
    start=next(r for r in info.splitlines() if 'BEGIN '+name+' ' in r)
    points=[(int(x),int(y)) for x,y in re.findall(r'\((\d+),\s*(\d+)\)',start)]
    route=[points[0]]+points[2:]
    cell=float(re.search(r'cell=([0-9.]+)',start)[1])
    world=[((x-2)*cell,(y-2)*cell) for x,y in route]
    # Straight vertices may be passed between frames. At each direction
    # change the corner must be present in the emitted pose sequence.
    world=[world[0]]+[world[j] for j in range(1,len(route)-1) if
        (route[j][0]-route[j-1][0],route[j][1]-route[j-1][1])!=
        (route[j+1][0]-route[j][0],route[j+1][1]-route[j][1])]+[world[-1]]
    rows=[{k:float(v) for k,v in r.items()}for r in csv.DictReader((folder/(name+'.tsv')).read_text().splitlines(),delimiter='\t')]
    side=['footL','footR']
    floor={k:min(r[k+'y'] for r in rows) for k in side}
    def point(r,k=''):return r[k+'x'],r[k+'z']
    i=0
    err=0
    steps=[]
    for r in rows:
        b=point(r)
        if i<len(world)-1 and math.dist(b,world[i+1])<.0001:i+=1
        a=world[i]
        c=world[min(i+1,len(world)-1)]
        # Extra distance to traverse the two legs through the sample.
        err=max(err,math.dist(b,a)+math.dist(b,c)-math.dist(a,c))
    for a,b in zip(rows,rows[1:]):
        delta=math.dist(point(a),point(b))
        turning=abs((b['yaw']-a['yaw']+180)%360-180)
        feet=[math.dist(point(a,k),point(b,k)) for k in side if max(a[k+'y'],b[k+'y'])<floor[k]+.003]
        steps.append((delta,b['dt'],turning,min(feet) if feet else None))
    moving=[i for i,x in enumerate(steps) if x[0]>cell*.0001]
    steps=steps[moving[0]:moving[-1]+1]
    support=[(d,slip) for d,dt,turn,slip in steps if d>cell*.0001 and slip!=None]
    return dict(orderedVerticesReached=i,segments=len(world)-1,
        pathLengthInCells=round(sum(s[0] for s in steps)/cell,5),
        maxExcessLengthWorld=round(err,6),
        stillMs=round(sum(x[1] for x in steps if x[0]<=cell*.0001),2),
        moveMs=round(sum(x[1] for x in steps),2),
        maxFrameYaw=round(max(x[2] for x in steps),2),
        lowAnkleIntervals=len(support),
        lowAnkleDriftPercent=round(100*sum(v for d,v in support)/sum(d for d,v in support),3) if support else None)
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

def checkOrd(folder):
 runs={}
 for n in ('thief','soldier','thief2','reverse','cleric','paladin','tactical'):
  trace=folder/(n+'.tsv')
  if not trace.is_file():continue
  rows=[{k:float(v)for k,v in r.items()}for r in csv.DictReader(trace.read_text().splitlines(),delimiter='\t')]
  b=rows[0]
  first=next(r for r in rows if math.dist((b['x'],b['z']),(r['x'],r['z']))>.000215)
  end=(b['revision']+(1 if n=='tactical' else 2))
  hud=next(r for r in rows if r['revision']>=end)
  actual=max(first['revision'],first.get('paidRevision',-1))
  assert actual>=end, (n,first,end)
  timing=dict(firstMs=round(first['ms'],3),firstHudRevision=first['revision'],firstPaidRevision=first.get('paidRevision'),visibleCellMs=round(hud['ms'],3))
  timing['moveOverPoint01Ms']=round(next(r['ms'] for r in rows if math.dist((b['x'],b['z']),(r['x'],r['z']))>.01),4)
  assert all(math.dist((b['x'],b['z']),(r['x'],r['z']))<.0001 for r in rows if max(r['revision'],r.get('paidRevision',-1))<end)
  route=movement(folder,n)if n!='tactical'else None
  if route:assert route['orderedVerticesReached']==route['segments'] and route['maxExcessLengthWorld']<.001,route
  runs[n]=dict(timing=timing,route=route,recovery=at_rest(folder,n))
 return runs

def latency(folder):
 q=checkOrd(folder)
 names=['thief','thief2','soldier','cleric','paladin','reverse']
 def detail(n):
  rows=[{k:float(v) for k,v in line.items()}for line in csv.DictReader((folder/(n+'.tsv')).read_text().splitlines(),delimiter='\t')]
  b=rows[0]
  def start(k):
   return next(round(r['ms'],4)for r in rows if math.dist((b[k+'x'],b[k+'z']),(r[k+'x'],r[k+'z']))>.01)
  return dict(root=start(''),ankle=min(start('footL'),start('footR')),**q[n]['timing'])
 individual={n:detail(n) for n in names}
 return dict(byTrial=individual,summary={k:metrics([m[k] for m in individual.values()]) for k in ['firstMs','root','ankle','visibleCellMs']})

def measurements(root):
    data={}
    for name in ('r3','q3'):
        folder=root/name if (root/name).exists() else root.parent.parent/'2027-01-01-campfire-movement-response'/'play-mode'/name
        data[name]=dict(routes=checkOrd(folder),latency=latency(folder))
    return data

if __name__=='__main__':
    print(json.dumps(measurements(P(__file__).resolve().parent.parent/'play-mode'),indent=2))
