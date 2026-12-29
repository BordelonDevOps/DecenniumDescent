from pathlib import Path
import subprocess,hashlib,shutil,json,sys,csv,collections,zipfile,datetime
z=Path(__file__).resolve().parent
root=z.parents[1]
src=root/'com.decennium.foundation'
def js(f):return json.loads(f.read_text(encoding='utf-8-sig'))
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
def store(f,val):f.write_text(json.dumps(val,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
sets={'baseline':z.parent/'roles/FreshCombat/Sight01','spending':z/'FreshCombat/Spend','position':z/'Position','candidate':z/'FreshCombat/Final'}
def audit(out):
 processes=set()
 output=[]
 for seed in (1,2,3,4,9,14,19,816):
  key=None
  for label,where in sets.items():
   profile='m1' if label=='candidate' else 'd1'
   path=where/f'{profile}-{seed}'
   genesis=js(path/'genesis.json')
   end=js(path/'finished.json')
   sealed=js(path/'sealed.json')
   unity=label!='position'
   engine='Editor Play Mode' if unity else 'PowerShell Roslyn'
   profile_id=genesis['profile']
   assert genesis['seed']==seed==end['seed']==genesis['rng'] and genesis['revision']==genesis['receipts']==0
   assert not genesis['combat'] and not genesis['encounter']
   assert profile_id.startswith('TEST_ONLY.campfire-finish-v1-'+profile+'-')
   assert end['pid']==genesis['processId']==sealed['pid'] and end['outcome'] in ('Victory','Defeat')
   record=dict(set=label,seed=seed,engine=engine,profile=profile_id,pid=end['pid'],round=end['round'],outcome=end['outcome'],revision=end['revision'],rng=end['rng'],start=genesis['startedUtc'],end=end['endedUtc'])
   if unity:
    launch=js(path/'launch.json')
    assert launch['pid']==end['pid'] and genesis['product']==launch['product'] and genesis['product'] not in processes
    processes.add(genesis['product'])
    assert genesis['fresh'] and genesis['emptyCache'] and genesis['emptySave'] and genesis['preferencesDisabled']
    assert end['finished'] and end['oneSession']
    assert 'PASS finished' in (path/'play.txt').read_text()
    driver=z/('MedicTrial.cs.txt' if profile=='m1' else 'ColdPlayTrial.cs.txt')
    assert sha(driver)==launch['sha256']['ColdPlayTrial.cs'].lower()
    assert sha(z/'cold-stage.tsv')==launch['sha256']['cold-stage.tsv'].lower()
    record.update(unity=genesis['unity'],product=genesis['product'],driverSha=sha(driver),fresh=genesis['fresh'],oneSession=True,emptySave=True,emptyCache=True,preferencesDisabled=True,assemblies=js(path/'assemblies.json'))
   else:
    assert genesis['canonicalEqual'] and genesis['driverSha256'].lower()==sha(z/'cold-driver.cs.txt')
    record.update(assemblies=genesis['dlls'],driverSha=sha(z/'cold-driver.cs.txt'))
   record['sha256']={}
   for file in [f'seed{seed}.{k}.ddsave' for k in ('genesis','opening','terminal')]+[f'seed{seed}.tsv','genesis.json','finished.json']+(['play.txt','assemblies.json','launch.json'] if unity else []):
    actual=sha(path/file)
    assert actual==sealed['sha256'][file].lower(), (label,seed,file)
    record['sha256'][file]=actual
   trace=path/f'seed{seed}.tsv'
   lines=trace.read_text(encoding='utf-8-sig').splitlines()
   assert lines[0]==profile_id and lines[3].startswith('opening-key ') and lines[2].startswith('opening r124 ')
   if key==None:key=lines[3]
   assert key==lines[3],(seed,label)
   record['openingKey']=key.split()[1]
   if label!='candidate':
    for k in ('genesis','opening'):
     fn=f'seed{seed}.{k}.ddsave'
     assert sha(path/fn)==sha(sets['baseline']/f'd1-{seed}'/fn)
   rows=list(csv.DictReader([r for r in lines[4:] if r.startswith('Revision') or (r and r[0].isdigit())],delimiter='\t'))
   assert len(rows)==end['revision']-124 and int(rows[-1]['RNG'])==end['rng']
   assert all(int(r['Revision'])==i+125 for i,r in enumerate(rows))
   output.append(record)
   dest=out/'traces'/label
   dest.mkdir(exist_ok=True,parents=True)
   shutil.copyfile(trace,dest/trace.name)
   if unity and label!='baseline':shutil.copyfile(path/'play.txt',dest/f'seed{seed}.txt')
 store(out/'runs.json',output)
if __name__=='__main__': audit(z/'proof')
