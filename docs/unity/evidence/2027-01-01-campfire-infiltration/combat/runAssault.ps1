param([string]$Name,[string]$Source='baselineSource')
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$project=Join-Path $root 'P'
if(Test-Path "$project/Temp/UnityLockfile"){throw 'active'}
$editor='C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe'
$out=(New-Item -ItemType Directory -Path "$root/$Name").FullName
$plan=(Resolve-Path "$root/cold-stage.tsv").Path
$pkg='com.decennium.foundation'
$src=(Resolve-Path "$root/$Source/$pkg").Path
robocopy $src "$root/$pkg" /E /COPY:DAT /R:1 /W:1 /NFL /NDL /NJH /NJS /NP /LOG:"$out/stage.log"
if($LASTEXITCODE -gt 7){throw 'package copy'}
$guid=[guid]::NewGuid().ToString('N')
$product='RelayHUD'+$guid.Substring(0,8)
$template=(Get-Content -Raw "$root/project.template").Replace('companyName: DefaultCompany','companyName: DDTrial').Replace('productName: UnityLaboratory','productName: '+$product).Replace('520bb0b6d921f3444b2124d6c92b65fa',$guid)
[IO.File]::WriteAllText("$project/ProjectSettings/ProjectSettings.asset",$template)
Copy-Item -LiteralPath "$root/AssaultProbe.cs.txt" -Destination "$root/$pkg/Laboratory/Unity/RelayProbe.cs"
Copy-Item -LiteralPath "$root/AssaultProbe.cs.txt" -Destination $out
$temp=(New-Item -ItemType Directory -Path "$out/temporary").FullName
$proc=Start-Process -FilePath $editor -ArgumentList ('-batchmode -noaudio -force-d3d11 -job-worker-count 2 -projectPath "'+$project+'" -executeMethod RelayProbe.Run -campfireTiming -campfireSeed 1 -trialProduct '+$product+' -trialOutput "'+$out+'" -trialInput "'+$plan+'" -logFile "'+$out+'/editor.log"') -WindowStyle Hidden -PassThru -Environment @{TEMP=$temp;TMP=$temp}
Write-Output "$Name PID $($proc.Id)"
