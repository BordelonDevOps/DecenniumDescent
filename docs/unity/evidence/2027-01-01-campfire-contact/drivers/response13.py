"""Compare first ordinary weight shift, facing, and matrix translation against publication."""
from pathlib import Path
import sys,json,hashlib,math,csv,statistics
r=Path(__file__).resolve().parent
def one(tag,name):
 q=r/tag;path=q/(name+'.tsv')
 rows=[{k:float(v)for k,v in z.items()}for z in csv.DictReader(path.read_text().splitlines(),delimiter='\t')]
 a=rows[0];rev=a['revision']
 def yaw(z,k='yaw'):return abs(((z[k]-a[k]+180)%360)-180)
 def gap(z):return math.hypot(z['x']-a['x'],z['z']-a['z'])
 def lift(z):return max(z[k+'y']-a[k+'y']for k in ('footL','footR'))
 def reach(z):return max(math.dist([z[k+c]for c in 'xyz'],[a[k+c]for c in 'xyz'])for k in ('footL','footR'))
 publish=next(z for z in rows if z['revision']>rev)
 cell=next(z for z in rows if (z['actorX'],z['actorY'])!=(a['actorX'],a['actorY']))
 paid=next(z for z in rows if max(z['revision'],z['paidRevision'])>=cell['revision'])
 pre=[z for z in rows if z['revision']<=rev]
 unpaid=[z for z in rows if max(z['revision'],z['paidRevision'])<cell['revision']]
 def first(test,amount=.01):return next((z['ms']for z in rows if test(z)>amount),None)
 return dict(trace=hashlib.sha256(path.read_bytes()).hexdigest(),fromRevision=int(rev),cellRevision=int(cell['revision']),
  lift=first(lift),foot=first(reach),rootYaw=first(yaw,.5),translation=first(gap),publish=publish['ms'],observedPaid=paid['ms'],paidAtHud=cell['ms'],maxLiftBeforePublish=round(max(map(lift,pre)),6),maxYawBeforePublish=round(max(map(yaw,pre)),5),maxVisualYawBeforePublish=round(max(yaw(z,'visYaw')for z in pre),5),maxUnpaid=round(max([gap(z)for z in unpaid]or[0]),7))
o={}
for tag in sys.argv[1:]:
 org=['thief','soldier','thief2','reverse','cleric','paladin']
 lanes={x:one(tag,x)for x in org+['warm','stop','tactical']if(r/tag/(x+'.tsv')).exists()}
 assert len(lanes)>=8
 overview={k:round(statistics.median(lanes[x][k]for x in org),4)for k in ('lift','foot','publish','observedPaid','translation','paidAtHud','maxLiftBeforePublish')}
 overview['allMaxUnpaid']=max(v['maxUnpaid']for v in lanes.values())
 overview['ordinaryMaxYawBeforePublish']=max(lanes[x]['maxYawBeforePublish']for x in org)
 overview['ordinaryLiftBeforePublish']=sum(lanes[x]['lift']<lanes[x]['publish']for x in org)
 o[tag]=dict(lanes=lanes,summary=overview)
 print(tag,overview)
 assert overview['allMaxUnpaid']<=.0001
result=dict(notes=['All times sampled milliseconds after route submission. Lift, ankle displacement and translation thresholds 0.01 world. Root yaw threshold 0.5 degrees. Publish is first new HUD revision, paid is first sampled movement or HUD revision at or after the first paid actor cell. Unpaid includes all samples before this paid revision, preserving initial actor center. Tactical moves can be committed before the first HUD revision. Ordinary summary takes the median across six lanes excluding intentional cancellation, warm-up and tactical interruption, except fields labeled maximum or count.'],runs=o)
(r/('response-'+sys.argv[-1]+'.json')).write_text(json.dumps(result,indent=2)+'\n')
