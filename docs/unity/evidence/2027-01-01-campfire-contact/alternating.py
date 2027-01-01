"""Recalculate interleaved and full pooled starts from the same measured routes."""
from collections import defaultdict
import json
from contact import summary, report, r
from movement.recalculate import report as timing, stats


def combine(data, group):
    records = [d for name in group for d in data[name][0]['timing'].values()]
    by = defaultdict(list)
    for name in group:
        for k, values in data[name][1].items():
            by[k].extend(values)
    return dict(runs=group, timings={k: stats(q[k] for q in records) for k in records[0]},
                roles={k:report(points) for k,points in by.items()})


def main():
    control = json.loads((r/'movement/ABBA-m5-paired.json').read_text())
    assert [z['Side'] for z in control]==['l3','m5','m5','l3'] and all(z['Pass'] for z in control)
    data, output = {}, {}
    for side in ('l3','m5'):
        alternating = [z['Name'] for z in control if z['Side']==side]
        allRuns = [side,side+'ordinary']+alternating
        for name in allRuns:
            data[name] = timing(name),summary(name)[1]
        output[side] = dict(paired=combine(data,alternating), full=combine(data,allRuns))
    print(json.dumps(output,indent=2))


if __name__=='__main__':
    main()
