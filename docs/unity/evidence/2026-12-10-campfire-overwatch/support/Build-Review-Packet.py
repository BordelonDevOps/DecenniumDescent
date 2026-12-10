"""Package already committed Overwatch qualification; never execute tests or alter Git refs/index."""
import hashlib
import io
import json
import os
import pathlib
import subprocess
import zipfile

ARTIFACT = pathlib.Path(__file__).resolve().parent
ROOT = ARTIFACT.parents[2]
EVIDENCE = ROOT / 'docs/unity/evidence/2026-12-10-campfire-overwatch'
BASE = '31609f830063bcea1bb65451e97edeb481f8a8da'
BUNDLE_BASE = '67dc37f96fe6411e09d69b0e12a4dbd72bfb0ae8'
PREDECESSOR = ROOT / 'docs/unity/evidence/2026-12-04-campfire-poison/PUBLICATION_CONFIRMATION.json'
PREDECESSOR_ACK = ROOT / 'docs/unity/evidence/2026-12-04-campfire-poison/GPT_PUBLICATION_ACKNOWLEDGEMENT.json'
COORDINATOR_DOCS = ['docs/unity/IMPLEMENTATION_MAP.md', 'docs/unity/IMPLEMENTATION_STATUS.json',
    'docs/unity/DEVELOPMENT_BRIEF.md', 'docs/unity/DEVELOPMENT_HANDOFF.md']


def require(value, detail):
    if not value:
        raise AssertionError(detail)


def extended(path):
    path = pathlib.Path(path).resolve()
    return pathlib.Path('\\\\?\\' + str(path)) if os.name == 'nt' else path


def data(path):
    return extended(path).read_bytes()


def read(path):
    return json.loads(data(path).decode('utf-8-sig'))


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT)


def tree(path):
    expanded = extended(path)
    for child in sorted(expanded.rglob('*')):
        if child.is_file():
            yield path / child.relative_to(expanded)


def safe_name(value):
    name = value.replace('\\', '/')
    p = pathlib.PurePosixPath(name)
    require(name and not p.is_absolute() and '..' not in p.parts and ':' not in name
            and str(p) == name, ('Unsafe archive/relative path', value))
    return name


def bounded(base, value):
    name = safe_name(value)
    path = (base / name).resolve()
    require(path.is_relative_to(base.resolve()) and path != base.resolve(), value)
    return path


def blobs(specifications):
    # Raw Git bytes, never text conversion or the working-tree line-ending filter.
    for offset in range(0, len(specifications), 128):
        group = specifications[offset:offset + 128]
        stream = io.BytesIO(subprocess.check_output(
            ['git', 'cat-file', '--batch'], cwd=ROOT,
            input=('\n'.join(group) + '\n').encode()))
        for specification in group:
            header = stream.readline().split()
            require(len(header) == 3 and header[1] == b'blob', specification)
            raw = stream.read(int(header[2]))
            require(len(raw) == int(header[2]) and stream.read(1) == b'\n', specification)
            yield raw
        require(stream.read() == b'', 'Unexpected cat-file batch suffix')


def verify(raw, row, hash_key='sha256'):
    require(hashlib.sha256(raw).hexdigest() == row[hash_key], row)
    if 'bytes' in row:
        require(len(raw) == row['bytes'], row)


def member_record(name, raw):
    return {'path': name, 'bytes': len(raw), 'sha256': hashlib.sha256(raw).hexdigest()}


head = git('rev-parse', 'HEAD').decode().strip()
require(head != BASE, 'Commit the exact qualified module first.')
require(git('branch', '--show-current').decode().strip() == 'Engine', 'Expected Engine branch.')
for ancestor in (BASE, BUNDLE_BASE):
    subprocess.run(['git', 'merge-base', '--is-ancestor', ancestor, head], cwd=ROOT, check=True)

