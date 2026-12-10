"""Retain actual source128 qualification, including any failed candidates."""
import argparse, hashlib, io, json, pathlib, subprocess, zipfile

A=pathlib.Path(__file__).resolve().parent
R=A.parents[2]
E=R/'docs/unity/evidence/2026-12-10-campfire-reposition'
BASE='cee0996b269d785b341a587c3779119c5e914e09'
def expanded(p): return pathlib.Path('\\\\?\\'+str(p.resolve()))
def data(p): return expanded(p).read_bytes()
def digest(p): return hashlib.sha256(data(p)).hexdigest()
def read(p): return json.loads(data(p).decode('utf-8-sig'))
def write(p,b):
    p=expanded(p);p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(b)
def js(p,v): write(p,(json.dumps(v,indent=2)+'\n').encode())
def row(p,base=A): return {'path':p.relative_to(base).as_posix(),'bytes':len(data(p)),'sha256':digest(p)}
def files(p): return [p/x.relative_to(expanded(p)) for x in sorted(expanded(p).rglob('*')) if x.is_file()]
def git(*args): return subprocess.check_output(['git',*args],cwd=R)
def inv(d): return {x['path'].replace('\\','/'):x['sha256'] for x in d['sourceHashes']}
p=argparse.ArgumentParser();p.add_argument('--build',required=True);p.add_argument('--static',required=True)
p.add_argument('--focused',required=True);p.add_argument('--compatibility',required=True)
o=p.parse_args();B=A/o.build
assert git('rev-parse','HEAD').decode().strip()==BASE
assert git('branch','--show-current').decode().strip()=='Engine'
build=read(B/'results.json');focused=read(A/o.focused);compat=read(A/o.compatibility)
legacy=read(B/'legacy-save-byte-compatibility.json');static=read(A/o.static/'results.json')
for r in (build,focused,compat,legacy,static): assert r['status']=='PASS'
assert build['coreCompilation']=='PASS'
inventory=inv(build);assert len(inventory)==751
for path,sha in inventory.items(): assert digest(R/'engine'/path)==sha,path
for report in (focused,compat,legacy):
    assert inv(report)==inventory
    for binary in report['binaryHashes']: assert digest(B/binary['path'])==binary['sha256']
names=lambda r:[x['Name'] for x in r['cases']]
fn=names(build)+names(focused);cn=names(compat)
assert len(fn)==len(set(fn))==6 and all(x.startswith('campfire_reposition_') for x in fn)
assert len(cn)==len(set(cn))>0 and not set(fn)&set(cn)
for report in (build,focused,compat):assert report['passed']==report['testsDiscovered']==len(report['cases']) and all(x['Passed'] for x in report['cases'])
selection=read(A/'COMPATIBILITY_SELECTION.json')
assert set(cn)=={x['name'] if isinstance(x,dict) else x for x in selection['cases']}
assert len(legacy['cases'])==66 and len({x['path'] for x in legacy['cases']})==66
for saved in legacy['cases']:
    assert saved['byteEqual'] and digest(R/'engine'/saved['path'])==saved['originalSha256']==saved['currentCodecSha256']
terminals=read(A/'TERMINAL_EVIDENCE.json')['executions']
payload=set();candidates=[]
for run in sorted(x for x in A.glob('run-*') if x.is_dir()):
    report=read(run/'results.json');t=[x for x in terminals if x['role']=='build' and x['artifact']==run.name+'/results.json'];assert len(t)==1
    inputs=A/t[0]['inputs'];f=read(inputs/'source-inventory.json');assert f['baselineCommit']==BASE
    assert digest(inputs/'compiler-inputs.zip')==f['archiveSha256']
    frozen={x['path']:x['sha256'] for x in f['sources']}
    with zipfile.ZipFile(expanded(inputs/'compiler-inputs.zip')) as z:
        assert z.testzip() is None and set(z.namelist())==set(frozen)
        for path,sha in frozen.items():assert hashlib.sha256(z.read(path)).hexdigest()==sha
    if report.get('sourceHashes'):assert inv(report)==frozen
    if run==B:assert frozen==inventory and t[0]['exit_code']==0
    differences=[path for path in sorted(set(frozen)|set(inventory)) if frozen.get(path)!=inventory.get(path)]
    assert all(path.startswith('com.decennium.foundation/Tests/EditMode/') for path in differences),differences
    candidates.append({'build':run.name,'status':report['status'],'compilation':report.get('coreCompilation','NOT_ESTABLISHED'),
        'inputs':inputs.name,'terminal':t[0],'sourceDifferencesFromFinal':differences,'runtimeInputsUnchangedFromFinal':True})
    payload.update(files(run));payload.update(files(inputs))
