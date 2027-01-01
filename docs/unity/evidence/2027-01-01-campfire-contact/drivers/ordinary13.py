from pathlib import Path
import json,hashlib,statistics,sys,math,csv
r=Path(__file__).resolve().parent
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
def prefix(label):return (r/(label+'Probe.cs.txt')).read_text().split('        long stoppedAt=nav.SubmittedSteps;')[0].rsplit('        v.RelayRestart();',1)[0].rstrip()
if sys.argv[1]=='install':
 step=(r/'StepProbe.cs.txt').read_text()
 section=step.split('        long stoppedAt=nav.SubmittedSteps;')[0].rsplit('        v.RelayRestart();',1)[0].rstrip()
 # Include the full eight-lane loop and no post-timing checks.
 assert section.endswith('if(nav.Active)v.CancelPlayerIntent();\n        }')
 (r/'OrdinaryProbe.cs.txt').write_text(section+'\n    }\n'+step[step.index('    Texture2D grabUI'):])
 (r/'runOrdinary.ps1').write_text((r/'runStep.ps1').read_text().replace('StepProbe.cs.txt','OrdinaryProbe.cs.txt'))
 print('Identical acquisition prefix retained',len(section))
 raise SystemExit
params=sys.argv[1:];sys.argv=[sys.argv[0]]
from routes13 import metric
from paths13 import row
control,candidate=params
subjects=[control,candidate,control+'ordinary',candidate+'ordinary']
lanes=['thief','soldier','thief2','reverse','cleric','paladin']
fields=['firstBusyMs','firstSubmissionMs','firstPublishMs','firstCommittedCellObservationMs','firstCellChangeMs','firstTranslationMs','firstFootMotionMs','firstLocalFootMs','firstLiftMs','observedCellLagAfterCommitMs','firstToLastMotionMs','activeP95FrameMs','fastLowMs','lowTravel','noLowMs']
samples={};details={};hashes={}
def stats(x):
 a=sorted(x)
 return dict(n=len(a),min=round(a[0],4),median=round(statistics.median(a),4),p95=round(a[math.ceil(.95*len(x))-1],4),max=round(a[-1],4),sampleSd=round(statistics.stdev(a),4))
reference=prefix('Step')
def one(tag):
 assert prefix('Approach')==reference
 q=r/tag; log=(q/'play.txt').read_text()
 assert 'END OF PROBE' in log and ' FAIL 'not in log and' ERROR 'not in log
 probe=next(q.glob('*Probe.cs.txt'));assert probe.read_text().startswith(reference+'\n')
 cases={};audit={}
 for k in ['warm','stop']+lanes:
  b=metric(q,k);pay=b['payment']
  original=sha(r/control/(k+'.ddsave'))
  path=row(q/(k+'.tsv'))
  assert b['sha256']==original and path['passed'] and pay['noTranslationBeforeCommittedCell'] and pay['maximumPrecommitDrift']==0 and not pay['staleGaps']
  if tag.endswith('ordinary'):audit[k]=dict(metrics=b,path=path)
  if k not in lanes:continue
  s={**b,**pay,**b['ankles'],'observedCellLagAfterCommitMs':b['firstCellChangeMs']-pay['firstCommittedCellObservationMs'],'activeP95FrameMs':b['p95FrameMs']}
  cases[k]={name:s[name]for name in fields}
 if audit and tag==candidate+'ordinary':(q/'ordinary-report.json').write_text(json.dumps(dict(probe=sha(probe),checks=log.count(' PASS '),lanes=audit),indent=2)+'\n')
 hashes[tag]={p.name:sha(p)for p in q.iterdir()if p.suffix in ('.tsv','.txt','.ddsave','.log','.json')}
 return cases
for tag in subjects:samples[tag]=one(tag)
def summary(data):return {k:stats([t[k]for t in data])for k in fields}
for tag in subjects:details[tag]=summary(list(samples[tag].values()))
for base in (control,candidate):
 details[base+'Pooled']=summary(list(samples[base].values())+list(samples[base+'ordinary'].values()))
def paired(a,b):
 return {k:stats([samples[y][lane][k]-samples[x][lane][k]for x,y in zip(a,b)for lane in lanes])for k in fields}
differences={name:paired([control+suffix],[candidate+suffix])for name,suffix in [('first',''),('repeat','ordinary')]}
differences['pooled']=paired([control,control+'ordinary'],[candidate,candidate+'ordinary'])
for k in fields: print(k,' '.join(f"{tag}: {S[k]['median']:.2f}/{S[k]['p95']:.2f}" for tag,S in details.items()))
out=dict(notes=['Two independent empty-product D3D11 Play Mode runs per build with the same eight-lane ordinary measurement prefix. Warm and deliberate Esc interrupt are retained outside the six-lane distributions. Repeated trial omits all following sections. Clock, seed, stage and commands are unchanged. All saved bytes compared with L3 before pooling.','The first publication is the first observed HUD revision change (BeginWorldStep). Committed-cell observation is the first sampled HUD or paid movement revision at the new cell. First cell change tracks the HUD, separately. The difference measures how far visible committed motion can lead the HUD. These are sampled delays, not thread CPU times.','Root, world foot, root-relative foot motion, and foot lift use 0.01 world thresholds. For six or twelve samples p95 is the maximum by nearest rank. Sample standard deviations include lane variability and cannot isolate host noise. Repeated trials are descriptive.','Per-lane paired differences are candidate minus control, milliseconds for time fields and world units for lowTravel. The paired median can differ from the difference between pooled build medians.'],samples=samples,byRun=details,paired=differences,hashes=hashes)
(r/('ordinary-'+candidate+'.json')).write_text(json.dumps(out,indent=2)+'\n')
