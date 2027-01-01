from pathlib import Path
import csv,hashlib,math,statistics,json,sys,re
r=Path(__file__).resolve().parent
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
def rows(f,header=True):
 with f.open(encoding='utf-8-sig')as stream:
  return list((csv.DictReader if header else csv.reader)(stream,delimiter='\t'))
def summary(values):
 s=sorted(float(x) for x in values)
 return dict(n=len(s),median=round(statistics.median(s),4),p95=round(s[math.ceil(.95*len(s))-1],4),max=round(s[-1],4),total=round(sum(s),4))if s else None
def analyze(tag):
 p=r/tag;source=r/(tag+'Source')
 markers=json.loads((source/'markers.json').read_text())
 log=(p/'play.txt').read_text()
 assert 'END OF PROBE'in log and ' FAIL 'not in log and ' ERROR 'not in log
 c=rows(p/'commits.tsv',False)
 ref=rows(r/'s1fight/commits.tsv')
 assert len(c)==70 and [int(x[2]) for x in c]==list(range(431,501))
 assert [[x[2],x[3],x[4],x[5],x[6]]for x in c]==[[x[k]for k in ('revision','actor','kind','target','rng')]for x in ref if 431<=int(x['revision'])<=500]
 timing={int(x['to']):x for x in (dict(re.findall(r'(\w+)=([\w.]+)',line)) for line in (p/'editor.log').read_text(errors='replace').splitlines() if line.startswith('CampfireCommit '))if 'to'in x}
 frames={int(x['frame']):x for x in rows(p/'telemetry.tsv')if x['phase']=='combat'}
 segments={}
 for x in rows(p/'segments.tsv'):
  k=int(x['revision'])
  label=markers[x['key']]['label'] if x['key']!='-1' else 'wall'
  stack=segments.setdefault(k,{}).setdefault(x['lane'],{})
  assert label not in stack
  stack[label]=(int(x['calls']),float(x['inclusiveMs']),float(x['exclusiveMs']))
 assert sorted(segments)==list(range(431,501))
 full=[]
 for f,b,k,actor,kind,target,rng in c:
  x=timing[int(k)];t=frames[int(f)]
  assert int(x['frame'])==int(f)
  record=dict(revision=int(k),actor=actor,kind=kind,frameMs=float(t['ms']),late=float(t['lateEnd']),camera=float(t['renderEnd'])-float(t['renderStart']),afterRender=float(t['ms'])-float(t['renderEnd']),allocationMB=float(t.get('GC Allocated In Frame',0))/1e6)
  for name in ('commandMs','optionsMs','uiMs','totalMs','hostWaitMs','captureMs'):record[name]=float(x[name])
  for lane in ('worker','main'):
   assert 'wall'in segments[int(k)][lane]
   for step,(calls,incl,excl) in segments[int(k)][lane].items():
    for suffix,val in (('Count',calls),('Inclusive',incl),('Exclusive',excl)):
     record[lane+'_'+step+suffix]=val
  full.append(record)
 keys=list(dict.fromkeys(k for row in full for k in row))
 with (p/'segments-by-commit.tsv').open('w',newline='') as file:
  w=csv.DictWriter(file,delimiter='\t',lineterminator='\n',fieldnames=keys,restval=0)
  w.writeheader();w.writerows(full)
 measures={}
 for scope,prefix in (('enemy','camp.deep-dwarf'),('party','camp.party'),('combined','')):
  group=[x for x in full if x['actor'].startswith(prefix)]
  totals=measures[scope]={k:summary(x.get(k,0) for x in group) for k in keys if k not in ('revision','actor','kind') and not k.endswith('Count')}
  print(tag,scope,len(group),'total, frame',totals['totalMs']['median'],totals['frameMs']['median'])
  for lane in ('worker','main'):
   print(lane,[(k,round(v['total']/len(group),2))for k,v in sorted(totals.items(),key=lambda pair:-pair[1]['total'])if k.startswith(lane+'_')and k.endswith('Exclusive')][:6])
 out=dict(hashes={x.name:sha(x) for x in (source/'markers.json',source/'source.json',source/'late.patch.txt',p/'LateProbe.cs.txt',p/'play.txt',p/'segments.tsv',p/'commits.tsv',p/'segments-by-commit.tsv',p/'telemetry.tsv')},markerCoverage={k:v['label']for k,v in markers.items()},measures=measures)
 (p/'segments.json').write_text(json.dumps(out,indent=2)+'\n')
 return out
arms={k:analyze(k)for k in sys.argv[1:]}
sameDriver=len({arm['hashes']['LateProbe.cs.txt']for arm in arms.values()})==1
assert sameDriver
coverage=list({v for arm in arms.values()for v in arm['markerCoverage'].values()})
missing={key:sorted(set(coverage)-set(arm['markerCoverage'].values()))for key,arm in arms.items()}
meta=dict(sameDriver=sameDriver,missingMarkers=missing,method=['Fresh seed 1 native command prefix verified through r430 including r124 opening. Live Auto Party publications r431 through r500 include enemies and party. All 70 published commands, targets and RNG states matched the full reference fight. No restored state initiated the trials.','Instrumented Editor builds. Nested stopwatch scopes report inclusive wall time and exclusive wall time after subtracting nested instrumented scope durations only. Zero applies when a marker was absent in a command. Main wall includes logging and end-of-command pacing. Worker wall includes preparation. Frame intervals include rendering. Measures overlap across threads. These trials isolate costs but cannot establish causes or replace full gameplay and replay controls.'],runs=arms)
(r/('comparison-cost-'+sys.argv[-1]+'.json')).write_text(json.dumps(meta,indent=2)+'\n')