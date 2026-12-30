"""Audit the source of healing, targeting, and the first changed decisions."""
import sys
sys.dont_write_bytecode = True
from pathlib import Path
from collections import Counter
import json
from bastion_metrics import read, tm, seeds

def analyze(root):
    totals = Counter()
    data = {}
    for n in seeds:
        folder = next(root.glob('*-' + str(n)))
        journal = read(folder / f'seed{n}.tsv', 4)
        events = read(folder / 'thief.tsv')[124:]
        positions = read(folder / 'control.tsv')
        assert len(journal) == len(events) == len(positions)
        counts = Counter()
        changes = []
        for r, x, po in zip(journal, events, positions):
            rev = int(r['Revision'])
            assert r['Revision'] == x['Revision'] == po['Revision']
            actor, cmd = x['Actor'], x['Command']
            a, b = tm.point(x['HP0']), tm.point(x['HP1'])
            gained = [max(0, h-g) for g,h in zip(a,b)]
            for i, hero in enumerate(('Paladin','Cleric','Thief','Soldier')):
                counts['loss.' + hero] += max(0,a[i]-b[i])
                counts['falls.' + hero] += int(a[i]>0 and b[i]==0)
                if actor == tm.C:
                    counts['healedByCleric.' + hero] += gained[i]
            if actor == tm.C and any(gained):
                counts['clericAlliesAndSelf'] += sum(gained)
                counts['clericHealingCommands'] += 1
                counts['clericHealing.'+cmd] += 1
            if gained[0]:
                assert actor in (tm.P, tm.C)
                counts['paladinRestored'] += gained[0]
                counts['paladinRecovery.' + cmd] += gained[0]
                if actor == tm.P:
                    counts['paladinSelf'] += gained[0]
                if actor == tm.C:
                    counts['clericToPaladinCommands'] += 1
                    counts['clericToPaladin.' + cmd] += 1
                    counts['clericRevivals'] += int(a[0]==0)
            counts['thiefPincers'] += int(x['Attacker']==tm.T and x['Pincer']=='True')
            if a != b:
                changes.append(dict(revision=rev,round=int(r['Round']),actor=actor,command=cmd,
                    before=a,after=b,clericRP=r['ClericRP'],clericConviction=r['Conviction']))
        counts['lossAll'] = sum(v for k,v in counts.items() if k.startswith('loss.'))
        assert counts['paladinRestored']==counts['paladinSelf']+counts['healedByCleric.Paladin']
        totals.update(counts)
        data[n] = dict(counts=dict(counts),finalHP=b,healthChanges=changes)
    return dict(totals=dict(totals),seeds=data)

def compare(prior, current):
    outcomes = {'Rampart':analyze(prior), 'Bastion':analyze(current)}
    columns = 'Revision Round Actor Command Target Position HP Roll Forecast RNG'.split()
    def project(row):
        return {k:row[k] for k in columns}
    def path(folder, n):
        return next(folder.glob('*-' + str(n)))
    def actions(folder, n):
        return read(path(folder,n) / f'seed{n}.tsv',4)
    changes = {}
    for n in seeds:
        old, new = actions(prior,n),actions(current,n)
        change = next(([project(x),project(y)] for x,y in zip(old,new) if project(x)!=project(y)),None)
        if not change:
            assert len(old)==len(new)
            for k in ('thief.tsv','control.tsv','defense.tsv'):
                assert read(path(prior,n)/k)==read(path(current,n)/k)
        changes[n]=change
    assert {k:int(v[0]['Revision']) for k,v in changes.items() if v}=={1:191}
    for folder,profile in [(prior,'Rampart'),(current,'Bastion')]:
        rows = {int(x['Revision']):x for x in actions(folder,1)}
        seq = read(path(folder,1)/'thief.tsv')
        order = (191,206,251,293,332)
        assert rows[191]['Command']=='AllocateMercifulSmiteHealing'
        assert seq[190]['HP0']=='18,35,29,40'
        if profile=='Bastion':
            assert seq[190]['HP1']=='22,35,29,40'
            assert rows[206]['Command']=='UseDivineInvocation' and seq[205]['HP1']=='25,35,35,40'
            assert rows[332]['ClericRP']=='0'
            assert rows[444]['HP'].endswith('paladin 1>0') and rows[455]['Command']=='UseTraumaResponse'
            assert rows[585]['HP'].endswith('02 1>0') and rows[586]['Command']=='EndRegularTurn'
            for i,cell in [(520,'9,8'),(624,'10,10'),(627,'9,9')]:
                assert rows[i]['Command']=='TacticalStep' and rows[i]['Position']==cell
                assert rows[i]['Actor']==tm.T
            assert rows[625]['Command']=='UseFeint' and seq[625]['Pincer']=='True'
            assert rows[626]['Target']=='camp.deep-dwarf.06' and rows[626]['HP'].endswith('06 29>10')
            order += (444,452,455,519,520,585,586,596,597,611,624,625,626,627,631)
        else:
            assert seq[190]['HP1']=='20,35,32,40'
            assert rows[206]['Command']=='UseHealingRite' and rows[332]['ClericRP']=='1'
            assert all(rows[i]['Command']=='UseTraumaResponse' for i in (428,488))
            order += (366,397,421,428,481,488,565,566,606)
        outcomes[profile]['selectedCommands']=[project(rows[i]) for i in order]
    return dict(firstDifferences=changes,profiles=outcomes)

if __name__=='__main__':
    root=Path(__file__).resolve().parent.parent
    actual=compare(root/'traces/Rampart',root/'traces/Unity')
    assert json.loads(json.dumps(actual))==json.loads((root/'dependency.json').read_text(encoding='utf8'))
    print('Verified healing sources, HP losses, recovery, pincer and support decisions.')
