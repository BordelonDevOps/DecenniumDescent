"""Compare five complete, independently executed V1 paths without normalizing responses."""
import argparse
import hashlib
import itertools
import json
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument("root", type=Path)
args = parser.parse_args()
root = args.root.resolve()
modes = ("TypedUninterrupted", "TypedRestored", "ConsoleUninterrupted", "ConsoleRestored", "ReceiptReplay")
report = {"status": "RUNNING", "comparisons": 0, "paths": [], "moduleAcceptance": "OPEN"}

def require(ok, why):
    if not ok:
        raise AssertionError(why)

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
            with (base / name).open(encoding="utf-8-sig") as a, (folder / name).open(encoding="utf-8-sig") as b:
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
