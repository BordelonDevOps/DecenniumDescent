from pathlib import Path
import sys,json,hashlib
r=Path(__file__).resolve().parent
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
def digest(files):return hashlib.sha256(''.join(f'{k}\t{v}\n'for k,v in sorted(files.items())).encode('ascii')).hexdigest()
arm=sys.argv[1]
pname='b08p'+arm[1:]
control=json.loads((r/'b08-source-control.json').read_text())
runs={}
groups={'q3':['b08control','b08control2','h3','q3fight'],'b08p0':['b08p0'],pname:[pname],arm:[arm,arm+'b',arm+'Hud',arm+'fight'],**{arm+suffix:[arm+suffix]for suffix in ('Gate','Edge','Sight')}}
for group,cases in groups.items():
 stack=['r0','r3','q3']
 if group.startswith(arm)or group==pname:stack.append(arm)
 if group not in ('q3',arm):stack.append(group)
 files={};overlays={}
 for src in stack:
  folder=r/(src+'Source')
  manifest=folder/'source.json';overlays[src]=sha(manifest)
  hashes=json.loads(manifest.read_text())
  for path,expected in hashes.items():
   if path not in files or files[path]!=expected:assert sha(folder/path)==expected
  files.update(hashes)
 assert len(files)==927
 if group=='q3':assert digest(files)==control['composedDigest']
 entry=runs[group]=dict(overlays=overlays,composedDigest=digest(files),count=len(files),trials={})
 for name in cases:
  out=r/name
  if not (out/'play.txt').exists():continue
  driver=next(out.glob('*Probe.cs.txt'))
  mode=driver.name.split('Probe')[0]
  reference=dict(Early='b08p0',Paid='q3',Fight='q3fight',Hud='h3',Gate='q3Gate',Edge='q3Edge',Sight='q3Sight2')[mode]
  assert sha(driver)==sha(r/reference/driver.name)
  files=[driver,r/('run'+mode+'.ps1')]+[x for x in out.glob('*')if x.is_file()and x.name!=driver.name and x.suffix in ('.log','.txt','.tsv','.ddsave','.json')]
  entry['trials'][name]=dict(mode=mode,reference=reference,driverMatches=True,hashes={p.name:sha(p)for p in sorted(files)})
 print(group,digest({k:v for k,v in overlays.items()})[:10],entry['composedDigest'][:12],','.join(entry['trials']))
meta=dict(control=control,candidate=arm,editor='6000.3.28f1',seed=1,product='D3D11 isolated hidden Unity Editor Play Mode with two job workers, new empty product per run.',stagePlan=sha(r/'cold-stage.tsv'),notes=['The Build07 baseline is composed of retained source layers r0, r3 and q3 and compared against the exact Build07 Git tree. Sorted digest rows are path TAB lowercase SHA-256 LF. The candidate adds its own original frozen manifest. Only the isolated probe script is extra.','The control q3fight and h3 GUI views are retained from Build07. The two new staging route controls and paired early profile are fresh. Fresh runs begin with no restored save. FullReplay checks load only the just-finished terminal state.','Both early profiles add timing instrumentation. Gate, Edge and Sight tests add deliberate artificial worker holds. Neither kind of diagnostic build is used for uninstrumented full fight or route measurements. Driver bytes are compared with the indicated reference.'],runs=runs)
(r/('unity-runs-'+arm+'.json')).write_text(json.dumps(meta,indent=2)+'\n')