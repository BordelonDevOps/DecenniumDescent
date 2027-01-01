"""Audit new runs. Existing L3/M and pilot observations are left intact."""
from pathlib import Path
import math,sys,statistics,hashlib,json
r=Path(__file__).resolve().parent
m=sys.argv[1];suffix=sys.argv[2]if len(sys.argv)>2 else'paired'
host=json.loads((r/f'ABBA-{m}-{suffix}.json').read_text())
assert [z['Side']for z in host]==['l3',m,m,'l3'] and all(q['Pass']for q in host)
original=json.loads((r/f'ordinary-{m}.json').read_text())
params=[q['Name'] for q in host]
sys.argv=[sys.argv[0]]
from routes13 import metric
from paths13 import row
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
fields=list(original['byRun'][m])
routes=['thief','soldier','thief2','reverse','cleric','paladin']
def stats(x):
 a=sorted(x)
 return dict(n=len(a),median=round(statistics.median(a),5),mean=round(statistics.mean(a),5),p95=round(a[math.ceil(len(a)*.95)-1],5),max=round(max(a),5),min=round(min(a),5))
def summary(rows):
 return {k:stats([r[k]for r in rows])for k in fields}
def pack(name):
 q=r/name;log=(q/'play.txt').read_text()
 assert 'END OF PROBE'in log and ' FAIL 'not in log and ' ERROR 'not in log and log.count(' PASS ')==17
 assert sha(q/'OrdinaryProbe.cs.txt')==sha(r/'l3ordinary/OrdinaryProbe.cs.txt')
 data={};audit={}
 for k in ['warm','stop']+routes:
  b=metric(q,k);pay=b['payment']
  path=row(q/(k+'.tsv'))
  assert b['sha256']==sha(r/'l3'/(k+'.ddsave')) and path['passed'] and pay['noTranslationBeforeCommittedCell'] and pay['maximumPrecommitDrift']==0 and not pay['staleGaps']
  audit[k]=dict(metrics=b,path=path)
  if k not in routes:continue
  s={**b,**pay,**b['ankles'],'observedCellLagAfterCommitMs':b['firstCellChangeMs']-pay['firstCommittedCellObservationMs'],'activeP95FrameMs':b['p95FrameMs']}
  data[k]={name:s[name]for name in fields}
 (q/'ordinary-report.json').write_text(json.dumps(dict(probe=sha(q/'OrdinaryProbe.cs.txt'),checks=17,lanes=audit),indent=2)+'\n')
 return data
samples={k:pack(k)for k in params}
summaries={k:summary(list(v.values()))for k,v in samples.items()}
pairs={}
for a,b in [(params[0],params[1]),(params[3],params[2])]:
 rows={lane:{k:round(samples[b][lane][k]-samples[a][lane][k],5)for k in fields}for lane in routes}
 pairs[a+'-to-'+b]=dict(byLane=rows,summary=summary(list(rows.values())))
for base in ('l3',m):
 ls=[samples[q['Name']][lane]for q in host if q['Side']==base for lane in routes]
 summaries[base+'ABBA']=summary(ls)
 retained=[original['samples'][q][lane]for q in (base,base+'ordinary')for lane in routes]
 summaries[base+'withEarlier']=summary(ls+retained)
for k in ('firstPublishMs','firstCommittedCellObservationMs','firstLiftMs','firstTranslationMs','firstCellChangeMs','activeP95FrameMs'):
 print(k,' '.join(f"{arm} {S[k]['median']:.2f}/{S[k]['p95']:.2f}"for arm,S in summaries.items()))
notes=['A/B/B/A order, each letter a fresh process and product. A denotes L3 and B the final frozen source. Identical Ordinary driver and per-lane ddsave required. Each run includes a warm and a deliberately canceled route outside the six ordinary lanes. The Ordinal A1-B2 and A4-B3 pairs compare the same routes. All contributions are descriptive. WithEarlier includes the ordinary portion of the original full and repeated route trials as well as the new paired runs.',
'FirstPublish is sampled in early Update at the first observed new HUD revision after BeginWorldStep. This is a visibility bound and may include a second command dispatch in LateUpdate before that frame. FirstCommittedCellObservation is the sampled onset of a paid movement or later HUD revision at the first occupied cell. FirstCellChange is the observed HUD cell only. World translation and lift use the original 0.01-unit thresholds. P95 is nearest rank, the maximum for six or twelve observations. The separate diagnostic logging trials do not enter these observations.',
'Before/after power scheme, OS CPU signals and memory are snapshots. They cannot prove thermal or CPU conditions inside a route. Background CPU seconds group deltas for process IDs present both immediately before and immediately after each Editor lifetime and omit transient processes. No machine settings were changed.']
(r/f'paired-{m}.json').write_text(json.dumps(dict(notes=notes,arms=params,host=host,samples=samples,byRun=summaries,pairedDifferences=pairs),indent=2)+'\n')
