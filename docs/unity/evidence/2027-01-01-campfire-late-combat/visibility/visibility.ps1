param([string]$Build,[string]$Trials,[string]$Output)
$ErrorActionPreference="Stop"
$p=[Diagnostics.Process]::GetCurrentProcess()
$p.PriorityClass=[Diagnostics.ProcessPriorityClass]::BelowNormal
$p.ProcessorAffinity=1
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
foreach($part in "Core","Persistence","LabModel"){
    $dll=(Resolve-Path "$Build/Decennium.Foundation.$part.dll").Path
    Add-Type -Path $dll
    $refs+=$dll
}
Add-Type -ReferencedAssemblies $refs -TypeDefinition (Get-Content -Raw "$PSScriptRoot/disclosure.cs.txt")
[Decennium.Foundation.Laboratory.DirectCheck]::Check((Resolve-Path $Trials).Path,$Output)
