import json,hashlib,zipfile,subprocess,difflib
from pathlib import Path
R=Path('engine/artifacts/admitted-command-surface/close-facts')
E=Path('docs/unity/evidence/2026-11-23-int05-admitted-command-surface/close-facts')
def raw(p):return Path('\\\\?\\'+str(Path(p).resolve())).read_bytes()
def sha(b):return hashlib.sha256(b).hexdigest()
def read(p):return json.loads(raw(p).decode('utf-8-sig'))
def dump(p,v):Path(p).write_bytes((json.dumps(v,indent=2,ensure_ascii=False)+'\n').encode())
def copy(n,p):q=E/n;q.parent.mkdir(parents=True,exist_ok=True);q.write_bytes(raw(p))
config=read(R/'collection.json');candidate=R/config['finalCandidate'];bp=next(candidate.glob('run-*/results.json'))
fp=candidate/'focused/results.json';pp=next(candidate.glob('static-*/results.json'))
build,focus,package=map(read,[bp,fp,pp]);assert build['status']=='PASS' and build['passed']==1 and build['failed']==0
assert focus['status']=='PASS' and all(x['Passed'] for x in focus['cases']) and len(focus['cases'])==len(read(R/'named-cases.json'))
assert package['status']=='PASS'
assert {x['path']:x['sha256'] for x in build['sourceHashes']}=={x['path']:x['sha256'] for x in focus['sourceHashes']}
for report in [build,package]:
 for pin in report['sourceHashes']:assert sha(raw(Path('engine')/pin['path']))==pin['sha256'],pin
for pin in focus['assemblyHashes']:assert sha(raw(bp.parent/pin['name']))==pin['sha256'],pin
review=read(R/'reviews/close-facts-review-01.json');assert not review['unresolvedFindings']
for group in ['sourcePins','dependencyPins','contractPins']:
 for pin in review[group]:assert sha(raw(pin['path']))==pin['sha256'],pin
runtime=[x['path'] for x in review['sourcePins']];assert len(runtime)==12 and len(set(runtime))==12
assert set(subprocess.check_output(['git','diff','--name-only'],text=True).splitlines())<=set(runtime)
p='engine/com.decennium.foundation/Tests/EditMode/AdmittedPublicAssessmentCases.cs'
assert raw(p).replace(b'            AddAdmittedCloseFactCases(cases,directory);\r\n',b'',1)==subprocess.check_output(['git','show','HEAD:'+p])
for n,p in [('build.json',bp),('focused.json',fp),('package.json',pp),('review.json',R/'reviews/close-facts-review-01.json'),('exits.json',R/'exits.json'),('named-cases.json',R/'named-cases.json')]:copy(n,p)
current={str(p.relative_to('engine')).replace('\\','/'):raw(p) for p in Path('engine/com.decennium.foundation').rglob('*.cs')}
with zipfile.ZipFile(R/'final-sources.zip','w',zipfile.ZIP_DEFLATED) as z:
 for name,b in sorted(current.items()):z.writestr(name,b)
dump(E/'source-inventory.json',[{'path':n,'sha256':sha(b),'bytes':len(b)} for n,b in sorted(current.items())])
saves=[]
for parent in [bp.parent/'saves',candidate/'focused']:
 for p in sorted(parent.rglob('close-facts-*.ddsave')):
  b=raw(p);assert b.startswith(b'DDF1');name='saves/'+p.name;assert name not in [s['path'] for s in saves]
  copy(name,p);saves.append({'path':name,'sha256':sha(b),'bytes':len(b)})
dump(E/'save-inventory.json',saves)
assert len(saves)==4
failures=[]
for name in config.get('failedCandidates',[]):
 with zipfile.ZipFile(R/(name+'-sources.zip')) as z:old={n:z.read(n) for n in z.namelist()}
 prior=read(next((R/name).glob('run-*/results.json')));priorFocus=read(R/name/'focused/results.json');assert prior['status']=='FAIL' or priorFocus['status']=='FAIL'
 copy(name+'-focused.json',R/name/'focused/results.json')
 for label,path in [('build',next((R/name).glob('run-*/results.json'))),('package',next((R/name).glob('static-*/results.json')))]:copy(name+'-'+label+'.json',path)
 changed=[p for p in current if current[p]!=old[p]]
 patch=''.join(''.join(difflib.unified_diff(current[p].decode().splitlines(keepends=True),old[p].decode().splitlines(keepends=True),fromfile='a/engine/'+p,tofile='b/engine/'+p,n=0)) for p in changed)
 (E/(name+'-from-final.patch')).write_bytes(patch.encode())
 subprocess.run(['git','apply','--check','--unidiff-zero',str(E/(name+'-from-final.patch'))],capture_output=True,check=True)
 dump(E/(name+'-source-inventory.json'),[{'path':n,'sha256':sha(b),'bytes':len(b)} for n,b in sorted(old.items())])
 failures.append({'candidate':name,'sourceArchiveLocalSha256':sha(raw(R/(name+'-sources.zip'))),'changedSourcesFromFinal':changed})
