from pathlib import Path
import json,hashlib,zipfile,difflib,subprocess
R=Path('engine/artifacts/admitted-command-surface/dose-preservation-facts')
E=Path('docs/unity/evidence/2026-11-23-int05-admitted-command-surface/dose-preservation-facts')
read=lambda p:json.loads(Path(p).read_text(encoding='utf-8-sig'))
sha=lambda b:hashlib.sha256(b).hexdigest()
def one(pattern):
    matches=list(R.glob(pattern));assert len(matches)==1,(pattern,matches);return matches[0]
def put(name,data):
    p=E/name;p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(data)
def dump(name,data):put(name,(json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode())
def raw(path):return Path('\\\\?\\'+str(Path(path).absolute())).read_bytes()
def copy(name,path):put(name,raw(path))
build_path=one('final/run-*/results.json');package_path=one('final/static-*/results.json')
build=read(build_path);focus=read(R/'final/focused/results.json');package=read(package_path)
assert build['status']=='PASS' and build['passed']==1 and build['failed']==0
assert focus['status']=='PASS' and len(focus['cases'])==4 and all(x['Passed'] for x in focus['cases'])
assert package['status']=='PASS'
exits=read(R/'final-exits.json');assert set(exits)=={'build','focused','package'} and all(x['exitCode']==0 for x in exits.values())
current={str(p.relative_to('engine')).replace('\\','/'):p.read_bytes() for p in Path('engine/com.decennium.foundation').rglob('*.cs')}
assert len(current)==541
for report in [build,focus]:
    assert len(report['sourceHashes'])==537
    for pin in report['sourceHashes']:assert sha(current[pin['path'].replace('\\','/')])==pin['sha256'],pin
assert {x['path']:x['sha256'] for x in build['sourceHashes']}=={x['path']:x['sha256'] for x in focus['sourceHashes']}
for pin in focus['assemblyHashes']:
    name=Path(pin.get('name',pin.get('path'))).name;assert sha((build_path.parent/name).read_bytes())==pin['sha256'],pin
review=read(R/'reviews/dose-preservation-review-01.json')
assert not review['unresolvedFindings']
for group in ['finalSourcePins','dependencyPins','contractPins']:
    for pin in review[group]:assert sha(Path(pin['path']).read_bytes())==pin['sha256'],pin
copy('build.json',build_path);copy('focused.json',R/'final/focused/results.json');copy('package.json',package_path)
for name,path in [('review.json',R/'reviews/dose-preservation-review-01.json'),('named-cases.json',R/'named-cases.json'),
    ('final-exits.json',R/'final-exits.json'),('candidate01-exits.json',R/'candidate01-exits.json'),('byte-change-check.json',R/'byte-change-check.json')]:copy(name,path)
inventory=lambda src:[{'path':p,'sha256':sha(b),'bytes':len(b)} for p,b in sorted(src.items())]
dump('source-inventory.json',inventory(current))
with zipfile.ZipFile(R/'final-sources.zip','w',zipfile.ZIP_DEFLATED) as z:
    for path,data in sorted(current.items()):z.writestr(path,data)
with zipfile.ZipFile(R/'candidate01-sources.zip') as z:old={n:z.read(n) for n in z.namelist()}
prior_path=one('run-*/results.json');prior=read(prior_path)
for pin in prior['sourceHashes']:assert sha(old[pin['path'].replace('\\','/')])==pin['sha256'],pin
dump('candidate01-source-inventory.json',inventory(old));copy('candidate01-build.json',prior_path);copy('candidate01-package.json',one('static-*/results.json'))
patch=''
for path in sorted(current):
    if current[path]!=old[path]:patch+=''.join(difflib.unified_diff(current[path].decode().splitlines(keepends=True),old[path].decode().splitlines(keepends=True),
        fromfile='a/engine/'+path,tofile='b/engine/'+path,n=0))
put('candidate01-from-final.patch',patch.encode());subprocess.run(['git','apply','--check','--unidiff-zero',str(E/'candidate01-from-final.patch')],check=True,capture_output=True)
selected={'container-before-controlled-opening.ddsave','container-controlled-opening.ddsave','container-closed-at-59.ddsave','container-closed-at-60.ddsave',
    'preservation-working.ddsave','preservation-sealed.ddsave','loose-dose-before-use.ddsave','loose-dose-used.ddsave','public-portable-retrieved.ddsave',
    'companion-dose-ready.ddsave','companion-dose-fed.ddsave','companion-dose-fed-restored.ddsave'}
saves=[]
for p in sorted(p for p in (R/'final').rglob('*.ddsave') if p.name in selected):
    name='saves/'+p.name;assert name not in [x['path'] for x in saves];copy(name,p)
    saves.append({'path':name,'sha256':sha(raw(p)),'bytes':len(raw(p)),'source':str(p.relative_to(R)).replace('\\','/')})
assert len(saves)==len(selected)==12;dump('save-inventory.json',saves)
dump('MANIFEST.json',{
    'status':'IMPLEMENTED_FOCUSED_VALIDATED_NOT_FINAL_INT05_ACCEPTANCE','baseline':'cdc665a5e149bfcf62ef971eabb9900fda87be50',
    'nativeAuthority':'67f3d201b202ab2f815ab69940682f04e78c511c','routes':['UseAlchemyDose','StartHarvestPreservationTreatment'],
    'addedDefinitions':28,'addedOrderedReferences':28,'cumulativeFactRoutes':44,'cumulativeDefinitions':438,'cumulativeOrderedReferences':1686,
    'behavior':['Exact once-only dose use preserves current owner/custody/user and independent recipient permissions. Spent unlinked dose can retain use history while currentSpent remains Withheld under current inventory visibility.',
        'Native Int64 healing only; no raw dice or reconstruction of the three missing HP interval values. Historical unavailable HP fields retain OriginalCommit temporal meaning.',
        'Selected specimen treatment preserves exact native source units, canonical role claims, original start, current labor/retained/remaining progress and actual terminal outcomes without fabricated resolving receipt.',
        'Supply details require current native stock access: sealed vessel Withheld; lawful reopened vessel authorizes retained consumed stock via actual lot/custody/claim, without requiring the removed portable supply.',
        'Exact own pending treatment advertises a native completion-check/settlement obligation. No predicted result, pause operation, rule change, source promotion or persistence change.'],
    'validation':{'currentBuildCasesPassed':5,'package':'PASS','observedExits':exits,'compiledSources':537,'packageSources':541,'assemblies':len(focus['assemblyHashes']),'genuineSaves':12,
        'finalLocalSourceArchiveSha256':sha((R/'final-sources.zip').read_bytes())},
    'retainedCandidate':{'buildCasesPassed':1,'package':'PASS','archiveSha256':sha((R/'candidate01-sources.zip').read_bytes()),
        'finding':'Three historical HP interval field definitions mistakenly used AttemptInterval instead of fixed explanation OriginalCommit. Static review found it after a passing loose-dose case; corrected and asserted explicitly before final build.',
        'reconstruction':'Apply candidate01-from-final.patch with git apply --unidiff-zero against final source. Original source inventory/report/exits retained; no pass transfer.'},
    'review':{'kind':'Independent static source review; reviewer did not execute tests','comparisons':len(review['comparisons']),'sourcePins':len(review['finalSourcePins']),
        'dependencyPins':len(review['dependencyPins']),'contractPins':len(review['contractPins'])},
    'limits':['Remaining physical Interact/cache/trap route and other fact families remain open; full1097 definitions2850 refs still required.',
        'Descriptions/discovery/choices, detailed results/console, full native feasibility/privacy/branch/performance and final integrated qualification/acceptance remain open.',
        'Existing companion-dose test includes isolated negative/forged controls distinct from the12 named genuine saves. No whole-module or Unity acceptance.']})
copy('collect.py',R/'collect.py')
p=Path('docs/unity/INT05_CURRENT_BACKLOG.json');data=read(p);fact=next(x for x in data['items'] if x['id']=='facts')
assert fact['current'].startswith('Forty-two fact routes implemented,410 unique definitions1658 ordered references.')
fact['current']='Forty-four fact routes implemented,438 unique definitions1686 ordered references. Twelve physical routes now include dose use and selected preservation treatment, with current versus retained distinctions, independent recipient/tool/supply permission and exact native units/claims. Genuine spent-loose-dose history survives inventory disappearance; pending treatment restores through settlement, sealed supply is Withheld and becomes readable after lawful opening. Five final-build cases/package pass. One earlier passing build had3 historical temporal-label defects found by static review, corrected with explicit assertions and retained separately. Full1097 definitions2850refs, physical Interact/cache/trap, other fact families, broader hidden-state/branch qualification and final module qualification remain open.'
data['validation'].append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/dose-preservation-facts/MANIFEST.json',
    'currentBuildCasesPassed':5,'package':'PASS','fullFinalQualification':'NOT_RUN','retainedDefect':'Three explanation HP field temporal labels corrected from AttemptInterval to OriginalCommit; original passing candidate/evidence retained separately.'})
raw=p.read_bytes();newline=b'\r\n' if b'\r\n' in raw else b'\n';assert (json.dumps(read(p),indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',newline)==raw
p.write_bytes((json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',newline))
files=read(R/'runtime-files.json')+[str(x).replace('\\','/') for x in E.rglob('*') if x.is_file()]+[str(p).replace('\\','/')]
(R/'exact-files.json').write_text(json.dumps(sorted(files),indent=2)+'\n');print(json.dumps({'files':len(files),'saves':len(saves),'cases':5,'compiled':537}))
