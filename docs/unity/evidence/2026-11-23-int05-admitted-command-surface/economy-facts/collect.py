import json,hashlib,zipfile,subprocess,difflib,datetime
from pathlib import Path
R=Path('engine/artifacts/admitted-command-surface/economy-facts')
E=Path('docs/unity/evidence/2026-11-23-int05-admitted-command-surface/economy-facts')
E.mkdir(parents=True,exist_ok=True)
def raw(p): return Path('\\\\?\\'+str(Path(p).resolve())).read_bytes()
def sha(b): return hashlib.sha256(b).hexdigest()
def read(p): return json.loads(raw(p).decode('utf-8-sig'))
def dump(p,v): Path(p).write_bytes((json.dumps(v,indent=2,ensure_ascii=False)+'\n').encode())
def put(n,b):
 p=E/n;p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(b)
def copy(n,p): put(n,raw(p))
def one(pattern):
 ps=list(R.glob(pattern));assert len(ps)==1,(pattern,ps);return ps[0]
bp=one('final/run-*/results.json');fp=R/'final/focused/results.json';pp=one('final/static-*/results.json')
build,focus,package=read(bp),read(fp),read(pp)
assert build['status']=='PASS' and build['passed']==1 and build['failed']==0
assert focus['status']=='PASS' and len(focus['cases'])==3 and all(c['Passed'] for c in focus['cases'])
assert package['status']=='PASS'
current={str(p.relative_to('engine')).replace('\\','/'):raw(p) for p in Path('engine/com.decennium.foundation').rglob('*.cs')}
assert len(current)==547
for report in [build,focus]:
 assert len(report['sourceHashes'])==543
 for pin in report['sourceHashes']: assert sha(current[pin['path'].replace('\\','/')])==pin['sha256'],pin
assert {x['path']:x['sha256'] for x in build['sourceHashes']}=={x['path']:x['sha256'] for x in focus['sourceHashes']}
for pin in package['sourceHashes']: assert sha(raw(Path('engine')/pin['path']))==pin['sha256'],pin
for pin in focus['assemblyHashes']: assert sha(raw(bp.parent/pin['name']))==pin['sha256'],pin
review=read(R/'reviews/economy-facts-review-01.json');assert not review['unresolvedFindings']
for group in ['sourcePins','dependencyPins','contractPins']:
 for pin in review[group]: assert sha(raw(pin['path']))==pin['sha256'],pin
for n,p in [('build.json',bp),('focused.json',fp),('package.json',pp),('review.json',R/'reviews/economy-facts-review-01.json'),('named-cases.json',R/'named-cases.json'),('exits.json',R/'final-exits.json'),('candidate01-exits.json',R/'candidate01-exits.json')]:copy(n,p)
rawg=raw(R/'GPT_CAUSE_REVIEW.txt');text=rawg.decode().split('Latest response')[0]
put('GPT_CAUSE_REVIEW.txt',('Actual GPT Part3 response; UI footer/trailing spaces omitted. Raw capture SHA256: '+sha(rawg)+'\n\n'+'\n'.join(x.rstrip() for x in text.splitlines()).rstrip()+'\n').encode())
inventory=lambda files:[{'path':p,'sha256':sha(b),'bytes':len(b)} for p,b in sorted(files.items())]
dump(E/'source-inventory.json',inventory(current))
with zipfile.ZipFile(R/'final-sources.zip','w',zipfile.ZIP_DEFLATED) as z:
 for n,b in sorted(current.items()):z.writestr(n,b)
with zipfile.ZipFile(R/'candidate01-sources.zip') as z:old={n:z.read(n) for n in z.namelist()}
assert len(old)==len(current)
for pattern,name in [('candidate01/run-*/results.json','candidate01-build.json'),('focused/results.json','candidate01-focused.json'),('static-*/results.json','candidate01-package.json')]:
 p=one(pattern);report=read(p);assert report['status']=='PASS';copy(name,p)
 if 'sourceHashes' in report and name!='candidate01-package.json':
  for pin in report['sourceHashes']:assert sha(old[pin['path'].replace('\\','/')])==pin['sha256']
