"""Retain original fight diagnostics separately from the later presentation build.
Never modifies a save, image, runtime source, or preserved diagnostic archive.
"""
from pathlib import Path
from hashlib import sha256
from datetime import datetime, timezone
import json
import shutil
import zipfile

REPO = Path(__file__).resolve().parents[3]
ART = REPO / "engine/artifacts/campfire-fresh-fight"
DOC = REPO / "docs/unity/evidence/2026-12-13-campfire-fresh-fight"
DOC.mkdir(parents=True, exist_ok=True)

def digest(path):
    return sha256(path.read_bytes()).hexdigest()

def latest(pattern):
    found = sorted(ART.glob(pattern))
    if not found:
        raise RuntimeError(f"Missing required artifact: {pattern}")
    return found[-1]

copies = {
    "CANCELLATION_PROBE.json": latest("cancellation-*/report.json"),
    "REPLAY_RESULT.json": latest("run-20261213/replay-*/REPLAY_RESULT.json"),
    "BUILD_RESULT.json": latest("player-*/BUILD_RESULT.json"),
    "BOLT_PRESENTATION_PROBE.json": latest("bolt-auto-pacing-*/report.json"),
}
for name, source in copies.items():
    shutil.copyfile(source, DOC / name)

captures = sorted((ART / "run-20261213").glob("state-*/state.json"))
states = [json.loads(p.read_text(encoding="utf-8-sig")) for p in captures]
assert states[0]["revision"] == 0
assert states[-1]["revision"] >= 129
selected = [("01-fresh-preparation.png", 0), ("02-detection.png", 28),
            ("03-revealed-camp.png", 35), ("04-paladin-smite.png", 119),
            ("05-final-state.png", states[-1]["revision"])]
for name, revision in selected:
    matches = [p for p, s in zip(captures, states) if s["revision"] == revision]
    if not matches:
        raise RuntimeError(f"Missing actual screenshot checkpoint {revision}")
    shutil.copyfile(matches[-1].with_name("screen.png"), DOC / name)

continuations = []
for path in sorted(ART.glob("continuation-*/report.json")):
    report = json.loads(path.read_text(encoding="utf-8-sig"))
    if not path.with_name("after.ddsave").exists():
        raise RuntimeError(f"Continuation still active: {path}")
    continuations.append({"artifact": str(path.relative_to(ART)).replace("\\", "/"),
                          "before": report["before"]["Revision"],
                          "after": report["after"]["Revision"],
                          "commands": report["commandCount"], "reason": report["reason"]})

payloads = {}
def include(path, name):
    if name in payloads and payloads[name] != path:
        raise RuntimeError(f"Archive collision: {name}")
    payloads[name] = path

for pattern in ["run-20261213/state-*/state.json", "run-20261213/state-*/snapshot.ddsave",
                "continuation-*/*.json", "continuation-*/*.ddsave", "cancellation-*/*.json"]:
    for path in ART.glob(pattern):
        include(path, "artifacts/" + path.relative_to(ART).as_posix())
for folder in ART.iterdir():
    if folder.is_dir() and not folder.name.startswith(("player-", "preserved-", "run-")):
        for pattern in ("*.json", "*.ddsave"):
            for path in folder.glob(pattern):
                include(path, "artifacts/" + path.relative_to(ART).as_posix())
for name in copies:
    include(DOC / name, "evidence/" + name)
# The original fight ran before the visible-bolt presentation correction.
# Its exact compiled bytes are immutable and retained once, in their own archive.
diagnostic_archive = DOC / "DIAGNOSTIC_COMPILED_SOURCE.zip"
diagnostic_report = DOC / "DIAGNOSTIC_COMPILATION.json"
if digest(diagnostic_archive) != "1181468d3c1f8282b6b826d40ee42961a891eea14ca6a723a314d05ab7d3b1e6":
    raise RuntimeError("Preserved diagnostic archive identity changed")
