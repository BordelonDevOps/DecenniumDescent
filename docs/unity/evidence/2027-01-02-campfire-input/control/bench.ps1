param([Parameter(Mandatory)][string]$Build, [Parameter(Mandatory)][string]$Replay, [int]$Passes=3)
$ErrorActionPreference = 'Stop'
$refs = @(Get-ChildItem "$PSHOME/ref/*.dll" | ForEach-Object FullName)
$hashes = [ordered]@{}
foreach ($part in 'Core','Persistence','LabModel') {
    $dll = (Resolve-Path "$Build/Decennium.Foundation.$part.dll").Path
    Add-Type -Path $dll
    $refs += $dll
    $hashes[$part] = (Get-FileHash -LiteralPath $dll).Hash
}
Add-Type -ReferencedAssemblies $refs -TypeDefinition (Get-Content "$PSScriptRoot/probe.cs.txt" -Raw)
$res = [OptionControl]::Run((Resolve-Path $Replay).Path,$Passes) | ConvertFrom-Json
$res | Add-Member -NotePropertyName assemblies -NotePropertyValue $hashes
$res | Add-Member -NotePropertyName runtime -NotePropertyValue ([System.Runtime.InteropServices.RuntimeInformation]::FrameworkDescription)
$res | ConvertTo-Json -Depth 8 -Compress
