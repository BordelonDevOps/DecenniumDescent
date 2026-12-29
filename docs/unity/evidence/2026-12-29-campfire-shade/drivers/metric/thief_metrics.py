"""Measure sealed, native Campfire Thief traces. No save, profile or game writes.
python thief_metrics.py Prior=traces/Prior Unity=traces/Unity -o thief-check.json
"""
from collections import Counter, defaultdict
from pathlib import Path
import argparse
import csv
import hashlib
import json
import re

SEEDS = (1, 2, 3, 4, 9, 14, 19, 816)
PARTY = ('paladin', 'cleric', 'thief', 'soldier')
P, C, T, S = ['camp.party.' + k for k in PARTY]
DWARF = 'camp.deep-dwarf.'
DUTIES = ('Watch leader', 'Main watch', 'Side watch', 'Provision keeper', 'Relief watch', 'Cargo watch')
NOTES = [
    'All native command revisions, including the approach. Coatings and observer-specific checks are measured after commit. Private records are offline evidence only. Neither the guide nor players receive this audit.',
    'Entry is the native approach-to-encounter transition. Compare opening keys, not save bytes across profiles. Changing the plan, movements or choices can change the stream of later rolls. Totals are whole-fight observations.',
    'Hide counts distinguish commands, rolled attempts and individual dwarf observers. Established means HiddenEstablished at the attempt. This does not guarantee concealment on the next step. Unseen checks actual target sight immediately before the attack, independently of hidden-to-target, Vanish or remembered surprise.',
    'Earned is ScoutedBackstab on the committed command using the pre-attack snapshot. Backstab requires the resolved native feature. Sneak counts the actual Sneak Attack dice group. Later Sneak excludes Backstab. PostRoundOneSneak is restricted to rounds 2 and later. UnseenSneak excludes Backstab and downed targets. Breakdown flags can overlap.',
    'The opening audit identifies the last setup order, the defender’s outcome on the last preceding Hide and the order of their first starts. A defender acting earlier is a timing exposure, not an inferred cause. Only Earned and Backstab report the native decision and result.',
    'Incoming counts retained dwarf melee attack rolls including opportunities and blows against downed heroes. HP lost and restored use actual before/after HP. A dropped character can recover. Standing means positive HP. An unused Action is a living Thief EndRegularTurn without the Action spent.',
    'Target geometry uses standing actors, pre-command centers and Chebyshev cells. Isolated means no other standing party member adjacent. AwayFromPaladin requires a standing Paladin more than one cell from the victim. PostGroup counts original provision, relief and cargo watch assignments, regardless of later movement. These are separate observations, not proof of a facing rule, a dedicated enemy class, legal threat, avoidability or aggro redirection.',
    'Exposure samples the pre-EndRegularTurn snapshot on living Thief turns. No judgement that another legal move existed. Contact counts adjacent living dwarves, including hidden actors. Moves count coordinate changes, not paid feet. A repeated attack means a further roll against that same dwarf.',
    'Melee damage is the native total before overkill clipping. AttackHPLoss is actual loss on the attacked dwarf at that revision. Bloodleech damage uses its own effective tick records. These measures must not be added to infer unobserved counterfactual damage.',
    'Attempts include misses and can settle later. Recorded components are reported separately from saves, prevented components and actual consumption. A component alone does not establish a changed hit, saved HP or prevented movement. A dose is spent once at coating, not once per attempt.',
]


def check(ok, reason):
    if not ok:
        raise ValueError(str(reason))


def read(path):
    return path.read_text(encoding='utf-8-sig').splitlines()


def items(text):
    return [entry.split(':') for entry in text.split(';') if entry]


def point(text):
    return tuple(map(int, text.split(',')))


def dist(a, b):
    return max(abs(x-y) for x, y in zip(a, b))


