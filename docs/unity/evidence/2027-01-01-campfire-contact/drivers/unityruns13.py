"""Inventory of retained isolated Play Mode runs. Never writes to a trial folder."""
from pathlib import Path
import hashlib,json,sys,re
r=Path(__file__).resolve().parent
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
snapshot=lambda p:json.loads(p.read_text(encoding='utf-8-sig'))
def digest(paths):return hashlib.sha256(''.join(f'{k}\t{v}\n'for k,v in sorted(paths.items())).encode('ascii')).hexdigest()
base=snapshot(r/'unity-runs-l3.json')['runs']
candidate=sys.argv[1]
layers={};runs={}
def add(name,steps):
 files={};manifests={}
 for src in dict.fromkeys(['r0','r3','q3','s1','j1','k2','l3']+steps):
  folder=r/(src+'Source')
  manifest=folder/'source.json'
  if src not in layers:
   layers[src]=snapshot(manifest)
   for path,expected in layers[src].items():assert sha(folder/path)==expected,path
   if re.fullmatch('m[0-9]+',src):
    assert sha(r.parent/'glide'/src/'source.json')==sha(manifest),src
  files.update(layers[src]);manifests[src]=sha(manifest)
 if name in base:assert digest(files)==base[name]['composedDigest'] and manifests==base[name]['overlays']
 package={k:v for k,v in files.items()if k.endswith('.cs')}
 d=r/name
 if not (d/'play.txt').exists():return
 driver=next(d.glob('*Probe.cs.txt'));key=driver.name.split('Probe.')[0]
 launch=r/('runMeasure13.ps1' if name.endswith('Measure')else'run'+key+'.ps1')
 fields=[f for f in d.iterdir()if f.is_file() and f.suffix in ('.txt','.tsv','.ddsave','.json','.log','.jpg')]+[launch]
 if name in base:
  assert all(base[name]['sha256'][p.name]==sha(p)for p in fields),name
 else:
  assert sha(driver)==sha(r/driver.name)
 text=(d/'play.txt').read_text()
 runs[name]=dict(overlays=manifests,composedDigest=digest(files),count=len(files),csCount=len(package),composedCsDigest=digest(package),driver=driver.name,
  completed='END OF PROBE'in text,passes=text.count(' PASS '),issues=[s for s in text.splitlines()if ' FAIL 'in s or' ERROR 'in s],
  sha256={p.name:sha(p)for p in fields})
 print(name,digest(package)[:12],runs[name]['completed'],runs[name]['passes'],len(runs[name]['issues']))
for key in ('l3','l3fight'):add(key,[])
hostFile=r/('ABBA-'+candidate+'-paired.json')
if hostFile.exists():
 for item in snapshot(hostFile):
  add(item['Name'],[item['Side']])
for n in range(1,int(candidate[1:])+1):
 src='m'+str(n)
 if (r/(src+'Source')).exists():add(src,[src])
 if src!=candidate:
  for suffix in ('ordinary','fight','Measure'):
   if (r/(src+suffix)).is_dir():add(src+suffix,[src])
add(candidate+'fight',[candidate])
if (r/(candidate+'Payout')).is_dir():
 add(candidate+'Payout',[candidate,candidate+'Payment'])
if (r/(candidate+'Launch')).is_dir():
 add(candidate+'Launch',[candidate,candidate+'Start'])
for key in ('l3',candidate):
 if (r/(key+'Measure')).is_dir():add(key+'Measure',[key])
 if (r/(key+'ordinary')).is_dir():add(key+'ordinary',[key])
 held=key+'Held'
 if (r/(held+'Source')).is_dir():add(key+'Control',[key,held])
scripts=[p for p in r.iterdir()if p.is_file()and re.fullmatch(r'[a-z]+13\.(py|ps1|inc)',p.name)]
reports=[r/('comparison-'+candidate+'.json'),r/('movement-'+candidate+'.json'),r/('paths-'+candidate+'.json'),r/('intervals-'+candidate+'fight.json'),r/('comparison-'+candidate+'fight.json'),r/'fractions12.tsv',r/'Step.patch.txt',r/'Clash.patch.txt',r/'cold-stage.tsv',r/('control-'+candidate+'Control.json'),r/('ordinary-'+candidate+'.json'),r/('contact-'+candidate+'.json'),r/('contact-'+candidate+'ordinary.json'),r/('contact-'+candidate+'fight.json'),r/'unity-runs-l3.json',r/'fractions12.ps1',r/'l3HeldSource/held.patch.txt',r/(candidate+'HeldSource')/'held.patch.txt']
reports += [r/('crossings-'+candidate+'fight.json'),r/'chord-l3fight.json',r/'paid-l3fight.json',r/'response-l3paired4.json',r/'contact-l3paired4.json',r/'response-m4ordinary.json',r/'contact-m4ordinary.json',hostFile,r/('paired-'+candidate+'.json'),r/('payout-'+candidate+'.json'),r/(candidate+'PaymentSource')/'payout.patch.txt',r/'Glide.patch.txt',r/'prefix13.tsv',r/('paid-'+candidate+'fight.json'),r/'paid-l3fight.tsv',r/('paid-'+candidate+'fight.tsv'),r/('launch-'+candidate+'.json'),r/(candidate+'StartSource')/'launch.patch.txt',r/('response-'+candidate+'.json'),r/('response-'+candidate+'ordinary.json'),r/('flow-'+candidate+'fight.json'),r/'measure-l3.json', r/('measure-'+candidate+'.json')]
for idx in range(1,int(candidate[1:])):
 name='m'+str(idx)
 if name in runs:
  for stem in ('comparison','movement','paths','contact','response'):
   reports.append(r/(stem+'-'+name+'.json'))
  for stem in ('comparison','intervals','contact','flow'):
   reports.append(r/(stem+'-'+name+'fight.json'))
  for stem in ('response','contact'):reports.append(r/(stem+'-'+name+'ordinary.json'))
  reports.append(r/('ordinary-'+name+'.json'))
  reports.append(r/('measure-'+name+'.json'))