if digest(diagnostic_report) != "47090f56cf859e667a5567a47238461670fed1853c987dc9da3e37b66f1a0d60":
    raise RuntimeError("Preserved diagnostic compilation identity changed")
with zipfile.ZipFile(diagnostic_archive) as check:
    if check.testzip() is not None:
        raise RuntimeError("Diagnostic archive CRC failed")
    diagnostic_manifest = json.loads(check.read("MANIFEST.json"))
    names = check.namelist()
    expected = {entry["path"] for entry in diagnostic_manifest["files"]} | {"MANIFEST.json"}
    if len(names) != len(set(names)) or set(names) != expected:
        raise RuntimeError("Diagnostic archive member set changed")
    for entry in diagnostic_manifest["files"]:
        data = check.read(entry["path"])
        if len(data) != entry["bytes"] or sha256(data).hexdigest() != entry["sha256"]:
            raise RuntimeError(f"Diagnostic archive payload changed: {entry['path']}")
    if check.read("diagnostic/UNITY_COMPILATION.json") != diagnostic_report.read_bytes():
        raise RuntimeError("Diagnostic report differs from preserved original")
diagnostic_index = {entry["repositoryPath"]: entry for entry in diagnostic_manifest["files"]}
# Commit this archive beside FRESH_FIGHT_AUDIT.zip, rather than duplicating it inside.
include(diagnostic_report, "diagnostic-build/DIAGNOSTIC_COMPILATION.json")
include(DOC / "UNITY_COMPILATION.json", "presentation-build/UNITY_COMPILATION.json")

# Upcoming bolt proof is optional until the coordinator runs it. Never invent PASS.
bolt_artifacts = []
bolt_reports = []
for folder in sorted(ART.iterdir()):
    if folder.is_dir() and "bolt" in folder.name.lower():
        for path in sorted(folder.rglob("*")):
            if path.is_file() and path.suffix.lower() in (".json", ".png", ".ddsave", ".txt", ".log", ".cs"):
                member = "artifacts/" + path.relative_to(ART).as_posix()
                include(path, member)
                bolt_artifacts.append(member)
                if folder.name.startswith(("bolt-probe-", "bolt-auto-pacing-")) and path.name == "report.json":
                    bolt_reports.append(member)
for path in Path(__file__).parent.glob("Campfire*Bolt*.cs"):
    include(path, "helpers/" + path.name)
for path in Path(__file__).parent.glob("CampfireFreshFight*.cs"):
    include(path, "helpers/" + path.name)
include(Path(__file__).parent / "CampfireCancellationWordingProbe.cs", "helpers/CampfireCancellationWordingProbe.cs")
include(Path(__file__), "helpers/" + Path(__file__).name)
compilation = json.loads((DOC / "UNITY_COMPILATION.json").read_text(encoding="utf-8-sig"))
current_bindings = []
def bind_current(local, member, role, assembly, expected_hash):
    if digest(local) != expected_hash:
        raise RuntimeError(f"Current compiled input changed: {local}")
    relative = local.resolve().relative_to(REPO).as_posix()
    previous = diagnostic_index.get(relative)
    reused = previous is not None and previous["sha256"] == expected_hash
    if not reused:
        include(local, member)
    current_bindings.append({"assembly": assembly, "role": role, "repositoryPath": relative,
                             "bytes": local.stat().st_size, "sha256": expected_hash,
                             "storage": "preserved diagnostic archive" if reused else "current presentation payload",
                             "archivePath": "DIAGNOSTIC_COMPILED_SOURCE.zip" if reused else member,
                             "nestedPath": previous["path"] if reused else None})

for assembly in compilation["assemblies"]:
    for entry in assembly["sources"]:
        source = entry["path"].replace("\\", "/")
        local = REPO / ("engine/" + source[len("Packages/"):] if source.startswith("Packages/")
                        else "engine/UnityLaboratory/" + source)
        bind_current(local, "presentation-build/compiled-sources/" + source,
                     "source", assembly["name"], entry["sha256"])
    dll = REPO / "engine/UnityLaboratory" / assembly["output"]
    bind_current(dll, "presentation-build/compiled-assemblies/" + dll.name,
                 "assembly", assembly["name"], assembly["sha256"])

