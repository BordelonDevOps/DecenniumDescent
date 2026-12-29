"""Consume control.tsv next to every b1-format seedN.tsv. No fixtures or game writes.
python soldier_control.py b1=controls/base candidate=FreshCombat/Final -o controls.json
"""
import argparse
from collections import Counter
import csv
import hashlib
import json
from pathlib import Path

SEEDS = (1, 2, 3, 4, 9, 14, 19, 816)
S, P, C = ('camp.party.' + who for who in ('soldier', 'paladin', 'cleric'))
NOTES = [
    'Measures revisions 125 through terminal, after the shared preparation and opening. Commands are from the trial trace, effects from the native snapshot transitions.',
    'Consumed effects come from the actual tactical attack audit. Counts are effect records, not inferred hits prevented. Warning can overlap another source of disadvantage. A second die alone does not prove a new disadvantage.',
    'CoveringMargin is a local same-die test only. On a miss against another ally that consumed Covering Fire, restoring its 2-point penalty at the recorded AC would hit. Natural 1 and 20 are excluded. No damage, replay or RNG outcome inferred.',
    'Suppression target saves, failed saves and slow records are separate from later step commands under an active slow. A step is not proof of movement denied. Rider choices use native resolved records and actual push feet.',
    'Loaded and spare counts are sums of Soldier-owned magazines and ammunition lots. Reloaded bolts are positive loaded deltas, bolts fired are negative deltas. The shot tally omits multi-bolt volleys.',
    'Formation sampling uses one post-command observation per living Soldier EndRegularTurn. Distance is Chebyshev cells using centers and positive-HP dwarves, without a sight or terrain test. These measurements never feed decisions. Formation distances do not award effects.',
    'ScreenGeometry samples with Cleric within two cells and a 135-degree or wider angle Cleric-Soldier-dwarf against at least one dwarf within three cells. ShoulderGeometry samples with Paladin within two and nearest dwarf two to three cells away. Counts use living units only, may overlap and make no claim of legal cover.',
    'Incoming rolls are actual melee records with target IDs including opportunity attacks and attacks against actors at zero HP. WithSupport requires Soldier and at least one of Paladin or Cleric above zero immediately before the roll.',
    'Changes are paired whole-fight observations. They do not show what would have happened under another decision on the same turn.'
]


def require(ok, message):
    if not ok:
        raise ValueError(str(message))


def cell(s):
    return tuple(map(int, s.split(',')))


def distance(a, b):
    return max(abs(x-y) for x, y in zip(cell(a), cell(b)))


def opposed(a, b, c):
    ax, ay = cell(a)
    bx, by = cell(b)
    cx, cy = cell(c)
    dx, dy = ax-bx, ay-by
    ex, ey = cx-bx, cy-by
    dot = dx*ex+dy*ey
    return dot < 0 and 2*dot*dot >= (dx*dx+dy*dy)*(ex*ex+ey*ey)


def records(value):
    return [item.split(':') for item in value.split(';') if item]


