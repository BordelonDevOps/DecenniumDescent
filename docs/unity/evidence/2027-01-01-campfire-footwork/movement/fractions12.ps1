param([string]$Run='k2')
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
public static class Path12 {
    public static void Fractions(string dir){
        foreach(string actor in new[]{R.Cleric,R.Soldier,R.Paladin}){
        var save=System.IO.File.ReadAllBytes(System.IO.Path.Combine(dir,actor.Split('.').Last()+".ddsave"));
        var prior=new SnapshotCodec().Decode(save);
        var game=new CampfireSourceSession(seed:1,infiltration:true);
        for(int i=0;i<prior.Receipts.Count();i++){
            var cmd=CommandHistory.Read(prior.Receipts[i]);
            if(game.SubmitPlayer(cmd).Outcome!=Outcome.Committed)throw new Exception("r"+(i+1));
            var s=game.Capture();
            if(cmd.Kind!=CommandKind.AdvanceClock||s.WorldTraversals.Length==0)continue;
            var p=WorldPositionResolver.Position(s,actor);
            Console.WriteLine($"{actor.Split('.').Last()}\t{s.Revision}\t{p.X.Numerator}\t{p.X.Denominator}\t{p.Y.Numerator}\t{p.Y.Denominator}");
        }
        if(!save.SequenceEqual(game.Save())) throw new Exception("Route replay bytes differ");
        }
    }
}
'@
Add-Type -TypeDefinition $c -ReferencedAssemblies $refs
[Path12]::Fractions("$PSScriptRoot/$Run")
