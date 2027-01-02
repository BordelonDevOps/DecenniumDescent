param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Run)
$ErrorActionPreference='Stop'
$editor=Join-Path $env:ProgramFiles 'Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe'
$project=(Resolve-Path "$PSScriptRoot/../strideWin/P").Path
$test="Assets/DecenniumCampfireTests/CampfireSourceHostTests.cs"
$source=(Resolve-Path "$PSScriptRoot/../../UnityLaboratory/$test").Path
$output=(New-Item -ItemType Directory -Path "$PSScriptRoot/$Run-EditMode").FullName
$filter="Decennium.Foundation.Laboratory.Tests.CampfireSourceHostTests"
& python -B "$PSScriptRoot/freeze.py" $Run --edit
if($LASTEXITCODE -ne 0){throw 'Edit Mode source freeze failed'}
if(Test-Path -LiteralPath "$project/Temp/UnityLockfile"){throw 'Unity project already open'}
if((Get-FileHash $source).Hash -ne (Get-FileHash "$project/$test").Hash){throw 'Host test staging mismatch'}
$start=[datetime]::UtcNow
$argsLine='-batchmode -noaudio -job-worker-count 2 -force-d3d11 -projectPath "'+$project+'" -buildTarget Win64 -runTests -testPlatform EditMode -testFilter "'+$filter+'" -testResults "'+$output+'/results.xml" -logFile "'+$output+'/editor.log"'
$p=Start-Process -FilePath $editor -ArgumentList $argsLine -WindowStyle Hidden -PassThru
Write-Host "Edit Mode process $($p.Id) at $($start.ToString('o'))"
while(!$p.WaitForExit(10000)){Write-Host "Running Edit Mode $([int]([datetime]::UtcNow-$start).TotalSeconds)s"}
if(!(Test-Path -LiteralPath "$output/results.xml")){throw "Unity exited $($p.ExitCode), no Edit Mode report. See $output/editor.log"}
[xml]$report=Get-Content -LiteralPath "$output/results.xml" -Raw
$cases=@($report.SelectNodes('//test-case') | ForEach-Object {[ordered]@{name=$_.fullname;result=$_.result;duration=$_.duration}})
$pass=($p.ExitCode -eq 0 -and $cases.Count -ge 3 -and @($cases|Where-Object {$_.result -ne 'Passed' -or !$_.name.StartsWith("$filter.")}).Count -eq 0 -and $report.'test-run'.result -eq 'Passed')
[ordered]@{status=$(if($pass){'PASS'}else{'FAIL'});platform='EditMode';unity='6000.3.28f1';filter=$filter;exit=$p.ExitCode;started=$start.ToString('o');durationSeconds=[int]([datetime]::UtcNow-$start).TotalSeconds;testFile="engine/UnityLaboratory/$test";testSha256=(Get-FileHash -LiteralPath $source).Hash;sourceSha256=(Get-FileHash -LiteralPath "$PSScriptRoot/$Run-Source/source.json").Hash;reportSha256=(Get-FileHash -LiteralPath "$output/results.xml").Hash;cases=$cases} | ConvertTo-Json -Depth 5 | Set-Content "$output/editmode.json"
if(!$pass){throw "Edit Mode checks failed, inspect $output/results.xml"}
Write-Output "PASS Edit Mode $($cases.Count) $filter"

