from pathlib import Path
import sys,json,hashlib
r=Path(__file__).resolve().parent
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
def digest(files):return hashlib.sha256(''.join(f'{k}\t{v}\n'for k,v in sorted(files.items())).encode('ascii')).hexdigest()
older=json.loads((r/'unity-runs-j1.json').read_text())
runs={};complete={}
groups={'j1':['j1','j1fight'],'pilot10':['pilot10'],'pilot10b':['pilot10b'],'k1':['k1'],'k2':['k2','k2fight'],'k2focus':['k2focus']}
for group,cases in groups.items():
 stack=['r0','r3','q3','s1','j1']
 if group!='j1':stack.append(group)
 files={};overlays={}
 for src in stack:
  folder=r/(src+'Source')
  manifest=folder/'source.json';overlays[src]=sha(manifest)
  hashes=json.loads(manifest.read_text())
  for path,expected in hashes.items():
   if path not in files or files[path]!=expected:assert sha(folder/path)==expected,path
  files.update(hashes)
 cs={p:d for p,d in files.items()if p.endswith('.cs')}
 if group=='j1':
  assert digest(cs)==older['runs']['j1']['composedDigest'] and overlays==older['runs']['j1']['overlays']
 else:assert len(cs)==928
 if group in ('k1','k2'):assert overlays[group]==sha(r.parent/'infiltration'/group/'runtime.json')
 complete[group]=cs
 entry=runs[group]=dict(overlays=overlays,composedCsDigest=digest(cs),csCount=len(cs),composedDigest=digest(files),count=len(files),trials={})
 for name in cases:
  out=r/name
  if not (out/'play.txt').exists():continue
  driver=next(out.glob('*Probe.cs.txt'))
  mode=driver.name.split('Probe')[0]
  log=(out/'play.txt').read_text()
  inputs=[r/('run'+mode+'.ps1')]+[x for x in out.glob('*')if x.is_file()and x.suffix in ('.log','.txt','.tsv','.ddsave','.json','.jpg')]
  entry['trials'][name]=dict(mode=mode,driver=driver.name,completed='END OF PROBE'in log,passes=log.count(' PASS '),issues=[l for l in log.splitlines() if ' FAIL 'in l or' ERROR 'in l],hashes={p.name:sha(p)for p in sorted(inputs)})
 print(group,entry['composedCsDigest'][:12],[(k,v['passes'],len(v['issues'])) for k,v in entry['trials'].items()])
def delta(a,b):return sorted(k for k in complete[a]if complete[a][k]!=complete[b][k])
assert delta('k1','pilot10')==[]
assert delta('k1','k2')==['com.decennium.foundation/Laboratory/Unity/CampfireCharacterMotion.cs']
assert delta('k2focus','k2')==delta('pilot10b','pilot10')==['com.decennium.foundation/Laboratory/Unity/CampfirePreparationPlayback.cs']
assert sha(r/'pilot10bSource'/'focus.patch.txt')==sha(r/'k2focusSource'/'focus.patch.txt')
pairs={f.name:sha(f) for f in (r/'k1').glob('*.ddsave')}
assert len(pairs)==10 and pairs=={f.name:sha(f)for f in (r/'k2').glob('*.ddsave')}
end='Tactical route reaches endpoint or stops for authoritative reaction");'
k1,k2=[(r/d/'ApproachProbe.cs.txt').read_text().partition(end)for d in('k1','k2')]
assert k1[1] and k1[:2]==k2[:2]
scripts=[r/name for name in ['allPreflight10.py','angles10.py','Arrival10.inc','battle10.py','buildprobes10.py','compare10.py','installFocus10.py','intervals10.py','Opening10.inc','preflight10.py','routes10.py','unityruns10.py']]
reports=[r/name for name in ['comparison-k1.json','movement-k1.json','comparison-k2.json','movement-k2.json','comparison-k2fight.json','intervals-k2fight.json']]
meta=dict(control='j1',candidate='k2',editor='6000.3.28f1',seed=1,product='D3D11 isolated hidden Unity Editor Play Mode with two job workers, new empty product per run.',stagePlan=sha(r/'cold-stage.tsv'),scripts={p.name:sha(p)for p in scripts},reports={p.name:sha(p)for p in reports if p.is_file()},pairedRouteSaveHashes=pairs,notes=[
 'Sorted digests use path TAB lowercase SHA-256 LF. The retained Build09 layers are r0, r3, q3, s1 and j1. The other groups independently overlay this identical baseline. The actual trial driver is an additional file in an isolated package.',
 'The K1 and K2 route and K2 fresh fight trials use the exact frozen source, with the isolated driver. The route drivers match through the final tactical assertion. K2 adds post-timing reverse photographs. All ten K1 and K2 saves are identical. K1 reverse ankle slip motivated the motion change in K2.',
 'pilot10 and pilot10b use pre-freeze K1 source without its additional meta in the overlay. The first run timed out because batch mode intentionally pauses activity playback while unfocused. pilot10b and k2focus temporarily bypass only the focus condition after verifying this hold. These are functional diagnostics, excluded from performance measurements.',
 'The K2 seed 1 fight reached victory, terminal FullReplay and a fresh independent replay. The retained driver then reported a failed opening Backstab assertion because it required a hit. Identical seed 1 attacks missed in J1 and K2. The focus diagnostic reads the two retained saves to verify attack evidence, never to initialize play. It then uses a separate fresh seed 14 opening for the positive test.',
 'All gameplay starts were fresh. Low priority single-CPU test work was permitted during timed movement. The Windows build started only after the K2fight terminal FullReplay, during the untimed independent replay. This is one trace per configuration.'],runs=runs)
(r/'unity-runs-k2.json').write_text(json.dumps(meta,indent=2)+'\n')

