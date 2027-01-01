"""Read-only distances from retained route samples. Does not rewrite any run."""
import math,csv,hashlib,sys,json
from pathlib import Path
r=Path(__file__).resolve().parent
unit=2.15
def row(f):
 tabs=list(csv.DictReader(f.read_text().splitlines(),delimiter='\t'))
 actual=[];points=[]
 for t in tabs:
  cells=(int(t['actorX']),int(t['actorY']))
  if not actual or actual[-1][0]!=cells:actual.append((cells,int(t['revision'])))
  points.append((float(t['x']),float(t['z'])))
 def loc(c):return tuple((q-2)*unit for q in c)
 def length(p):return sum(math.dist(a,b)for a,b in zip(p,p[1:]))
 # The original TSV contains occupied integer cells, even under fractional paid clocks.
 # Use native fractional positions only from replay of the same route bytes.
 coords=list(actual)
 if f.stem in ('soldier','cleric','paladin'):
  assert (f.with_suffix('.ddsave')).read_bytes()==(r/'k2'/f.with_suffix('.ddsave').name).read_bytes()
  for line in (r/'fractions12.tsv').read_text(encoding='utf-8-sig').splitlines():
   lane,rev,x,xd,y,yd=line.split('\t')
   if lane==f.stem:coords.append(((int(x)/int(xd),int(y)/int(yd)),int(rev)))
  coords.sort(key=lambda a:a[1])
 paid=[loc(c)for c,v in actual]
 exposed=length(points);expected=length(paid)
 corners=[]
 for a,b,c in zip(paid,paid[1:],paid[2:]):
  if abs(math.dist(a,b)+math.dist(b,c)-math.dist(a,c))>.000001:corners.append(b)
 err=[min(math.dist(x,c)for x in points)for c in corners]
 start=math.dist(points[0],paid[0]);end=math.dist(points[-1],paid[-1])
 premature=[];advance=0;unpaid=0
 for i,(p,t)in enumerate(zip(points,tabs)):
  if i:advance+=math.dist(p,points[i-1])
  revision=max(int(t['revision']),int(t['paidRevision']))
  allowance=length([loc(c)for c,v in coords if v<=revision])
  if advance-allowance>.001:premature.append(i)
  unpaid=max(unpaid,advance-allowance)
 matches=abs(exposed-expected)<=.001 and not premature and max(err+[start,end])<=.001
 rates=[]
 def foot(i,k):return(float(tabs[i][k+'x']),float(tabs[i][k+'z']))
 def height(i,k):return float(tabs[i][k+'y'])-float(tabs[0][k+'y'])
 for i,(a,b)in enumerate(zip(points,points[1:]),1):
  if math.dist(a,b)<=.0002:continue
  dt=float(tabs[i]['dt'])
  rates.append((dt,[(k,max(height(i,k),height(i-1,k)),math.dist(foot(i,k),foot(i-1,k)))for k in ('footL','footR')],i))
 levels={}
 for threshold in (.005,.01,.02,.025,.04,.05,.1):
  vals=[(dt,min([(d,k)for k,h,d in measurements if h<=threshold]or[(None,None)]),i) for dt,measurements,i in rates]
  low=[(dt,d,k,i)for dt,(d,k),i in vals if d!=None]
  levels[str(threshold)]=dict(lowTotalWorld=round(sum(d for dt,d,k,i in low),6),noLowMs=round(sum(dt for dt,(d,k),i in vals if d==None),4),
   fastLowMs=round(sum(dt for dt,d,k,i in low if dt>0 and d/dt>.001),4),maxWorld=round(max((d for dt,d,k,i in low),default=0),6),
   largest=[dict(frame=i,dtMs=dt,world=round(d,6),foot=k,position=points[i],yaw=float(tabs[i]['yaw']))for dt,d,k,i in sorted(low,key=lambda x:-x[1])[:3]])
 return dict(sha256=hashlib.sha256(f.read_bytes()).hexdigest(),passed=matches,paidCells=actual,resolvedPoints=coords,
  authoritativeCells=round(expected/unit,6),renderedCells=round(exposed/unit,6),startWorld=start,endWorld=end,cornerErrorsWorld=err,
  excessWorld=round(exposed-expected,6),framesOverPaid=len(premature),firstOffendingFrames=premature[:8],maxExcessOverPaid=round(unpaid,6),heightSensitivity=levels)
outputs={}
if __name__!="__main__":sys.argv=[sys.argv[0]]
for name in sys.argv[1:]:
 report=json.loads((r/name/'report.json').read_text())
 lanes=outputs[name]={n:row(r/name/(n+'.tsv'))for n in report['samples']}
 for key,q in lanes.items():assert abs(q['heightSensitivity']['0.01']['lowTotalWorld']-report['samples'][key]['ankles']['lowTravel'])<.00002
 print(name,'distance or payment failures',[(k,d['excessWorld'],d['maxExcessOverPaid'])for k,d in lanes.items()if not d['passed']])
 for threshold in ('0.005','0.01','0.02','0.025','0.04','0.05','0.1'):
  sums=[a['heightSensitivity'][threshold] for k,a in lanes.items()if k not in ('warm','tactical','stop')]
  print(name,threshold,[(v,round(sum(x[v]for x in sums),4))for v in ('lowTotalWorld','noLowMs','fastLowMs')])
result=dict(notes=['Distances use every sampled root segment, including turn and standstill frames. Each run starts fresh. The expected path is the published actor cell sequence. Each frame receives the distance allowance of every paid point at or below its HUD or paid ordinal. Error budget 0.001 world. Checked start, finish, paid corners, total travel and any early excess distance. For additional clock advances within a single traversal, fractions12.tsv contains exact world coordinates from replay of retained K2 save bytes through WorldPositionResolver. These coordinates only apply to byte-identical route saves. Stop and tactical lengths use committed cells only.','Per-frame ankle thresholds are relative to initial height in world units. Among ankles no higher than threshold in both frames, use the smaller horizontal displacement. Fast is over one world unit per second when the root moves over 0.0002. No-low periods matter because ankle height alone cannot establish contact.'],runs=outputs)
if __name__=='__main__':(r/('paths-'+sys.argv[-1]+'.json')).write_text(json.dumps(result,indent=2)+'\n')
if __name__=='__main__'and any(not d['passed']for d in outputs[sys.argv[-1]].values()):raise SystemExit(2)
