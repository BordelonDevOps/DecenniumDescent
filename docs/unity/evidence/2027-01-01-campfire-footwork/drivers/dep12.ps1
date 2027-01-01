param([string]$Source='reaction12.inc')
$ErrorActionPreference='Stop'
[System.Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
$refs=Get-ChildItem -Path "$PSHOME/ref/*.dll" | Select-Object -ExpandProperty FullName
$dir=Get-ChildItem "$PSScriptRoot/../infiltrationNative/r3" -Directory|Select-Object -First 1
foreach($part in 'Core','Persistence','LabModel'){
  $dll="$($dir.FullName)/Decennium.Foundation.$part.dll"
  Add-Type -Path $dll
  $refs+=$dll
}
$c=@'
using System;
using System.Linq;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using R=Decennium.Foundation.Laboratory.CampfireSourceRosterContent;
public static class Probe12 {
    static void Require(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static void Write(string s)=>Console.WriteLine(s);
'@
$c+=Get-Content "$PSScriptRoot/$Source" -Raw
$c+=@'
    public static void Test(){
        var g=Departure(1);
        var c=g.Options(R.Thief).Single(x=>x.Kind==CommandKind.TacticalStep&&x.X==8&&x.Y==5);
        for(int i=0;i<7;i++){
            var result=i==0?g.SubmitPlayer(c):g.StepEnemy();
            if(result==null){
                var decline=g.Options(R.Cleric).FirstOrDefault(x=>x.Kind==CommandKind.DeclineShield);
                if(decline==null)break;
                result=g.SubmitPlayer(decline);
            }
            var s=g.Capture(); var cmd=CommandHistory.Read(s.Receipts.Last());
            Write($"r{s.Revision} {cmd.Actor} {cmd.Kind} {result.Outcome} interpose={s.SourceProtective?.Pending?.AttackId} shield={s.SourceWard?.ShieldPending} attacker={s.SourceWard?.PendingAttacker}");
            if(s.SourceProtective?.Pending!=null){
                Write($"Interpose offered for {s.SourceProtective.Pending.Damage} amount {s.SourceProtective.Pending.Amount}");
                foreach(var a in g.Options(R.Paladin))Write(a.Kind+" "+a.X);
                break;
            }
        }
    }
}
'@
Add-Type -TypeDefinition $c -ReferencedAssemblies $refs
[Probe12]::Test()
