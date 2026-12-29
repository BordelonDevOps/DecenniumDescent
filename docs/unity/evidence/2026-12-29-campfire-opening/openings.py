import csv, hashlib, json, re, pathlib, sys
root=pathlib.Path(__file__).resolve().parent
base=root.parent/'roles'/'FreshCombat'
summary=[]
def digest(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def metrics(p,seed):
    raw=p.read_text(encoding="utf-8-sig").splitlines()
    rows=list(csv.DictReader([raw[4]]+[r for r in raw if re.match(r'^\d+\t',r)],delimiter='\t'))
    assert len(rows)==int(rows[-1]['Revision'])-124
    window=[r for r in rows if r['Round']=='1']
    changes=[(k,int(a)-int(b)) for r in window for k,a,b in re.findall(r'(camp.deep-dwarf.\d+) (\d+)>(\d+)',r['HP'])]
    attacks=[{k:r[k] for k in ['Revision','Actor','Command','Target','HP','Roll','Forecast','RangedOrSpell']} for r in window if r['Actor'].startswith('camp.party.') and (r['Roll'] or r['RangedOrSpell'] or r['HP'] or r['Command']=='SuppressionFire')]
    standings={k:int(h) for k,h in re.findall(r'camp.party.(\w+):(\d+):',raw[-2])}
    assert len(standings)==4
    return dict(seed=seed, sha256=digest(p), round1EnemyHpLost=sum(d for _,d in changes),attacks=attacks,party=standings,standing=sum(h>0 for h in standings.values()),end=raw[-1],commands=len(rows))
for seed in (1,2,3,4,9,14,19,816):
    now=base/'Sight01'/f'd1-{seed}'
    old=base/'Corrected'/f'd1-{seed}'
    prior=metrics(old/f'seed{seed}.tsv',seed)
    if not (now/'sealed.json').exists(): print(seed,'prior',prior['round1EnemyHpLost'],'waiting');continue
    for label in ('genesis','opening'):
        name=f'seed{seed}.{label}.ddsave'
        assert digest(old/name)==digest(now/name)
    new=metrics(now/f'seed{seed}.tsv',seed)
    print(seed,prior['round1EnemyHpLost'],'->',new['round1EnemyHpLost'],new['end'],new['standing'])
    summary.append(dict(prior=prior,updated=new))
if len(summary)==8:
    data={'pairs':summary}
    for version in ('prior','updated'):
        data[version]={k:sum(r[version][k] for r in summary) for k in ('round1EnemyHpLost','standing','commands')}
        data[version]['wins']=sum(r[version]['end'].startswith('Victory') for r in summary)
        print(version,data[version])
    (root/'openings.json').write_text(json.dumps(data,indent=2),encoding='utf-8')
