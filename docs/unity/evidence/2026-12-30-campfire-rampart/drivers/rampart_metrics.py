"""Recompute party outcomes from the retained a2 and b2 TSVs. No save reader or game state mutation."""
from pathlib import Path as P
import csv, json
driver=P(__file__).resolve().parent

from collections import Counter
import re,sys
sys.dont_write_bytecode=True
sys.path.insert(0,str(driver))
import thief_metrics as tm
seeds=[1,2,3,4,9,14,19,816]
def read(f,start=0):
 return [r for r in csv.DictReader(f.read_text(encoding='utf-8-sig').splitlines()[start:],delimiter='\t') if r.get('Revision',r.get('Rev','')).isnumeric()]
def cohort(folder):
 tab={}; ctr=Counter()
 for n in seeds:
  f=next(folder.glob('*-'+str(n)))
  main=read(f/f'seed{n}.tsv',4);c=Counter()
  t=read(f/'thief.tsv'); stream=read(f/'control.tsv'); defenses=read(f/'defense.tsv')
  assert len(t)==int(main[-1]['Revision']) and len(main)==len(stream)
  watch=''
  for row in t[124:]:
   hp=tm.point(row['HP0']); end=tm.point(row['HP1'])
   actor=row['Actor'];cmd=row['Command']
   if actor==tm.T: watch=''
   if watch:c[watch+'Loss']+=max(0,hp[2]-end[2])
   if actor==tm.T and hp[2]>0:
    g={a:tm.point(k) for a,k in tm.items(row['Targets'])}
    foes=[g[a] for a in g if a.startswith('camp.deep-dwarf.')]
    near=lambda a,b:tm.dist(a,b)<=1
    other=[g[a] for a in (tm.P,tm.C,tm.S) if a in g]
    contacts=sum(near(g[tm.P],e) for e in foes) if tm.P in g else 0
    if cmd=='EndRegularTurn':
     c['turns']+=1
     distant=all(tm.dist(g[tm.T],a)>2 for a in other)
     contact=any(near(g[tm.T],e) for e in foes)
     c['far']+=distant
     watch=('far' if distant else 'near')+('Melee' if contact else 'Clear')
     c[watch]+=1
    elif row['Attacker']==tm.T and row['Defender'] in g:
     victim=g[row['Defender']]; isolated=all(not near(a,victim) for a in other)
     if contacts>=2:
      c['under']+=1;c['split']+=isolated
      if hp[0]>20: c['early']+=1;c['earlySplit']+=isolated
   if row['Attacker'].startswith('camp.deep-dwarf.') and row['Defender'].startswith('camp.party.'):c[row['Defender'].split('.')[-1]+'Targeted']+=1
   if actor==tm.P and cmd=='UseProtectiveStance':c['protect']+=1
   for j,label in enumerate(('paladin','cleric','thief','soldier')):
    c[label+'Loss']+=max(0,hp[j]-end[j]);c[label+'Drops']+=hp[j]>0 and end[j]==0;c[label+'Healed']+=max(0,end[j]-hp[j])
   if actor==tm.C and cmd in ['CastShield','UseTraumaResponse','UseHealingRite','CastSpareTheDying','UseDivineInvocation']:c[cmd]+=1
   if hp[0]<end[0]:c['restored']+=end[0]-hp[0];c['heal.'+cmd]+=end[0]-hp[0]
   if hp[0]>end[0]:c['lost']+=hp[0]-end[0];c['drops']+=end[0]==0
  for decision in main:
   if decision['Actor'].startswith('camp.party.') and decision['ActionUnspent']=='1':c['unused.'+decision['Actor'].split('.')[-1]]+=1
  for i,row in enumerate(stream):
   if row['Command']=='RespondOverwatch' and row['Attacker']==tm.S and row['Roll']:
    c['watch']+=1
    c['after.'+stream[i-1]['Command']]+=1
  for row in defenses:
   if row['Attacker'] and int(row['HPBefore'])>0:
    c['standing']+=1;c['pincer']+=row['Pincer']=='True'
    if row['Pincer']=='True':c['pincerHPLoss']+=int(row['Loss'])
  lives=(f/f'seed{n}.tsv').read_text().splitlines()[-2]
  c['dead']=int('paladin:0:dead' in lives)
  c['victory']=int('Victory' in (f/f'seed{n}.tsv').read_text().splitlines()[-1])
  c['rounds']=int((f/f'seed{n}.tsv').read_text().splitlines()[-1].split()[-1]);c['pUp']=int(end[0]>0)
  c['heroesUp']=sum(a>0 for a in end)
  c['clericEndRP']=int(main[-1]['ClericRP'] or 0)
  ctr.update(c); tab[n]={'HP':end,'outcome':lives,'metrics':dict(c)}
 return {'totals':dict(ctr),'seeds':tab}
