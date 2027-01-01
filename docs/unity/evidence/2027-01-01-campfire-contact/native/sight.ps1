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
using System.IO;
using System.Text.Json;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
public static class SightProbe {
 static void Need(bool ok,string message){ if(!ok)throw new Exception(message); }
 static string Hash(byte[] b)=>Convert.ToHexString(SHA256.HashData(b));
 static string State(Snapshot s)=>Hash(JsonSerializer.SerializeToUtf8Bytes(s.ObserverKnowledge));
 public static void Run(string path,string output){
    byte[] bytes=File.ReadAllBytes(path);
    var codec=new SnapshotCodec();
    Snapshot terminal=codec.Decode(bytes);
    var policy=CampfireSourceScenario.CreateInfiltrationPolicy(1);
    var s=policy.Initial();
    var thief=CampfireApproachProfile.Party.Single(x=>x.EndsWith(".thief"));
    const ObservationAlgorithmVersion exact=ObservationAlgorithmVersion.ExactPathIntervalsV2;
    const ObservationAlgorithmVersion legacy=ObservationAlgorithmVersion.LegacySampledV1;
    var replay=typeof(TestOnlySharedWorldPolicy).GetMethod("ReplayReceipt",BindingFlags.Instance|BindingFlags.NonPublic);
    var actual=new List<(Snapshot state,WorldTraversalRecord edge)>();
    foreach(var row in terminal.Receipts.Take(13)){
        Need((bool)replay.Invoke(policy,new object[]{s,row,null,false}),"prefix "+row.Revision);
        if(CommandHistory.Read(row).Kind!=CommandKind.BeginWorldStep)continue;
        var edge=s.WorldTraversals.Single(x=>x.Status==WorldTraversalStatus.Moving);
        Need(edge.ActorId==thief,"mover");
        actual.Add((s.Copy(),edge));
    }
    Need(actual.Count==5,"expected 5 real edges");
    var results=new List<object>();
    var times=new List<object>();
    var errors=new Dictionary<string,string>();
    void Gated(Snapshot state,string kind){
        var current=state.Conditions.Single(q=>q.Target==thief);
        var condition=new ConditionApplicationData("sight.gate","TEST_ONLY.supplement","TEST_ONLY.sight-control",kind,null,"source-end",true);
        var journal=ConditionHistory.Restore(current).Append(ConditionOperation.Apply("sight.apply",current.Now,condition)).State.Journal;
        state.Conditions=state.Conditions.Select(x=>x.Target==thief?journal:x).ToArray();
    }
    void Probe(string label,Snapshot source,WorldTraversalRecord edge,ObservationAlgorithmVersion algorithm,
       Action<Snapshot> mutate=null,bool reject=false,int start=0,int end=5,bool blind=false){
        Snapshot copy=source.Copy();
        copy.ObserverKnowledge=Array.Empty<ObserverKnowledgeRecord>();
        mutate?.Invoke(copy);
        var seg=new[]{new ObservationMovementSegment(edge,new RuleQuantity(start),new RuleQuantity(end))};
        string outcome="ok";
        try{ObservationRules.ProcessWorldTraversalSegments(copy,seg,new RuleTime(1),new RuleTime(2),copy.Revision+1,algorithm);}
        catch(Exception ex){outcome=ex.GetType().Name;errors.Add(label,outcome);}
        Need((outcome!="ok")==reject,label+" "+outcome);
        var rows=copy.ObserverKnowledge;
        if(blind)Need(rows.Length==0,label+" unexpected location");
        if(label.StartsWith("invisible-"))Need(!rows.Any(x=>x.TargetId==thief),"invisible target seen");
        if(label.StartsWith("blinded-"))Need(!rows.Any(x=>x.ObserverId==thief),"blinded observer sees");
        if(label.StartsWith("unobstructed-"))Need(rows.Length>0,"clear space supplied no observations");
        int knownByEnemies=rows.Count(x=>CampfireApproachProfile.Enemies.Contains(x.ObserverId)&&CampfireApproachProfile.Party.Contains(x.TargetId));
        if(CampfireScoutedProfile.Staging(copy))Need(knownByEnemies==0,label+" violated staging");
        results.Add(new{label,status=outcome,known=rows.Length,knownByEnemies,hash=State(copy)});
    }
    foreach(var p in actual){
        var e=p.edge;
        Probe("edge-"+p.state.Revision,p.state,e,exact);
        Probe("fraction-"+p.state.Revision,p.state,e,exact,start:1,end:3);
        Probe("legacy-"+p.state.Revision,p.state,e,legacy);
    }
    var a=actual[0];
    foreach(var mode in new[]{legacy,exact}){
        Probe("complete-"+mode,CampfireSourceScenario.CreateCompletionPolicy(1).Initial(),a.edge,mode);
        Probe("approach-"+mode,CampfireSourceScenario.CreateApproachPolicy(1).Initial(),a.edge,mode);
        Probe("invisible-"+mode,a.state,a.edge,mode,x=>Gated(x,"Invisible"));
        Probe("blinded-"+mode,a.state,a.edge,mode,x=>Gated(x,"Blinded"));
        Probe("walled-"+mode,a.state,a.edge,mode,x=>x.ObservationCells=new[]{
            new ObservationMapCellRecord(a.edge.FromX,a.edge.FromY,true,false,false,false),
            new ObservationMapCellRecord(a.edge.ToX,a.edge.ToY,true,false,false,false)},blind:true);
        Probe("unobstructed-"+mode,a.state,a.edge,mode,x=>{
            x.ObservationCells=Array.Empty<ObservationMapCellRecord>();
            x.ObservationProfiles=x.Actors.Select(v=>new ObservationProfileRecord(v.Id,1000,10)).ToArray();});
        Probe("duplicate-profile-"+mode,a.state,a.edge,mode,x=>x.ObservationProfiles=x.ObservationProfiles.Concat(x.ObservationProfiles).ToArray(),true);
        Probe("missing-condition-"+mode,a.state,a.edge,mode,x=>x.Conditions=x.Conditions.Where(v=>v.Target!=thief).ToArray(),true);
        Probe("disabled-"+mode,a.state,a.edge,mode,x=>x.ObservationMapWidth=0,blind:true);
        Probe("empty-"+mode,a.state,a.edge,mode,start:1,end:1,blind:true);
        Probe("reverse-"+mode,a.state,a.edge,mode,start:5,end:3,blind:true);
    }
    Probe("invalid-version",a.state,a.edge,(ObservationAlgorithmVersion)0,reject:true);
    for(int r=0;r<6;r++)foreach(var p in actual){
        var x=p.state.Copy();
        var segs=new[]{new ObservationMovementSegment(p.edge,default,new RuleQuantity(5))};
        long alloc=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
        ObservationRules.ProcessWorldTraversalSegments(x,segs,new RuleTime(1),new RuleTime(2),x.Revision+1,exact);
        long us=(Stopwatch.GetTimestamp()-start)*1000000/Stopwatch.Frequency,used=GC.GetAllocatedBytesForCurrentThread()-alloc;
        times.Add(new{r,x.Revision,us,allocated=used,hash=State(x)});
    }
    Need(bytes.SequenceEqual(codec.Encode(terminal)),"changed terminal");
    var data=JsonSerializer.SerializeToUtf8Bytes(results);
    File.WriteAllBytes(output+".trace",data);
    File.WriteAllText(output,JsonSerializer.Serialize(new{tests=results.Count,traceSHA256=Hash(data),errors,results,times},new JsonSerializerOptions{WriteIndented=true}));
 }
}
'@
Add-Type -ReferencedAssemblies $refs -TypeDefinition $code
[SightProbe]::Run((Resolve-Path $Save).Path,[IO.Path]::GetFullPath($Output))

