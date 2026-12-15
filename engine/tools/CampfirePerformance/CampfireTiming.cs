// Outside the package. This runner times public host calls and compares exact historical bytes.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;

public static class CampfireTiming
{
    static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static void Check(bool condition,string message)
    {
        if(!condition)throw new InvalidOperationException(message);
    }

    static double Time<T>(Func<T> call,out T value)
    {
        var watch=Stopwatch.StartNew();
        value=call();
        watch.Stop();
        return Math.Round(watch.Elapsed.TotalMilliseconds,4);
    }

    static object Stats(IEnumerable<double> values)
    {
        var sorted=values.OrderBy(x=>x).ToArray();
        Check(sorted.Length>0,"No timing samples");
        return new {count=sorted.Length,p50ms=sorted[(sorted.Length-1)/2],
            p95ms=sorted[(int)Math.Ceiling(sorted.Length*.95)-1],maximumMs=sorted.Last()};
    }

#if FULLREPLAY
    const string Mode="FullReplay";
    static CampfireSourceSession Session(byte[] bytes) => new CampfireSourceSession(seed:1,saved:bytes,fullReplay:true);
#elif CANDIDATE
    const string Mode="Candidate";
    static CampfireSourceSession Session(byte[] bytes) => new CampfireSourceSession(seed:1,saved:bytes);
#elif BASELINE
    const string Mode="Baseline";
    static CampfireSourceSession Session(byte[] bytes) => new CampfireSourceSession(seed:1,saved:bytes);
#else
#error Select one host mode
#endif

    // Test-only inspection on detached snapshots. No edits to host state or active credentials.
#if !BASELINE
    static void CheckReader(Snapshot current, Snapshot legacy)
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var type=typeof(Validation).GetNestedType("ReceiptReader",BindingFlags.NonPublic);
        var create=type.GetConstructor(flags,null,new[]{typeof(Snapshot)},null);
        var read=type.GetMethod("Read",flags);
        object Reader(Snapshot s)=>create.Invoke(new object[]{s});
        var reader=Reader(current);
        Command Parse(object scope,CommandReceipt row)=>(Command)read.Invoke(scope,new object[]{row});
        var receipt=current.Receipts.Last().Copy();
        var original=Parse(reader,receipt);
        Check(ReferenceEquals(original,Parse(reader,receipt.Copy())),"No exact hit in one source134 pass");
        Check(!ReferenceEquals(original,Parse(Reader(current),receipt)),"Reader crossed validation scopes");
        var older=Reader(legacy);
        var prior=legacy.Receipts.Last();
        Check(!ReferenceEquals(Parse(older,prior),Parse(older,prior)),"Reader retained a source133 command");
        void Reject(Action<CommandReceipt> change)
        {
            // Same mutable row instance as the preceding successful read.
            var row=receipt.Copy();
            Parse(reader,row);
            change(row);
            try { Parse(reader,row); }
            catch(TargetInvocationException ex) when(ex.InnerException is ArgumentException){return;}
            throw new InvalidOperationException("Reader reused an invalidated receipt");
        }
        Reject(r=>r.Id="invalid id");
        Reject(r=>r.Principal="invalid principal");
        Reject(r=>r.Revision--);
        Reject(r=>r.Fingerprint="0"+r.Fingerprint);
        var changed=receipt.Copy();
        changed.Principal="other.principal";
        Check(!ReferenceEquals(original,Parse(reader,changed)),"Principal change reused command");
        changed.Id="different.id";
        Check(Parse(reader,changed).Id==changed.Id,"Id change reused command");
        changed.Fingerprint=changed.Fingerprint.Substring(0,changed.Fingerprint.LastIndexOf('|'))+"|7";
        Check(Parse(reader,changed).Y==7,"Changed canonical payload reused command");
        Check(original.Y==8&&original.MatchesReceipt(receipt),"Probe modified original");
        Validation.Snapshot(current);
        current.Receipts.Last().Fingerprint="0"+receipt.Fingerprint;
        try { Validation.Snapshot(current); }
        catch(ArgumentException){return;}
        throw new InvalidOperationException("Validation accepted a changed noncanonical payload");
    }
