"""Recompute party outcomes from the retained accepted x1 and trial y1 TSVs. No save reader or game state mutation."""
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

def report(root):
 return {label:measure(root/'traces'/label) for label in ('Prior','Unity')}
if __name__=='__main__':
 root=driver.parent
 data=report(root)
 expected=json.loads((root/'comparison.json').read_text(encoding='utf8'))
 assert json.loads(json.dumps(data))==expected
 for arm,stats in data.items():
  print(arm,stats['totals'],stats['thief'])