summary = read(EVIDENCE / 'QUALIFICATION_SUMMARY.json')
require(summary['status'] == 'PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING'
        and summary['baseCommit'] == BASE, 'Not the qualified pending-review Overwatch candidate.')
final = bounded(ARTIFACT, summary['build'])
report = read(final / 'results.json')
require(report['status'] == report['coreCompilation'] == 'PASS', 'Final build did not pass.')
require(summary['compilerInputs'] == len(report['sourceHashes']) == summary['expectations']['compilerInputs'] > 0, 'Unexpected compiler inventory.')
require(summary['focused']['passed'] == summary['focused']['total'] == summary['expectations']['focusedCases'] > 0
        and len(set(summary['focused']['distinctCases'])) == summary['focused']['total'], 'Focused evidence incomplete.')
require(summary['compatibility']['passed'] == len(set(summary['compatibility']['distinctCases'])) > 0,
        'Distinct affected cases must match the committed selection; reports may overlap across candidates.')
require(len(summary['legacySavedBytes']) == summary['expectations']['legacyInputs'] > 0
        and len({safe_name(row['path']) for row in summary['legacySavedBytes']}) == len(summary['legacySavedBytes']),
        'Older-save input identities must not be deduplicated by equal bytes.')

source_rows = report['sourceHashes']
source_paths = [safe_name(row['path']) for row in source_rows]
require(len(set(source_paths)) == summary['compilerInputs'], 'Duplicate compiler input paths.')
source_raw = list(blobs([head + ':engine/' + p for p in source_paths]))
for row, path, committed in zip(source_rows, source_paths, source_raw):
    verify(committed, row)
    require(data(bounded(ROOT / 'engine', path)) == committed, ('Uncommitted source drift', path))

changed = set(git('diff', '--name-only', BASE, head, '--', 'engine/com.decennium.foundation').decode().splitlines())
require(changed == set(summary['exactEngineFiles']), ('Engine delta differs from qualified allowlist', changed))
for path, raw in zip(sorted(changed), blobs([head + ':' + p for p in sorted(changed)])):
    require(data(bounded(ROOT, path)) == raw, ('Changed engine file drift', path))

required = ['README.md', 'MODULE_DEFINITION.md', 'OPERATIONAL_DECISIONS.md', 'QUALIFICATION_SUMMARY.json', 'GPT_SCOPE_RESPONSE.json',
            'support/INDEPENDENT_CORE_REVIEW.json', 'support/INDEPENDENT_EFFECTS_REVIEW.json',
            'support/SOURCE_BINDING_VERIFICATION.json', 'support/SUPPLEMENTAL_AUTHORITIES.json',
            'support/SUPPLEMENTAL_AUTHORITY_VERIFICATION.json', 'support/TERMINAL_EVIDENCE.json',
            'support/SOURCE_GRANT_CORRECTION.json', 'support/COMPATIBILITY_SELECTION.json']
for name in required:
    require(extended(EVIDENCE / name).is_file(), name)
evidence_files = list(tree(EVIDENCE))
for path, committed in zip(evidence_files, blobs([head + ':' + p.relative_to(ROOT).as_posix() for p in evidence_files])):
    require(data(path) == committed, ('Uncommitted evidence bytes', str(path)))
predecessor_bytes = data(PREDECESSOR)
require(predecessor_bytes == next(blobs([head + ':' + PREDECESSOR.relative_to(ROOT).as_posix()])),
        'Predecessor publication confirmation must be committed verbatim.')

ack_bytes = data(PREDECESSOR_ACK)
require(ack_bytes == next(blobs([head + ':' + PREDECESSOR_ACK.relative_to(ROOT).as_posix()])), 'Predecessor GPT acknowledgement must be committed verbatim.')
handoff_bytes = list(blobs([head + ':' + path for path in COORDINATOR_DOCS]))
for path, raw in zip(COORDINATOR_DOCS, handoff_bytes):
    require(data(bounded(ROOT,path)) == raw, ('Uncommitted handoff document bytes',path))

