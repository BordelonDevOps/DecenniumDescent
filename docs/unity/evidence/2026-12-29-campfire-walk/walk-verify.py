import csv,hashlib,json,math,sys
from pathlib import Path
p=Path(__file__).parent
run=p/'FreshCombat'/sys.argv[1]/'d1-3'
digest=lambda f:hashlib.sha256(f.read_bytes()).hexdigest().upper()
load=lambda name:json.loads((run/(name+'.json')).read_bytes())
launch,genesis,end,seal=map(load,['launch','genesis','finished','sealed'])
assert launch['pid']==genesis['processId']==end['pid']==seal['pid']
assert launch['sha256']['ColdPlayTrial.cs']==digest(p/'WalkProbe.cs.txt')
assert launch['sha256']['walk-probe.ps1']==digest(p/'walk-probe.ps1')
assert genesis['fresh'] and genesis['seed']==3 and genesis['preferencesDisabled'] and not genesis['revision'] and not genesis['receipts']
assert end['finished'] and end['oneSession'] and end['outcome']=='MovementProbeOnly'
assert all(digest(run/k)==v for k,v in seal['sha256'].items())
assert digest(run/'seed3.genesis.ddsave')==digest(p/'FreshCombat/Sight06/d1-3/seed3.genesis.ddsave')
log=(run/'play.txt').read_text()
assert 'FAIL' not in log and 'WALKPASS' in log and 'STOPPASS' in log and 'PASS finished' in log
rows=list(csv.DictReader((run/'walk.tsv').read_text().splitlines(),delimiter='\t'))
def xy(row,key):return tuple(float(row[key+a]) for a in ('X','Z'))
def project(a,b,x):
    d=(b[0]-a[0],b[1]-a[1])
    t=max(0,min(1,sum((x[k]-a[k])*d[k] for k in [0,1])/sum(v*v for v in d)))
    return math.dist(x,(a[0]+t*d[0],a[1]+t*d[1]))
paid=[];positions=[];deviation=0;last=-1
for row in rows:
    q=xy(row,'paid');x=xy(row,'root')
    if not paid or paid[-1]!=q:paid.append(q)
    positions.append(x)
    err=min([math.dist(x,q)]+[project(a,b,x) for a,b in zip(paid,paid[1:])])
    deviation=max(err,deviation)
    progress=float(row['progressCells'])
    assert progress+.001>=last and float(row['paidCells'])+.001>=progress
    last=progress
assert deviation<.001 and positions[-1]==paid[-1] and math.dist(positions[-1],(6.45,15.05))<.001
stationary=[r for r in rows if r['phase']=='stationary']
assert len(stationary)==30 and len({(r['revision'],xy(r,'root'),xy(r,'paid')) for r in stationary})==1
corners=[b for a,b,c in zip(paid,paid[1:],paid[2:]) if sum((b[k]-a[k])*(c[k]-b[k]) for k in [0,1])<1e-6]
assert corners and all(min(math.dist(h,x) for x in positions)<.001 for h in corners)
notes=[line.split(' ',1)[1] for line in log.splitlines() if any(t in line for t in ['WALK ','STOPPASS','Preview ','CORNER ','FRAME ','ENTRY','PAID '])]
result=dict(run=sys.argv[1],method='Fresh seed 3 after six setup commands. Manual MoveToCell and stop APIs. Samples from Unity Update. Progress measured on published edges in world space. Inactive 30-frame hold follows paid settlement. No frame rate claim.',probe=launch['sha256'],finished=end,samples=len(rows),cornersWorld=corners,peakSampleDeviationWorld=deviation,stationary=len(stationary),notes=notes,sha256={k:v for k,v in seal['sha256'].items() if k.endswith(('.jpg','.tsv','.ddsave'))})
(p/(sys.argv[1]+'-summary.json')).write_text(json.dumps(result,indent=2)+'\n')
print(f'PASS {len(rows)} samples, {len(corners)} corners, {deviation:.7f} world units peak deviation, stationary 30 frames, final [{positions[-1]}]')
