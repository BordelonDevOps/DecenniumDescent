"""Compare five complete, independently executed V1 paths without normalizing responses."""
import argparse
import gzip
import hashlib
import itertools
import json
import os
import zipfile
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument("root", type=Path)
args = parser.parse_args()
root = args.root.resolve()
repo = Path(__file__).resolve().parents[2]
modes = ("TypedUninterrupted", "TypedRestored", "ConsoleUninterrupted", "ConsoleRestored", "ReceiptReplay")
report = {"status": "RUNNING", "comparisons": 0, "paths": [], "moduleAcceptance": "OPEN"}

def require(ok, why):
    if not ok:
        raise AssertionError(why)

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
    return json.loads(path.read_text(encoding="utf-8-sig"))

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def equal(a, b, label):
    require(a == b, label)
    report["comparisons"] += 1

try:
    folders = {mode: root / mode for mode in modes}
    reports = {mode: read(folder / "results.json") for mode, folder in folders.items()}
    baseline = reports[modes[0]]
    base = folders[modes[0]]
    for mode, result in reports.items():
        require(result["status"] == "PASS" and result["mode"] == mode and result["fullPath"]
                and result["commands"] == 244 and result["checkpoints"] == 28, f"Incomplete path: {mode}")
        require(result["technicalProjectionFailures"] == 0 and result["nativeReadAudit"]["violatingReads"] == 0,
                f"Read failure in {mode}")
        for key in ("sourceHashes", "planSha256", "assemblies", "hostInputs", "calls"):
            equal(result[key], baseline[key], f"Different frozen input/build/{key}: {mode}")
        report["paths"].append({"mode": mode, "reportSha256": digest(folders[mode] / "results.json")})
    canonical = sorted(base.glob("r[0-9][0-9][0-9].ddsave"))
    require(len(canonical) == 28, "Missing checkpoint saves")
    plan_path = repo / "docs/unity/evidence/2026-11-23-int05-admitted-command-surface/PRINCIPAL_ROUTE_ALLOCATION.json"
    plan = read(plan_path)
    equal(digest(plan_path), baseline["planSha256"], "Changed principal allocation")
    binding = plan["archiveBinding"]
    index = repo / binding["index"]
    equal(digest(index), binding["indexSha256"], "Changed predecessor evidence index")
    archive = index.parent / binding["archive"]
    equal(digest(archive), binding["archiveSha256"], "Changed predecessor archive")
    prefix = "engine/artifacts/connected-work-control/five-paths-02/TypedUninterrupted/"
    # Bind all checkpoints and legacy observations to accepted predecessor bytes,
    # independently of agreement among the five new paths.
    with zipfile.ZipFile(archive) as old:
        predecessor_checks = report["comparisons"]
        for save in canonical:
            equal(save.read_bytes(), old.read(prefix + save.name), "Predecessor checkpoint: " + save.name)
        legacy = sorted(base.glob("r[0-9][0-9][0-9].*.json"))
        require(len(legacy) == 28 * 36, "Missing legacy checkpoint observations")
        for view in legacy:
            name = view.name[:4] + ".ddsave" + view.name[4:]
            equal(read(view), json.loads(old.read(prefix + name).decode("utf-8-sig")),
                  "Predecessor legacy observation: " + view.name)
        report["predecessorComparisons"] = report["comparisons"] - predecessor_checks
    for mode, folder in folders.items():
        equal(digest(folder / "final.ddsave"), digest(base / "final.ddsave"), f"Final bytes: {mode}")
        for save in canonical:
            expected = digest(save)
            equal(digest(folder / save.name), expected, f"Checkpoint bytes: {mode}/{save.name}")
            equal(digest(folder / (save.stem + ".after-reads.ddsave")), expected,
                  f"Read mutation: {mode}/{save.name}")
            if mode.endswith("Restored"):
                equal(digest(folder / (save.stem + ".restored.ddsave")), expected,
                      f"Restore bytes: {mode}/{save.name}")
        for source in sorted(base.glob("r[0-9][0-9][0-9].*.json")):
            equal(read(folder / source.name), read(source), f"Legacy view: {mode}/{source.name}")
        for name in ("inputs.jsonl", "outputs.jsonl"):
            count = 0
            with open_log(base, name) as a, open_log(folder, name) as b:
                for count, (left, right) in enumerate(itertools.zip_longest(a, b), 1):
                    require(left is not None and right is not None, f"Different response count: {mode}/{name}")
                    equal(json.loads(left), json.loads(right), f"Response differs: {mode}/{name}/{count}")
            equal(count, baseline["calls"], f"Missing logged calls: {mode}/{name}")
    report["status"] = "PASS"
except Exception as error:
    report["status"] = "FAIL"
    report["error"] = str(error)
finally:
    (root / "cross-path-comparison.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
print(json.dumps(report, indent=2))
raise SystemExit(0 if report["status"] == "PASS" else 1)
