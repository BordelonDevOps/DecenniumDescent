"""Read a d1 Campfire eight-seed directory. Stdout JSON, optional stderr summary.
python metrics.py ../ward/FreshCombat/Unity [--dlls path/to/compiled/run] [--summary]
Optional PowerShell 7 decoder reads only this cohort's sealed snapshots, never a session.
"""
import argparse, collections, csv, hashlib, json, os, pathlib, re, subprocess, sys

SEEDS = (1, 2, 3, 4, 9, 14, 19, 816)
PARTY = ("paladin", "cleric", "soldier", "thief")
HEALS = {"UseLayOnHands", "AllocateMercifulSmiteHealing", "UseHealingRite", "UseDivineInvocation",
         "StartSacredChant", "MaintainSacredChant", "CastKnownSpell"}
DIRECT = {"AttackMeleeWeapon", "RespondOpportunityAttack", "ResolveMercifulSmite", "UseDivineSmite",
          "AttackRepeatingCrossbow", "SniperShot", "WarningShot", "CoveringFire", "RespondOverwatch", "SuppressionFire"}
DEFENSE = ("CastShield", "DeclineShield", "CastSpareTheDying", "CastSanctuary", "CastArcaneWard",
           "UseProtectiveStance", "RespondInterpose", "UseRighteousChallenge", "UseBolsteringPresence", "UseVanish")

def check(value, message):
    if not value:
        raise ValueError(message)

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()

def role(actor):
    return actor.removeprefix("camp.party.")

