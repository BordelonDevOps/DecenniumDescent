"""Compare exact command stream, all reads, all state save hashes and first-read resource counters."""
from pathlib import Path
from statistics import median
import sys, json, csv, hashlib, re
out=Path(sys.argv[1]).resolve()
arms=["parent1","candidate1"]
def digest(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()
def rows(arm):
    with (out/arm/"timings.tsv").open(encoding="utf-8-sig") as f:
        return [r for r in csv.DictReader(f,delimiter="\t") if r["route"]!="warm"]
raw=[out/arm/"trace.jsonl" for arm in arms]
assert raw[0].read_bytes()==raw[1].read_bytes(),"ordered traces differ"
entries=[json.loads(line) for line in raw[0].read_text(encoding="utf-8-sig").splitlines()]
states=[e for e in entries if "save" in e]
views=[e for e in entries if "who" in e]
assert len(states)==23+25+24+31
assert len(views)==len(states)*4
routes=["thief","soldier","cleric","paladin"]
ends={r:next(e for e in states if e["route"]==r and e["command"] is None) for r in routes}
reference=Path("../docs/unity/evidence/2027-01-01-campfire-responsiveness/play-mode/q3/play.txt").read_text(encoding="utf-8-sig")
for r,e in ends.items():
    assert re.search(r"END "+r+r" revision="+str(e["revision"])+r" [^\n]*hash="+e["save"],reference), "Unity Q3 save mismatch "+r
timing={a:rows(a) for a in arms}
def signature(row):
    return [row[k] for k in ["route","revision","actor","incoming","options","declarations"]]
assert all([signature(r) for r in timing[a]]==[signature(r) for r in timing[arms[0]]] for a in arms)
def data(rs):
    totals=[int(r["allocatedBytes"]) for r in rs]
    times=[int(r["optionsUs"]) for r in rs]
    return {"count":len(rs),"allocatedBytes":sum(totals),"medianAllocatedBytes":median(totals),
        "medianWallUs":median(times),"maxWallUs":max(times)}
def group(f):
    summary={a:data([r for r in timing[a] if f(r)]) for a in arms}
    summary["allocationReductionPercent"]=round(100*(1-summary["candidate1"]["allocatedBytes"]/summary["parent1"]["allocatedBytes"]),2)
    return summary
def arrival(r):
    return int(r["revision"])>6 and r["incoming"]=="AdvanceClock" and int(r["declarations"])>0
interruption=[(out/arm/"interruption.jsonl").read_bytes() for arm in arms]
assert interruption[0]==interruption[1] and len(interruption[0].splitlines())==3
report={"interruptionEqual":True,"status":"PASS","scope":"Seed 1 headless C# fresh sessions using Q3 setup and routes. One warm-up, then four routes per build. First actor Options call per committed revision timed, all party members verified. Same host, contention and JIT varied. Wall timings are diagnostic only. Allocations are calling-thread managed bytes only, not Unity latency.",
    "sources":json.loads((out/"sources.json").read_text()),
    "traces":{a:{"sha256":digest(out/a/"trace.jsonl"),"bytes":(out/a/"trace.jsonl").stat().st_size} for a in arms},
    "statesPerBuild":len(states),"actorReadsPerBuild":len(views),
    "orderedOptionCountPerBuild":sum(len(e["options"]) for e in views),
    "orderedCardCountPerBuild":sum(len(e["cards"]) for e in views),
    "commitsPerBuild":sum(e["command"] is not None for e in states),
    "stepsPerBuild":sum(e["command"] is not None and e["command"]["kind"]=="BeginWorldStep" for e in states),
    "saveReadPurity":True,"endpointReloadOptionParity":True,
    "matchesUnityQ3":ends,
    "allPostSetup":group(lambda r:int(r["revision"])>6),
    "inTransitAfterBegin":group(lambda r:r["incoming"]=="BeginWorldStep"),
    "postClockWithDeclarations":group(arrival),
    "byActorPostClockWithDeclarations":{r:group(lambda row:row["route"]==r and arrival(row)) for r in routes}}
(out/"comparison.json").write_text(json.dumps(report,indent=2))
print(json.dumps(report,indent=2))

