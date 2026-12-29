"""Compare matched Campfire Soldier traces. Example:
python soldier_metrics.py b1=artifacts/bulwark/FreshCombat/Final trial=artifacts/sentinel/FreshCombat/Final -o artifacts/sentinel/soldier.json
Each root must contain the eight <profile>-<seed>/seed<seed>.tsv files.
"""
import argparse
import csv
from collections import Counter
from hashlib import sha256
import json
from pathlib import Path
import re

SEEDS = (1, 2, 3, 4, 9, 14, 19, 816)
PARTY = {'soldier': 40, 'paladin': 40, 'cleric': 35, 'thief': 35}
S = 'camp.party.soldier'
PREFIX = 'camp.party.'
DWARF = 'camp.deep-dwarf.'
SHOT = {'SniperShot': 'sniper', 'RespondOverwatch': 'overwatch', 'WarningShot': 'warning',
        'CoveringFire': 'covering', 'AttackRepeatingCrossbow': 'standard'}
COMMANDS = {'ReloadRepeatingCrossbow': 'reloads', 'DesignateOverwatch': 'designations',
            'ResolveOverwatchRider': 'riderChoices', 'SuppressionFire': 'suppression',
            'RespondOverwatch': 'watchResponses', 'TacticalAssessment': 'assessments',
            'TacticalStep': 'steps', 'Disengage': 'disengages',
            'ActivateDefensiveFormation': 'formation', 'OfferCommandStep': 'commandStepOffers'}
NOTES = [
    'Eight fresh encounter traces per arm. Counts begin after the common r124 opening, excluding preparation and its Overwatch designation.',
    'Incoming rolls count dwarf d20 melee records with party targets. A pending Shield offer alone never counts. AtZero is a subset, measured before the roll. Unresolved offer IDs are counted separately.',
    'Soldier exposure with support counts incoming rolls at positive Soldier HP while at least one of Paladin or Cleric is above zero. A dwarf step naming Soldier is a movement reason, not proof of redirection or a forced target.',
    'HP lost sums actual decreases including repeated injury after healing. Enemy HP removed counts decreases on Soldier command rows including Suppression Fire and excludes later ongoing effects on other rows. Knocking an enemy to zero is not necessarily killing it.',
    'D20 shots use settled ranged records. Rolled damage uses after-defense damage before overkill clipping. Suppression Fire is separate. Advantage, disadvantage, pincer and cover are recorded forecast flags only. Crit count uses natural 20 on the selected die where selection is known.',
    'Overwatch designations, shots, and rider choices count command rows. A rider choice does not establish which rider applied or how far it moved an opponent. No avoided hits or effects on unchosen branches inferred.',
    'Net differences are whole-fight contrasts on identical seeds and opening keys. Changed choices may change later rolls and round counts. No causal credit for damage redirected to or away from another actor.'
]


def check(test, detail):
    if not test:
        raise ValueError(detail)


