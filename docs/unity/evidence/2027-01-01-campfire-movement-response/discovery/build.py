"""Run from engine, PowerShell 7 and Python 3.9+. Output directory must be new."""
from pathlib import Path
import sys, subprocess as sp, io, zipfile, shutil, hashlib, json, os

base = "3dd7adbd83ffa26bae1af418bd0388bede1a1fe7"
out = Path(sys.argv[1]).resolve()
out.mkdir(parents=True)
pkg = "com.decennium.foundation/"
changes = [pkg + "Laboratory/Model/" + f for f in ["CampfireSourceSession.cs", "SourceCampfireApproachOpening.cs"]]
parts = [pkg + p for p in ["Runtime/Core/*.cs", "Runtime/Persistence/*.cs", "Laboratory/Model/*.cs"]]
parts += ["tools/Compile-Foundation.ps1", "tools/Invoke-NamedCSharp.ps1"]
blob = sp.check_output(["git", "archive", "--format=zip", base, "--", *parts])
inventory = {}
for arm in ["parent", "candidate"]:
    dst = out / arm
    with zipfile.ZipFile(io.BytesIO(blob)) as files:
        files.extractall(dst)
    if arm == "candidate":
        for name in changes:
            shutil.copyfile(name,dst/name)
    log = dst / "build.log"
    args = ["pwsh","-NoProfile","-File",str(dst/"tools/Compile-Foundation.ps1")]
    with log.open("w") as log_file:
        sp.run(args, stdout=log_file, stderr=sp.STDOUT, check=True,
            env={**os.environ, "DOTNET_PROCESSOR_COUNT":"2"},
            creationflags=sp.BELOW_NORMAL_PRIORITY_CLASS if os.name=="nt" else 0)
    report = json.loads(next(dst.glob("artifacts/compile-*/results.json")).read_text("utf-8-sig"))
    assert report["status"]=="PASS", report
    inventory[arm] = {row["path"].replace("\\","/"):row["sha256"] for row in report["sourceHashes"]}
    print(arm,len(inventory[arm]),"files compiled",flush=True)
assert set(inventory["parent"]) == set(inventory["candidate"])
changed = {k: {a: inventory[a][k] for a in inventory} for k in inventory["parent"] if inventory["parent"][k]!=inventory["candidate"][k]}
assert sorted(changed) == sorted(changes)
(out/"sources.json").write_text(json.dumps({"base":base,"compiledFilesPerBuild":len(inventory["parent"]),"changed":changed,
    "inventoryHashes":{a: hashlib.sha256(json.dumps(v,sort_keys=True).encode()).hexdigest() for a,v in inventory.items()}},indent=2))

