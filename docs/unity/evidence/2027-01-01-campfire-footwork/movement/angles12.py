import json,statistics,hashlib,sys,csv,math
from pathlib import Path
r=Path(__file__).parent
ordinary=['thief','soldier','thief2','reverse','cleric','paladin']
def rows(f):
 with f.open()as stream:
  return [{k:float(z)for k,z in x.items()} for x in csv.DictReader(stream,delimiter='\t')]
def pct(data):
 a=sorted(data)
 return dict(n=len(a),median=round(statistics.median(a),4),p95=a[math.ceil(len(a)*.95)-1],max=a[-1])if a else {}
def compute(name):
 d=json.loads((r/name/'report.json').read_text())
 assert d['complete'] and not d['failed']
 vals=d['samples']
 totals={}
 for k in ('firstSubmissionMs','firstFootMotionMs','firstLiftMs','firstTranslationMs','firstCellChangeMs','peakFrameMs','firstToLastMotionMs','restOverlaps','maxStillMs','totalStillMs','restObservationMs'):
  totals[k]=pct([vals[t][k] for t in ordinary])
 for k in ('fastLowMs','lowTravel','lowMax','noLowMs'):
  items=[vals[t]['ankles'][k]for t in ordinary]
  totals[k]=dict(**pct(items),sum=round(sum(items),5))
  totals['turns_'+k]=pct([a[k]for t in ordinary for a in vals[t]['anklesAtTurns']])
 for k in ('firstCommittedCellObservationMs','firstTranslationAt0001Ms','posePriorToHudMs'):
  totals[k]=pct([vals[t]['payment'][k]for t in ordinary])
 byRoute={}
 for t,m in vals.items():
  ts=rows(r/name/(t+'.tsv'));f=ts[0];pts=[(p['x'],p['z'])for p in ts]
  q=byRoute[t]={k:m.get(k)for k in ('initialPath','nativeEnd','firstTranslationMs','firstFootMotionMs','firstLiftMs','totalStillMs','maxFrameYawDegrees','rotationBeforeTravelDeg','travelStartErrorDegrees','maxOffAxisDriftCells','nearestCornerErrorsWorld','payment','ankles','anklesAtTurns','restObservationMs','restOverlaps','restYawDegrees','peakFrameMs')}
  if t=='reverse':
   fwd=[(p['ms'],abs(((p['yaw']-180)+180)%360-180),math.dist(x,pts[0])/2.15)for x,p in zip(pts,ts)]
   q['reverseFacing']={str(angle):dict(ms=ms,error=err,cells=round(delta,6)) for angle in (120,90,45,10,1) for ms,err,delta in [next((a for a in fwd if a[1]<=angle),(-1,360,0))]}
  q['motionPeak']={'beforeFirstShift':max(p['dt'] for p in ts if p['ms']<=m['firstTranslationMs']),'afterShift':max(p['dt']for p in ts if p['ms']>m['firstTranslationMs'])}
 print(name,'median',[(k,round(v['median'],3))for k,v in totals.items()if v],'reverse',byRoute['reverse']['reverseFacing']['90'])
 print('Route       fast-low, low-displacement, neither-low, peak, still, low at turns, rest overlap')
 for k in ordinary:
  a=vals[k]['ankles'];print(k,a['fastLowMs'],a['lowTravel'],a['noLowMs'],round(vals[k]['peakFrameMs'],2),round(vals[k]['totalStillMs'],2),round(sum(x['lowTravel'] for x in vals[k]['anklesAtTurns']),5),vals[k]['restOverlaps'])
 return dict(ordinary=totals,byRoute=byRoute)
out={k:compute(k)for k in sys.argv[1:]}
details=dict(notes=['Both runs start fresh on the same infiltration profile and seed 1. Six ordinary routes and separate warm-up, interrupt and tactical cases. K2 is the retained Build11 control. These are descriptive single runs.','Low-ankle samples use the smaller displacement where a foot transform remains within 0.01 world units of initial height across two frames. These pose proxies cannot demonstrate exact surface contact or aesthetic quality. Reverse-facing samples report the first frame within the given angle to travel and the distance traveled from the stationary start at that moment.'],runs=out)
(r/('movement-'+sys.argv[-1]+'.json')).write_text(json.dumps(details,indent=2)+'\n')