def trial(root, seed):
    matches = list(root.glob(f'*-{seed}/seed{seed}.tsv'))
    check(len(matches) == 1, f'{root} needs one trace for seed {seed}')
    path, = matches
    raw = path.read_bytes()
    digest = sha256(raw).hexdigest()
    seal = path.with_name('sealed.json')
    if seal.exists():
        recorded = json.loads(seal.read_text(encoding='utf-8-sig'))['sha256'][path.name]
        check(digest == recorded.lower(), f'Bad seal {path}')
    lines = raw.decode('utf-8-sig').splitlines()
    check(lines[2].startswith('opening r124 ') and lines[3].startswith('opening-key '), path)
    out, revision, _, rounds = lines[-1].split()
    check(out in ('Victory', 'Defeat'), path)
    rows = list(csv.DictReader(lines[4:-3], delimiter='\t'))
    check([int(x['Revision']) for x in rows] == list(range(125, int(revision[1:]) + 1)), path)
    ctrl = path.with_name('control.tsv')
    actual_targets = {}
    if ctrl.exists():
        details = ctrl.read_bytes()
        if seal.exists():
            recorded = json.loads(seal.read_text(encoding='utf-8-sig'))['sha256'][ctrl.name]
            check(sha256(details).hexdigest() == recorded.lower(), f'Bad control seal {ctrl}')
        controls = list(csv.DictReader(details.decode('utf-8-sig').splitlines(),delimiter='\t'))
        check([x['Revision'] for x in controls]==[x['Revision'] for x in rows], ctrl)
        actual_targets = {x['Revision']:x['Target'] for x in controls if x['Roll'] and x['Attacker'].startswith(DWARF)}
    end = {a: int(h) for a, h in re.findall(r'camp\.party\.(\w+):(\d+):', lines[-2])}
    count = Counter(wins=int(out == 'Victory'), rounds=int(rounds), partyEndHP=sum(end.values()),
                    partyUp=sum(v > 0 for v in end.values()))
    hp = PARTY.copy()
    commands = Counter()
    first = None
    for row in rows:
        actor, cmd, target = row['Actor'], row['Command'], row['Target']
        changes = re.findall(r'(\S+) (\d+)>(\d+)', row['HP'])
        check(len(changes) == row['HP'].count('>'), f'Unrecognized HP delta in {path}')
        if actor.startswith(DWARF):
            if row['Roll'].startswith('d20 '):
                count['dwarfRolls'] += 1
                target = actual_targets.get(row['Revision'], target)
                name = target.removeprefix(PREFIX)
                if name not in hp:
                    count['unresolvedDwarfRolls'] += 1
                else:
                    count[name + 'Incoming'] += 1
                    count[name + 'AtZero'] += hp[name] == 0
                    if target == S and hp[name] > 0:
                        front = hp['paladin'] > 0
                        support = hp['cleric'] > 0
                        count['soldierIncomingWithSupport'] += front or support
                        count['soldierIncomingWithBoth'] += front and support
                        if first is None:
                            first = dict(revision=int(row['Revision']), round=int(row['Round']), hp=hp.copy())
            if cmd == 'TacticalStep' and S in row['Reason']:
                count['dwarfStepsNamingSoldier'] += 1
                count['dwarfStepsNamingSoldierWithSupport'] += hp['paladin'] + hp['cleric'] > 0
        if actor == S:
            commands[cmd] += 1
            count['actionUnspent'] += int(row['ActionUnspent'])
            if cmd == 'SelectCombatStance':
                count['guardedTurns'] += row['Stance'] == '2'
            if row['Watch'] in ('True', 'False'):
                tag = SHOT.get(cmd, 'other')
                shot = re.fullmatch(r'd20 (\d+)/(\d+) [+-]+\d+ vs \d+ (True|False) damage (\d+)', row['RangedOrSpell'])
                check(shot and shot[3] == row['Watch'], f'Bad shot {row["Revision"]} in {path}')
                count['shots'] += 1
                count[tag + 'Shots'] += 1
                count['hits'] += shot[3] == 'True'
                count[tag + 'Hits'] += shot[3] == 'True'
                count['rolledDamage'] += int(shot[4])
                flags = row['Forecast'].split()
                count['unquotedShots'] += 'vs' not in flags
                for flag in ('Advantage', 'Disadvantage', 'Pincer', 'SteadyAim', 'Half', 'ThreeQuarters'):
                    count['forecast' + flag] += flag in flags
                d1, d2 = int(shot[1]), int(shot[2])
                selected = d1 if not d2 else max(d1, d2) if 'Advantage' in flags else min(d1, d2) if 'Disadvantage' in flags else None
                count['natural20'] += selected == 20
                count['selectionUnknown'] += selected is None
        for who, before, after in changes:
            a, b = int(before), int(after)
            if who.startswith(PREFIX):
                name = who.removeprefix(PREFIX)
                check(hp[name] == a, f'Non-contiguous HP for {name} in {path} at {row["Revision"]}')
                hp[name] = b
                count[name + 'Lost'] += max(a - b, 0)
                count[name + 'Restored'] += max(b - a, 0)
                count[name + 'Drops'] += b == 0 and a > 0
            elif actor == S and who.startswith(DWARF) and a > b:
                count['enemyHPRemoved'] += a - b
                count['enemiesReducedToZero'] += b == 0
                tag = SHOT.get(cmd, 'suppression' if cmd == 'SuppressionFire' else 'other')
                count[tag + 'HPRemoved'] += a - b
                if cmd == 'SuppressionFire':
                    count['suppressionTargetLosses'] += 1
    check(hp == end, f'Final HP mismatch for {path}')
    check(count['dwarfRolls'] == count['unresolvedDwarfRolls'] + sum(count[x+'Incoming'] for x in hp), path)
    for who, health in hp.items():
        count[who+'EndHP'] = health
        count[who+'Up'] = int(health > 0)
    for cmd, name in COMMANDS.items():
        count[name] = commands[cmd]
    for tag in SHOT.values():
        for suffix in ('Hits', 'Shots', 'HPRemoved'):
            count[tag + suffix] += 0
    for key in ['unresolvedDwarfRolls', 'soldierIncomingWithSupport', 'soldierIncomingWithBoth',
                'dwarfStepsNamingSoldier', 'dwarfStepsNamingSoldierWithSupport', 'suppressionHPRemoved',
                'suppressionTargetLosses'] + [k+s for k in hp for s in ('Incoming','AtZero','Lost','Restored','Drops')]:
        count[key] += 0
    return dict(seed=seed, trace=path.name, sha256=digest, sealed=seal.exists(), openingKey=lines[3].split()[-1],
                firstSoldierAttackReceived=first, soldierCommands=dict(commands), counts=dict(count))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('arms', nargs='+', metavar='label=trace-root')
    parser.add_argument('-o', '--output', type=Path)
    parser.add_argument('--seeds', default=','.join(map(str,SEEDS)))
    args = parser.parse_args()
    seeds = list(map(int,args.seeds.split(',')))
    notes = NOTES.copy()
    if seeds != list(SEEDS):
        notes[0] = notes[0].replace('Eight fresh encounter traces per arm', 'Selected subset, seeds '+args.seeds)
    report = {'notes': notes, 'arms': {}}
    openings = None
    for arg in args.arms:
        name, root = arg.split('=', 1)
        check(name and name not in report['arms'], 'Arm labels must be unique')
        trials = [trial(Path(root), i) for i in seeds]
        keys = [t['openingKey'] for t in trials]
        if openings is not None:
            check(keys == openings, f'Opening mismatch in {name}')
        openings = keys
        totals, commands = Counter(), Counter()
        for r in trials:
            totals.update(r['counts'])
            commands.update(r['soldierCommands'])
        report['arms'][name] = dict(totals=dict(totals), soldierCommands=dict(commands), seeds=trials)
        print(name, 'wins', totals['wins'], 'shots', totals['shots'], 'hits', totals['hits'],
              'HP removed', totals['enemyHPRemoved'], 'incoming rolls', totals['soldierIncoming'],
              'with support', totals['soldierIncomingWithSupport'], 'HP lost by S/P/C/T',
              *(totals[who+'Lost'] for who in PARTY))
    if args.output:
        args.output.write_text(json.dumps(report, indent=2, ensure_ascii=True)+'\n', encoding='utf8')
    else:
        print(json.dumps(report, indent=2))


if __name__ == '__main__':
    main()
