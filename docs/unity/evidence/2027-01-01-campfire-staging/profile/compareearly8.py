from pathlib import Path
import json,csv,math,statistics,hashlib,sys
root=Path(__file__).resolve().parent
def h(f):return hashlib.sha256(f.read_bytes()).hexdigest()
def stats(xs):
 a=sorted(xs)
 if not a:return None
 return dict(n=len(a),median=round(statistics.median(a),3),p95=round(a[math.ceil(.95*len(a))-1],3),worst=round(a[-1],3),over33=sum(v>33 for v in a),over50=sum(v>50 for v in a),over100=sum(v>100 for v in a),total=round(sum(a),3))
summary={}
canonical=None;driver=None
for n in sys.argv[1:]:
 p=root/n
 diag=json.loads((p/'profile.json').read_text())
 assert diag['complete']and not diag['faults']
 raw=list(csv.DictReader((p/'telemetry.tsv').open(),delimiter='\t'))
 c=list(csv.reader((p/'commits.tsv').open(),delimiter='\t'))
 assert len(c)==86 and [int(x[2])for x in c]==list(range(125,211))
 if not canonical:
  canonical=[x[2:]for x in c]
  driver=h(p/'EarlyProbe.cs.txt')
 assert [x[2:]for x in c]==canonical and h(p/'EarlyProbe.cs.txt')==driver
 pub={int(x[0])for x in c}
 d=summary[n]=dict(source=h(root/(n+'Source')/'source.json'),telemetry=h(p/'telemetry.tsv'),commits=h(p/'commits.tsv'),driver=driver,window={},outsideFocus=[],worstOutside=diag['worstUnpublished'][:5])
 for q in diag['unpublishedFocus']:
  row=q['peak'];d['outsideFocus'].append(dict(revision=q['revision'],frames=q['frames'],peak={k:row[k]for k in ('frame','ms','busy','view','world','navigation','visibility','refresh','camera','afterCamera','Update','LateUpdate','lastLate','mmain','loop','gc','GCms','incMs','allocMB','jobHandleMs','waitSignalMs','gpuWaitMs','editorLoopMs','targetWaitMs')},overlappingWorkerScopes=q['overlap']))
 for band,rows in [('combat',[x for x in raw if x['phase']=='combat']),('staging',[x for x in raw if x['phase']in('cleric','thief')]),('tactical',[x for x in raw if x['phase']=='tactical'])]:
  def visible(x):return int(x['frame'])in pub if band=='combat'else int(x['publishN'])>0
  def get(key):return [float(x[key])for x in rows]
  d['window'][band]=dict(allFrames=stats(get('ms')),outside=stats([float(x['ms'])for x in rows if not visible(x)]),publications=stats([float(x['ms'])for x in rows if visible(x)]),allocationMB=round(sum(get('GC Allocated In Frame'))/1e6,4),collections=int(sum(get('gc'))),collectMs=round(sum(get('GC.Collect'))/1e6,3),incrementalMs=round(sum(get('GarbageCollector.CollectIncremental'))/1e6,3))
 print(n,'combat',d['window']['combat'])
 for f in d['outsideFocus']:print(f['revision'],f['peak']['ms'],[x['scope']for x in f['overlappingWorkerScopes']])
out=dict(runs=summary,method=['Unity Editor 6000.3.28f1 instrumented seed 1 Play Mode with a fresh setup at r124. Same driver and automatic party with two manual opening prompts and explicit resume. Exactly 86 live publication IDs, actors, kinds, RNG states, targets and revisions are checked against the Q3 full fight. Routing and tactical phases use separate fresh seeds.','Phases sample from the start of one Update through the start of the next Update. Combat publication frames are matched by main-thread notification frame. Worker spans and main-thread scopes overlap. Profiler marker readings can lag one frame. Totals are observations, not stop-the-world pause estimates. No causal claim from one run or overlapping worker events.','outsideFocus shows the slowest frame outside publication per specified post-frame revision. Session windows for 135, 157 and 176 vary in length. The staging window combines normal Thief and Cleric routes with no initial warm-up.'])
(root/('comparison-early-'+sys.argv[-1]+'.json')).write_text(json.dumps(out,indent=2)+'\n')