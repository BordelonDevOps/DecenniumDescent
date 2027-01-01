"""Ankle height sensitivity, no-weight estimate and first-response summaries from identical Play Mode samples."""
import csv,sys,math,statistics,hashlib,json
from collections import defaultdict
from pathlib import Path
r=Path(__file__).resolve().parent
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
feet=('footL','footR')
first=('firstSubmissionMs','firstPublishMs','firstCommittedCellObservationMs','firstFootMotionMs','firstLocalFootMs','firstLiftMs','firstTranslationMs','firstCellChangeMs','firstToLastMotionMs')
lanes=('thief','soldier','thief2','reverse','cleric','paladin')
actors=('thief','soldier','cleric','paladin')
heights=(.01,.025,.05,.10,None)
motion=('x','z','dt','ms','yaw','frame','revision','footLx','footLy','footLz','footRx','footRy','footRz')
def tabs(p):
 with p.open()as f:yield from csv.DictReader(f,delimiter='\t')
def parse(s):return {k:float(s[k])for k in motion}
def loc(p,k=''):return p[k+'x'],p[k+'z']
def mean(x):return round(statistics.mean(x),6)if x else None
def pct(x,p=.95):return round(sorted(x)[math.ceil(len(x)*p)-1],5) if x else None
def report(moving):
 whole=sum(dt for _,dt,*_ in moving)
 root=sum(d for d,*_ in moving)
 out=dict(n=len(moving),movingMs=round(whole,4),rootTravel=round(root,6),windows={})
 for level in heights:
  samples=[]
  for d,dt,opts,corner,t,rev in moving:
   choices=[(v,k)for h,v,k in opts if level==None or h<=level]
   if choices:
    f,k=min(choices)
    samples.append((f,dt,d,corner,t,k,rev))
  ms=sum(x[1]for x in samples)
  slide=sum(x[0]for x in samples)
  out['windows'][str(level) if level!=None else 'unrestricted']=dict(
   n=len(samples),coveredPct=round(ms*100/whole,4)if whole else None,noLowMs=round(whole-ms,4),
   travel=round(slide,6),fastMs=round(sum(dt for f,dt,*_ in samples if f>dt*.001),4),
   perRoot=round(slide/root,5)if root else None,perCoveredSecond=round(1000*slide/ms,4)if ms else None,
   p95Speed=pct([1000*f/dt for f,dt,*_ in samples]),cornerTravel=round(sum(f for f,_,_,c,*_ in samples if c),6),
   peakStep=round(max([x[0]for x in samples]or[0]),6))
 # For a sensitivity check, follow the lower of the two end-to-end heights, tie-breaking by distance.
 out['lowerByHeightTravel']=round(sum(min(opts)[1]for _,_,opts,*_ in moving),6)
 out['ankleY95']=pct([min(opts)[0]for _,_,opts,*_ in moving])
 return out
def parts(rows,corners):
 init=rows[0];movers=[];post=[]
 for a,b in zip(rows,rows[1:]):
  d=math.dist(loc(a),loc(b));dt=b['dt']
  if dt<=0:continue
  pair=[(max(a[k+'y'],b[k+'y'])-init[k+'y'],math.dist(loc(a,k),loc(b,k)),k)for k in feet]
  c=any(math.dist(loc(b),corner)<1.075 for corner in corners)
  seg=(d,dt,pair,c,b['frame'],b['revision'])
  if d>.0002:movers.append(seg);post=[]
  else:post.append(seg)
 return movers,post
def summary(tag):
 q=r/tag;cases={};by=defaultdict(list)
 metadata=json.loads((q/('ordinary-report.json'if(q/'ordinary-report.json').is_file()else'report.json')).read_text())
 inputs=metadata.get('samples')or{lane:x['metrics']for lane,x in metadata['lanes'].items()}
 for lane,t in inputs.items():
  who='thief' if lane in('warm','thief','thief2','reverse','stop')else 'paladin' if lane=='tactical' else lane
  path=q/(lane+'.tsv')
  assert sha(path)==t['tsvSha256']
  points=[parse(s)for s in tabs(path)]
  corners=[((x-2)*2.15,(y-2)*2.15)for x,y in t['turnCells']]
  partsA,partsB=parts(points,corners);s=report(partsA)
  strict=s['windows']['0.01']
  assert abs(strict['travel']-t['ankles']['lowTravel'])<.00002,(lane,strict['travel'],t['ankles']['lowTravel'])
  if lane in lanes:
   by[who].extend(partsA);by['all'].extend(partsA)
  firstRows={**t,**t['payment']}
  cases[lane]=dict(actor=who,tsv=sha(path),timings={k:firstRows[k]for k in first},**s,
    afterTravelMs=round(sum(dt for _,dt,*_ in partsB),3),
    afterTravelAnkleTravel=round(sum(min(v for _,v,k in opts) for _,dt,opts,*_ in partsB),6))
 print(tag,[(key,round(v['windows']['0.05']['travel'],3),round(v['windows']['unrestricted']['travel'],3))for key,v in cases.items()])
 return dict(lanes=cases,roles={k:report(v)for k,v in by.items()}),by
