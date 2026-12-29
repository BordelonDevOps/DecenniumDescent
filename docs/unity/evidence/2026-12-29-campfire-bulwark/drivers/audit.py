from pathlib import Path as P
import csv,re,hashlib,json,collections,sys
q=P(__file__).resolve().parent
def read(x):return x.read_text(encoding='utf-8-sig')
def data(x):return json.loads(read(x))
def sha(x):return hashlib.sha256(x.read_bytes()).hexdigest()
def dump(x,j):x.write_text(json.dumps(j,indent=2)+'\n',encoding='utf8')
seeds=[1,2,3,4,9,14,19,816]
arms={'Prior':('Prior','m1'),'Position':('Position','b1'),'Unity':('FreshCombat/Final','b1'),'Explore':('Explore','b1')}
def trial(arm,i):
 folder,prefix=arms[arm]
 return q/folder/f'{prefix}-{i}'
def analyze(arm,i):
 d=trial(arm,i)
 a=data(d/'finished.json')
 seal=data(d/'sealed.json')
 assert a['seed']==i
 trace=read(d/f'seed{i}.tsv').splitlines()
 key=next(x.split()[-1] for x in trace if x.startswith('opening-key '))
 assert key==next(x.split()[-1] for x in read(trial('Prior',i)/f'seed{i}.tsv').splitlines() if x.startswith('opening-key '))
 for k in ['genesis','opening','terminal']:
  name=f'seed{i}.{k}.ddsave'
  if arm=='Prior':assert sha(d/name)==sha(q.parent/'medic'/'FreshCombat'/'Final'/f'm1-{i}'/name),name
  if arm=='Unity':
   assert seal['sha256'][name].lower()==sha(d/name)
   if k!='terminal':assert sha(d/name)==sha(trial('Position',i)/name)
 first=next(t for t,x in enumerate(trace) if x.startswith('Revision\t'))
 rows=list(csv.DictReader([trace[first]]+[x for x in trace if re.match(r'^\d+\t',x)],delimiter='\t'))
 assert [int(x['Revision']) for x in rows]==list(range(125,a['revision']+1))
 hp={who:int(v) for who,v in re.findall(r'camp\.party\.(\w+):(\d+):',trace[-2])}
 assert len(hp)==4
 pal='camp.party.paladin'
 delta=[int(t)-int(s) for row in rows for s,t in re.findall(r'camp\.party\.paladin (\d+)>(\d+)',row['HP'])]
 assert sum(delta)==hp['paladin']-40
 de=list(csv.DictReader(read(d/'defense.tsv').splitlines(),delimiter='\t'))
 att=[x for x in de if x['Attacker']]
 counts=collections.Counter(x['Outcome'] for x in de)
 for x in att:
  if x['Outcome'] in ('BLOCK','GUARD'):
   effect=int(x['GuardBonus' if x['Outcome']=='GUARD' else 'ShieldBonus'])
   roll=int(x['Selected'])+int(x['Modifier'])
   assert x['VisibleDefense']=='True' and int(x['Loss'])==0 and int(x['EffectiveAC'])-effect<=roll<int(x['EffectiveAC'])
   assert x['Selected'] not in ('1','20') and x['Critical']=='False'
  assert not (x['Critical']=='True' and x['Outcome']!='HIT')
 pc=[x for x in rows if x['Actor']==pal]
 assert counts['PAID']==sum(x['Command']=='TakeGuard' for x in pc)
 cleric=[int(t)-int(s) for row in rows for s,t in re.findall(r'camp\.party\.cleric (\d+)>(\d+)',row['HP'])]
 assert sum(cleric)==hp['cleric']-35
 against=[x for x in rows if x['Target']=='camp.party.cleric' and x['Roll'].startswith('d20 ') and x['Actor'].startswith('camp.deep-dwarf.') and x['Command'] in ['AttackCreatureFeature','RespondOpportunityAttack']]
 return dict(seed=i,win=int(a['outcome']=='Victory'),rounds=a['round'],partyUp=sum(v>0 for v in hp.values()),partyHP=sum(hp.values()),paladinUp=int(hp['paladin']>0),hp=hp['paladin'],hpLost=-sum(v for v in delta if v<0),hpRestored=sum(v for v in delta if v>0),incoming=len(att),atZero=sum(int(x['HPBefore'])==0 for x in att),hits=counts['HIT'],criticals=sum(x['Critical']=='True' for x in att),miss=counts['MISS'],block=counts['BLOCK'],guard=counts['GUARD'],paid=counts['PAID'],spent=sum(x['GuardReady']=='True' for x in att),interposes=counts['INTERPOSE'],opportunity=sum(x['Opportunity']=='True' for x in att),geometricPincer=sum(x['Pincer']=='True' for x in att),strikes=sum(x['Command']=='AttackMeleeWeapon' for x in pc),clericHP=hp['cleric'],clericUp=int(hp['cleric']>0),clericLost=-sum(v for v in cleric if v<0),clericDirectRolls=len(against),coverRolls=sum(int(x['Cover'])!=0 for x in att),steps=sum(x['Command']=='TacticalStep' for x in pc),guardedStances=sum(x['Command']=='SelectCombatStance' and x['Stance']=='2' for x in pc))
if __name__=='__main__':
 report={}
 for arm in sys.argv[1:] or ['Prior','Position','Unity']:
  results=[analyze(arm,i) for i in seeds if (trial(arm,i)/'sealed.json').exists() and (trial('Prior',i)/'sealed.json').exists() and (arm!='Unity' or (trial('Position',i)/'sealed.json').exists())]
  if results:
   totals={k:sum(x[k] for x in results) for k in results[0] if k!='seed'}
   print(arm,len(results),totals)
   report[arm]=dict(results=results,totals=totals)
 if len(report)==3 and 'Unity' in report and all(len(x['results'])==8 for x in report.values()):dump(q/'summary.json',report)
