// External read-only replay of the actual fresh-fight captures. Never accesses a live View or owner save slot.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using Newtonsoft.Json;
using UnityEngine;

public static class CampfireFreshFightReplay
{
    static readonly SnapshotCodec Codec=new SnapshotCodec();
    sealed class Checkpoint {public string path;public byte[] raw,native;public Snapshot state;}
    sealed class Report
    {
        public string status="FAIL",error,directory,output,latestCheckpoint;
        public string scope="Independent native replay of actual captured source133 seed1 receipts. One complete independent replay starts from policy.Initial(). A separate codec restore continues from bytes produced by the first verified replay. No live View, fabricated snapshot, changed command, rewritten ID, owner save write or physical-input claim.";
        public uint seed=1;
        public long finalRevision,restoreRevision,progressRevision;
        public string progressPass;
        public int checks,firstReplayCommands,secondReplayCommands,continuationCommands;
        public string secondReplayDisposition="NOT_PERFORMED: redundant second fresh pass omitted; the independent fresh replay is compared with the actual live-run checkpoints, and codec restore/continuation is verified separately.";
        public bool inputFilesUnchanged;
        public string genesisSHA256,actualFinalSHA256,firstReplaySHA256,restoredContinuationSHA256;
        public object reconciliation,bindings;
        public List<string> passed=new List<string>();
        public List<object> checkpoints=new List<object>(),steps=new List<object>();
    }
    static string Hash(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    static void Check(Report report,bool condition,string label){if(!condition)throw new InvalidOperationException(label);report.checks++;report.passed.Add(label);}
    static bool SameReceipt(CommandReceipt a,CommandReceipt b)=>a.Revision==b.Revision&&a.Id==b.Id&&a.Principal==b.Principal&&a.Fingerprint==b.Fingerprint;
    static object StateSummary(Snapshot s)=>new {
        s.Revision,s.RandomState,clock=s.RuleClock.ToString(),phase=s.SourceApproach?.Phase.ToString(),
        turn=s.Encounter?.TurnOrdinal,currentActor=s.Encounter?.CurrentActor,
        lives=s.Lives.Select(x=>new{x.ActorId,x.Hp,x.MaximumHp,x.TemporaryHp,x.Dead}).ToArray()
    };
    static Authority AuthorityFor(CommandReceipt receipt,Command command)
    {
        Authority grant;
        if(receipt.Principal=="camp.player")grant=CampfireSourceScenario.PlayerAuthority();
        else if(receipt.Principal=="camp.enemies")grant=CampfireSourceScenario.EnemyAuthority();
        else if(receipt.Principal=="camp.approach-clock"&&command.Kind==CommandKind.AdvanceClock)grant=CampfireSourceScenario.ApproachClockAuthority();
        else throw new InvalidOperationException("Unexpected recorded authority: "+receipt.Principal+" / "+receipt.Id);
        if(!grant.Controls(command.Actor))throw new InvalidOperationException("Recorded authority does not control actor: "+receipt.Id);
        return grant;
    }
    static void EqualCheckpoint(Report report,Snapshot actual,Checkpoint checkpoint,string label)
    {
        byte[] bytes=Codec.Encode(actual);
        if(!bytes.SequenceEqual(checkpoint.native)){
            int index=0;while(index<bytes.Length&&index<checkpoint.native.Length&&bytes[index]==checkpoint.native[index])index++;
            report.reconciliation=new {label,checkpoint=checkpoint.path,firstDifferentByte=index,actualBytes=bytes.Length,expectedBytes=checkpoint.native.Length,
                actualSHA256=Hash(bytes),expectedSHA256=Hash(checkpoint.native),actual=StateSummary(actual),expected=StateSummary(checkpoint.state)};
            throw new InvalidOperationException(label+": complete native bytes differ at byte "+index+"; inputs were not adjusted.");
        }
        Check(report,actual.RandomState==checkpoint.state.RandomState,label+": exact native bytes and RNG match");
    }
    static void ReplayReceipt(Report report,Simulation simulation,CommandReceipt receipt,bool retainStep)
    {
        var command=CommandHistory.Read(receipt);var before=simulation.Capture();
        if(receipt.Revision!=before.Revision+1||command.ExpectedRevision!=before.Revision||command.Id!=receipt.Id)
            throw new InvalidOperationException("Receipt freshness/identity mismatch at "+receipt.Id+"; commands were not adjusted.");
        var result=simulation.Execute(AuthorityFor(receipt,command),command);var after=simulation.Capture();
        if(result.Outcome!=Outcome.Committed||after.Revision!=receipt.Revision
            ||after.Receipts.Length!=before.Receipts.Length+1||!SameReceipt(after.Receipts.Last(),receipt)){
            report.reconciliation=new {receipt=receipt.Id,receipt.Revision,receipt.Principal,kind=command.Kind.ToString(),outcome=result.Outcome.ToString(),result.Code,before=StateSummary(before),after=StateSummary(after)};
            throw new InvalidOperationException("Recorded command did not replay exactly: "+receipt.Id+" / "+result.Outcome+" / "+result.Code);
        }
        if(retainStep)report.steps.Add(new {receipt.Revision,receipt.Id,receipt.Principal,receipt.Fingerprint,kind=command.Kind.ToString(),command.Actor,command.Target,
            outcome=result.Outcome.ToString(),result.Code,randomBefore=before.RandomState,randomAfter=after.RandomState,
            clockBefore=before.RuleClock.ToString(),clockAfter=after.RuleClock.ToString(),turnBefore=before.Encounter?.TurnOrdinal,turnAfter=after.Encounter?.TurnOrdinal});
    }
    static void Progress(Report report,string pass,long revision,string status="RUNNING")
    {
        report.progressPass=pass;report.progressRevision=revision;
        File.WriteAllText(Path.Combine(report.output,"progress.json"),JsonConvert.SerializeObject(new {
            utc=DateTime.UtcNow.ToString("O"),status,pass,revision,report.finalRevision,
            report.firstReplayCommands,report.secondReplayCommands,report.continuationCommands
        }));
    }
    static Simulation Fresh(){var policy=CampfireSourceScenario.CreateApproachPolicy(seed:1);return new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory);}

