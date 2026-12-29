from pathlib import Path
import csv,math,json,sys,statistics,hashlib
base=Path(__file__).parent
def inspect(run):
 d=base/'FreshCombat'/run/'d1-3'
 read=lambda path:[{k:float(v) for k,v in row.items()} for row in csv.DictReader((d/path).read_text().splitlines(),delimiter='\t')]
 rows=read('foot.tsv')
 assert len(rows)>20
 cols=['rootX','rootZ']
 def pt(row,k):return (row[k+'X'],row[k+'Z'])
 def step(a,b):return math.dist(pt(a,'root'),pt(b,'root'))
 def phase(r,k):return (r['cycle']+(.5 if k=='right' else 0))%1
 def pct(v,q):return sorted(v)[math.ceil(len(v)*q)-1] if v else None
 groups={'all':[],'turn':[],'straight':[],'cruise':[],'transition':[]}
 spans=[];moving=0
 for a,b in zip(rows,rows[1:]):
    assert b['frame']==a['frame']+1
    moving+=step(a,b)
 for k in ('left','right'):
    span=[];early=None
    for a,b in zip(rows,rows[1:]):
        p,q=phase(a,k),phase(b,k)
        # Only compare the same support interval on the same foot. No bridging swings.
        if p>a['contact'] or q>b['contact'] or q<p or max(a['stride'],b['stride'])==0:
            if span:spans.append(span)
            span=[]
            continue
        root=step(a,b)
        drift=math.dist(pt(a,k),pt(b,k))
        delta=abs((b['yaw']-a['yaw']+180)%360-180)
        span.append((root,drift))
        for category in ['all','turn' if delta>=1 else 'straight','cruise' if min(a['stride'],b['stride'])>=.8 else 'transition']:
            groups[category].append((root,drift))
    if span:spans.append(span)
 def measure(g):
    root=sum(i[0] for i in g);drift=sum(i[1] for i in g)
    return dict(intervals=len(g),totalRootWorld=root,totalDriftWorld=drift,driftPerRootDistance=drift/root if root else None,maxIntervalWorld=max((i[1] for i in g),default=None))
 durations=[sum(b for a,b in s) for s in spans]
 diagnostics=dict(run=run,frames=len(rows),supportWindows=len(spans),medianWindowDriftWorld=statistics.median(durations),p95WindowDriftWorld=pct(durations,.95),windowMaxWorld=max(durations),rootTravelWorld=moving,groups={k:measure(v) for k,v in groups.items()},footSHA256=hashlib.sha256((d/'foot.tsv').read_bytes()).hexdigest())
 print(json.dumps(diagnostics,indent=2))
 return diagnostics
report={'method':'LateUpdate after PoseCharacters, world XZ distances of Foot.L and Foot.R ankle bones on adjacent samples in the same nominal stance phase, excluding idle where both stride values are zero. Summed distance divided by corresponding root distance over the same intervals. Double support can count each foot once. Turn intervals have at least one degree of root yaw change. Cruise means stride at least 0.8 for both samples. Includes a stop and restart. This is sampled ankle drift, not a mesh-ground collision test or a frame rate comparison.','runs':[inspect(name) for name in sys.argv[1:]]}
if len(report['runs'])==2:
 a,b=report['runs']
 for run in [a,b]:
    d=base/'FreshCombat'/run['run']/'d1-3'
    assert json.loads((d/'sealed.json').read_bytes())['sha256']['foot.tsv']==run['footSHA256'].upper()
 for f in ['seed3.genesis.ddsave','seed3.before.ddsave','seed3.flank.ddsave']:
    assert (base/'FreshCombat'/a['run']/'d1-3'/f).read_bytes()==(base/'FreshCombat'/b['run']/'d1-3'/f).read_bytes(),f
 report['sameSaves']=['genesis','before','flank']
(base/(sys.argv[-1]+'-feet.json')).write_text(json.dumps(report,indent=2)+'\n')
