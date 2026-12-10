"""Stage only this reviewed module's explicit source/docs and verify raw index bytes."""
import hashlib,io,json,pathlib,subprocess
A=pathlib.Path(__file__).resolve().parent;R=A.parents[2]
E=R/'docs/unity/evidence/2026-12-10-campfire-reposition'
def data(p):return pathlib.Path('\\\\?\\'+str(p.resolve())).read_bytes()
def git(*args):return subprocess.check_output(['git','-c','core.autocrlf=false','-c','core.longpaths=true',*args],cwd=R)
summary=json.loads(data(E/'QUALIFICATION_SUMMARY.json'));assert summary['status']=='PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING'
assert git('rev-parse','HEAD').decode().strip()==summary['baseCommit']
assert not git('diff','--cached','--name-only'), 'Existing staged changes require inspection.'
paths=set(summary['exactEngineFiles'])
paths.update(str(p.relative_to(pathlib.Path('\\\\?\\'+str(R.resolve())))).replace('\\','/') for p in pathlib.Path('\\\\?\\'+str(E.resolve())).rglob('*') if p.is_file())
paths.update('docs/unity/'+x for x in ('IMPLEMENTATION_MAP.md','IMPLEMENTATION_STATUS.json','DEVELOPMENT_BRIEF.md','DEVELOPMENT_HANDOFF.md'))
paths.update('docs/unity/evidence/2026-12-10-campfire-techniques/'+x for x in ('PUBLICATION_CONFIRMATION.json','GPT_PUBLICATION_ACKNOWLEDGEMENT.json'))
paths=sorted(paths);spec=A/'stage-paths.nul';spec.write_bytes(b''.join(p.encode()+b'\0' for p in paths))
git('add','--pathspec-from-file='+str(spec),'--pathspec-file-nul')
staged=git('diff','--cached','--name-only','-z').decode().split('\0');assert set(filter(None,staged))==set(paths)
stream=io.BytesIO(subprocess.check_output(['git','cat-file','--batch'],input=('\n'.join(':'+p for p in paths)+'\n').encode(),cwd=R))
rows=[]
for p in paths:
    h=stream.readline().split();assert len(h)==3 and h[1]==b'blob',p
    raw=stream.read(int(h[2]));assert stream.read(1)==b'\n' and raw==data(R/p),p
    rows.append({'path':p,'bytes':len(raw),'sha256':hashlib.sha256(raw).hexdigest(),'gitBlob':h[0].decode()})
assert not stream.read()
result={'status':'PASS_RAW_INDEX_MATCHES_WORKING_BYTES','base':summary['baseCommit'],'files':rows,'preservedUnrelated':'engine/UnityLaboratory/ProjectSettings/ProjectSettings.asset'}
(A/'STAGING_RESULT.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
print('Staged and verified '+str(len(rows))+' exact files; unrelated Unity project settings excluded.')
