import pathlib,json,hashlib,itertools
repo=pathlib.Path('/workspace/scratch/d6e493f47afd/int05-review-care');p=repo/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/care-facts';h=lambda b:hashlib.sha256(b).hexdigest();target=next(x for x in json.loads((p/'review.json').read_text())['evidencePins'] if x['path'].endswith('/named-cases.json'));actual=(p/'qualified-named-cases.json').read_bytes();names=json.loads(actual);assert names==json.loads((p/'focused.json').read_text())['requestedCaseNames'];names[0]=json.loads((p/'build.json').read_text())['cases'][0]['Name'];hits=[]
for order in itertools.permutations(names):
 old=(json.dumps(order,indent=2)+'\n').replace('\n','\r\n').encode()
 if h(old)==target['sha256']:hits.append((order,old))
assert len(hits)==1
order,old=hits[0];out={'pin':target,'qualifiedList':{'file':'qualified-named-cases.json','bytes':len(actual),'sha256':h(actual),'matchesQualifiedFocusedNames':True},'reconstructionMatches':1,'reconstructedNames':order,'interpretation':'Exact earlier list bytes reconstructed. It excludes the initial medical build case, includes Wound, and starts with Guidance. Qualified list excludes the final Wound build case and includes medical. No earlier focused execution is inferred.'};pathlib.Path('/tmp/int05-care-earlier-named-cases.json').write_bytes(old);pathlib.Path('/tmp/int05-care-case-list-note.json').write_text(json.dumps(out,indent=2))
r=pathlib.Path('/tmp/int05-verification/care');probe=json.loads((r/'stock-probe.json').read_text(encoding='utf-8-sig'));assert len(probe['rows'])==8 and all(x['Availability']=='Withheld' for x in probe['rows']);assert all(h((pathlib.Path(probe['assemblyRoot'])/x['name']).read_bytes())==x['sha256'] for x in probe['assemblyHashes'])
saves=[]
for f in sorted(p.glob('*.ddsave')):
 matches=list(r.rglob(f.name));saves.append({'file':f.name,'freshCopies':[str(x) for x in matches],'matches':[x.read_bytes()==f.read_bytes() for x in matches],'committedSha256':h(f.read_bytes())})
pathlib.Path('/tmp/int05-care-saves.json').write_text(json.dumps(saves,indent=2));print([(x['file'],x['matches']) for x in saves])
