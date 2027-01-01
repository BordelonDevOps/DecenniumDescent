"""Compare seed 1 with Build12. Leave all outliers in the measured window."""
import csv, json, math, statistics
from pathlib import Path
root=Path(__file__).resolve().parent


def rows(arm, table):
    with (root/arm/(table+'.tsv')).open(encoding='utf-8-sig') as stream:
        return list(csv.DictReader(stream,delimiter='\t'))


def stats(values):
    a=sorted(map(float,values))
    def pct(x):
        return a[math.ceil(x*len(a))-1]
    return dict(n=len(a),median=round(statistics.median(a),4),p95=pct(.95),worst=a[-1],
                total=round(math.fsum(a),3),over50=sum(x>50 for x in a),over100=sum(x>100 for x in a))


def measure(arm):
    events=rows(arm,'timeline')
    commits=rows(arm,'commits')
    assert len(commits)==len(events)==508
    assert all(all(e[k]==c[k] for k in c) for e,c in zip(events,commits))
    frames=rows(arm,'intervals')
    publish={int(x['frame'])+1:x['revision'] for x in events}
    first={int(x['frame']):x['rev'] for x in frames}
    assert len(publish)==508 and all(first[k]==v for k,v in publish.items())
    for prev,row in zip(events,events[1:]):
        row['afterPreviousMs']=round(float(row['ms'])-float(prev['ms']),4)
        row['preDispatchMs']=round(row['afterPreviousMs']-float(row['totalMs']),4)
        row['following']=prev['kind']
    enemy=[e for e in events if 'deep-dwarf' in e['actor']]
    assert len(enemy)==211
    moves=rows(arm,'moves')
    steps=[m for m in moves if m['command']=='TacticalStep']
    def times(rs,*metrics):
        return {k:stats(z[k] for z in rs) for k in metrics}
    def latencies(rs):
        return times(rs,'queueMs','commandMs','optionsMs','hostWaitMs','uiMs','totalMs')
    frameTimes={k:stats(f['dt'] for f in frames if (int(f['frame']) in publish)==test)
                for k,test in [('published',True),('other',False)]}
    return dict(elapsedMs=float(commits[-1]['ms']),all=latencies(events),
                late=latencies(events[-203:]),enemy=latencies(enemy),
                gaps=times(events[1:],'preDispatchMs','afterPreviousMs'),
                enemyGaps=times(enemy,'preDispatchMs','afterPreviousMs'),
                gapsByPrior={k:times([e for e in events[1:] if e['following']==k],'preDispatchMs')
                             for k in ['EndRegularTurn','SelectCombatStance','AttackCreatureFeature','TacticalStep']},
                frames=dict(**frameTimes,all=stats(f['dt'] for f in frames)),
                steps=times(steps,'requestFrameToRootMs','requestFrameToFootMs','rootFromNotificationMs'),
                moves=len(moves),worst=[{k:e[k] for k in ('revision','actor','kind','commandMs','optionsMs','uiMs','totalMs')}
                                        for e in sorted(events,key=lambda r:-float(r['totalMs']))[:5]])


if __name__=='__main__':
    pair=['l3fight', 'm5fight']
    def agree(tab, keys):
        def trace(arm):
            return [tuple(r[k] for k in keys) for r in rows(arm,tab)]
        assert trace(pair[0])==trace(pair[1])
    agree('commits',[k for k in rows(pair[0],'commits')[0] if k not in ('frame','ms')])
    agree('moves',['actor','command','before','after','revision'])
    print(json.dumps({arm:measure(arm)for arm in pair},indent=2))
