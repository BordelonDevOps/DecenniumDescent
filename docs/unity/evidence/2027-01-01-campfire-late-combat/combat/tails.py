"""Compare late and early frame intervals, with and without publication."""
from pathlib import Path
import csv, json, statistics, math

def table(path):
    with path.open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f, delimiter='\t'))

def analyze(run):
    frames = table(run/'intervals.tsv')
    commits = table(run/'timeline.tsv')
    post = {int(k['frame']) + 1: k for k in commits}
    observed = {int(k['frame']): k for k in frames}
    assert len(observed) == len(frames)
    assert len(post) == 508
    assert all(observed[f]['rev'] == event['revision'] for f,event in post.items())

    def group(rows):
        values = sorted(float(r['dt']) for r in rows)
        return {'frames':len(rows), 'median':statistics.median(values),
            'p95':values[math.ceil(.95*len(rows))-1], 'worst':values[-1],
            'over50':sum(x>50 for x in values), 'over100':sum(x>100 for x in values),
            'over250':sum(x>250 for x in values),
            'excessMsAbove50':round(sum(max(0,x-50) for x in values),3)}

    def partition(rows):
        return {name:group([r for r in rows if (int(r['frame']) in post)==pub])
            for name,pub in [('publication',True),('other',False)]}

    def when(row):
        return dict(**row, publication=int(row['frame']) in post)
    return dict(all=partition(frames),
        early=partition([r for r in frames if 125<=int(r['rev'])<=210]),
        late=partition([r for r in frames if int(r['rev'])>=430]),
        slowest=[when(r) for r in sorted(frames,key=lambda r:-float(r['dt']))[:12]])

if __name__=='__main__':
    print(json.dumps({name:analyze(Path(__file__).resolve().parent/name)
        for name in ('b09basefight','j1fight')}, indent=2))
