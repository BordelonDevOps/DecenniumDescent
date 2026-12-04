"""Package already committed poison qualification; never execute tests or alter Git refs/index."""
import hashlib
import io
import json
import os
import pathlib
import subprocess
import zipfile

ARTIFACT = pathlib.Path(__file__).resolve().parent
ROOT = ARTIFACT.parents[2]
EVIDENCE = ROOT / 'docs/unity/evidence/2026-12-04-campfire-poison'
BASE = '8c96434e30419ffcc07876c2e2103798643b8b46'
BUNDLE_BASE = '4fff0699c3826b78ee124cefe38765091a9d7a89'
PREDECESSOR = ROOT / 'docs/unity/evidence/2026-12-03-campfire-blessing/PUBLICATION_CONFIRMATION.json'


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
        and summary['baseCommit'] == BASE, 'Not the qualified pending-review poison candidate.')
final = bounded(ARTIFACT, summary['build'])
report = read(final / 'results.json')
require(report['status'] == report['coreCompilation'] == 'PASS', 'Final build did not pass.')
require(summary['compilerInputs'] == len(report['sourceHashes']) == 732, 'Unexpected compiler inventory.')
require(summary['focused']['passed'] == summary['focused']['total'] == 9
        and len(set(summary['focused']['distinctCases'])) == 9, 'Focused evidence incomplete.')
require(summary['compatibility']['passed'] == len(set(summary['compatibility']['distinctCases'])) == 40,
        'Expected 40 distinct affected cases; reports may overlap across candidates.')
require(len(summary['legacySavedBytes']) == 51
        and len({safe_name(row['path']) for row in summary['legacySavedBytes']}) == 51,
        'Older-save input identities must not be deduplicated by equal bytes.')

source_rows = report['sourceHashes']
source_paths = [safe_name(row['path']) for row in source_rows]
require(len(set(source_paths)) == 732, 'Duplicate compiler input paths.')
source_raw = list(blobs([head + ':engine/' + p for p in source_paths]))
for row, path, committed in zip(source_rows, source_paths, source_raw):
    verify(committed, row)
    require(data(bounded(ROOT / 'engine', path)) == committed, ('Uncommitted source drift', path))

changed = set(git('diff', '--name-only', BASE, head, '--', 'engine/com.decennium.foundation').decode().splitlines())
require(changed == set(summary['exactEngineFiles']), ('Engine delta differs from qualified allowlist', changed))
for path, raw in zip(sorted(changed), blobs([head + ':' + p for p in sorted(changed)])):
    require(data(bounded(ROOT, path)) == raw, ('Changed engine file drift', path))

required = ['README.md', 'MODULE_DEFINITION.md', 'OPERATIONAL_DECISIONS.md', 'QUALIFICATION_SUMMARY.json',
            'INDEPENDENT_CORE_REVIEW.json', 'INDEPENDENT_EFFECTS_REVIEW.json',
            'support/SOURCE_BINDING_VERIFICATION.json', 'support/SUPPLEMENTAL_AUTHORITIES.json',
            'support/SUPPLEMENTAL_AUTHORITY_VERIFICATION.json', 'support/REST_CONCURRENCE.json',
            'support/EFFECT_CONCURRENCE.json', 'support/INDEPENDENT_ROOT_INTEGRATION_REVIEW.json',
            'support/TERMINAL_EVIDENCE.json', 'support/IMMUNITY_TEST_CORRECTION.json']
for name in required:
    require(extended(EVIDENCE / name).is_file(), name)
evidence_files = list(tree(EVIDENCE))
for path, committed in zip(evidence_files, blobs([head + ':' + p.relative_to(ROOT).as_posix() for p in evidence_files])):
    require(data(path) == committed, ('Uncommitted evidence bytes', str(path)))
predecessor_bytes = data(PREDECESSOR)
require(predecessor_bytes == next(blobs([head + ':' + PREDECESSOR.relative_to(ROOT).as_posix()])),
        'Predecessor publication confirmation must be committed verbatim.')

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
require(len(bindings) == summary['sourceBindingCount'] == 34 and len(extras) == 9
        and len(additional) == summary['supplementalAuthorityCount'] == 6, 'Authority counts conflated.')
identity = lambda row: (row['revision'], row['path'], row['expectedSha256'])
compiled_identities = {identity(row) for row in bindings}
overlap = [row for row in extras if identity(row) in compiled_identities]
unique_extra = [row for row in extras if identity(row) not in compiled_identities]
require(len(overlap) == 3 and {identity(row) for row in unique_extra} == {identity(row) for row in additional},
        'Nine supplemental labels must retain three compiled overlaps and six additional references.')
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