manifest={'module':'INT-05','scope':'TEST_ONLY captured episode-close public assessment facts; no gameplay rules or final module acceptance.',
 'baseCommit':subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),'registryDefinitions':23,'operationRoutes':1,'orderedReferences':23,
 'cumulative':{'routes':70,'definitions':835,'references':2495},'finalCases':1+len(focus['cases']),'compiledSources':len(build['sourceHashes']),
 'packageCSharpSources':len(current),'dllHashes':focus['assemblyHashes'],'saves':saves,'review':{'path':'review.json','sha256':sha(raw(E/'review.json')),'executedTests':False},
 'sourceArchiveLocalSha256':sha(raw(R/'final-sources.zip')),'failedCandidates':failures,
 'realPublicPath':'Genuine first84 commands of the existing quality route: explore, encounter, acquire, manage, close, prepare next charter, accept and continue its attempt. Paired deterministic replay and four disk restore checkpoints. Exact retry remains duplicate and byte-stable.',
 'regressions':['Permission-before-existence for captured stock requires an actual authorized captured lot; unrelated current inventory grants no stock disclosure.','Independent P_CLOSE, P_BILL, OWN_LIFE, I_VIEW and M_LOCAL gates; missing authorized close/bill and revoked access controls.','Original close receipt cause, captured conditions and exact fractional stock units; filtered compact ordinals.'],
 'limitations':['Four saves are checkpoints, not five complete final qualification paths.','Captured condition and altered-stock positive probes are detached representation controls, not new valid host histories or supported saves.','The current public route covers remote mining withholding; accessible local mining history remains for final qualification.','close.outcome.net.target and close.outcome.gross.target descriptions remain open. Empty ConditionalObligations does not complete descriptions.','Ten magic/advancement routes,262 definitions355 references remain in facts. Descriptions/discovery/choices, actual execution carriers/results/console, feasibility and full module qualification/acceptance remain open.','No Unity integration, successor module or production authority.']}
dump(E/'MANIFEST.json',manifest);copy('collect.py',R/'collect.py')
p=Path('docs/unity/INT05_CURRENT_BACKLOG.json');data=read(p);fact=next(x for x in data['items'] if x['id']=='facts')
assert fact['current'].startswith('Sixty-nine fact routes implemented,812 unique registry definitions2472 ordered references.')
fact['current']='Seventy fact routes implemented,835 unique registry definitions2495 ordered references. Added CloseExpeditionEpisode:23 scoped definitions23refs. Retained captured values bind the exact own close receipt; current close, financial, member, inventory and local mining permissions remain independent. Missing captured stock has no independently authorized subject and stays Withheld. '+str(manifest['finalCases'])+' current-build cases/package pass with genuine84-command connected close/prepare/continue, paired replay and four restores, permission-before-existence, retained condition/quantity controls and affected native/read-guard checks. Initial candidate failures (two test expectation/setup errors) are retained separately; runtime unchanged between candidates. Full1097 definitions2850refs: ten magic/advancement routes262 definitions355refs remain. Work/close target descriptors, descriptions/discovery/choices, actual execution carriers/results/console, feasibility and final whole-module qualification/acceptance remain open.'
data['validation'].append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/close-facts/MANIFEST.json','currentBuildCasesPassed':manifest['finalCases'],'package':'PASS','fullFinalQualification':'NOT_RUN','review':'Independent bounded static review; stock disclosure defect corrected and regressed; no reviewer execution.'})
original=raw(p);nl=b'\r\n' if b'\r\n' in original else b'\n';assert (json.dumps(read(p),indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl)==original
p.write_bytes((json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl))
files=sorted(runtime+[str(x).replace('\\','/') for x in E.rglob('*') if x.is_file()]+[str(p).replace('\\','/')]);dump(R/'exact-files.json',files)
print(json.dumps({'exactFiles':len(files),'compiled':manifest['compiledSources'],'cases':manifest['finalCases'],'saves':len(saves),'cumulative':manifest['cumulative']}))
