from pathlib import Path
import json,hashlib,sys
r=Path(__file__).resolve().parent
sha=lambda path:hashlib.sha256(path.read_bytes()).hexdigest()
def digest(rows):
 return hashlib.sha256(''.join(f'{k}\t{v}\n'for k,v in sorted(rows.items())).encode('ascii')).hexdigest()
def manifest(src):
 f=r/(src+'Source')/'source.json'
 return json.loads(f.read_text())
arms={}
for build,names in {'r3':['h0','r3','r3fight'],'q1':['h1'],'q3':['h3','q3','q3fight'],'p0':['p0'],'p1':['p1'],'p3':['p3'],'q3Edge':['q3Edge'],'q3Gate':['q3Gate']}.items():
 stack=['r0','r3']
 if build in ('q1','p1'):stack.append('q1')
 if build in ('q3','p3','q3Gate','q3Edge'):stack.append('q3')
 if build.startswith('p')or build.endswith('Gate')or build.endswith('Edge'):stack.append(build)
 files,owner={},{}
 for n in stack:
  layer=manifest(n)
  files.update(layer)
  owner.update({path:r/(n+'Source')/path for path in layer})
 assert len(files)==927
 if build=='q3':
  for path,expected in files.items():
   assert sha(owner[path])==expected
  # Hash the retained overlays. The active package can now contain a different later probe.
  assert set(p.relative_to(r).as_posix()for p in (r/'com.decennium.foundation').rglob('*.cs'))-set(files)=={'com.decennium.foundation/Laboratory/Unity/RelayProbe.cs'}
  assert sha(r/'q3fight/FightProbe.cs.txt')==sha(r/'FightProbe.cs.txt')
 rec=arms[build]=dict(stack=stack,overlayManifestSha256={n:sha(r/(n+'Source')/'source.json')for n in stack},composedCSharpFiles=len(files),sortedPathHashDigest=digest(files),run={})
 for name in names:
  p=r/name
  driver=next(p.glob('*Probe.cs.txt'))
  runfile='run'+driver.name.split('Probe')[0]+'.ps1'
  relevant=[driver,p/'play.txt',r/runfile]
  for e in ['frames.tsv','intervals.tsv','telemetry.tsv','tactical-events.tsv','events.tsv','worker.tsv','commits.tsv','views.tsv','opening.ddsave','terminal.ddsave','replay.ddsave','editor.log']:
   f=p/e
   if f.exists(): relevant.append(f)
  rec['run'][name]={p.name:sha(p)for p in relevant}
for a,b,c in [('r3','q3','Paid'),('r3fight','q3fight','Fight'),('h1','h3','Hud'),('p0','p3','Profile'),('p1','p3','Profile')]:
 assert sha(r/a/(c+'Probe.cs.txt'))==sha(r/b/(c+'Probe.cs.txt'))
meta=dict(editor='6000.3.28f1',seed=1,profile='Isolated hidden D3D11 Play Mode, 2 job workers, separate empty product on every run.',originalControl='9d237f55d011a938716ca56db15e9f66d121bee4',stagePlan=sha(r/'cold-stage.tsv'),notes=['Control composed from archived source plus six R3 file overlays. Each stack is applied in order. Sorted digest is SHA256 over UTF-8 rows path TAB lower-case hex-SHA256 LF sorted by path.','The extra RelayProbe.cs in the isolated Unity package contains the per-run TEST_ONLY driver. Every run starts fresh. No loaded save initiates a combat. Primary routes and fights used identical drivers.','The earlier h0 test intentionally retained its two harness assertions that were later corrected. P0, P1 and P3 use a separate instrumented profile. Q3Gate and Q3Edge apply independent explicit gates. Those diagnostic builds are excluded from ordinary measurements.'],arms=arms)
(r/'unity-runs-q3.json').write_text(json.dumps(meta,indent=2)+'\n')
for k,v in arms.items():print(k,v['sortedPathHashDigest'][:12],','.join(v['run']))