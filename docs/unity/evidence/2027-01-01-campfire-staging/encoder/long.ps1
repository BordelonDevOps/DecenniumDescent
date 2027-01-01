param([Parameter(Mandatory)][string]$Build,[Parameter(Mandatory)][string]$Out)
$ErrorActionPreference="Stop"
[Diagnostics.Process]::GetCurrentProcess().PriorityClass=[Diagnostics.ProcessPriorityClass]::BelowNormal
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
foreach($part in "Core","Persistence","LabModel"){
    $dll=(Resolve-Path "$Build/Decennium.Foundation.$part.dll").Path
    Add-Type -Path $dll
    $refs+=$dll
}
$t="com.decennium.foundation/Tests/EditMode"
function Select-TestFragment([string]$From,[string]$Start,[string]$End){
    $src=Get-Content -LiteralPath "$t/$From.cs" -Raw
    $a=$src.IndexOf($Start)
    return $src.Substring($a,$src.IndexOf($End,$a)-$a)
}
$helpers=(Select-TestFragment 'FoundationCases' 'private static byte[] Bytes(Simulation' 'private static Dictionary<string, Action> Cases')+
 (Select-TestFragment 'CampfireApproachEntryCases' 'private static Authority EntryGrant' 'private static Simulation EntryCopy')+
 (Select-TestFragment 'CampfireContinuationCases' 'private static void CheckContinuationSegments' 'private static void CheckContinuationIntegrity')
$case=Get-Content -LiteralPath "$t/CampfireContinuationLongCases.cs" -Raw
$case=$case.Replace('using System;','using System;using System.IO;')
$case=$case.Replace('private static void AddCampfireContinuationLongCases', $helpers+'
private static string folder;
public static void SaveLongHistory(string destination) {
   folder=destination;
   var cases=new Dictionary<string,Action>();
   AddCampfireContinuationLongCases(cases);
   cases["campfire_continuation_long_history"]();
}
private static void AddCampfireContinuationLongCases')
$case=$case.Replace('var saved=Bytes(live);','var saved=Bytes(live);File.WriteAllBytes(Path.Combine(folder,"long.ddsave"),saved);')
$case=$case.Replace('var after=Bytes(restored);','var after=Bytes(restored);File.WriteAllBytes(Path.Combine(folder,"next.ddsave"),after);')
$case=$case.Replace('var result=simulation.Execute(EntryGrant(command),command);','if(command.ExpectedRevision%100==0)Console.WriteLine("r"+command.ExpectedRevision);var result=simulation.Execute(EntryGrant(command),command);')
Add-Type -ReferencedAssemblies $refs -TypeDefinition $case -CompilerOptions "/define:DECENNIUM_TEST_ONLY,HEADLESS_TESTS"
$dest=(New-Item -ItemType Directory -Path $Out).FullName
[Decennium.Foundation.Tests.FoundationCases]::SaveLongHistory($dest)
