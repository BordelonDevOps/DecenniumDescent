# Run in a fresh PowerShell 7 process with either the earlier or candidate DLLs.
param(
    [Parameter(Mandatory)][string]$CompiledRun,
    [Parameter(Mandatory)][ValidateSet('Baseline','FullReplay','Candidate')][string]$Mode
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$build = (Resolve-Path -LiteralPath $CompiledRun).Path
$output = Join-Path $root ('artifacts/campfire-perf/run-' + [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
New-Item -ItemType Directory -Path $output | Out-Null
Write-Output $output
$archive = Join-Path $root '../docs/unity/evidence/2026-12-14-campfire-finish/CAMPFIRE_FINISH_AUDIT.zip'
function Get-Digest([string]$path) { (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant() }
$hash = Get-Digest $archive
if ($hash -ne '74995853be3596dd44b0a50a427e916f84261314bb72b0a8253659a180d92478') { throw 'Unexpected source archive' }
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    foreach ($name in @('r249','r250','source133-r249') + (554..564 | ForEach-Object { 'r'+$_ })) {
        $entry = $zip.GetEntry("run-20261214T232712084Z/$name.ddsave")
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,(Join-Path $output "$name.ddsave"))
    }
} finally { $zip.Dispose() }
$refs = @(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll' | ForEach-Object FullName)
$assemblies = foreach ($kind in 'Core','Persistence','LabModel') {
    $file = Join-Path $build "Decennium.Foundation.$kind.dll"
    $refs += $file
    Add-Type -Path $file
    [ordered]@{name=$kind;sha256=Get-Digest $file}
}
$source = Join-Path $PSScriptRoot 'CampfireTiming.cs'
$assembly = Join-Path $output 'CampfireTiming.dll'
$compiler = Join-Path $root 'tools/Invoke-NamedCSharp.ps1'
$define = '/define:' + $Mode.ToUpperInvariant()
& $compiler -Sources @($source) -References $refs -CompilerOptions @('/langversion:9.0','/warnaserror','/optimize+',$define) -OutputAssembly $assembly
Add-Type -Path $assembly
[ordered]@{
    utc=[DateTime]::UtcNow.ToString('o')
    runtime=[Environment]::Version.ToString()
    archive=$hash
    build=[IO.Path]::GetFileName($build)
    assemblies=$assemblies
    scriptSha256=Get-Digest $PSCommandPath
    sourceSha256=Get-Digest $source
    compilerSha256=Get-Digest $compiler
    runnerSha256=Get-Digest $assembly
    mode=$Mode
} | ConvertTo-Json -Depth 6 | Set-Content -Encoding utf8NoBOM (Join-Path $output 'inputs.json')
[CampfireTiming]::Run($output)
$result = Get-Content -Raw -LiteralPath (Join-Path $output 'timing.json') | ConvertFrom-Json
Write-Output ($result.status + ' ' + $result.mode + ' host command ms p50 ' + $result.summary.hostCommand.p50ms + ' max ' + $result.summary.hostCommand.maximumMs)
