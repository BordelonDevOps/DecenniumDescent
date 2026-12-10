"""Package exact committed source127 bytes and retained observed qualification."""
import hashlib, io, json, pathlib, subprocess, zipfile
A=pathlib.Path(__file__).resolve().parent;R=A.parents[2]
E=R/'docs/unity/evidence/2026-12-10-campfire-techniques'
BASE='2dae9a2c42d47363c4643bed1d7818f28ad6bf8a'
BUNDLE_BASE='4f006f8a7e17ec1d6d822347a8f5f1bf8c01048e'
def data(p):return pathlib.Path('\\\\?\\'+str(p.resolve())).read_bytes()
def read(p):return json.loads(data(p).decode('utf-8-sig'))
def sha(b):return hashlib.sha256(b).hexdigest()
def git(*args):return subprocess.check_output(['git',*args],cwd=R)
def blobs(specs):
    for offset in range(0,len(specs),100):
        group=specs[offset:offset+100]
        stream=io.BytesIO(subprocess.check_output(['git','cat-file','--batch'],input=('\n'.join(group)+'\n').encode(),cwd=R))
        for spec in group:
            h=stream.readline().split();assert len(h)==3 and h[1]==b'blob',spec
            b=stream.read(int(h[2]));assert stream.read(1)==b'\n';yield b
        assert not stream.read()
head=git('rev-parse','HEAD').decode().strip();assert head!=BASE and git('branch','--show-current').decode().strip()=='Engine'
summary=read(E/'QUALIFICATION_SUMMARY.json');assert summary['baseCommit']==BASE and summary['status']=='PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING'
report=read(A/summary['build']/'results.json');assert report['status']=='PASS'
src=report['sourceHashes'];paths=['engine/'+x['path'].replace('\\','/') for x in src]
for path,b,record in zip(paths,blobs([head+':'+p for p in paths]),src):assert b==data(R/path) and sha(b)==record['sha256'],path
changed=git('diff','--name-only',BASE,head).decode().splitlines()
engine=[x for x in changed if x.startswith('engine/com.decennium.foundation/')]
assert set(engine)==set(summary['exactEngineFiles'])
payload={}
for path,b in zip(changed,blobs([head+':'+p for p in changed])):
    assert b==data(R/path),path;payload['committed/'+path]=b
ret=summary['retentionArchive'];retained=data(A/ret['path']);assert sha(retained)==ret['sha256'] and len(retained)==ret['bytes']
with zipfile.ZipFile(io.BytesIO(retained)) as z:
    assert z.testzip() is None
    m=json.loads(z.read('MANIFEST.json'));assert m['base']==BASE and m['build']==summary['build']
    assert len(z.namelist())==len(set(z.namelist()))==len(m['members'])+1
    for r in m['members']:assert sha(z.read(r['path']))==r['sha256'] and len(z.read(r['path']))==r['bytes']
payload['retained/'+ret['path']]=retained
bundle=A/('Campfire_Techniques_'+head[:9]+'.bundle');assert not bundle.exists()
subprocess.run(['git','bundle','create',str(bundle),BUNDLE_BASE+'..HEAD'],cwd=R,check=True)
subprocess.run(['git','bundle','verify',str(bundle)],cwd=R,check=True,capture_output=True)
payload[bundle.name]=data(bundle)
payload['packaging/Build-Review-Packet.py']=data(pathlib.Path(__file__))
payload['packaging/PACKAGING_NOTES.json']=data(A/'PACKAGING_NOTES.json')
bindings=read(A/'SOURCE_BINDING_VERIFICATION.json')['bindings']+read(A/'SUPPLEMENTAL_AUTHORITY_VERIFICATION.json')['authorities']
for i,(r,b) in enumerate(zip(bindings,blobs([r['revision']+':'+r['path'] for r in bindings]))):
    assert sha(b)==r['expectedSha256'];payload['authority/'+str(i).zfill(2)+'/'+r['path']]=b
for name in ('SOLDIER_TACTICAL_TECHNIQUE_RULE_DECISIONS.md','SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md'):
    path='docs/unity/'+name;payload['authority/operational/'+name]=next(blobs([head+':'+path]))
payload['README_FOR_GPT.md']=f'''# Source127 selected Covering Fire and Warning Shot review

Candidate `{head}` on Engine; predecessor `{BASE}`. This exact code/evidence commit is local and awaits actual GPT review, Codex concurrence and publication. The bundle prerequisite is `{BUNDLE_BASE}` (your previously reviewed corrected Overwatch implementation); it also carries the intervening accepted documentation commit.

Read `committed/docs/unity/evidence/2026-12-10-campfire-techniques/README.md`, module definition, qualification summary and retained reviews. Inspect the real source/build/test inputs in the immutable retained archive; do not treat report counts as your own execution. Source and metadata bytes in the bundle match the working tree and recorded compilation. Compiler inputs, DLLs, original older saves, five complete current paths and all failed candidates are retained with hashes and actual terminal identities.

Review only the already-approved paired techniques and affected inheritance/authority/persistence. Preserve accepted Overwatch and earlier qualification. Mechanical arrangements are explicitly labeled; no full Commander, full native fight, Unity, production or whole-engine acceptance is claimed. Identify concrete blockers if found. If this exact bounded increment is accepted, confirm the next dependency in the previously approved native slice order and scope/acceptance criteria; no invented mechanics or automatic broader retest.

Return exact reviewed SHA, disposition, concrete blockers or none, evidence inspected/executed and limits, plus a small downloadable audit archive with manifest. Actual normal Engine push, remote verification and report will follow acceptance/concurrence before any successor starts.
'''.encode()
manifest={'candidate':head,'base':BASE,'bundlePrerequisite':BUNDLE_BASE,'members':[{'path':n,'bytes':len(b),'sha256':sha(b)} for n,b in sorted(payload.items())]}
out=A/('Campfire_Techniques_Review_'+head[:9]+'.zip');assert not out.exists()
with zipfile.ZipFile(out,'w',zipfile.ZIP_DEFLATED) as z:
    for name,b in sorted(payload.items()):z.writestr(name,b)
    z.writestr('MANIFEST.json',json.dumps(manifest,indent=2)+'\n')
record={'candidate':head,'path':str(out),'bytes':out.stat().st_size,'sha256':sha(data(out)),'payloadMembers':len(payload),'bundlePrerequisite':BUNDLE_BASE}
(A/'REVIEW_PACKET.json').write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8');print(json.dumps(record))
