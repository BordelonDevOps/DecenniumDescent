param([Parameter(Mandatory)][string]$Build,[Parameter(Mandatory)][string]$Out,[Parameter(Mandatory)][string]$Initial,[Parameter(Mandatory)][string]$Terminal)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
foreach($part in 'Core','Persistence','LabModel'){
    $dll=(Resolve-Path "$Build/Decennium.Foundation.$part.dll").Path
    Add-Type -Path $dll
    $refs+=$dll
}
Add-Type -ReferencedAssemblies $refs -TypeDefinition (Get-Content "$PSScriptRoot/window.cs.txt" -Raw)
$dest=(New-Item -ItemType Directory -Path $Out).FullName
[LateWindow]::Run($dest,(Resolve-Path $Terminal).Path,(Resolve-Path $Initial).Path)
