"""Resolve Unity's existing -campfireTiming logs against the ordinary route receipts."""
import csv,math,re,json,sys,hashlib,statistics
from pathlib import Path
r=Path(__file__).resolve().parent
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
def summarize(label):
 q=r/(label+'Measure')
 text=(q/'play.txt').read_text()
 log=(q/'editor.log').read_text(errors='replace')
 assert 'END OF PROBE'in text and ' FAIL 'not in text and ' ERROR 'not in text
 baseline=r/'l3ordinary'
 assert sha(q/'OrdinaryProbe.cs.txt')==sha(baseline/'OrdinaryProbe.cs.txt')
 ordered=[]
 sequence=re.findall(r'^\S+ (\w+) receipts (.+)$',text,re.M)
 assert [k for k,z in sequence]==['warm','thief','soldier','stop','thief2','reverse','cleric','paladin']
 for key,line in sequence:
  assert sha(q/(key+'.ddsave'))==sha(baseline/(key+'.ddsave'))
  for pos,(revision,kind,x,y) in enumerate(re.findall(r'(\d+):(\w+)@(\d+),(\d+)',line)):
   ordered.append((key,pos,int(revision),kind,x,y))
 records=[dict(re.findall(r'(\w+)=([\w.]+)',v))for v in log.splitlines()if v.startswith('CampfireCommit side=')]
 requests=[dict(re.findall(r'(\w+)=([\w.]+)',v))for v in log.splitlines()if v.startswith('CampfireDispatch frame=')]
 assert len(records)==len(requests)==len(ordered),(len(records),len(requests),len(ordered))
 rows=[]
 for (lane,pos,rev,kind,x,y),receipt,request in zip(ordered,records,requests):
  assert int(receipt['to'])==int(receipt['from'])+1==rev==int(request['revision'])+1
  assert int(receipt['frame'])-int(request['frame'])==int(receipt['workerFrames'])
  assert pos>1 or kind==['BeginWorldStep','AdvanceClock'][pos]
  vals={k:float(v)for k,v in receipt.items()if k.endswith('Ms')}
  vals['hostResidualMs']=round(vals['hostWaitMs']-vals['commandMs']-vals['optionsMs'],2)
  rows.append(dict(lane=lane,stepIndex=pos,kind=kind,revision=rev,x=x,y=y,requestFrame=int(request['frame']),publicationFrame=int(receipt['frame']),workerFrames=int(receipt['workerFrames']),ackQueuedMs=float(request['ackQueuedMs']),**vals))
 out=q/'components.tsv'
 with out.open('w',newline='')as f:
  w=csv.DictWriter(f,list(rows[0]),delimiter='\t',lineterminator='\n');w.writeheader();w.writerows(rows)
 def stats(items):
  def stat(numbers):
   vals=sorted(numbers)
   return dict(total=round(sum(vals),3),mean=round(statistics.mean(vals),3),median=round(statistics.median(vals),3),p95=vals[math.ceil(len(vals)*.95)-1])
  return dict(n=len(items),**{key:stat([z[key]for z in items])for key in rows[0]if key.endswith('Ms')or key=='workerFrames'})
 groups={}
 for name,firstOnly in [('firstPair',True),('all',False)]:
  data=[v for v in rows if v['lane']not in ('warm','stop')and (not firstOnly or v['stepIndex']<2)]
  groups[name]={k:stats([z for z in data if z['kind']==k])for k in ('BeginWorldStep','AdvanceClock')}
  groups[name]['combined']=stats(data)
  print(label,name,'(command, options, UI, residual, total)')
  for k,s in groups[name].items():
   print(k,s['n'],'median',[s[f]['median']for f in ('commandMs','optionsMs','uiMs','hostResidualMs','totalMs')],'sum',[s[f]['total']for f in ('commandMs','optionsMs','uiMs','hostResidualMs','totalMs')])
 gaps=[dict(lane=a['lane'],frames=b['requestFrame']-a['publicationFrame'])for a,b in zip(rows,rows[1:])if a['stepIndex']==0]
 assert len(gaps)==8 and all(entry['frames']>=0 for entry in gaps)
 print('First BeginWorldStep publication to next clock dispatch, frames',gaps)
 return dict(firstToClock=gaps,hashes={p.name:sha(p)for p in q.iterdir()if p.is_file()},groups=groups,first=[z for z in rows if z['lane']not in ('warm','stop') and z['stepIndex']<2])
trials={label:summarize(label)for label in sys.argv[1:]}
report=dict(notes=['Diagnostic only with -campfireTiming. Unity Play Mode ordinary probe, unchanged product sources. The L3 diagnostic overlapped a scheduled native CPU job from 16:15 local on 2027-01-01. No isolated performance or comparative timing claims from these trials. Use the original clean trials to compare builds.','Every dispatch and publication is paired in order with the actual receipt and stage coordinate. Cold warm-up and intentional Escape are in the TSV but excluded from group summaries. Options includes state copies and preparation of projected choices. Host wait includes command and options work. Residual subtracts these two from host wait, subject to 0.1 ms logging precision. Ack may overlap worker time. Total includes host wait plus capture and UI.'],runs=trials)
(r/('measure-'+sys.argv[-1]+'.json')).write_text(json.dumps(report,indent=2)+'\n')
