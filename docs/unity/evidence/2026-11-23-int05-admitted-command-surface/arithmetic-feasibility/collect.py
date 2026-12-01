from pathlib import Path
import hashlib, json, subprocess, zipfile

root = Path(__file__).resolve().parents[5]
out = Path(__file__).resolve().parent
art = root / 'engine/artifacts/admitted-command-surface'
arithmetic = art / 'arithmetic-feasibility'
magic = art / 'magic-result-witnesses'
read = lambda p: json.loads(p.read_text(encoding='utf-8-sig'))
sha = lambda b: hashlib.sha256(b).hexdigest()
def write(p, value):
    p.write_text(json.dumps(value, indent=2)+'\n', encoding='utf-8')
def path_key(p):
    p = p.replace('\\', '/')
    return p if p.startswith('engine/') else 'engine/'+p

inventories = {}
for label, folder in [('arithmetic', arithmetic), ('magic', magic)]:
    for p in sorted(folder.glob('candidate*-sources.json')):
        value = read(p)
        rows = value if isinstance(value, list) else value['sources']
        inv = {path_key(x['path']): x['sha256'] for x in rows}
        with zipfile.ZipFile(p.with_suffix('.zip')) as archive:
            for name, digest in inv.items():
                assert sha(archive.read(name)) == digest, (label, p.name, name)
        inventories[(label, p.name.split('-')[0])] = inv
final = inventories[('arithmetic', 'candidate02')]
assert len(final) == 633
for name, digest in final.items():
    assert sha((root/name).read_bytes()) == digest, name

reports = []
for label, folder in [('arithmetic', arithmetic), ('magic', magic)]:
    for p in sorted(folder.rglob('results.json')):
        relative = p.relative_to(folder).as_posix()
        candidate = relative.split('/')[0].split('-')[0]
        inv = inventories[(label, candidate)]
        v = read(p)
        for row in v.get('sourceHashes', []):
            name = path_key(row['path'])
            expected = inv.get(name)
            if expected is None:
                expected = sha((root/name).read_bytes())
            assert expected == row['sha256'], (relative, name)
        reports.append({'group': label, 'candidate': candidate, 'path': relative,
                        'status': v['status'], 'cases': v.get('cases', [])})
current = [x for x in reports if x['group']=='arithmetic' and x['candidate']=='candidate02']
assert all(x['status']=='PASS' for x in current)
assert sum(len(x['cases']) for x in current) == 4
assert any('-package/' in x['path'] for x in current)
assert all(c['Passed'] for r in current for c in r['cases'])

pin_counts = {}
for label, folder in [('arithmetic', arithmetic), ('magic', magic)]:
    review = read(folder/'INDEPENDENT_REVIEW.json')
    assert review['status'] == 'NO_REMAINING_BLOCKER_FOUND_IN_REVIEWED_INCREMENT'
    count = [0]
    def verify(value):
        if isinstance(value, dict):
            if isinstance(value.get('path'), str) and isinstance(value.get('sha256'), str):
                name = value['path'].replace('\\', '/')
                digest = value['sha256']
                # Earlier review source pins bind its own frozen source archive, not later source.
                if inventories[(label, 'candidate02')].get(name) == digest:
                    pass
                elif 'commit' in value:
                    assert sha(subprocess.check_output(['git','show',value['commit']+':'+name])) == digest
                else:
                    p = Path(value['path'])
                    if not p.is_absolute(): p = root/p
                    assert sha(p.read_bytes()) == digest, str(p)
                count[0] += 1
            for x in value.values(): verify(x)
        elif isinstance(value, list):
            for x in value: verify(x)
    verify(review)
    pin_counts[label] = count[0]
    write(out/('INDEPENDENT_REVIEW.json' if label=='arithmetic' else 'EARLIER_MAGIC_REVIEW.json'), review)

write(out/'FINAL_SOURCES.json', [{'path':p,'sha256':h} for p,h in sorted(final.items())])
write(out/'GPT_ARITHMETIC_DECISION.json', read(arithmetic/'GPT_ARITHMETIC_DECISION.json'))
write(out/'REMAINING_ARITHMETIC_CENSUS.json', read(arithmetic/'INDEPENDENT_REVIEW.json')['remainingFiniteSourceCensus'])
members = []
with zipfile.ZipFile(out/'RAW_EVIDENCE.zip','w',zipfile.ZIP_DEFLATED) as archive:
    for label, folder in [('arithmetic', arithmetic), ('magic', magic)]:
        for p in sorted(folder.rglob('*')):
            if not p.is_file() or p.name in ['exact-files.json','commit-verification.json','delivery-verification.json']: continue
            name = label+'/'+p.relative_to(folder).as_posix()
            data = p.read_bytes();archive.writestr(name,data)
            members.append({'path':name,'sha256':sha(data),'bytes':len(data)})
write(out/'RAW_EVIDENCE.MEMBERS.json', members)
manifest = {'status':'FOCUSED_IMPLEMENTATION_PASS_FINAL_MODULE_OPEN',
    'parentCommit':'42da8b3eec2ee0302c83497b02b10314c4cd81bc','candidate':'arithmetic/candidate02',
    'compiledSources':633,'currentBuildCases':4,'staticPackage':'PASS','reviewPinsVerified':pin_counts,
    'reports':reports,'retainedSaveMembers':sum(x['path'].endswith('.ddsave') for x in members),
    'limits':[
        'Magic candidate01 three genuine result cases and candidate02 one denial case are separately bound earlier-build evidence, without pass transfer.',
        'Arithmetic candidate01 failed compilation with zero tests; its captured source archive is labeled without a compiler-report inventory.',
        'Only the three enumerated arithmetic proofs are implemented here; other audited sites require their individual branch/order/disclosure and reachability dispositions.',
        'GPT agreed the bounded representation, not this implementation or final module acceptance.',
        'Final single-build regression, all-profile/branch/purity/performance qualification and five complete paths remain open.'],
    'files':[{'path':p.name,'sha256':sha(p.read_bytes()),'bytes':p.stat().st_size}
             for p in sorted(out.iterdir()) if p.is_file() and p.name!='MANIFEST.json']}
write(out/'MANIFEST.json', manifest)
print(json.dumps({k:manifest[k] for k in ['compiledSources','currentBuildCases','reviewPinsVerified','retainedSaveMembers']}))
