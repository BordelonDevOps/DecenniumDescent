param([Parameter(Mandatory)][string]$Build,[Parameter(Mandatory)][string]$Out,[Parameter(Mandatory)][string]$Initial,[Parameter(Mandatory)][string]$Terminal,[int]$Start=609,[int]$End=622,[int]$Repeats=1,[switch]$Stages,[switch]$Helpers)
$ErrorActionPreference="Stop"
[Diagnostics.Process]::GetCurrentProcess().PriorityClass=[Diagnostics.ProcessPriorityClass]::BelowNormal
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
foreach($part in "Core","Persistence","LabModel"){
    $dll=(Resolve-Path "$Build/Decennium.Foundation.$part.dll").Path
    Add-Type -Path $dll
    $refs+=$dll
}
$source=Get-Content -LiteralPath "$PSScriptRoot/probe.cs.txt" -Raw
if($Stages){$source="#define STAGES"+[Environment]::NewLine+$source}
if($Helpers){$source="#define HELPERS"+[Environment]::NewLine+$source}
Add-Type -ReferencedAssemblies $refs -TypeDefinition $source
$dest=(New-Item -ItemType Directory -Path $Out).FullName
[LagNativeBench]::Run($dest,(Resolve-Path $Terminal).Path,(Resolve-Path $Initial).Path,$Start,$End,$Repeats)
