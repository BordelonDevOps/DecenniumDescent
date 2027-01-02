"""Offline only. Run with Build14 DLL folder, Build15 DLL folder and lag13/ordered/B-late.

No arguments checks the four retained results without loading assemblies or saves.
"""
from pathlib import Path
from statistics import median
import json
import os
import subprocess
import sys

folder = Path(__file__).resolve().parent
arms = ("A1", "B1", "B2", "A2")
if len(sys.argv) == 4:
    before, after, checkpoint = sys.argv[1:]
    for run in arms:
        command = ["pwsh", "-NoProfile", "-File", str(folder / "bench.ps1"),
                   "-Build", before if run.startswith("A") else after,
                   "-Replay", checkpoint, "-Passes", "2"]
        output = subprocess.check_output(command, env=dict(os.environ, DOTNET_TieredCompilation="0"))
        (folder / (run + ".json")).write_text(output.decode("utf-8"), encoding="utf-8")
elif len(sys.argv) != 1:
    raise SystemExit(__doc__)
results = {run: json.loads((folder / (run + ".json")).read_text(encoding="utf-8-sig")) for run in arms}
initial = results["A1"]


def check(cond, msg):
    if not cond:
        raise ValueError(msg)


def signature(row):
    return tuple(row[key] for key in ("revision", "actor", "kind", "count", "menu", "save", "random"))


reference = [signature(row) for row in initial["rows"][:16]]
check([r[0] for r in reference] == list(range(519, 535)), "missing checkpoint steps")
for run, sample in results.items():
    for key in ("runtime", "checkpoint", "controls"):
        check(sample[key] == initial[key], run + " mismatch " + key)
    check(sample["assemblies"] == results[run[0] + "1"]["assemblies"], run + " assemblies")
    check([row["pass"] for row in sample["rows"]] == [0]*16 + [1]*16, run + " windows")
    check([signature(row) for row in sample["rows"]] == reference * 2, run + " divergent replay")
check(initial["assemblies"]["LabModel"] != results["B1"]["assemblies"]["LabModel"], "same LabModel")


def summary(subset):
    measures = {}
    for metric in ("optionsUs", "optionsBytes", "submitUs", "submitBytes"):
        sums = {run: sum(row[metric] for row in results[run]["rows"][16:] if subset(row))
                for run in arms}
        a, b = (median([sums[arm + "1"], sums[arm + "2"]]) for arm in "AB")
        measures[metric] = dict(sums, before=a, after=b, changePct=round(100 * (b/a-1), 2))
    return measures


report = {
    "method": "Headless .NET, tiered compilation off, fresh process per arm. A=Build14 B=Build15. "
              "One full warmup then one scored replay per process. Per-arm totals over each scored "
              "window, median of two totals per build. Us=elapsed microseconds, Bytes=current-thread "
              "allocation. Time excludes restore, cards, menu hashing, save and comparison. "
              "Recorded enemy steps use StepEnemy. Absent an active build, times remain directional, "
              "not player frame times. The checkpoint, script and DLL folders are external inputs.",
    "replay": "Seed 1, r518, lag13/ordered/B-late. All eight runs at r519–534 match ordered menu "
              "and card digests, committed command, RNG and retained save hashes. Detached r522 "
              "controls retain unsorted discovery, reject duplicate IDs, reject missing or reordered "
              "journal references and reject foreign journals.",
    "all16": summary(lambda r: True),
    "soldier4": summary(lambda r: r["actor"] == "camp.party.soldier"),
    "enemy7": summary(lambda r: r["actor"].startswith("camp.deep-dwarf.")),
}
text = json.dumps(report, indent=2, ensure_ascii=False)
(folder / "summary.json").write_text(text + "\n", encoding="utf-8")
print(text)
