"""Match sampled edge starts by revision; include continuous crossings as independent checks."""
from pathlib import Path
import math,csv,sys,statistics,json
from collections import defaultdict
r=Path(__file__).resolve().parent
def table(path):
 with path.open()as f:yield from csv.DictReader(f,delimiter='\t')
def summary(x):
 a=sorted(x)
 return dict(n=len(a),median=round(statistics.median(a),4),p95=round(a[math.ceil(len(a)*.95)-1],4),max=round(a[-1],4))
def project(a,b,p):
 u=[v-w for v,w in zip(b,a)];t=sum(q*(w-v)for q,w,v in zip(u,p,a))/max(1e-14,sum(q*q for q in u))
 return min(1,max(0,t))
def origin(post,who):return tuple((int(z)-2)*2.15 for z in post[who].split(',')[:2])
def analyze(tag):
 q=r/tag
 steps=[a for a in table(r/f'paid-{tag}.tsv')if a['actorStep']=='True']
 commands={int(x['revision']):x for x in table(q/'commits.tsv')}
 cases={}
 disputed=[x for x in steps if not x['originFrame']]
 selected={x['actor']for x in disputed}
 poses=defaultdict(dict)
 for x in table(q/'frames.tsv'):
  who=x['id'].split('.')[-1]
  if who in selected:poses[who][int(x['frame'])]=x
 for x in steps:
  rev=int(x['revision']);who=x['actor']
  raw=x['requestToMotionMs']
  if raw:
   cases[rev]=dict(method='sample',ms=float(raw))
   continue
  pts=poses[who];req=int(x['requestFrame']);pub=int(x['publicationFrame'])
  a,b=origin(commands[rev-1],who),origin(commands[rev],who)
  pos=lambda t:(float(pts[t]['x']),float(pts[t]['z']))
  for i in range(req+1,pub+200):
   left=pos(i-1);right=pos(i)
   if math.dist(left,right)<1e-6:continue
   frac=project(left,right,a)
   gap=math.dist(tuple(u+(v-u)*frac for u,v in zip(left,right)),a)
   if gap>.001:continue
   z=pts[i];paid=max(int(z['revision']),int(z.get('paidRevision',-1)))
   assert paid>=rev,(tag,rev,paid)
   first=next(k for k in range(i,i+100)if math.dist(pos(k),a)>.01)
   progress=project(a,b,pos(first))
   assert progress>0,(tag,rev)
   cases[rev]=dict(method='betweenFrames',segmentEnd=i,maxObservedPayment=paid,originGap=round(gap,8),firstFrame=first,ms=round(float(pts[first]['ms'])-float(pts[req]['ms']),4))
   break
  assert rev in cases,(tag,rev)
 return cases
a,b=sys.argv[1:3];d={tag:analyze(tag)for tag in (a,b)}
assert d[a].keys()==d[b].keys()
common=[rev for rev in d[a]if all(t[rev]['method']=='sample'for t in d.values())]
out=dict(notes=['Exact origins use the recorded paid13 result for the same revisions present in both trials. Where a moving predecessor interrupted this sample, each segment is checked for a closest point within 0.001 world of the missing vertex. The following recorded movement must be more than 0.01 toward the destination and the edge revision must already be paid no later than the first sampled point after crossing. No invented timestamps or subframe estimates. This applies only to native ordinary TacticalStep actor displacements, never Cunning Movement.'],samples=d,commonExactRevisions=common,
 commonExact={tag:summary([v[rev]['ms']for rev in common])for tag,v in d.items()},
 allCrossings={tag:summary([v[rev]['ms']for rev in d[a]])for tag,v in d.items()})
print(out['commonExact'],out['allCrossings'])
(r/('crossings-'+b+'.json')).write_text(json.dumps(out,indent=2)+'\n')
