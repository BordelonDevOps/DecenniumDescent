param([ValidatePattern('^m[0-9]+$')][string]$Candidate='m5',[ValidatePattern('^[a-z0-9]+$')][string]$Suffix='paired')
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
function Read-TrialHost {
    $os=Get-CimInstance -ClassName Win32_OperatingSystem
    $cpu=Get-CimInstance -ClassName Win32_Processor | Select-Object -First 1
    $power=(& powercfg.exe /getactivescheme|Out-String).Trim()
    $stats=Get-CimInstance -ClassName Win32_PerfFormattedData_Counters_ProcessorInformation -Filter "Name='_Total'" -ErrorAction SilentlyContinue
    [ordered]@{Utc=[DateTime]::UtcNow.ToString('o');Power=$power;Cpu=$cpu.Name;Logical=$cpu.NumberOfLogicalProcessors;Load=$cpu.LoadPercentage;ReportedMhz=$cpu.CurrentClockSpeed;MaxMhz=$cpu.MaxClockSpeed;PercentPerf=$stats.PercentProcessorPerformance;PercentCpu=$stats.PercentProcessorTime;PercentLimit=$stats.PercentPerformanceLimit;FreeMiB=[Math]::Round($os.FreePhysicalMemory/1024,2);FreeDiskMiB=[Math]::Round((Get-PSDrive -Name C).Free/1MB,2)}
}
function Read-TrialConsumption {
    $result=@{}
    foreach($p in Get-Process -ErrorAction SilentlyContinue){
        if($null -eq $p.CPU){continue}
        $category=switch -Regex ($p.Name){
            '^Unity' {'EditorHelpers'; break}
            '^MsMpEng$' {'Defender'; break}
            '^chrome$|^msedge$|^firefox$' {'Browsers'; break}
            '^chatgpt$|^codex$|^codex-app$' {'DesktopAgent'; break}
            '^pwsh$|^dotnet$' {'ShellAndDotnet'; break}
            default {'Other'}
        }
        $result[$p.Id]=@{Seconds=$p.CPU;Group=$category}
    }
    return $result
}
function Measure-TrialBackground($A,$B){
    $groups=@{}
    foreach($id in $A.Keys){
        if($B.ContainsKey($id)){
            $delta=$B[$id].Seconds-$A[$id].Seconds
            if($delta -gt 0){
                $group=$A[$id].Group
                $groups[$group]=[Math]::Round($groups[$group]+$delta,5)
            }
        }
    }
    return $groups
}
$file="ABBA-$Candidate-$Suffix.json"
if(Test-Path -LiteralPath $file){throw 'Existing ABBA observations'}
$out=@()
$index=0
foreach($side in @('l3',$Candidate,$Candidate,'l3')){
    $index++
    if(Get-Process -Name Unity -ErrorAction SilentlyContinue){throw 'Existing Editor; wait until clear'}
    $name="$side$Suffix$index"
    if(Test-Path -LiteralPath $name){throw 'Existing run'}
    Write-Output "Preparing $name"
    python stage13.py $side
    if($LASTEXITCODE -ne 0){throw 'Unverified package'}
    Start-Sleep -Milliseconds 1500
    $h=Read-TrialHost
    if($h.FreeDiskMiB -lt 1200 -or $h.FreeMiB -lt 2000){throw 'Low memory/disk before timing, wait for idle host'}
    $cpu=Read-TrialConsumption
    $sw=[Diagnostics.Stopwatch]::StartNew()
    $msg=& "$PSScriptRoot/runOrdinary.ps1" -Name $name -Source "${side}Source"
    if(($msg|Out-String) -notmatch 'PID ([0-9]+)'){throw 'Missing isolated process'}
    $process=Get-Process -Id ([int]$Matches[1])
    if($process.Name -ne 'Unity'){throw 'Invalid process'}
    Write-Output "Started $name PID $($process.Id) $([DateTime]::UtcNow.ToString('o'))"
    if(!$process.WaitForExit(240000)){throw 'Timeout; preserve unfinished project'}
    $sw.Stop()
    $end=Read-TrialConsumption
    $log=Get-Content -Raw -LiteralPath "$name/play.txt"
    $done=$log.Contains('END OF PROBE') -and !$log.Contains(' FAIL ') -and !$log.Contains(' ERROR ') -and ([regex]::Matches($log,' PASS ')).Count -eq 17
    $b=Read-TrialHost
    $out+=@([ordered]@{Name=$name;Side=$side;Index=$index;Before=$h;After=$b;BackgroundCpuSeconds=(Measure-TrialBackground $cpu $end);ElapsedEditorSeconds=$sw.Elapsed.TotalSeconds;ExitCode=$process.ExitCode;Pass=$done})
    $json=ConvertTo-Json -InputObject $out -Depth 8
    [IO.File]::WriteAllText((Join-Path $PSScriptRoot $file),$json)
    if(!$done){throw "Check failed $name"}
    Write-Output "Complete $name at $($b.Utc) C: $($b.FreeDiskMiB) MiB RAM $($b.FreeMiB) MiB"
}
