import hashlib,json,pathlib,subprocess
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-melee'
def git(*args):return subprocess.check_output(['git',*args],cwd=root)
assert not git('diff','--cached','--name-only').strip(),'Existing staged work must remain separate.'
tracked=[x for x in git('diff','--name-only','--','engine/com.decennium.foundation').decode().splitlines() if x]
assert all(p.endswith('.cs') for p in tracked),tracked
new=[]
for pattern in ['Runtime/Core/SourceMeleeRecords.cs*','Runtime/Core/SourceAuraOfFaithRecords.cs*',
 'Runtime/Persistence/SourceMeleeCodec.cs*','Laboratory/Model/SourceMelee*.cs*',
 'Tests/EditMode/CampfireMelee*Cases.cs*','Tests/EditMode/SourceMeleeClassCases.cs*']:
    new.extend(p.relative_to(root).as_posix() for p in (root/'engine/com.decennium.foundation').glob(pattern) if p.is_file())
docs=[p.relative_to(root).as_posix() for p in evidence.rglob('*') if p.is_file()]
files=sorted(set(tracked+new+docs))
assert not any(p.endswith(('.dll','.zip','.bundle','.ddsave')) for p in files),'Generated binaries stay outside the repository.'
rows=[]
for relative in files:
    p=pathlib.Path('\\\\?\\'+str((root/relative).resolve()));b=p.read_bytes()
    rows.append({'path':relative,'bytes':len(b),'sha256':hashlib.sha256(b).hexdigest()})
subprocess.run(['git','-c','core.autocrlf=false','add','--',*files],cwd=root,check=True)
staged=git('diff','--cached','--name-only').decode().splitlines()
assert set(staged)==set(files),'Index differs from the exact module allowlist.'
for row in rows:
    assert hashlib.sha256(git('show',':'+row['path'])).hexdigest()==row['sha256'],row['path']
(artifact/'PUBLICATION_FILES.json').write_text(json.dumps({'files':rows,'count':len(rows)},indent=2)+'\n',encoding='utf-8')
print(json.dumps({'stagedFiles':len(rows),'sourceAndMeta':len(set(tracked+new)),'evidenceFiles':len(docs)}))