# Raw external originals are bound by the committed qualification summary, not
# falsely described as individually committed binaries or saved-game files.
retention_row = summary['retentionArchive']
retention_path = bounded(ARTIFACT, retention_row['path'])
retention_raw = data(retention_path)
verify(retention_raw, retention_row)
with zipfile.ZipFile(io.BytesIO(retention_raw)) as retained:
    require(retained.testzip() is None, 'Retained archive CRC failure.')
    names = retained.namelist()
    require(len(names) == len(set(names)), 'Duplicate retained archive members.')
    for name in names:
        safe_name(name)
    retained_manifest = json.loads(retained.read('MANIFEST.json'))
    require(retained_manifest['base'] == BASE and retained_manifest['build'] == summary['build'],
            'Retained archive belongs to another candidate.')
    retained_rows = retained_manifest['members']
    retained_by_name = {row['path']: row for row in retained_rows}
    require(len(retained_by_name) == len(retained_rows)
            and set(names) == set(retained_by_name) | {'MANIFEST.json'}, 'Incomplete retained manifest.')
    for row in retained_rows:
        verify(retained.read(row['path']), row)
    artifact_prefix = ARTIFACT.relative_to(ROOT).as_posix() + '/'
    for key in ('compilerArchives', 'binaryHashes', 'earlierCandidateBinaryHashes',
                'saveArtifacts', 'earlierCandidateSaveArtifacts', 'retainedRunReports'):
        for row in summary[key]:
            name = artifact_prefix + safe_name(row['path'])
            require(name in retained_by_name, ('Missing retained artifact', name))
            verify(retained.read(name), row)
    for path_group in summary['completePaths']:
        require(path_group['modes'] == len(path_group['saves']) == 5, 'Five complete paths required.')
        originals = [retained.read(artifact_prefix + safe_name(row['path'])) for row in path_group['saves']]
        require(len({hashlib.sha256(raw).hexdigest() for raw in originals}) == 1
                and all(len(raw) == path_group['bytes'] for raw in originals), 'Final five-path bytes disagree.')

bindings = read(EVIDENCE / 'support/SOURCE_BINDING_VERIFICATION.json')['bindings']
extras = read(EVIDENCE / 'support/SUPPLEMENTAL_AUTHORITIES.json')['authorities']
additional = read(EVIDENCE / 'support/SUPPLEMENTAL_AUTHORITY_VERIFICATION.json')['authorities']
require(len(bindings) == summary['sourceBindingCount'] > 0 and extras
        and len(additional) == summary['supplementalAuthorityCount'], 'Authority counts conflated.')
selection = read(EVIDENCE / 'support/COMPATIBILITY_SELECTION.json')
selected_names = {x['name'] if isinstance(x,dict) else x for x in selection['cases']}
require(selected_names == set(summary['compatibility']['distinctCases']), 'Compatibility selection drift.')
identity = lambda row: (row['revision'], row['path'], row['expectedSha256'])
compiled_identities = {identity(row) for row in bindings}
overlap = [row for row in extras if identity(row) in compiled_identities]
unique_extra = [row for row in extras if identity(row) not in compiled_identities]
require({identity(row) for row in unique_extra} == {identity(row) for row in additional},
        'Supplemental labels must preserve compiled overlaps and exact additional references.')
authority_rows = []
authority_raw = list(blobs([row['revision'] + ':' + row['path'] for row in bindings + extras]))
for index, (row, raw) in enumerate(zip(bindings + extras, authority_raw)):
    verify(raw, row, 'expectedSha256')
    blob_id = git('rev-parse', row['revision'] + ':' + row['path']).decode().strip()
    if 'pinnedGitBlob' in row:
        require(blob_id == row['pinnedGitBlob'], row)
    folder = 'authority' if index < len(bindings) else 'supplemental-authority'
    name = folder + '/' + safe_name(row['id']) + '/' + pathlib.PurePosixPath(row['path']).name
    authority_rows.append(dict(row, member=name, verifiedGitBlob=blob_id,
        category='compiled-binding' if index < len(bindings) else
        'supplemental-label-overlapping-compiled-binding' if identity(row) in compiled_identities else 'additional-supplemental-reference'))

