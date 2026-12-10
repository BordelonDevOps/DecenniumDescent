"""Validate the explicit 40-engine-file publication set; stage only with --stage."""
import argparse, importlib.util, pathlib, re
spec = importlib.util.spec_from_file_location('overwatch_evidence', pathlib.Path(__file__).with_name('Evidence-Common.py'))
c = importlib.util.module_from_spec(spec); spec.loader.exec_module(c)
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--stage', action='store_true', help='Actually stage the already-qualified explicit list')
args = parser.parse_args()
assert c.git('rev-parse', 'HEAD').decode().strip() == c.BASE
assert c.git('branch', '--show-current').decode().strip() == 'Engine'
assert c.git('diff', '--cached', '--name-only') == b'', 'Refuse to mix existing staged work.'
engine = c.validate_allowlist()
summary = c.read(c.EVIDENCE / 'QUALIFICATION_SUMMARY.json')
assert summary['status'] == 'PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING' and summary['baseCommit'] == c.BASE
assert summary['exactEngineFiles'] == engine and len(summary['engineArtifacts']) == len(engine)
assert summary['focused']['passed'] == summary['focused']['total'] == summary['expectations']['focusedCases']
selection = c.read(c.ARTIFACT / 'COMPATIBILITY_SELECTION.json')
assert set(summary['compatibility']['distinctCases']) == {x['name'] if isinstance(x,dict) else x for x in selection['cases']}
assert summary['compatibility']['passed'] == len(selection['cases']) and len(summary['legacySavedBytes']) == summary['expectations']['legacyInputs']
report = c.read(c.ARTIFACT / summary['build'] / 'results.json')
assert len(c.inventory(report)) == summary['compilerInputs'] == summary['expectations']['compilerInputs']
for path, digest in c.inventory(report).items(): assert c.sha(c.ROOT / 'engine' / path) == digest, path
for item in summary['engineArtifacts']: c.verify(c.data(c.ROOT / item['path']), item)
for p in c.NEW_CS:
    assert re.search(rb'^guid: [0-9a-f]{32}\r?$', c.data(c.ROOT / (c.PREFIX + p + '.meta')), re.M), p
c.verify(c.data(c.ARTIFACT / summary['retentionArchive']['path']), summary['retentionArchive'])
c.verify(c.data(c.ROOT / c.PREDECESSOR), summary['predecessorPublication'])
paths = set(engine) | {c.PREDECESSOR, c.PREDECESSOR_ACK} | c.COORDINATOR_DOCS
for path in paths: assert (c.ROOT / path).is_file(), path
for p in c.tree(c.EVIDENCE):
    assert p.suffix.lower() in {'.json', '.jsonl', '.md', '.py', '.ps1', '.txt', '.log'}, ('Unexpected evidence type', p)
    assert '__pycache__' not in p.parts
    paths.add(p.relative_to(c.ROOT).as_posix())
for name in ['README.md', 'MODULE_DEFINITION.md', 'OPERATIONAL_DECISIONS.md', 'GPT_SCOPE_RESPONSE.json', 'QUALIFICATION_SUMMARY.json']:
    assert (c.EVIDENCE / name).is_file(), name
ordered = sorted(paths)
attribute_output = c.git('check-attr', '-z', 'filter', 'text', '--', *engine).decode().split('\0')
attribute_rows = [dict(zip(('path', 'attribute', 'value'), attribute_output[i:i+3])) for i in range(0, len(attribute_output)-1, 3)]
assert not any(x['attribute'] == 'filter' and x['value'] == 'lfs' for x in attribute_rows), 'Unexpected LFS-filtered engine source.'
planned = {'baseCommit': c.BASE, 'engineFiles': len(engine), 'totalFiles': len(ordered), 'exactPaths': ordered,
    'rawFiles': [c.row(c.ROOT / p, c.ROOT) for p in ordered], 'engineAttributes': attribute_rows,
    'staged': False, 'allRawIndexBytesVerified': False,
    'exclusions': ['Unrelated historical untracked files', 'engine/artifacts generated binaries/saves/ZIPs', 'Unrelated Unity ProjectSettings', 'Artwork', '__pycache__']}
if args.stage:
    c.subprocess.run(['git', '-c', 'core.autocrlf=false', '-c', 'core.longpaths=true', 'add',
        '--pathspec-from-file=-', '--pathspec-file-nul'],
        input=b'\0'.join((':(literal)' + p).encode() for p in ordered) + b'\0', cwd=c.ROOT, check=True)
    staged = c.git_paths('diff', '--cached', '--name-only', '-z')
    # An unchanged predecessor publication can already be tracked; it need not produce a diff.
    expected_changed = set(engine) | {p for p in ordered if p.startswith(c.EVIDENCE.relative_to(c.ROOT).as_posix() + '/')}
    assert expected_changed <= staged and staged <= paths, (staged - paths, expected_changed - staged)
    for path, raw in zip(ordered, c.blobs([':' + p for p in ordered])): assert raw == c.data(c.ROOT / path), path
    c.subprocess.run(['git', '-c', 'core.whitespace=cr-at-eol', 'diff', '--cached', '--check'], cwd=c.ROOT, check=True)
    planned.update(staged=True, allRawIndexBytesVerified=True, exactChangedIndexPaths=sorted(staged))
c.write_json(c.ARTIFACT / 'STAGING_RESULT.json', planned)
print(c.json.dumps({'engineFiles': len(engine), 'totalFiles': len(ordered), 'staged': planned['staged'],
    'allRawIndexBytesVerified': planned['allRawIndexBytesVerified']}))
