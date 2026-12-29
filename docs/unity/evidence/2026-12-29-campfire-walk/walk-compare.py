from pathlib import Path
import csv,math,json,sys,hashlib,subprocess
base=Path(__file__).parent
run1,run2=sys.argv[1:3]
folder=lambda run:base/'FreshCombat'/run/'d1-3'
read=lambda path:json.loads(path.read_bytes())
sha=lambda path:hashlib.sha256(path.read_bytes()).hexdigest()
def measure(run):
 d=folder(run)
 rows=list(csv.DictReader((d/'walk.tsv').read_text().splitlines(),delimiter='\t'))
 phases=read(base/(run+'-summary.json'))
 def delta(a,b):return (b-a+180)%360-180
 def yaw(a,b):return math.degrees(math.atan2(b[0]-a[0],b[1]-a[1]))
 def face(r):return float(r['rootYaw'])
 def root(r):return float(r['rootX']),float(r['rootZ'])
 def paid(r):return float(r['paidX']),float(r['paidZ'])
 points=[]
 for row in rows:
    if not points or points[-1]!=paid(row):points.append(paid(row))
 assert len(points)==15
 corners=[]
 for i in range(1,len(points)-1):
    enter,leave=yaw(points[i-1],points[i]),yaw(points[i],points[i+1])
    if abs(delta(enter,leave))<1:continue
    arrived=next(j for j,r in enumerate(rows) if math.dist(root(r),points[i])<.0001)
    def lead(r):return 90-abs(delta(face(r),leave))
    local=[r for r in rows[:arrived] if i-.4<float(r['progressCells'])<i]
    assert local
    threshold=next((r for r in local if lead(r)>=10),None)
    corners.append(dict(cellNumber=i,cornerWorld=points[i],arrivalFrame=int(rows[arrived]['frame']),leadDegreesAt90pct=round(lead(min(local,key=lambda r:abs(i-.1-float(r['progressCells'])))),3),leadDegreesAtArrival=round(lead(rows[arrived]),3),degreesLeftToExitAtArrival=round(abs(delta(face(rows[arrived]),leave)),3),cellsRemainingAt10DegreeLead=round(i-float(threshold['progressCells']),4) if threshold else None))
 assert len(corners)==3
 assert "ENTRYPASS" in (d/'play.txt').read_text()
 src=read(d.parent/'sources.json')
 return dict(run=run,turns=corners,entryCheck='Queued return interrupted by legal opening attack before a return step',samples=phases['samples'],maxSampledRootDeviation=phases['peakSampleDeviationWorld'],stoppedFrames=phases['stationary'],points=points,instrument=src['instrument'],changes={f:src['package'][f] for f in src['changes']},sealedSHA256=sha(d/'sealed.json'),artifacts=phases['sha256'])
for name in [run1,run2]:
 subprocess.run([sys.executable,str(base/'walk-verify.py'),name],check=True)
subprocess.run([sys.executable,str(base/'walk-feet.py'),run1,run2],check=True,stdout=subprocess.DEVNULL)
a,b=measure(run1),measure(run2)
assert a['instrument']==b['instrument'] and a['points']==b['points']
both=read(base/(run2+'-feet.json'))
both['turnMethod']='First recorded root within 0.0001 world units of each corner. Lead is 90 degrees minus remaining absolute yaw to the exit direction. The 90 percent sample is the nearest recorded pose before arrival. Each run is a single batch Play Mode observation using identical commands, not a benchmark.'
both['navigation']=[a,b]
(base/(run2+'-comparison.json')).write_text(json.dumps(both,indent=2)+'\n')
for trial,feet in zip((a,b),both['runs']):
 print(trial['run'],trial['turns'])
 print('feet',feet['groups']['all'],feet['groups']['cruise'],'p95',feet['p95WindowDriftWorld'],'max',feet['windowMaxWorld'])
