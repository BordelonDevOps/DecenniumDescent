import csv,math,re,statistics,json,hashlib
from pathlib import Path
base=Path(__file__).parent
def h(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def metric(q,label):
 raw=(q/'play.txt').read_text(encoding='utf8')
 begin=next(s for s in raw.splitlines() if 'BEGIN '+label+' ' in s)
 end=next(s for s in raw.splitlines() if 'END '+label+' ' in s)
 cell=float(re.search(r'cell=([0-9.]+)',begin)[1])
 cells=[(int(x),int(y)) for x,y in re.findall(r'\((\d+),\s*(\d+)\)',begin)]
 nodes=[cells[0],*cells[2:]]
 corners=[(x,y) for (a,b),(x,y),(c,d) in zip(nodes,nodes[1:],nodes[2:]) if (x-a,y-b)!=(c-x,d-y)]
 path=q/(label+'.tsv')
 rows=[{k:float(v) for k,v in line.items()} for line in csv.DictReader(path.read_text().splitlines(),delimiter='\t')]
 intervals=[]
 def loc(z,k=''):return (z[k+'x'],z[k+'z'])
 for a,b in zip(rows,rows[1:]):
  d=math.dist(loc(a),loc(b))/cell
  dt=b['dt']
  dyaw=abs((b['yaw']-a['yaw']+180)%360-180)
  foot=min(math.dist(loc(a,side),loc(b,side)) for side in ('footL','footR'))/cell
  intervals.append((d,dt,dyaw,foot))
 def p95(data):return sorted(data)[math.ceil(len(data)*.95)-1] if data else 0
 moving=[i for i,e in enumerate(intervals) if e[0]>.0001]
 if not moving:return {'noMovement':True}
 active=intervals[moving[0]:moving[-1]+1]
 length=sum(e[0] for e in active)
 elapsed=sum(e[1] for e in active)
 speeds=[d*1000/dt for d,dt,_,_ in active if dt>0]
 gaps=[];stopped=0
 for d,dt,_,_ in active:
  if d<=.0001:stopped+=dt
  elif stopped:gaps.append(stopped);stopped=0
 if stopped:gaps.append(stopped)
 distances=[min(math.dist(loc(row),((x-2)*cell,(y-2)*cell))/cell for row in rows) for x,y in corners]
 yaw=lambda x:abs((x+180)%360-180)
 first=rows[moving[0]+1]
 turnArrival={}
 if label=='reverse':
    turnArrival=dict(firstYaw=rows[0]['yaw'],yawAtFirstMotion=first['yaw'],rotationBeforeTravelDeg=yaw(rows[0]['yaw']-first['yaw']),travelStartErrorDegrees=yaw(first['yaw']-180),maxYawFrameIncludingDeparture=max(e[2] for e in intervals),maxOffAxisDriftCells=max(abs(row['x']-rows[0]['x'])/cell for row in rows))
 save=q/(label+'.ddsave')
 metric=dict(**turnArrival,trial=label,nearStillMs=sum(dt for d,dt,_,_ in active if dt>0 and d*1000/dt<.25),slowest5pctCellsPerSec=sorted(speeds)[max(0,math.ceil(len(speeds)*.05)-1)],frames=len(rows),activeFrames=len(active),start=nodes[0],requestedEnd=cells[1],nativeEnd=re.search(r'actor=(\d+,\d+)',end)[1],initialPath=nodes,turnCells=corners,nearestApproachCells=distances,nearestCornerErrorsWorld=[round(cell*d,7) for d in distances],everHidden=any(r['visible']!=1 for r in rows),startErrorWorld=float(re.search('error=([0-9.]+)',begin)[1]),endErrorWorld=float(re.search('error=([0-9.]+)',end)[1]),rootDistanceCells=length,initialWaitMs=rows[moving[0]+1]['ms'],firstToLastMotionMs=elapsed,averageCellsPerSecond=length*1000/elapsed,peakCellsPerSecond=max(speeds),p95FrameMs=p95([e[1] for e in active]),peakFrameMs=max(e[1] for e in active),maxFrameStepCells=max(e[0] for e in active),maxFrameYawDegrees=max(e[2] for e in active),maxStillMs=max(gaps or [0]),totalStillMs=sum(gaps),stillIntervalsOver100ms=sum(x>=100 for x in gaps),ankleSmallerDisplacementP95Cells=p95([e[3] for e in active if e[0]>.0001]),ankleTransformsFound='bones=True' in begin,sha256=h(save),tsvSha256=h(path))

 def firstwhere(test):
  return next((q['ms'] for q in rows if test(q)),None)
 a=rows[0]
 foot=lambda r,k:(r[k+'x'],r[k+'y'],r[k+'z'])
 def localfoot(r,k):
  theta=math.radians(r['yaw'])
  x,y,z=foot(r,k);x-=r['x'];z-=r['z']
  return(x*math.cos(theta)-z*math.sin(theta),y,x*math.sin(theta)+z*math.cos(theta))
 def footdist(r,method):return max(math.dist(method(r,k),method(a,k)) for k in ('footL','footR'))
 metric.update(firstBusyMs=firstwhere(lambda x:x['busy']==1),firstSubmissionMs=firstwhere(lambda x:x['submitted']>0),firstPublishMs=firstwhere(lambda x:x['revision']>a['revision']),firstCellChangeMs=firstwhere(lambda x:(x['actorX'],x['actorY'])!=(a['actorX'],a['actorY'])),firstRootTurnMs=firstwhere(lambda x:yaw(x['yaw']-a['yaw'])>.5),firstTranslationMs=firstwhere(lambda x:math.dist(loc(a),loc(x))>.01),firstFootMotionMs=firstwhere(lambda x:footdist(x,foot)>.01),firstLocalFootMs=firstwhere(lambda x:footdist(x,localfoot)>.01),firstLiftMs=firstwhere(lambda x:max(x[k+'y']-a[k+'y'] for k in ('footL','footR'))>.01))

 def near(q,k):return q[k+'y']<=a[k+'y']+.01
 def shift_ankle(p,q,k):return math.dist(loc(p,k),loc(q,k))
 def drifts(rows):
  feet=('footL','footR')
  nearFloor=[min([shift_ankle(p,q,k) for k in feet if near(p,k)and near(q,k)]or[math.inf]) for p,q in zip(rows,rows[1:])]
  active=[(p,q,d)for p,q,d in zip(rows,rows[1:],nearFloor)if math.dist(loc(p),loc(q))>.0002]
  measured=[(d,q['dt']) for p,q,d in active if d<math.inf]
  return dict(ankleCheckWorld=.01,movingSamples=len(active),lowerAnkleSamples=len(measured),lowTravel=round(sum(i[0]for i in measured),5),lowMax=round(max([i[0]for i in measured]or[0]),5),fastLowMs=round(sum(dt for d,dt in measured if dt>0 and d/dt>.001),3),noLowMs=round(sum(q['dt']for p,q,d in active if d==math.inf),3),higherFootPeak=round(max(max(x[k+'y']-a[k+'y']for k in feet)for x in rows),5))

 paid=lambda z:int(z.get('paidRevision',-1))
 changed=next((z for z in rows if (z['actorX'],z['actorY'])!=(a['actorX'],a['actorY'])),None)
 required=int(changed['revision']) if changed else None
 shift=next(z for z in rows if math.dist(loc(z),loc(a))>.0001)
 accepted=next((z for z in rows if required and max(paid(z),z['revision'])>=required),None)
 metric['payment']=dict(stagingRoute=label!='tactical',firstCellRevision=required,posePriorToHudMs=round(sum(z['dt']for z in rows if paid(z)>z['revision']),4),firstPaidSignalMs=firstwhere(lambda z:paid(z)>z['revision']),firstCommittedCellObservationMs=accepted['ms'] if accepted else None,firstTranslationAt0001Ms=shift['ms'],revisionAtTranslation=int(shift['revision']),paidAtTranslation=paid(shift),noTranslationBeforeCommittedCell=required is not None and max(paid(shift),shift['revision'])>=required,maximumPrecommitDrift=round(max([math.dist(loc(z),loc(a)) for z in rows if required and max(paid(z),z['revision'])<required]or[0]),6),staleGaps=[int(z['frame'])for z in rows if paid(z)>z['revision']+1][:8])
 metric['ankles']=drifts(rows)
 metric['anklesAtTurns']=[drifts([q for q in rows if math.dist(loc(q),((x-2)*cell,(y-2)*cell))<cell*.5]) for x,y in corners if any(math.dist(loc(q),((x-2)*cell,(y-2)*cell))<cell*.5 for q in rows)]
 post=rows[moving[-1]+1:];metric['restOverlaps']=round(sum(min(shift_ankle(p,q,k)for k in ('footL','footR'))for p,q in zip(post,post[1:])),6)
 metric['restYawDegrees']=round(sum(yaw(p['yaw']-q['yaw'])for p,q in zip(post,post[1:])),4)
 metric['restObservationMs']=round(post[-1]['ms']-post[0]['ms'],3)
 return {k:round(v,5) if type(v)==float else v for k,v in metric.items()}

import sys
reports={}
for run in sys.argv[1:]:
 q=base/run
 if not (q/'play.txt').exists():continue
 names=['warm','thief','soldier','stop','thief2','reverse','cleric','paladin','tactical']
 text=(q/'play.txt').read_text(encoding='utf8')
 samples={n:metric(q,n) for n in names if (q/(n+'.ddsave')).exists()}
 editor=(q/'editor.log').read_text(encoding='utf8',errors='ignore')
 diagnostics=['UnityEditor.Search.SearchDatabase initialization exception'] if 'Exception: Index was out of range.' in editor and 'UnityEditor.Search.SearchDatabase' in editor else []
 reports[run]=dict(diagnostics=diagnostics,probe=h(next(q.glob('*Probe.cs.txt'))),stage=h(base/'cold-stage.tsv'),play=h(q/'play.txt'),complete='END OF PROBE' in text and len(samples)==len(names),shots={f.name:h(f) for f in q.glob('*.jpg')},failed=[x for x in text.splitlines() if ' FAIL ' in x or ' ERROR ' in x],passCount=text.count('Z PASS '),samples=samples)
 if run==sys.argv[-1]:(q/'report.json').write_text(json.dumps(reports[run],indent=2)+'\n')
 cols=('firstBusyMs','firstSubmissionMs','firstPublishMs','firstCellChangeMs','firstRootTurnMs','firstTranslationMs','firstFootMotionMs','firstLocalFootMs','firstLiftMs','firstToLastMotionMs','totalStillMs','peakFrameMs')
 print(run,reports[run]['passCount'],reports[run]['complete'],reports[run]['failed'],reports[run]['diagnostics'])
 print(*cols)
 for n,row in samples.items():print(run,n,*[None if row[k]==None else round(row[k]) for k in cols])
if len(reports)==2:
 a,b=reports
 eq={n:(base/a/(n+'.ddsave')).read_bytes()==(base/b/(n+'.ddsave')).read_bytes() for n in names}
 eq['opening']=(base/a/'opening.ddsave').read_bytes()==(base/b/'opening.ddsave').read_bytes()
 print('save identity',eq)
 comparable={name:{k:reports[a]['samples'][name][k]==reports[b]['samples'][name][k] for k in ('start','requestedEnd','initialPath','nativeEnd','turnCells')}for name in names}
 out=dict(geometry=comparable,method='Isolated D3D11 Unity Editor Play Mode TEST_ONLY on a separate empty product per trial. Both runs have the same starting profile and formation. Both runs use the same Step driver, including post-timing corner pictures. L3 is the retained Build12 control. Both runs record paidRevision from the world. Request and position thresholds are unchanged. Payment uses the first new authoritative actor cell and the highest of the public and paid movement revisions. The first translation threshold for this check is .0001 world. Both arms accept committed staging payments and eligible completed tactical moves. No reaction should start translation early. Fresh seed 1, native startup, unmodified camera during timed routes. World and local foot motion, lift and root translation cross .01 world units relative to first observed sample, yaw exceeds .5 degrees. Local removes horizontal root shifts and yaw. Times from route request to each first observed event in Update, previous rendered frame. Publish is the first new presentation revision. Initial unsubmitted/settling frames are excluded from active timings. A still frame travels at most .0001 cells. Grid cell width 2.15. Stop test intentionally interrupted. Tactical halts for an authoritative reaction. A separate synthetic test overwrites the bearing during reversal. Foot transforms are pose proxies, not contact tests. Low-ankle travel is the summed smaller horizontal world displacement of ankles at most .01 above standing height in both frames during root displacement beyond .0002 world units. No-low ms tracks moving frames where neither qualifies, fast-low ms measures over 1 world unit/s. Corner windows are within half a cell. Rest overlaps sum the lesser per-frame ankle displacement after last travel, without a height filter. Machine load varies.',runs=reports,sameSaveBytes=eq)
 out['sameFormation']=(base/a/'formation.tsv').read_bytes()==(base/b/'formation.tsv').read_bytes()
 (base/('comparison-'+b+'.json')).write_text(json.dumps(out,indent=2)+'\n')
 assert out['sameFormation'] and all(eq.values()) and all(all(x.values())for x in comparable.values())
 for row in reports.values():
  assert row['complete'] and not row['failed'] and row['passCount']==30
  for k,trial in row['samples'].items():
   assert trial['payment']['noTranslationBeforeCommittedCell'] and trial['payment']['maximumPrecommitDrift']==0 and not trial['payment']['staleGaps'],(k,trial['payment'])
