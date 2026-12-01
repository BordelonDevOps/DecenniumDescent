from pathlib import Path
import json, hashlib, zipfile

R=Path('engine/artifacts/admitted-command-surface/container-facts')
E=Path('docs/unity/evidence/2026-11-23-int05-admitted-command-surface/container-facts')
sha=lambda data:hashlib.sha256(data).hexdigest()
read=lambda path:json.loads(Path(path).read_text(encoding='utf-8-sig'))
def one(pattern):
    found=list(R.glob(pattern));assert len(found)==1,(pattern,found);return found[0]
def put(name,data):
    p=E/name;p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(data)
def dump(name,data):put(name,(json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode())
def copy(name,path):put(name,Path(path).read_bytes())

build_path=one('run-*/results.json');package_path=one('static-*/results.json')
build=read(build_path);focused=read(R/'focused/results.json');package=read(package_path)
assert build['status']=='PASS' and build['passed']==1 and build['failed']==0
assert focused['status']=='PASS' and len(focused['cases'])==4 and all(x['Passed'] for x in focused['cases'])
assert package['status']=='PASS'
exits=read(R/'observed-exits.json');assert set(exits)=={'build','focused','package'}
assert all(x['exitCode']==0 for x in exits.values())
current={str(p.relative_to('engine')).replace('\\','/'):p.read_bytes() for p in Path('engine/com.decennium.foundation').rglob('*.cs')}
assert len(current)==539
for report in [build,focused]:
    assert len(report['sourceHashes'])==535
    for pin in report['sourceHashes']:assert sha(current[pin['path'].replace('\\','/')])==pin['sha256'],pin
assert {x['path']:x['sha256'] for x in build['sourceHashes']}=={x['path']:x['sha256'] for x in focused['sourceHashes']}
for pin in focused['assemblyHashes']:
    name=Path(pin.get('name',pin.get('path'))).name
    assert sha((build_path.parent/name).read_bytes())==pin['sha256'],pin
review=read(R/'reviews/container-facts-review-01.json');assert not review['findings']
for group in ['sourcePins','dependencyPins','contractPins']:
    for pin in review[group]:assert sha(Path(pin['path']).read_bytes())==pin['sha256'],pin
copy('build.json',build_path);copy('focused.json',R/'focused/results.json');copy('package.json',package_path)
copy('review.json',R/'reviews/container-facts-review-01.json')
copy('named-cases.json',R/'named-cases.json');copy('observed-exits.json',R/'observed-exits.json')
copy('byte-change-check.json',R/'byte-change-check.json')
dump('source-inventory.json',[{'path':p,'sha256':sha(b),'bytes':len(b)} for p,b in sorted(current.items())])
with zipfile.ZipFile(R/'sources.zip','w',zipfile.ZIP_DEFLATED) as z:
    for name,data in sorted(current.items()):z.writestr(name,data)
saves=[]
selected_saves={'container-before-controlled-opening.ddsave','container-controlled-opening.ddsave','container-closed-at-59.ddsave','container-closed-at-60.ddsave','public-portable-retrieved.ddsave','tactical-vial-common-packed.ddsave','tactical-vial-closed-entry.ddsave','tactical-vial-closed-opened.ddsave','tactical-vial-closed-retrieved.ddsave','tactical-vial-closed-used.ddsave','tactical-vial-open-entry.ddsave','tactical-vial-open-retrieved.ddsave','tactical-vial-open-used.ddsave'}
for p in sorted(p for p in R.rglob('*.ddsave') if p.name in selected_saves):
    dest='saves/'+p.name;assert dest not in [x['path'] for x in saves],dest
    copy(dest,p);saves.append({'path':dest,'sha256':sha(p.read_bytes()),'bytes':p.stat().st_size,'source':str(p.relative_to(R)).replace('\\','/')})
assert len(saves)==len(selected_saves)==13
dump('save-inventory.json',saves)
manifest={
    'status':'IMPLEMENTED_FOCUSED_VALIDATED_NOT_FINAL_INT05_ACCEPTANCE',
    'baseline':'93da6320087e0a83a05279ffce25df7dbead2a71',
    'nativeAuthority':'67f3d201b202ab2f815ab69940682f04e78c511c',
    'routes':['OpenPortableContainer','ClosePortableContainer'],
    'addedDefinitions':5,'addedOrderedReferences':38,
    'cumulativeFactRoutes':42,'cumulativeDefinitions':410,'cumulativeOrderedReferences':1658,
    'behavior':[
        'Each route preserves portable14 followed by container5. CurrentOpen exists only for actual capacity-bearing portable containers.',
        'N_TREATMENT requires the selected connected specimen, current own Companion, actual inventory owner/custody and known bound vessel. No generic container contents permission.',
        'ControlledOpening history joins exact command/revision, treatment/vessel and native portable event/time; initial pre-treatment Open and Close cannot inherit another opening.',
        'CurrentProtection queries native IsProtectedAt only after independent authorization, with current temporal meaning and no invented historical cause. No age reset or predicted cutoff.',
        'Existing command execution, host grants, Core rules, persistence and TEST_ONLY authority unchanged.'
    ],
    'validation':{'buildCases':1,'sameBinaryFocusedCases':4,'allObservedExits':0,'package':'PASS','compiledSourceHashes':535,
        'packageSources':539,'assemblies':len(focused['assemblyHashes']),'genuineSaves':len(saves),
        'sourceArchiveSha256':sha((R/'sources.zip').read_bytes()),'sourceArchiveLocalOnly':str(R/'sources.zip').replace('\\','/')},
    'boundaries':['Genuine public QualityWalkthrough through protected opening; pending save/restore and continued play.',
        'Native60-second rule: wait58+close1 retains protection; wait59+close1 does not. Each branch replays exactly and retries once-only.',
        'Earlier opening remains distinct from later treatment/controlled opening; current closure/protection remains separately current.',
        'Narrowed internal observation controls before/after genuine treatment hide all19 facts without values/causes; these are not public authorities or saved controls.'],
    'review':{'kind':'Independent static source review; reviewer did not run tests','comparisons':len(review['comparisons']),
        'sourcePins':len(review['sourcePins']),'dependencies':len(review['dependencyPins']),'contractPins':len(review['contractPins']),
        'unresolvedFindings':0,'clarification':'Reviewer corrected its initial producer classification after confirming default Start selects connected BloodSpecimen.'},
    'operationalNotes':['A read-only directory size listing exited1 on two native test files at260/263-character Windows paths. After the focused process exited0, extended absolute paths verified both files. This was an inspection path-length failure, not a missing save or gameplay failure. Collection retains13 named genuine saves; unchanged pre-existing tactical tests also include isolated forged-spending negative controls, not counted as genuine gameplay saves.'],
    'limits':['Three physical routes and other fact families remain open; all1097 definitions/2850 references remain required.',
        'Descriptions/discovery/choices, detailed results/console, broader feasibility/privacy/branch/performance and final integrated qualification remain open.',
        'No final module acceptance or Unity integration. No additional internal acceptance gate.'],
    'previousGoalTurn':'Progress: verified pushed93da6320 and delivered evidence to actual GPT in the existing Part3 window; acknowledged without independent inspection.'
}
dump('MANIFEST.json',manifest)
# Retain the generator as well as generated source/build bindings.
copy('collect.py',R/'collect.py')
backlog=Path('docs/unity/INT05_CURRENT_BACKLOG.json');data=read(backlog)
fact=next(x for x in data['items'] if x['id']=='facts')
assert fact['current'].startswith('Forty fact routes implemented,405 unique definitions1620 ordered references.')
fact['current']='Forty-two fact routes implemented,410 unique definitions1658 ordered references. Ten physical routes now include portable handling, inventory children/handling, vessel, intake and container Open/Close. Container current closure and native protection remain independent from exact controlled-opening history. Five current-build cases/package pass, including genuine save/restore/replay, close at59/60-second protection boundaries and narrowed observation controls. Remaining full1097 definitions2850refs, three physical routes, other fact families, broader hidden-state/branch qualification and final module qualification remain open.'
data['validation'].append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/container-facts/MANIFEST.json',
    'currentBuildCasesPassed':5,'package':'PASS','fullFinalQualification':'NOT_RUN','runtimeFailures':0})
old=backlog.read_bytes();formatted=(json.dumps(read(backlog),indent=2,ensure_ascii=False)+'\n').encode()
# Use the established JSON layout; preserve CRLF if that is the original encoding.
newline=b'\r\n' if b'\r\n' in old else b'\n'
assert formatted.replace(b'\n',newline)==old,'Unexpected backlog format'
backlog.write_bytes((json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',newline))
files=read(R/'runtime-files.json')+[str(p).replace('\\','/') for p in E.rglob('*') if p.is_file()]+[str(backlog).replace('\\','/')]
(R/'exact-files.json').write_text(json.dumps(sorted(files),indent=2)+'\n',encoding='utf-8')
print(json.dumps({'files':len(files),'saves':len(saves),'cases':5,'compiledSources':535,'packageSources':539}))
