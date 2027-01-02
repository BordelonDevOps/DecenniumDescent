"""Reduce a fresh Windows player's developer log to safe numeric timing rows.
Only the supplied encounter log is read; the published comparison uses Build14's retained rows.
Use: python -B artifacts/pulse/measure.py Build15 [--seed 1] [--log PATH].
This makes no conclusion about manual actions, outcome, responsiveness or rules.
"""
import argparse,re,hashlib,json,statistics,math
from pathlib import Path
folder=Path(__file__).resolve().parent
prior=folder.parents[2]/'docs/unity/evidence/2027-01-02-campfire-vanish'
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def safe(s):
 assert re.fullmatch(r"[a-zA-Z0-9=. _-]+",s),s[:50]
 return dict(t.split('=') for t in s.split()[1:])
def metric(values):
 a=sorted(float(x) for x in values)
 assert a and all(math.isfinite(v) and v>=0 for v in a)
 return dict(medianMs=round(statistics.median(a),2),p95Ms=a[math.ceil(.95*len(a))-1],maxMs=max(a))
def stats(rows):
 return dict(count=len(rows),**{k:metric(r[k] for r in rows) for k in ['uiMs','totalMs','optionsMs','commandMs']}) if rows else None
def sides(rows):
 return {side:stats([r for r in rows if r['side']==side]) for side in sorted({r['side'] for r in rows})}
def revisions(rows):
 changes=[(int(x['from']),int(x['to'])) for x in rows]
 return changes[0][0],changes[-1][1],all(y==x+1 and (i==0 or changes[i-1][1]==x) for i,(x,y) in enumerate(changes))
def acknowledgements(rows,trace):
 dispatched={};rendered={};ambiguous=set()
 for line in trace:
  d=safe(line)
  if line.startswith('CampfireDispatch '):
   k=(int(d['frame']),int(d['revision']))
   if k in dispatched:ambiguous.add(k[0])
   dispatched[k]=float(d['ackQueuedMs'])
  elif line.startswith('CampfireRendered '):
   frame=int(d['request'])
   if frame in rendered:ambiguous.add(frame)
   rendered[frame]=float(d['ms'])
 summary={}
 for side in sorted({r['side'] for r in rows}):
  found=[];sameside=[r for r in rows if r['side']==side]
  for r in sameside:
   frame=int(r['frame'])-int(r['workerFrames'])
   key=(frame,int(r['from']))
   if key in dispatched and frame in rendered and frame not in ambiguous:
    found.append((dispatched[key],rendered[frame]))
  summary[side]=dict(matched=len(found),unpaired=len(sameside)-len(found),
       queued=metric(x for x,_ in found) if found else None,endOfFrame=metric(x for _,x in found) if found else None)
 return dict(dispatches=len(dispatched),rendered=len(rendered),ambiguousFrames=sorted(ambiguous),sides=summary)
def input_events(trace):
 events={};ack={};dups=set();downs=0;receipts=0
 for line in trace:
  if line.startswith('CampfireInput '):
   d=safe(line);frame=int(d['frame']);downs+=1
   if frame in events:dups.add(frame)
   assert d['overHud'] in ('0','1') and d['busy'] in ('0','1')
   events[frame]=(d['overHud']=='1',d['busy']=='1')
  elif line.startswith('CampfireAck '):
   d=safe(line);frame=int(d['frame']);receipts+=1
   if frame in ack:dups.add(frame)
   ack[frame]=float(d['ms'])
 if not downs and not receipts:return None
 paired=(set(events)&set(ack))-dups
 def group(hud,busy):
  matching=[f for f in events if (hud is None or hud==events[f][0]) and (busy is None or busy==events[f][1])]
  durations=[ack[f] for f in matching if f in paired]
  return dict(uniqueInputFrames=len(matching),matched=len(durations),endOfFrame=metric(durations) if durations else None)
 return dict(scope='Mouse down observed in Unity world handler to end of frame only. Over HUD and busy are sampled labels, not outcomes. Does not measure physical input, command acceptance, motion onset, visible display or ignored clicks.',
  inputs=downs,acks=receipts,ambiguousFrames=sorted(dups),missingAck=len(set(events)-set(ack)),unmatchedAck=len(set(ack)-set(events)),
  all=group(None,None),overHud=group(True,None),world=group(False,None),busy=group(None,True),idle=group(None,False),
  cross=[dict(overHud=h,busy=b,**group(h,b)) for h in [True,False] for b in [True,False]])