for directory in A.glob('static-*'):payload.update(files(directory))
for f in A.iterdir():
    if f.is_file() and f.suffix in {'.py','.ps1','.json','.md','.txt'} and f.name not in {'RETENTION_MANIFEST.json','REVIEW_PACKET.json','STAGING_RESULT.json'}:payload.add(f)
for role,path in [('focused',A/o.focused),('compatibility',A/o.compatibility),('legacy',B/'legacy-save-byte-compatibility.json'),('static',A/o.static/'results.json')]:
    t=[x for x in terminals if x['role']==role and x['artifact']==path.relative_to(A).as_posix()];assert len(t)==1 and t[0]['exit_code']==0
for name in ('SOURCE_BINDING_VERIFICATION.json','SUPPLEMENTAL_AUTHORITY_VERIFICATION.json','OPERATIONAL_AUTHORITY_VERIFICATION.json'):
    assert read(A/name)['status']=='PASS'
for saved in legacy['cases']:payload.add(R/'engine'/saved['path'])
for f in sorted(payload):
    if f.is_relative_to(A) and f.suffix in {'.json','.jsonl','.txt','.log','.py','.ps1','.md'}:
        write(E/'retained'/f.relative_to(A),data(f))
sources=sorted(set(git('diff','--name-only',BASE,'--','engine/com.decennium.foundation').decode().splitlines())|
    set(git('ls-files','--others','--exclude-standard','--','engine/com.decennium.foundation').decode().splitlines()))
assert len(sources)==17 and all(digest(R/x)==inventory[x.removeprefix('engine/')] for x in sources if x.endswith('.cs'))
five=[B/'saves'/('campfire-reposition-path-'+str(i)+'.ddsave') for i in range(5)]
assert len({digest(x) for x in five})==1
archive=A/('retained-evidence-'+B.name+'.zip');assert not archive.exists()
manifest={'base':BASE,'build':B.name,'members':[row(x,R) for x in sorted(payload)]}
with zipfile.ZipFile(expanded(archive),'w',zipfile.ZIP_DEFLATED) as z:
    for f in sorted(payload):z.writestr(f.relative_to(R).as_posix(),data(f))
    z.writestr('MANIFEST.json',json.dumps(manifest,indent=2)+'\n')
summary={'status':'PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING','baseCommit':BASE,'wire':128,'authority':'TEST_ONLY','build':B.name,
    'compilerInputs':len(inventory),'exactEngineFiles':sources,'candidates':candidates,
    'focused':{'passed':len(fn),'cases':fn,'buildReport':row(B/'results.json'),'additionalReport':row(A/o.focused)},
    'compatibility':{'passed':len(cn),'cases':cn,'report':row(A/o.compatibility),'freshCurrentBuild':True},
    'static':row(A/o.static/'results.json'),'legacySavedBytes':legacy['cases'],
    'fivePaths':{'report':row(B/'saves/campfire-reposition-five-paths.txt'),'saves':[row(x) for x in five],
                 'scope':'Five complete deterministic execution modes; not Unity or full fight.'},
    'retentionArchive':dict(row(archive),members=len(manifest['members'])),
    'binaryHashes':[row(x) for x in sorted(B.glob('*.dll'))],
    'sourceBindings':34,'additionalSupplementalAuthorities':10,
    'limits':['TEST_ONLY selected Tactical Reposition only','Controlled-party Press is not a hostile enemy Press capability; any arranged controls retain their labels',
              'No invented enemy ranged capability','Existing live eligible Overwatch ally-attack guard preserved',
              'Not complete Commander, encounter entry, full fight, Unity, production or whole-engine completion']}
js(E/'QUALIFICATION_SUMMARY.json',summary);js(A/'RETENTION_MANIFEST.json',manifest)
print(json.dumps({'status':summary['status'],'compilerInputs':len(inventory),'focused':len(fn),'compatibility':len(cn),'legacy':66,'engineFiles':len(sources),'retention':summary['retentionArchive']}))
