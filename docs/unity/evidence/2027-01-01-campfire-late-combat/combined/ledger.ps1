param([Parameter(Mandatory)][string]$Build,[Parameter(Mandatory)][string]$Out,[Parameter(Mandatory)][string]$Fixture)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass=[Diagnostics.ProcessPriorityClass]::BelowNormal
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
$hashes=[ordered]@{}
foreach($part in "Core","Persistence","LabModel"){
    $dll=(Resolve-Path "$Build/Decennium.Foundation.$part.dll").Path
    Add-Type -Path $dll
    $refs+=$dll
    $hashes[$part]=(Get-FileHash -LiteralPath $dll).Hash
}
Add-Type -ReferencedAssemblies $refs -TypeDefinition (Get-Content -LiteralPath "$PSScriptRoot/ledger.cs.txt" -Raw)
$dest=(New-Item -ItemType Directory -Path $Out).FullName
$hashes | ConvertTo-Json|Set-Content -LiteralPath "$dest/assemblies.json"
[LedgerCheck]::Run($dest,(Resolve-Path $Fixture).Path)
