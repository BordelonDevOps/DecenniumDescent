from pathlib import Path
import hashlib,json,subprocess,zipfile
root=Path(__file__).resolve().parents[5];out=Path(__file__).resolve().parent
local=root/'engine/artifacts/admitted-command-surface/execution-events'
read=lambda p:Path('\\\\?\\'+str(p.absolute())).read_bytes()
sha=lambda b:hashlib.sha256(b).hexdigest()
write=lambda p,v:p.write_text(json.dumps(v,indent=2)+'\n',encoding='utf-8')
sources={c:json.loads((local/(c+'-sources.json')).read_text()) for c in ['candidate01','candidate02','candidate03']}
for item in sources['candidate03']:assert sha(read(root/item['path']))==item['sha256'],item['path']
runs={c:next((local/c).glob('run-*')) for c in sources}
reports=[]
for c in sources:
    paths=[runs[c]/'results.json']+list((local/c).glob('focused/results.json'))+list((local/c).glob('affected/results.json'))
    for path in paths:
        d=json.loads(path.read_text(encoding='utf-8-sig'))
        inventory={x['path']:x['sha256'] for x in sources[c]}
        for item in d['sourceHashes']:
            key='engine/'+item['path'].replace('\\','/')
            assert inventory[key]==item['sha256'],(path,key)
        reports.append((c,path,d))
selected={
 'int05_execution_evidence_real_run_fractional_progress_restore_and_privacy':'candidate03',
 'int05_execution_evidence_candidate_scope_replay_rollback_and_capacity':'candidate02',
 'int05_seat_results_authority_receipts_and_projection_fault':'candidate02',
 'int05_automatic_results_genuine_later_ferry_and_waiting':'candidate02',
 'int05_seat_results_connected_legacy_parity_restore_and_history':'candidate02'}
checks=[]
for name,c in selected.items():
    matches=[(p,x) for candidate,p,d in reports if candidate==c for x in d['cases'] if x['Name']==name and x['Passed']]
    assert len(matches)==1,(name,matches)
    p,x=matches[0];checks.append({'name':name,'candidate':c,'status':'PASS','report':p.relative_to(local).as_posix()})
review=json.loads((local/'INDEPENDENT_REVIEW.json').read_text())
# Verify every review path/hash pin without requiring a particular grouping layout.
pins=[]
def verify(value):
    if isinstance(value,dict):
        if 'path' in value and 'sha256' in value:
            path=Path(value['path']);path=path if path.is_absolute() else root/path
            assert sha(read(path))==value['sha256'],str(path);pins.append(value)
        for child in value.values():verify(child)
    elif isinstance(value,list):
        for child in value:verify(child)
verify(review)
for name in ['INDEPENDENT_REVIEW.json','RUNTIME_BINARY_EQUIVALENCE.json','verify_runtime_equivalence.py']:
    (out/name).write_bytes(read(local/name))
(out/'FINAL_SOURCES.json').write_bytes(read(local/'candidate03-sources.json'))
raw=[];saves=[]
with zipfile.ZipFile(out/'RAW_EVIDENCE.zip','w',zipfile.ZIP_DEFLATED) as rz,zipfile.ZipFile(out/'CONNECTED_SAVES.zip','w',zipfile.ZIP_DEFLATED) as sz:
    for path in sorted(local.rglob('*')):
        if not path.is_file():continue
        data=read(path);name=path.relative_to(local).as_posix();record={'path':name,'sha256':sha(data),'bytes':len(data)}
        if path.name.endswith(('.ddsave','.ddsave.bak')):sz.writestr(name,data);saves.append(record)
        else:rz.writestr(name,data);raw.append(record)
write(out/'RAW_EVIDENCE.MEMBERS.json',raw);write(out/'CONNECTED_SAVES.MEMBERS.json',saves)
exits={'candidate01-main':{'exit':1,'chunk':'d0e9c2'},'candidate01-focused':{'exit':1,'chunk':'c93792'},
 'candidate02-main':{'exit':0,'chunk':'016502'},'candidate02-focused':{'exit':1,'chunk':'f4b303'},
 'candidate02-affected':{'exit':0,'chunk':'82bd31'},'candidate02-package':{'exit':0,'chunk':'c34045'},
 'candidate03-main':{'exit':0,'chunk':'358319'},'candidate03-package':{'exit':0,'chunk':'02f3b0'},
 'binary-equivalence':{'exit':0,'chunk':'32a74e'}}
write(out/'observed-exits.json',exits)
manifest={'module':'INT-05','status':'INCREMENT_VERIFIED_MODULE_OPEN','baseline':subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip(),
 'finalCandidate':'candidate03','compiledSourceCount':len(sources['candidate03']),'sourceInventory':'FINAL_SOURCES.json',
 'evidenceMode':'COMPOSITE_INCREMENT_WITH_EXACT_TEST_ONLY_CORRECTION_AND_RUNTIME_EQUIVALENCE',
 'runtimeEquivalence':'Actual02/03 Core/Persistence/LabModel bytes differ only in parsed COFF timestamp and Module.Mvid; raw identities remain distinct.',
 'assemblies':[{'path':p.name,'sha256':sha(read(p))} for p in sorted(runs['candidate03'].glob('*.dll'))],
 'checks':checks,'package':'PASS','fullFinalQualification':False,'reviewPinsVerified':len(pins),
 'review':'INDEPENDENT_REVIEW.json','reviewTestsRun':False,
 'fields':['cost.action.count.actual','cost.reaction.count.actual','cost.dash.count.actual','cost.movement.feet.actual','cost.press_entitlement.count.actual','travel.edge.completed.actual'],
 'preservedFailures':['01 public-only reflection test helper for internal evidence','01 wrong original walk-only host for run test','02 expected30speed ignored actual Burdened30-to20'],
 'rawEvidence':{'path':'RAW_EVIDENCE.zip','sha256':sha(read(out/'RAW_EVIDENCE.zip')),'members':len(raw)},
 'connectedSaves':{'path':'CONNECTED_SAVES.zip','sha256':sha(read(out/'CONNECTED_SAVES.zip')),'members':len(saves)}}
write(out/'MANIFEST.json',manifest)
print(json.dumps({'sourceCount':len(sources['candidate03']),'passingCases':len(checks),'reviewPins':len(pins),'rawMembers':len(raw),'saveMembers':len(saves)}))
