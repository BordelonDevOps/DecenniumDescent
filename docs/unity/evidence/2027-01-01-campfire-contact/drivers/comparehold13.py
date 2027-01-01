from pathlib import Path
import collections,csv,json,math,hashlib,re,sys
r=Path(__file__).resolve().parent
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def table(p):
 with p.open() as stream:return list(csv.DictReader(stream,delimiter='\t'))
def summarize(arm):
 p=r/arm
 text=(p/'play.txt').read_text()
 trace=table(p/'stale.tsv')
 first=next(i for i in trace if i['injections']=='1')
 assert first['paid']=='142'
 n=sum(1 for z in trace if z['revision']=='141'and z['paid']=='142')
 seq=table(p/'controls.tsv')
 spots=collections.Counter(a['visible']for a in seq if int(a['revision'])<79)
 steps=[a for a in seq if int(a['revision'])>=79]
 expected=['TacticalStep','RespondOpportunityAttack','RespondInterpose']*2
 errors=[s for s in text.splitlines() if ' FAIL 'in s or' ERROR 'in s]
 lengths=[float(z['distance'])for z in trace]
 bad=[s for s in text.splitlines()if 'Badge slot retention present='in s]
 retained=None if not bad else 'present=True'in bad[0] and 'PASS Same-state refresh reuses button and supported badge slots'in text
 report=dict(completed='END OF PROBE'in text,checks=text.count(' PASS '),issues=errors,firstInjectedFrame=first['frame'],injectedRevision=first['revision'],paid=first['paid'],framesBeforeHud=n,reusedDoseOnSameState=retained,initialTileReusedAfterEntireFormation=bool(bad)and"initialTileRetained=True"in bad[0],
   submitted=sorted({i['revision']for i in trace}),maximumInjections=max(int(i['injections'])for i in trace),rootDistanceWorld=lengths[-1],
   origin=tuple(float(trace[0][k])for k in ('x','z')),end=tuple(float(trace[-1][k])for k in ('x','z')),visibilityMaskSamples=spots,
   reactions=steps,reactionSequence=[a['kind']for a in steps]==expected,hashes={q.name:sha(q)for q in p.iterdir()if q.is_file()and q.suffix in ('.ddsave','.log','.txt','.tsv','.jpg')})
 assert report['maximumInjections']==1 and len(report['submitted'])==2
 print(arm,report['completed'],report['checks'],errors,report['rootDistanceWorld'],report['reusedDoseOnSameState'],report['reactionSequence'])
 return report
a,b=sys.argv[1:3];old=summarize(a);new=summarize(b)
eq={x:old['hashes'][x]==new['hashes'].get(x) for x in old['hashes'] if x.endswith('.ddsave') or x in ('controls.tsv','ControlProbe.cs.txt')}
notes=['Test-only pre-warm worker hold and one call to Synchronize on old r141 after taking the r142 paid movement. Stale target retention is tested by tracing the whole path to (7,8), not only the terminal point. Additional hooks are inactive outside this tactical step. No timing claims from either run.',
'The HUD checks use working session objects and their actual options. Dose labels and prepared markers come from ordinary Infiltration staging. A second, independently created initial session resets them without spending a resource. The quick bar changed its layout over the entire formation, so initial and prepared states may use different controls. Retained badge identity was verified on a repeated same-state refresh only when BadgeAt was present.',
'The Interpose fixture issues setup commands with the appropriate clock, party, and enemy authorities and holds every actor during the first round. It creates a new infiltration scenario and verifies its exact fresh bytes before binding the two answer branches. The scene actually dispatches the departure, StepEnemy and the two Interpose buttons. The fresh ordinary full fight uses an unmodified runtime and does not need these artificial holds or an Interpose opportunity.',
'Both control and candidate must traverse exactly one cell despite the deliberately injected stale synchronization.']
out=dict(old=a,new=b,notes=notes,controls={a:old,b:new},matched=eq)
(r/('control-'+b+'.json')).write_text(json.dumps(out,indent=2)+'\n')
assert new['completed'] and not new['issues'] and new['reactionSequence'] and all(eq.values())
assert abs(new['rootDistanceWorld']-2.15)<=.001 and abs(old['rootDistanceWorld']-2.15)<=.001 and old['completed'] and not old['issues'] and old['checks']==new['checks']==24