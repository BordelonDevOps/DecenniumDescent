"""Compare independent Unity Editor and native encounters without opening a game."""
from pathlib import Path
import csv, hashlib, json, re, sys
root = Path(__file__).resolve().parent
seeds = (1,2,3,4,9,14,19,816)
def load(path): return json.loads(path.read_text(encoding="utf-8-sig"))
def digest(path): return hashlib.sha256(path.read_bytes()).hexdigest().upper()
def require(condition, where):
    if not condition: raise RuntimeError(str(where))
def combat(folder,seed):
    return (folder / f'seed{seed}.tsv').read_text(encoding="utf-8-sig").splitlines()
def moves(rows): return [r for r in rows if re.match(r"^\d+\t",r)]
def proof(folder,seed):
    birth=load(folder/'genesis.json')
    end=load(folder/'finished.json')
    run=load(folder/'launch.json')
    seal=load(folder/'sealed.json')
    require(run['pid']==birth['processId']==end['pid']==seal['pid'],folder)
    require(birth['revision']==birth['receipts']==0 and birth['rng']==birth['seed']==seed==end['seed']
        and birth['fresh'] and birth['emptyCache'] and birth['emptySave'] and birth['preferencesDisabled']
        and birth['arm']=='d1' and not birth['encounter'] and end['oneSession'] and end['finished'],folder)
    require(all(digest(folder/name)==h.upper() for name,h in seal['sha256'].items()),folder)
    logs=(folder/'play.txt').read_text()
    require('PASS finished' in logs and 'FAIL' not in logs, folder)
    return dict(pid=run['pid'],product=birth['product'],version=birth['unity'],seed=seed,
        round=end['round'],outcome=end['outcome'],revision=end['revision'],rng=end['rng'],
        files={name:h for name,h in seal['sha256'].items() if name.endswith(('.jpg','.tsv','.ddsave','.txt','.log'))},
        assemblies=load(folder/'assemblies.json'))
records=[]; ids=set(); products=set()
for seed in seeds:
    tag=f'd1-{seed}'
    base=root.parent/'ward/FreshCombat/RolesBaseline'/tag
    old=root.parent/'ward/FreshCombat/Unity'/tag
    after=root/'FreshCombat/Unity'/tag
    prior=root/'FreshCombat/Trial1'/tag
    if not (after/'sealed.json').exists() and '--partial' in sys.argv:continue
    row=dict(seed=seed,baseline=proof(base,seed),candidate=proof(after,seed))
    for p in (row['baseline'],row['candidate']):
        require(p['pid'] not in ids and p['product'] not in products,tag)
        ids.add(p['pid']); products.add(p['product'])
    for outgoing,comparison in ((base,old),(after,prior)):
        a,b=combat(outgoing,seed),combat(comparison,seed)
        require(moves(a)==moves(b),(tag,outgoing,'trace'))
        for part in ('genesis','opening','terminal'):
            f=f'seed{seed}.{part}.ddsave'
            require(digest(outgoing/f)==digest(comparison/f),(tag,outgoing,part))
            if part!='terminal':require(digest(base/f)==digest(after/f),(tag,'unmatched setup',part))
    info=(after/'play.txt').read_text()
    row['ui']=[x.split('Z ',1)[-1].strip() for x in info.splitlines() if any(s in x for s in ('Bounds ','Shield Shield','Ward aim'))]
    row['controls']=sum(int(x) for x in re.findall(r'Bounds .+? w\d+ (\d+) unavailable',info))
    row['issues']=[x for x in row['ui'] if 'False' in x or re.search('unavailable [1-9]',x)]
    row['baselineSteps']=len(moves(combat(base,seed)))
    row['candidateSteps']=len(moves(combat(after,seed)))
    print(seed,'baseline',row['baseline']['outcome'],'final',row['candidate']['outcome'],row['controls'],'buttons',row['issues'])
    records.append(row)
if '--partial' in sys.argv:sys.exit()
require(len(records)==8,'seeds')
out=dict(seeds=records,revisionZero=True,distinctProducts=len(products),distinctPids=len(ids),
    sameGenesisAndOpening=True,baselineMatchesAcceptedTrace=True,candidateMatchesPrototypeTrace=True,
    candidateMatchesNativeBytes=True,baselineSteps=sum(x['baselineSteps'] for x in records),
    candidateSteps=sum(x['candidateSteps'] for x in records),checked=sum(x['controls'] for x in records))
require(not any(x['issues'] for x in records),'control failure')
strict=list(csv.DictReader((root/'offline/strict.tsv').read_text(encoding='utf-8-sig').splitlines(),delimiter='\t'))
require(len(strict)==48 and all(r['BeforeSha256']==r['StrictSha256'] for r in strict),'replay')
out['offlineStrictReplays']=len(strict)
out['offlineVerifiedCommands']=sum(int(r['RowsChecked']) for r in strict)
require(out['offlineVerifiedCommands']==out['candidateSteps']+out['baselineSteps'],'receipt coverage')
(root/'evidence.json').write_text(json.dumps(out,indent=2)+'\n')