def read(root, seed):
    directory = root / f"d1-{seed}"
    trace = directory / f"seed{seed}.tsv"
    seal = directory / "sealed.json"
    if seal.exists():
        manifest = json.loads(seal.read_text(encoding="utf-8-sig"))
        check(manifest["arm"] == "d1" and manifest["seed"] == seed, seal)
        for filename in (trace.name, "genesis.json", "finished.json"):
            check(manifest["sha256"][filename] == sha(directory / filename), directory / filename)
    lines = trace.read_text(encoding="utf-8-sig").splitlines()
    check("-d1-" in lines[0], trace)
    hashes = {}
    for stage in ("opening", "terminal"):
        _, rev, _, digest, _, size = next(line.split() for line in lines if line.startswith(stage + " r"))
        hashes[stage] = dict(revision=int(rev[1:]), sha256=digest)
        snap = directory / f"seed{seed}.{stage}.ddsave"
        if snap.exists():
            check(sha(snap) == digest and snap.stat().st_size == int(size), snap)
        if seal.exists():
            check(manifest["sha256"][snap.name] == digest, seal)
    header = next(i for i,line in enumerate(lines) if line.startswith("Revision\t"))
    rows = list(csv.DictReader((lines[header], *(x for x in lines[header+1:] if re.match(r"^\d+\t", x))), delimiter="\t"))
    outcome, rev, _, rnd, *_ = lines[-1].split()
    check(outcome in ("Defeat","Victory","Draw") and int(rev[1:]) == hashes["terminal"]["revision"], trace)
    check([int(x["Revision"]) for x in rows] == list(range(hashes["opening"]["revision"]+1, int(rev[1:])+1)), trace)
    check(rows and all(None not in r and None not in r.values() for r in rows), trace)
    lives = {role(a): (int(h), status) for a,h,status in (p.split(":") for p in lines[-2].split()[1:])}
    check(len(lives) == 10 and all(a in lives for a in PARTY), trace)
    if seal.exists():
        start = json.loads((directory/"genesis.json").read_text(encoding="utf-8-sig"))
        check((start["seed"],start["arm"],start["profile"]) == (seed,"d1",lines[0]),trace)
        end = json.loads((directory/"finished.json").read_text(encoding="utf-8-sig"))
        check((end["outcome"],end["revision"],end["round"],end["seed"],end["arm"]) ==
              (outcome,int(rev[1:]),int(rnd),seed,"d1"), trace)
    positions = {role(a): xy for a,xy in re.findall(r"([\w.-]+) \((\d+,\d+)\)",lines[1])}
    stats = collections.Counter({k:0 for k in DEFENSE})
    for key in ("paladin.healing","cleric.healing","cleric.chantHP","cleric.revives","cleric.shieldOffers",
                "soldier.shots","soldier.hits","soldier.disadvantage","soldier.disadvantageHits","soldier.expectedHits",
                "soldier.noOdds","soldier.overwatchShots","soldier.overwatchHits","thief.backstabs","thief.melee"):
        stats[key] = 0
    stats.update(rows=len(rows), victories=int(outcome=="Victory"), rounds=int(rnd))
    per_actor = {}
    for a in PARTY:
        hp, status = lives[a]
        per_actor[a] = dict(startXY=positions[a], lastObservedXY=positions[a], hp=hp, status=status,
                            actions=collections.Counter())
        stats[a+".standing"] = int(hp > 0)
        stats["standing"] += int(hp > 0)
        stats[a+".dead"] = int(status=="dead")
        for label in ("enemyRollsAgainst","directHpRemoved","hpLost","hpRestored","drops","unspent"):
            stats[a+"."+label] = 0
    responses = []
    for r in rows:
        a,c,t = role(r["Actor"]),r["Command"],role(r["Target"])
        if a in PARTY:
            per_actor[a]["actions"][c] += 1
            per_actor[a]["lastObservedXY"] = r["Position"]
            if r["RP"]:
                per_actor[a]["lastObservedRP"] = int(r["RP"])
            stats[a+".unspent"] += int(r["ActionUnspent"])
            if c in DEFENSE:
                stats[c] += 1
        elif t in PARTY and r["Roll"].startswith("d20 "):
            stats[t+".enemyRollsAgainst"] += 1
        for who,pre,post in re.findall(r"([\w.-]+) (\d+)>(\d+)",r["HP"]):
            b,delta = role(who),int(post)-int(pre)
            if b in PARTY:
                stats[b+".hpLost"] += max(0,-delta)
                stats[b+".hpRestored"] += max(0,delta)
                stats[b+".drops"] += int(delta < 0 and post=="0")
                if a in PARTY and c in HEALS and delta > 0:
                    stats[a+".healing"] += delta
                    stats[a+".revives"] += int(pre=="0")
                    stats["healing."+c] += delta
                    if int(r["Pulse"]):
                        stats["cleric.chantHP"] += delta
            elif a in PARTY and c in DIRECT and delta < 0:
                stats[a+".directHpRemoved"] -= delta
        if a=="soldier" and r["Watch"] in ("True","False"):
            hit, f = int(r["Watch"]=="True"),r["Forecast"]
            stats["soldier.shots"] += 1
            stats["soldier.hits"] += hit
            for key in [c]+[x for x in ("Disadvantage","Advantage","Pincer","Prepared","SteadyAim") if x in f.split()]:
                stats["soldier."+key+".shots"] += 1
                stats["soldier."+key+".hits"] += hit
            odds = re.match(r"([\d.]+)%", f)
            if odds:
                stats["soldier.expectedHits"] += float(odds[1])/100
            else:
                stats["soldier.noOdds"] += 1
        stats["thief.backstabs"] += int("BACKSTAB" in r["Roll"] and a=="thief")
        stats["thief.melee"] += int(a=="thief" and r["Roll"].startswith("d20 "))
        stats["cleric.shieldOffers"] += int(bool(r["ShieldOffer"]))
        if c in ("CastShield","DeclineShield","RespondInterpose"):
            responses.append(dict(revision=int(r["Revision"]),round=int(r["Round"]),action=c,target=t,
                                  clericRPAfter=int(r["ClericRP"])))
        stats["cleric.stabilized"] += int(r["Stable"]=="True" and c=="CastSpareTheDying")
        stats["cleric.chantPulses"] += int(int(r["Pulse"])>0)
        stats["cleric.chantInterruptions"] += int(bool(r["Dropped"]))
        stats["cleric.convictionSpent"] += max(0,-int(r["ConvictionDelta"]))
        if r["WISorCON"]:
            _,damage,*_,passed = r["WISorCON"].split("/")
            stats["cleric."+("sanctuaryBlocked" if damage=="0" else "concentrationLost")] += int(passed=="False")
    for prefix,action in (("disadvantage","Disadvantage"),("overwatch","RespondOverwatch")):
        stats["soldier."+prefix+("Shots" if prefix=="overwatch" else "")] = stats["soldier."+action+".shots"]
        stats["soldier."+prefix+"Hits"] = stats["soldier."+action+".hits"]
    check(stats["cleric.shieldOffers"]==stats["CastShield"]+stats["DeclineShield"], f"Unmatched Shield response {trace}")
    stats["soldier.expectedHits"] = round(stats["soldier.expectedHits"],6)
    stats["cleric.endRP"] = int(rows[-1]["ClericRP"])
    stats["cleric.endConviction"] = int(rows[-1]["Conviction"])
    stats["cleric.wardFamilyRP"] = int(rows[-1]["WardRP"])
    return dict(seed=seed, sealed=seal.exists(), traceSha256=sha(trace), binding=lines[0], outcome=outcome,
                openingKey=next(x.split()[1] for x in lines if x.startswith("opening-key ")),
                **hashes, actors=per_actor, responses=responses, counts=dict(stats))

