import hashlib
import json
import pathlib
import subprocess

root=pathlib.Path(__file__).resolve().parents[3]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-source-roster'
report=json.loads((evidence/'CURRENT_BUILD.json').read_text(encoding='utf-8-sig'))
sources={('engine/'+row['path'].replace('\\','/')):row['sha256'] for row in report['sourceHashes']}
staged=subprocess.check_output(['git','diff','--cached','--name-only'],cwd=root,text=True).splitlines()
names=sorted(set(sources)|set(staged))
result=subprocess.run(['git','cat-file','--batch'],cwd=root,input=''.join(':'+name+'\n' for name in names).encode(),capture_output=True,check=True).stdout
cursor=0;rows=[]
for path in names:
    end=result.index(b'\n',cursor);parts=result[cursor:end].decode().split();cursor=end+1
    assert len(parts)==3 and parts[1]=='blob',(path,parts)
    length=int(parts[2]);data=result[cursor:cursor+length];cursor+=length+1
    actual=hashlib.sha256(data).hexdigest()
    if path in sources: assert actual==sources[path],('Compiler input differs from index',path)
    local=pathlib.Path('\\\\?\\'+str((root/path).resolve())).read_bytes()
    assert data==local,('Staged bytes differ from worktree',path)
    rows.append({'path':path,'gitBlob':parts[0],'sha256':actual,'bytes':length,'compilerInput':path in sources})
output={'status':'PASS','compilerInputs':len(sources),'stagedFilesAtVerification':len(staged),'bindings':rows}
(evidence/'INDEX_SOURCE_BINDINGS.json').write_text(json.dumps(output,indent=2)+'\n',encoding='utf-8')
print(json.dumps({'status':'PASS','compilerInputs':len(sources),'stagedFiles':len(staged)}))
