"""Independent launch diagnostic audit. Read retained trace samples and compare held and late windows."""
from pathlib import Path
import hashlib,json,csv,sys
r=Path(__file__).resolve().parent
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
tag=sys.argv[1];q=r/(tag+'Launch');text=(q/'play.txt').read_text()
results={}
for key in ('stale','early'):
 src=q/(key+'.tsv')
 if not src.exists():continue
 rows=list(csv.DictReader(src.read_text().splitlines(),delimiter='\t'))
 held=[z for z in rows if z['held']=='True']
 end=float(rows[-1]['ms'])
 settled=[z for z in rows if float(z['ms'])>=end-500]
 revisions=sorted({int(z['rev'])for z in rows})
 stats=results[key]=dict(frames=len(rows),heldFrames=len(held),heldDurationMs=round(float(held[-1]['ms'])-float(held[0]['ms']),4),revisions=revisions,
   liftDuringHold=max(float(z['lift'])for z in held),maxYawHeld=max(float(z['yaw'])for z in held),
   observedQueue=any(z['queued']=='True'for z in held),queueWithdrawn=held[-1]['queued']=='False',
   everAuto=any(z['auto']=='True' for z in rows),maxRootDrift=max(float(z['drift'])for z in rows),finalFrames=len(settled),
   finalMaxAnkleDistance=max(max(float(z['lDist']),float(z['rDist'])) for z in settled),finalMaxLift=max(abs(float(z['lift'])) for z in settled),
   finalIdle=all(z['active']==z['busy']==z['auto']==z['queued']=='False'for z in settled),save=sha(q/(key+'.ddsave')),trace=sha(src))
 print(key,stats)
issues=[z for z in text.splitlines() if ' FAIL 'in z or ' ERROR 'in z]
report=dict(completed='END OF PROBE'in text,passes=text.count(' PASS '),issues=issues,trials=results,notes=[
 'The only game hook in this isolated control is a first-step worker gate before native submission. The rejection variant deliberately submits the first movement with a stale expected revision to the true owner, not a simulated failure. The early variant queues Auto Party then issues right-click before that first request can commit.',
 'A clean launch must keep the standing center fixed until movement payment. The stale command must leave the complete save unchanged and allow both ankles to settle within 0.002 units of their initial transform over the final 500 ms. The early cancel can produce one BeginWorldStep, leaving the traversal in progress until explicit clock action, without automating it. No response times from this gated test are used as normal gameplay timings.'])
(r/('launch-'+tag+'.json')).write_text(json.dumps(report,indent=2)+'\n')
assert report['completed']and not issues
for key,v in results.items():
 assert v['liftDuringHold']>.01 and v['maxRootDrift']<=.0001 and v['maxYawHeld']<=.001
 assert not v['everAuto']and v['finalIdle']and v['queueWithdrawn']
 assert v['revisions']==([4]if key=='stale'else[4,5])
assert results['stale']['finalMaxAnkleDistance']<=.002 and results['early']['observedQueue']
