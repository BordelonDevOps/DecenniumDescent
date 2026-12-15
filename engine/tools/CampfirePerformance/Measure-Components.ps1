# Diagnostic only. Operate on detached copies, never on a published checkpoint.
param([Parameter(Mandatory)][string]$CompiledRun, [Parameter(Mandatory)][string]$Inputs, [int]$Revision=554)
$ErrorActionPreference='Stop'
$flags=[System.Reflection.BindingFlags]'Public,NonPublic,Instance'
$kindFlags=[System.Reflection.BindingFlags]'Public,NonPublic,Static'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$output=Join-Path $root ('artifacts/campfire-perf/components-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')+'.json')
$assemblies=foreach($name in 'Core','Persistence','LabModel') {
    $file=Join-Path $CompiledRun "Decennium.Foundation.$name.dll"
    Add-Type -Path $file
    [ordered]@{name=$name;sha256=(Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant()}
}
$codec=[Decennium.Foundation.SnapshotCodec]::new()
$source=Join-Path $Inputs "r$Revision.ddsave"
$expected=[IO.File]::ReadAllBytes((Join-Path $Inputs ('r'+($Revision+1)+'.ddsave')))
$bytes=[IO.File]::ReadAllBytes($source)
$s=$codec.Decode($bytes)
$receipt=$codec.Decode($expected).Receipts[-1]
$command=[Decennium.Foundation.CommandHistory]::Read($receipt)
$hostSession=[Decennium.Foundation.Laboratory.CampfireSourceSession]::new(1,$bytes)
$policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateCompletionPolicy(1)
$null=$policy.Initial()
$encode=$codec.GetType().GetMethod('EncodeCanonical',$flags)
$check=$policy.GetType().GetMethod('ValidateSourceCampfire',$flags)
$skip=[Func[string]]{ return $null }
$sample=[Collections.Generic.List[object]]::new()
function Measure-Phase([string]$Name,[scriptblock]$Call,[int]$N=9) {
    $null=$Call.InvokeReturnAsIs()
    $times=for($i=0;$i -lt $N;$i++) {
        $t=[Diagnostics.Stopwatch]::StartNew()
        $null=$Call.InvokeReturnAsIs()
        $t.Stop()
        $t.Elapsed.TotalMilliseconds
    }
    $sorted=$times | Sort-Object
    $sample.Add([ordered]@{name=$Name;minimumMs=$sorted[0];medianMs=$sorted[[int][math]::Floor($N/2)];maximumMs=$sorted[-1]})
    if($sample[-1].medianMs -gt 0.15){ Write-Output "$Name $($sample[-1].medianMs) ms" }
}
Measure-Phase 'emptyPS' { $null }
Measure-Phase 'snapshot.Copy' { $s.Copy() }
Measure-Phase 'Validation.Snapshot' { [Decennium.Foundation.Validation]::Snapshot($s) }
Measure-Phase 'codec.Encode' { [void]$codec.Encode($s) }
Measure-Phase 'codec.Decode' { [void]$codec.Decode($bytes) }
Measure-Phase 'raw.EncodeCanonical' { [void]$encode.Invoke($codec,@($s)) }
Measure-Phase 'Model.ValidateSourceCampfire excluding replay' { $result=$check.Invoke($policy,@($s,$skip)); if($result){throw $result} }
Measure-Phase 'policy.Resolve including Snapshot.Copy' { $err=$policy.Resolve($s.Copy(),$command); if($err){throw $err} }
$cache=$hostSession.GetType().GetField('cachedOptions',$flags).GetValue($hostSession)
$cards=$hostSession.GetType().GetField('cachedCards',$flags).GetValue($hostSession)
Measure-Phase 'uncached Options command actor' { $cache.Clear(); $cards.Clear(); $hostSession.Options($command.Actor) }
Measure-Phase 'cached Options command actor' { $hostSession.Options($command.Actor) }
$src=Get-Content (Join-Path $root 'com.decennium.foundation/Runtime/Core/Simulation.cs') -Raw
$types=[regex]::Matches($src,'\b(\w+)\.Validate\(s\);') | ForEach-Object {$_.Groups[1].Value} | Sort-Object -Unique
foreach($kind in $types) {
    $type=$s.GetType().Assembly.GetType("Decennium.Foundation.$kind")
    if($null -eq $type){continue}
    $validator=$type.GetMethod('Validate',$kindFlags,$null,[type[]]@($s.GetType()),$null)
    if($null -eq $validator){continue}
    Measure-Phase $kind { $validator.Invoke($null,@($s)) }
}
if(-not [Linq.Enumerable]::SequenceEqual[byte]($bytes,$hostSession.Save()) -or -not [Linq.Enumerable]::SequenceEqual[byte]($bytes,$codec.Encode($s))){ throw 'Probe changed state' }
[ordered]@{scope='Diagnostic micro-profile. Nine warmed PowerShell calls per phase including wrapper overhead. Validators measured separately. No edited state was accepted or committed.';utc=[DateTime]::UtcNow.ToString('o');revision=$Revision;assemblies=$assemblies;scriptSha256=(Get-FileHash $PSCommandPath).Hash.ToLowerInvariant();inputSha256=(Get-FileHash $source).Hash.ToLowerInvariant();timings=$sample} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $output -Encoding utf8NoBOM
Write-Output $output