packet = ROOT.parent / ('Campfire_Poison_Review_' + head[:9] + '.zip')
bundle = ARTIFACT / ('campfire-poison-' + head[:9] + '.bundle')
require(not packet.exists() and not bundle.exists(), 'Refuse to overwrite an existing packet or bundle.')
# Named HEAD is required by Git bundle; this exports objects without changing refs/index.
subprocess.run(['git', 'bundle', 'create', str(bundle), BUNDLE_BASE + '..HEAD'], cwd=ROOT, check=True, capture_output=True)
subprocess.run(['git', 'bundle', 'verify', str(bundle)], cwd=ROOT, check=True, capture_output=True)

paths_text = '\n'.join('- {modes} complete modes; {commands} commands per path; identical {bytes}-byte final saves ({state}).'.format(**p)
                       for p in summary['completePaths'])
limits = '\n'.join('- ' + value for value in summary['limits'])
readme = f'''# Actual Campfire Thief preparation, poison and Cleric cure review

Exact implementation/evidence commit: {head}
Published accepted predecessor / runtime diff base: {BASE}
Git bundle prerequisite: {BUNDLE_BASE} (accepted Blessing implementation).

The bundle includes the predecessor's documentation and this exact poison candidate. This packet makes no GPT acceptance or publication claim for the candidate. Start with evidence/README.md, MODULE_DEFINITION.md, OPERATIONAL_DECISIONS.md, QUALIFICATION_SUMMARY.json, support/REST_CONCURRENCE.json and support/EFFECT_CONCURRENCE.json, then the independent reviews.

All732 compiler inputs are included individually under source/, verified against final qualification hashes and raw committed Git blobs. The exact64 engine-file delta is checked against the qualification allowlist. All {len(evidence_files)} current evidence files match their committed Git bytes. The committed summary binds the external retained-evidence ZIP by exact SHA256 and size. That ZIP contains the original candidate archives, DLLs, reports, diagnostics and actual saves; these external originals are not claimed to be individually committed. Both ZIP manifests and every retained payload hash are verified. The51 older save input files are included separately with original paths and exact bytes; equal content does not merge their identities.

Authority includes34 compiled source bindings and all9 separately labeled supplemental references. Three supplemental labels overlap compiled bindings; six are additional pinned files. authority/INDEX.json preserves each source path, revision, hash, verified Git blob and category. The9 references do not become9 additional compiled bindings.

The committed summary records9 distinct focused cases, with the direct build case counted once, and40 distinct affected compatibility cases. The compatibility reports can overlap across candidates; their original build identities and source differences remain explicit. The51 older save comparisons retain their actual execution build. Earlier failing candidates, including a zero-byte failed test-assembly output, are retained as failures; DLL presence alone establishes no successful compilation. Read terminal evidence separately from report status.

{paths_text}

Requested review covers actual initial8h preparation with shared calendar/worker/kit/vial provenance, finite three-dose stock, physical paid coating, real attempts and CON saves, source Bloodleech/Crippler/Venombite effects, actual Medicine and positive Rite cure, zero-gain Invocation versus zero-gain Rite, current authority, retry, restoration and deterministic continuation. Detached immunity, Corrupted and capped-healing inputs remain labeled mechanical controls and are not earned campaign histories. The test-planning document and passing supporting checks are not whole-engine completion.

{limits}

Please return bounded acceptance or concrete blockers for this exact commit, distinguishing any fresh execution from source and retained-report inspection. The full native encounter/fight and Unity presentation remain open; no successor implementation is included. The outer MANIFEST.json binds every other outer payload; its own hash is recorded in REVIEW_PACKET.json outside the archive.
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
    put('git/campfire-poison.bundle', data(bundle))
    put('git/candidate.diff', git('diff', '--binary', BASE, head, '--', 'engine/com.decennium.foundation'))
    put('predecessor/PUBLICATION_CONFIRMATION.json', predecessor_bytes)
    for path, raw in zip(source_paths, source_raw):
        put('source/' + path, raw)
    put('source/COMPILER_INPUTS.json', (json.dumps({'commit': head, 'count': 732, 'inputs': source_rows}, indent=2) + '\n').encode())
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
    put('authority/INDEX.json', (json.dumps({'compiledBindings': 34, 'supplementalLabels': 9,
        'supplementalOverlaps': 3, 'additionalPinnedFiles': 6, 'sources': authority_rows}, indent=2) + '\n').encode())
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
    'sourceInputsMatchedGit': 732, 'exactEngineFilesMatchedGit': len(changed), 'evidenceFilesMatchedGit': len(evidence_files),
    'retainedArchive': retention_row, 'retainedManifestPayloadsVerified': len(retained_rows),
    'olderSaveInputFiles': 51, 'sourceBindings': 34, 'supplementalLabels': 9, 'additionalSupplementalReferences': 6,
    'gptAcceptance': 'PENDING', 'candidatePublication': 'NOT_CLAIMED'}
extended(ARTIFACT / 'REVIEW_PACKET.json').write_bytes((json.dumps(result, indent=2) + '\n').encode())
print(json.dumps(result))
