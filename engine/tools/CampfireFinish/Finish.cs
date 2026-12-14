using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;

public static class CampfireFinish
{
    const string OriginalHash="96a57a571ea9e328036a8ee047b8e9fe32ec78557d4f7bd63635fac9ab616583";
    static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static void Check(bool ok,string detail){if(!ok)throw new InvalidOperationException(detail);}
    static void Write(string dir,string file,object data)=>File.WriteAllText(Path.Combine(dir,file),JsonSerializer.Serialize(data,new JsonSerializerOptions{WriteIndented=true}));
    static Authority Grant(CommandReceipt receipt,Command command)=>receipt.Principal switch {
        "camp.player"=>CampfireSourceScenario.PlayerAuthority(),
        "camp.enemies"=>CampfireSourceScenario.EnemyAuthority(),
        "camp.approach-clock" when command.Kind==CommandKind.AdvanceClock=>CampfireSourceScenario.ApproachClockAuthority(),
        _=>throw new InvalidOperationException("Unexpected principal "+receipt.Principal)
    };

    static CommandResult Submit(Simulation sim,CommandReceipt receipt)
    {
        var command=CommandHistory.Read(receipt);
        Check(command.ExpectedRevision==receipt.Revision-1&&command.Id==receipt.Id,"Receipt mismatch");
        return sim.Execute(Grant(receipt,command),command);
    }

    // Compare unmodified, codec-validated canonical byte spans. The separate
    // envelope carries wire version and content identity, plus trailing digest.
    static ReadOnlySpan<byte> Payload(byte[] raw,int schema)
    {
        Check(BitConverter.ToInt32(raw,0)==0x31464444&&BitConverter.ToInt32(raw,4)==schema,"Unexpected wire header");
        int offset=12+BitConverter.ToInt32(raw,8);
        int end=raw.Length-32;
        if(schema==134)Check(raw[--end]==0xD8,"Missing completion marker");
        return raw.AsSpan(offset,end-offset);
    }

    static byte[] Genesis(string dir,Simulation sim,Snapshot recorded,int schema)
    {
        var timer=Stopwatch.StartNew();
        var codec=new SnapshotCodec();
        int checkpoints=0;
        void Compare(Snapshot state)
        {
            var path=Path.Combine(dir,"source133-r"+state.Revision+".ddsave");
            if(!File.Exists(path))return;
            byte[] raw=File.ReadAllBytes(path),bytes=codec.Encode(state);
            Check(codec.Encode(codec.Decode(raw)).SequenceEqual(raw),"Input codec mismatch r"+state.Revision);
            Check(Payload(raw,133).SequenceEqual(Payload(bytes,schema)),"Gameplay payload mismatch r"+state.Revision);
            File.AppendAllText(Path.Combine(dir,"history.jsonl"),JsonSerializer.Serialize(new{
                state.Revision,state.RandomState,state.ContentFingerprint,schema,elapsedMs=timer.ElapsedMilliseconds,
                priorSha256=Hash(raw),currentSha256=Hash(bytes),equalGameplaySha256=Hash(Payload(bytes,schema).ToArray())})+Environment.NewLine);
            checkpoints++;
        }
        Compare(sim.Capture());
        foreach(var receipt in recorded.Receipts.OrderBy(r=>r.Revision)){
            var result=Submit(sim,receipt);
            var state=sim.Capture();
            var last=state.Receipts.LastOrDefault();
            Check(result.Outcome==Outcome.Committed&&state.Revision==receipt.Revision&&last?.Id==receipt.Id
                &&last.Principal==receipt.Principal&&last.Fingerprint==receipt.Fingerprint,
                "Historical replay rejected at r"+receipt.Revision+" "+receipt.Id+" / "+result.Code);
            Compare(state);
            if(receipt.Revision%10==0)Write(dir,"progress.json",new{phase="genesis",state.Revision,elapsedMs=timer.ElapsedMilliseconds});
        }
        Check(checkpoints==16&&sim.Capture().Revision==249,"Missing original checkpoints");
        var bytes=codec.Encode(sim.Capture());
        File.WriteAllBytes(Path.Combine(dir,"r249.ddsave"),bytes);
        Write(dir,"history.json",new{schema,checkpoints,replayedCommands=recorded.Receipts.Length,sha256=Hash(bytes),elapsedMs=timer.ElapsedMilliseconds});
        return bytes;
    }

