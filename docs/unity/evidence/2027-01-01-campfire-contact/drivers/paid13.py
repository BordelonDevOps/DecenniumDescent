"""Separate receipt-aware movement audit for case and control. See exact-paid-edges TSV per run."""
import csv,statistics,math,hashlib,sys,json
from collections import defaultdict
from pathlib import Path
r=Path(__file__).resolve().parent
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
def table(path):
 with path.open()as f:yield from csv.DictReader(f,delimiter='\t')
def stats(items):
 v=sorted(a for a in items if a is not None)
 return dict(n=len(v),median=round(statistics.median(v),4),p95=v[math.ceil(len(v)*.95)-1],peak=v[-1])if v else dict(n=0)
def world(c,actor):return tuple((int(z)-2)*2.15 for z in c[actor].split(',')[:2])
def travel(a,b):
 dx,dz=sorted([abs(x-y)for x,y in zip(a,b)])
 return dz-dx+math.sqrt(2)*dx
def row(pt):
 return dict(f=int(pt['frame']),ms=float(pt['ms']),rev=int(pt['revision']),auto=int(pt['auto']),busy=int(pt['busy']),paid=int(pt.get('paidRevision',-1)),pos=(float(pt['x']),float(pt['z'])))
def analyze(key):
 folder=r/key;trace=folder/'frames.tsv'
 actors=defaultdict(list)
 for t in table(trace):actors[t['id'].split('.')[-1]].append(row(t))
 timeline=list(table(folder/'timeline.tsv'))
 byrev={int(x['revision']):x for x in timeline}
 records=[];risks=[];metrics={}
 for who,points in actors.items():
  moves=[(a,b) for a,b in zip(timeline,timeline[1:]) if world(a,who)!=world(b,who)]
  for idx,(c,d)in enumerate(moves):
   revision=int(d['revision']);req=int(d['requestFrame']);pub=int(d['frame']);pubMs=float(d['ms'])
   actorStep=d['actor']=='camp.party.'+who and d['kind']=='TacticalStep'
   old=world(c,who);new=world(d,who);length=travel(old,new)
   frameRange=[z for z in points if req<=z['f']<=pub]
   assert frameRange[0]['f']==req and frameRange[-1]['f']==pub
   stop=int(moves[idx+1][1]['frame'])+1 if idx+1<len(moves) else points[-1]['f']+1
   segment=[z for z in points if req<=z['f']<stop and z['ms']<=pubMs+3000]
   origin=math.dist(frameRange[0]['pos'],old)
   evidence=next((z for z in frameRange if z['paid']==revision),None)
   authority=next((z for z in segment if max(z['rev'],z['paid'])>=revision),None)
   # A prior step still traveling towards the paid origin is not the start of this edge.
   # Position samples crossing over the origin between frames are retained as ambiguous.
   at=next((i for i,z in enumerate(segment)if math.dist(old,z['pos'])<=.001),None)
   first=next((z for z in segment[at:]if math.dist(old,z['pos'])>.01),None)if at is not None else None
   drift=max([math.dist(old,z['pos'])for z in segment[at:]if max(z['rev'],z['paid'])<revision]or[0])if at is not None else None
   if drift is not None and drift>.001:risks.append([who,revision,round(drift,6)])
   if evidence:
    assert actorStep and d['pending']=='False' and evidence['rev']==revision-1 and evidence['auto']==1 and evidence['busy']==1,(who,revision,d,evidence)
   pre=first is not None and first['rev']<revision
   if pre:assert evidence and evidence['f']<=first['f'] and first['paid']==revision
   records.append(dict(actor=who,revision=revision,kind=d['kind'],actorStep=actorStep,requestFrame=req,publicationFrame=pub,
    submittedFromRest=origin<=.001,atRequestOffsetWorld=round(origin,6),originFrame=segment[at]['f']if at is not None else None,
    nativeWorld=round(length,6),paidSignalFrame=evidence['f']if evidence else None,
    paidBeforeHUD=evidence is not None,observedAuthorizationFrame=authority['f']if authority else None,
    maxBeforePaidWorld=round(drift,7)if drift!=None else None,
    firstFrame=first['f'] if first else None,firstBeforeHUD=pre,
    requestToPaymentObservedMs=round(authority['ms']-frameRange[0]['ms'],4)if authority else None,
    requestToMotionMs=round(first['ms']-frameRange[0]['ms'],4)if first else None,
    requestToPublicationMs=round(pubMs-frameRange[0]['ms'],4),
    motionVsPublicationMs=round(first['ms']-pubMs,4)if first else None,publicationFrameDistanceFromOrigin=round(math.dist(old,frameRange[-1]['pos']),6)))
  # Audit all sampled movement, including overlap, against the full native distance envelope.
  origin=world(timeline[0],who)
  native=0;actual=0;excess=0;excessAt=None;prior=points[0];idx=0
  for z in points:
   effective=max(z['paid'],z['rev'])
   while idx<len(moves)and effective>=int(moves[idx][1]['revision']):
    a,b=moves[idx];native+=travel(world(a,who),world(b,who));idx+=1
   actual+=math.dist(prior['pos'],z['pos']);prior=z
   if actual-native>excess:excess=actual-native;excessAt=z['f']
  metrics[who]=dict(moves=len(moves),rootTravel=round(actual,6),nativeTravel=round(native,6),initialError=round(math.dist(origin,points[0]['pos']),6),maxExcess=round(excess,6),worstFrame=excessAt)
 records.sort(key=lambda z:z['revision'])
 out=r/('paid-'+key+'.tsv')
 with out.open('w',newline='')as f:
  w=csv.DictWriter(f,list(records[0]),delimiter='\t',lineterminator='\n');w.writeheader();w.writerows(records)
 def agg(v):
  return dict(n=len(v),beforeHUD=sum(a['firstBeforeHUD']for a in v),paidSignal=sum(a['paidBeforeHUD']for a in v),
    omittedOrigin=[a['revision']for a in v if a['originFrame']==None],
    **{k:stats(a[k]for a in v)for k in ('requestToPaymentObservedMs','requestToMotionMs','requestToPublicationMs','motionVsPublicationMs')})
 steps=[a for a in records if a['actorStep']]
 summary=dict(tsvSha256=sha(out),source=sha(trace),limits=metrics,risks=risks,all=agg(records),steps=agg(steps),startsAtRest=agg([a for a in steps if a['submittedFromRest']]))
 print(key,summary['steps'],metrics,risks)
 return summary
