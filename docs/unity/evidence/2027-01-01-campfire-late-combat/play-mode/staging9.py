from pathlib import Path
from statistics import median
import hashlib,math,csv,json,sys
r=Path(__file__).resolve().parent
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
def stats(values):
 a=sorted(float(x)for x in values if x!=None)
 if not a:return None
 return dict(n=len(a),median=round(median(a),4),p95=round(a[math.ceil(len(a)*.95)-1],4),max=round(a[-1],4),sum=round(sum(a),4))
def count(values):
 a=list(values)
 return dict(dt=stats(a),gt33=sum(x>33 for x in a),gt50=sum(x>50 for x in a),gt100=sum(x>100 for x in a),gt250=sum(x>250 for x in a))
staging=('thief','soldier','thief2','reverse','cleric','paladin')
names=('warm',*staging,'stop','tactical')
observations={}
keys=['firstBusyMs','firstSubmissionMs','firstPublishMs','firstCellChangeMs','firstFootMotionMs','firstLocalFootMs','firstLiftMs','firstTranslationMs','firstToLastMotionMs','totalStillMs','maxStillMs','peakFrameMs','p95FrameMs']
full={}
args=sys.argv[1:]
for n in args:
 p=r/n;v=json.loads((p/'report.json').read_text())
 assert v['complete']and v['passCount']==30 and not v['failed'] and v['probe']==sha(r/'s1/PaidProbe.cs.txt')and v['stage']==sha(r/'cold-stage.tsv')
 data=observations[n]=dict(probe=v['probe'],stage=v['stage'],play=v['play'],report=sha(p/'report.json'),photos=len(v['shots']),passCount=v['passCount'],matched={},routes={})
 combined=[];pubs=[];early=[];inmotion=[];byRole={};full[n]={}
 for name in names:
  m=v['samples'][name];f=p/(name+'.tsv')
  assert sha(f)==m['tsvSha256']
  data['matched'][name]=sha(r/'s1'/(name+'.ddsave'))==sha(p/(name+'.ddsave'))==m['sha256']
  assert data['matched'][name]
  rows=[{k:float(z)for k,z in rec.items()}for rec in csv.DictReader(f.read_text().splitlines(),delimiter='\t')]
  route=data['routes'][name]={k:m[k]for k in keys}
  route['payment']=m['payment']
  route['wholeRouteFrame']=count(x['dt']for x in rows[1:])
  pubList=[b['dt'] for a,b in zip(rows,rows[1:])if b['revision']!=a['revision']]
  route['publishFrame']=count(pubList)
  move=lambda x,y:math.hypot(y['x']-x['x'],y['z']-x['z'])>.000215
  active=[i for i in range(1,len(rows))if move(rows[i-1],rows[i])]
  during=[x['dt']for x in rows[active[0]:active[-1]+1]]
  first=[x['dt']for x in rows[1:active[0]+1]]
  route['duringMotion']=count(during)
  route['beforeMotion']=count(first)
  route['gaps']=[]
  prior=None
  for i in range(active[0],active[-1]+1):
   a,b=rows[i-1:i+1]
   if not move(a,b)and prior==None:prior=a
   elif move(a,b)and prior!=None:
    gap=a['ms']-prior['ms']
    if gap>32:route['gaps'].append(dict(fromMs=prior['ms'],untilMs=a['ms'],durationMs=round(gap,4),firstRevision=int(prior['revision']),lastRevision=int(a['revision']),busy=bool(prior['busy'])))
    prior=None
  if name not in staging:continue
  whole=[z['dt']for z in rows[1:]]
  combined+=whole;pubs+=pubList;early+=first;inmotion+=during
  full[n][name]=dict(whole=whole,pubs=pubList,early=first,inmotion=during)
 routeValues=lambda key:[data['routes'][name][key] for name in staging]
 data['ordinary']={k:stats(routeValues(k))for k in keys}
 data['ordinary'].update(wholeRouteFrames=count(combined),publishFrames=count(pubs),beforeMotion=count(early),duringMotion=count(inmotion),prepayFailures=[k for k in names if not v['samples'][k]['payment']['noTranslationBeforeCommittedCell']],maxPrecommitDrift=max(v['samples'][k]['payment']['maximumPrecommitDrift'] for k in names))
 print(n,'root/foot',data['ordinary']['firstTranslationMs']['median'],data['ordinary']['firstFootMotionMs']['median'],'still',data['ordinary']['totalStillMs']['sum'],'motion',data['ordinary']['duringMotion'])
groups={'Build08':args[:2]}
if len(args)>2:groups['Build09']=args[2:]
summ={}
for group,arms in groups.items():
 d=summ[group]=dict(arms=arms)
 for k in keys:d[k]=stats(observations[n]['routes'][name][k]for name in staging for n in arms)
 for k in ('whole','pubs','early','inmotion'):d[k]=count(z for n in arms for name in staging for z in full[n][name][k])
 d['byRoute']={name:{k:stats(observations[n]['routes'][name][k]for n in arms)for k in ('firstTranslationMs','firstFootMotionMs','firstCellChangeMs','firstToLastMotionMs','totalStillMs')}for name in names}
 print(group,'root',d['firstTranslationMs'],'foot',d['firstFootMotionMs'],'motion',d['inmotion'])
out=dict(method=['Isolated Unity Editor Play Mode. Seed 1, fresh game, unmodified standard simulation callbacks, identical paid movement driver. Same runtime controls as the ordinary tests. Timing begins at MoveToCell after route preview. Each sample records the preceding interval.','The six ordinary routes are Thief, Soldier, second Thief, reverse Thief, Cleric and Paladin. Cold warm-up, cancellation and tactical cases are separate. Whole includes settling frames. In-motion covers first-to-last movement above .0001 cell. Early is request to first observed movement. Pubs are intervals ending at a changed presented revision. Categories overlap.','First translation and ankle movement are .01 world from initial pose. Prepayment guard uses .0001 world. Times in ms. Median is midpoint for even samples, p95 nearest rank. Small route count makes the timing samples descriptive.'],groups=summ,runs=observations)
(r/('comparison-staging-'+args[-1]+'.json')).write_text(json.dumps(out,indent=2)+'\n')