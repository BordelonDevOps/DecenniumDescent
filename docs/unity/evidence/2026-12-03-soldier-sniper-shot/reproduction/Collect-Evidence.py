import hashlib, json, os, shutil, sys, zipfile
from pathlib import Path

artifact = Path(__file__).resolve().parent
engine = artifact.parent.parent
repo = engine.parent
evidence = repo / 'docs/unity/evidence/2026-12-03-soldier-sniper-shot'
build = artifact / sys.argv[1]
read = lambda p: json.loads(p.read_text(encoding='utf-8-sig'))
physical = lambda p: Path('\\\\?\\' + str(p.resolve())) if os.name == 'nt' else p
digest = lambda p: hashlib.sha256(physical(p).read_bytes()).hexdigest()
compiled = read(build / 'results.json')
assert compiled['coreCompilation'] == 'PASS'
assert all(digest(engine / s['path']) == s['sha256'] for s in compiled['sourceHashes'])
focused = sorted(build.glob('focused-*/results.json'))[-1]
five = sorted(build.glob('five-paths-*/results.json'))[-1]
package = artifact / sys.argv[2] / 'results.json'
regressions = sorted(build.glob('regression-*/results.json'))
assert len(regressions) == 4, 'All four completed regression reports required.'
reports = [read(p) for p in regressions]
assert all(r['shardCount'] == 4 for r in reports)
assert sorted(r['shardIndex'] for r in reports) == list(range(4))
cases = [c for r in reports for c in r['cases']]
names = [c['Name'] for c in cases]
assert len(names) == len(set(names)) == reports[0]['selectedTotal']
assert all(r['sourceHashes'] == compiled['sourceHashes'] for r in reports)
assert read(focused)['sourceHashes'] == compiled['sourceHashes'] == read(five)['sourceHashes']

published = []
for source in sorted(artifact.glob('run-*/**/results.json')) + sorted(artifact.glob('static-*/results.json')):
    rel = source.relative_to(artifact)
    target = evidence / 'validation' / rel
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source, target)
    published.append({'path': target.relative_to(repo).as_posix(), 'sha256': digest(target), 'bytes': target.stat().st_size})
for source in sorted(artifact.glob('run-*/REGRESSION_INTERRUPTED.json')):
    target = evidence / 'validation' / source.relative_to(artifact)
    target.parent.mkdir(parents=True, exist_ok=True); shutil.copy2(source, target)
    published.append({'path': target.relative_to(repo).as_posix(), 'sha256': digest(target), 'bytes': target.stat().st_size})
for name in ['Run-Focused.ps1','Run-FivePaths.ps1','Collect-Evidence.py','Verify-Index.py',
             'Collect-Evidence-before-long-path-correction.py','COLLECTION_LONG_PATH_CORRECTION.json',
             'firing-evidence-reproduction-20261203.ps1','firing-evidence-reproduction-20261203.json',
             'Diagnose-Overwatch-Route.ps1']:
    source = artifact / name
    if source.exists():
        target = evidence / 'reproduction' / name
        target.parent.mkdir(parents=True, exist_ok=True); shutil.copy2(source, target)

source_zip = build / 'compiled-sources.zip'
with zipfile.ZipFile(source_zip, 'w', compression=zipfile.ZIP_DEFLATED) as archive:
    for source in compiled['sourceHashes']:
        archive.write(engine / source['path'], source['path'])
binary = [{'path': p.relative_to(repo).as_posix(), 'sha256': digest(p), 'bytes': p.stat().st_size}
          for p in sorted(build.glob('*.dll'))]
saves = [{'path': p.relative_to(repo).as_posix(), 'sha256': digest(p), 'bytes': physical(p).stat().st_size}
         for folder in [focused.parent, five.parent] for p in sorted(folder.rglob('*.ddsave'))]
regression_passed = sum(c['Passed'] for c in cases)
summary = {
    'schemaVersion': 1,
    'status': 'PASS' if all(read(p)['status'] == 'PASS' for p in [build/'results.json', focused, five, package, *regressions]) else 'FAIL',
    'scope': 'Source-built Soldier repeating-crossbow Sniper/ammunition increment; not complete Campfire gameplay, all class paths, general ranged content, Unity, production or whole-engine acceptance.',
    'build': build.relative_to(repo).as_posix(), 'sourceCount': len(compiled['sourceHashes']),
    'sourceHashesMatchCurrent': True, 'compiledSourceArchive': {'path': source_zip.relative_to(repo).as_posix(), 'sha256': digest(source_zip), 'bytes': source_zip.stat().st_size},
    'binaryHashes': binary,
    'focused': {'total': read(focused)['testsDiscovered'], 'passed': read(focused)['passed'], 'report': focused.relative_to(artifact).as_posix()},
    'fivePaths': {'total': len(read(five)['paths']), 'checks': read(five)['checks'], 'report': five.relative_to(artifact).as_posix()},
    'regression': {'registered': len(cases), 'passed': regression_passed, 'failed': len(cases)-regression_passed,
                   'shards': [{'index': r['shardIndex'], 'passed': r['passed'], 'failed': r['failed'], 'startedUtc': r['startedUtc'], 'finishedUtc': r['finishedUtc']} for r in reports]},
    'package': {'status': read(package)['status'], 'report': package.relative_to(artifact).as_posix()},
    'localFocusedSaveInventory': saves, 'publishedReports': published,
    'unityCompilation': 'NOT RUN', 'playMode': 'NOT RUN', 'playerBuild': 'NOT RUN',
    'failureRetention': 'Original setup failure, compile failure, failed visibility/Overwatch test expectations, actual old-build authority bypass reproduction, and interrupted superseded full run are retained separately. The failed compilation report did not emit a complete compiler-input hash list; do not infer one. Compiled DLLs, saved states, and final source archive remain in the local artifact tree.'
}
(evidence/'QUALIFICATION_SUMMARY.json').write_text(json.dumps(summary, indent=2)+'\n', encoding='utf-8')
print(json.dumps({k: summary[k] for k in ['status','sourceCount','focused','fivePaths','regression','package']}))
