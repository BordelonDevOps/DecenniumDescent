"""Retain observed Overwatch evidence only; coordinator invokes after all selected runs finish."""
import argparse, importlib.util, re
from datetime import datetime, timezone
import pathlib
spec = importlib.util.spec_from_file_location('overwatch_evidence', pathlib.Path(__file__).with_name('Evidence-Common.py'))
c = importlib.util.module_from_spec(spec); spec.loader.exec_module(c)
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--build', required=True)
parser.add_argument('--inputs', required=True)
parser.add_argument('--static', required=True)
parser.add_argument('--focused', action='append', required=True, help='Artifact-relative results.json; repeatable, final build only')
parser.add_argument('--compatibility', action='append', required=True, help='Artifact-relative results.json; earlier build identity retained')
parser.add_argument('--legacy', required=True, help='Artifact-relative actual selected older-input legacy report')
parser.add_argument('--five-path-report', required=True, help='Artifact-relative actual five-paths.txt')
parser.add_argument('--terminals', default='TERMINAL_EVIDENCE.json')
parser.add_argument('--expected-inputs', type=int, required=True)
parser.add_argument('--expected-focused', type=int, required=True)
parser.add_argument('--expected-legacy', type=int, default=56)
parser.add_argument('--driver', action='append', default=[], help='Actual driver results.json, if run separately')
args = parser.parse_args()
race_path = c.ARTIFACT / 'BUILD_INPUT_RACE.json'
race = c.read(race_path) if race_path.exists() else None
if race: assert race['status'] == 'NOT_FINAL_QUALIFICATION'
final = c.bounded(args.build, 'run-'); frozen_dir = c.bounded(args.inputs, 'inputs-')
static_dir = c.bounded(args.static, 'static-')
assert final.parent == frozen_dir.parent == static_dir.parent == c.ARTIFACT
assert not race or final.name != race['build'], 'A disclosed build-input race cannot be final qualification.'
assert c.git('rev-parse', 'HEAD').decode().strip() == c.BASE
assert c.git('branch', '--show-current').decode().strip() == 'Engine'
engine_paths = c.validate_allowlist()
report = c.read(final / 'results.json'); assert report['coreCompilation'] == report['status'] == 'PASS'
final_inventory = c.inventory(report)
frozen, frozen_inventory = c.verify_frozen(frozen_dir)
assert final_inventory == frozen_inventory and len(final_inventory) == args.expected_inputs
for path, digest in final_inventory.items(): assert c.sha(c.ROOT / 'engine' / path) == digest, path
assert {p for p in engine_paths if p.endswith('.cs')} <= {'engine/' + p for p in final_inventory}
terminals_path = c.bounded(args.terminals); terminals = c.read(terminals_path)
executions = terminals['executions']
def terminal(role, path, success=True):
    relative = path.relative_to(c.ARTIFACT).as_posix()
    found = [x for x in executions if x['role'] == role and x['artifact'].replace('\\', '/') == relative]
    assert len(found) == 1, ('Missing or duplicate actual terminal', role, relative)
    value = found[0]
    assert value.get('chunk_id') and isinstance(value.get('exit_code'), int), value
    if success: assert value['exit_code'] == 0, value
    return value
terminal('build', final / 'results.json'); terminal('freeze', frozen_dir)
terminal('static', static_dir / 'results.json'); terminal('source', c.ARTIFACT / 'SOURCE_BINDING_VERIFICATION.json')
static_report = c.read(static_dir / 'results.json'); assert static_report['status'] == 'PASS'
binding = c.read(c.ARTIFACT / 'SOURCE_BINDING_VERIFICATION.json')
supplement = c.read(c.ARTIFACT / 'SUPPLEMENTAL_AUTHORITY_VERIFICATION.json')
assert binding['status'] == supplement['status'] == 'PASS'
assert binding['bindings'] and supplement['authorities']
assert len({(x['revision'],x['path']) for x in binding['bindings']}) == len(binding['bindings'])
assert binding['projectionSha256'] == c.sha(c.ROOT / 'engine/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs')
for source in binding['bindings'] + supplement['authorities']:
    raw = c.blobs([source['revision'] + ':' + source['path']])[0]
    c.verify(raw, source, 'expectedSha256')

