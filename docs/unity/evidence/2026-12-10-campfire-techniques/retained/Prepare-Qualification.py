"""Prepare bounded source127 runners from the accepted source126 runners."""
import hashlib, json, pathlib

here = pathlib.Path(__file__).resolve().parent
prior = here.parent / 'campfire-overwatch'
root = here.parents[2]
for name in ('Freeze-Inputs.py', 'Run-Focused.ps1', 'Check-Sources.py'):
    text = (prior/name).read_text(encoding='utf-8-sig')
    text = text.replace('source-built movement Overwatch', 'source-built Covering Fire and Warning Shot')
    text = text.replace('^campfire_overwatch_', '^campfire_techniques_')
    text = text.replace('for Overwatch, forced movement, poison, rest, conditions, timing, healing and class resources',
                        'for selected techniques and inherited Overwatch, poison, rest, conditions, timing, healing and class resources')
    (here/name).write_text(text, encoding='utf-8')

supplement = json.loads((prior/'SUPPLEMENTAL_AUTHORITIES.json').read_text(encoding='utf-8-sig'))
supplement['scope'] = 'Supplemental pinned authorities for source127 selected techniques and inherited source126; distinct from compiled provenance.'
(here/'SUPPLEMENTAL_AUTHORITIES.json').write_text(json.dumps(supplement, indent=2)+'\n', encoding='utf-8')

# Preserve the existing 56 original input selections and add only the five
# actual accepted corrected source126 final paths, never component controls.
text = (prior/'Check-LegacySaves.ps1').read_text(encoding='utf-8-sig')
needle = "$codec=[Decennium.Foundation.SnapshotCodec]::new()"
insert = """$acceptedPath=Join-Path $engineRoot '../docs/unity/evidence/2026-12-10-campfire-overwatch/FINAL_ACCEPTANCE.json'
$accepted=Get-Content -LiteralPath $acceptedPath -Raw | ConvertFrom-Json
if($accepted.candidate -ne '4f006f8a7e17ec1d6d822347a8f5f1bf8c01048e' -or $accepted.status -ne 'ACCEPTED_BOUNDED_INCREMENT'){throw 'Expected accepted corrected source126 identity.'}
if($accepted.qualification.fivePaths.saves.Count -ne 5){throw 'Five genuine accepted source126 paths are required.'}
$inputs+=@(foreach($row in $accepted.qualification.fivePaths.saves){
    @{path=('artifacts/campfire-overwatch/'+$row.path);bytes=$row.bytes;wire=126;sha256=$row.sha256;
      origin='Accepted4f006f8a7 corrected source126 actual continuation mode; distinct paths retained despite equal bytes'}
})
if($inputs.Count -ne 61 -or @($inputs.path | Sort-Object -Unique).Count -ne 61){throw 'Expected61 original input paths.'}
$codec=[Decennium.Foundation.SnapshotCodec]::new()"""
assert text.count(needle) == 1
text = text.replace(needle, insert).replace('re-encoding of56 actual', 're-encoding of61 actual')
text = text.replace("buildReport='results.json';cases=$rows;", "additionalInputSelection='../docs/unity/evidence/2026-12-10-campfire-overwatch/FINAL_ACCEPTANCE.json';additionalInputSelectionSha256=(Get-FileHash -LiteralPath $acceptedPath -Algorithm SHA256).Hash.ToLowerInvariant();buildReport='results.json';cases=$rows;")
(here/'Check-LegacySaves.ps1').write_text(text, encoding='utf-8')

decisions = ['SOLDIER_TACTICAL_TECHNIQUE_RULE_DECISIONS.md', 'SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md']
rows = []
expected = ['a42a8204c5f46e4aa754390ec725ff6d268c84da638c2116af2da375b4d577a5',
            '347fd25579c40b792cb18e32314f13c1225158f2fa0d7f22c349bbeebf2b000d']
for name, digest in zip(decisions, expected):
    p = root/'docs/unity'/name
    data = p.read_bytes()
    actual = hashlib.sha256(data).hexdigest()
    assert actual == digest, name
    rows.append({'path':p.relative_to(root).as_posix(), 'bytes':len(data), 'sha256':actual})
(here/'OPERATIONAL_AUTHORITY_VERIFICATION.json').write_text(json.dumps({'status':'PASS', 'scope':'Exact accepted technique operational decisions and later physical ammunition amendment', 'files':rows}, indent=2)+'\n', encoding='utf-8')
print('Prepared source127 qualification runners and verified two accepted operational decision files.')
