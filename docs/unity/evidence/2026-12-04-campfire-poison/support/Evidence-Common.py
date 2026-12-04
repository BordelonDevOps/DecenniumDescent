"""Shared read-only evidence checks. Imported by coordinator-invoked packaging scripts."""
import hashlib, io, json, os, pathlib, subprocess, zipfile

ARTIFACT = pathlib.Path(__file__).resolve().parent
ROOT = ARTIFACT.parents[2]
EVIDENCE = ROOT / 'docs/unity/evidence/2026-12-04-campfire-poison'
BASE = '8c96434e30419ffcc07876c2e2103798643b8b46'
PREDECESSOR = 'docs/unity/evidence/2026-12-03-campfire-blessing/PUBLICATION_CONFIRMATION.json'
PREFIX = 'engine/com.decennium.foundation/'
MODIFIED = set('''Laboratory/Model/AmmunitionBleedRules.cs
Laboratory/Model/CampfireSourceScenario.cs
Laboratory/Model/ConditionCombatPolicy.cs
Laboratory/Model/ObservationGeometry.cs
Laboratory/Model/ObservationRules.cs
Laboratory/Model/PortableEquipment.cs
Laboratory/Model/SharedCommandAssessmentV1.cs
Laboratory/Model/SharedPeriodicRider.cs
Laboratory/Model/SharedResonance.cs
Laboratory/Model/SharedTypedDamage.cs
Laboratory/Model/SharedWorldCombatPolicy.cs
Laboratory/Model/SharedWorldRangedCombat.cs
Laboratory/Model/SourceCampfireBlessing.cs
Laboratory/Model/SourceCampfireHealing.cs
Laboratory/Model/SourceCampfireInvocation.cs
Laboratory/Model/SourceCampfireLayOnHands.cs
Laboratory/Model/SourceCampfireSmite.cs
Laboratory/Model/SourceHealingClassRules.cs
Laboratory/Model/SourceMeleeClassRules.cs
Laboratory/Model/SourceMeleeWeaponRules.cs
Laboratory/Model/SourceMercyRules.cs
Laboratory/Model/SourceSmiteHealingRules.cs
Laboratory/Model/TestOnlyClubAttackPolicy.cs
Laboratory/Model/TestOnlySharedWorldPolicy.cs
Runtime/Core/AuraOfFaithRecords.cs
Runtime/Core/CampfireBlessingProfile.cs
Runtime/Core/CampfireHealingProfile.cs
Runtime/Core/CommandHistory.cs
Runtime/Core/HuntingTrapRecords.cs
Runtime/Core/PortableEquipmentRecords.cs
Runtime/Core/Simulation.cs
Runtime/Core/SourceMeleeRecords.cs
Runtime/Core/SourceMercyRecords.cs
Runtime/Core/WorldActivityRecord.cs
Runtime/Persistence/SnapshotCodec.cs
Tests/EditMode/FoundationCases.cs'''.splitlines())
NEW_CS = set('''Laboratory/Model/SourceCampfirePoison.cs
Laboratory/Model/SourcePoisonApplications.cs
Laboratory/Model/SourcePoisonHealing.cs
Laboratory/Model/SourcePoisonRules.cs
Runtime/Core/CampfirePoisonProfile.cs
Runtime/Core/SourcePoisonEffectRecords.cs
Runtime/Core/SourcePoisonRecords.cs
Runtime/Core/SourcePoisonValidation.cs
Runtime/Persistence/SourcePoisonCodec.cs
Tests/EditMode/CampfirePoisonCases.cs
Tests/EditMode/CampfirePoisonContinuationCases.cs
Tests/EditMode/CampfirePoisonIntegrityCases.cs
Tests/EditMode/CampfirePoisonMechanicalCases.cs
Tests/EditMode/CampfirePoisonRecipeCases.cs'''.splitlines())
ENGINE_PATHS = {PREFIX + p for p in MODIFIED | NEW_CS | {p + '.meta' for p in NEW_CS}}
assert len(MODIFIED) == 36 and len(NEW_CS) == 14 and len(ENGINE_PATHS) == 64

def extended(p):
    p = pathlib.Path(p).resolve()
    return pathlib.Path('\\\\?\\' + str(p)) if os.name == 'nt' else p

def data(p): return extended(p).read_bytes()
def sha(p): return hashlib.sha256(data(p)).hexdigest()
def read(p): return json.loads(data(p).decode('utf-8-sig'))
def write(p, raw):
    p = extended(p); p.parent.mkdir(parents=True, exist_ok=True); p.write_bytes(raw)
def write_json(p, value): write(p, (json.dumps(value, indent=2) + '\n').encode())
def tree(p):
    for child in sorted(extended(p).rglob('*')):
        if child.is_file(): yield p / child.relative_to(extended(p))
def row(p, relative=ARTIFACT): return {'path': p.relative_to(relative).as_posix(), 'bytes': len(data(p)), 'sha256': sha(p)}
def bounded(value, prefix=None):
    p = (ARTIFACT / value).resolve()
    assert p.is_relative_to(ARTIFACT) and p != ARTIFACT, value
    if prefix: assert p.name.startswith(prefix), value
    return p
def inventory(report):
    rows = report['sourceHashes']
    result = {x['path'].replace('\\', '/'): x['sha256'] for x in rows}
    assert len(rows) == len(result) > 0
    return result
def changed_sources(older, newer):
    return [{'path': p, 'reportedSha256': older.get(p), 'finalSha256': newer.get(p)}
            for p in sorted(set(older) | set(newer)) if older.get(p) != newer.get(p)]
def git(*args): return subprocess.check_output(['git', *args], cwd=ROOT)
def git_paths(*args): return set(filter(None, git(*args).decode().split('\0')))
def blobs(specifications):
    stream = io.BytesIO(subprocess.check_output(['git', 'cat-file', '--batch'],
        input=('\n'.join(specifications) + '\n').encode(), cwd=ROOT))
    result = []
    for spec in specifications:
        header = stream.readline().split()
        assert len(header) == 3 and header[1] == b'blob', spec
        raw = stream.read(int(header[2])); assert stream.read(1) == b'\n'; result.append(raw)
    assert not stream.read()
    return result
def verify(raw, record, hashkey='sha256'):
    assert hashlib.sha256(raw).hexdigest() == record[hashkey], record
    if 'bytes' in record: assert len(raw) == record['bytes'], record
def validate_allowlist():
    changed = git_paths('diff', '--name-only', '-z', '--', 'engine/com.decennium.foundation')
    assert changed == {PREFIX + p for p in MODIFIED}, ('Tracked changes differ', changed)
    new = git_paths('ls-files', '--others', '--exclude-standard', '-z', '--', 'engine/com.decennium.foundation')
    assert new == {PREFIX + p for p in NEW_CS | {p + '.meta' for p in NEW_CS}}, ('New files differ', new)
    return sorted(ENGINE_PATHS)
def verify_frozen(directory):
    frozen = read(directory / 'source-inventory.json')
    assert frozen['baselineCommit'] == BASE
    archive = directory / 'compiler-inputs.zip'; assert sha(archive) == frozen['archiveSha256']
    sources = {x['path'].replace('\\', '/'): x for x in frozen['sources']}
    assert len(sources) == len(frozen['sources']) > 0
    with zipfile.ZipFile(extended(archive)) as z:
        assert z.testzip() is None and len(z.namelist()) == len(set(z.namelist())) == len(sources)
        assert set(z.namelist()) == set(sources)
        for name, source in sources.items(): verify(z.read(name), source)
    return frozen, {p: r['sha256'] for p, r in sources.items()}
