from pathlib import Path
import csv,json,math,re,sys
root=Path(__file__).resolve().parent
def stats(seq):
 t=sorted(list(seq))
 if not t:return None
 return [len(t),round(t[(len(t)-1)//2],3),round(t[math.ceil(len(t)*.95)-1],3),round(t[-1],3),round(sum(t),3)]
def main(arm):
 p=root/arm
 text=(p/'play.txt').read_text()
 source=(p/'editor.log').read_text(errors='ignore')
 spans={int(v['frame']):v for v in (dict(re.findall(r'(\w+)=([\w.]+)',line))for line in source.splitlines()if line.startswith('CampfireCommit ')) if v.get('frame')}
 d=[]
 for line in csv.DictReader((p/'telemetry.tsv').open(),delimiter='\t'):
  if not line.get('UIElements.UpdateLayout'):continue
  t={k:float(v) for k,v in line.items() if k!='phase'}
  c=spans.get(int(t['frame']))
  rc=lambda m:t.get(m,0)/1e6
  d.append(dict(phase=line['phase'],frame=int(t['frame']),rev=int(t['revNow']),busy=int(t['busyNow']),begin=t['start'],jobHandleMs=rc('JobHandle.Complete'),waitSignalMs=rc('Semaphore.WaitForSignal'),gpuWaitMs=rc('Gfx.WaitForPresentOnGfxThread'),editorLoopMs=rc('EditorLoop'),targetWaitMs=rc('WaitForTargetFPS'),waitForMainMs=rc('Gfx.WaitForGfxCommandsFromMainThread'),publish=int(bool(c)),ms=t['ms'],gc=int(t['gc']),allocMB=rc('GC Allocated In Frame'),GCms=rc('GC.Collect'),incMs=rc('GarbageCollector.CollectIncremental'),mmain=rc('Main Thread'),loop=rc('PlayerLoop'),Update=rc('Update.ScriptRunBehaviourUpdate'),LateUpdate=rc('PreLateUpdate.ScriptRunBehaviourLateUpdate'),uiLayout=rc('UIElements.UpdateLayout'),behaviour=rc('BehaviourUpdate'),view=t['viewMs'],sync=t['syncMs'],world=t['worldMs'],navigation=t['pumpMs'],forecast=t['forecastMs'],refresh=t['refreshMs'],dispatch=t['dispatchMs'],publishScope=t['publishMs'],signals=t['signalsMs'],impact=t['impactMs'],pose=t['posesMs'],visibility=t['visibilityMs'],visits=int(t['visibilityN']),lastLate=t['lateEnd'],beforeCamera=t['renderStart']-t['lateEnd'],camera=t['renderEnd']-t['renderStart'],afterCamera=t['ms']-t['renderEnd'],cmd=float(c['commandMs'])if c else None,warm=float(c['optionsMs'])if c else None,total=float(c['totalMs'])if c else None))
 metrics=['ms','gc','allocMB','GCms','incMs','Update','lateEnd','uiLayout','lastLate','beforeCamera','camera','afterCamera','refresh','world','sync','visibility','visits','pose','cmd','warm','total']
 summ={}
 pub=[]
 for name in ['warm','thief','cleric','tactical','combat']:
  allRows=[r for r in d if r['phase']==name]
  if not allRows:continue
  q=[r for r in allRows if r['publish']];pub+=q
  summ[name]=dict(published={k:stats([r[k]for r in q]) for k in metrics if k in q[0]},allFrames={k:stats([r[k]for r in allRows if r[k]!=None])for k in metrics if k in q[0]},idle={k:stats([r[k]for r in allRows if r[k]!=None and not r['publish']])for k in metrics if k in q[0]},worst=sorted(allRows,key=lambda x:-x['ms'])[:4])
  print(name,len(q),summ[name]['published']['ms'],'vis',summ[name]['published']['visibility'],'layout',summ[name]['published']['uiLayout'],'render',summ[name]['published']['camera'])
 cols=list(d[0])
 with (p/'frames-compact.tsv').open('w',newline='')as f:
  w=csv.DictWriter(f,fieldnames=cols,delimiter='\t',lineterminator='\n');w.writeheader();w.writerows({k:round(v,4)if type(v)==float else v for k,v in r.items()}for r in d if r['publish']or r['ms']>45 or r['rev'] in(135,157,176) and r['phase']=='combat')
 focus=[r for r in pub if r['phase']=='combat' and r['rev']in(135,157,176)]
 for row in focus:print(row)
 diag=dict(complete='END OF PROBE' in text,faults=[l for l in text.splitlines()if ' FAIL 'in l or ' ERROR ' in l],phases=summ,focus=focus,method='Isolated Unity Play Mode seed 1. TraceClock boundaries at early Update, LateUpdate, render callbacks and next early Update. Nested intervals overlap. Includes profiler overhead. Native command and option time from Unity worker stamps. Arrays are count, lower median, p95, maximum, total. ProfilerRecorder values retain engine accounting delays. Main allocations from GC Allocated In Frame only; Mono GetAllocatedBytesForCurrentThread returned zero. Byte data may include workers. The profile is diagnostic, not a release benchmark.')
 d_focus=[]
 workers=[]
 for row in csv.reader((p/'worker.tsv').open(),delimiter='\t'):
  workers.append(dict(phase=row[0],frame=int(row[1]),scope=row[2],start=float(row[3]),end=float(row[4]),dt=float(row[5])))
 for rev in [135,157,176]:
  rows=[q for q in d if q['phase']=='combat'and q['rev']==rev and not q['publish']]
  if not rows:continue
  slow=max(rows,key=lambda q:q['ms'])
  w=[q for q in workers if q['phase']=='combat' and q['start']<slow['begin']+slow['ms'] and q['end']>slow['begin']]
  d_focus.append(dict(revision=rev,peak=slow,overlap=w,frames=stats(x['ms']for x in rows),slowestContext=[q for q in d if abs(q['frame']-slow['frame'])<=1]))
 diag['unpublishedFocus']=d_focus
 diag['method']+=' Focus captures the slowest nonpublishing interval at the sampled post-frame revision. Worker events can overlap each other and the frame. Profiler counters may reflect earlier frames. Phase wall times from request through next early Update include recording overhead. All 86 combat actions in the profile are ordinary scene publications at normal speed after the fresh r124 setup.'
 diag['worstUnpublished']=sorted((q for q in d if q['phase']=='combat' and not q['publish']),key=lambda q:-q['ms'])[:10]
 (p/'profile.json').write_text(json.dumps(diag,indent=2)+'\n')
for a in sys.argv[1:]:main(a)
