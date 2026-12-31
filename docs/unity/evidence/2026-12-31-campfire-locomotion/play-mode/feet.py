import csv,json,math,hashlib
from pathlib import Path
base=Path(__file__).resolve().parent
out={'basis':'Observed Foot.L and Foot.R world transforms at the end of motion. Arrival is the first sample of the final stationary root segment within 0.00001 world units of the last position. Horizontal ankle overlap sums the smaller of the two horizontal frame displacements. This proxy estimates coordinated motion and does not measure ground contact. Smaller overlap can indicate better staggering even when the total distance to the resting pose is unchanged. Frame duration and pose phase vary by run. No interpolation is used.','trials':{}}
for n in ('warm','thief','soldier','thief2','reverse','cleric','paladin','tactical'):
 items={}
 for run in ('c6','c7'):
  path=base/run/(n+'.tsv')
  if not path.is_file():continue
  d=list(csv.DictReader(path.read_text(encoding='utf8').splitlines(),delimiter='\t'))
  def loc(q,k=''):return(float(q[k+'x']),float(q[k+'z']))
  j=next((i+1 for i in range(len(d)-2,-1,-1) if math.dist(loc(d[i]),loc(d[-1]))>.00001),0)
  post=d[j:]
  if len(post)<2:continue
  t0=float(post[0]['ms'])
  lasts=[(float(b['ms'])-t0,math.dist(loc(a,'footL'),loc(b,'footL')),math.dist(loc(a,'footR'),loc(b,'footR')))for a,b in zip(post,post[1:])]
  def record(samples):
   def interval(q):return [round(q[0],3),round(q[-1],3)] if q else []
   return dict(throughMs=round(samples[-1][0],3),frames=len(samples),leftTravel=round(sum(x[1]for x in samples),5),rightTravel=round(sum(x[2]for x in samples),5),horizontalOverlap=round(sum(min(x[1],x[2])for x in samples),5),maxHorizontalOverlapPerFrame=round(max(min(x[1],x[2])for x in samples),5),leftMovingFramesMs=interval([x[0] for x in samples if x[1]>.002]),rightMovingFramesMs=interval([x[0] for x in samples if x[2]>.002]))
  items[run]=dict(sourceSha256=hashlib.sha256(path.read_bytes()).hexdigest(),settledMs=round(t0,3),tail=record(lasts),first400ms=record([x for x in lasts if x[0]<=400]) if lasts[0][0]<=400 else None)
 if items:out['trials'][n]=items
for n,q in out['trials'].items(): print(n,[(k,v['tail']['throughMs'],v['tail']['horizontalOverlap'],v['tail']['maxHorizontalOverlapPerFrame']) for k,v in q.items()])
(base/'feet-c6-c7.json').write_text(json.dumps(out,indent=2)+'\n',encoding='utf8')
