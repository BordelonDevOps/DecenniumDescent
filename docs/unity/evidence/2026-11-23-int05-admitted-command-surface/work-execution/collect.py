from pathlib import Path
import hashlib,json,zipfile
root=Path(__file__).resolve().parents[5];out=Path(__file__).resolve().parent
local=root/'engine/artifacts/admitted-command-surface/work-execution'
sha=lambda data:hashlib.sha256(data).hexdigest()
write=lambda p,value:p.write_text(json.dumps(value,indent=2)+'\n',encoding='utf-8')
sources={c:json.loads((local/(c+'-sources.json')).read_text()) for c in ['candidate01','candidate02']}
for row in sources['candidate02']:assert sha((root/row['path']).read_bytes())==row['sha256'],row['path']
reports=[]
for candidate in sources:
    inventory={r['path']:r['sha256'] for r in sources[candidate]}
    for path in sorted((local/candidate).rglob('results.json')):
        d=json.loads(path.read_text(encoding='utf-8-sig'))
        for r in d.get('sourceHashes',[]):
            key='engine/'+r['path'].replace('\\','/')
            expected=inventory[key] if key in inventory else sha((root/key).read_bytes())
            assert expected==r['sha256'],(path,r)
        reports.append((candidate,path,d))
checks=[]
for candidate,path,d in reports:
    if candidate!='candidate02':continue
    assert d['status']=='PASS',path
    for case in d.get('cases',[]):
        assert case['Passed'],case
        checks.append({'name':case['Name'],'status':'PASS','report':path.relative_to(local).as_posix()})
assert len(checks)==4 and len({c['name'] for c in checks})==4,checks
main=next(d for c,p,d in reports if c=='candidate02' and p.parent.name.startswith('run-'))
assert len(main['sourceHashes'])==len(sources['candidate02'])==632
review=json.loads((local/'INDEPENDENT_REVIEW.json').read_text());pins=[]
def verify(value):
    if isinstance(value,dict):
        if isinstance(value.get('path'),str) and isinstance(value.get('sha256'),str):
            p=Path(value['path']);p=p if p.is_absolute() else root/p
            assert sha(p.read_bytes())==value['sha256'],p
            pins.append(value)
        for child in value.values():verify(child)
    elif isinstance(value,list):
        for child in value:verify(child)
verify(review)
for name in ['INDEPENDENT_REVIEW.json','candidate02-sources.json','observed-exits.json']:
    (out/('FINAL_SOURCES.json' if name=='candidate02-sources.json' else name)).write_bytes((local/name).read_bytes())
members=[]
with zipfile.ZipFile(out/'RAW_EVIDENCE.zip','w',zipfile.ZIP_DEFLATED) as z:
    for path in sorted(local.rglob('*')):
        if not path.is_file() or path.name in ['commit-verification.json','delivery-verification.json']:continue
        data=path.read_bytes();name=path.relative_to(local).as_posix();z.writestr(name,data)
        members.append({'path':name,'sha256':sha(data),'bytes':len(data)})
write(out/'RAW_EVIDENCE.MEMBERS.json',members)
manifest={'status':'FOCUSED_PASS_FINAL_MODULE_QUALIFICATION_OPEN','parentCommit':'103b1a9861d5f0d7d059842239d3c472010a2203',
 'sourceCount':632,'candidate':'candidate02','cases':checks,'package':'PASS','reviewPinsVerified':len(pins),
 'rawMembers':len(members),'retainedSaveMembers':sum('.ddsave' in x['path'] for x in members),
 'limits':['No final INT-05 acceptance or all-profile qualification.','Three inherited genuine AwaitingCheck producer gaps remain; actual clock checks do not establish public pending-check routes.',
 'No gameplay,save grammar,authority or production promotion.','Candidate01 source archive includes four extra noncompiled C# files; actual report inventories independently bind the632 compiled files.'],
 'files':[{'path':p.name,'sha256':sha(p.read_bytes()),'bytes':p.stat().st_size} for p in sorted(out.iterdir()) if p.is_file() and p.name!='MANIFEST.json']}
write(out/'MANIFEST.json',manifest)
print(json.dumps({k:manifest[k] for k in ['sourceCount','candidate','reviewPinsVerified','rawMembers','retainedSaveMembers']}))
