from pathlib import Path
from statistics import median
import math,json,sys,hashlib,csv
r=Path(__file__).parent
def table(f):
 with f.open(encoding='utf8')as q:return list(csv.DictReader(q,delimiter='\t'))
def digest(f):return hashlib.sha256(f.read_bytes()).hexdigest()
def pct(series):
 a=sorted(float(x)for x in series)
 return dict(n=len(a),median=round(median(a),4),p95=a[math.ceil(len(a)*.95)-1],peak=a[-1])if a else {}
def observe(p):
 summary=json.loads((p/'summary.json').read_text())
 assert summary['terminalReplayEqual']
 if not summary['complete']:
  assert summary['terminalObserved'] and summary['strictReplay'] and summary['receiptReplay']
  assert len(summary['issues'])==2 and 'FAIL Opening Backstab with Bloodleech attempt'in summary['issues'][0] and 'One or more probe assertions failed: 1'in summary['issues'][1]
 else:assert not summary['issues']
 c=table(p/'commits.tsv');ts=table(p/'timeline.tsv')
 assert len(ts)==len(c)==summary['observedDispatches']==summary['timingRecords']
 first,last=int(c[0]['revision']),int(c[-1]['revision'])
 assert [int(z['revision'])for z in c]==list(range(first,last+1))
 assert digest(p/'terminal.ddsave')==digest(p/'replay.ddsave')
 interval={int(f['frame']):f for f in table(p/'intervals.tsv')}
 rows={}
 for grp,a in (('all',ts),('late',ts[306:486]),('enemy',[z for z in ts if z['actor'].startswith('camp.deep-dwarf')]),('party',[z for z in ts if z['actor'].startswith('camp.party')])):
  ticks=[float(interval[int(z['frame'])+1]['dt'])for z in a]
  rows[grp]=dict(published={**pct(ticks),'over50':sum(t>50 for t in ticks),'over100':sum(t>100 for t in ticks)},**{k:pct(x[k]for x in a)for k in ['commandMs','optionsMs','uiMs','totalMs']})
 report=dict(driverCompleted=summary['complete'],issues=summary['issues'],r0=first-1,last=last,summary=digest(p/'summary.json'),commands=digest(p/'commits.tsv'),terminal=digest(p/'terminal.ddsave'),replay=digest(p/'replay.ddsave'),opening=digest(p/'opening.ddsave'),time=summary['elapsedToLastCommitMs'],frames=summary['frames'],transitionCounts=summary['transitions'],partyMovement=summary['actualMoves'],roles=rows)
 print(p.name,first,last,report['frames'],report['roles']['all'])
 return c,report
a,b=(r/key for key in sys.argv[1:3])
x,baseline=observe(a); y,trial=observe(b)
opening=table(b/'formation.tsv'); start=int(y[0]['revision'])-1
assert len(opening)==start and opening[0]['kind']=='BeginCampfireApproach'
assert not any(c['kind']=='BeginPoisonPreparation' for c in opening)
assert (r/(b.name.removesuffix('fight'))/'opening.ddsave').read_bytes()==(b/'opening.ddsave').read_bytes()
data={'baseline':baseline,'test':trial,'sameOpeningAsPaidTrial':True,'notes':['Different content profiles and setup receipts. Compares chronological combat rows, exact fields except for elapsed time, frame, revision and command ID. Changed values are retained.','The seed-1 fight uses a fresh session followed by one native BeginCampfireApproach at zero, shortest legal wait, Hide, equal movement vectors, Bloodleech, Overwatch at (9,6), Backstab on dwarf 03, Paladin declaration on dwarf 01. FullReplay and a fresh independent player receipt/StepEnemy run are byte comparisons within the K2 runtime.','Sampled in an isolated Editor, all timing data descriptive. Late group uses combat commands 307-486 per run.']}
fields=[k for k in x[0]if k not in ('frame','ms','revision','id')]
data['sameCount']=len(x)==len(y)
diff={}
match={}
for k in fields:
 changes=[dict(index=i+1,old=x[i][k],new=y[i][k])for i in range(min(len(x),len(y)))if x[i][k]!=y[i][k]]
 match[k]=len(changes)==0 and len(x)==len(y)
 if changes:diff[k]={'count':len(changes),'first':changes[:4]}
data['equal']=match;data['differences']=diff
print('Matches',match,'differences',diff)
data['exactSelectedFieldsMatch']=all(match.values())
data['sameChronologicalCombatOutcomesExcludingTargetAndIds']=len(x)==len(y) and all(v for k,v in match.items()if k!='target')
data['rawTargetDifferences']=[dict(controlRevision=a['revision'],candidateRevision=b['revision'],kind=b['kind'],control=a['target'],candidate=b['target']) for a,b in zip(x,y) if a['target']!=b['target']]
data['notes'].append('The full driver expected a hit in addition to a committed Backstab attempt. Seed 1 missed. The failed assertion and nonzero exit are retained. This diagnostic records separately verified complete fight, strict replay and independent replay bytes. The pointer trial adds scoped attack checks without altering the full driver.')
(r/('comparison-'+b.name+'.json')).write_text(json.dumps(data,indent=2)+'\n')
