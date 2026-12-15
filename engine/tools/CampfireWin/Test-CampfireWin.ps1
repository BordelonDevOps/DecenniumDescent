param([string]$CompiledRun='')
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -ne 'Core') { throw 'Requires pwsh.' }
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$run = Join-Path $root ('artifacts/campfire-win/run-' + [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
New-Item -ItemType Directory -Path $run | Out-Null
Write-Output $run
$refs = @(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll' | ForEach-Object FullName)
$options = @('/langversion:9.0','/warnaserror','/optimize+','/define:DECENNIUM_TEST_ONLY,HEADLESS_TESTS')
$groups = [ordered]@{
    Core = 'com.decennium.foundation/Runtime/Core/*.cs'
    Persistence = 'com.decennium.foundation/Runtime/Persistence/*.cs'
    LabModel = 'com.decennium.foundation/Laboratory/Model/*.cs'
    HeadlessTests = 'tools/CampfireWin/CampfireWin.cs'
}
$sources = @($PSCommandPath, (Join-Path $root 'tools/Invoke-NamedCSharp.ps1'))
function Get-SourceHashes {
    foreach ($file in $sources) {
        [ordered]@{path=[IO.Path]::GetRelativePath($root,$file).Replace('\','/');sha256=(Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant()}
    }
}
foreach ($pattern in $groups.Values) { $sources += @(Get-ChildItem -Path (Join-Path $root $pattern) -File | ForEach-Object FullName) }
$hashes = @(Get-SourceHashes)
if ($GenesisRun) { $GenesisRun=(Resolve-Path -LiteralPath $GenesisRun).Path }
if ($CompiledRun) {
    $report = Get-Content -LiteralPath (Join-Path $CompiledRun 'results.json') -Raw | ConvertFrom-Json
    if ($report.status -ne 'PASS') { throw 'Expected passing Test-Foundation build' }
    $inventory = @{}
    foreach ($source in $report.sourceHashes) { $inventory[$source.path.Replace('\','/')]=$source.sha256 }
    foreach ($source in $hashes) {
        if ($source.path.StartsWith('com.decennium.foundation/') -and $source.sha256 -ne $inventory[$source.path]) {
            throw "Existing build does not match $($source.path)"
        }
    }
}
foreach ($name in $groups.Keys) {
    $files = @(Get-ChildItem -Path (Join-Path $root $groups[$name]) -File | ForEach-Object FullName)
    $assembly = Join-Path $run ("Decennium.Foundation.$name.dll")
    if ($CompiledRun -and $name -ne 'HeadlessTests') {
        Copy-Item -LiteralPath (Join-Path $CompiledRun ("Decennium.Foundation.$name.dll")) -Destination $assembly
    } else {
        & (Join-Path $root 'tools/Invoke-NamedCSharp.ps1') -Sources $files -References $refs -CompilerOptions $options -OutputAssembly $assembly
    }
    Add-Type -Path $assembly
    $refs += $assembly
}
if (($hashes | ConvertTo-Json -Compress) -cne (Get-SourceHashes | ConvertTo-Json -Compress)) {
    throw 'Source changed during compilation. Repeat against a stable tree.'
}
[ordered]@{
    compiledUtc=[DateTime]::UtcNow.ToString('o')
    runtime=[System.Runtime.InteropServices.RuntimeInformation]::FrameworkDescription
    powershell=$PSVersionTable.PSVersion.ToString()
    options=$options
    reusedPackageAssemblies=[IO.Path]::GetFileName($CompiledRun)
    sourceHashes=$hashes
    assemblies=@(Get-ChildItem $run -Filter '*.dll' | ForEach-Object { @{name=$_.Name;sha256=(Get-FileHash $_.FullName).Hash.ToLowerInvariant()} })
} | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $run 'compilation.json') -Encoding utf8NoBOM
try { [CampfireWin]::Run($run) }
catch {
    $_.Exception.ToString() | Set-Content (Join-Path $run 'failure.log') -Encoding utf8NoBOM
    throw
}
