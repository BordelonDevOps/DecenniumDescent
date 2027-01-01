"""Estimate inter-command wait by published revision to following request frame. This is a presentation trace only."""
from pathlib import Path
import csv,json,statistics,hashlib,sys,math
from collections import defaultdict
r=Path(__file__).resolve().parent
def rows(p):
 with p.open()as f:yield from csv.DictReader(f,delimiter='\t')
def stats(x):
 a=sorted(x);return dict(n=len(a),median=round(statistics.median(a),4),p95=round(a[math.ceil(len(a)*.95)-1],4),total=round(sum(x),4))
def frameTimes(q):
 frames={}
 for f in rows(q/'frames.tsv'):
  if f['id']!='camp.party.paladin':continue
  frames[int(f['frame'])]=float(f['ms'])
 return frames
def tag(a,b):
 kind=a['kind'];next=b['kind']
 if a['revision'] in ('138','139','140'):return 'manualHandoff'
 if kind=='AttackCreatureFeature' and a['pending']=='True' and next=='DeclineShield':return 'offer'
 if kind=='DeclineShield' and next=='AttackCreatureFeature':return 'decline'
 if kind in ('DesignateOverwatch','SelectMercyBeneficiaries'):return kind
 if kind=='AttackCreatureFeature'and a['pending']=='False':return 'resolvedEnemyStrike'
 if kind=='AttackCreatureFeature'and next=='RespondOverwatch':return 'overwatchOffer'
 return 'other'
def measure(label):
 q=r/label
 tm=list(rows(q/'timeline.tsv'));fr=frameTimes(q)
 assert len(tm)==508
 groups=defaultdict(list)
 for a,b in zip(tm,tm[1:]):
  t=tag(a,b)
  issue=int(b['requestFrame'])
  publish=int(a['frame'])
  gap=fr[issue]-fr[publish]
  elapsed=float(b['ms'])-float(a['ms'])
  groups[t].append(dict(revision=int(a['revision']),to=int(b['revision']),gapMs=round(gap,5),elapsedMs=round(elapsed,5),followingWorkMs=float(b['totalMs'])))
 d={}
 for k,values in groups.items():
  d[k]=dict(**{f:stats([v[f]for v in values])for f in ('gapMs','elapsedMs','followingWorkMs')},revisions=[v['revision']for v in values])
  print(label,k,len(values),d[k]['gapMs']['median'],d[k]['elapsedMs']['median'])
 assert sum(len(v)for v in groups.values())==507
 return d
arms={tag:measure(tag)for tag in sys.argv[1:]}
a=next(iter(arms.values()))
for case in arms.values():
 assert a.keys()==case.keys()
 assert all(a[k]['revisions']==case[k]['revisions']for k in a)
result=dict(notes=['Grouping by pairs of published command kinds and the pending mark. The overlap with a particular Shield delay path is inferred from this sequence. A pose or delay flag is not inferred from the timing. Gap is the time from the previous publication frame to the next request frame, sampled in the early Update probe. It includes presentation pacing, frame overhead, effects and scheduling. Elapsed is commit to commit. Following work is the timing log total for the later command. All times in milliseconds.','The handoff group uses r138 through r140, encompassing the two manual actions and explicit Resume. These 507 gaps run from first publication through terminal publication.'],runs=arms)
(r/('flow-'+sys.argv[-1]+'.json')).write_text(json.dumps(result,indent=2)+'\n')
