import hashlib,json,pathlib,subprocess,zipfile
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-healing'
base='5ba741f7a20416004012f4b72d3caed50b66a65f'
head=subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip()
assert head!=base,'Commit the exact qualified module first.'
summary=json.loads((evidence/'QUALIFICATION_SUMMARY.json').read_text(encoding='utf-8'))
final=artifact/summary['build']
packet=root.parent/('Campfire_Healing_Review_'+head[:9]+'.zip')
bundle=artifact/('campfire-healing-'+head[:9]+'.bundle')
subprocess.run(['git','bundle','create',str(bundle),base+'..HEAD'],cwd=root,check=True,capture_output=True)
subprocess.run(['git','bundle','verify',str(bundle)],cwd=root,check=True,capture_output=True)
def data(p):return pathlib.Path('\\\\?\\'+str(p.resolve())).read_bytes()
report=json.loads(data(final/'results.json'))
for row in report['sourceHashes']:
    raw=data(root/'engine'/row['path'])
    committed=subprocess.check_output(['git','show',head+':engine/'+row['path'].replace('\\','/')],cwd=root)
    assert hashlib.sha256(raw).hexdigest()==row['sha256'] and raw==committed,row['path']
rows=[]
with zipfile.ZipFile(packet,'w',zipfile.ZIP_DEFLATED) as z:
    def put(name,blob):
        assert name not in {r['path'] for r in rows},name
        z.writestr(name,blob);rows.append({'path':name,'bytes':len(blob),'sha256':hashlib.sha256(blob).hexdigest()})
    put('README_FOR_GPT.md',('''# Actual Campfire source healing review

Review this bounded source-built Healing Rite plus Mercy increment against your actual source/API response78c09c58-dc5f-50e5-b4ab-2c8ea73acd4d. Prior accepted melee/TAC10/INT05 qualification stands. This does not claim complete fight, Unity or engine completion.

Exact implementation: '''+head+'''\nPublished prerequisite: '''+base+'''

Start evidence/README.md, MODULE_DEFINITION.md, GPT_SOURCE_API_CONCURRENCE.json and QUALIFICATION_SUMMARY.json. The three independent static review reports retain exact reviewed source hashes and actual limits. Inspect git/candidate.diff and the final raw compiler archive. Final DLLs, actual saved artifacts and older accepted save inputs are included. Every final compiler input matches its committed raw blob.

The eleven focused cases include genuine source costs, healing/riders, zero/capped use, RP depletion, pending selection/discovery/authority, malformed save rejection and range reentry. Genuine Dying and Stable recovery each have five complete138-command modes: native injury, KO choice, mandatory start/life processing, actual paid Rite, standing, weapon pickup and continued attack. Full final bytes agree within each scenario. Mechanical named cures/Corrupted/necrotic controls are explicitly unearned input evidence, not genuine producers or supported campaigns. Same-round second paid Rite and actual beyond30ft are not claimed.

Original failed build/test candidates remain retained; no results are transferred across inventories. Sixteen actual accepted old saves include five wire117 and five wire118 inputs. Affected compatibility count and actual terminal outcomes are recorded exactly; prior full1813 suite was not restarted.

Use git/campfire-healing.bundle with the existing repository containing the prerequisite. No push has happened for this candidate. Return bounded acceptance or concrete source/authority/payment/persistence/coverage blockers. Distinguish static inspection from fresh execution. Successor remains held until actual review and concurrence; source poison preparation/cure and fuller selected features/encounter/fight remain next dependencies before Unity.
''').encode())
    put('git/campfire-healing.bundle',data(bundle))
    put('git/candidate.diff',subprocess.check_output(['git','diff','--binary',base,head,'--','engine/com.decennium.foundation'],cwd=root))
    for p in sorted(evidence.rglob('*')):
        if p.is_file():put('evidence/'+p.relative_to(evidence).as_posix(),data(p))
    for p in sorted(artifact.glob('inputs-*/compiler-inputs.zip')):put('compiler-inputs/'+p.parent.name+'/'+p.name,data(p))
    for p in sorted(final.glob('*.dll')):put('final-build/'+p.name,data(p))
    for row in summary['saveArtifacts']:put('saved-artifacts/'+row['path'],data(artifact/row['path']))
    for row in summary['legacySavedBytes']:put('accepted-save-inputs/'+pathlib.Path(row['path']).name,data(root/'engine'/row['path']))
    bindings=json.loads((artifact/'SOURCE_BINDING_VERIFICATION.json').read_text())
    for row in bindings['bindings']:
        put('authority/'+row['id']+'/'+pathlib.Path(row['path']).name,
            subprocess.check_output(['git','show',row['revision']+':'+row['path']],cwd=root))
    put('MANIFEST.json',(json.dumps({'implementation':head,'base':base,'members':rows},indent=2)+'\n').encode())
with zipfile.ZipFile(packet) as z:
    assert z.testzip() is None
    manifest=json.loads(z.read('MANIFEST.json'))
    for row in manifest['members']:
        blob=z.read(row['path']);assert len(blob)==row['bytes'] and hashlib.sha256(blob).hexdigest()==row['sha256']
result={'implementation':head,'packet':str(packet),'bytes':len(data(packet)),'sha256':hashlib.sha256(data(packet)).hexdigest(),
    'members':len(rows),'sourceInputsMatchedGit':len(report['sourceHashes'])}
(artifact/'REVIEW_PACKET.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
print(json.dumps(result))