changed=[p for p in current if current[p]!=old[p]]
assert changed==['com.decennium.foundation/Tests/EditMode/AdmittedEconomyFactCases.cs'],changed
patch=''.join(''.join(difflib.unified_diff(current[p].decode().splitlines(keepends=True),old[p].decode().splitlines(keepends=True),fromfile='a/engine/'+p,tofile='b/engine/'+p,n=0)) for p in changed)
put('candidate01-from-final.patch',patch.encode());subprocess.run(['git','apply','--check','--unidiff-zero',str(E/'candidate01-from-final.patch')],check=True,capture_output=True)
dump(E/'candidate01-source-inventory.json',inventory(old))
saves=[]
for revision in [23,27,30,51,52]:
 p=bp.parent/'saves'/('economy-'+str(revision)+'.ddsave');b=raw(p);assert b.startswith(b'DDF1')
 name='saves/'+p.name;put(name,b);saves.append({'path':name,'sha256':sha(b),'bytes':len(b)})
dump(E/'save-inventory.json',saves)
# Existing test registration is byte-preserving insertion only; native handlers unchanged.
p='engine/com.decennium.foundation/Tests/EditMode/AdmittedPublicAssessmentCases.cs'
base=subprocess.check_output(['git','show','HEAD:'+p]);now=raw(p)
assert now.replace(b'            AddAdmittedEconomyFactCases(cases,directory);\r\n',b'',1)==base
runtime=[x['path'] for x in review['sourcePins']]
assert len(runtime)==12 and len(set(runtime))==12
changed_tracked=subprocess.check_output(['git','diff','--name-only']).decode().splitlines()
assert all(p in runtime or p=='docs/unity/INT05_CURRENT_BACKLOG.json' for p in changed_tracked),changed_tracked
manifest={'module':'INT-05','scope':'TEST_ONLY connected C# appraisal/sale/meal/bill assessment facts only; no source promotion and module acceptance remains open.','baseCommit':subprocess.check_output(['git','rev-parse','HEAD']).decode().strip(),'registryDefinitions':48,'operationRoutes':4,'orderedReferences':48,'cumulative':{'routes':49,'definitions':514,'references':1762},'finalCases':1+len(focus['cases']),'compiledSources':543,'packageCSharpSources':547,'dllHashes':focus['assemblyHashes'],'realPublicPath':'55 commands; explore/encounter/mine/transport/appraise/sell/buy/consume/reconcile/close/continue, paired deterministic execution and five restores. Existing same-build quality continuation also passes.','saves':saves,'review':{'path':'review.json','sha256':sha(raw(E/'review.json')),'executedTests':False},'priorCandidate':'Four passing cases and package retained; only test changes add both positive meal disclosure-independence checks. No pass transfer.','controls':'Profile permission revocations, narrowed observer/foreign principal, missing receipt corrupt-copy, and disabled seat are isolated negative controls, not gameplay producers.','limitations':['Assessment after_attempt interval values remain NotRetained; immediate detailed-result carriers are unfinished.','Remaining fact families and descriptions/discovery/choices/results/console and full frozen qualification remain open.','No Unity compilation or module acceptance.'],'sourceArchives':{'finalLocalSha256':sha(raw(R/'final-sources.zip')),'candidate01LocalSha256':sha(raw(R/'candidate01-sources.zip'))}}
dump(E/'MANIFEST.json',manifest)
copy('collect.py',R/'collect.py')
p=Path('docs/unity/INT05_CURRENT_BACKLOG.json');data=read(p);fact=next(x for x in data['items'] if x['id']=='facts')
assert fact['current'].startswith('Forty-five fact routes implemented,466 unique definitions1714 ordered references.')
fact['current']='Forty-nine fact routes implemented,514 unique definitions1762 ordered references. Appraisal, sale, meal purchase and expedition-bill facts now preserve exact authorized historical basis/results after title transfer and consumption; current own work and current root stock use independent permissions. Actual terminal receipt causes may name the clock operator only under the authorized report join, as inspected by GPT. Four final-build cases/package pass, including genuine connected execution, five restores, deterministic replay, positive independent-permission controls and existing manufacturing continuation. Full1097 definitions2850refs, remaining management/magic/advancement facts, immediate carriers and descriptions/discovery/choices/results/console plus whole-module qualification remain open.'
data['validation'].append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/economy-facts/MANIFEST.json','currentBuildCasesPassed':4,'package':'PASS','fullFinalQualification':'NOT_RUN','review':'Independent source review; pre-build metadata API and unrelated obligation defects corrected. GPT inspected report causal authority, not candidate execution.'})
original=raw(p);nl=b'\r\n' if b'\r\n' in original else b'\n';assert (json.dumps(read(p),indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl)==original
p.write_bytes((json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl))
files=sorted(runtime+[str(x).replace('\\','/') for x in E.rglob('*') if x.is_file()]+[str(p).replace('\\','/')])
dump(R/'exact-files.json',files);print(json.dumps({'exactFiles':len(files),'compiled':543,'cases':4,'saves':5,'cumulative':manifest['cumulative']}))
