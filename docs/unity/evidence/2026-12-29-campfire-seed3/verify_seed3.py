"""Run with Python 3 from engine/. Read the two archived TEST_ONLY traces and their evidence."""
import csv
import hashlib
import json
import re
from pathlib import Path

evidence = Path("../docs/unity/evidence")
old = evidence / "2026-12-28-campfire-party-readiness"
new = evidence / "2026-12-29-campfire-opening"
names = ("Corrected", "Sight01")
digest = lambda data: hashlib.sha256(data).hexdigest()
load = lambda p: json.loads(p.read_text(encoding="utf-8-sig"))
pair, = (p for p in load(new / "openings.json")["pairs"] if p["prior"]["seed"] == 3)
prior, = (p for p in load(old / "correction.json") if p["seed"] == 3)
strict = list(csv.DictReader((new / "strict.tsv").read_text(encoding="utf-8-sig").splitlines(), delimiter="\t"))


def read_run(name, reference, summary):
    folder = Path("artifacts/roles/FreshCombat") / name / "d1-3"
    data = (folder / "seed3.tsv").read_bytes()
    retained = reference.read_bytes()
    assert data.replace(b"\r\n", b"\n") == retained.replace(b"\r\n", b"\n")
    assert digest(data) == summary["sha256"].lower()
    hashes = {"seed3.tsv": digest(data)}
    for stage in ("genesis", "opening", "terminal"):
        key = f"seed3.{stage}.ddsave"
        hashes[key] = digest((folder / key).read_bytes())
        record, = (r for r in strict if r["Folder"] == f"FreshCombat/{name}/d1-3" and r["Save"] == key)
        assert hashes[key] == record["BeforeSha256"].lower() == record["StrictSha256"].lower()
    seal = load(folder / "sealed.json")["sha256"]
    assert all(v == seal[k].lower() for k, v in hashes.items())
    if name == "Corrected":
        assert all(v == prior["sha256"][k].lower() for k, v in hashes.items())
    lines = data.decode("utf-8-sig").splitlines()
    assert hashes["seed3.opening.ddsave"] in lines[2].lower()
    assert hashes["seed3.terminal.ddsave"] in lines[-3].lower()
    rows = list(csv.DictReader(lines[4:-3], delimiter="\t"))
    assert [int(r["Revision"]) for r in rows] == list(range(125, 125 + len(rows)))
    assert len(rows) == summary["commands"] and lines[-1] == summary["end"]
    return lines[:5], rows, dict(rawSha256=hashes, retainedTrace=str(reference.relative_to(evidence)).replace("\\", "/"),
                                retainedTraceSha256=digest(retained), lineEndingsOnlyDifference=data != retained,
                                outcome=lines[-1], lives=lines[-2], commands=len(rows))


def deltas(row):
    return [(who, int(a), int(b)) for who, a, b in re.findall(r"(\S+) (\d+)>(\d+)", row["HP"])]


def event(row):
    return {k: row[k] for k in ("Revision", "Round", "Actor", "Command", "Target", "HP", "Roll",
                                 "RangedOrSpell", "Forecast", "RP", "ClericRP", "Conviction", "RNG") if row[k]}


def analyze(rows, result, expected):
    # A Shield offer and its later roll can share an attack name. Count only resolutions.
    attacks = [r for r in rows if r["Round"] == "2" and r["Command"] == "AttackCreatureFeature" and r["Roll"]]
    assert len(attacks) == 5
    losses = [a-b for r in attacks for who, a, b in deltas(r) if who.startswith("camp.party.") and b < a]
    result["round2"] = dict(attacks=[event(r) for r in attacks], hits=len(losses), partyHpLost=sum(losses))
    first = [r for r in rows if r["Round"] == "1"]
    result["initiative"] = [r["Actor"] for r in first if r["Command"] == "EndRegularTurn"]
    result["openingActions"] = [event(r) for r in first if r["Roll"] or r["RangedOrSpell"] or r["HP"]]
    result["soldierFollowupShots"] = [event(r) for r in rows if r["Round"] in ("2", "3")
                                    and r["Actor"] == "camp.party.soldier" and (r["HP"] or r["RangedOrSpell"])]
    result["round1EnemyHpLost"] = sum(a-b for r in first for who, a, b in deltas(r) if "deep-dwarf" in who)
    assert result["round1EnemyHpLost"] == expected["round1EnemyHpLost"]
    result["clericRpChanges"] = [dict(before=int(p["ClericRP"]), **event(r)) for p, r in zip(rows, rows[1:])
                                 if p["ClericRP"] != r["ClericRP"]]
    result["partyDowns"] = [[r["Revision"], r["Round"], who] for r in rows for who, a, b in deltas(r)
                            if who.startswith("camp.party.") and a > 0 == b]
    result["firstDwarfDown"] = next(event(r) for r in rows if any("deep-dwarf" in w and b == 0 for w, a, b in deltas(r)))
    paladin = "camp.party.paladin"
    result["paladinThroughRound5"] = []
    hp = next(a for r in rows for w, a, b in deltas(r) if w == paladin)
    for r in rows:
        if int(r["Round"]) > 5:
            break
        before = hp
        for w, a, b in deltas(r):
            if w == paladin:
                assert a == hp
                hp = b
        if (before != hp or r["Actor"] == paladin and r["Command"] not in
                ("SelectMercyBeneficiaries", "SelectCombatStance", "EndRegularTurn")
                or r["Target"] == paladin and r["Command"] == "CastShield"):
            result["paladinThroughRound5"].append(dict(hpBefore=before, hpAfter=hp, **event(r)))


if not __debug__:
    raise SystemExit("Run without -O to enable evidence checks")
h1, a, left = read_run(names[0], old / "traces/candidate-3.tsv", pair["prior"])
h2, b, right = read_run(names[1], new / "traces/seed3.tsv", pair["updated"])
assert h1 == h2 and h1[0].startswith("TEST_ONLY.")
for key in ("seed3.genesis.ddsave", "seed3.opening.ddsave"):
    assert left["rawSha256"][key] == right["rawSha256"][key]
i = next(i for i, (x, y) in enumerate(zip(a, b)) if x != y)
assert a[i]["Revision"] == b[i]["Revision"] == "128" and a[i]["RNG"] != b[i]["RNG"]
analyze(a, left, pair["prior"])
analyze(b, right, pair["updated"])
assert [a[i]["Command"], b[i]["Command"]] == ["SuppressionFire", "CoveringFire"]
assert [d["clericRpChanges"][-1]["ClericRP"] for d in (left, right)] == ["0", "0"]
assert [d["firstDwarfDown"]["Round"] for d in (left, right)] == ["3", "2"]
assert [(d["round2"]["hits"], d["round2"]["partyHpLost"], d["clericRpChanges"][-1]["Round"])
        for d in (left, right)] == [(1, 4, "9"), (3, 27, "4")]
critical, = (e for e in right["paladinThroughRound5"] if e["Revision"] == "234")
assert critical["Roll"] == "d20 20/0 +5 vs 20 damage [6,8] 18" and (critical["hpBefore"], critical["hpAfter"]) == (16, 0)
report = dict(profile=h1[0], seed=3, checks="Trace seals, openings.json, correction.json and strict.tsv matched.",
              scope="Paired observations. The first changed command also changes RNG state. Later outcomes cannot isolate one tactic.",
              firstDifference=dict(previousRng=a[i-1]["RNG"], Corrected=event(a[i]), Sight01=event(b[i])),
              Corrected=left, Sight01=right)
Path(__file__).with_name("seed3.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
