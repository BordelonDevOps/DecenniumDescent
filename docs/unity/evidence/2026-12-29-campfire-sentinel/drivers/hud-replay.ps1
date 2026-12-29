param([Parameter(Mandatory)][string]$Managed,[Parameter(Mandatory)][string]$Name,[string]$Trial='Soldier01')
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
        var g=new CampfireSourceSession(seed:3,saved:raw,fullReplay:true);
        var s=g.Capture();
        if(!raw.SequenceEqual(g.Save())||!CampfireSentinelProfile.IsSelected(s))throw new Exception("Replay mismatch");
        const string id=CampfireSourceRosterContent.Soldier;
        int ac=CampfirePartyGuide.SoldierArmorClass(s);
        var weapon=s.RepeatingCrossbows.Single(w=>w.Id==CampfireSourceRosterContent.SoldierWeaponId);
        string name=Path.GetFileName(path);
        int loaded=weapon.LoadedBoltLots.Count;
        bool zone=s.OverwatchDesignations.Any(z=>z.OwnerId==id&&z.Status==OverwatchDesignationStatus.Active);
        bool after=name=="shot.ddsave"||name=="watch.ddsave";
        if(loaded!=(after?9:10)||zone!=(name=="watch.ddsave")||ac!=(name=="genesis.ddsave"?16:17)
            ||after&&!s.SoldierTacticalEffects.Any(e=>e.Kind==SoldierTacticalEffectKind.CoveringFire&&e.Status==SoldierTacticalEffectStatus.Active))
            throw new Exception("Soldier state changed during round trip");
        return $"r{s.Revision} AC {ac} loaded {loaded} zone {zone}";
    }
}
'@
Add-Type -ReferencedAssemblies $refs -TypeDefinition $code
$checks=@(foreach($folder in $Trial){
    foreach($f in Get-ChildItem -LiteralPath "$PSScriptRoot/$folder" -Filter '*.ddsave'){
        [ordered]@{folder=$folder;file=$f.Name;restored=[HudReplay]::Capture($f.FullName);identical=$true;sha256=(Get-FileHash $f.FullName).Hash}
    }
})
if($checks.Count -ne 4){throw 'Expected four HUD snapshots'}
[ordered]@{assemblies=$assemblies;fullReplay=$true;checks=$checks}|ConvertTo-Json -Depth 6|Set-Content "$PSScriptRoot/$Name.json"
Write-Host "PASS $($checks.Count) strict HUD saves"
