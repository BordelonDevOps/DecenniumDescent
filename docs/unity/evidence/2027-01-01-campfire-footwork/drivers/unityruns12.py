"""Inventory of retained isolated Play Mode runs. Never writes to a trial folder."""
from pathlib import Path
import hashlib,json,sys,re
r=Path(__file__).resolve().parent
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
snapshot=lambda p:json.loads(p.read_text(encoding='utf-8-sig'))
def digest(paths):return hashlib.sha256(''.join(f'{k}\t{v}\n'for k,v in sorted(paths.items())).encode('ascii')).hexdigest()
base=snapshot(r/'unity-runs-k2.json')['runs']['k2']
candidate=sys.argv[1]
layers={};runs={}
def add(name,steps):
 files={};manifests={}
 for src in dict.fromkeys(['r0','r3','q3','s1','j1','k2']+steps):
  folder=r/(src+'Source')
  manifest=folder/'source.json'
  if src not in layers:
   layers[src]=snapshot(manifest)
   for path,expected in layers[src].items():assert sha(folder/path)==expected,path
   if re.fullmatch('l[0-9]+',src):
    assert sha(r.parent/'footwork'/src/'source.json')==sha(manifest),src
  files.update(layers[src]);manifests[src]=sha(manifest)
 if name=='k2':assert digest(files)==base['composedDigest'] and manifests==base['overlays']
 package={k:v for k,v in files.items()if k.endswith('.cs')}
 d=r/name
 if not (d/'play.txt').exists():return
 driver=next(d.glob('*Probe.cs.txt'));key=driver.name.split('Probe.')[0]
 launch=r/('run'+key+'.ps1')
 fields=[f for f in d.iterdir()if f.is_file() and f.suffix in ('.txt','.tsv','.ddsave','.json','.log','.jpg')]+[launch]
 if name in ('k2','k2fight'):
  assert sha(driver)==base['trials'][name]['hashes'][driver.name]
 else:
  assert sha(driver)==sha(r/driver.name)
 text=(d/'play.txt').read_text()
 runs[name]=dict(overlays=manifests,composedDigest=digest(files),count=len(files),csCount=len(package),composedCsDigest=digest(package),driver=driver.name,
  completed='END OF PROBE'in text,passes=text.count(' PASS '),issues=[s for s in text.splitlines()if ' FAIL 'in s or' ERROR 'in s],
  sha256={p.name:sha(p)for p in fields})
 print(name,digest(package)[:12],runs[name]['completed'],runs[name]['passes'],len(runs[name]['issues']))
for key in ('k2','k2fight'):add(key,[])
for n in range(1,int(candidate[1:])+1):
 src='l'+str(n)
 if (r/(src+'Source')).exists():add(src,[src])
add(candidate+'fight',[candidate])
for key in ('k2',candidate):
 if (r/(key+'ordinary')).is_dir():add(key+'ordinary',[key])
 held=key+'Held'
 if (r/(held+'Source')).is_dir():add(key+'Control',[key,held])
scripts=[p for p in r.iterdir()if p.is_file()and re.fullmatch(r'[a-z]+12\.(py|ps1|inc)',p.name)]
reports=[r/('comparison-'+candidate+'.json'),r/('movement-'+candidate+'.json'),r/('paths-'+candidate+'.json'),r/('intervals-'+candidate+'fight.json'),r/('comparison-'+candidate+'fight.json'),r/'fractions12.tsv',r/'Step.patch.txt',r/'Clash.patch.txt',r/'cold-stage.tsv',r/('control-'+candidate+'Control.json'),r/('ordinary-'+candidate+'.json')]
data=dict(editor='6000.3.28f1',seed=1,control='k2',candidate=candidate,runs=runs,scripts={p.name:sha(p)for p in scripts},reports={p.name:sha(p)for p in reports if p.exists()},notes=[
 'Isolated hidden D3D11 Editor, fresh product and seed per run. Composed digests use sorted path TAB lowercase SHA-256 LF. The base is the exact retained K2 (Build11) source. Additional source overlays are independent per release. The isolated driver is an extra script.',
 'No movement or battle instrumentation in the frozen shipping sources. The Step driver uses the K2 timed procedure and adds four post-timing images of a Thief turn. K2fight completed both replay checks but failed the erroneous hit requirement. Clash preserves the timed loop, corrects the seed 1 miss check and verifies its command, damage and RNG during independent replay.',
 'The rendered path audit uses all samples and fractional movement authority from fresh replay of byte-identical K2 staging receipts. L1 showed a 4.30-world excess on one paid tactical edge despite passing the endpoint checks. Retain this pilot as a failure.',
 'The ordinary timing repeats retain the original eight-lane driver prefix only. These run after controls and CPU build tests. Control trials are untimed. They hold one tactical worker immediately after paid-state publication and deliberately invoke Synchronize at the old HUD revision to reproduce the r141/r142 race. The hooks do not alter simulation results and are inactive for visibility and Interpose trials. The reported baseline and candidate control results are separate from ordinary movement and fight runs.',
 'Opportunity setup uses a fresh legal Infiltration adaptation of CampfireInterposeOpportunityCases, including deliberately held first-round turns, a strict roundtrip of that new session and direct HUD acceptance and decline branches. No old saved game is used to start any trial.'])
(r/('unity-runs-'+candidate+'.json')).write_text(json.dumps(data,indent=2)+'\n')
