"""Prepare a text-only Build15 review or publish those exact, reviewed text files locally.
Run from engine with python -B artifacts/pulse/review.py Build15 --notes README.md [--manual MANUAL.md].
After acceptance run python -B artifacts/pulse/review.py Build15 --publish. Does not commit, push or contact GPT.
"""
import argparse,zipfile
from manifest import *
dest=repo/'docs/unity/evidence/2027-01-02-campfire-input'
parse=argparse.ArgumentParser()
parse.add_argument('run')
parse.add_argument('--notes',type=P)
parse.add_argument('--manual',type=P)
parse.add_argument('--extra',type=P,action='append',default=[])
parse.add_argument('--edit',help='Edit Mode run identifier for the exact tested sources')
parse.add_argument('--also-edit',action='append',default=[],help='Other Edit Mode runs. Distinct pilots are labeled separately.')
parse.add_argument('--rev',default='R1',help='Unique package number to keep previous submissions')
parse.add_argument('--publish',action='store_true',help='Extract reviewed evidence to the agreed Git worktree folder, before or after committing accepted sources')
a=parse.parse_args()
for field in [a.run,a.rev,a.edit or a.run,*a.also_edit]:directory(field)
archive=here/f'Campfire-{a.run}-{a.rev}-review.zip'
digest=lambda b:hashlib.sha256(b).hexdigest()
def clean(b,n):
 assert b'\0' not in b and not re.search(r'(?i)(?<![a-z])(?:[a-z]:[\\/]|\x2f(?:users|home|mnt)\x2f)',b.decode('utf-8-sig')),('Private path or binary',n)
def unpack():
 with zipfile.ZipFile(archive) as z:
  manifest=json.loads(z.read('manifest.json'))
  assert set(manifest)|{'manifest.json'}==set(z.namelist()) and len(z.namelist())==len(manifest)+1
  for n,h in manifest.items():
   p=P(n)
   assert n==p.as_posix() and not p.is_absolute() and not p.drive and '..' not in p.parts
   assert digest(z.read(n))==h,n
   clean(z.read(n),n)
  source=json.loads(z.read('source.json'))
  for k,h in source.items():
   assert k.startswith(prefix) or hostPath(k)
   assert manifest['source/'+k]==h==sha(sourceFile(k)),k
  evidence={n[len('evidence/'):]:z.read(n) for n in manifest if n.startswith('evidence/')}
  assert evidence['source.json']==z.read('source.json')
  assert json.loads(evidence['validation.json'])['fullIndexPatch']==manifest['source.patch']
  print('Archive',archive.name,'SHA256',sha(archive))
  print('Manifest',len(manifest),'entries',len(source),'changed sources',len(evidence),'evidence files')
  print('Patch',manifest['source.patch'],'source',manifest['source.json'])
  print('Manifest SHA256',digest(z.read('manifest.json')))
  evidence['review-hashes.json']=z.read('manifest.json')
  return evidence
def publish():
 evidence=unpack()
 assert dest.resolve()==dest and not dest.is_symlink()
 assert git('branch','--show-current').decode().strip()=='Engine'
 existing={p.relative_to(dest).as_posix() for p in dest.rglob('*') if p.is_file()}
 assert existing<=set(evidence)|{'REVIEW.md'},('Unexpected files at publish destination',existing-set(evidence))
 for path,b in evidence.items():
  p=dest/path
  assert p.resolve()==p and (not p.exists() or p.read_bytes()==b),('Would overwrite',path)
 for path,b in evidence.items():
  p=dest/path
  if not p.exists():
   p.parent.mkdir(parents=True,exist_ok=True)
   with p.open('xb') as f:f.write(b)
  assert p.read_bytes()==b
 print('Verified',len(evidence),'files at',dest.relative_to(repo).as_posix(),'before REVIEW.md')
