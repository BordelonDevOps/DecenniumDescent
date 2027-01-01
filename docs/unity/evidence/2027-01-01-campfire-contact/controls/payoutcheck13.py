import csv,sys,json,hashlib,statistics
from pathlib import Path
r=Path(__file__).resolve().parent
tag=sys.argv[1];p=r/(tag+'Payout')
text=(p/'play.txt').read_text()
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
out={}
for key in ('before','after'):
 q=p/(key+'.tsv')
 if not q.exists():continue
 with q.open()as f:rows=list(csv.DictReader(f,delimiter='\t'))
 old=[x for x in rows if x['rev']=='150']
 exposed=[x for x in old if x['issued']=='True'and x['unlock']=='False']
 stopped=[x for x in exposed if x['auto']=='False']
 d=out[key]=dict(rows=len(rows),heldFrames=len(exposed),heldStoppedFrames=len(stopped),
    oldPresentationTravel=max(float(z['travel'])for z in old),
    oldPresentationPaid=sum(1 for z in old if z['paid']=='151'),earlyCommits=max(int(z['commits'])for z in old),
    paidBeforePayload=sum(1 for z in old if z['paid']=='151'and z['issued']=='False'),
    finalRev=rows[-1]['rev'],finalTotal=float(rows[-1]['travel']),finalCommits=int(rows[-1]['commits']),trace=sha(q),save=sha(p/(key+'.ddsave')))
 print(key,d)
report=dict(completed='END OF PROBE'in text,passes=text.count(' PASS '),issues=[s for s in text.splitlines()if ' FAIL 'in s or ' ERROR 'in s],cases=out,
 notes=['This controlled diagnostic starts each variant at fresh seed 1. Replay uses the same legal option IDs and automatic enemy decisions through r150, without restoring a previous save. The real Auto Party switch submits the Cleric TacticalStep to (7,5). Before and after refer to stopping automation before or after the paid r151 payload can be taken. Both variants stop automation before choices are warmed and before the HUD receives revision 151. Only the moving root may consume the signal, which cannot undo or duplicate the native step. No benchmark times are taken from these held workers.'])
(r/('payout-'+tag+'.json')).write_text(json.dumps(report,indent=2)+'\n')
assert report['completed']and not report['issues']
assert out['before']['oldPresentationTravel']==0 and out['before']['oldPresentationPaid']==0
assert abs(out['after']['oldPresentationTravel']-2.15)<.001 and out['after']['oldPresentationPaid']>0
assert out['before']['save']==out['after']['save']
for z in out.values():assert z['heldStoppedFrames']>0 and z['earlyCommits']==0 and z['finalCommits']==1 and z['finalRev']=='151'and abs(z['finalTotal']-2.15)<.001
