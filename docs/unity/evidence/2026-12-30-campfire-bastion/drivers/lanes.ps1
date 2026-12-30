#requires -Version 7
param([Parameter(Mandatory)][ValidateSet('A','B')][string]$Lane,[string]$Set='Unity',[int]$Offset=0,[int]$Take=8,[switch]$IncludeHold,[switch]$HoldOnly,[string]$HoldSet='Hold',[switch]$IncludeStall,[switch]$StallOnly,[string]$StallSet='Stall')
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot "_u/$Lane"
$project=Join-Path $root 'P'
$folder=Join-Path $PSScriptRoot "FreshCombat/$Set"
$package=Join-Path $root 'com.decennium.foundation'
$runner=Join-Path $package 'Laboratory/Unity/ColdPlayTrial.cs'
$template=Get-Content -LiteralPath "$root/project.template" -Raw
$editor='C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe'
$plan=Join-Path $PSScriptRoot 'cold-stage.tsv'
$seeds=1,3,14,19,2,9,4,816
if($template -notmatch 'companyName: DefaultCompany' -or $template -notmatch 'productName: UnityLaboratory'){throw 'Unexpected template'}
if(!(Test-Path "$project/Assets/DecenniumTestOnly/CampfireAmbush3D.unity") -or !(Test-Path "$project/Library/Artifacts")){throw 'Missing project'}
foreach($probe in 'Laboratory/Unity/SimplePlayLocal.cs','Editor/Builder/SimpleBuildLocal.cs'){
    if(Test-Path "$package/$probe"){throw 'Old probe present in isolated copy'}
}
Copy-Item -LiteralPath "$PSScriptRoot/BastionTrial.cs.txt" -Destination $runner
$metadata=[ordered]@{}
if(!(Test-Path "$PSScriptRoot/verified.json")){throw 'Missing sync manifest'}
$metadata['verified.json']=(Get-FileHash -LiteralPath "$PSScriptRoot/verified.json").Hash
foreach($file in @($runner,$plan,"$PSScriptRoot/stall-input.tsv","$PSScriptRoot/fullBirth.cs.txt","$PSScriptRoot/full.cs.txt",$PSCommandPath)){
    $metadata[(Split-Path $file -Leaf)]=(Get-FileHash -LiteralPath $file).Hash
}
function Invoke-UnityTrial {
    param([int]$Seed,[string]$Arm,[switch]$HoldOpening,[switch]$StallPrefix)
    if($StallPrefix){$folder=Join-Path $PSScriptRoot "FreshCombat/$StallSet"}
    if($HoldOpening){$folder=Join-Path $PSScriptRoot "FreshCombat/$HoldSet"}
    if(Test-Path "$PSScriptRoot/FreshCombat/pause.flag"){throw "Stop requested at run boundary"}
    $key="$Arm-$Seed"
    $product="DDW"+$Arm+"s"+$Seed+"x"+[guid]::NewGuid().ToString('N').Substring(0,10)
    $contents=$template.Replace('companyName: DefaultCompany','companyName: DDTrial').Replace('productName: UnityLaboratory',"productName: $product")
    [IO.File]::WriteAllText("$project/ProjectSettings/ProjectSettings.asset",$contents,[Text.UTF8Encoding]::new($false))
    $out=(New-Item -ItemType Directory -Path "$folder/$key").FullName
    if([IO.Directory]::GetFileSystemEntries($out).Length){throw 'A trial must start empty'}
    $temp=(New-Item -ItemType Directory -Path "$root/Temp-$product").FullName
    $argsList='-batchmode -noaudio -force-d3d11 -projectPath "'+$project+'" -executeMethod ColdPlayTrial.Run -trialProduct '+$product+' -trialArm '+$Arm+' -trialSeed '+$Seed+' -trialOutput "'+$out+'" -trialInput "'+$plan+'" -logFile "'+$out+'/editor.log"'
    if($StallPrefix){$argsList+=" -stallPrefix"}
    if($HoldOpening){$argsList+=" -holdOpening"}
    $start=[datetime]::UtcNow
    $proc=Start-Process -FilePath $editor -ArgumentList $argsList -WindowStyle Hidden -PassThru -Environment @{TEMP=$temp;TMP=$temp}
    $job=[ordered]@{arm=$Arm;seed=$Seed;lane=$Lane;hold=$HoldOpening.IsPresent;stall=$StallPrefix.IsPresent;pid=$proc.Id;startedUtc=$start.ToString('o');editor=$editor;command=$argsList;product=$product;temp=$temp;project=$project;sha256=$metadata}
    $job|ConvertTo-Json -Depth 4|Set-Content "$out/launch.json" -Encoding utf8
    Write-Output "$key pid=$($proc.Id) started $($job.startedUtc)"
    $handled=@{}
    $prevCPU=0
    while(!$proc.WaitForExit(5000)){
        $elapsed=([datetime]::UtcNow-$start).TotalSeconds
        if($elapsed -gt 1800){throw "Trial timed out, still running as $($proc.Id)"}
        if(Test-Path "$out/genesis.json"){
            # Only our own batch Editor, while starting the scene. In a congested build
            # BelowNormal workers may otherwise stall with no frames after genesis.
            if($elapsed -gt 55 -and !(Test-Path "$out/thief.tsv")){
                $proc.Refresh()
                $cpu=$proc.TotalProcessorTime.TotalSeconds
                if($prevCPU -gt 0 -and $cpu-$prevCPU -lt 0.3){
                    foreach($thread in $proc.Threads){
                        if($thread.PriorityLevel -eq 'BelowNormal' -and ($thread.ThreadState -eq 'Ready' -or $thread.TotalProcessorTime.TotalSeconds -gt 1)){
                            try{$thread.PriorityLevel='Normal'; Write-Output "Bootstrap worker $($thread.Id) on $($proc.Id) at Normal"}catch{if(!$proc.HasExited){Write-Warning $_.Exception.Message}}
                        }
                    }
                }
                $prevCPU=$cpu
            }
            continue
        }
        if($elapsed -gt 150){continue}
        foreach($child in Get-CimInstance Win32_Process -Filter "ParentProcessId=$($proc.Id) AND (Name='Unity.ILPP.Runner.exe' OR Name='dotnet.exe')"){
            if($handled.ContainsKey($child.ProcessId)){continue}
            if($child.Name -eq 'Unity.ILPP.Runner.exe' -or ($child.Name -eq 'dotnet.exe' -and $child.CommandLine.Contains('VBCSCompiler.dll'))){
                $own=Get-Process -Id $child.ProcessId -ErrorAction SilentlyContinue
                if($own -and $own.PriorityClass -eq 'BelowNormal'){
                    try{$own.PriorityClass='Normal'}catch{if(!$own.HasExited){Write-Warning $_.Exception.Message}}
                }
                if($own){$handled[$child.ProcessId]='checked'}
            }
        }
    }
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
    foreach($required in 'genesis.json','finished.json','thief.tsv','control.tsv','defense.tsv','play.txt','genesis.jpg','before.jpg','opening.jpg','terminal.jpg',"seed$Seed.genesis.ddsave","seed$Seed.opening.ddsave","seed$Seed.terminal.ddsave","seed$Seed.tsv"){
        if(!$hashes.Contains($required)){throw "Missing $required in $key"}
    }
    [ordered]@{pid=$proc.Id;seed=$Seed;arm=$Arm;sealedUtc=[datetime]::UtcNow.ToString('o');sha256=$hashes}|ConvertTo-Json -Depth 6|Set-Content (Join-Path $out 'sealed.json')
    Write-Output "$key $($end.outcome) r$($end.revision) in $([int]([datetime]::UtcNow-$start).TotalSeconds) seconds"
}
if($StallOnly){Invoke-UnityTrial -Seed 14 -Arm c2 -StallPrefix;return}
if($HoldOnly -or ($IncludeHold -and $Lane -eq 'A')){
    Invoke-UnityTrial -Seed 14 -Arm 'c2' -HoldOpening
}
if($HoldOnly){return}
for($i=$Offset;$i -lt [Math]::Min($seeds.Length,$Offset+$Take);$i++){
    if(Test-Path -LiteralPath "$folder/hold.flag"){throw 'Hold requested at clean trial boundary.'}
    if(($i%2 -eq 0) -ne ($Lane -eq 'B')){continue}
    Invoke-UnityTrial -Seed $seeds[$i] -Arm 'c2'
    if($IncludeStall -and $Lane -eq 'B' -and $i -eq 0){Invoke-UnityTrial -Seed 14 -Arm c2 -StallPrefix}
}