packet = ROOT.parent / ('Campfire_Overwatch_Review_' + head[:9] + '.zip')
bundle = ARTIFACT / ('campfire-overwatch-' + head[:9] + '.bundle')
require(not packet.exists() and not bundle.exists(), 'Refuse to overwrite an existing packet or bundle.')
# Named HEAD is required by Git bundle; this exports objects without changing refs/index.
subprocess.run(['git', 'bundle', 'create', str(bundle), BUNDLE_BASE + '..HEAD'], cwd=ROOT, check=True, capture_output=True)
subprocess.run(['git', 'bundle', 'verify', str(bundle)], cwd=ROOT, check=True, capture_output=True)

paths_text = '\n'.join('- {modes} complete modes; {commands} commands per path; identical {bytes}-byte final saves ({state}).'.format(**p)
                       for p in summary['completePaths'])
limits = '\n'.join('- ' + value for value in summary['limits'])
readme = f'''# Actual source-built Soldier movement Overwatch review

Exact implementation/evidence commit: {head}
Published predecessor/runtime diff base: {BASE}
Git bundle prerequisite: {BUNDLE_BASE} (accepted poison implementation).

Read evidence/README.md, MODULE_DEFINITION.md, GPT_SCOPE_RESPONSE.json and QUALIFICATION_SUMMARY.json, then retained independent reviews. This is an exact candidate for review; no GPT acceptance or publication is inferred.

All {summary['compilerInputs']} compiler inputs are included individually under source/, checked against frozen qualification hashes and raw committed Git blobs. The exact {len(changed)} engine-file delta is included under changed-engine/ and checked against the explicit allowlist. All {len(evidence_files)} evidence files match their committed Git bytes. Unrelated ProjectSettings and caches are excluded from that module allowlist.

The committed summary binds the external retained-evidence ZIP by SHA256 and size. That ZIP preserves every candidate compiler archive, emitted assembly, test/static report, diagnostic and save retained during qualification, including failures. External originals are not claimed to be individually committed. Every manifest member is hash-verified. The {len(summary['legacySavedBytes'])} older save files are also included separately with original paths; equal bytes never merge distinct input identities.

Authority includes {len(bindings)} compiled source bindings and {len(extras)} supplemental labels ({len(overlap)} overlapping compiled identities, {len(unique_extra)} additional pinned identities). The index preserves the original revision, path, SHA256 and Git blob per label.

The evidence records {summary['focused']['passed']} distinct focused cases and {summary['compatibility']['passed']} distinct affected compatibility cases. Direct/driver repeats are counted once; overlapping compatibility executions retain their actual candidate and source delta. The older-save report is strict codec byte preservation, not fresh gameplay replay. DLL presence does not establish successful compilation or gameplay; observed terminal identity is retained separately from report status.

{paths_text}

Review the agreed movement-entry/inside triggers, actual Soldier grant/weapon/magazine and two real targets, shared Reaction/miss/decline/expiry behavior, source Snare/Bleed/Push continuations, ordinary life processing, current authority, pending restoration and pure queries. Arranged controls retain their mechanical labels. Ally-attack and reveal triggers, Staggered Push, complete Overwatch/full fight and Unity remain outside this staged acceptance.

{limits}

Return bounded acceptance or concrete blockers for this exact commit, separating any fresh execution from source/retained-report inspection. The outer manifest binds every other payload; its own hash is recorded in REVIEW_PACKET.json outside the archive.
'''