# Offline decoding adds facts that are deliberately absent from the player-facing log.
DECODE = r"""
$ErrorActionPreference='Stop'
foreach ($part in 'Core','Persistence','LabModel') {
 Add-Type -LiteralPath (Join-Path $env:METRIC_DLLS "Decennium.Foundation.$part.dll")
}
$codec=[Decennium.Foundation.SnapshotCodec]::new()
function Read-Artifact($part) {
 $f=Join-Path $env:METRIC_ROOT "d1-$n/seed$n.$part.ddsave"
 $codec.Decode([IO.File]::ReadAllBytes($f))
}
function Get-Bolts($frame) {
 [int]$frame.RepeatingCrossbows[0].LoadedBoltLots.Count + [int]$frame.AmmunitionLots[0].AvailableQuantity
}
$all=foreach ($n in $env:METRIC_SEEDS.Split(',')) {
 $o=Read-Artifact 'opening'
 $s=Read-Artifact 'terminal'
 $t='camp.party.thief'
 $plan=[Decennium.Foundation.Laboratory.CampfireCoordination]::BackstabPlan($o)
 $hide=$o.ObservationActions.Where({$_.ActorId -eq $t -and $_.Kind -eq 'Hide'},'Last')
 $seen=$o.ObservationHideResults.Where({$plan -and $hide.Count -and $_.AttemptId -eq $hide[0].Id -and $_.ObserverId -eq $plan.Target})
 $melee=@($s.MeleeAttacks.Where({$_.AttackerId -eq $t}))
 $end=$s.SourceApproach.Entry.Actors.Where({$_.ActorId -eq $t})[0].FirstEndRevision
 $cut=if($melee.Count -and $melee[0].Revision -lt $end){$melee[0].Revision}else{$end}
 $shots=@($s.RangedAttacks.Where({$_.AttackerId -eq 'camp.party.soldier'}))
 $volleys=@($s.SuppressionFireVolleys)
 $defense=$s.SourceProtective
 $challenge=$s.SourceChallenge
 $b=$s.SourceBolstering
 $extra=@{
   'paladin.mercyHP'=[int](($s.MercyHealing | Measure-Object ActualGain -Sum).Sum)
   'paladin.challengeResisted'=[int]($challenge -and $challenge.Success)
   'paladin.bolstered'=if($b){[Decennium.Foundation.CampfireGuardianProfile]::Recipients($b.Mask).Count}else{0}
   'paladin.interposeAnswers'=$defense.Answers.Count
   'paladin.interposeAccepted'=@($defense.Answers | Where-Object Accepted).Count
   'paladin.transferred'=[int](($defense.Answers | Measure-Object Transferred -Sum).Sum)
   'soldier.boltsSpent'=(Get-Bolts $o)-(Get-Bolts $s)
   'soldier.shots'=$shots.Count
   'soldier.hits'=@($shots | Where-Object {$_.Attack.Hit}).Count
   'soldier.suppressionTargets'=@($volleys | ForEach-Object {$_.Targets}).Count
   'soldier.slowed'=@($volleys | ForEach-Object {$_.Targets} | Where-Object SlowApplied).Count
   'soldier.earlyVolleyOnMark'=@($volleys | Where-Object {$plan -and $_.Revision -lt $cut -and $_.Targets.TargetActorId -contains $plan.Target}).Count
   'soldier.earlyShotOnMark'=@($shots | Where-Object {$plan -and $_.Revision -lt $cut -and $_.TargetId -eq $plan.Target}).Count
   'thief.planned'=[int]($null -ne $plan)
   'thief.hideChecksVsMark'=$seen.Count
   'thief.hideSuccessVsMark'=@($seen | Where-Object HiddenEstablished).Count
   'thief.sneakAttacks'=@($melee | Where-Object {$_.Damage.Provenance.AppliedFeatureIds -contains 'thief.engine.sneak-attack'}).Count
   'thief.meleeHits'=@($melee | Where-Object {$_.Attack.Hit}).Count
   'thief.feintSuccess'=@($s.SourceFeints | Where-Object Success).Count
 }
 $positions=@{}
 foreach($actor in $s.Actors.Where({$_.Id.StartsWith('camp.party.')})) {
   $key=$actor.Id.Split('.')[-1]
   $positions[$key]="$($actor.X),$($actor.Y)"
   $pool=$o.ResonancePools.Where({$_.ActorId -eq $actor.Id})
   if($pool.Count) {
     $extra["$key.netRPSpent"]=$pool[0].Current-$s.ResonancePools.Where({$_.ActorId -eq $actor.Id})[0].Current
   }
 }
 @{seed=[int]$n;counts=$extra;endXY=$positions;mark=$plan.Target;revision=$s.Revision}
}
$all | ConvertTo-Json -Depth 6 -Compress
"""

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("root",type=pathlib.Path)
    p.add_argument("--dlls",type=pathlib.Path)
    p.add_argument("--summary",action="store_true")
    args = p.parse_args()
    trials = [read(args.root,n) for n in SEEDS]
    check(len({x["binding"].rsplit("-",1)[0] for x in trials})==1,"Mixed d1 cohorts")
    report = dict(name=args.root.name,seeds=trials,notes=[
        "Offline analysis only. Per-observer Hide outcomes must stay out of play decisions and player-facing previews.",
        "Counts start after the opening. Unspent is a live EndRegularTurn with an unspent action.",
        "Healing and direct HP removal count HP deltas on matching commands. Mercy is separate when decoded.",
        "Only rolled attacks count. Forecast flags and expected hits use displayed odds; Snipe and Overwatch are subsets.",
        "Only Shield has logged offers. Other defense counts are uses; the trace cannot establish unchosen options.",
        "Review flags describe events or omissions, not necessarily errors. A missing Backstab may be a legal miss.",
        "Early shots/volleys on a planned target precede the first Thief melee or first turn end, not proof of an earned strike."])
    if args.dlls:
        check(all(x["sealed"] for x in trials),"Offline decoder requires all seals")
        report["decoder"] = {k:sha(args.dlls/f"Decennium.Foundation.{k}.dll") for k in ("Core","Persistence","LabModel")}
        env = dict(os.environ, METRIC_ROOT=str(args.root.resolve()), METRIC_DLLS=str(args.dlls.resolve()),
                   METRIC_SEEDS=",".join(map(str,SEEDS)))
        decoded = json.loads(subprocess.check_output(["pwsh","-NoProfile","-NonInteractive","-Command",DECODE],env=env))
        check(len(decoded)==len(trials),"Missing snapshot")
        for trial, detail in zip(trials,decoded):
            check((trial["seed"],trial["terminal"]["revision"])==(detail["seed"],detail["revision"]),"Snapshot mismatch")
            for name, count in detail["counts"].items():
                check(isinstance(count,int) and trial["counts"].get(name,count)==count,f"Trace mismatch: {name} {count}")
                trial["counts"][name]=count
            trial["mark"]=detail["mark"]
            for a,xy in detail["endXY"].items():
                trial["actors"][a]["endXY"]=xy
    totals,actions = collections.Counter(),{a:collections.Counter() for a in PARTY}
    for trial in trials:
        counts = trial["counts"]
        trial["review"] = [flag for flag,condition in {
            "partyDefeat":trial["outcome"]=="Defeat",
            "interposeNeverAnsweredDuringProtection":counts["UseProtectiveStance"] and not counts["RespondInterpose"],
            "clericUnspentAction":counts["cleric.unspent"],
            "soldierDisadvantage":counts["soldier.disadvantage"],
            "shotOrVolleyBeforeMarkedStrike":counts.get("soldier.earlyVolleyOnMark") or counts.get("soldier.earlyShotOnMark"),
            "noBackstabResolved":not counts["thief.backstabs"],
            "noVanishUsed":not counts["UseVanish"]}.items() if condition]
        totals.update(counts)
        for a in PARTY:
            actions[a].update(trial["actors"][a]["actions"])
        if args.summary:
            print(f'{trial["seed"]:3} {trial["outcome"]:7} R{counts["rounds"]:2} up {counts["standing"]}/4  '
                  f'heal C/P {counts["cleric.healing"]}/{counts["paladin.healing"]}  '
                  f'Shield {counts["CastShield"]}/{counts["cleric.shieldOffers"]}  '
                  f'shots {counts["soldier.hits"]}/{counts["soldier.shots"]}  Backstab {counts["thief.backstabs"]}',file=sys.stderr)
    totals["soldier.expectedHits"]=round(totals["soldier.expectedHits"],6)
    report.update(totals=totals,actions=actions)
    print(json.dumps(report,sort_keys=True,indent=2))

if __name__=="__main__":
    main()