def owning_run(path):
    relative = path.relative_to(c.ARTIFACT)
    assert relative.parts[0].startswith('run-')
    return c.ARTIFACT / relative.parts[0]

selected_reports = []
def execution_report(value, role, final_only=False):
    path = c.bounded(value); result = c.read(path); run = owning_run(path)
    assert not race or run.name != race['build'], 'A raced candidate supplies no selected passing qualification credit.'
    assert result['status'] == 'PASS' and result['passed'] == result['testsDiscovered'] > 0
    assert len(result['cases']) == result['testsDiscovered'] and all(x['Passed'] for x in result['cases'])
    names = [x['Name'] for x in result['cases']]; assert len(names) == len(set(names))
    own_inventory = c.inventory(c.read(run / 'results.json'))
    assert c.inventory(result) == own_inventory
    if final_only: assert run == final and own_inventory == final_inventory
    assert len(result['binaryHashes']) == 4
    for binary in result['binaryHashes']: assert c.sha(run / binary['path']) == binary['sha256']
    terminal(role, path)
    selected_reports.append(dict(c.row(path), role=role, build=run.name, passed=len(names), cases=names,
        sourceDifferencesFromFinal=c.changed_sources(own_inventory, final_inventory)))
    return path, names

focused_names = []
for value in args.focused:
    path, names = execution_report(value, 'focused', True); focused_names += names
direct_names = [x['Name'] for x in report['cases']]
assert direct_names and all(x['Passed'] for x in report['cases'])
focused_union = set(focused_names) | set(direct_names)
assert len(focused_names) == len(set(focused_names)) and len(focused_union) == args.expected_focused
assert all(x.startswith('campfire_overwatch_') for x in focused_union)
for value in args.driver:
    path, names = execution_report(value, 'driver', True)
    assert set(names) <= focused_union
compat_names = []
for value in args.compatibility:
    path, names = execution_report(value, 'compatibility'); compat_names += names
selection = c.read(c.ARTIFACT / 'COMPATIBILITY_SELECTION.json')
compatibility_executions = len(compat_names)
compat_names = sorted(set(compat_names))
selected_names = [x['name'] if isinstance(x,dict) else x for x in selection['cases']]
assert len(selected_names) == len(set(selected_names)) > 0
assert len(compat_names) == len(selected_names) and set(compat_names) == set(selected_names)
assert not focused_union.intersection(compat_names)

legacy_path = c.bounded(args.legacy); legacy = c.read(legacy_path); legacy_run = owning_run(legacy_path)
assert not race or legacy_run.name != race['build'], 'A raced candidate supplies no selected legacy qualification credit.'
assert legacy['status'] == 'PASS' and len(legacy['cases']) == args.expected_legacy
assert len({x['path'] for x in legacy['cases']}) == args.expected_legacy and all(x['byteEqual'] for x in legacy['cases'])
assert c.inventory(legacy) == c.inventory(c.read(legacy_run / 'results.json'))
terminal('legacy', legacy_path)
for binary in legacy['binaryHashes']: assert c.sha(legacy_run / binary['path']) == binary['sha256']
for saved in legacy['cases']:
    raw = c.data(c.ROOT / 'engine' / saved['path']); c.verify(raw, saved, 'originalSha256')
    assert saved['originalSha256'] == saved['currentCodecSha256']