    public static void Run(string dir,string genesisRun,long resumeRevision)
    {
        var timer=Stopwatch.StartNew();
        var original=File.ReadAllBytes(Path.Combine(dir,"source133-r249.ddsave"));
        Check(Hash(original)==OriginalHash,"Retained r249 hash changed");
        var codec=new SnapshotCodec();
        var legacy=new Simulation(CampfireSourceScenario.CreateApproachPolicy(seed:1),codec.Decode(original),ExecutionProfile.Laboratory);
        Movement(dir,legacy,original,true,timer);
        var policy=CampfireSourceScenario.CreateCompletionPolicy(seed:1);
        var sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory);
        Check(new CampfireSourceSession(approach:true,finish:true).Save().SequenceEqual(codec.Encode(sim.Capture())),"Wrong host genesis");
        byte[] anchor;
        if(string.IsNullOrEmpty(genesisRun)){
            anchor=Genesis(dir,sim,codec.Decode(original),134);
        }else{
            // Reuse the verified successor checkpoint only. Strict construction
            // reconstructs all 249 commands against the current policy.
            anchor=File.ReadAllBytes(Path.Combine(genesisRun,"r249.ddsave"));
            Check(Payload(original,133).SequenceEqual(Payload(anchor,134)),"Checkpoint does not match original gameplay");
            sim=new Simulation(CampfireSourceScenario.CreateCompletionPolicy(seed:1),codec.Decode(anchor),ExecutionProfile.Laboratory);
            Check(codec.Encode(sim.Capture()).SequenceEqual(anchor),"Verified checkpoint did not round-trip");
            File.WriteAllBytes(Path.Combine(dir,"r249.ddsave"),anchor);
            Write(dir,"history-reuse.json",new{run=Path.GetFileName(genesisRun),sha256=Hash(anchor),reconstructedReceipts=sim.Capture().Receipts.Length});
        }
        Movement(dir,sim,anchor,false,timer,genesisRun,resumeRevision);
    }

    static void Movement(string dir,Simulation sim,byte[] original,bool baseline,Stopwatch timer,string genesisRun=null,long resumeRevision=0)
    {
        var codec=new SnapshotCodec();
        var s=sim.Capture();
        var actor=CampfireSourceRosterContent.Cleric;
        Check(s.Revision==249&&s.Encounter?.CurrentActor==actor,"Expected Cleric at r249");
        var candidate=new Command("fresh-fight.read-step."+s.Revision,actor,s.Revision,CommandKind.TacticalStep,s.Encounter.CurrentTurnId,3,8);
        var query=sim.QueryCommand(CampfireSourceScenario.PlayerAuthority(),candidate);
        Check(codec.Encode(sim.Capture()).SequenceEqual(original),"Query changed state");
        var host=new CampfireSourceSession(saved:original);
        var options=host.Options(actor);
        var move=options.SingleOrDefault(c=>c.Kind==CommandKind.TacticalStep&&c.X==3&&c.Y==8);
        Check(host.Save().SequenceEqual(original),"Restore or options changed state");
        Write(dir,baseline?"source133-movement.json":"movement.json",new{baseline,sha256=Hash(original),s.WireSchemaVersion,s.Revision,turn=s.Encounter.TurnOrdinal,actor,candidate.X,candidate.Y,
            query.Supported,query.Admissible,query.Code,offered=move!=null,options=options.Count,moves=s.TacticalMoves.Length,
            press=s.PressOffers.Length,attacks=s.MeleeAttacks.Length,receipts=s.Receipts.Length,unchanged=true,elapsedMs=timer.ElapsedMilliseconds});
        Check(query.Supported,"Unsupported movement");
        if(baseline){
            Check(!query.Admissible&&query.Code=="ContinuationCapacityReached"&&move==null,"Expected historical rejection");
            return;
        }
        Check(query.Admissible&&move!=null,"Movement still blocked");
        if(resumeRevision>249){
            Check(host.SubmitPlayer(move).Outcome==Outcome.Committed,"Strict movement rerun rejected");
            var next=host.Save();
            Check(next.SequenceEqual(File.ReadAllBytes(Path.Combine(genesisRun,"r250.ddsave"))),"Changed Cleric result");
            File.WriteAllBytes(Path.Combine(dir,"r250.ddsave"),next);
            var resume=File.ReadAllBytes(Path.Combine(genesisRun,"r"+resumeRevision+".ddsave"));
            var anchor=host.Capture();
            host=new CampfireSourceSession(saved:resume);
            var current=host.Capture();
            Check(host.Save().SequenceEqual(resume)&&current.Revision==resumeRevision&&current.WireSchemaVersion==134,
                "Invalid resume point");
            Check(current.Receipts.Take(anchor.Receipts.Length).Zip(anchor.Receipts,(a,b)=>a.Id==b.Id
                &&a.Revision==b.Revision&&a.Principal==b.Principal&&a.Fingerprint==b.Fingerprint).All(x=>x),
                "Unrelated resume point");
            File.WriteAllBytes(Path.Combine(dir,"r"+resumeRevision+".ddsave"),resume);
            Write(dir,"resume.json",new{revision=current.Revision,sha256=Hash(resume),state=Summary(current),
                priorRun=Path.GetFileName(genesisRun),strictReconstruction=true,priorReceiptsIdentical=anchor.Receipts.Length});
        }
        Continue(dir,host,move,timer);
    }

    static object Summary(Snapshot s)=>new{
        s.Revision,s.RandomState,clock=s.RuleClock.ToString(),s.InventoryCombat,
        turn=s.Encounter?.TurnOrdinal,current=s.Encounter?.CurrentActor,
        moves=s.TacticalMoves.Length,press=s.PressOffers.Length,attacks=s.MeleeAttacks.Length,
        lives=s.Lives.Select(l=>new{l.ActorId,l.Hp,l.TemporaryHp,l.Dead}).ToArray()
    };

    static Command NextPlayer(CampfireSourceSession host,Snapshot before)
    {
        // A party response may be owed by someone other than the turn owner.
        var active=before.Encounter?.CurrentActor;
        foreach(var actor in CampfireSourceScenario.Party.OrderByDescending(a=>a==active)){
            var suggestion=host.SuggestPlayer(actor);
            if(suggestion==null)continue;
            // A player can walk around the fallen combatants occupying (4,9)
            // and (4,10) once the Paladin clears (3,10). Use the exact current
            // admitted steps. A greedy distance reduction alone stalls there.
            if(actor==active&&actor==CampfireSourceRosterContent.Cleric
                &&before.Encounter.TurnOrdinal==135&&(suggestion.Kind==CommandKind.EndRegularTurn||suggestion.Kind==CommandKind.TacticalStep)){
                var body=before.Actors.Single(x=>x.Id==actor);
                if(body.X==3&&(body.Y==9||body.Y==10)){
                    var step=host.Options(actor).SingleOrDefault(c=>c.Kind==CommandKind.TacticalStep
                        &&c.X==(body.Y==9?3:4)&&c.Y==body.Y+1);
                    if(step!=null)return step;
                }
            }
            Check(host.Options(actor).Contains(suggestion),"Unavailable suggestion");
            // The lower edge of the map lets both party members leave the
            // corner once the last adjacent foe falls. Only current host steps
            // are selectable. Occupied waypoints wait for the next turn.
            if(actor==active&&before.Revision>=423&&(suggestion.Kind==CommandKind.EndRegularTurn
                ||suggestion.Kind==CommandKind.TacticalStep)){
                var body=before.Actors.Single(x=>x.Id==actor);
                var route=actor==CampfireSourceRosterContent.Paladin&&before.Encounter.TurnOrdinal>=156
                    ?new[]{(8,11),(8,12),(9,12),(10,12),(11,12),(11,11),(11,10),(10,10),(9,10)}
                    :new[]{(4,11),(5,12),(6,12),(7,12),(8,12),(8,11),(8,10),(7,10)};
                int index=body.X==5&&body.Y==11?0:Array.IndexOf(route,(body.X,body.Y));
                if(index>=0&&index+1<route.Length){
                    var (x,y)=route[index+1];
                    var options=host.Options(actor);
                    var step=options.SingleOrDefault(c=>c.Kind==CommandKind.TacticalStep&&c.X==x&&c.Y==y);
                    return step??options.FirstOrDefault(c=>c.Kind==CommandKind.EndRegularTurn)??suggestion;
                }
            }
            return suggestion;
        }
        return null;
    }

    static void Continue(string dir,CampfireSourceSession host,Command first,Stopwatch timer)
    {
        var codec=new SnapshotCodec();
        var live=Stopwatch.StartNew();
        var before=host.Capture();
        var start=before.Revision;
        var bytes=host.Save();
        var anchor=bytes;
        string Checkpoint(long revision)=>Path.Combine(dir,"r"+revision+".ddsave");
        while(before.InventoryCombat){
            Check(before.Revision<650,"Diagnostic step ceiling reached");
            var step=Stopwatch.StartNew();
            var result=before.Revision==249?null:host.StepEnemy();
            if(result==null){
                var choice=before.Revision==249?first:NextPlayer(host,before);
                if(choice==null){
                    Write(dir,"blocked.json",new{state=Summary(before),host.BattleOutcome,options=before.Actors.Select(a=>new{
                        a.Id,actions=host.Options(a.Id).Select(c=>c.Kind.ToString()).Distinct().ToArray()}).ToArray()});
                    throw new InvalidOperationException("No suggested action at r"+before.Revision);
                }
                File.WriteAllBytes(Path.Combine(dir,"last-party.ddsave"),bytes);
                result=host.SubmitPlayer(choice);
            }
            Check(result.Outcome==Outcome.Committed,"r"+before.Revision+" "+result.Outcome+" "+result.Code);
            var after=host.Capture();
            Check(after.Revision==before.Revision+1&&after.Receipts.Length==before.Receipts.Length+1,"Not one receipt");
            var receipt=after.Receipts.Last();
            var command=CommandHistory.Read(receipt);
            if(before.Revision==249)Check(command.Id==first.Id&&command.Kind==CommandKind.TacticalStep
                &&command.X==3&&command.Y==8,"Wrong movement receipt");
            if(!after.InventoryCombat)File.WriteAllBytes(Path.Combine(dir,"before-close.ddsave"),bytes);
            bytes=host.Save();
            File.WriteAllBytes(Checkpoint(after.Revision),bytes);
            File.AppendAllText(Path.Combine(dir,"steps.jsonl"),JsonSerializer.Serialize(new{
                receipt.Revision,receipt.Id,receipt.Principal,receipt.Fingerprint,command.Actor,command.Target,
                kind=command.Kind.ToString(),command.X,command.Y,result.Code,elapsedMs=step.ElapsedMilliseconds,
                sha256=Hash(bytes),host.BattleOutcome,state=Summary(after)})+Environment.NewLine);
            before=after;
        }
        var final=before;
        var liveMs=live.ElapsedMilliseconds;
        Check(host.BattleFinished&&final.Encounter!=null&&CommandHistory.Read(final.Receipts.Last()).Kind==CommandKind.EndFixedEncounter,
            "Expected native encounter exit");
        bool Dead(string id)=>final.Lives.Single(l=>l.ActorId==id).Dead;
        bool allies=CampfireSourceScenario.Party.All(Dead),foes=CampfireSourceScenario.Enemies.All(Dead);
        Check((allies||foes)&&host.BattleOutcome==(allies&&foes?"Mutual destruction":allies?"Defeat":"Victory"),"Untruthful terminal outcome");
        File.WriteAllBytes(Path.Combine(dir,"terminal.ddsave"),bytes);
        var restored=new CampfireSourceSession(saved:bytes);
        Check(restored.BattleFinished&&restored.BattleOutcome==host.BattleOutcome&&restored.StepEnemy()==null
            &&CampfireSourceScenario.Party.All(actor=>restored.Options(actor).Count==0)
            &&restored.Save().SequenceEqual(bytes),"Terminal restore mismatch or offered actions");
        Write(dir,"live.json",new{host.BattleOutcome,liveMs,final=Summary(final),sha256=Hash(bytes),restored=true});

        // Re-submit the actual recorded suffix with its original grants to an
        // independent simulation restored from the unedited historical save.
        var replay=Stopwatch.StartNew();
        var sim=new Simulation(CampfireSourceScenario.CreateCompletionPolicy(seed:1),codec.Decode(anchor),ExecutionProfile.Laboratory);
        Check(codec.Encode(sim.Capture()).SequenceEqual(anchor),"Replay start changed");
        int count=0;
        foreach(var receipt in final.Receipts.Where(r=>r.Revision>start)){
            var result=Submit(sim,receipt);
            var after=sim.Capture();
            Check(result.Outcome==Outcome.Committed&&after.Revision==receipt.Revision
                &&codec.Encode(after).SequenceEqual(File.ReadAllBytes(Checkpoint(receipt.Revision))),
                "Replay mismatch at "+receipt.Id+" / "+result.Outcome+" / "+result.Code);
            count++;
            if(count%10==0)Write(dir,"progress.json",new{replayed=count,after.Revision,elapsedMs=replay.ElapsedMilliseconds});
        }
        Check(count==final.Revision-start&&codec.Encode(sim.Capture()).SequenceEqual(bytes),"Replay incomplete");
        var retry=Submit(sim,final.Receipts.Last());
        Check(retry.Outcome==Outcome.Duplicate&&codec.Encode(sim.Capture()).SequenceEqual(bytes),"Terminal retry mismatch");
        Write(dir,"result.json",new{status="PASS",scope="TEST_ONLY source134 native host continuation and separate full-verification suffix replay",
            suffixAfterRevision=start,
            terminalRetry=retry.Outcome.ToString(),
            OriginalHash,host.BattleOutcome,final=Summary(final),sha256=Hash(bytes),restored=true,exactReplayedCheckpoints=count,
            liveMs,replayMs=replay.ElapsedMilliseconds,totalMs=timer.ElapsedMilliseconds});
    }
}