def trial(root, seed):
    found = list(root.glob(f'*-{seed}/thief.tsv'))
    check(len(found) == 1, (str(root), seed, 'expected exactly one thief.tsv'))
    source, = found
    battle = source.with_name(f'seed{seed}.tsv')
    seal = source.with_name('sealed.json')
    hashes = {f.name: hashlib.sha256(f.read_bytes()).hexdigest() for f in (source,battle)}
    if seal.exists():
        expected = json.loads(seal.read_text(encoding='utf-8-sig'))['sha256']
        for name, value in hashes.items():
            check(value == expected[name].lower(), (name, 'invalid seal'))
    lines = read(battle)
    opening = int(re.match(r'opening r(\d+)', lines[2])[1])
    outcome, last, rounds = re.fullmatch(r'(\w+) r(\d+) round (\d+)', lines[-1]).groups()
    actual = {int(r['Revision']): r for r in csv.DictReader(lines[4:-3], delimiter='\t')}
    rows = list(csv.DictReader(read(source), delimiter='\t'))
    check(len(rows) == int(last) == len(actual) + opening, (seed, len(rows), last, len(actual), opening))
    count = Counter(wins=int(outcome=='Victory'), rounds=int(rounds))
    recipes = defaultdict(Counter)
    weapons = defaultdict(Counter)
    actors = defaultdict(Counter)
    commands = Counter()
    attacks, hides, moves, surprised = [], [], [], []
    poison_events, unspent = [], []
    seen_doses, attempts, finished = set(), {}, {}
    prev_hp = None
    last_move = None
    initial_plan = None
    first_entry = None
    declaration = None
    order = {}
    preparation = None
    for i, row in enumerate(rows,1):
        check(int(row['Revision']) == i and row['RNG'] and None not in row, (seed,i,'noncontinuous or malformed'))
        actor, cmd, subject = row['Actor'], row['Command'], row['Subject']
        rnd = int(row['Round'])
        primary = actual.get(i)
        if primary:
            check(all(row[k] == primary[k] for k in ['Round','Actor','Command','RNG']) and subject == primary['Target'], (seed, i,'trace mismatch'))
        flag = lambda k: row[k]=='True'
        hp0 = dict(zip(PARTY,point(row['HP0'])))
        hp1 = dict(zip(PARTY,point(row['HP1'])))
        check(prev_hp is None or hp0==prev_hp, (i,'HP gap'))
        prev_hp = hp1
        for who in PARTY:
            count[who+'Lost'] += max(0,hp0[who]-hp1[who])
            count[who+'Restored'] += max(0,hp1[who]-hp0[who])
            count[who+'Drops'] += int(hp1[who]==0 and hp0[who]>0)
        geometry = {who:point(xy) for who,xy in items(row['Targets'])}
        enemies = [who for who in geometry if who.startswith(DWARF)]
        if row['Entry']:
            check(first_entry is None,(seed,i,'multiple entries'))
            first_entry = i
            order = {a:int(ordinal) for a,ordinal,surprise in items(row['Entry'])}
            surprised = [a for a,order,unexpected in items(row['Entry']) if a.startswith(DWARF) and unexpected=='True']
            count['surprised'] = len(surprised)
        if cmd=='PrepareBackstab':
            initial_plan = subject
            count['plans'] += 1
            preparation = i
        if cmd=='CancelPreparedBackstab':
            initial_plan = preparation = None
        if cmd=='DeclareCampfireOpening':
            declaration = dict(revision=i,actor=actor,target=subject)
        if actor==T and primary:
            commands[cmd] += 1
            if int(primary['ActionUnspent']):
                unspent.append(i)
            count['actionUnspent'] += int(primary['ActionUnspent'])
            if cmd=='EndRegularTurn' and hp0['thief']>0:
                pos = point(row['T0'])
                nearby = sum(dist(geometry[d],pos)<=1 for d in enemies)
                count['livingEnds'] += 1
                count['endsAdjacent'] += nearby>0
                count['endsMultipleAdjacent'] += nearby>1
                count['endsVanish'] += flag('Vanish0')
                count['endsHiddenFromSome'] += bool(row['Hidden0'])
                count['endsAdjacentActionUnspent'] += nearby>0 and int(primary['ActionUnspent'])==1
                count['endsAdjacentWithoutVanish'] += nearby>0 and not flag('Vanish0')
                count['endsAwayFromPaladin'] += P in geometry and dist(geometry[P],pos)>2
        if actor==T and cmd=='Hide':
            count['combatHideCommands' if rnd else 'approachHideCommands'] += 1
        if row['Hide']:
            stage = 'combat' if rnd else 'approach'
            obs = [x for x in items(row['Observers']) if x[0].startswith(DWARF)]
            passed = [x[0] for x in obs if x[3]=='True']
            count[stage+'HideRolls'] += row['Hide'].startswith('HideAttempted:')
            count[stage+'HideChecks'] += len(obs)
            count[stage+'HiddenEstablished'] += len(passed)
            count[stage+'HideAny'] += bool(passed)
            hides.append(dict(revision=i,round=rnd,roll=row['Hide'],observers=len(obs),established=passed))
        if actor==T and cmd=='UseVanish':
            count['vanish'] += 1
        if row['Feint']:
            count['feints'] += 1
            count['feintSuccess'] += row['Feint'].endswith(':True')
        if actor==T and cmd=='UseCunningMovement':
            count['cunning'] += 1
        if row['T0']!=row['T1']:
            if rnd:
                start,end = point(row['T0']),point(row['T1'])
                before,after = [sum(dist(p,geometry[d])<=1 for d in enemies) for p in (start,end)]
                count['moves'] += 1
                count['reverseMoves'] += last_move==(end,start)
                count['movesFromContact'] += before>0
                count['movesToContact'] += after>0
                count['movesAwayFromContact'] += before>0 and after==0
                count['movesUnderVanish'] += flag('Vanish0')
                count['movesHiddenFromSome'] += bool(row['Hidden0'])
                last_move=(start,end)
                moves.append(dict(revision=i,round=rnd,command=cmd,start=start,end=end,adjacentBefore=before,adjacentAfter=after))
            else:
                count['approachPositionChanges'] += 1
        if row['Melee']:
            who,victim = row['Attacker'],row['Defender']
            roll = row['Roll'].split(':')
            hit = roll[5]=='True'
            if who.startswith(DWARF) and victim.startswith('camp.party.'):
                name = victim.split('.')[-1]
                count[name+'Incoming'] += 1
                count[name+'IncomingHits'] += hit
                count[name+'AtZero'] += hp0[name]==0
                count[name+'Opportunity'] += flag('Opportunity')
                count[name+'OpportunityHits'] += flag('Opportunity') and hit
                if victim==T:
                    actors[who]['rollsAtThief'] += 1
            if who==T:
                check(primary is not None and victim.startswith(DWARF),(seed,i,'bad attack'))
                alive = victim in geometry
                sneak = bool(row['SneakDice'])
                backstab = flag('Backstab')
                check(not backstab or (sneak and hit and flag('Earned')), (seed,i,'backstab'))
                loss = sum(int(a)-int(b) for v,a,b in re.findall(r'(\S+) (\d+)>(\d+)',primary['HP']) if v==victim and int(a)>int(b))
                isolated = alive and not any(dist(geometry[k],geometry[victim])<=1 for k in (P,C,S) if k in geometry)
                away = alive and P in geometry and dist(geometry[P],geometry[victim])>1
                post = alive and int(victim.split('.')[-1]) in (4,5,6)
                duty = DUTIES[int(victim.split('.')[-1])-1]
                unseen = flag('Unseen') and alive
                pos = geometry.get(victim)
                count['attacks'] += 1
                count['hits'] += hit
                count['critical'] += roll[6]=='True'
                count['twoDice'] += roll[1]!='0'
                count['meleeDamage'] += int(row['Damage'])
                count['attackHPLoss'] += loss
                count['sneakDiceTotal'] += sum(point(row['SneakDice'])) if sneak else 0
                count['repeatedTarget'] += actors[victim]['attacks']>0
                actors[victim]['attacks'] += 1
                actors[victim]['hits'] += hit
                actors[victim]['attackHPLoss'] += loss
                for name,condition in [('live',alive),('downed',not alive),('planned',flag('Planned')),('earned',flag('Earned')),
                     ('backstab',backstab),('sneak',sneak),('laterSneak',sneak and not backstab),('postRoundOneSneak',sneak and rnd>1),
                     ('pincer',flag('Pincer')),('hidden',flag('HiddenToTarget')),('vanished',flag('Vanish0')),('unseen',unseen),
                     ('unseenSneak',unseen and sneak and not backstab),('surpriseWindow',flag('SurpriseWindow')),
                     ('feintBenefit',flag('FeintBenefit')),('isolated',isolated),('awayFromPaladin',away),('postGroup',post),
                     ('isolatedPostGroup',isolated and post),('opportunity',flag('Opportunity'))]:
                    count[name+'Attacks'] += condition
                    count[name+'Hits'] += condition and hit
                    count[name+'HPLoss'] += loss if condition else 0
                attacks.append(dict(revision=i,round=rnd,dwarf=victim,duty=duty,standing=alive,location=pos,thief=point(row['T0']),
                    paladin=geometry.get(P),isolated=isolated,awayFromPaladin=away,postGroup=post,
                    weapon=row['Weapon'],planned=flag('Planned'),earned=flag('Earned'),backstab=backstab,
                    sneak=sneak,unseen=unseen,hidden=flag('HiddenToTarget'),vanished=flag('Vanish0'),pincer=flag('Pincer'),
                    feint=flag('FeintBenefit'),roll=row['Roll'],loss=loss))
        for recipe, in items(row['Doses']):
            recipes[recipe]['doses'] += 1
            count['doses'] += 1
        for recipe,weapon,dose in items(row['Coated']):
            check(dose not in seen_doses,(seed,i,'dose reused'))
            seen_doses.add(dose)
            count['coatings'] += 1
            count['combatCoatings' if rnd else 'approachCoatings'] += 1
            recipes[recipe]['coatings'] += 1
            weapons[weapon]['coatings'] += 1
        for recipe,weapon,reason in items(row['CoatingEnd']):
            count['coat'+reason] += 1
            recipes[recipe]['coat'+reason] += 1
            weapons[weapon]['coat'+reason] += 1
        for recipe,weapon,victim,n,hit,critical,key in items(row['Attempt']):
            check(key not in attempts and row['Melee']==key and row['Weapon']==weapon, (seed,i,'attempt'))
            attempts[key] = recipe
            for group in (count,recipes[recipe],weapons[weapon]):
                group['poisonAttempts'] += 1
                group['coatedHits'] += hit=='True'
                group['coatedCrits'] += critical=='True'
        for recipe,status,key in items(row['Result']):
            check(key in attempts and key not in finished and attempts[key]==recipe,(seed,i,'settlement'))
            finished[key] = recipe
            recipes[recipe]['result'+status] += 1
            count['result'+status] += 1
        for recipe,target,d1,d2,selected,modifier,dc,success,adv,auto in items(row['Save']):
            for group in (count,recipes[recipe]):
                group['poisonSaves'] += 1
                group['successfulSaves'] += success=='True'
                group['failedSaves'] += success=='False'
                group['advantagedSaves'] += adv=='True'
        for recipe,target,normal,critical,no_normal,no_critical,cap in items(row['Apply']):
            for group in (count,recipes[recipe]):
                group['applications'] += 1
                group['normalComponents'] += bool(normal)
                group['criticalComponents'] += bool(critical)
                group['normalPrevented'] += bool(no_normal)
                group['criticalPrevented'] += bool(no_critical)
                group['capacityPrevented'] += cap=='True'
        for recipe,component,cause in items(row['Consume']):
            for group in (count,recipes[recipe]):
                group['consumed'+component] += 1
        for victim,raw,effective,rider in items(row['Tick']):
            for group in (count,recipes['poison.bloodleech']):
                group['ticks'] += 1
                group['tickRaw'] += int(raw)
                group['tickEffective'] += int(effective)
        for owner,natural,old,new in items(row['Heal']):
            for group in (count,recipes['poison.bloodleech']):
                group['criticalHeals'] += 1
                group['criticalHP'] += int(new)-int(old)
        events = {k:row[k] for k in ('Doses','Coated','CoatingEnd','Attempt','Result','Save','Apply','Consume','Tick','Heal') if row[k]}
        if events:
            poison_events.append(dict(revision=i,round=rnd,**events))
    check(first_entry is not None, (seed,'missing encounter entry'))
    end = {a:int(h) for a,h in re.findall(r'camp\.party\.(\w+):(\d+):', lines[-2])}
    check(end==prev_hp, (seed,'terminal HP'))
    count['partyEndHP']=sum(end.values())
    count['partyUp']=sum(h>0 for h in end.values())
    count['partyLost']=sum(count[k+'Lost'] for k in PARTY)
    count['partyRestored']=sum(count[k+'Restored'] for k in PARTY)
    for name,v in end.items():
        count[name+'EndHP']=v
        count[name+'Up']=int(v>0)
    defender = initial_plan or (declaration['target'] if declaration and declaration['actor']==T else None)
    latest_hide = next((h for h in reversed(hides) if h['revision'] < (preparation or first_entry)), None)
    earned_hide = bool(latest_hide and defender in latest_hide['established'])
    target_first = defender in order and T in order and order[defender]<order[T]
    first = next((attack for attack in attacks if attack['round']==1 and attack['dwarf']==defender),None)
    opening_audit = dict(declaration=declaration,preparation=preparation,defender=defender,
                         targetHiddenAtAttempt=earned_hide,targetSurprised=defender in surprised,
                         thiefOrdinal=order.get(T),defenderOrdinal=order.get(defender),targetFirst=target_first,
                         strikeRevision=first['revision'] if first else None)
    count['hideVsIntendedTarget'] = int(earned_hide)
    count['targetFirst'] = int(target_first)
    count['targetSurprised'] = int(defender in surprised)
    count['targetInRoundOne'] = int(first is not None)
    count['distinctTargets']=sum(k['attacks']>0 for k in actors.values())
    count['pendingPoison']=len(attempts)-len(finished)
    count['untouchedDoses']=count['doses']-count['coatings']
    count['coatingsPresent']=count['coatings']-count['coatExpired']-count['coatAttemptsSpent']
    for key in ('vanish','cunning','poisonSaves','successfulSaves','failedSaves','advantagedSaves',
                'coatedHits','coatedCrits','normalComponents','applications','feints','feintSuccess','combatHideCommands','combatHideRolls','combatHideAny','combatHiddenEstablished',
                'combatHideChecks','combatCoatings','ticks','tickEffective','consumedNormal','consumedCritical',
                'coatExpired','coatAttemptsSpent','criticalHP','criticalComponents','plans','reverseMoves',
                'movesUnderVanish','movesHiddenFromSome','movesFromContact','movesToContact','movesAwayFromContact'):
        count[key]+=0
    return dict(seed=seed, hashes=hashes, sealed=seal.exists(), openingRevision=opening, openingKey=lines[3].split()[-1],
                openingAudit=opening_audit,initialPlan=initial_plan, entryRevision=first_entry, surprised=surprised, counts=count, combatCommands=commands,
                byRecipe=recipes, byWeapon=weapons, byDwarf=actors, attackAudit=attacks, hideAudit=hides, poisonAudit=poison_events,
                moves=moves, unusedActions=unspent)