five_path = c.bounded(args.five_path_report); assert owning_run(five_path) == final
matches = re.findall(r'^Commands=(\d+); bytes=(\d+); five equal final saves\.$', '\n'.join(c.data(five_path).decode('utf-8-sig').splitlines()), re.M)
assert len(matches) == 1
commands, length = map(int, matches[0]); assert commands > 0 and length > 0
five_saves = [five_path.parent / ('campfire-overwatch-path-' + str(i) + '.ddsave') for i in range(5)]
assert all(len(c.data(p)) == length for p in five_saves) and len({c.sha(p) for p in five_saves}) == 1
assert any(five_path.is_relative_to(c.bounded(x).parent) for x in args.focused + args.driver) or any(
    '/saves/' + name + '/' in five_path.as_posix() for name in direct_names) or (five_path.parent == final/'saves' and direct_names == ['campfire_overwatch_actual_two_targets_and_five_paths']), 'Five-path output must belong to an actual selected passing run.'

runs = sorted(p for p in c.ARTIFACT.glob('run-*') if p.is_dir())
assert runs and final in runs
assert c.ARTIFACT / 'run-20261210T141814333Z-f7540b84' in runs, 'Retain the observed first failed genesis candidate.'
frozen_dirs = sorted(p for p in c.ARTIFACT.glob('inputs-*') if p.is_dir())
inventories = {}; archives = []
for directory in frozen_dirs:
    value, hashes = c.verify_frozen(directory); inventories[directory.name] = hashes
    archives.append(dict(c.row(directory / 'compiler-inputs.zip'), directory=directory.name,
        count=len(hashes), archiveBytes=len(c.data(directory / 'compiler-inputs.zip')), archiveSha256=value['archiveSha256']))
    c.write(c.EVIDENCE / 'inputs' / directory.name / 'source-inventory.json', c.data(directory / 'source-inventory.json'))

candidates = []; payload_files = set(); retained_reports = []
for run in runs:
    result = c.read(run / 'results.json'); process = terminal('build', run / 'results.json', False)
    assert process['inputs'] in inventories
    archived_inventory = inventories[process['inputs']]
    reported_inventory = c.inventory(result) if result.get('sourceHashes') else {}
    input_delta = c.changed_sources(archived_inventory, reported_inventory) if reported_inventory else []
    raced = bool(race and run.name == race['build'])
    if raced:
        assert process['inputs'] == race['prebuildArchive'] and run != final
        race_source = race['path'].removeprefix('engine/')
        assert archived_inventory.get(race_source) == race['beforeSha256']
        assert reported_inventory.get(race_source) in {race['beforeSha256'], race['afterSha256']}
        assert all(x['path'] == race_source for x in input_delta), 'Undisclosed candidate source mismatch.'
    elif reported_inventory:
        assert not input_delta, ('Undisclosed archive/report mismatch', run.name, input_delta)
    dlls = [c.row(p) for p in sorted(run.glob('*.dll'))]
    assert len(dlls) <= 4, run
    complete = result.get('coreCompilation') == 'PASS'
    if complete: assert len(dlls) == 4 and all(x['bytes'] > 0 for x in dlls)
    else: assert result['status'] != 'PASS' and process['exit_code'] != 0
    candidates.append({'build': run.name, 'inputs': process['inputs'], 'reportStatus': result['status'],
        'compilation': result.get('coreCompilation', 'NOT ESTABLISHED'), 'observedExitCode': process['exit_code'],
        'dlls': [dict(x, successfulAssemblyArtifact=complete and x['bytes'] > 0) for x in dlls],
        'note': 'DLL presence, especially zero-byte Headless output, is not compilation or gameplay success.' if not complete else '',
        'sourceDifferencesFromFinal': c.changed_sources(reported_inventory or archived_inventory, final_inventory),
        'prebuildArchiveDifferencesFromFinal': c.changed_sources(archived_inventory, final_inventory),
        'reportedInventoryMatchesArchive': not input_delta if reported_inventory else None,
        'archiveToReportedInventoryDifferences': input_delta,
        'exactBuildInputProvenance': 'NOT_ESTABLISHED_DISCLOSED_RACE' if raced else 'ARCHIVE_MATCHES_REPORTED_INVENTORY' if reported_inventory else 'REPORT_INVENTORY_UNAVAILABLE',
        'qualificationCredit': 'NONE_DISCLOSED_RACE' if raced else 'Only explicitly selected passing reports',
        'raceDisclosure': c.row(race_path) if raced else None})
    for p in c.tree(run):
        if p.suffix.lower() not in {'.json', '.jsonl', '.txt', '.log', '.dll', '.ddsave'}: continue
        payload_files.add(p)
        if p.suffix.lower() in {'.json', '.jsonl', '.txt', '.log'}:
            c.write(c.EVIDENCE / 'runs' / p.relative_to(c.ARTIFACT), c.data(p)); retained_reports.append(c.row(p))
            if p.name == 'results.json':
                for binary in c.read(p).get('binaryHashes', []): assert c.sha(run / binary['path']) == binary['sha256']
