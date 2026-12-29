from pathlib import Path
import csv,sys,re,json,hashlib,statistics,collections
root=Path(__file__).resolve().parent
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def report(group):
 d=root/group
 data=[]
 for seed in (1,2,3,4,9,14,19,816):
  files=list(d.glob(f'*/seed{seed}.tsv'))
  if not files: continue
  p=files[0]
  ls=p.read_text(encoding='utf-8-sig').splitlines()
  if not ls or not ls[-1].startswith(('Victory','Defeat')):continue
  rows=list(csv.DictReader([ls[4]]+[r for r in ls[5:] if re.match(r'^\d+\t',r)],delimiter='\t'))
  lives={i:int(n) for i,n in re.findall(r'camp.party.(\w+):(\d+):',ls[-2])}
  assert len(lives)==4 and int(rows[0]['Revision'])==125
  cleric='camp.party.cleric'
  mine=[r for r in rows if r['Actor']==cleric];cmds=collections.Counter(r['Command'] for r in mine)
  idle=[r for r in mine if r['Command']=='EndRegularTurn' and r['ActionUnspent']=='1']
  health=collections.Counter();recoveries=0
  for row in mine:
   for actor,x,y in re.findall(r'camp.party.(\w+) (\d+)>(\d+)',row['HP']):
    if int(y)>int(x):
     health[actor]+=int(y)-int(x)
     if int(x)==0:recoveries+=1
  entry=dict(seed=seed,outcome=ls[-1].split()[0],round=int(ls[-1].split()[-1]),standing=sum(hp>0 for hp in lives.values()),clericStanding=lives['cleric']>0,
     hp=lives,healed=sum(health.values()),byTarget=health,uses=cmds,idle=len(idle),idleWithResources=sum(int(r['ClericRP'])+int(r['Conviction'])>0 for r in idle),
     rpLeft=int(rows[-1]['ClericRP']),convictionLeft=int(rows[-1]['Conviction']),empty=next((int(r['Round']) for r in rows if r['ClericRP']=='0'),None),
     stabilized=cmds['CastSpareTheDying']+cmds['UseTraumaResponse'],recovered=recoveries,revision=int(rows[-1]['Revision']),rng=rows[-1]['RNG'],
     opening=ls[2],openingKey=ls[3],traceSha=digest(p),terminalSha=digest(p.parent/f'seed{seed}.terminal.ddsave'))
  print(seed,entry['outcome'][0]+str(entry['round']),entry['standing'],lives['cleric'],entry['healed'],entry['empty'],len(idle),cmds['TacticalStep'],cmds['UseTraumaResponse'])
  data.append(entry)
 if not data:return
 total={k:sum(v[k] for v in data) for k in ['standing','clericStanding','healed','idle','idleWithResources','stabilized','recovered','rpLeft','convictionLeft']}
 total.update(wins=sum(v['outcome']=='Victory' for v in data),partyHP=sum(sum(v['hp'].values()) for v in data),
  medianExhaustion=statistics.median([v['empty'] for v in data if v['empty']!=None]) if any(v['empty'] for v in data) else None)
 print(group,total)
 out=dict(group=group,total=total,uses=sum((v['uses'] for v in data),collections.Counter()),seeds=data)
 if len(data)==8:
  (root/(d.name+'.json')).write_text(json.dumps(out,indent=2))
for g in sys.argv[1:]:report(g)