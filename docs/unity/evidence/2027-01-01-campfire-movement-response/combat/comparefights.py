"""Run after battle.py has summarized both separate, complete Play Mode probes."""
import csv,hashlib,json,math,sys
from pathlib import Path
from statistics import median
root=Path(__file__).resolve().parent
def h(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def table(path):
 with path.open(encoding='utf8')as f:return list(csv.DictReader(f,delimiter='\t'))
def stats(values):
 a=sorted(float(i)for i in values if i not in ('',None))
 return {'n':len(a),'median':round(median(a),4),'p95':round(a[math.ceil(len(a)*.95)-1],4),'max':round(a[-1],4)} if a else {'n':0}
def report(pair):
 out={}
 for r in pair:
  q=root/r
  v=json.loads((q/'summary.json').read_text());t=table(q/'timeline.tsv');tr=table(q/'transitions.tsv');m=table(q/'moves.tsv')
  assert len(t)==v['commands']==v['timingRecords']==v['observedDispatches']
  assert v['complete']and not v['issues']and v['terminalReplayEqual']
  assert [int(x['revision'])for x in t]==list(range(125,int(v['lastRevision'])+1))
  timed={k:{j:g[j]for j in ('totalMs','optionsMs','commandMs','uiMs')}for k,g in v['durationsMs'].items()if k in ('all','steps','matchedLate')}
  touches=[{k:row[k]for k in ('revision','actor','target','guard','protect','pending','guardArmStart','arm100ms','arm220ms','arm400ms','arm550ms')}for row in tr if 'contact'in row['events']]
  roles={k:{g:stats(x[g]for x in m if x['actor']==k)for g in ('footFromNotificationMs','rootFromNotificationMs','requestFrameToRootMs','requestFrameToFootMs')}for k in ('paladin','cleric','soldier','thief')}
  data={k:v[k]for k in ('commands','rounds','tests','lastRevision','elapsedToLastCommitMs','frames','framesMatchedLate','over50ms','over100ms','over250ms','transitions','actualMoves')}
  data.update(timing=timed,contacts=touches,movementTimingByRole=roles)
  out[r]=data
 a,b=(root/y for y in pair)
 canonical=lambda f:[{k:v for k,v in x.items()if k not in ('frame','ms')}for x in table(f/'commits.tsv')]
 pay=lambda f:[(x['revision'],x['actor'],x['command'],x['before'],x['after'])for x in table(f/'moves.tsv')]
 one=canonical(a);two=canonical(b)
 seq=dict(fightProbe=h(a/'FightProbe.cs.txt')==h(b/'FightProbe.cs.txt'),opening=(a/'opening.ddsave').read_bytes()==(b/'opening.ddsave').read_bytes(),terminal=(a/'terminal.ddsave').read_bytes()==(b/'terminal.ddsave').read_bytes(),replay=(a/'replay.ddsave').read_bytes()==(b/'replay.ddsave').read_bytes(),commands=one==two,changedCellSequence=pay(a)==pay(b))
 coarse=dict(same=seq,differentRevisions=[x['revision']for x,y in zip(one,two)if x!=y],terminalSha256={p.name:h(p/'terminal.ddsave')for p in (a,b)},notes=['TEST_ONLY seed 1, first 124 receipts produced by the same staging script in both runs. Auto Party via HUD and a manually selected admitted opening. No saves loaded to start either game. FullReplay reload and independent new playthrough from player receipts with fresh StepEnemy decisions.','Same commands means every observed revision, round, actor, kind, target, pending flag, RNG state, each party cell + HP and command ID agree. Time and frame fields excluded. The separate canonical byte comparison includes the full simulation history.','Movement starts are frames where the root or ankle crosses .01 world units following the commit notification. The request timestamp uses frame start. The active stride can carry through a new commit. See moves.tsv and summary.json for first endpoint versus retained-bend checks.','Contact entries are the displayed Paladin shield contacts. Vectors sample the left hand in a yaw-aligned frame, not collision tests. Pending windows include other characters.','Use matchedLate r431-610 as a lower-contention comparison. Controls included background staging and compiler preflight around r180-270, near r420 a short trace analysis and after r615 another preflight. Real-time figures are descriptive, single-run, editor hardware/load dependent.'],runs=out)
 dest=root/('comparison-'+pair[-1]+'.json')
 dest.write_text(json.dumps(coarse,indent=2)+'\n')
 print(seq)
 for r,d in out.items():
  print(r,d['elapsedToLastCommitMs'],d['frames'],d['timing']['all']['totalMs'],d['timing']['matchedLate']['totalMs'],d['transitions'],d['actualMoves']['missedIncludingInterpolatedSegments'])
 assert all(seq.values()),'Comparison differs, inspect command trace'
if __name__=='__main__':report(sys.argv[1:3])
