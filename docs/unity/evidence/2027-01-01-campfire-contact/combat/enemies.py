"""Compare enemy dispatch through HUD separately from the gap to the next request.
Run beside the three fight folders. Elapsed times are wall time, in ms.
"""
import csv, json, math, statistics
from pathlib import Path

root = Path(__file__).resolve().parent
arms = ['l3fight', 'm3fight', 'm5fight']


def stats(v):
    a = sorted(v)
    def pct(p):
        return a[math.ceil(len(a)*p)-1]
    return dict(n=len(a), median=round(statistics.median(a),4), p95=pct(.95), p99=pct(.99),
                peak=a[-1], total=round(math.fsum(a),4),
                **{'over'+str(n):sum(x>n for x in a) for n in (50,100,250,500)})


def rows(arm, name):
    with (root / arm / (name+'.tsv')).open() as f:
        return list(csv.DictReader(f,delimiter='\t'))


def measurements(arm):
    clocks = {int(z['frame']):float(z['ms']) for z in rows(arm,'clock')}
    times = {int(z['frame']):float(z['dt']) for z in rows(arm,'intervals')}
    commands = rows(arm,'timeline')
    assert len(commands)==508
    out = {}
    captures = {int(x['to']):float(x['captureMs']) for x in rows(arm,'captures')}
    intervals = []
    for c, later in zip(commands,commands[1:]+[None]):
        if 'deep-dwarf' not in c['actor']:
            continue
        rev, req, pub = [int(c[k]) for k in ('revision','requestFrame','frame')]
        rec = {k:float(c[k]) for k in ['queueMs','commandMs','optionsMs','hostWaitMs','uiMs','totalMs']}
        rec['captureMs'] = captures[rev]
        rec['workerRemainder'] = round(rec['hostWaitMs']-rec['commandMs']-rec['optionsMs'],4)
        rec['throughHud'] = round(clocks[pub]-clocks[req],4)
        rec['followingGap'] = round(clocks[int(later['requestFrame'])]-clocks[pub],4) if later else None
        assert abs(rec['totalMs']-rec['captureMs']-rec['hostWaitMs']-rec['uiMs'])<0.25
        assert later is None or rec['followingGap']>=0
        intervals.extend(times[n] for n in range(req+1,pub+2))
        out[rev] = rec
    assert len(out)==211
    return out,stats(intervals)


def summary(items):
    return {key:stats([q[key] for q in items if q[key] is not None]) for key in items[0]
            if any(q[key] is not None for q in items)}


def roster(arm):
    return {int(q['revision']):(q['actor'],q['kind'],q['target'],q['pending'],q['id'])
            for q in rows(arm,'timeline') if 'deep-dwarf' in q['actor']}


if __name__=='__main__':
    ref = roster(arms[0])
    kinds = sorted({v[1] for v in ref.values()})
    results = {}
    baseline = None
    for arm in arms:
        assert roster(arm)==ref
        commands,frames = measurements(arm)
        allRows = list(commands.values())
        groups = {name:summary([row for r,row in commands.items() if ref[r][1]==name]) for name in kinds}
        slowest = sorted(commands,key=lambda r:-commands[r]['totalMs'])[:6]
        delta = {}
        if baseline is not None:
            for k in ('commandMs','optionsMs','totalMs','uiMs'):
                diffs = [round(commands[r][k]-baseline[r][k],4) for r in ref]
                delta[k] = dict(**stats(diffs),faster=sum(n<0 for n in diffs),slower=sum(n>0 for n in diffs))
        else:
            baseline = commands
        results[arm] = dict(all=summary(allRows),byType=groups,frames=frames,pairedDelta=delta,
                            tail={r:dict(actor=ref[r][0],kind=ref[r][1],**commands[r]) for r in slowest},
                            spike548=commands[548])
    print(json.dumps(dict(notes=[
        'Matched by revision, actor, kind, target, pending and id. queueMs is ackQueuedMs sampled at dispatch. It overlaps other timing. Capture, host wait and UI are consecutive. hostWaitMs includes command and options. The remainder includes scheduling, completion and sampling, not pure CPU.',
        'throughHud estimates the time from the sampled dispatch frame to the HUD revision. followingGap is the time from publication to the next request by either side. It includes pacing, reaction and presentation overhead. There is no following gap for terminal r630. Do not add either quantity to totalMs.',
        'Frame intervals end after dispatch through the first frame after publication. Reporter timestamps occur in Update. Paired deltas are candidate minus control in ms. Timing noise and outliers are retained.'],
        runs=results),indent=2))