    public static string Run()=>Review(Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-fresh-fight/run-20261213")));
    public static string Review(string directory)
    {
        directory=Path.GetFullPath(directory);if(!Directory.Exists(directory))throw new DirectoryNotFoundException(directory);
        string output=Path.Combine(directory,"replay-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));
        if(Directory.Exists(output))throw new IOException("Evidence destination already exists: "+output);
        Directory.CreateDirectory(output);
        var report=new Report{directory=directory,output=output};var captures=new List<Checkpoint>();
        try {
            // Capture the available file set once. Later captures are picked up by the next explicitly requested run.
            var paths=Directory.GetDirectories(directory,"state-*",SearchOption.TopDirectoryOnly)
                .OrderBy(p=>Path.GetFileName(p),StringComparer.Ordinal).Select(p=>Path.Combine(p,"snapshot.ddsave")).ToArray();
            Check(report,paths.Length>=3,"At least genesis, a gameplay checkpoint and a later continuation capture exist");
            foreach(string path in paths){
                if(!File.Exists(path))throw new FileNotFoundException("Incomplete captured checkpoint; wait for capture completion.",path);
                var raw=File.ReadAllBytes(path);var state=new FileSaveStore().Load(path);var checkpoint=new Checkpoint{path=path,raw=raw,state=state,native=Codec.Encode(state)};captures.Add(checkpoint);
                Check(report,state.TestOnly&&state.WireSchemaVersion==133&&CampfireApproachProfile.IsSelected(state),Path.GetFileName(Path.GetDirectoryName(path))+": TEST_ONLY source133 approach profile");
                Check(report,raw.SequenceEqual(checkpoint.native),Path.GetFileName(Path.GetDirectoryName(path))+": original captured bytes survive codec decode/encode exactly");
                Check(report,state.Receipts.Length==state.Revision,Path.GetFileName(Path.GetDirectoryName(path))+": complete committed receipt history");
                report.checkpoints.Add(new {path,rawSHA256=Hash(raw),canonicalSHA256=Hash(checkpoint.native),bytes=raw.Length,state=StateSummary(state)});
            }
            var ordered=captures.ToArray();var first=ordered[0];var latest=ordered.OrderBy(x=>x.state.Revision).ThenBy(x=>x.path,StringComparer.Ordinal).Last();
            report.latestCheckpoint=latest.path;report.finalRevision=latest.state.Revision;report.actualFinalSHA256=Hash(latest.native);
            Check(report,ordered[ordered.Length-1].state.Revision==latest.state.Revision,"Latest filename is on the highest captured revision");
            var genesisPolicy=CampfireSourceScenario.CreateApproachPolicy(seed:1);var genesis=genesisPolicy.Initial();report.genesisSHA256=Hash(Codec.Encode(genesis));
            Check(report,first.state.Revision==0&&first.state.Receipts.Length==0,"Actual run includes a revision-zero capture");
            EqualCheckpoint(report,genesis,first,"Fresh seed1 policy genesis");
            for(int i=0;i<ordered.Length;i++){
                var checkpoint=ordered[i];
                Check(report,checkpoint.state.ContentFingerprint==genesis.ContentFingerprint,"Checkpoint source fingerprint matches fresh genesis at revision "+checkpoint.state.Revision);
                if(i>0)Check(report,checkpoint.state.Revision>=ordered[i-1].state.Revision,"Capture chronology does not rewind or hide a divergent branch at "+Path.GetFileName(Path.GetDirectoryName(checkpoint.path)));
                Check(report,checkpoint.state.Receipts.Select((receipt,index)=>SameReceipt(receipt,latest.state.Receipts[index])).All(x=>x),"Checkpoint retains the exact final receipt prefix at revision "+checkpoint.state.Revision);
            }
            var restorePoint=ordered.Where(x=>x.state.Revision>0&&x.state.Revision<latest.state.Revision).LastOrDefault();
            Check(report,restorePoint!=null,"A nonzero captured checkpoint precedes the final gameplay continuation");report.restoreRevision=restorePoint.state.Revision;
            var checkpointGroups=ordered.GroupBy(x=>x.state.Revision).ToDictionary(g=>g.Key,g=>g.ToArray());
            var firstSimulation=Fresh();byte[] verifiedRestoreBytes=null;
            Progress(report,"first-genesis-replay",0);
            foreach(var receipt in latest.state.Receipts){
                ReplayReceipt(report,firstSimulation,receipt,true);report.firstReplayCommands++;
                if(report.firstReplayCommands%25==0)Progress(report,"first-genesis-replay",receipt.Revision);
                if(checkpointGroups.TryGetValue(receipt.Revision,out var atRevision))foreach(var checkpoint in atRevision)EqualCheckpoint(report,firstSimulation.Capture(),checkpoint,"First replay / "+Path.GetFileName(Path.GetDirectoryName(checkpoint.path)));
                if(receipt.Revision==restorePoint.state.Revision)verifiedRestoreBytes=Codec.Encode(firstSimulation.Capture());
            }
            var firstFinal=firstSimulation.Capture();report.firstReplaySHA256=Hash(Codec.Encode(firstFinal));EqualCheckpoint(report,firstFinal,latest,"First full replay final");
            Check(report,verifiedRestoreBytes!=null&&verifiedRestoreBytes.SequenceEqual(restorePoint.raw),"Restore starts with exact captured bytes already independently reproduced from genesis");
            var decoded=Codec.Decode(verifiedRestoreBytes);Check(report,Codec.Encode(decoded).SequenceEqual(verifiedRestoreBytes),"Verified checkpoint survives raw codec restore without edits");
            var restored=new Simulation(CampfireSourceScenario.CreateApproachPolicy(seed:1),decoded,ExecutionProfile.Laboratory);
            Progress(report,"restored-continuation",restorePoint.state.Revision);
            foreach(var receipt in latest.state.Receipts.Where(x=>x.Revision>restorePoint.state.Revision)){
                ReplayReceipt(report,restored,receipt,false);report.continuationCommands++;
                if(report.continuationCommands%25==0)Progress(report,"restored-continuation",receipt.Revision);
                if(checkpointGroups.TryGetValue(receipt.Revision,out var atRevision))foreach(var checkpoint in atRevision)EqualCheckpoint(report,restored.Capture(),checkpoint,"Restored continuation / "+Path.GetFileName(Path.GetDirectoryName(checkpoint.path)));
            }
            report.restoredContinuationSHA256=Hash(Codec.Encode(restored.Capture()));EqualCheckpoint(report,restored.Capture(),latest,"Codec-restored continuation final");
            Check(report,report.actualFinalSHA256==report.firstReplaySHA256&&report.actualFinalSHA256==report.restoredContinuationSHA256,"Actual final capture, independent genesis replay and restored continuation have one exact native hash");
            report.status="PASS";
        }catch(Exception e){report.error=e.ToString();}
        finally {
            report.inputFilesUnchanged=captures.All(c=>File.Exists(c.path)&&File.ReadAllBytes(c.path).SequenceEqual(c.raw));
            if(!report.inputFilesUnchanged){report.status="FAIL";report.error=(report.error??"")+"\nAn input capture changed during review; no reconciliation was attempted.";}
            string helper=Path.GetFullPath(Path.Combine(Application.dataPath,"../AgentScripts/CampfireFreshFightReplay.cs"));
            report.bindings=new {helper=File.Exists(helper)?new{path=helper,sha256=Hash(File.ReadAllBytes(helper))}:null,
                assemblies=new[]{typeof(Simulation).Assembly,typeof(SnapshotCodec).Assembly,typeof(CampfireSourceSession).Assembly}
                    .Select(a=>a.Location).Distinct().Where(File.Exists).Select(p=>new{path=p,sha256=Hash(File.ReadAllBytes(p))}).ToArray()};
            File.WriteAllText(Path.Combine(output,"REPLAY_RESULT.json"),JsonConvert.SerializeObject(report,Formatting.Indented));
            Progress(report,report.status=="PASS"?"finished":report.progressPass??"input-validation",report.status=="PASS"?report.finalRevision:report.progressRevision,report.status);
        }
        if(report.status!="PASS")throw new InvalidOperationException(Path.Combine(output,"REPLAY_RESULT.json")+" | "+report.error);
        return "PASS | "+Path.Combine(output,"REPLAY_RESULT.json")+" | "+report.firstReplayCommands+" actual receipts once; "+report.continuationCommands+" after codec restore";
    }
}
