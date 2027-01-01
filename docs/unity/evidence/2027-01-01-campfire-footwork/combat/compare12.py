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
 assert summary['terminalObserved'] and summary['strictReplay'] and summary['receiptReplay']
 if not summary['complete']:
  assert p.name=='k2fight'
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
data={'baseline':baseline,'test':trial,'sameOpeningAsPaidTrial':True,'notes':['Identical setup and content profile. All columns except frame number and elapsed time compared across 508 published combat commands.','The seed-1 fight uses a fresh session followed by one native BeginCampfireApproach at zero, shortest legal wait, Hide, equal movement vectors, Bloodleech, Overwatch at (9,6), Backstab on dwarf 03, Paladin declaration on dwarf 01. FullReplay and a fresh independent player receipt/StepEnemy run are byte comparisons within and across both builds.','Sampled in an isolated Editor, all timing data descriptive. Late group uses combat commands 307-486 per run.']}
fields=[k for k in x[0]if k not in ('frame','ms')]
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
data['sameFormation']=digest(a/'formation.tsv')==digest(b/'formation.tsv')
data['sameBytes']={name:(a/name).read_bytes()==(b/name).read_bytes()for name in ('opening.ddsave','terminal.ddsave','replay.ddsave')}
def command_hash(rows):
 serial=''.join('\t'.join(z[k]for k in fields)+'\n'for z in rows).encode('utf8')
 return hashlib.sha256(serial).hexdigest()
data['commandFields']=fields
data['commandDigests']={a.name:command_hash(x),b.name:command_hash(y)}
data['preparedStrikeTest']=all(v in (b/'play.txt').read_text()for v in ('PASS Seed 1 did not resolve a successful first-round','PASS Seed 1 r124 Thief attack matches prepared','PASS Seed 1 r124 D03 missed'))
data['rawTargetDifferences']=[dict(controlRevision=a['revision'],candidateRevision=b['revision'],kind=b['kind'],control=a['target'],candidate=b['target']) for a,b in zip(x,y) if a['target']!=b['target']]
data['notes'].append('The retained K2 baseline completed both replays but incorrectly required a hit. The new driver validates the known seed 1 miss, including a matching prepared Backstab weapon and target, exact RNG states and a Bloodleech attempt. No changes to the timed loop or gameplay. Command digests use the listed field order, TAB delimiters, LF endings and no header.')
(r/('comparison-'+b.name+'.json')).write_text(json.dumps(data,indent=2)+'\n')
assert len(y)==508 and data['sameCount'] and data['exactSelectedFieldsMatch'] and len(set(data['commandDigests'].values()))==1
assert data['sameFormation'] and all(data['sameBytes'].values()) and data['preparedStrikeTest'] and trial['driverCompleted']
