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
 return {k:round(v,5) if type(v)==float else v for k,v in metric.items()}
reports={}
for run in ('base','c7'):
 q=base/run
 if not (q/'play.txt').exists():continue
 names=['warm','thief','soldier','stop','thief2','reverse','cleric','paladin','tactical']
 text=(q/'play.txt').read_text(encoding='utf8')
 samples={n:metric(q,n) for n in names if (q/(n+'.ddsave')).exists()}
 editor=(q/'editor.log').read_text(encoding='utf8',errors='ignore')
 diagnostics=['UnityEditor.Search.SearchDatabase initialization exception'] if 'Exception: Index was out of range.' in editor and 'UnityEditor.Search.SearchDatabase' in editor else []
 reports[run]=dict(diagnostics=diagnostics,probe=h(q/'RelayProbe.cs.txt'),stage=h(base/'cold-stage.tsv'),play=h(q/'play.txt'),complete='END OF PROBE' in text and (run=='base' or len(samples)==len(names)),shots={f.name:h(f) for f in q.glob('*.jpg')},failed=[x for x in text.splitlines() if ' FAIL ' in x or ' ERROR ' in x],samples=samples)
 if run!='base':(q/'report.json').write_text(json.dumps(reports[run],indent=2)+'\n')
 for n,row in samples.items():print(run,n,*[row.get(k) for k in ('nativeEnd','frames','firstToLastMotionMs','averageCellsPerSecond','totalStillMs','maxStillMs','peakFrameMs','maxFrameStepCells','endErrorWorld','ankleTransformsFound')])
if len(reports)==2:
 eq={n:(base/'base'/(n+'.ddsave')).read_bytes()==(base/'c7'/(n+'.ddsave')).read_bytes() for n in names if (base/'base'/(n+'.ddsave')).exists() and (base/'c7'/(n+'.ddsave')).exists()}
 print('same bytes',eq)
 out={'sourceBefore':'188b71fc7','sourceAfterManifestSha256':h(base/'c7Source/source.json'),'method':['Fresh isolated Unity batch Play Mode seed 1, 1600x900 off-screen rendering, first six retained native commands, real MoveToCell and Unity Input System Escape. No old saves loaded. No speed or gameplay override. Baseline uses an archived package. Candidate overlays the files in the frozen source manifest. All shared routes use the native ordinary approach commands. Candidate C1 completed. A separate C2 attempt timed out during warm-up under concurrent build load. The tested candidate uses new source, longer hard timeouts and fresh starts. The candidate adds an unpaired reverse from rest, unpaired Cleric and Paladin ordinary routes, a right-click cancellation with queued Auto, close inspection stills at minimum camera zoom and native tactical testing after a required response.','Each measurement samples actual root and both ankle transforms at the start of Update before new movement, observing the previous rendered pose. Exclude startup and final settle from first-to-last motion time. Still means <=0.0001 cell displacement between frames. Near still counts active frames below 0.25 cell per second. Root distance uses horizontal travel. The world corner error is the minimum distance of sampled root X,Z to the nominal turn cell, to the recorded TSV precision. Original movement destinations left unmet by cancellation or a pending response are not strict corner tests. Frame timing includes variation from workload and GPU.','Ankle displacement is the smaller horizontal displacement across both feet each moving frame, a motion proxy and not a stance/contact determination. Start and end errors are in world units. Stop test intentionally leaves its original destination unmet. The shared Escape test checks the one retained simulation step and route abandonment after at least 22 quiet command frames. The baseline stop intentionally ends during presentation catch-up, while C7 waits for the visible arrival and 800 ms more. A separate candidate-only replay allows 2.1 seconds of visual settling. Stills are from separate replays outside the timed routes. The C7 probe extends C6 to record at least 800 ms at the final position after each route and includes one final Thief still at no more than 0.185 cells remaining on the camera replay. The synthetic reversal test deliberately overwrites the presentation-only bearing during a pivot and does not manufacture an attack. Tactical travel was checked through the first blocking reaction, without resolving it.'], 'sameSaveBytes':eq,'runs':reports,'candidateOnly':'The visual camera for stills was intentionally centered on each character using in-game minimum zoom after shared performance testing. Stills are from separate fresh routes. Escape and queued-Auto right click stop after paid inputs. Reverse is commanded after 1.25s rest on the same actor and identical snapshot. Tactical movement may legitimately pause for reactions.'}
 (base/'comparison-c7.json').write_text(json.dumps(out,indent=2)+'\n')
