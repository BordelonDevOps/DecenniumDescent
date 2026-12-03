import hashlib,json,pathlib,subprocess
root=pathlib.Path(__file__).resolve().parents[3]
art=pathlib.Path(__file__).parent
evidence=root/'docs/unity/evidence/2026-12-03-campfire-source-roster'
out=evidence/'correction-01';out.mkdir(exist_ok=True)
build=art/'run-20261203T234319253Z-f0215b18'
focused=build/'focused-20261203T234436416Z'
compat=build/'compatibility-20261203T234436652Z'
def fs(p):return pathlib.Path('\\\\?\\'+str(p.resolve()))
def data(p):return fs(p).read_bytes()
def read(p):return json.loads(data(p).decode('utf-8-sig'))
def sha(b):return hashlib.sha256(b).hexdigest()
def write(name,value):
 p=out/name;p.parent.mkdir(parents=True,exist_ok=True);fs(p).write_bytes(value)
def record(name,value):write(name,(json.dumps(value,indent=2)+'\n').encode())
copies={
 'CURRENT_BUILD.json':build/'results.json',
 'FOCUSED_RESULTS.json':focused/'results.json',
 'FOCUSED_TERMINALS.jsonl':focused/'cases.jsonl',
 'COMPATIBILITY_RESULTS.json':compat/'results.json',
 'COMPATIBILITY_TERMINALS.jsonl':compat/'cases.jsonl',
 'STATIC_PACKAGE.json':art/'static-20261203T234435748Z-c6b2c7f7/results.json',
 'LEGACY_SAVE_BYTE_COMPATIBILITY.json':build/'legacy-save-byte-compatibility.json',
 'SOURCE_BINDING_VERIFICATION.json':art/'SOURCE_BINDING_VERIFICATION.json',
 'ORIGINAL_REVIEW_FINDINGS_REPRO.json':art/'ORIGINAL_REVIEW_FINDINGS_REPRO.json',
 'ORIGINAL_REVIEW_FINDINGS_INITIAL_DRIVER.json':art/'ORIGINAL_REVIEW_FINDINGS_INITIAL_DRIVER.json',
 'EXIT_OLD_BUILD_DIAGNOSTIC.json':art/'EXIT_OLD_BUILD_DIAGNOSTIC.json',
 'Reproduce-Review-Findings.ps1':art/'Reproduce-Review-Findings.ps1',
 'Reproduce-Review-Findings-initial-assertion.ps1':art/'Reproduce-Review-Findings-initial-assertion.ps1',
 'retained-intermediate/build.json':art/'run-20261203T234017092Z-f749b140/results.json',
 'retained-intermediate/source-inventory.json':art/'inputs-20261203T234014948228Z/source-inventory.json',
 'source-inventory.json':art/'inputs-20261203T234317648912Z/source-inventory.json',
}
for name,path in copies.items():write(name,data(path))
reports=[read(build/'results.json'),read(focused/'results.json'),read(compat/'results.json')]
assert all(r['status']=='PASS' for r in reports)
for r in reports[1:]:assert r['sourceHashes']==reports[0]['sourceHashes']
assert [r['passed'] for r in reports]==[1,5,10]
assert len({c['Name'] for r in reports[:2] for c in r['cases']})==6
saves=[]
for i in range(5):
 p=focused/'saves/campfire_source_real_reload_sniper_and_five_execution_paths_agree'/('campfire-source-path-'+str(i)+'.ddsave')
 b=data(p);saves.append({'path':p.relative_to(root).as_posix(),'bytes':len(b),'sha256':sha(b)})
assert len({r['sha256'] for r in saves})==1
record('QUALIFICATION_SUMMARY.json',{'status':'PASS','scope':'Corrected first source-built roster; no full-fight or Unity qualification',
 'build':build.relative_to(root).as_posix(),'compilerInputs':len(reports[0]['sourceHashes']),
 'directRegressionPassed':1,'existingFocusedPassed':5,'distinctCampfireCases':6,'compatibilityPassed':10,
 'sameSourceInputs':True,'commandsPerCompleteRoute':72,'fivePathSaves':saves,
 'fullRegression':'NOT RERUN','unity':'NOT RUN','originalCandidate':'3fd1c0ffba1ee98252e05db264c7e4434e132918'})
write('FIVE_PATHS.txt',data(focused/'saves/campfire_source_real_reload_sniper_and_five_execution_paths_agree/campfire-source-five-paths.txt'))
old_readme=subprocess.check_output(['git','show','3fd1c0ffba1ee98252e05db264c7e4434e132918:docs/unity/evidence/2026-12-03-campfire-source-roster/README.md'],cwd=root)
write('retained-original/README-3fd1c0ffb.md',old_readme)
record('README_BINDING_CLARIFICATION.json',{'finding':'E-01','historicalIndexPreserved':True,
 'historicalIndexPath':'../INDEX_SOURCE_BINDINGS.json','historicalReadmeRow':{'bytes':5631,'sha256':'2d1728ee13433283fa540627d75de097c9d3613b360801b9ac8c89f0a741fae9'},
 'actualOriginalCommit':'3fd1c0ffba1ee98252e05db264c7e4434e132918','actualOriginalReadme':{'bytes':len(old_readme),'sha256':sha(old_readme)},
 'currentReadme':{'path':'../README.md','bytes':len(data(evidence/'README.md')),'sha256':sha(data(evidence/'README.md'))},
 'scope':'The old index is a historical staged snapshot. Its README row was stale; outer packet bound actual final original bytes. Current README is separately bound here after correction text.'})
write('Collect-Correction01.py',pathlib.Path(__file__).read_bytes())
print(json.dumps({'status':'PASS','files':len(copies),'sixDistinctCases':True,'fivePathSaves':saves,'output':str(out)}))
