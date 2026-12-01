from pathlib import Path
import hashlib, json, zipfile

root=Path(__file__).resolve().parents[5]
out=Path(__file__).resolve().parent
local=root/'engine/artifacts/admitted-command-surface/execution-origins'
sha=lambda data:hashlib.sha256(data).hexdigest()
read=lambda path:json.loads(path.read_text(encoding='utf-8-sig'))
write=lambda path,value:path.write_text(json.dumps(value,indent=2)+'\n',encoding='utf-8')
def normalize(path):
    value=path.replace('\\','/')
    return value if value.startswith('engine/') else 'engine/'+value

inventories={}
for path in sorted(local.glob('candidate*-sources.json')):
    data=read(path)
    rows=data if isinstance(data,list) else data['sources']
    inventories[path.name.split('-')[0]]={normalize(row['path']):row['sha256'] for row in rows}
final=inventories['candidate11']
assert len(final)==633
for path,digest in final.items():assert sha((root/path).read_bytes())==digest,path
reports=[]
for path in sorted(local.rglob('results.json')):
    relative=path.relative_to(local).as_posix()
    candidate=relative.split('/')[0].split('-')[0]
    if candidate not in inventories:continue
    data=read(path)
    for row in data.get('sourceHashes',[]):
        key=normalize(row['path'])
        expected=inventories[candidate].get(key)
        if expected is None:expected=sha((root/key).read_bytes()) # Noncompiled package metadata.
        assert expected==row['sha256'],(relative,key)
    reports.append((candidate,relative,data))
checks=[]
for candidate,path,data in reports:
    if candidate!='candidate11':continue
    assert data['status']=='PASS',path
    for case in data.get('cases',[]):
        assert case['Passed'],case
        checks.append({'name':case['Name'],'report':path,'status':'PASS'})
assert len(checks)==4 and len({row['name'] for row in checks})==4,checks
assert any(c=='candidate11' and '-package/' in p and d['status']=='PASS' for c,p,d in reports)
review=read(local/'INDEPENDENT_REVIEW.json')
pins=[]
def verify(value):
    if isinstance(value,dict):
        if isinstance(value.get('path'),str) and isinstance(value.get('sha256'),str):
            path=Path(value['path'])
            if not path.is_absolute():path=root/path
            assert sha(path.read_bytes())==value['sha256'],path
            pins.append(value)
        for child in value.values():verify(child)
    elif isinstance(value,list):
        for child in value:verify(child)
verify(review)
write(out/'FINAL_SOURCES.json',[{'path':p,'sha256':h} for p,h in sorted(final.items())])
for name in ['INDEPENDENT_REVIEW.json','GPT_RECEIPT_FEASIBILITY_DECISION.json','observed-exits-resumed.json']:
    (out/name).write_bytes((local/name).read_bytes())
members=[]
with zipfile.ZipFile(out/'RAW_EVIDENCE.zip','w',zipfile.ZIP_DEFLATED) as archive:
    for path in sorted(local.rglob('*')):
        if not path.is_file() or path.name in ['commit-verification.json','delivery-verification.json']:continue
        name=path.relative_to(local).as_posix();data=path.read_bytes();archive.writestr(name,data)
        members.append({'path':name,'sha256':sha(data),'bytes':len(data)})
write(out/'RAW_EVIDENCE.MEMBERS.json',members)
manifest={'status':'FOCUSED_PASS_FINAL_MODULE_QUALIFICATION_OPEN',
    'parentCommit':'6574c63041134be61cae490212710b1458a1b3f9','sourceCount':len(final),'candidate':'candidate11',
    'cases':checks,'package':'PASS','reviewPinsVerified':len(pins),
    'reports':[{'candidate':c,'path':p,'status':d['status']} for c,p,d in reports],
    'rawMembers':len(members),'retainedSaveMembers':sum(x['path'].endswith('.ddsave') for x in members),
    'limits':['Four candidate11 focused cases cover response continuation and ranged compatibility; five candidate08 cases separately cover origins/assessment/automatic projections. Neither is final module qualification; no pass transfer.',
        'Candidate04 connected work/legacy parity is separate earlier-build evidence; no pass transfer.',
        'Candidate05 and candidate10 failed compilation emitted no source inventories; their captured633-path source archives are explicitly labeled.',
        'Candidate06/07 feasibility behavior passed tests but its actual-error attribution was rejected in source review; candidate08 implements the separately agreed assessment-only representation.',
        'No gameplay rule, save grammar, authority, production promotion, successor or Unity integration.'],
    'files':[{'path':p.name,'sha256':sha(p.read_bytes()),'bytes':p.stat().st_size} for p in sorted(out.iterdir()) if p.is_file() and p.name!='MANIFEST.json']}
write(out/'MANIFEST.json',manifest)
print(json.dumps({k:manifest[k] for k in ['sourceCount','candidate','reviewPinsVerified','rawMembers','retainedSaveMembers']}))
