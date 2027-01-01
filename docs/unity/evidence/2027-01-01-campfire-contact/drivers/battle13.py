"""Inspect the isolated Unity Play Mode trace. Run python battle13.py <candidate>fight."""
import collections,csv,hashlib,json,math,re,statistics,sys
from pathlib import Path
here=Path(__file__).resolve().parent
def h(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def stats(z):
 z=sorted(n for n in z if n is not None)
 if not z:return dict(n=0)
 q=lambda k:round(z[math.ceil(k*len(z))-1],3)
 return dict(n=len(z),median=round(statistics.median(z),3),p95=q(.95),max=q(1),total=round(sum(z),3))
def tab(p,rows):
 if not rows:return
 with p.open('w',newline='',encoding='utf8') as f:
  doc=csv.DictWriter(f,fieldnames=rows[0].keys(),delimiter='\t',lineterminator='\n')
  doc.writeheader()
  for row in rows:doc.writerow({k:(round(v,4) if isinstance(v,float) else v)for k,v in row.items()})
F=collections.namedtuple('F','frame ms dt rev busy auto pending x z yaw fl fr hand guard protect incoming contact dl ds hp visible')
def frame(r):
 x=float(r['x']);z=float(r['z']);yaw=float(r['yaw']);ang=math.radians(yaw)
 def v(k,X,Y,Z):return tuple(float(r[k+key])for key in (X,Y,Z))
 w,y,d=v('left','X','Y','Z');w-=x;d-=z
 hand=(math.cos(ang)*w-math.sin(ang)*d,y,math.sin(ang)*w+math.cos(ang)*d)
 return F(int(r['frame']),float(r['ms']),float(r['dt']),int(r['revision']),int(r['busy']),int(r['auto']),int(r['pending']),x,z,yaw,v('footL','x','y','z'),v('footR','x','y','z'),hand,int(r['guard']),int(r['protect']),float(r['incoming']),float(r['contact']),float(r['leftDelta']),float(r['shieldDelta']),int(r['hp']),int(r['visible']))
def analyze(arm):
 p=here/arm
 text=(p/'play.txt').read_text()
 editor=(p/'editor.log').read_text(errors='ignore')
 commits=list(csv.DictReader((p/'commits.tsv').open(encoding='utf8'),delimiter='\t'))
 counts=collections.Counter()
 offset=int(commits[0]['revision'])-125
 journal={int(c['revision']):c for c in commits}
 poses=collections.defaultdict(list)
 with (p/'frames.tsv').open(encoding='utf8')as ff:
  for r in csv.DictReader(ff,delimiter='\t'):
   if not r.get('visible'):continue
   poses[r['id'].split('.')[-1]].append(frame(r))
 party=poses['paladin'];stamp={f.frame:f.ms for f in party}
 dispatch={int(rev)+1:(int(fr),float(ack))for fr,rev,ack in re.findall(r'^CampfireDispatch frame=(\d+) revision=(\d+) ackQueuedMs=([\d.]+)',editor,re.M)}
 perf={int(r['to']):r for r in (dict(re.findall(r'(\w+)=([\w.]+)',line))for line in editor.splitlines()if line.startswith('CampfireCommit side='))if 'to' in r}
 timeline=[]
 for rev,c in journal.items():
  m=perf.get(rev,{})
  ask,queued=dispatch.get(rev,(None,None))
  timeline.append(dict(**c,requestFrame=ask,queueMs=queued,**{k:float(m[k])if k in m else None for k in ('commandMs','optionsMs','hostWaitMs','uiMs','totalMs')}))
 tab(p/'timeline.tsv',timeline)
 movement=[]
 # Only transitions which changed native party cell. A pending move need not change the cell.
 for actor,rows in poses.items():
  byframe={a.frame:i for i,a in enumerate(rows)}
  for last,c in zip(commits,commits[1:]):
   prev=last[actor].split(',')[:2];cell=c[actor].split(',')[:2]
   if prev==cell:continue
   rev=int(c['revision']);commit=float(c['ms'])
   issued=dispatch.get(rev,(None,None))[0]
   idx=byframe.get(int(c['frame']))
   if idx is None:continue
   start=rows[idx];dst=tuple((int(k)-2)*2.15 for k in cell)
   series=[]
   for z in rows[idx+1:idx+1200]:
    if z.ms-commit>2600:break
    if z.rev>rev and z.rev in journal and journal[z.rev][actor].split(',')[:2]!=cell:break
    series.append(z)
   def first(test):return next((f for f in series if test(f)),None)
   root=first(lambda f:math.hypot(f.x-start.x,f.z-start.z)>.01)
   foot=first(lambda f:max(math.dist(f.fl,start.fl),math.dist(f.fr,start.fr))>.01)
   arrival=first(lambda f:math.dist((f.x,f.z),dst)<.001)
   def delta(f):return f.ms-commit if f else None
   extended=[z for z in rows[idx+1:idx+1200]if z.ms-commit<=2600]
   sampleMin=min((math.dist((z.x,z.z),dst)for z in extended),default=None)
   def projection(q,z):
    dx=z.x-q.x;dz=z.z-q.z
    t=max(0,min(1,((dst[0]-q.x)*dx+(dst[1]-q.z)*dz)/max(1e-10,dx*dx+dz*dz)))
    return math.dist(dst,(q.x+t*dx,q.z+t*dz))
   gap=min((projection(q,z)for q,z in zip([start]+extended,extended)),default=math.inf)
   movement.append(dict(revision=rev,actor=actor,command=c['kind'],before=','.join(prev),after=','.join(cell),visible=start.visible,pending=c['pending'],busyAtFrame=start.busy,observedRequestFrameMs=stamp.get(issued),notificationMs=commit,rootFromNotificationMs=delta(root),footFromNotificationMs=delta(foot),arrivalFromNotificationMs=delta(arrival),extendedSampleMinWorld=sampleMin,extendedSegmentGapWorld=gap,requestFrameToRootMs=root.ms-stamp[issued]if root and issued in stamp else None,requestFrameToFootMs=foot.ms-stamp[issued]if foot and issued in stamp else None,minimumErrorWorld=min((math.dist((f.x,f.z),dst)for f in series),default=None)))
 movement.sort(key=lambda m:m['revision'])
 tab(p/'moves.tsv',movement)
 transitions=[]
 for i,c in enumerate(party[1:],1):
  prev=party[i-1]
  labels=[name+('+'if getattr(c,name) else '-')for name in ('guard','protect','pending') if getattr(prev,name)!=getattr(c,name)]
  labels.extend(name for name in ('incoming','contact')if getattr(c,name) and getattr(c,name)!=getattr(prev,name))
  if not labels:continue
  counts.update(labels)
  clip=[f for f in party[i:i+200]if f.ms-c.ms<=550]
  pre=prev.hand
  def pose(t):
   f=min(clip,key=lambda z:abs(z.ms-c.ms-t))
   return ','.join(f'{n:.4f}' for n in f.hand)
  rec=journal.get(c.rev,{})
  transitions.append(dict(frame=c.frame,ms=c.ms,revision=c.rev,actor=rec.get('actor'),kind=rec.get('kind'),target=rec.get('target'),events='+'.join(labels),guard=c.guard,protect=c.protect,pending=c.pending,hp=c.hp,guardArmStart=pose(0),arm100ms=pose(100),arm220ms=pose(220),arm400ms=pose(400),arm550ms=pose(550),peakHandDisplacement=max(math.dist(pre,f.hand)for f in clip),peakHandRotationStep=max(f.dl for f in clip),peakRendererRotationStep=max(f.ds for f in clip),worstFrameMs=max(f.dt for f in clip)))
 tab(p/'transitions.tsv',transitions)
 timing={}
 for group in ['all','party','enemy',*poses,'late','pending','steps','afterR275','afterR430','matchedLate']:
  def includes(t):
   if group=='all':return True
   if group=='party':return t['actor'].startswith('camp.party.')
   if group=='enemy':return t['actor'].startswith('camp.deep-dwarf.')
   if group=='late':return int(t['revision'])>=500
   if group=='pending':return t['pending']=='True'
   if group=='matchedLate':return 430+offset<int(t['revision'])<=610+offset
   if group.startswith('afterR'):return int(t['revision'])>int(group[6:])
   if group=='steps':return t['kind']=='TacticalStep'
   return t['actor']=='camp.party.'+group
  records=[t for t in timeline if includes(t)]
  timing[group]={key:stats(row[key] for row in records)for key in ('queueMs','commandMs','optionsMs','uiMs','totalMs')}
  timing[group]['worstRevisions']=[r['revision']for r in sorted(records,key=lambda z:-(z['totalMs']or 0))[:4]]
 terminal=(p/'terminal.ddsave');replay=p/'replay.ddsave'
 complete='END OF PROBE'in text and terminal.exists() and replay.exists()
 result=dict(complete=complete,terminalObserved='PASS All commits observed, terminal'in text,strictReplay='PASS Terminal save/load with FullReplay'in text,receiptReplay='PASS Fresh replay from receipt commands and StepEnemy decisions'in text,tests=text.count('Z PASS '),issues=[s for s in text.splitlines()if any(k in s for k in (' ERROR ',' GAP ',' FAIL '))],diagnostics=['Editor SearchDatabase startup exception'] if 'UnityEditor.Search.SearchDatabase' in editor else [],terminalReplayEqual=terminal.exists() and replay.exists() and h(terminal)==h(replay),commands=len(commits),observedDispatches=len(dispatch),timingRecords=len(perf),rounds=max([int(c['round']or 0) for c in commits]),lastRevision=commits[-1]['revision'],elapsedToLastCommitMs=float(commits[-1]['ms']),frames=stats(r.dt for r in party),framesAfterR275=stats(r.dt for r in party if r.rev>275),framesAfterR430=stats(r.dt for r in party if r.rev>430),framesMatchedLate=stats(r.dt for r in party if 430+offset<r.rev<=610+offset),over50ms=sum(r.dt>50 for r in party),over100ms=sum(r.dt>100 for r in party),over250ms=sum(r.dt>250 for r in party),outliers=[dict(ms=f.ms,dt=f.dt,frame=f.frame,revision=f.rev)for f in sorted(party,key=lambda f:-f.dt)[:8]],durationsMs=timing,transitions=dict(counts),actualMoves=dict(counts=dict(collections.Counter(i['actor']for i in movement)),notSampledBeforeNextStep=[i['revision'] for i in movement if i['arrivalFromNotificationMs']==None],notSampledWithin2600ms=[i['revision'] for i in movement if i['extendedSampleMinWorld']==None or i['extendedSampleMinWorld']>.001],missedIncludingInterpolatedSegments=[i['revision'] for i in movement if i['extendedSegmentGapWorld']>.001],**{k:stats(m[k] for m in movement)for k in ('rootFromNotificationMs','footFromNotificationMs','arrivalFromNotificationMs','requestFrameToRootMs','requestFrameToFootMs')}),hashes={f.name:h(f) for f in p.iterdir()if f.is_file()and f.suffix in ('.tsv','.txt','.ddsave','.log','.jpg')},notes=['Fresh seed 1. Native infiltration setup r1, matched walk vectors, issued Bloodleech and coordinated opening. Same profile and receipts as retained L3. Independent replay checks the opening and prepared seed 1 strike against D03. Play Mode Auto Party via UI. Explicit visible options for the opening and explicit Resume. Normal timing with instrumentation, no pacing override. Separate late windows report both arms after r275 and after r430.','timeline.tsv joins command notifications and measured host timing. A request frame is sampled near the beginning of Update. Its timestamp can precede actual submission by a fraction of a frame. StateCommitted timestamps are notifications on the main thread. First motion in moves.tsv is a .01 displacement of root or either ankle after that notification; ongoing motion can contribute. Arrival is within .001 world of the new authoritative cell before another move or 2600ms. Extended checks continue through further updates to include retained bends and straight-line movement across a cell. Segment gaps interpolate consecutive root samples; they are not exact rendered positions.','transitions.tsv records Paladin motion Guarded and Protecting flags, tracked incoming attacks and block contacts, plus any pending response (not entirely Paladin). Left hand XYZ sampled relative to root yaw near indicated time offsets, in world units. Shield renderer may be skinned to an anchor. Prefer hand displacement. 550ms windows can overlap other actions. No hit claims derived from pose.'])
 (p/'summary.json').write_text(json.dumps(result,indent=2)+'\n')
 print(arm,complete,result['commands'],result['lastRevision'],result['issues'],result['frames'],result['transitions'],result['durationsMs']['all']['totalMs'],result['actualMoves']['counts'])
 return result
if __name__=='__main__':
 results=[analyze(arm)for arm in sys.argv[1:]]
 if len(results)==2:
  print('Same save files:',{n:results[0]['hashes'].get(n)==results[1]['hashes'].get(n)for n in ('opening.ddsave','terminal.ddsave','replay.ddsave')})