assert {x['inputs'] for x in candidates} == set(inventories), 'Unpaired archive or candidate.'
for directory in frozen_dirs: payload_files.update(c.tree(directory))
for directory in sorted(p for p in c.ARTIFACT.glob('static-*') if p.is_dir()):
    for p in c.tree(directory):
        if p.suffix.lower() in {'.json', '.jsonl', '.txt', '.log'}:
            payload_files.add(p); c.write(c.EVIDENCE / 'runs' / p.relative_to(c.ARTIFACT), c.data(p))

required = ['GPT_SCOPE_REQUEST.json', 'GPT_SCOPE_RESPONSE.json', 'GPT_SCOPE_ACKNOWLEDGEMENT.json', 'SOURCE_GRANT_CORRECTION.json',
    'INDEPENDENT_CORE_REVIEW.json', 'INDEPENDENT_EFFECTS_REVIEW.json']
for name in required: assert (c.ARTIFACT / name).is_file(), name
assert (c.EVIDENCE / 'MODULE_DEFINITION.md').is_file()
reviews = []
for p in sorted(c.ARTIFACT.iterdir()):
    if p.is_file() and p.suffix.lower() in {'.json', '.jsonl', '.md', '.py', '.ps1', '.txt', '.log'}:
        if p.name in {'RETENTION_MANIFEST.json', 'REVIEW_PACKET.json', 'STAGING_RESULT.json'}: continue
        payload_files.add(p); c.write(c.EVIDENCE / 'support' / p.name, c.data(p))
        if 'REVIEW' in p.stem and p.suffix == '.json': reviews.append(c.row(p))
assert len(reviews) >= 2, 'Retain independent Core and effects reviews; any further reviews are also included.'
for p in c.tree(c.EVIDENCE):
    if p.name not in {'QUALIFICATION_SUMMARY.json', 'README.md'}: payload_files.add(p)
payload_files.add(c.ROOT / c.PREDECESSOR)
payload_files.add(c.ROOT / c.PREDECESSOR_ACK)
for saved in legacy['cases']: payload_files.add(c.ROOT / 'engine' / saved['path'])
retention = c.ARTIFACT / ('retained-evidence-' + final.name + '.zip')
assert not retention.exists(), 'Never overwrite retained evidence; use a new exact candidate.'
manifest = []
with c.zipfile.ZipFile(c.extended(retention), 'w', c.zipfile.ZIP_DEFLATED) as archive:
    for p in sorted(payload_files):
        name = p.relative_to(c.ROOT).as_posix(); raw = c.data(p)
        archive.writestr(name, raw); manifest.append({'path': name, 'bytes': len(raw), 'sha256': c.hashlib.sha256(raw).hexdigest()})
    archive.writestr('MANIFEST.json', (c.json.dumps({'base': c.BASE, 'build': final.name, 'members': manifest}, indent=2) + '\n').encode())
with c.zipfile.ZipFile(c.extended(retention)) as archive:
    assert archive.testzip() is None
    for member in manifest: c.verify(archive.read(member['path']), member)
