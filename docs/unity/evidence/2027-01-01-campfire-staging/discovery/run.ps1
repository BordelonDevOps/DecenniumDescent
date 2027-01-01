param([Parameter(Mandatory)][string]$Build,[Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass=[Diagnostics.ProcessPriorityClass]::BelowNormal
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
foreach ($part in 'Core','Persistence','LabModel'){
    $dll=(Resolve-Path "$Build/Decennium.Foundation.$part.dll").Path
    Add-Type -Path $dll
    $refs+=$dll
}
Add-Type -ReferencedAssemblies $refs -TypeDefinition (Get-Content -LiteralPath "$PSScriptRoot/probe.cs.txt" -Raw)
$stage=(Resolve-Path "../docs/unity/evidence/2027-01-01-campfire-responsiveness/combat/cold-stage.tsv").Path
$root=(New-Item -ItemType Directory -Path $OutDir).FullName
[GuardPerf]::Run($root,$stage)
