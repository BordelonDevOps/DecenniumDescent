param([Parameter(Mandatory)][string]$Managed,[Parameter(Mandatory)][string]$Name)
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
        if(!raw.SequenceEqual(g.Save())||!CampfireBulwarkProfile.IsSelected(s))throw new Exception("Replay mismatch");
        bool ready=SourceGuardRules.Ready(s);
        int ac=SourceProtectiveRules.ArmorClass(s);
        string name=Path.GetFileName(path);
        if((name=="ready.ddsave"&&(!ready||ac!=22))||(name=="guard.ddsave"&&(ready||ac!=20||s.SourceGuard?.SpentRevision!=96))
            ||(name=="block.ddsave"&&(s.SourceGuard!=null||ac!=20)))throw new Exception("Defense changed");
        return $"r{s.Revision} AC {ac} ready {ready} spent {s.SourceGuard?.SpentRevision??0}";
    }
}
'@
Add-Type -ReferencedAssemblies $refs -TypeDefinition $code
$checks=@(foreach($folder in 'Guard01','Physical01'){
    foreach($f in Get-ChildItem -LiteralPath "$PSScriptRoot/$folder" -Filter '*.ddsave'){
        [ordered]@{folder=$folder;file=$f.Name;restored=[HudReplay]::Capture($f.FullName);identical=$true;sha256=(Get-FileHash $f.FullName).Hash}
    }
})
if($checks.Count -ne 7){throw 'Expected seven HUD snapshots'}
[ordered]@{assemblies=$assemblies;fullReplay=$true;checks=$checks}|ConvertTo-Json -Depth 6|Set-Content "$PSScriptRoot/$Name.json"
Write-Host "PASS $($checks.Count) strict HUD saves"