def review():
 assert a.notes and a.notes.is_file(),'--notes must name an existing Markdown report'
 assert not archive.exists(),'Select another --rev to preserve previous review'
 run=a.run
 seal=directory(run)
 source=check(run)
 sha_source=sha(seal/'source.json')
 validation=here/(run+'-Validation')
 win=here/run
 portable=win/'portable'
 d=read(validation/'validation.json')
 assert d['parent']==parent and d['sourceHash']==sha_source and d['fullIndexPatch']==sha(seal/'source.patch')
 assert all(d[k]['status']=='PASS' for k in ('static','native','focused'))
 assert d['focused']['sha256']==sha(validation/'controls/cases.json')
 assert read(validation/'controls/cases.json')==d['focused']['cases']
 assert d['focused']['count']==len(d['focused']['cases'])>0 and all(x['Passed'] for x in d['focused']['cases'])
 assert [x['Name'] for x in d['focused']['cases']]==(seal/'controls.list').read_text().splitlines()
 w=read(portable/'windows.json')
 assert w['result']['result']=='Succeeded' and not w['result']['errors']
 assert w['frozenSha256']==sha_source==sha(portable/'frozen.json') and not w['unlistedChangedSources']
 assert sha(win/'player/CampfireAmbush.exe')==w['exeSha256']
 assert {p.name:sha(p) for p in (win/'player/CampfireAmbush_Data/Managed').glob('Decennium*.dll')}==w['allGameAssemblies']
 assert w['referenceCommit']==parent[:9]
 inventory=read(portable/'inventory.json')
 assert {p.relative_to(portable).as_posix():sha(p) for p in portable.rglob('*') if p.is_file() and p.name!='inventory.json'}==inventory
 members={}
 def add(n,p):
  b=p.read_bytes()
  assert n not in members or members[n]==b,n
  clean(b,n)
  members[n]=b
 for k,h in source.items():
  path=sourceFile(k)
  assert sha(path)==h
  add('source/'+k,path)
 add('source.patch',seal/'source.patch')
 add('source.json',seal/'source.json')
 add('evidence/README.md',a.notes)
 if a.manual:
  add('evidence/MANUAL.md',a.manual)
  if (win/'manual-summary.json').is_file():
   from measure import summary,baseline
   data=read(win/'manual-summary.json')
   kept=(win/'manual-commits.txt').read_text().splitlines()
   trace=(win/'manual-acknowledgements.txt').read_text().splitlines()
   trace=[line for line in trace if line]
   checked=summary(kept[:1],kept[1:],trace,w,data['exceptions'])
   checked['build14']=baseline((win/'manual-acknowledgements-build14.txt').read_text().splitlines())
   assert checked==data,'Manual evidence is inconsistent with retained rows'
   for name in ('manual-summary.json','manual-commits.txt','manual-acknowledgements.txt','manual-acknowledgements-build14.txt'):add('evidence/'+name,win/name)

 for label in ('control','quiet'):
  for member in ('compare.py','bench.ps1','probe.cs.txt','A1.json','B1.json','B2.json','A2.json','summary.json'):
   add('evidence/'+label+'/'+member,here/label/member)
 for path in a.extra:
  assert path.is_file() and path.suffix.lower() in ('.md','.txt','.tsv','.json','.csv')
  add('evidence/'+path.name,path)
 add('evidence/source.json',seal/'source.json')
 add('evidence/repository-paths.json',seal/'files.json')
 add('evidence/validation.json',validation/'validation.json')
 add('evidence/validation/controls.list',seal/'controls.list')
 for n in ('run.ps1','results.py','focus.ps1','review.py','measure.py','manifest.py'):add('evidence/validation/'+n,here/n)
 for n in sorted([*inventory,'inventory.json']):add('evidence/windows/'+n,portable/n)
 def editor(arm,required):
  folder=here/(arm+'-EditMode')
  if not required and not (folder/'editmode.json').exists():
   log=folder/'editor.log'
   if not log.exists():
    assert not (folder/'results.xml').exists()
    add('evidence/pilots/'+arm+'/source.json',directory(arm)/'source.json')
    members['evidence/pilots/'+arm+'/status.json']=b'{"status":"NO_RESULT","detail":"No editor log or XML result. Excluded from testing counts."}\n'
    return
   lines=log.read_text(encoding='utf-8-sig',errors='replace').replace(chr(92),'/').splitlines()
   errors=sorted(set(m[0] for l in lines if (m:=re.search(r'(?:com\.decennium\.foundation/|Assets/)[^:]*\.cs\(\d+,\d+\): error CS\d+: .*',l))))
   assert errors and not (folder/'results.xml').exists(),('Unclassified editor failure',arm)
   pilot=directory(arm)/'source.json'
   add('evidence/pilots/'+arm+'/source.json',pilot)
   n='evidence/pilots/'+arm+'/compilation.json'
   b=(json.dumps(dict(status='FAIL',testRun=False,sourceSha256=sha(pilot),logSha256=sha(log),errors=errors),indent=2)+'\n').encode()
   clean(b,n)
   members[n]=b
   return
  report=read(folder/'editmode.json')
  assert report['reportSha256'].lower()==sha(folder/'results.xml')
  assert report['sourceSha256'].lower()==sha(directory(arm)/'source.json')
  if required:
   assert report['status']=='PASS' and report['sourceSha256'].lower()==sha_source
   assert report['testSha256'].lower()==sha(engine/'UnityLaboratory'/host)
   baseline=repo/'docs/unity/evidence/2027-01-02-campfire-vanish/editmode.json'
   assert sha(baseline)=='fbf2c6286ea556e058cab491143583ef52cbfa817d1c15fe945ea1fb4122b798'
   assert {c['name'] for c in read(baseline)['cases']}<={c['name'] for c in report['cases']}
   assert all(c['result']=='Passed' for c in report['cases'])
   assert report['assembly']=='Decennium.Campfire.EditorTests'
   for k,h in report['testFiles'].items():assert hostPath(k) and h.lower()==sha(sourceFile(k)),k
   assert all(report['testFiles'][k].lower()==h for k,h in source.items() if hostPath(k) and k.endswith('.cs'))
   add('evidence/editmode.json',folder/'editmode.json')
  else:
   add('evidence/pilots/'+arm+'/editmode.json',folder/'editmode.json')
   add('evidence/pilots/'+arm+'/source.json',directory(arm)/'source.json')
 editor(a.edit or run,True)
 for x in a.also_edit:editor(x,False)
 manifest={n:digest(b) for n,b in members.items()}
 members['manifest.json']=(json.dumps(manifest,indent=2)+'\n').encode()
 with zipfile.ZipFile(archive,'x',compression=zipfile.ZIP_DEFLATED,compresslevel=8) as z:
  for n,b in members.items():z.writestr(n,b)
 unpack()
if __name__=='__main__':
 if a.publish:publish()
 else:review()

