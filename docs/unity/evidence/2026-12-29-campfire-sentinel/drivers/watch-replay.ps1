param([Parameter(Mandatory)][string]$Managed,[Parameter(Mandatory)][string]$Name,[string]$Trial='Watch01')
$ErrorActionPreference='Stop'
$refs=@(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)
$assemblies=[ordered]@{}
foreach($part in 'Core','Persistence','LabModel'){
    $dll=Get-Item -LiteralPath "$Managed/Decennium.Foundation.$part.dll"
    if([Reflection.Assembly]::LoadFrom($dll.FullName).Location -ne $dll.FullName){throw 'Wrong DLL'}
    $refs+=$dll.FullName
    $assemblies[$dll.Name]=(Get-FileHash -LiteralPath $dll.FullName).Hash
}
$code=@'
using System;
using System.IO;
using System.Linq;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
public static class HudReplay {
    public static string Capture(string path){
        byte[] raw=File.ReadAllBytes(path);
        var g=new CampfireSourceSession(seed:14,saved:raw,fullReplay:true);
        var s=g.Capture();
        if(!raw.SequenceEqual(g.Save())||!CampfireSentinelProfile.IsSelected(s))throw new Exception("Replay mismatch");
        const string id=CampfireSourceRosterContent.Soldier;
        int ac=CampfirePartyGuide.SoldierArmorClass(s);
        var weapon=s.RepeatingCrossbows.Single(w=>w.Id==CampfireSourceRosterContent.SoldierWeaponId);
        string name=Path.GetFileName(path);
        int loaded=weapon.LoadedBoltLots.Count;
        var intervals=s.OverwatchIntervals.Where(i=>i.ActorId==id).OrderByDescending(i=>i.LastRegularStart).ToArray();
        if(intervals.Length<2)throw new Exception("Missing historical turn");
        var current=intervals[0];
        bool zone=s.OverwatchDesignations.Any(z=>z.OwnerId==id&&z.Status==OverwatchDesignationStatus.Active&&z.LastRegularStart==current.LastRegularStart);
        bool pending=s.OverwatchOffers.Any(o=>o.OwnerId==id&&o.Status==OverwatchOfferStatus.Pending);
        string state=pending?"trigger":current.ShotStatus==OverwatchShotStatus.Spent?"fired":current.ShotStatus==OverwatchShotStatus.Forfeited?"forfeited":zone?"set":"off";
        if(name!=$"{s.Revision}-Overwatch {state}.ddsave")throw new Exception("Restored watch status mismatch");
        if((state=="fired"&&loaded!=5)||(state=="forfeited"&&loaded!=6))throw new Exception("Reaction ammo changed");
        return $"r{s.Revision} AC {ac} loaded {loaded} watch {state} rng {s.RandomState}";
    }
}
'@
Add-Type -ReferencedAssemblies $refs -TypeDefinition $code
$checks=@(foreach($folder in $Trial){
    foreach($f in Get-ChildItem -LiteralPath "$PSScriptRoot/$folder" -Filter '*.ddsave'){
        [ordered]@{folder=$folder;file=$f.Name;restored=[HudReplay]::Capture($f.FullName);identical=$true;sha256=(Get-FileHash $f.FullName).Hash}
    }
})
if($checks.Count -ne 6){throw 'Expected six Overwatch snapshots'}
[ordered]@{assemblies=$assemblies;fullReplay=$true;checks=$checks}|ConvertTo-Json -Depth 6|Set-Content "$PSScriptRoot/$Name.json"
Write-Host "PASS $($checks.Count) strict HUD saves"
