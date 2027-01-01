"""Compare actual turns, references and waits across the two profile versions."""
import csv,json,math,statistics,re
from pathlib import Path

def read(q):
    with q.open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f,delimiter='\t'))

def stats(values):
    z=sorted(map(float,values))
    return dict(n=len(z),median=round(statistics.median(z),3),
                p95=z[math.ceil(.95*len(z))-1],worst=z[-1])

def measure(root):
    pair=['j1fight','k2fight']
    control,trial=(read(root/n/'commits.tsv')for n in pair)
    assert len(control)==len(trial)==508
    common=['round','actor','kind','pending','rng','paladin','cleric','soldier','thief']
    diff=[]
    for step,(a,b) in enumerate(zip(control,trial),start=1):
        assert int(a['revision'])==step+124 and int(b['revision'])==step+122
        assert all(a[k]==b[k] for k in common)
        if a['target']==b['target']:continue
        x,y=a['target'],b['target']
        if re.fullmatch(r'(mercy\.start|attack)\.\d+',x):
            assert x.rsplit('.',1)[0]==y.rsplit('.',1)[0] and int(x.split('.')[-1])-int(y.split('.')[-1])==2
            kind='revision reference'
        else:
            assert all(re.fullmatch(r'overwatch\.[0-9a-f]{32}',s) for s in (x,y)),(x,y)
            kind='distinct Overwatch reference'
        diff.append(dict(step=step,kind=kind,control=x,trial=y))
    out=dict(count=len(trial),equalFields=common,targetDifferences=diff)
    for n in pair:
        data=read(root/n/'timeline.tsv')
        moves=read(root/n/'moves.tsv')
        actors=[i for i in data if 'deep-dwarf' in i['actor']]
        steps=[i for i in moves if i['command']=='TacticalStep']
        frames=read(root/n/'intervals.tsv')
        pub={int(x['frame'])+1:x['revision']for x in data}
        sampled={int(x['frame']):x for x in frames}
        assert len(pub)==508 and all(sampled[k]['rev']==v for k,v in pub.items())
        assert len(actors)==211 and len(moves)==41 and len(steps)==32
        def latency(s):
            return {k:stats(i[k] for i in s)for k in ['uiMs','commandMs','optionsMs','totalMs']}
        def framecounts(f):
            return dict(**stats(f),above50=sum(x>50 for x in f),above100=sum(x>100 for x in f))
        frameStats={label:framecounts([float(x['dt'])for x in frames if (int(x['frame'])in pub)==when])
                    for label,when in [('published',True),('other',False)]}
        turns=[r for r in steps if int(r['revision'])+(0 if n==pair[0]else 2) in (335,429,622)]
        assert len(turns)==3
        out[n]=dict(enemy=latency(actors),late=latency(data[-203:]),intervals=frameStats,
                    partySteps={k:stats(r[k]for r in steps)for k in
                        ('requestFrameToRootMs','requestFrameToFootMs','rootFromNotificationMs')},
                    reversals=turns)
    assert [[r[k] for k in ('actor','before','after','command')]for r in read(root/pair[0]/'moves.tsv')]==[
            [r[k] for k in ('actor','before','after','command')]for r in read(root/pair[1]/'moves.tsv')]
    return out

if __name__=='__main__':
    print(json.dumps(measure(Path(__file__).parent),indent=2))