c.write_json(c.ARTIFACT / 'RETENTION_MANIFEST.json', {'archive': c.row(retention), 'members': manifest})
summary = {'status': 'PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING', 'baseCommit': c.BASE, 'build': final.name,
    'finalCompilerArchive': frozen_dir.name, 'expectations': {'compilerInputs': args.expected_inputs, 'focusedCases': args.expected_focused, 'legacyInputs': args.expected_legacy}, 'compilerInputs': len(final_inventory), 'exactEngineFiles': engine_paths,
    'engineArtifacts': [c.row(c.ROOT / p, c.ROOT) for p in engine_paths],
    'directCase': report['cases'], 'focused': {'passed': len(focused_union), 'total': args.expected_focused, 'distinctCases': sorted(focused_union),
        'directCaseCountedOnce': True, 'reports': [x for x in selected_reports if x['role'] == 'focused']},
    'compatibility': {'passed': len(compat_names), 'distinctCases': compat_names,
        'retainedPassingExecutions': compatibility_executions, 'overlappingExecutionsNotCountedAsAdditionalCases': True,
        'reports': [x for x in selected_reports if x['role'] == 'compatibility']},
    'staticValidation': dict(c.row(static_dir / 'results.json'), status='PASS',
        timing='Use retained report timestamps and terminal evidence for actual execution timing. Collector verifies final raw compiler input hashes; it does not rerun static checks.'),
    'buildInputRace': c.row(race_path) if race else None,
    'sourceBindingCount': len(binding['bindings']), 'supplementalAuthorityCount': len(supplement['authorities']),
    'completePaths': [{'state': 'actual source-built two-target movement Overwatch continuation', 'modes': 5,
        'commands': commands, 'bytes': length, 'saves': [c.row(p) for p in five_saves]}],
    'completePathReport': c.row(five_path), 'legacySavedBytes': legacy['cases'],
    'legacyReport': dict(c.row(legacy_path), build=legacy_run.name,
        sourceDifferencesFromFinal=c.changed_sources(c.inventory(legacy), final_inventory)),
    'compilerArchives': archives, 'candidates': candidates,
    'saveArtifacts': [c.row(p) for p in c.tree(final) if p.suffix == '.ddsave'],
    'earlierCandidateSaveArtifacts': [c.row(p) for run in runs if run != final for p in c.tree(run) if p.suffix == '.ddsave'],
    'binaryHashes': [c.row(p) for p in sorted(final.glob('*.dll'))],
    'earlierCandidateBinaryHashes': [c.row(p) for run in runs if run != final for p in sorted(run.glob('*.dll'))],
    'retainedRunReports': retained_reports, 'terminalEvidence': c.row(terminals_path), 'reviews': reviews,
    'retentionArchive': c.row(retention), 'predecessorPublication': c.row(c.ROOT / c.PREDECESSOR, c.ROOT),
    'predecessorPublicationAcknowledgement': c.row(c.ROOT / c.PREDECESSOR_ACK, c.ROOT),
    'limits': ['TEST_ONLY source-built Soldier movement-entry/inside Overwatch on the fixed ten-actor calibration; no full fight or Unity/production claim.',
        'Ally-attack and reveal trigger producers remain explicitly unavailable; no Staggered Push completion or optional Overwatch upgrade is claimed.',
        'Deliberately detached controls retain their mechanical labels; actual positioned actors reached through public commands establish genuine movement and obstruction history.',
        'Every earlier candidate, failed static report, source archive and emitted assembly is retained with its actual report and observed terminal identity. DLL presence alone does not establish success.',
        'Earlier-build compatibility or legacy checks retain their actual build and explicit source delta; they are not relabeled as final-build execution.',
        'Focused, affected compatibility, strict codec byte preservation, static/source reviews and actual GPT review are distinct evidence boundaries.',
        'Actual GPT final review and Codex concurrence remain pending.'],
    'capturedUtc': datetime.now(timezone.utc).isoformat()}
c.write_json(c.EVIDENCE / 'QUALIFICATION_SUMMARY.json', summary)
print(c.json.dumps({'build': final.name, 'inputs': len(final_inventory), 'engineFiles': len(engine_paths),
    'focused': len(focused_union), 'compatibility': len(compat_names), 'legacy': len(legacy['cases']), 'candidates': len(candidates),
    'retentionArchive': c.row(retention)}))
