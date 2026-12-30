"""Verify how the new guide changed the two fights with different commands."""
from pathlib import Path
import json
import sys
sys.dont_write_bytecode=True
from shelter_metrics import read, seeds, tm

def compare(old, new):
    changes = {}
    exposures = {}
    totals = {}
    attacks = {}
    pincers = {}
    for seed in seeds:
        runs = {}
        for arm, root in [('Flank', old), ('Shelter', new)]:
            f = next(root.glob('*-'+str(seed)))
            trace = read(f/'thief.tsv')
            actions = read(f/f'seed{seed}.tsv', 4)
            checks = read(f/'control.tsv')
            assert all(r['Revision']==x['Revision']==y['Revision'] for r,x,y in zip(trace[124:],actions,checks))
            runs[arm] = actions
            pincers.setdefault(arm,{})[seed] = sum(r['Attacker']==tm.T and r['Pincer']=='True' for r in trace)
            if seed==2:
                attacks[arm] = {k:{field:actions[k-125][field] for field in ('Target','Forecast','Roll','Position','HP')}
                               for k in (333,395,424)}
            intervals = []
            pending = None
            hp = []
            for r in trace[124:]:
                rev = int(r['Revision'])
                before, after = (tm.point(r[k]) for k in ('HP0','HP1'))
                if seed == 1 and before[0] != after[0]:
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
            if seed == 1:
                control = {int(r['Revision']):r for r in checks}
                effect = 'CoveringFire:soldier-effect.132.covering:'
                assert effect+'camp.deep-dwarf.03' in control[132]['Applied']
                expiry = next(k for k,r in control.items() if effect in r['Resolved'])
                assert expiry>158 and effect+'Expired' in control[expiry]['Resolved']
                if arm=='Shelter':
                    assert control[158]['Target']=='camp.deep-dwarf.03' and control[158]['Attacker']==tm.T
                    for k, delta in [(158,'03 54>36'),(209,'03 19>8'),(238,'03 4>0'),(257,'05 68>41')]:
                        assert actions[k-125]['HP'].endswith(delta)
                    assert trace[156]['T1']=='5,9'
                def pressure(rows):
                    return dict(lost=sum(max(a-b,0) for _,_,a,b in rows), restored=sum(max(b-a,0) for _,_,a,b in rows),
                                drops=sum(b==0 for _,_,a,b in rows))
                totals[arm] = dict(coverApplied=132, coverExpired=expiry, paladinHP=hp,
                                   throughRevision277=pressure([r for r in hp if r[0]<=277]),
                                   afterRevision277=pressure([r for r in hp if r[0]>277]))
        fields = ('Revision','Round','Actor','Command','Target','Position','HP','Roll','RNG')
        def project(r):
            return {k:r[k] for k in fields}
        a,b = runs.values()
        change = next(([project(r),project(t)] for r,t in zip(a,b) if project(r)!=project(t)), None)
        if not change:
            assert len(a)==len(b)
        changes[seed]=change
    assert {k:int(v[0]['Revision']) for k,v in changes.items() if v}=={1:157,2:331}
    for k in (333,395,424):
        a,b=attacks['Flank'][k],attacks['Shelter'][k]
        assert a['Target']==b['Target']=='camp.deep-dwarf.06'
        assert a['HP']==b['HP'] and bool(b['HP'])
        assert int(a['Forecast'].split('%')[0])==int(b['Forecast'].split('%')[0])+10
    return dict(firstChanges=changes,seed1=totals,distantMelee=exposures,thiefPincers=pincers,seed2Forecasts=attacks)

if __name__=='__main__':
    root=Path(__file__).resolve().parent.parent
    actual=compare(root/'traces/Flank',root/'traces/Unity')
    assert json.loads(json.dumps(actual))==json.loads((root/'coordination.json').read_text(encoding='utf8'))
    print('Coordination, health changes and exposed turns match the traces.')
