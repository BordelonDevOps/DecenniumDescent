"""Reproduce timing, path bounds and ankle travel from the recorded Unity transforms."""
from pathlib import Path
import csv, math, json, statistics
root = Path(__file__).resolve().parent
ordinary = ['thief', 'soldier', 'thief2', 'reverse', 'cleric', 'paladin']


def samples(trial, name):
    path = root / trial / (name+'.tsv')
    with path.open(encoding='utf-8-sig') as stream:
        return [{k:float(v) for k,v in r.items()} for r in csv.DictReader(stream,delimiter='\t')]


def timing(rows):
    first = rows[0]
    def pos(r, k=''):
        return r[k+'x'],r[k+'z']
    def when(check):
        return next(r['ms'] for r in rows if check(r))
    # Both the HUD data and the committed-only early notification are visible to the probe.
    committed = when(lambda r:max(r['revision'], r['paidRevision']) >= first['revision']+2)
    visible = when(lambda r:(r['actorX'],r['actorY'])!=(first['actorX'],first['actorY']))
    translation = when(lambda r:math.dist(pos(first),pos(r))>.01)
    assert all(math.dist(pos(first),pos(r))<.0001 for r in rows if r['ms']<committed)
    return dict(began=when(lambda r:r['submitted']>0), observed=committed, translation=translation,
                afterObserved=translation-committed, visible=visible,
                peakFrame=max(r['dt'] for r in rows),
                lifted=when(lambda r:any(r[k+'y']-first[k+'y']>.01 for k in ('footL','footR'))))


def stats(series):
    a=sorted(series)
    return dict(n=len(a),median=round(statistics.median(a),4),
                p95=round(a[math.ceil(.95*len(a))-1],4),worst=round(a[-1],4))


def report(trial):
    raw={name:timing(samples(trial,name)) for name in ordinary}
    summary={m:stats(x[m] for x in raw.values()) for m in raw[ordinary[0]]}
    return dict(timing=raw, summary=summary)


if __name__=='__main__':
    print(json.dumps({n:report(n) for n in ['l3', 'm1', 'm2', 'm3', 'm5']},indent=2))