def analyze(root, seed):
    files = list(root.glob(f'*-{seed}/control.tsv'))
    require(len(files) == 1, f'{root} needs a single *-{seed}/control.tsv')
    f, = files
    trace = f.with_name(f'seed{seed}.tsv')
    source = trace.read_text(encoding='utf-8-sig').splitlines()
    reference = list(csv.DictReader(source[4:-3], delimiter='\t'))
    rows = list(csv.DictReader(f.read_text(encoding='utf-8-sig').splitlines(), delimiter='\t'))
    require(len(rows) == len(reference) == int(source[-1].split()[1][1:])-124, f)
    seal = f.with_name('sealed.json')
    hashes = {x.name: hashlib.sha256(x.read_bytes()).hexdigest() for x in (trace, f)}
    measured = json.loads(seal.read_text(encoding='utf-8-sig'))['sha256'] if seal.exists() else {}
    for key, digest in hashes.items():
        if key in measured:
            require(digest == measured[key].lower(), f'{f} hash for {key}')
    counts, applied, resolved, audits = Counter(), {}, {}, {}
    spent, events = Counter(), []
    prior = {'SoldierHP':'40', 'PaladinHP':'40', 'ClericHP':'35'}
    for revision, (row, src) in enumerate(zip(rows, reference), 125):
        require(int(row['Revision']) == revision and all(row[k] == src[k] for k in ('Actor','Round','Revision','Command')), (f,revision))
        who, cmd = row['Actor'], row['Command']
        loaded0, loaded1, reserve0, reserve1 = (int(row[k]) for k in ('Loaded0','Loaded1','Reserve0','Reserve1'))
        if revision == 125:
            counts['openingLoaded'] = loaded0
            counts['openingReserve'] = reserve0
        else:
            require((loaded0, reserve0) == (int(prior['Loaded1']), int(prior['Reserve1'])), (f,revision,'ammunition'))
        if loaded1 > loaded0:
            counts['reloads'] += 1
            counts['boltsReloaded'] += loaded1-loaded0
            require(cmd == 'ReloadRepeatingCrossbow' and reserve0-reserve1 == loaded1-loaded0, (f,revision,'reload'))
        elif loaded0 > loaded1:
            counts['boltsFired'] += loaded0-loaded1
            spent[cmd] += loaded0-loaded1
        if who==S and cmd in ('ActivateTacticalReposition','TacticalRepositionStep','Disengage','TacticalStep','TakeGuard'):
            counts[cmd] += 1
        if row['Stance']:
            counts['stance'+{'1':'Aggressive','2':'Guarded','3':'Mobile','4':'Focused','5':'Carrying'}.get(row['Stance'],'Other')] += 1
        if row['SFrom'] != row['STo']:
            counts['positionChanges'] += 1
            counts['cellsMoved'] += distance(row['SFrom'], row['STo'])
        if who == S and cmd == 'EndRegularTurn' and int(row['SoldierHP']) > 0:
            counts['livingEnds'] += 1
            counts['twoHandedEnds'] += row['Grip'] == '2'
            counts['loadedEnds'] += loaded1 > 0
            for role in ('Paladin','Cleric'):
                if int(row[role+'HP']) > 0:
                    gap = distance(row['STo'], row[role])
                    counts['with'+role] += 1
                    counts['withinOneOf'+role] += gap <= 1
                    counts['withinTwoOf'+role] += gap <= 2
                    counts['withinThreeOf'+role] += gap <= 3
                    counts['sumCellsTo'+role] += gap
            enemies = [v for v in row['DwarfCells'].split(';') if v and v != '-']
            if enemies:
                closest = min(distance(row['STo'], v) for v in enemies)
                counts['ShoulderGeometry'] += (2 <= closest <= 3 and int(row['PaladinHP'])>0
                                               and distance(row['STo'],row['Paladin']) <= 2)
                counts['ScreenGeometry'] += (int(row['ClericHP'])>0 and distance(row['STo'],row['Cleric']) <= 2
                    and any(distance(row['STo'],v) <= 3 and opposed(row['Cleric'],row['STo'],v) for v in enemies))
                counts['adjacentEnemyEnds'] += closest <= 1
                counts['twoOrThreeFromEnemyEnds'] += closest in (2, 3)
                counts['beyondThreeFromEnemyEnds'] += closest > 3
        for kind, key, target, *extra in records(row['Applied']):
            require(key not in applied, (f,revision,key))
            applied[key] = (kind, target, revision)
            counts[kind+'Applied'] += 1
        for kind, key, status in records(row['Resolved']):
            require(key not in resolved, (f,revision,key))
            resolved[key] = status
            counts[kind+status] += 1
        roll = row['Roll'].split(':') if row['Roll'] else []
        if roll and row['Attacker'].startswith('camp.deep-dwarf.'):
            name = row['Target'].removeprefix('camp.party.')
            counts[name+'Rolls'] += 1
            counts[name+'Opportunity'] += row['Opportunity']=='True'
            counts[name+'Hits'] += roll[5]=='True'
            if row['Target']==S and int(prior['SoldierHP']) > 0:
                counts['soldierWithSupport'] += max(int(prior['PaladinHP']), int(prior['ClericHP']))>0
        for key, attacker, target in records(row['Consumed']):
            require(key in applied and key not in audits, (f,revision,key))
            kind, mark, origin = applied[key]
            audits[key] = revision
            require(mark == (target if kind=='Assessment' else attacker), (f, revision, mark))
            entry = dict(kind=kind, applied=origin, used=revision, attacker=attacker, target=target, roll=row['Roll'])
            if target.startswith('camp.party.'):
                counts[kind+'Against'+target.split('.')[-1].capitalize()] += 1
            if roll and row['Attacker']==attacker and row['Target']==target:
                _, second, selected, mod, ac = map(int,roll[:5])
                counts[kind+'ConsumedOnMiss'] += roll[5]=='False'
                counts[kind+'ConsumedWithTwoDice'] += second!=0
                if kind=='CoveringFire':
                    require(target!=S, (f,revision,'own Covering'))
                    entry['sameDieMargin'] = roll[5]=='False' and 1<selected<20 and selected+mod < ac <= selected+mod+2
                    counts['CoveringMargin'] += entry['sameDieMargin']
            events.append(entry)
        for target, natural, mod, dc, success, damage in records(row['Volley']):
            counts['volleyTargets'] += 1
            counts['failedSaves'] += success=='False'
            counts['volleyAfterDefense'] += int(damage)
        counts['slowsApplied'] += len(records(row['SlowOn']))
        counts['slowsExpired'] += len(records(row['SlowOff']))
        counts['stepsUnderSlow'] += row['SlowAtStep']=='True'
        for target, status, kind, natural, passed, pushed in records(row['Rider']):
            if status=='Resolved':
                counts['rider'+kind] += 1
                counts['riderPushFeet'] += int(pushed)
                counts['riderPushMoved'] += int(pushed)>0
            else:
                counts['rider'+status] += 1
        for column in ('Zone','Formation','StepOffer'):
            for _, status in records(row[column]):
                counts[column+status] += 1
        prior = row
    require(set(audits)=={k for k,v in resolved.items() if v=='Consumed'}, (f,'effect audit mismatch'))
    require(counts['slowsApplied']==counts['failedSaves'],(f,'suppression status mismatch'))
    counts['terminalLoaded'] = int(prior['Loaded1'])
    counts['terminalReserve'] = int(prior['Reserve1'])
    require(counts['openingLoaded']+counts['openingReserve']==counts['terminalLoaded']+counts['terminalReserve']+counts['boltsFired'], (f,'ammunition count'))
    for k in set(applied)-set(resolved):
        counts[applied[k][0]+'OpenAtEnd'] += 1
    for name in ['CoveringFire','WarningShot','Assessment']:
        for suffix in ['Applied','Consumed','Expired','OpenAtEnd']:
            counts[name+suffix] += 0
    for name in ['CoveringMargin','soldierWithSupport','soldierRolls','soldierHits','soldierOpportunity','stepsUnderSlow',
                 'volleyTargets','failedSaves','slowsApplied','riderSnare','riderPush','riderBleed','riderPushFeet']:
        counts[name] += 0
    return dict(seed=seed, hashes=hashes, sealed=all(k in measured for k in hashes), openingKey=source[3].split()[-1],
                counts=dict(counts), ammoByCommand=dict(spent), consumption=events)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('arms',nargs='+',metavar='label=trace-root')
    parser.add_argument('-o','--output',type=Path,required=True)
    parser.add_argument('--seeds',default=','.join(map(str,SEEDS)))
    args = parser.parse_args()
    report = {'notes':NOTES,'arms':{}}
    keys = None
    for arm in args.arms:
        label, root = arm.split('=',1)
        require(label not in report['arms'],label)
        results = [analyze(Path(root),i) for i in map(int,args.seeds.split(','))]
        current = [r['openingKey'] for r in results]
        require(keys is None or keys==current, 'Opening mismatch')
        keys = current
        totals, spent = Counter(), Counter()
        for r in results:
            totals.update(r['counts'])
            spent.update(r['ammoByCommand'])
        report['arms'][label] = dict(totals=dict(totals), ammoByCommand=dict(spent), seeds=results)
        print(label,len(results),'bolts',totals['boltsFired'],'applied/consumed CF, WS, TA',
              *[(totals[k+'Applied'],totals[k+'Consumed']) for k in ('CoveringFire','WarningShot','Assessment')],
              'covering margin',totals['CoveringMargin'],'slows',totals['slowsApplied'],'incoming with support',totals['soldierWithSupport'])
    args.output.write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')


if __name__=='__main__':
    main()