#endif

    public static void Run(string dir)
    {
        byte[] Read(string file)=>File.ReadAllBytes(Path.Combine(dir,file+".ddsave"));
        byte[] At(long n)=>Read("r"+n);
        var codec=new SnapshotCodec();
        var fingerprint=typeof(Command).GetProperty("Fingerprint",BindingFlags.Instance|BindingFlags.NonPublic);
        var terminal=codec.Decode(At(564));
        Check(terminal.Revision==564&&terminal.WireSchemaVersion==134,"Unexpected terminal profile");
        var restores=new List<object>();
        var rows=new List<object>();
        var captureTimes=new List<double>();
        var optionTimes=new List<double>();
        var partyTimes=new List<double>();
        var enemyTimes=new List<double>();
        var callTimes=new List<double>();
        var checks=new List<string>();

        CampfireSourceSession Restore(string label,byte[] source)
        {
            double restore=Time(()=>Session(source),out var host);
            Check(host.Save().SequenceEqual(source),"Restore changed "+label);
            restores.Add(new {label,restoreMs=restore,sha256=Hash(source)});
            return host;
        }
        // First session restore in this process, after reading the terminal save.
        var first=Restore("cold 134 r249",At(249));
        var last=Restore("134 r554",At(554));
        foreach(var n in new[]{250}.Concat(Enumerable.Range(555,10)))
        {
            var host=n==250?first:last;
            var receipt=terminal.Receipts[n-1];
            Check(receipt.Revision==n,"Unexpected receipt sequence");
            var command=CommandHistory.Read(receipt);
            bool enemy=receipt.Principal=="camp.enemies";
            Check(enemy||receipt.Principal=="camp.player","Unrecognized principal");
            var expected=At(n);
            double capture=Time(host.Capture,out var before);
            Check(before.Revision==n-1,"Wrong predecessor");
            // Exercise the four companion option lookups made by the HUD, including off-turn responses.
            double options=Time(()=>CampfireSourceScenario.Party.Select(id=>host.Options(id)).ToArray(),out var offered);
            var target=enemy?null:offered.SelectMany(c=>c).Single(c=>c.Id==receipt.Id&&c.MatchesReceipt(receipt));
            double submit=Time(()=>enemy?host.StepEnemy():host.SubmitPlayer(target),out var result);
            Check(result!=null&&result.Outcome==Outcome.Committed,"Failed live step "+n+" "+result?.Code);
            double save=Time(host.Save,out var actual);
            Check(expected.SequenceEqual(actual),"Live host mismatch at "+n);
            captureTimes.Add(capture);optionTimes.Add(options);callTimes.Add(submit);
            (enemy?enemyTimes:partyTimes).Add(submit);
            var optionsSha256=Hash(JsonSerializer.SerializeToUtf8Bytes(offered.Select(group=>group.Select(c=>
                new {c.Id,fingerprint=(string)fingerprint.GetValue(c)}))));
            rows.Add(new {revision=n,command=command.Kind.ToString(),actor=command.Actor,api=enemy?"StepEnemy":"SubmitPlayer",
                captureMs=capture,fourPartyOptionsMs=options,offered=offered.Sum(x=>x.Count),optionsSha256,callMs=submit,saveMs=save,sha256=Hash(actual)});
            Console.WriteLine("r"+n+" "+command.Kind+" call "+submit+" ms, options "+options+" ms");
            if(n==250)
            {
                var duplicate=host.SubmitPlayer(target);
                Check(duplicate.Outcome==Outcome.Duplicate&&host.Save().SequenceEqual(expected),"Duplicate mutated state");
                var stale=new Command("camp.time.stale",target.Actor,target.ExpectedRevision,target.Kind,target.Target,target.X,target.Y);
                Check(host.SubmitPlayer(stale).Code=="StaleRevision"&&host.Save().SequenceEqual(expected),"Stale command mutated state");
                checks.Add("r250 duplicate and stale unchanged");
            }
        }
        checks.Add("All 11 live host steps match the prior committed checkpoints");
        var closed=Restore("134 r564",At(564));
        Check(last.BattleFinished&&closed.BattleFinished&&closed.BattleOutcome=="Defeat"&&closed.StepEnemy()==null
            &&CampfireSourceScenario.Party.All(id=>closed.Options(id).Count==0)&&closed.Save().SequenceEqual(At(564)),"Terminal lock failure");
        checks.Add("Terminal save, restore and lock");
        var legacy=Restore("133 r249",Read("source133-r249"));
        Check(!legacy.Options(CampfireSourceRosterContent.Cleric).Any(c=>c.Kind==CommandKind.TacticalStep&&c.X==3&&c.Y==8),
            "Earlier profile gained successor movement");
        checks.Add("133 retained limits and bytes");
        var altered=codec.Decode(At(554));
        altered.RandomState=altered.RandomState==1?2u:1u;
        var alteredBytes=codec.Encode(altered);
        string restoreRejection=null;
        try { _=Session(alteredBytes); }
        catch(ArgumentException e){restoreRejection=e.Message;}
        Check(restoreRejection!=null,"Noncanonical RNG restore accepted");
        checks.Add("Valid-checksum altered RNG rejected at construction");
#if !BASELINE
        CheckReader(codec.Decode(At(250)),codec.Decode(Read("source133-r249")));
        checks.Add("Reader scoped to one 134 pass, change each field on copied receipts, strict noncanonical rejection, no sharing on 133");
#endif

        var report=new {
            status="PASS",mode=Mode,at=DateTime.UtcNow.ToString("O"),
            scope="Headless public host. Sequential stopwatch timings in milliseconds including any first-use costs. Separate Capture, four party Options lookups, SubmitPlayer or StepEnemy, Save. Excludes rendering and external pacing. Percentiles use nearest rank.",
            summary=new {capture=Stats(captureTimes),fourPartyOptions=Stats(optionTimes),hostCommand=Stats(callTimes),
                player=Stats(partyTimes),enemy=Stats(enemyTimes)},
            restores,rows,checks,restoreRejection
        };
        File.WriteAllText(Path.Combine(dir,"timing.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
    }
}
