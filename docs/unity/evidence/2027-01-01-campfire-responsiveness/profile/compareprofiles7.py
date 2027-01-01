from pathlib import Path
import csv,hashlib,math,json,sys
r=Path(__file__).resolve().parent
sha=lambda f: hashlib.sha256(f.read_bytes()).hexdigest()
reports={};ref=None
for s in sys.argv[1:]:
 p=r/s
 records=list(csv.reader((p/'commits.tsv').open(),delimiter='\t'))
 trace=[x[2:]for x in records]
 if ref is None:ref=trace
 data=json.loads((p/'profile.json').read_text())
 assert data['complete']and not data['faults'] and trace==ref and len(ref)==42
 report=reports[s]=dict(records=len(trace),matched=(trace==ref),sources=sha(r/(s+'Source')/'source.json'),probe=sha(p/'ProfileProbe.cs.txt'),routes={},publication={},collections={},spikes=data['focus'])
 for phase,value in data['phases'].items():
  phaseRows=value['allFrames'];pub=value['published']
  report['publication'][phase]={k:pub[k]for k in ('ms','refresh','visibility','cmd','warm','camera','uiLayout','total')}
  report['collections'][phase]={k:phaseRows[k]for k in ('ms','gc','allocMB','GCms','incMs')}
  if phase=='combat':continue
  recs=list(csv.DictReader((p/(phase+'.tsv')).open(),delimiter='\t'))
  def first(f):return next((round(float(k['ms']),3)for k in recs if f(k)),None)
  a=recs[0]
  reach=lambda k:math.hypot(float(k['x'])-float(a['x']),float(k['z'])-float(a['z']))
  hud=first(lambda k:(k['actorX'],k['actorY'])!=(a['actorX'],a['actorY']))
  paid=first(lambda k:int(k['paidRevision'])>int(k['revision']))
  report['routes'][phase]=dict(firstMove=first(lambda k:reach(k)>.01),firstHudCell=hud,firstPaid=paid,save=sha(p/(phase+'.ddsave')))
  if phase=='tactical':print(s,phase,report['routes'][phase])
 print(s,report['probe'],report['collections']['combat'])
for x in ('thief','cleric','warm','tactical'):assert len({v['routes'][x]['save']for v in reports.values()})==1
out=dict(method=['Same instrumented conditions, no loaded state. Unity Editor TEST_ONLY seed 1. Fresh startup to r124, then fresh native legal commands verified through r211 and live Play Mode through r253. Exactly 42 matching observed commands, targets, RNG, actors, revisions and 4 identical route save hashes.','Arrays show count, lower median, nearest rank p95, maximum, total. Wall-clock intervals in milliseconds. Published entries include the complete frame from early Update to next early Update containing the measured revision, including render callbacks, UI and probe. Worker timing comes from existing host metrics. Overlap is possible.','GC frame allocations may include worker threads. ProfilerRecorder records Unity GC.Collect and GarbageCollector.CollectIncremental as elapsed marker times in the recorded frame, not exact stop-the-world pauses. Collection count is the per-frame generation-zero delta. No thread-allocation inference. Compare totals at matched 42 commands, observing all-frame count variation.','One instrumented run per arm. Background compilation or verification can affect results. Fresh complete fight and ordinary routes use uninstrumented sources.'],runs=reports)
(r/('comparison-'+sys.argv[-1]+'.json')).write_text(json.dumps(out,indent=2)+'\n')