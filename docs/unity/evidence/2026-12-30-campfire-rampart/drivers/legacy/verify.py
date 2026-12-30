from pathlib import Path
import hashlib, json
root = Path(__file__).resolve().parent
run = root / 'retained-a2'
eng = root.parent.parent
ref = eng / 'artifacts/shelter/validation/FreshCombat/Unity'
arts = eng / 'artifacts/rampart'
compiled = arts / 'release' / (root / 'release-folder.txt').read_text(encoding='utf-8-sig').strip()
committed = eng.parent / 'docs/unity/evidence/2026-12-30-campfire-shelter/traces/Unity'
def sha(f):
    return hashlib.sha256(f.read_bytes()).hexdigest().upper()
def load(f):
    return json.loads(f.read_text(encoding='utf-8-sig'))
def check(yes, why):
    if not yes:
        raise RuntimeError(why)
def rows(f):
    z = f.read_text(encoding='utf-8-sig').splitlines()
    check(z[0].startswith('TEST_ONLY.campfire-finish-v1-a2-'), str(f))
    check(z[4].startswith('Revision\tRound\tActor\tCommand'), str(f))
    return z
def norm(z):
    r = z.split('\t')
    if r[0].isdigit() and len(r)>=7:
        r[6] = ', '.join(sorted(r[6].split(', ')))
    return '\t'.join(r)
def sequence_digest(z):
    return hashlib.sha256(('\n'.join(norm(r) for r in z[4:])+'\n').encode('utf-8')).hexdigest().upper()
inputs = load(root/'inputs.json')
assemblies=load(run/'dlls.json')
for file, val in assemblies.items():
    check(sha(compiled/f'Decennium.Foundation.{file}.dll')==val, file)
check(load(compiled/'results.json')['status']=='PASS','release')
check(sha(arts/'source.patch')==(root/'release-patch.txt').read_text(encoding='utf-8-sig').strip(),'patch drift')
source = load(arts/'source.json')
for path, val in source.items():
    check(sha(eng/path)==val.upper(), path)
continued = load(run/'continued.json')
check({k['seed'] for k in continued} == {1,2,3,4,9,14,19,816} and len(continued)==8, 'incomplete suite')
records=[]
for k in sorted(continued,key=lambda z:z['seed']):
    n=k['seed']
    orig=ref/f'a2-{n}'
    check(k['openedAt']==124 and k['profile']=='a2', str(n))
    seal=load(committed/f'a2-{n}/sealed.json')
    for suffix in ['opening.ddsave','terminal.ddsave','tsv']:
        file=f'seed{n}.{suffix}'
        check(sha(orig/file)==inputs[str(n)][file]==k[suffix]['reference']==seal['sha256'][file],file)
        check(sha(run/file)==k[suffix]['continued'],file)
        if suffix!='tsv':
            check(k[suffix]['reference']==k[suffix]['continued'],file)
    a,b=rows(orig/file),rows(run/file)
    check(a[0]==b[0] and a[2]==b[2] and sorted(a[1].split('  '))==sorted(b[1].split('  ')),file+' opening')
    check(len(a)==len(b) and all(norm(x)==norm(y)for x,y in zip(a[4:],b[4:])), file+' rows')
    changed=sum(x!=y for x,y in zip(a[4:],b[4:]))
    check(changed==k['reorderedHpFields'],file+' reorders')
    check([int(r.split('\t')[0]) for r in b[5:-3]]==list(range(125,k['end']+1)),file+' sequence')
    outcome, revision, _, rounds=b[-1].split()
    check(revision==f"r{k['end']}" and outcome==k['outcome'] and len(b[5:-3])==k['commandRows'],file+' terminal')
    records.append(dict(seed=n,outcome=outcome,rounds=int(rounds),end=k['end'],commands=k['commandRows'],
      hpListReorders=changed,openingSha256=k['opening.ddsave']['continued'],terminalSha256=k['terminal.ddsave']['continued'],
      originalTsvSha256=k['tsv']['reference'],continuedTsvSha256=k['tsv']['continued'],normalizedTraceSha256=sequence_digest(b),
      rosterOrderChanged=a[1]!=b[1],displayKeyChanged=a[3]!=b[3]))
total=sum(r['commands'] for r in records)
hp=sum(r['hpListReorders'] for r in records)
roster=sum(r['rosterOrderChanged'] for r in records)
keys=sum(r['displayKeyChanged'] for r in records)
result=dict(status='PASS',scope='TEST_ONLY Campfire a2 saved opening continuation by the Rampart release C# assemblies',startingRevision=124,
 referenceCommit='873b7b576',referenceFolder='docs/unity/evidence/2026-12-30-campfire-shelter/traces/Unity',
 assemblies=assemblies,patchSha256=sha(arts/'source.patch'),sourceFileCount=len(source),sourceIndexSha256=sha(arts/'source.json'),inputHashesSha256=sha(root/'inputs.json'),
 continuedJsonSha256=sha(run/'continued.json'),driverSha256=sha(root/'continue-driver.cs.txt'),runnerSha256=sha(root/'continue.ps1'),
 exactOpeningSaves=8,exactTerminalSaves=8,commandRows=total,hpListReorders=hp,rosterOrderChanges=roster,displayKeyChanges=keys,
 traceComparison='From the column header through the terminal line. UTF-8 with LF, trailing LF. Sort HP deltas in column seven of numeric rows only, retaining duplicates. Hashes before and after normalization listed per seed.',
 runs=records)
(run/'summary.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
text=f'''# Campfire a2 save continuations

All eight historical a2 encounters resumed at revision 124 under the new TEST_ONLY release. The original opening and terminal save bytes matched for all eight seeds. The continuation runner used the original party profile and selected native commands until combat ended. It compared {total:,} commands with the Unity evidence in commit \x60873b7b576\x60. Preparation was already present in the opening saves.

| Seed | Outcome | Rounds | Last revision | Commands | Opening and terminal bytes |
| ---: | --- | ---: | ---: | ---: | --- |
'''
for r in records:
    text+=f"| {r['seed']} | {r['outcome']} | {r['rounds']} | {r['end']} | {r['commands']} | Exact |\n"
text+=f'''
The C# continuation and Unity reference can print the roster in different orders after save decoding. This occurred in {roster} cases. The opening display key changed in {keys} cases because it includes that text. The comparison verified each profile, the opening hash line and the player and enemy positions independently of roster order.

All lines from the column header through the terminal state match after accounting for {hp} reordered lists of simultaneous HP changes. The [summary](summary.json) records the raw file hashes, save hashes, normalized trace hashes and source fingerprints. The [runner report](continued.json) and [assembly hashes](dlls.json) are included.

This is a C# compatibility test of the prior a2 saves. Fresh Rampart Unity encounters and player validation are separate.
'''
(run/'README.md').write_text(text,encoding='utf-8')
print(total,hp,roster,keys)
for f in ['continued.json','dlls.json','summary.json','README.md']:
    print(f,sha(run/f))
