param([Parameter(Mandatory)][string]$CompiledRun,[Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass=[Diagnostics.ProcessPriorityClass]::Normal
$started=[datetime]::UtcNow
$root=(Resolve-Path -LiteralPath $OutDir).Path
if((Get-ChildItem $root -Filter '*.ddsave').Count){throw 'A seed requires an empty destination'}
$mounts=[ordered]@{}
foreach ($name in 'TMP','TEMP','APPDATA','LOCALAPPDATA','USERPROFILE','HOME','XDG_CACHE_HOME','DOTNET_CLI_HOME','PSModuleAnalysisCachePath'){
    $mounts[$name]=[Environment]::GetEnvironmentVariable($name)
}
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
$dlls=[ordered]@{}
foreach($part in 'Core','Persistence','LabModel'){
    $dll=Join-Path (Resolve-Path -LiteralPath $CompiledRun) "Decennium.Foundation.$part.dll"
    Add-Type -Path $dll
    $refs+=$dll
    $dlls[$part]=(Get-FileHash $dll).Hash
}
$path=Join-Path $PSScriptRoot 'decline.cs.txt'
$plan=Join-Path $PSScriptRoot 'cold-stage.tsv'
$genpath=Join-Path $PSScriptRoot 'fullBirth.cs.txt'
$code=(Get-Content $path -Raw)+[Environment]::NewLine+(Get-Content $genpath -Raw)
if(($code | Select-String -Pattern 'saved:|\.Decode\(|fullReplay|twin|ReadAllBytes|ReadAllText') -or [regex]::Matches($code,'new CampfireSourceSession\(').Count -ne 1){ throw 'Cold driver contains a restore or second session.' }
Add-Type -TypeDefinition $code -ReferencedAssemblies $refs -CompilerOptions '/langversion:9.0'

$game=[TacticalProof]::Fresh(1,$true)
$origin=Join-Path $PSScriptRoot '../runD/z1-1/seed1.terminal.ddsave'
$s=([Decennium.Foundation.SnapshotCodec]::new()).Decode([IO.File]::ReadAllBytes((Resolve-Path $origin)))
if($s.Revision -ne 1048 -or $s.Receipts.Length -ne 1048){throw 'Unexpected pilot D save'}
$rows=@([string]::Join([char]9,[string[]]@('Revision','Principal','Id','Fingerprint')))
foreach($i in 125..546){
 $rec=$s.Receipts[$i-1]
 $rows+=([string]::Join([char]9,[string[]]@($i,$rec.Principal,$rec.Id,$rec.Fingerprint)))
}
$inputPath=Join-Path $PSScriptRoot 'decline-input.tsv'
[IO.File]::WriteAllLines($inputPath,$rows,[Text.UTF8Encoding]::new($false))
[TacticalProof]::Run($game,$plan,$root,1,$true,$null,$false,$true)
$after=$game.Capture()
if($after.Revision -ne 550){throw 'Unexpected end'}
foreach($i in 1..550){
 $x=$s.Receipts[$i-1]
 $y=$after.Receipts[$i-1]
 if($x.Revision -ne $y.Revision -or $x.Fingerprint -cne $y.Fingerprint -or $x.Id -cne $y.Id -or $x.Principal -cne $y.Principal){throw "Mismatch $i"}
}
[ordered]@{seed=1;fresh=$true;opening=124;inputThrough=546;automaticRevisions=@(547,548,549,550);allReceiptsMatchedThrough=550;decision=(Get-Content "$root/decision.txt");dlls=$dlls;originalSaveSHA256=(Get-FileHash $origin).Hash;inputSHA256=(Get-FileHash $inputPath).Hash;finalSHA256=(Get-FileHash "$root/after.ddsave").Hash}|ConvertTo-Json | Set-Content "$root/result.json"
Get-Content "$root/result.json"
