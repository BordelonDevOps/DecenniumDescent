param([string]$Build='r2',[string]$Run='focus',[switch]$Compile,[string]$Only='')
$ErrorActionPreference='Stop'
[System.Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
$base=(Get-ChildItem "$PSScriptRoot/$Build" -Directory|Select-Object -First 1).FullName
$dst=(New-Item -ItemType Directory -Path "$PSScriptRoot/$Run").FullName
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
foreach($part in 'Core','Persistence','LabModel'){
    $dll=Join-Path $base "Decennium.Foundation.$part.dll"
    Add-Type -Path $dll
    $refs+=$dll
}
$testsDll='Decennium.Foundation.HeadlessTests.dll'
if($Compile){
    $testRoot="$PSScriptRoot/../../com.decennium.foundation/Tests/EditMode"
    $tests=@(Get-ChildItem "$testRoot/*Cases.cs"|ForEach-Object FullName)
    $tests+=(Get-Item "$testRoot/CampfireApproachTests.cs").FullName
    & "$PSScriptRoot/../../tools/Invoke-NamedCSharp.ps1" -Sources $tests -References $refs -CompilerOptions @('/langversion:9.0','/warnaserror','/define:DECENNIUM_TEST_ONLY,HEADLESS_TESTS') -OutputAssembly "$dst/$testsDll"
    Add-Type -Path "$dst/$testsDll"
}else{
    Add-Type -Path "$base/$testsDll"
}
$items='profiles','integrity','coating','stealth','declaration'
if($Only){$items=$Only.Split(',')}
$results=@()
foreach($name in $items){
    $item='campfire_infiltration_'+$name
    $case=[Decennium.Foundation.Tests.FoundationCases]::Run($item,(Join-Path $dst $item))
    $results+=$case
    "$($case.Passed) $item $($case.Error)"
    $results|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $dst 'cases.json') -Encoding utf8
}
if($results.Count -ne $items.Count -or @($results|Where-Object {!$_.Passed}).Count){throw 'Focused failures'}