def measure(folder):
 out=cohort(folder)
 g=tm.arm(folder,seeds)['totals']
 out['thief']={k:g[k] for k in ('coatings','hits','attacks','backstabHits','postRoundOneSneakHits','unseenSneakHits','isolatedPostGroupHits','isolatedPostGroupHPLoss','actionUnspent','liveHPLoss','thiefLost')}
 return out


def position_evidence(folder):
    per_seed={}
    overall=Counter()
    for seed in seeds:
        f=next(folder.glob('*-'+str(seed)))
        journal=read(f/f'seed{seed}.tsv',4)
        actions=read(f/'thief.tsv')[124:]
        assert len(journal)==len(actions)
        counter=Counter()
        advances=[]
        wounds=[]
        last=None
        for idx,(r,cmd) in enumerate(zip(actions,journal)):
            assert r['Revision']==cmd['Revision'] and r['Command']==cmd['Command']
            actor,kind=r['Actor'],r['Command']
            before,after=tm.point(r['HP0']),tm.point(r['HP1'])
            # Time exposed runs to next Thief command or battle end.
            if actor==tm.T:
                last=None
            if last is not None:
                last['lost']+=max(0,before[2]-after[2])
                last['dropped']+=int(before[2]>0 and after[2]==0)
            if actor==tm.P and kind=='Disengage':
                seq=journal[idx:idx+5]
                assert seq[1]['Command']=='TacticalStep' and seq[1]['Actor']==tm.P
                assert before[0]<=(24 if f.name.startswith('b2-') else 20) and int(cmd['ClericRP'])>=2
                advances.append(dict(revision=r['Revision'],round=cmd['Round'],hp=before[0],clericRP=int(cmd['ClericRP']),start=cmd['Position'],to=seq[1]['Position'],next=seq[2]['Command']))
                counter['disengages']+=1
            if actor==tm.T and kind=='EndRegularTurn' and before[2]>0:
                positions={a:tm.point(p) for a,p in tm.items(r['Targets'])}
                at=positions[tm.T]
                enemies=[p for a,p in positions.items() if a.startswith('camp.deep-dwarf.')]
                others=[positions[a] for a in (tm.P,tm.S,tm.C) if a in positions]
                far=all(tm.dist(at,p)>2 for p in others)
                melee=any(tm.dist(at,p)<=1 for p in enemies)
                if before[2]<=17:
                    last=dict(revision=r['Revision'],round=r['Round'],hp=before[2],cell=at,far=far,melee=melee,lost=0,dropped=0)
                    wounds.append(last)
            if actor==tm.T and kind=='UseCunningMovement' and 0<before[2]<=17:
                positions={a:tm.point(p) for a,p in tm.items(r['Targets'])}
                enemies=[p for a,p in positions.items() if a.startswith('camp.deep-dwarf.')]
                def contacts(cell):
                    return sum(tm.dist(tm.point(cell),p)<=1 for p in enemies)
                counter['woundedCunning']+=1
                counter['woundedCunningShedContacts']+=int(contacts(r['T1'])<contacts(r['T0']))
            if actor in [tm.P,tm.C,tm.S,tm.T]:
                counter[actor.split('.')[-1]+'.'+kind]+=1
        for x in wounds:
            counter['woundedEnds']+=1
            for k,active in [('woundedFar',x['far']),('woundedFarMelee',x['far'] and x['melee']),('woundedNear',not x['far'])]:
                if active:
                    counter[k]+=1
                    counter[k+'Loss']+=x['lost']
                    counter[k+'Drops']+=x['dropped']
        overall.update(counter)
        per_seed[seed]=dict(disengages=advances,woundedTurnEnds=wounds,counts=dict(counter))
    return dict(overall=dict(overall),perSeed=per_seed)

if __name__=='__main__':
    for filename,measure_arm in [('comparison',measure),('positioning',position_evidence)]:
        expected=json.loads((driver.parent/(filename+'.json')).read_text(encoding='utf8'))
        data={arm:measure_arm(driver.parent/'traces'/arm) for arm in ('Shelter','Unity')}
        if json.loads(json.dumps(data))!=expected:
            raise ValueError('Mismatch in '+filename)
        print(filename, 'matches retained traces')
