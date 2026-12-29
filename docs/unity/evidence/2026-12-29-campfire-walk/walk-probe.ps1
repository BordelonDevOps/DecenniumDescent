#requires -Version 7
param([Parameter(Mandatory)][ValidateSet('A','B')][string]$Lane,[string]$Set='Walk01',[int]$Offset=6,[int]$Take=1)
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot "../ward/_u/$Lane"
$project=Join-Path $root 'P'
$folder=Join-Path $PSScriptRoot "FreshCombat/$Set"
$package=Join-Path $root 'com.decennium.foundation'
$runner=Join-Path $package 'Laboratory/Unity/ColdPlayTrial.cs'
$template=Get-Content -LiteralPath "$root/project.template" -Raw
$editor='C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe'
$plan=Join-Path $PSScriptRoot 'cold-stage.tsv'
$seeds=9,1,14,19,816,2,3,4
if($template -notmatch 'companyName: DefaultCompany' -or $template -notmatch 'productName: UnityLaboratory'){throw 'Unexpected template'}
if(!(Test-Path "$project/Assets/DecenniumTestOnly/CampfireAmbush3D.unity") -or !(Test-Path "$project/Library/Artifacts")){throw 'Missing project'}
foreach($probe in 'Laboratory/Unity/SimplePlayLocal.cs','Editor/Builder/SimpleBuildLocal.cs'){
    if(Test-Path "$package/$probe"){throw 'Old probe present in isolated copy'}
}
Copy-Item -LiteralPath "$PSScriptRoot/WalkProbe.cs.txt" -Destination $runner
$metadata=[ordered]@{}
foreach($file in @($runner,$plan,"$PSScriptRoot/ColdGenesis.cs.txt","$PSScriptRoot/cold-driver.cs.txt",$PSCommandPath)){
    $metadata[(Split-Path $file -Leaf)]=(Get-FileHash -LiteralPath $file).Hash
}
function Invoke-UnityTrial {
    param([int]$Seed,[string]$Arm)
    $key="$Arm-$Seed"
    $product="DDW"+$Arm+"s"+$Seed+"x"+[guid]::NewGuid().ToString('N').Substring(0,10)
    $contents=$template.Replace('companyName: DefaultCompany','companyName: DDTrial').Replace('productName: UnityLaboratory',"productName: $product")
    [IO.File]::WriteAllText("$project/ProjectSettings/ProjectSettings.asset",$contents,[Text.UTF8Encoding]::new($false))
    $out=(New-Item -ItemType Directory -Path "$folder/$key").FullName
    if([IO.Directory]::GetFileSystemEntries($out).Length){throw 'A trial must start empty'}
    $temp=(New-Item -ItemType Directory -Path "$root/Temp-$product").FullName
    $argsList='-batchmode -noaudio -force-d3d11 -projectPath "'+$project+'" -executeMethod ColdPlayTrial.Run -trialProduct '+$product+' -trialArm '+$Arm+' -trialSeed '+$Seed+' -trialOutput "'+$out+'" -trialInput "'+$plan+'" -logFile "'+$out+'/editor.log"'
    $start=[datetime]::UtcNow
    $proc=Start-Process -FilePath $editor -ArgumentList $argsList -WindowStyle Hidden -PassThru -Environment @{TEMP=$temp;TMP=$temp}
    $job=[ordered]@{arm=$Arm;seed=$Seed;lane=$Lane;pid=$proc.Id;startedUtc=$start.ToString('o');editor=$editor;command=$argsList;product=$product;temp=$temp;project=$project;sha256=$metadata}
    $job|ConvertTo-Json -Depth 4|Set-Content "$out/launch.json" -Encoding utf8
    Write-Output "$key pid=$($proc.Id) started $($job.startedUtc)"
    if(!$proc.WaitForExit(1200000)){throw "Trial timed out, still running as $($proc.Id)"}
    if($proc.ExitCode -ne 0){
        if(Test-Path "$out/play.txt"){Get-Content "$out/play.txt" -Tail 8}
        Select-String -Path "$out/editor.log" -Pattern 'error CS|Exception:|Aborting batchmode|failed to open|Error building'|Select-Object -Last 8|ForEach-Object Line
        throw "Editor returned $($proc.ExitCode) for $key"
    }
    $genesis=Get-Content "$out/genesis.json" -Raw|ConvertFrom-Json
    $end=Get-Content "$out/finished.json" -Raw|ConvertFrom-Json
    if($genesis.processId -ne $proc.Id -or $genesis.product -ne $product -or !$genesis.fresh -or !$genesis.emptyCache -or !$genesis.emptySave -or !$genesis.preferencesDisabled -or $genesis.seed -ne $Seed -or $genesis.arm -ne $Arm -or $genesis.revision -or $genesis.receipts -or $end.pid -ne $proc.Id -or !$end.finished -or !$end.oneSession){throw "Trial evidence incomplete $key"}
    $dlls=[ordered]@{}
    foreach($file in Get-ChildItem -LiteralPath "$project/Library/ScriptAssemblies" -Filter 'Decennium.Foundation*.dll'){$dlls[$file.Name]=(Get-FileHash -LiteralPath $file.FullName).Hash}
    $dlls|ConvertTo-Json|Set-Content "$out/assemblies.json" -Encoding utf8
    $hashes=[ordered]@{}
    foreach($file in Get-ChildItem -LiteralPath $out -File){$hashes[$file.Name]=(Get-FileHash -LiteralPath $file.FullName).Hash}
    foreach($required in 'genesis.json','finished.json','play.txt','genesis.jpg','before.jpg','walk-departure.jpg','walk-crossing.jpg','walk-north.jpg','flank.jpg','stopped.jpg','seed3.genesis.ddsave','seed3.before.ddsave','seed3.flank.ddsave','walk.tsv','foot.tsv'){
        if(!$hashes.Contains($required)){throw "Missing $required in $key"}
    }
    [ordered]@{pid=$proc.Id;seed=$Seed;arm=$Arm;sealedUtc=[datetime]::UtcNow.ToString('o');sha256=$hashes}|ConvertTo-Json -Depth 6|Set-Content (Join-Path $out 'sealed.json')
    Write-Output "$key $($end.outcome) r$($end.revision) in $([int]([datetime]::UtcNow-$start).TotalSeconds) seconds"
}
for($i=$Offset;$i -lt [Math]::Min($seeds.Length,$Offset+$Take);$i++){
    if(Test-Path -LiteralPath "$folder/hold.flag"){throw 'Hold requested at clean trial boundary.'}
    $arm=if(($i%2 -eq 0) -eq ($Lane -eq 'A')){'k2'}else{'d1'}
    if($seeds[$i] -ne 3){continue}; $arm='d1'
    Invoke-UnityTrial -Seed $seeds[$i] -Arm $arm
}