rows = []
seen = set()
with zipfile.ZipFile(extended(packet), 'x', zipfile.ZIP_DEFLATED) as archive:
    def put(name, raw):
        name = safe_name(name)
        require(name not in seen, ('Duplicate packet member', name))
        seen.add(name)
        archive.writestr(name, raw)
        rows.append(member_record(name, raw))

    put('README_FOR_GPT.md', readme.encode())
    put('git/campfire-overwatch.bundle', data(bundle))
    put('git/candidate.diff', git('diff', '--binary', BASE, head, '--', 'engine/com.decennium.foundation'))
    put('predecessor/PUBLICATION_CONFIRMATION.json', predecessor_bytes)
    put('predecessor/GPT_PUBLICATION_ACKNOWLEDGEMENT.json', ack_bytes)
    for path, raw in zip(COORDINATOR_DOCS,handoff_bytes):
        put('handoff/' + pathlib.PurePosixPath(path).name, raw)
    for path, raw in zip(source_paths, source_raw):
        put('source/' + path, raw)
    put('source/COMPILER_INPUTS.json', (json.dumps({'commit': head, 'count': summary['compilerInputs'], 'inputs': source_rows}, indent=2) + '\n').encode())
    for path, raw in zip(sorted(changed), blobs([head + ':' + p for p in sorted(changed)])):
        put('changed-engine/' + path, raw)
    for path in evidence_files:
        put('evidence/' + path.relative_to(EVIDENCE).as_posix(), data(path))
    put('retained-evidence/' + retention_path.name, retention_raw)
    for row in summary['legacySavedBytes']:
        path = safe_name(row['path'])
        raw = data(bounded(ROOT / 'engine', path))
        verify(raw, row, 'originalSha256')
        require(row['originalSha256'] == row['currentCodecSha256'] and row['byteEqual'], row)
        put('accepted-save-inputs/' + path, raw)
    for row, raw in zip(authority_rows, authority_raw):
        put(row['member'], raw)
    put('authority/INDEX.json', (json.dumps({'compiledBindings': len(bindings), 'supplementalLabels': len(extras),
        'supplementalOverlaps': len(overlap), 'additionalPinnedFiles': len(unique_extra), 'sources': authority_rows}, indent=2) + '\n').encode())
    manifest_raw = (json.dumps({'implementation': head, 'base': BASE, 'bundlePrerequisite': BUNDLE_BASE,
        'members': rows}, indent=2) + '\n').encode()
    archive.writestr('MANIFEST.json', manifest_raw)

with zipfile.ZipFile(extended(packet)) as archive:
    require(archive.testzip() is None, 'Review packet CRC failure.')
    require(set(archive.namelist()) == {row['path'] for row in rows} | {'MANIFEST.json'}, 'Unmanifested payload.')
    for row in json.loads(archive.read('MANIFEST.json'))['members']:
        verify(archive.read(row['path']), row)

packet_raw = data(packet)
result = {'implementation': head, 'base': BASE, 'bundlePrerequisite': BUNDLE_BASE,
    'packet': str(packet), 'bytes': len(packet_raw), 'sha256': hashlib.sha256(packet_raw).hexdigest(),
    'payloadMembers': len(rows), 'manifestSha256': hashlib.sha256(manifest_raw).hexdigest(),
    'sourceInputsMatchedGit': summary['compilerInputs'], 'exactEngineFilesMatchedGit': len(changed), 'evidenceFilesMatchedGit': len(evidence_files),
    'retainedArchive': retention_row, 'retainedManifestPayloadsVerified': len(retained_rows),
    'olderSaveInputFiles': len(summary['legacySavedBytes']), 'sourceBindings': len(bindings), 'supplementalLabels': len(extras), 'additionalSupplementalReferences': len(unique_extra),
    'gptAcceptance': 'PENDING', 'candidatePublication': 'NOT_CLAIMED'}
extended(ARTIFACT / 'REVIEW_PACKET.json').write_bytes((json.dumps(result, indent=2) + '\n').encode())
print(json.dumps(result))
