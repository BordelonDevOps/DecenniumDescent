"""Measure player-facing waits in the fresh uninstrumented fights."""
from pathlib import Path
import csv, json, statistics, math

def read(file):
    with file.open(encoding='utf-8-sig') as src:
        return list(csv.DictReader(src,delimiter='\t'))

def summarize(values):
    v = sorted(map(float, values))
    return dict(n=len(v),median=round(statistics.median(v),3),
                p95=v[math.ceil(.95*len(v))-1],worst=v[-1],
                sumMs=round(sum(v),3))

def timing(rows, keys):
    return {key:summarize(row[key] for row in rows) for key in keys}

def pivots(folder):
    events = {r['revision']:r for r in read(folder/'timeline.tsv')}
    moves = read(folder/'moves.tsv')
    poses = {(r['frame'],r['id']):r for r in read(folder/'starts.tsv')}
    groups={'sharpTurn':[], 'forwardOrSmallTurn':[]}
    for m in moves:
        if m['command']!='TacticalStep':continue
        event=events[m['revision']]
        start=poses[event['frame'],event['actor']]
        assert int(start['revision'])+1==int(event['revision'])
        x,z=[(float(a)-2)*2.15 for a in m['after'].split(',')]
        desired=math.degrees(math.atan2(x-float(start['x']),z-float(start['z'])))
        angle=abs((desired-float(start['yaw'])+180)%360-180)
        groups['sharpTurn' if angle>68 else 'forwardOrSmallTurn'].append((m,angle))
    return {name:dict(revisions=[m['revision']for m,a in rows],
                      angleDegrees=[round(a,2) for m,a in rows],
                      **timing([m for m,a in rows],
                        ['requestFrameToRootMs','rootFromNotificationMs','footFromNotificationMs']))
            for name,rows in groups.items()}

def measure(folder):
    commands=read(folder/'timeline.tsv')
    late=[c for c in commands if int(c['revision'])>=430]
    moves=read(folder/'moves.tsv')
    steps=[m for m in moves if m['command']=='TacticalStep']
    assert (len(commands),len(late),len(moves),len(steps))==(508,203,41,32)
    assert all(m['visible']=='1' and float(m['rootFromNotificationMs'])>0 for m in moves)
    moveKeys=['requestFrameToRootMs','requestFrameToFootMs','rootFromNotificationMs','extendedSegmentGapWorld']
    waits=['uiMs','commandMs','optionsMs','totalMs']
    enemies=[r for r in commands if r['actor'].startswith('camp.deep-dwarf.')]
    assert len(enemies)==211
    return dict(approachAngles=pivots(folder),late=timing(late,waits),
                lateEnemy=timing([r for r in enemies if int(r['revision'])>=430],waits),
                enemy=timing(enemies,waits),
                enemyByCommand={k:timing([r for r in enemies if r['kind']==k],waits)
                                for k in sorted(set(r['kind'] for r in enemies))},
                visiblePartyMovement=timing(moves,moveKeys),partySteps=timing(steps,moveKeys),
                stepRequests=timing([r for r in commands if r['kind']=='TacticalStep'],waits))

if __name__=='__main__':
    print(json.dumps({run:measure(Path(__file__).resolve().parent/run)
                      for run in ('b09basefight','j1fight')},indent=2))
