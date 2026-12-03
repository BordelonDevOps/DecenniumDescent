"""Compare the five actually executed paths for one pinned positive branch."""
import argparse
import gzip
import hashlib
import itertools
import json
import os
from pathlib import Path

p = argparse.ArgumentParser()
p.add_argument('root', type=Path)
p.add_argument('plan', type=Path)
a = p.parse_args()
modes = ('TypedUninterrupted', 'TypedRestored', 'ConsoleUninterrupted', 'ConsoleRestored', 'ReceiptReplay')
report = dict(status='RUNNING', comparisons=0, paths=[], moduleAcceptance='OPEN')

def io_path(path):
    """Use extended absolute paths for Windows I/O; leave logical paths unchanged."""
    path = Path(path)
    if os.name != 'nt':
        return path
    value = os.path.abspath(os.fspath(path))
    if value.startswith('\\\\?\\'):
        return Path(value)
    if value.startswith('\\\\'):
        return Path('\\\\?\\UNC\\' + value[2:])
    return Path('\\\\?\\' + value)

def open_log(folder, name):
    """Read exact JSONL from one output representation; inputs stay plain."""
    plain = folder / name
    if name != 'outputs.jsonl':
        return io_path(plain).open(encoding='utf-8-sig')
    compressed = folder / (name + '.gz')
    has_plain = io_path(plain).is_file()
    has_compressed = io_path(compressed).is_file()
    if has_plain and has_compressed:
        raise ValueError('Ambiguous output streams: ' + str(plain) + ' and ' + str(compressed))
    if not has_plain and not has_compressed:
        raise FileNotFoundError('Missing output stream: ' + str(plain) + ' or ' + str(compressed))
    if has_compressed:
        return gzip.open(io_path(compressed), mode='rt', encoding='utf-8-sig')
    return io_path(plain).open(encoding='utf-8-sig')

def read(path):
    return json.loads(io_path(path).read_text(encoding='utf-8-sig'))

def digest(path):
    return hashlib.sha256(io_path(path).read_bytes()).hexdigest()

def require(ok, why):
    if not ok:
        raise AssertionError(why)

def equal(left, right, why):
    require(left == right, why)
    report['comparisons'] += 1

try:
    plan = read(a.plan)
    base = a.root / modes[0]
    baseline = read(base / 'results.json')
    equal(digest(Path(plan['originalSave'])), plan['predecessorFinalSaveSha256'], 'Original source input changed')
    for mode in modes:
        folder = a.root / mode
        result = read(folder / 'results.json')
        require(result['status'] == 'PASS' and result['fullPath'] and result['mode'] == mode, 'Incomplete mode: ' + mode)
        equal(result['commands'], plan['commandCount'], 'Command count: ' + mode)
        equal(result['checkpoints'], len(plan['checkpointRevisions']), 'Checkpoint count: ' + mode)
        equal(result['planSha256'], digest(a.plan), 'Plan identity: ' + mode)
        equal(result['technicalProjectionFailures'], 0, 'Projection failures: ' + mode)
        equal(result['nativeReadAudit']['violatingReads'], 0, 'Prohibited reads: ' + mode)
        for key in ('sourceHashes', 'assemblies', 'hostInputs', 'calls'):
            equal(result[key], baseline[key], 'Different frozen input/' + key + ': ' + mode)
        equal(digest(folder / 'final.ddsave'), plan['predecessorFinalSaveSha256'], 'Original final bytes: ' + mode)
        for revision in plan['checkpointRevisions']:
            stem = f'r{revision:03}'
            expected = digest(base / (stem + '.ddsave'))
            equal(digest(folder / (stem + '.ddsave')), expected, 'Checkpoint bytes: ' + mode + '/' + stem)
            equal(digest(folder / (stem + '.after-reads.ddsave')), expected, 'Read mutation: ' + mode + '/' + stem)
            if mode.endswith('Restored'):
                equal(digest(folder / (stem + '.restored.ddsave')), expected, 'Restore mutation: ' + mode + '/' + stem)
        for pin in plan['checkpointPins']:
            equal(digest(Path(pin['path'])), pin['sha256'], 'Changed original checkpoint')
            equal(digest(folder / f"r{pin['revision']:03}.ddsave"), pin['sha256'], 'Original checkpoint: ' + mode)
        for name in ('inputs.jsonl', 'outputs.jsonl'):
            with open_log(base, name) as left, open_log(folder, name) as right:
                for index, pair in enumerate(itertools.zip_longest(left, right), 1):
                    require(None not in pair, 'Missing stream row: ' + mode)
                    equal(json.loads(pair[0]), json.loads(pair[1]), f'{mode}/{name}/{index}')
        for native_view in io_path(base).glob('r*.json'):
            view = base / native_view.name
            if view.name != 'results.json':
                equal(read(folder / view.name), read(view), 'Legacy view: ' + mode + '/' + view.name)
        report['paths'].append(dict(mode=mode, reportSha256=digest(folder / 'results.json')))
    report.update(status='PASS', routeIds=plan['routeIds'], planSha256=digest(a.plan))
except Exception as error:
    report.update(status='FAIL', error=repr(error))
io_path(a.root / 'comparison.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
print(json.dumps(report))
raise SystemExit(0 if report['status'] == 'PASS' else 1)
