"""Report movement, reaction use, shot forecasts and healing costs after the common opening.
Run from the published evidence folder with python drivers/metric/footwork.py traces > check.json.
During trials pass a root of the form Name=path_to_trials for each comparison arm.
"""
import collections
import csv
import json
from pathlib import Path
import sys

SEEDS = (1, 2, 3, 4, 9, 14, 19, 816)
S = 'camp.party.soldier'


def distance(a, b):
    return max(abs(int(x)-int(y)) for x,y in zip(a.split(','), b.split(',')))


def report(path, seed):
    raw = (path / f'seed{seed}.tsv').read_text(encoding='utf-8-sig').splitlines()
    rows = list(csv.DictReader(raw[4:-3], delimiter='\t'))
    control = list(csv.DictReader((path / 'control.tsv').read_text(encoding='utf-8-sig').splitlines(), delimiter='\t'))
    assert len(rows) == len(control)
    count = collections.Counter()
    forecast = collections.Counter()
    healing = collections.Counter()
    movement = []
    moved_this_turn = 0
    for row, event in zip(rows, control):
        assert all(row[k] == event[k] for k in ('Revision','Command','Actor'))
        cmd = row['Command']
        if row['Actor'] == 'camp.party.cleric':
            for item in row['HP'].split(', '):
                if '>' in item and 'camp.party.' in item:
                    before, after = map(int,item.split()[-1].split('>'))
                    if after > before:
                        healing[cmd] += after-before
        if cmd == 'RespondCommandStep' and event['StepOffer']:
            count[event['StepOffer'].split(':')[-1]+'Step'] += 1
        if row['Actor'] != S:
            continue
        start, end = event['SFrom'],event['STo']
        if start != end:
            moved_this_turn += 1
            count['moves'] += 1
            if moved_this_turn > 1:
                count['additionalMoves'] += 1
            back = bool(movement and end == movement[-1]['start'] and start == movement[-1]['end'])
            live = [d for d in event['DwarfCells'].split(';') if d]
            near = any(distance(start, d) <= 1 for d in live)
            closes = any(distance(end, d) <= 1 for d in live)
            if back:
                count['returns'] += 1
                count['returnsFromContact' if near else 'returnsFromDistance'] += 1
            count['adjacentAfterMove'] += int(closes)
            movement.append(dict(revision=int(row['Revision']), round=int(row['Round']), start=start,
                                 end=end, command=cmd, immediateReturn=back, adjacentAtStart=near, adjacentAfter=closes))
        if cmd == 'EndRegularTurn':
            moved_this_turn = 0
            count['emptyEnd'] += int(event['Loaded1']=='0' and event['Reserve1']=='0')
        if row['Forecast'] and row['RangedOrSpell'].startswith('d20 '):
            chance = row['Forecast'].split()[0]
            assert chance.endswith('%'), chance
            forecast[chance] += 1
            count['forecastShots'] += 1
            count['forecastHits'] += int(' True ' in row['RangedOrSpell'])
            count['sumDisplayedPercent'] += float(chance[:-1])
        if cmd == 'RespondOverwatch':
            count['watchResponses'] += 1
            count['watchBolts'] += int(event['Loaded0'])-int(event['Loaded1'])
    return dict(seed=seed, counts=count, forecasts=forecast, clericCommandHealing=healing, movement=movement)


def arm(root, seeds):
    samples = []
    for i in seeds:
        folders = list(root.glob(f'*-{i}')) if not (root/str(i)).is_dir() else [root/str(i)]
        assert len(folders)==1, (root, i)
        samples.append(report(folders[0],i))
    result = {'seeds': samples}
    for field in ('counts','forecasts','clericCommandHealing'):
        combined = collections.Counter()
        for sample in samples:
            combined.update(sample[field])
        result[field] = combined
    return result


if __name__ == '__main__':
    paths = dict(arg.split('=',1) for arg in sys.argv[1:]) if '=' in sys.argv[1] else {
        name: Path(sys.argv[1])/name for name in ('Prior','Position','Unity')}
    notes = [
        'After opening r124. Immediate return means a reversal on consecutive moves, possibly on different turns. Contact is geometric proximity to a living dwarf in the movement row, independent of visibility or targeting.',
        'Additional moves are position changes since the last Soldier EndRegularTurn after the first. No optimality inference. Empty ends require both the magazine and the reserve to be empty.',
        'Forecast uses the displayed percentage on the settled d20 shot. Overwatch bolts are measured on response rows. One preparatory designation predates accounting. Responses are not the count of all possible trigger opportunities.',
        'Cleric command healing sums positive party HP changes on Cleric-owned command rows, not all passive effects or hypothetical demand.'
    ]
    print(json.dumps(dict(notes=notes, arms={name:arm(Path(root), SEEDS) for name,root in paths.items()}),indent=2))