def summary(markers,records,trace,meta,exceptions):
 rows=[safe(r) for r in records]
 first,last,contiguous=revisions(rows)
 return dict(launch=markers[0],exeSha256=meta['exeSha256'],gameAssemblies=meta['allGameAssemblies'],
   start=first,end=last,contiguous=contiguous,exceptions=exceptions,
   units='Milliseconds. Commits exclude player decision time. Queued and endOfFrame measure internal command dispatch start to task scheduling and Unity end of frame only. They do not measure input-to-photon latency. Synchronous commits can lack dispatch records.',
   sides=sides(rows),dispatch=acknowledgements(rows,trace),mouseDown=input_events(trace))
def previous_trace():
 local=folder.parent/'veil/Build14/manual.log'
 lines=local.read_text(encoding='utf-8',errors='replace').splitlines()
 assert [s for s in lines if s.startswith(('CampfireInfiltration ','CampfireCommit '))]==(prior/'manual-commits.txt').read_text().splitlines()
 trace=[s for s in lines if s.startswith(('CampfireDispatch ','CampfireRendered '))]
 assert all(re.fullmatch(r'Campfire(?:Dispatch frame=\d+ revision=\d+ ackQueuedMs=[0-9.]+|Rendered request=\d+ frame=\d+ ms=[0-9.]+)',s) for s in trace)
 return trace
def baseline(trace=None):
 f=prior/'manual-summary.json';r=prior/'manual-commits.txt'
 assert digest(f)=='9dd2b2a7390df8ee49e38448a6f2530747a3fa1515d099c2b04c293e5d12ea8e'
 assert digest(r)=='5b54433fc76bc123389b570d78731806136b23e8e2733eaec696fa5bd8ef78c0'
 d=read(f)
 rows=[safe(s) for s in r.read_text().splitlines() if s.startswith('CampfireCommit ')]
 assert d['sides']==sides(rows) and revisions(rows)==(d['start'],d['end'],True)
 if trace is None:trace=previous_trace()
 traceDigest=hashlib.sha256(('\n'.join(trace)+'\n').encode()).hexdigest()
 assert traceDigest=='05ed61d031430bdc109e953846c4287d826fd5e8d2dfa4bc1be817dd53bd630e'
 return dict(dispatch=acknowledgements(rows,trace),dispatchSha256=traceDigest,parent='8712317b0e96783d1ca1504510674bf2ee4684f0',summarySha256=digest(f),commitsSha256=digest(r),sides=d['sides'],
             note='Dispatch timings were recovered from the local Build14 log whose launch and every commit row match the published manual log extract. Separate Windows manual encounters. Decisions, revision counts and machine load can differ. Descriptive only.')
def generate(build,log,seed):
 lines=log.read_text(encoding='utf-8',errors='replace').splitlines()
 markers=[s for s in lines if s.startswith('CampfireInfiltration ')]
 assert markers==[f'CampfireInfiltration seed={seed} revision=1 time=0 doses=3 actor=camp.party.thief phase=Approach'],markers
 assert not any(s.startswith('CampfireLoad ') for s in lines),'Unexpected load'
 records=[s for s in lines if s.startswith('CampfireCommit ')]
 assert records
 trace=[s for s in lines if s.startswith(('CampfireDispatch ','CampfireRendered ','CampfireInput ','CampfireAck '))]
 for line in trace:safe(line)
 errors=[s for s in lines if re.match(r'^(?:\w*Exception:|Error:|Assertion failed)',s)]
 meta=read(build/'windows.json')
 assert digest(build/'player/CampfireAmbush.exe')==meta['exeSha256']
 assert {p.name:digest(p) for p in (build/'player/CampfireAmbush_Data/Managed').glob('Decennium*.dll')}==meta['allGameAssemblies']
 data=summary(markers,records,trace,meta,len(errors));data['build14']=baseline()
 print(json.dumps(data,indent=2))
 for name,txt in [('manual-summary.json',json.dumps(data,indent=2)+'\n'),('manual-acknowledgements-build14.txt','\n'.join(previous_trace())+'\n'),('manual-commits.txt','\n'.join(markers+records)+'\n'),('manual-acknowledgements.txt','\n'.join(trace)+'\n')]:
  p=build/name
  b=txt.encode('utf-8')
  if p.is_file():assert p.read_bytes()==b,('Existing retained trace differs. Preserve the original run.',name)
  else:p.write_bytes(b)
if __name__=='__main__':
 parser=argparse.ArgumentParser()
 parser.add_argument('run');parser.add_argument('--log',type=Path);parser.add_argument('--seed',type=int,default=1)
 args=parser.parse_args()
 assert re.fullmatch(r'[a-zA-Z0-9_-]+',args.run)
 build=folder/args.run
 generate(build,args.log or build/'manual.log',args.seed)