def analyze(root, seed):
    return trial(root, seed)


def arm(root, seeds):
    samples=[trial(root,n) for n in seeds]
    totals=Counter()
    commands=Counter()
    detail={k:defaultdict(Counter) for k in ('byRecipe','byWeapon','byDwarf')}
    for t in samples:
        totals.update(t['counts'])
        commands.update(t['combatCommands'])
        for key,bucket in detail.items():
            for group,values in t[key].items():
                bucket[group].update(values)
    return dict(totals=totals,combatCommands=commands,**detail,seeds=samples)


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('arms',nargs='+',metavar='label=trace-root')
    p.add_argument('--seeds',default=','.join(map(str,SEEDS)))
    p.add_argument('-o','--output',type=Path)
    args=p.parse_args()
    seeds=list(map(int,args.seeds.split(',')))
    groups={}
    for arg in args.arms:
        key,root=arg.split('=',1)
        check(key not in groups,'duplicate arm')
        groups[key]=arm(Path(root),seeds)
    same=[seed for i,seed in enumerate(seeds) if len({g['seeds'][i]['openingKey'] for g in groups.values()})==1]
    document=dict(notes=NOTES,seeds=seeds,matchingOpeningKeysAcrossArms=same,arms=groups)
    output=json.dumps(document,indent=2)+'\n'
    if args.output:
        args.output.write_bytes(output.encode('utf-8'))
    else:
        print(output,end='')