if hostFile.exists():
 for item in snapshot(hostFile):
  a,b=item['Side']+'ordinary',item['Name']
  assert runs[a]['composedDigest']==runs[b]['composedDigest']
  assert runs[a]['sha256']['OrdinaryProbe.cs.txt']==runs[b]['sha256']['OrdinaryProbe.cs.txt']
  assert runs[b]['completed'] and runs[b]['passes']==17 and not runs[b]['issues']
for key in ('','Control','ordinary','fight'):
 a,b='l3'+key,candidate+key
 if b in runs:
  left,right=runs[a],runs[b]
  if key=='fight' and right['driver']=='GlideProbe.cs.txt':
   old=(r/a/left['driver']).read_text()
   new=(r/b/right['driver']).read_text().replace(r'\tpaidRevision','').replace(r'\t{lastPaidRevision}','')
   assert old==new,b
  else:assert left['driver']==right['driver'] and left['sha256'][left['driver']]==right['sha256'][right['driver']],b
  assert left['completed']==right['completed'] and not right['issues'] and left['passes']==right['passes'],b
data=dict(editor='6000.3.28f1',seed=1,control='l3',candidate=candidate,runs=runs,scripts={p.name:sha(p)for p in scripts},reports={p.relative_to(r).as_posix():sha(p)for p in reports if p.exists()},notes=[
 'Isolated hidden D3D11 Editor, fresh product and seed per run. Composed digests use sorted path TAB lowercase SHA-256 LF. The base is the exact retained L3 (Build12) source. Additional source overlays are independent per release. The isolated driver is an extra script.',
 'No movement or battle instrumentation in the frozen shipping sources. The timed Step and ordinary drivers are unchanged. The final Glide fight probe differs from Clash by adding one paidRevision column to the raw TSV, using the existing world field lastPaidRevision. Step checks normal routes, Escape, right click during queued Auto, interruptions and post-timing photos. Clash requires an exact r124 prepared miss, no bonus damage and a Bloodleech attempt, one Resume, two manual responses and 508 commits. Terminal save, strict replay and replay from fresh receipt commands plus StepEnemy decisions must match.',
 'The rendered path audit uses all samples and fractional movement authority from fresh replay of byte-identical K2 staging receipts. Any new excess or missed corner greater than 0.001 is rejected independently of the driver endpoint check.',
 'The ordinary timing repeats retain the original eight-lane driver prefix only. The representative baseline comes from the retained L3 trial. Control trials are untimed. They hold one tactical worker immediately after paid-state publication and deliberately invoke Synchronize at the old HUD revision to reproduce the r141/r142 race. The hooks do not alter simulation results and are inactive for visibility and Interpose trials. The reported baseline and candidate control results are separate from ordinary movement and fight runs.',
 'The optional Measure trial runs the same Ordinary probe with built-in -campfireTiming logging enabled. Separate diagnostic only. Its samples are excluded from all representative starts or contacts. The control L3 diagnostic partially overlapped a native timing job.',
 'The candidate-only launch diagnostic gates the first BeginWorldStep execution before SubmitPlayer. One variant injects a stale command revision while the other issues a real Auto Party request and right click. Neither the gate nor the stale input is present in the ordinary or fight trials.',
 'In the additional Payout diagnostic, fresh opening plus the first 28 combat receipts copied as IDs and checked against options recreate the legal r150 Cleric command. The two controlled variants stop Auto before and after consumption of the privately committed r151 step. The worker is held before and after making the paid handoff available. These hooks do not run in the full fight.',
 'A subsequent interleaved A/B/B/A check uses fresh Ordinary driver invocations on L3 and the candidate. Each repeated process uses the same isolated project and an empty product. Host details and before/after CPU observations are retained separately. The re-opened Process handle did not return an OS exit status. Pass status requires 17 captured PASS lines, END OF PROBE, no fails or errors, and independent checks on saved bytes, route distances and payment.',
 'Opportunity setup uses a fresh legal Infiltration adaptation of CampfireInterposeOpportunityCases, including deliberately held first-round turns, a strict roundtrip of that new session and direct HUD acceptance and decline branches. No old saved game is used to start any trial.'])
(r/('unity-runs-'+candidate+'.json')).write_text(json.dumps(data,indent=2)+'\n')
