"""Build an instrumented *copy* of the candidate, strictly for stage diagnostics."""
from pathlib import Path
import shutil, subprocess as sp,sys,os
root=Path(sys.argv[1]).resolve()
src=root/"candidate"
dst=root/"profile"
for d in ["tools","com.decennium.foundation"]:
    shutil.copytree(src/d,dst/d)
pkg=dst/"com.decennium.foundation"
core=pkg/"Runtime/Core"
lab=pkg/"Laboratory/Model"
(core/"GuardPerfMetrics.cs").write_text("""
using System;
using System.Diagnostics;
using System.Collections.Generic;
namespace Decennium.Foundation {
 public static class GuardPerfMetrics {
  static long start,alloc;
  static string command;
  static bool active;
  static int round;
  public static readonly List<string> Rows=new List<string>();
  public static void Begin(string name,long revision) {
    active=revision>=6 && revision<24;
    round=0;
    command=revision+"\\t"+name;start=Stopwatch.GetTimestamp();alloc=GC.GetAllocatedBytesForCurrentThread();
  }
  public static void Mark(string name) {
    if(!active)return;
    long us=(Stopwatch.GetTimestamp()-start)*1000000/Stopwatch.Frequency;
    long delta=GC.GetAllocatedBytesForCurrentThread()-alloc;
    Rows.Add(command+"\\t"+round+++"\\t"+name+"\\t"+us+"\\t"+delta);
    start=Stopwatch.GetTimestamp();alloc=GC.GetAllocatedBytesForCurrentThread();
  }
  public static void End(string name){Mark(name);active=false;}
 }
}
""")
def change(path, substitutions):
    data=path.read_text(encoding="utf-8-sig")
    for search,mark,after in substitutions:
        assert data.count(search)==1,(search,data.count(search))
        code='GuardPerfMetrics.'+(mark[1:] if mark.startswith('!') else 'Mark("'+mark+'");')
        data=data.replace(search,search+'\n'+code if after else code+'\n'+search)
    path.write_text(data,encoding="utf-8")
change(core/"Simulation.cs",[
 ("public CommandResult Execute(Authority authority, Command command)\n        {","!Begin(command.Kind.ToString(),state.Revision);",1),
 ("NativeExecutionEvidenceV1 executionEvidence;","preflight & candidate copy",1),
 ("executionEvidence = capture.Freeze();","freeze",1),
 ("if (checkpoint == null || checkpoint.VerifyNext","shape",0),
 ("var committed = candidate.Copy();","verified",0),
 ("var nextReadState = PrepareReadStateV1(committed);","read state",1),
 ("return AcceptedResult(acceptedReceipt, Outcome.Committed).WithExecutionEvidenceV1(executionEvidence);",'!End("commit");',0)
])
change(lab/"SharedObservationActions.cs",[
 ("NativeResolutionFailureV1 error = ResolveCoreFailureV1(s, c, passage: passage);","resolve core",1),
 ("if (error == null && ObservationRules.Enabled(s))\n                ObservationRules.Refresh(s, s.RuleClock, s.Revision + 1);","reconcile",0),
 ("ObservationRules.Refresh(s, s.RuleClock, s.Revision + 1);\n            if (error == null) ReconcileCharterAttempt(s, c);","observation & charter",1),
 ("if (error == null) ReconcileClericLongRestAccess(s,c);\n            return error;","resolution tail",0)
])
change(lab/"VerifiedSharedWorldCheckpoint.cs",[
 ('if (!Matches(predecessor, canonicalPredecessor)) return "InvalidVerifiedPrefixBytes";',"validate policy & predecessor",1),
 ('var replay = codec.Decode(canonicalPredecessor);',"decode",1),
 ('var reconstructed = codec.Encode(replay);',"encode",1),
 ('if (!Matches(candidate, reconstructed)) return "InvalidSharedWorldReplay";',"match candidate",1)
])
change(lab/"CampfireSourceSession.cs",[
 ("if(cachedOptions.TryGetValue(actor,out var known))return known;",'!Begin("Options."+actor,simulation.Capture().Revision);',1),
 ("var admission=assess(authority,command);","discover",0),
 ("var admission=assess(authority,command);","assess",1),
 ("var commands=available.ToArray();","remaining discovery",1),
 ('if(!read)throw new InvalidOperationException("Campfire command projection unavailable.");','!End("cards");',0)
])
with (dst/"build.log").open("w") as log:
    sp.run(["pwsh","-NoProfile","-File",str(dst/"tools/Compile-Foundation.ps1")],stdout=log,stderr=sp.STDOUT,check=True,
           env={**os.environ,"DOTNET_PROCESSOR_COUNT":"2"},
           creationflags=sp.BELOW_NORMAL_PRIORITY_CLASS if os.name=="nt" else 0)