def combat(tag):
 q=r/tag
 source=q/'frames.tsv';cases={};by=defaultdict(list)
 for row in tabs(source):
  who=row['id'].split('.')[-1]
  if who in actors:by[who].append(parse(row))
 pool=[]
 log=list(tabs(q/'moves.tsv'))
 for who,rows in by.items():
  moving,_=parts(rows,[]);pool.extend(moving);a=report(moving)
  segments=[w for w in log if w['actor']==who]
  a['nativeMoves']=len(segments)
  a['rootStartMs']=[float(w['requestFrameToRootMs'])if w['requestFrameToRootMs']else None for w in segments]
  a['poseStartMs']=[float(w['requestFrameToFootMs'])if w['requestFrameToFootMs']else None for w in segments]
  cases[who]=a
 cases['all']=report(pool)
 print(tag,[(k,round(v['rootTravel'],3),round(v['windows']['0.05']['travel'],3),round(v['windows']['unrestricted']['travel'],3))for k,v in cases.items()])
 return dict(tsv=sha(source),roles=cases)
if __name__=='__main__':
 keys=sys.argv[1:]
 stages={};allruns=defaultdict(lambda:defaultdict(list));fights={}
 for tag in keys:
  if tag.endswith('fight'):
   fights[tag]=combat(tag)
  else:
   stages[tag],source=summary(tag)
   for k,v in source.items():allruns[tag.removesuffix('ordinary').split('paired')[0]][k].extend(v)
 pooled={}
 for name,v in allruns.items():
  out=pooled[name]={}
  tags=[t for t in stages if t.removesuffix('ordinary').split('paired')[0]==name]
  for who,steps in v.items():
   x=out[who]=report(steps)
   cases=[s['timings'] for t in tags for k,s in stages[t]['lanes'].items()if k in lanes and (s['actor']==who or who=='all')]
   x['timings']={k:dict(n=len(cases),median=round(statistics.median(row[k]for row in cases),4),p95=pct([row[k]for row in cases]))for k in first}
  a=out['all']
  print(name,'pool','root',a['rootTravel'],[(k,round(v['travel'],3),round(v['noLowMs']),round(v['fastMs']))for k,v in a['windows'].items()])
 result=dict(notes=[
 'Per-frame horizontal world distances when root movement exceeds 0.0002. Height at each endpoint relative to initial standing ankle. Select the lesser travel of ankles that meet height at both endpoints. Fast exceeds 1 world unit/second. No-low is moving time without a qualifying ankle. Unrestricted includes air time and measures the slower ankle with no height test. Lower-by-height uses the ankle with lower maximum end height, breaking ties by travel. These are animation proxies, not collision or ground contact.',
 'Per-root divides covered ankle travel by all moving root travel. Per-covered-second divides by time with a qualifying ankle. Coverage must be compared alongside travel. Corner travel includes moving intervals ending within 1.075 units of a path turn. Post-travel values sum lesser ankle motion on stationary samples to the end of each trial. Warm, intentional interruption and tactical routes are reported separately and never included in ordinary totals.',
 'Each ordinary trial includes two matching Thief route traversals and a Thief reversal as well as one traversal each for Soldier, Cleric and Paladin. The 95th percentile is nearest rank. All sampled times in ms. Combat measurements include every moving party interval including smaller motions during turns or impacts. No corner classification in combat. Combat native starts are matched to observed request frames for actor cell changes. Null means no matching sample.',
 ],staging=stages,pooled=pooled,fights=fights)
 (r/('contact-'+keys[-1]+'.json')).write_text(json.dumps(result,indent=1)+'\n')
