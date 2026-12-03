import pathlib,json,hashlib,subprocess
root=pathlib.Path(__file__).resolve().parents[3]
ev=root/'docs/unity/evidence/2026-12-03-campfire-source-roster';out=ev/'correction-01'
def git(*args):return subprocess.check_output(['git',*args],cwd=root)
def sha(b):return hashlib.sha256(b).hexdigest()
assert not git('diff','--cached','--name-only').strip(),'Unrelated staged changes require inspection.'
readme=(ev/'README.md').read_bytes()
binding=json.loads((out/'README_BINDING_CLARIFICATION.json').read_text())
assert sha(readme)==binding['currentReadme']['sha256'] and len(readme)==binding['currentReadme']['bytes']
contents=json.loads((ev/'gpt-review-candidate01/CONTENTS.json').read_text())
for row in contents['members']:
 b=(ev/'gpt-review-candidate01'/row['path']).read_bytes()
 assert len(b)==row['bytes'] and sha(b)==row['sha256']
files=['engine/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs',
 'engine/com.decennium.foundation/Laboratory/Model/CampfireSourceScenario.cs',
 'engine/com.decennium.foundation/Tests/EditMode/CampfireSourceRosterCases.cs',
 'docs/unity/DEVELOPMENT_HANDOFF.md','docs/unity/evidence/2026-12-03-campfire-content-handoff/NATIVE_SUPPORT_MAP.md',
 'docs/unity/evidence/2026-12-03-campfire-source-roster/README.md',
 'docs/unity/evidence/2026-12-03-campfire-source-roster/GPT_CANDIDATE01_REVIEW.json']
(out/'Stage-Correction01.py').write_bytes(pathlib.Path(__file__).read_bytes())
files+=sorted(p.relative_to(root).as_posix() for folder in [out,ev/'gpt-review-candidate01'] for p in folder.rglob('*') if p.is_file())
subprocess.run(['git','-c','core.autocrlf=false','add','--',*files],cwd=root,check=True)
report=json.loads((out/'CURRENT_BUILD.json').read_text(encoding='utf-8-sig'))
paths=['engine/'+row['path'].replace('\\','/') for row in report['sourceHashes']]
raw=subprocess.run(['git','cat-file','--batch'],cwd=root,input=''.join(':'+p+'\n' for p in paths).encode(),capture_output=True,check=True).stdout
cursor=0;rows=[]
for path,row in zip(paths,report['sourceHashes']):
 end=raw.index(b'\n',cursor);header=raw[cursor:end].decode().split();cursor=end+1
 assert header[1]=='blob'
 size=int(header[2]);b=raw[cursor:cursor+size];cursor+=size+1
 assert sha(b)==row['sha256'] and b==(root/path).read_bytes(),path
 rows.append({'path':path,'sha256':sha(b),'gitBlob':header[0]})
record={'status':'PASS','sourceCount':len(rows),'scope':'Final649 compiler inputs equal index and worktree; final README separately verified',
 'parent':git('rev-parse','HEAD').decode().strip(),'sources':rows,'readme':binding['currentReadme']}
check=out/'INDEX_COMPILER_BINDINGS.json';check.write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8')
subprocess.run(['git','-c','core.autocrlf=false','add','--',str(check.relative_to(root))],cwd=root,check=True)
files.append(check.relative_to(root).as_posix())
assert set(git('diff','--cached','--name-only').decode().splitlines())==set(files)
(pathlib.Path(__file__).parent/'CORRECTION01_PUBLICATION_FILES.json').write_text(json.dumps(sorted(files),indent=2)+'\n')
print(json.dumps({'status':'PASS','exactStagedFiles':len(files),'compilerInputs':len(rows),'readmeBytesVerified':len(readme)}))