builds = {
    "diagnostic": {"classification": "PRE_BOLT_DIAGNOSTIC_BUILD",
                   "scope": "Original fresh mouse gameplay and API-assisted continuation; no later bolt visuals attributed.",
                   "compilation": "diagnostic-build/DIAGNOSTIC_COMPILATION.json",
                   "compilationSHA256": digest(diagnostic_report),
                   "compiledArchive": "DIAGNOSTIC_COMPILED_SOURCE.zip",
                   "archiveLocation": "External sibling of FRESH_FIGHT_AUDIT.zip; committed once alongside it.",
                   "compiledArchiveSHA256": digest(diagnostic_archive),
                   "sourceEntries": diagnostic_manifest["sourceEntryCount"],
                   "uniqueSources": diagnostic_manifest["uniqueSourceCount"],
                   "assemblies": diagnostic_manifest["assemblyCount"]},
    "currentPresentation": {"classification": "CURRENT_PRESENTATION_BUILD",
                            "scope": "Current build identity only. Any new visual claims require the separately retained actual probe; original fight is not rerun or relabeled.",
                            "compilation": "presentation-build/UNITY_COMPILATION.json",
                            "compilationSHA256": digest(DOC / "UNITY_COMPILATION.json"),
                            "sourceEntries": sum(len(a["sources"]) for a in compilation["assemblies"]),
                            "assemblies": len(compilation["assemblies"]),
                            "changedSourcePayloads": len({x["archivePath"] for x in current_bindings if x["role"] == "source" and x["storage"] == "current presentation payload"}),
                            "changedAssemblyPayloads": len({x["archivePath"] for x in current_bindings if x["role"] == "assembly" and x["storage"] == "current presentation payload"}),
                            "bindings": current_bindings},
    "boltProbe": {"status": "RETAINED_REPORT_REQUIRES_REVIEW" if bolt_reports else "NOT_YET_PRESENT",
                  "reports": sorted(set(bolt_reports)),
                  "payloads": sorted(set(bolt_artifacts))}}

archive = DOC / "FRESH_FIGHT_AUDIT.zip"
manifest = [{"path": name, "bytes": path.stat().st_size, "sha256": digest(path)}
            for name, path in sorted(payloads.items())]
with zipfile.ZipFile(archive, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as out:
    for name, path in sorted(payloads.items()):
        out.write(path, name)
    out.writestr("MANIFEST.json", json.dumps(manifest, indent=2) + "\n")
with zipfile.ZipFile(archive) as check:
    assert check.testzip() is None
    assert len(check.namelist()) == len(set(check.namelist())) == len(manifest) + 1
    for entry in manifest:
        data = check.read(entry["path"])
        assert len(data) == entry["bytes"] and sha256(data).hexdigest() == entry["sha256"]

record = {"atUtc": datetime.now(timezone.utc).isoformat(), "status": "RETAINED_HASH_VERIFIED",
          "scope": "Actual fresh mouse phase 0–129; separately labeled API continuation; no complete-demo acceptance inferred.",
          "archive": archive.name, "archiveBytes": archive.stat().st_size,
          "archiveSHA256": digest(archive), "verifiedPayloads": len(manifest),
          "screenshots": [{"path": name, "bytes": (DOC / name).stat().st_size,
                            "sha256": digest(DOC / name)} for name, _ in selected],
          "finalState": states[-1], "continuations": continuations, "builds": builds, "payloads": manifest}
(DOC / "RETENTION_MANIFEST.json").write_text(json.dumps(record, indent=2) + "\n", encoding="utf-8")
print(json.dumps({k: record[k] for k in ["status", "archiveBytes", "archiveSHA256", "verifiedPayloads"]}))
