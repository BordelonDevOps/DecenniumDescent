"""Verify how the new guide changed the fights with different commands."""
from pathlib import Path
import json
import sys
sys.dont_write_bytecode=True
from rampart_metrics import read, seeds, tm

def compare(old, new):
    changes = {}
    exposures = {}
    totals = {}
    attacks = {}
    pincers = {}
    defense = {}
    for seed in seeds:
        runs = {}
        for arm, root in [('Shelter', old), ('Rampart', new)]:
            f = next(root.glob('*-'+str(seed)))
            trace = read(f/'thief.tsv')
            actions = read(f/f'seed{seed}.tsv', 4)
            checks = read(f/'control.tsv')
            assert all(r['Revision']==x['Revision']==y['Revision'] for r,x,y in zip(trace[124:],actions,checks))
            runs[arm] = actions
            pincers.setdefault(arm,{})[seed] = sum(r['Attacker']==tm.T and r['Pincer']=='True' for r in trace)
            if seed==2:
                hits=(333,395,424) if arm=='Shelter' else (333,396,427)
                attacks[arm] = {k:{field:actions[k-125][field] for field in ('Target','Forecast','Roll','Position','HP')}
                                for k in hits}
                for k in hits:
                    assert trace[k-1]['Attacker']==tm.T and trace[k-1]['Pincer']==str(arm=='Rampart')
                    g={a:tm.point(p) for a,p in tm.items(trace[k-1]['Targets'])}
                    assert tuple(g[tm.S])==(10,3) and tuple(g['camp.deep-dwarf.06'])==(10,9)
                    assert tuple(g[tm.T])==(9,9 if arm=='Shelter' else 10)
                if arm=='Rampart':
                    for k,cell,cmd in [(334,'9,9','TacticalStep'),(397,'9,9','TacticalStep'),
                                       (426,'9,10','TacticalStep'),(428,'8,11','UseCunningMovement')]:
                        assert actions[k-125]['Position']==cell and actions[k-125]['Command']==cmd
            if seed==4 and arm=='Rampart':
                assert trace[216]['HP0'].startswith('22,') and int(actions[217-125]['ClericRP'])>=2
                for k,cell,cmd in [(217,'7,7','Disengage'),(218,'7,6','TacticalStep'),(219,'7,6','UseProtectiveStance')]:
                    act=actions[k-125]
                    assert act['Position']==cell and act['Command']==cmd and act['Actor']==tm.P
                line=checks[217-125]
                assert line['Cleric']=='7,5'
                foes=[tm.point(p) for p in line['DwarfCells'].split(';')]
                threat=lambda cell: {p for p in foes if tm.dist(cell,p)<=1}
                assert len(threat((7,7)))==4
                assert threat((7,6))=={(8,7),(8,6)} and threat((7,6))<threat((7,7))
            if seed==14:
                assert actions[511-125]['Command']==('TakeGuard' if arm=='Rampart' else 'UseLayOnHands')
                assert trace[510]['HP0'].startswith('9,') and actions[511-125]['ClericRP']=='0'
                ac='22' if arm=='Rampart' else '20'
                assert actions[523-125]['Roll']=='d20 15/0 +3 vs '+ac+' damage [] 0'
            if seed==1 and arm=='Rampart':
                assert actions[526-125]['Command']=='TacticalStep' and actions[526-125]['Position']=='9,8'
            intervals = []
            pending = None
            hp = []
            for r in trace[124:]:
                rev = int(r['Revision'])
                before, after = (tm.point(r[k]) for k in ('HP0','HP1'))
                if before[0] != after[0]:
                    hp.append([rev, r['Command'], before[0], after[0]])
                if r['Actor']==tm.T:
                    pending = None
                if pending is not None:
                    pending['lost'] += max(0, before[2]-after[2])
                if r['Actor']!=tm.T or r['Command']!='EndRegularTurn' or before[2]==0:
                    continue
                g = {a:tm.point(p) for a,p in tm.items(r['Targets'])}
                allies = [tm.dist(g[tm.T],g[x]) for x in (tm.P,tm.C,tm.S) if x in g]
                if any(d<=2 for d in allies):
                    continue
                contacts = [e for e in g if e.startswith('camp.deep-dwarf.') and tm.dist(g[tm.T],g[e])<=1]
                if contacts:
                    pending = dict(revision=rev, round=int(r['Round']), hp=before[2], cell=r['T0'],
                                   contacts=contacts, closestAlly=min(allies,default=None), lost=0)
                    intervals.append(pending)
            exposures.setdefault(arm,{})[seed] = intervals
            cleric=own=0
            for rev,cmd,h0,h1 in hp:
                if h1<=h0:
                    continue
                if trace[rev-1]['Actor']==tm.C:
                    cleric+=h1-h0
                else:
                    assert trace[rev-1]['Actor']==tm.P and cmd in ('AllocateMercifulSmiteHealing','UseLayOnHands')
                    own+=h1-h0
            totals.setdefault(arm,{})[seed] = dict(selfHealing=own,clericHealing=cleric,paladinHP=hp)
            guards=read(f/'defense.tsv')
            inbound=[r for r in guards if r['Attacker'] and int(r['HPBefore'])>0]
            defense.setdefault(arm,{})[seed]=dict(attacked=len(inbound),pincered=sum(r['Pincer']=='True' for r in inbound))
        fields = ('Revision','Round','Actor','Command','Target','Position','HP','Roll','RNG')
        def project(r):
            return {k:r[k] for k in fields}
        a,b = runs.values()
        change = next(([project(r),project(t)] for r,t in zip(a,b) if project(r)!=project(t)), None)
        if not change:
            assert len(a)==len(b)
        changes[seed]=change
    assert {k:int(v[0]['Revision']) for k,v in changes.items() if v}=={1:526,2:331,4:217,14:511}
    for i,k in zip((333,395,424),(333,396,427)):
        a,b=attacks['Shelter'][i],attacks['Rampart'][k]
        assert a['Target']==b['Target']=='camp.deep-dwarf.06'
        assert a['HP']==b['HP'] and bool(b['HP'])
        assert a['Roll'].replace('+6 vs','+8 vs')==b['Roll']
        assert a['Position']=='9,9' and b['Position']=='9,10'
        assert int(a['Forecast'].split('%')[0])+10==int(b['Forecast'].split('%')[0])
    for arm,cost,selfCost,att,ends in [('Shelter',321,157,73,13),('Rampart',332,126,75,12)]:
        assert sum(x['clericHealing'] for x in totals[arm].values())==cost
        assert sum(x['selfHealing'] for x in totals[arm].values())==selfCost
        assert sum(pincers[arm].values())==att
        assert sum(len(x) for x in exposures[arm].values())==ends
        assert sum(i['lost'] for x in exposures[arm].values() for i in x)==72
    assert all(len(exposures['Rampart'][seed])<=len(exposures['Shelter'][seed]) for seed in seeds)
    return dict(firstChanges=changes,paladinHealing=totals,incoming=defense,distantMelee=exposures,
                thiefPincers=pincers,seed2Forecasts=attacks)


if __name__=='__main__':
    root=Path(__file__).resolve().parent.parent
    actual=compare(root/'traces/Shelter',root/'traces/Unity')
    assert json.loads(json.dumps(actual))==json.loads((root/'coordination.json').read_text(encoding='utf8'))
    print('Coordination, health changes and exposed turns match the traces.')
