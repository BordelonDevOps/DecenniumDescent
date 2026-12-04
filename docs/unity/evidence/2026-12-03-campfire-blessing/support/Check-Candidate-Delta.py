import pathlib,json,zipfile,hashlib,difflib
root=pathlib.Path.cwd(); a=root/'engine/artifacts/campfire-blessing'
before='inputs-20261204T054618006457Z'; after='inputs-20261204T055222578872Z'
with zipfile.ZipFile(a/before/'compiler-inputs.zip') as z: old={p:z.read(p) for p in z.namelist()}
with zipfile.ZipFile(a/after/'compiler-inputs.zip') as z: new={p:z.read(p) for p in z.namelist()}
assert old.keys()==new.keys() and len(new)==718
changed=[p for p in old if old[p]!=new[p]]
assert changed==['com.decennium.foundation/Tests/EditMode/CampfireBlessingContinuationCases.cs']
p=changed[0]; diff=list(difflib.unified_diff(old[p].decode().splitlines(),new[p].decode().splitlines(),fromfile=before+'/'+p,tofile=after+'/'+p,lineterm=''))
assert len([l for l in diff if l.startswith('+') and not l.startswith('+++')])==3
assert not [l for l in diff if l.startswith('-') and not l.startswith('---')]
report={'status':'PASS','before':before,'after':after,'sourceCount':718,'changed':[{'path':p,'beforeSha256':hashlib.sha256(old[p]).hexdigest(),'afterSha256':hashlib.sha256(new[p]).hexdigest(),'addedLines':3,'removedLines':0}], 'allRuntimeCompilerInputsByteIdentical':True,'diff':diff,'scope':'Raw frozen archive comparison only. Later final tests execute separately; no transfer of failed candidate results.'}
for dest in [a/'CANDIDATE_INPUT_DELTA.json',root/'docs/unity/evidence/2026-12-03-campfire-blessing/CANDIDATE_INPUT_DELTA.json']:
 dest.write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print(json.dumps({'status':'PASS','changedCompilerInputs':changed,'runtimeInputsUnchanged':True}))
