from pathlib import Path
import sys,json,hashlib
r=Path(__file__).resolve().parent
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
def digest(files):return hashlib.sha256(''.join(f'{k}\t{v}\n'for k,v in sorted(files.items())).encode('ascii')).hexdigest()
arm=sys.argv[1]
pname=arm+'late'
control=json.loads((r/'b09-baseline.json').read_text())
runs={}
groups={'s1':['s1','s1b','s1fight','s1Hud','b09base','b09base2','b09basefight'],'b09late':['b09late'],pname:[pname],arm:[arm,arm+'b',arm+'Hud',arm+'fight',arm+'Pointer',arm+'Pointer2'],**{arm+suffix:[arm+suffix]for suffix in ('Gate','Edge','Sight')}}
for group,cases in groups.items():
 stack=['r0','r3','q3','s1']
 if group.startswith(arm):stack.append(arm)
 if group not in ('s1',arm):stack.append(group)
 files={};overlays={}
 for src in stack:
  folder=r/(src+'Source')
  manifest=folder/'source.json';overlays[src]=sha(manifest)
  hashes=json.loads(manifest.read_text())
  for path,expected in hashes.items():
   if path not in files or files[path]!=expected:assert sha(folder/path)==expected
  files.update(hashes)
 assert len(files)==927
 if group=='s1':assert digest(files)==control['composedDigest'] and overlays==control['overlays']
 entry=runs[group]=dict(overlays=overlays,composedDigest=digest(files),count=len(files),trials={})
 for name in cases:
  out=r/name
  if not (out/'play.txt').exists():continue
  driver=next(out.glob('*Probe.cs.txt'))
  mode=driver.name.split('Probe')[0]
  reference=dict(Pointer=name,Late='b09late',Paid='s1',Fight='s1fight',Hud='s1Hud',Gate='s1Gate',Edge='s1Edge',Sight='s1Sight')[mode]
  assert sha(driver)==sha(r/reference/driver.name)
  files=[driver,r/('run'+mode+'.ps1')]+[x for x in out.glob('*')if x.is_file()and x.name!=driver.name and x.suffix in ('.log','.txt','.tsv','.ddsave','.json')]
  if mode=='Pointer':reference='new diagnostic'
  entry['trials'][name]=dict(mode=mode,reference=reference,driverMatches=None if mode=='Pointer' else True,completed='END OF PROBE'in (out/'play.txt').read_text(),hashes={p.name:sha(p)for p in sorted(files)})
 print(group,digest({k:v for k,v in overlays.items()})[:10],entry['composedDigest'][:12],','.join(entry['trials']))
scripts=[r/name for name in ['lateAnalysis9.py','LateClock9.txt','pointer9.py','installLate9.py','gates7.py','sight9.py','comparehud9.py','battle9.py','intervals9.py','comparefights9.py','routes9.py','staging9.py','unityruns9.py']]
meta=dict(control=control,candidate=arm,editor='6000.3.28f1',seed=1,product='D3D11 isolated hidden Unity Editor Play Mode with two job workers, new empty product per run.',stagePlan=sha(r/'cold-stage.tsv'),scripts={p.name:sha(p)for p in scripts},notes=['The Build08 baseline is composed of retained source layers r0, r3, q3, s1 and compared against the retained Build08 source inventory. Sorted digest rows are path TAB lowercase SHA-256 LF. The candidate adds its own original frozen manifest. Only the isolated probe script is extra.','The s1, s1b, s1fight and s1Hud trials are retained from Build08. The b09base, b09base2, b09basefight controls and paired late profiles are fresh. Fresh runs begin with no restored save. FullReplay checks load only the just-finished terminal state.','Late profiles add timing instrumentation and use direct legal command prefixes. Gate, Edge and Sight tests add deliberate artificial worker holds. Neither kind of diagnostic build is used for uninstrumented full fight or route measurements. Driver bytes are compared with the indicated reference. The new Pointer diagnostic first observed pointer-up on the parent timeline, where the captured event did not bubble. Its second trial observes the target button directly. The first trace is retained as an incomplete test.'],runs=runs)
(r/('unity-runs-'+arm+'.json')).write_text(json.dumps(meta,indent=2)+'\n')