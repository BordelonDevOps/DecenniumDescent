param([Parameter(Mandatory)][string]$ParentRun,[Parameter(Mandatory)][string]$Snapshot,[Parameter(Mandatory)][string]$Out,[string]$SourceRoot=".")
[Diagnostics.Process]::GetCurrentProcess().ProcessorAffinity=[IntPtr]8
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass=[Diagnostics.ProcessPriorityClass]::BelowNormal
$base=(Resolve-Path $ParentRun).Path
$dst=(New-Item -ItemType Directory -Path $Out).FullName
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
foreach($part in "Core","LabModel"){
    $lib="Decennium.Foundation.$part.dll"
    Copy-Item -LiteralPath "$base/$lib" -Destination "$dst/$lib"
    if($part -eq "Core"){$refs+="$dst/$lib"}
}
$manifest=Get-Content -LiteralPath "$Snapshot/source.json" -Raw|ConvertFrom-Json -AsHashtable
$original=Get-Content -LiteralPath "$base/results.json" -Raw|ConvertFrom-Json
foreach($entry in $original.sourceHashes){
    if($entry.path -match 'Runtime[/\\]Persistence' -and (Get-FileHash -LiteralPath (Join-Path $SourceRoot $entry.path)).Hash -ne $entry.sha256 -and !$manifest.Contains($entry.path.Replace('\','/'))){throw "Unexpected divergence $($entry.path)"}
}
$options=@('/langversion:9.0','/warnaserror','/define:DECENNIUM_TEST_ONLY,HEADLESS_TESTS')
$inventory=@{original=@{};candidate=@{};manifest=(Get-FileHash -LiteralPath "$Snapshot/source.json").Hash}
$files=@(Get-ChildItem "$SourceRoot/com.decennium.foundation/Runtime/Persistence/*.cs" -File|ForEach-Object{
    $rel="com.decennium.foundation/Runtime/Persistence/$($_.Name)"
    $file=$_.FullName
    $inventory.original[$_.Name]=($original.sourceHashes|Where-Object {$_.path.Replace('\','/') -eq $rel}).sha256
    if($manifest.Contains($rel)){
        $file=(Resolve-Path "$Snapshot/$($_.Name)").Path
        if((Get-FileHash -LiteralPath $file).Hash -ne $manifest[$rel]){throw "Incorrect overlay $file"}
    }
    $inventory.candidate[$_.Name]=(Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant()
    $file
})
$inventory|ConvertTo-Json | Set-Content -LiteralPath "$dst/sources.json"
& tools/Invoke-NamedCSharp.ps1 -Sources $files -References $refs -CompilerOptions $options -OutputAssembly "$dst/Decennium.Foundation.Persistence.dll"