d={key:analyze(key)for key in sys.argv[1:]}
o=dict(runs=d,notes=[
 'Each row is a change of actor cell in the fresh combat timeline. The timing-only Glide driver appends one field, lastPaidRevision consumed by the world. The older control has no automatic step handoff and uses only the HUD revision. Samples are taken at the beginning of Update. The recorded request frame comes from CampfireDispatch. Native submit itself runs after the Update timestamp. The publication frame is sampled before the HUD publication on that frame.',
 'Observed payment is the earlier observed paid revision or HUD revision. It is an observation bound, not a timestamp inside the simulation. A positive early motion must follow a payment signal for the exact actor step and revision. A step starts after a sample within 0.001 of the origin followed by motion greater than 0.01. If a prior step is still moving, request-to-motion includes that remaining time. Rows without an exact sampled origin are kept in TSV but omitted from that statistic. The independent distance envelope covers all frames, using the sum of shortest grid-route lengths authorized at each sample (octile distance, so multi-cell UseCunningMovement includes both axial and diagonal legs). The original straight-line audit of L3 undercounted the multi-cell bends and showed 1.815 world units excess. The original diagnostic is retained as chord-l3fight.json. A small deficit can occur where an angle is traversed between samples. All displacements are in world units, all timings are measured in ms.'])
(r/('paid-'+sys.argv[-1]+'.json')).write_text(json.dumps(o,indent=2)+'\n')
for data in d.values():
 assert not data['risks'] and all(v['maxExcess']<=.001 for v in data['limits'].values())
