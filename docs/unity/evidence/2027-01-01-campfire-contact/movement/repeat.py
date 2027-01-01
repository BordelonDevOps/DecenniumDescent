"""Compare both fresh runs using the thresholds of recalculate.py."""
import json
from recalculate import report,stats


def both(name):
    trials=[report(name),report(name+'ordinary')]
    rows=[row for trial in trials for row in trial['timing'].values()]
    return dict(repeat=trials[-1], pooled={k:stats([r[k] for r in rows]) for k in rows[0]})


if __name__=='__main__':
    print(json.dumps({arm:both(arm) for arm in ['l3', 'm3', 'm5']},indent=2))
