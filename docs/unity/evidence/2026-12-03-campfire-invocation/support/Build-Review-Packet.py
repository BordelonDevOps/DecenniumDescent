import hashlib,io,json,pathlib,subprocess,zipfile
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-invocation'
base='8a2aa8118713e8e46afa915afef38e1334b7c194'
bundle_base='ecdac531c9caedbffa5c2b8c18c8d6fb2d47830a'
head=subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip()
assert head!=base,'Commit the exact qualified module first.'
def data(p):return pathlib.Path('\\\\?\\'+str(p.resolve())).read_bytes()
def tree(base):
    extended=pathlib.Path('\\\\?\\'+str(base.resolve()))
    for path in extended.rglob('*'):
        if path.is_file():yield base/path.relative_to(extended)
def blobs(specifications):
    output=subprocess.check_output(['git','cat-file','--batch'],input=('\n'.join(specifications)+'\n').encode(),cwd=root)
    stream=io.BytesIO(output);result=[]
    for specification in specifications:
        header=stream.readline().split();assert len(header)==3 and header[1]==b'blob',specification
        raw=stream.read(int(header[2]));assert stream.read(1)==b'\n';result.append(raw)
    assert stream.read()==b''
    return result
summary=json.loads(data(evidence/'QUALIFICATION_SUMMARY.json'))
final=artifact/summary['build'];report=json.loads(data(final/'results.json'))
specs=[head+':engine/'+r['path'].replace('\\','/') for r in report['sourceHashes']]
for row,committed in zip(report['sourceHashes'],blobs(specs)):
    raw=data(root/'engine'/row['path'])
    assert hashlib.sha256(raw).hexdigest()==row['sha256'] and raw==committed,row['path']
packet=root.parent/('Campfire_Invocation_Review_'+head[:9]+'.zip')
bundle=artifact/('campfire-invocation-'+head[:9]+'.bundle')
subprocess.run(['git','bundle','create',str(bundle),bundle_base+'..HEAD'],cwd=root,check=True,capture_output=True)
subprocess.run(['git','bundle','verify',str(bundle)],cwd=root,check=True,capture_output=True)
rows=[];seen=set()
with zipfile.ZipFile(packet,'w',zipfile.ZIP_DEFLATED) as z:
    def put(name,raw):
        assert name not in seen,name
        seen.add(name);z.writestr(name,raw);rows.append({'path':name,'bytes':len(raw),'sha256':hashlib.sha256(raw).hexdigest()})
    readme=f'''# Actual Campfire Radiance Divine Invocation review

Exact implementation/evidence head: {head}
Published accepted predecessor: {base}
Git bundle prerequisite: {bundle_base} (your last reviewed Ground packaging head).

The bundle includes the predecessor's documentation-only acceptance/publication commit, then this exact Invocation candidate. Runtime diff is against the published predecessor. No candidate push has occurred. Review against actual accepted next scope d414bb6d-1718-50c1-bc48-04531f0811fc and integration concurrence488eb057-2866-538f-8090-2185723c990a.

Start with evidence/README.md, MODULE_DEFINITION.md, GPT_SOURCE_API_CONCURRENCE.json, QUALIFICATION_SUMMARY.json and three independent static reviews. All689 compiler inputs match committed raw Git blobs. Exact compiler archives, four final DLLs, actual reports/saves,31 accepted old-save inputs and34 pinned authorities are included. The manifest binds every payload.

Six focused cases and51 distinct affected compatibility cases passed on the same compiled assemblies with actual terminal exits. The direct compilation case is included in the six. Five complete98-command modes produce identical136107-byte final saves. Actual two Heavy Blows injure two party members; the Cleric uses one shared1d8+4 with separately capped/open/full-HP recipients, typed Mercy, finite Action/3RP/2Conviction payment, zero-floor vent, actual recharge and paid continuation. Real active Ground provides no Invocation rider; no Rite/Radiance/Faith-healing record is fabricated. All14 target subsets, current target authority before retry, resource exhaustion and eight malformed-save controls are qualified.

Independent optional named cure at full HP and Corrupted controls remain mechanically arranged. Same-round cross-producer allowance uses an explicitly unearned second Action only in a component control, never a campaign. Positive vent is a record-arithmetic control, not a genuine source121 event. Actual121 Dissonance has explicit zero genesis; invented positive history rejects. Older compatibility tests keep their own profile identity. Genuine Thief preparation/poison -> Cleric cure remains required before full fight. No accepted TAC10/INT05 or full1813 restart, no full-fight/Unity/production/engine-completion claim.

Return actual bounded acceptance or concrete blockers, distinguishing fresh execution from source/retained-report inspection. Remaining selected Paladin consumers follow in approved order after actual review, concurrence and verified publication; no successor implementation is included here.
'''
    put('README_FOR_GPT.md',readme.encode())
    put('git/campfire-invocation.bundle',data(bundle))
    put('git/candidate.diff',subprocess.check_output(['git','diff','--binary',base,head,'--','engine/com.decennium.foundation'],cwd=root))
    for p in sorted(tree(evidence)):put('evidence/'+p.relative_to(evidence).as_posix(),data(p))
    for p in sorted(artifact.glob('inputs-*/compiler-inputs.zip')):put('compiler-inputs/'+p.parent.name+'/'+p.name,data(p))
    for p in sorted(final.glob('*.dll')):put('final-build/'+p.name,data(p))
    for row in summary['saveArtifacts']:put('saved-artifacts/'+row['path'],data(artifact/row['path']))
    for row in summary['legacySavedBytes']:put('accepted-save-inputs/'+pathlib.Path(row['path']).name,data(root/'engine'/row['path']))
    bindings=json.loads(data(artifact/'SOURCE_BINDING_VERIFICATION.json'))['bindings']
    for row,raw in zip(bindings,blobs([r['revision']+':'+r['path'] for r in bindings])):
        assert hashlib.sha256(raw).hexdigest()==row['expectedSha256']
        put('authority/'+row['id']+'/'+pathlib.Path(row['path']).name,raw)
    put('MANIFEST.json',(json.dumps({'implementation':head,'base':base,'bundlePrerequisite':bundle_base,'members':rows},indent=2)+'\n').encode())
with zipfile.ZipFile(packet) as z:
    assert z.testzip() is None
    for row in json.loads(z.read('MANIFEST.json'))['members']:
        raw=z.read(row['path']);assert len(raw)==row['bytes'] and hashlib.sha256(raw).hexdigest()==row['sha256']
result={'implementation':head,'base':base,'bundlePrerequisite':bundle_base,'packet':str(packet),'bytes':len(data(packet)),
    'sha256':hashlib.sha256(data(packet)).hexdigest(),'members':len(rows),'sourceInputsMatchedGit':len(report['sourceHashes'])}
(artifact/'REVIEW_PACKET.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
print(json.dumps(result))
