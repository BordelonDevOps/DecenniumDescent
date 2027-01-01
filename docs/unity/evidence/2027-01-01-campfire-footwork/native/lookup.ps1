param([Parameter(Mandatory)][string]$Build,[Parameter(Mandatory)][string]$Save,[Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
foreach($part in 'Core','Persistence','LabModel'){
    $dll=(Resolve-Path "$Build/Decennium.Foundation.$part.dll").Path
    Add-Type -Path $dll
    $refs+=$dll
}
$code=@'
using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
public static class ReceiptLookup {
    delegate NativeCommandConstraintV1 After(Authority grant, Command command,out CommandReceipt result);
    static void Need(bool b,string label){if(!b)throw new Exception(label);}
    public static void Run(string file,string output){
        var bytes=File.ReadAllBytes(file);
        var codec=new SnapshotCodec();
        var game=new CampfireSourceSession(seed:1,saved:bytes);
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var simulation=(Simulation)typeof(CampfireSourceSession).GetField("simulation",flags).GetValue(game);
        var state=(Snapshot)typeof(Simulation).GetField("state",flags).GetValue(simulation);
        var method=typeof(Simulation).GetMethod("AssessCommandAfterAuthorityV1",flags);
        var lookup=(After)method.CreateDelegate(typeof(After),simulation);
        var grant=CampfireSourceScenario.PlayerAuthority();
        var rows=state.Receipts;
        var first=rows.First(x=>x.Principal==grant.Principal);
        var exact=CommandHistory.Read(first);
        var unknown=new Command("lookup.unseen",exact.Actor,state.Revision,CommandKind.Hide);
        var current=game.Options(state.Encounter.CurrentActor).First();
        var fresh=current.Actor.StartsWith("camp.party.",StringComparison.Ordinal)?current:unknown;
        Need(simulation.Execute(grant,exact).Outcome==Outcome.Duplicate,"exact retry");
        var revoked=new Authority(grant.Principal,Array.Empty<string>());
        Need(simulation.Execute(revoked,exact).Outcome==Outcome.Rejected,"revoked grant");
        var wrong=new Authority("camp.invalid",CampfireSourceScenario.Party,false,true,CampfireSourceScenario.Party,CampfireSourceScenario.Party);
        Need(simulation.Execute(wrong,exact).Outcome==Outcome.Rejected,"different principal");
        var changed=new Command(exact.Id,exact.Actor,exact.ExpectedRevision,CommandKind.Hide);
        Need(simulation.Execute(grant,changed).Outcome==Outcome.Rejected,"same principal ID conflict");
        Need(bytes.SequenceEqual(game.Save()),"negative calls changed snapshot");
        // Diagnostic only. The private helper returns a constraint, and never
        // executes any command or provides authority to submit one.
        int calls=0;
        var checks=new Dictionary<string,string>();
        void Check(string label,CommandReceipt[] data,CommandReceipt expected,string code,Type error=null){
            state.Receipts=data;
            try{
                var result=lookup(grant,exact,out var match);
                Need(error==null&&ReferenceEquals(expected,match)&&result?.NativeCode==code,label);
                checks[label]=(code??(match==null?"absent":"exact"));
            }catch(Exception e) when(e.GetType()==error){
                if(e is ArgumentNullException arg)Need(arg.ParamName=="source",label);
                checks[label]=e.GetType().Name;
            }finally{state.Receipts=rows;}
        }
        var conflict=first.Copy();conflict.Fingerprint+="x";
        var other=first.Copy();other.Principal="camp.other";
        Check("first exact",new[]{first,conflict},first,null);
        Check("first conflict",new[]{conflict,first},conflict,"CommandIdConflict");
        Check("wrong principal skipped",new[]{other,first},first,null);
        Check("prior null",new CommandReceipt[]{null,first},null,null,typeof(NullReferenceException));
        Check("later null ignored",new CommandReceipt[]{first,null},first,null);
        Check("empty",Array.Empty<CommandReceipt>(),null,"StaleRevision");
        Check("absent",new[]{other},null,"StaleRevision");
        Check("null array",null,null,null,typeof(ArgumentNullException));
        var costs=new List<object>();
        for(int r=0;r<5;r++){
            long start=Stopwatch.GetTimestamp(),mem=GC.GetAllocatedBytesForCurrentThread();
            for(int j=0;j<15000;j++){
               var result=lookup(grant,fresh,out var match);calls++;
               Need(result==null&&match==null,"mismatch");
            }
            long alloc=GC.GetAllocatedBytesForCurrentThread()-mem,elapsed=Stopwatch.GetTimestamp()-start;
            costs.Add(new{iterations=15000,allocated=alloc,microseconds=elapsed*1000000/Stopwatch.Frequency});
        }
        Need(bytes.SequenceEqual(game.Save()),"benchmark changed state");
        File.WriteAllText(output,JsonSerializer.Serialize(new{rows=rows.Length,calls,checks,costs,immutable=true,liveRetry=true,authorityControls=true},new JsonSerializerOptions{WriteIndented=true}));
    }
}
'@
Add-Type -ReferencedAssemblies $refs -TypeDefinition $code
[ReceiptLookup]::Run((Resolve-Path $Save).Path,[IO.Path]::GetFullPath($Output))

