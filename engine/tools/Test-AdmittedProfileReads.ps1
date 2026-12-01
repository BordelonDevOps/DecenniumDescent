param([Parameter(Mandatory)][string]$AssemblyRoot,[Parameter(Mandatory)][string]$ResultsRoot)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$AssemblyRoot=(Resolve-Path -LiteralPath $AssemblyRoot).Path
$ResultsRoot=[IO.Path]::GetFullPath($ResultsRoot)
if(Test-Path -LiteralPath $ResultsRoot){throw 'Use a fresh evidence directory.'}
$null=New-Item -ItemType Directory -Path $ResultsRoot
function Require($value,[string]$why){if(!$value){throw $why}}
function Digest([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
$planPath=Join-Path $repo 'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/PROFILE_AND_CHECKPOINT_QUALIFICATION_PLAN.json'
$plan=Get-Content -LiteralPath $planPath -Raw|ConvertFrom-Json -AsHashtable
$build=Get-Content -LiteralPath (Join-Path $AssemblyRoot 'results.json') -Raw|ConvertFrom-Json
Require ($build.coreCompilation-eq'PASS') 'Missing compiled candidate.'
$empty=Join-Path $ResultsRoot 'empty.jsonl';[IO.File]::WriteAllText($empty,'')
. (Join-Path $PSScriptRoot 'Open-ConnectedExpedition.ps1') -AssemblyRoot $AssemblyRoot -InputPath $empty
$sessionType=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]
$simulationField=$sessionType.GetField('simulation',[Reflection.BindingFlags]'Instance,NonPublic')
$auditType=[Decennium.Foundation.NativeReadInspectionV1].Assembly.GetType('Decennium.Foundation.NativeReadAuditV1',$true)
$auditBegin=$auditType.GetMethod('Begin',[Reflection.BindingFlags]'Static,NonPublic')
$auditAttempts=$auditType.GetMethod('Attempts',[Reflection.BindingFlags]'Instance,NonPublic')
$auditEntries=$auditType.GetProperty('ScopeEntries',[Reflection.BindingFlags]'Instance,NonPublic')
$failures=[Collections.Generic.List[object]]::new();$contexts=[Collections.Generic.List[object]]::new()
$report=[ordered]@{status='RUNNING';scope='Factory genesis and original-profile strict restore/read checks; no continued replay or full branch qualification';
    sourceHashes=$build.sourceHashes;planSha256=(Digest $planPath);driverSha256=(Digest $PSCommandPath);
    transportHashes=@('Open-ConnectedExpedition.ps1','ConnectedExpeditionV1.ps1','ConsoleProjectionV1.cs'|ForEach-Object{@{name=$_;sha256=(Digest (Join-Path $PSScriptRoot $_))}});
    startedUtc=[DateTime]::UtcNow.ToString('o');calls=0;contexts=0;prohibitedAttempts=0;scopeEntries=0}
$raw=[IO.File]::Create((Join-Path $ResultsRoot 'reads.jsonl.gz'))
$gzip=[IO.Compression.GZipStream]::new($raw,[IO.Compression.CompressionLevel]::Optimal)
$writer=[IO.StreamWriter]::new($gzip,[Text.UTF8Encoding]::new($false))
function Fresh($factory){
    $method=$sessionType.GetMethod($factory,[Reflection.BindingFlags]'Public,Static')
    Require ($null-ne$method) "Missing factory $factory."
    $values=[Collections.Generic.List[object]]::new()
    foreach($parameter in $method.GetParameters()){
        $value=switch($parameter.ParameterType.Name){
            'ClericInitialSelection' {[Decennium.Foundation.Laboratory.ClericInitialSelection]::AuthoredExample()}
            'ClericRepertoireSelection' {[Decennium.Foundation.Laboratory.ClericRepertoireSelection]::AuthoredExample()}
            'ClericMilestoneDeclaration' {[Decennium.Foundation.ClericMilestoneDeclaration]::AuthoredExample()}
            'BishopEntryRecord' {[Decennium.Foundation.BishopEntryRecord]::Announced()}
            default {Require ($parameter.HasDefaultValue) "Unbound factory parameter $factory/$($parameter.Name).";$parameter.DefaultValue}
        }
        $values.Add($value)
    }
    $method.Invoke($null,$values.ToArray())
}
function FindFailures($value,[string]$path,$context){
    if($value-is[Collections.IDictionary]){
        foreach($key in $value.Keys){
            if($key-in@('Availability','DetailAvailability','Disposition','Status','Code')-and$value[$key]-ceq'ProjectionUnavailable'){
                $failures.Add(@{context=$context;callZeroBased=($report.calls-1);path=($path+'.'+$key)})
            }
            FindFailures $value[$key] ($path+'.'+$key) $context
        }
    }elseif($value-is[Collections.IEnumerable]-and$value-isnot[string]){
        $i=0;foreach($v in $value){FindFailures $v ($path+'['+$i+']') $context;$i++}
    }
}
function ReadContext([string]$name){
    $state=$simulationField.GetValue($session).Capture();$revision=$state.Revision
    $stem=Join-Path $ResultsRoot $name;$session.Save($stem+'.before.ddsave')
    $requests=[Collections.Generic.List[object]]::new()
    foreach($seat in 'Player','FirstOpponent','RecoveryOpponent','FerryOpponent'){
        $actors=@('TEST_ONLY.actor','TEST_ONLY.companion')
        switch($seat){
            'FirstOpponent' {$actors+=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::FirstOpponent}
            'RecoveryOpponent' {$actors+='TEST_ONLY.recovery-defender'}
            'FerryOpponent' {$actors+='TEST_ONLY.ferry-wraith'}
        }
        foreach($actor in $actors){
            foreach($op in 'describe-v1','discover-v1','choices-v1'){
                $requests.Add(@{op=$op;seat=$seat;actor=$actor;expectedObservationRevision=$revision})
            }
        }
    }
    foreach($op in 'describe-session-v1','describe-defender-v1','choices-defender-v1'){$requests.Add(@{op=$op;expectedObservationRevision=$revision})}
    foreach($request in $requests){
        $line=ConvertTo-Json -InputObject $request -Depth 8 -Compress
        $audit=$auditBegin.Invoke($null,$null)
        try{$responses=@(Write-SessionResponse $line)}finally{
            $attempts=$auditAttempts.Invoke($audit,$null);$entries=$auditEntries.GetValue($audit);$audit.Dispose()
        }
        Require ($responses.Count-eq1) "Response count at $name/$($request.op)."
        $value=ConvertFrom-Json -InputObject $responses[0] -AsHashtable
        $writer.WriteLine((ConvertTo-Json -Compress -Depth 8 @{context=$name;request=$request;prohibitedAttempts=$attempts;scopeEntries=$entries}))
        $writer.WriteLine($responses[0]);$writer.Flush();$report.calls++
        $report.scopeEntries+=$entries
        $report.prohibitedAttempts+=($attempts|Measure-Object -Sum).Sum
        Require (@($attempts|Where-Object{$_-ne0}).Count-eq0) "Prohibited operation in $name/$($request.op)."
        Require ($value.ApiVersion-eq1-and$value.TestOnly-eq$true-and$value.Contains('Disposition')-and$value.Contains('Operations')) "Missing V1 envelope in $name."
        if($value.Disposition-in@('Available','AlreadyCommitted')){
            Require ($entries-gt0) "Successful current read bypassed its owning inspection in $name/$($request.op)."
        }
        # The existing host serializer emits enum names literally, including nested
        # diagnostic/availability fields. Matching responses retain the full scan.
        if($responses[0].Contains('ProjectionUnavailable')){FindFailures $value 'response' $name}
    }
    $session.Save($stem+'.after.ddsave')
    Require ((Digest ($stem+'.before.ddsave'))-ceq(Digest ($stem+'.after.ddsave'))) "Read changed canonical state at $name."
    $contexts.Add(@{name=$name;revision=$revision;wire=$state.WireSchemaVersion;sha256=(Digest ($stem+'.before.ddsave'));reads=$requests.Count})
    $report.contexts=$contexts.Count
    $report|ConvertTo-Json -Depth 12|Set-Content (Join-Path $ResultsRoot 'progress.json') -Encoding utf8
    Write-Output "Checked $name r$revision"
}
try{
    Require ($plan.factoryRows.Count-eq24-and$plan.authentic95Through116.Count-eq22) 'Incomplete fixed profile plan.'
    foreach($row in $plan.factoryRows){
        $script:session=Fresh $row.factory
        ReadContext ($row.factory+'.genesis')
        if($row.factory-in@('StartWithFishingTrap','StartWithConnectedWorkControl')){continue}
        $inputRow=@($plan.authentic95Through116|Where-Object wire -EQ $row.wire)
        Require ($inputRow.Count-eq1) "Ambiguous original input for $($row.factory)."
        $path=Join-Path $repo $inputRow[0].path
        Require ((Digest $path)-ceq$inputRow[0].sha256) 'Original input hash mismatch.'
        $session.Restore($path)
        $restored=Join-Path $ResultsRoot ($row.factory+'.restored.ddsave');$session.Save($restored)
        Require ((Digest $restored)-ceq$inputRow[0].sha256) 'Original profile restore changed bytes.'
        ReadContext ($row.factory+'.original')
    }
    Require ($contexts.Count-eq46) 'Incomplete factory/original contexts.'
    Require ($failures.Count-eq0) "Retained technical projection failures: $($failures.Count)."
    $report.status='PASS'
}catch{$report.status='FAIL';$report.error=$_.Exception.ToString();$report.stack=$_.ScriptStackTrace}
finally{
    $writer.Dispose();$gzip.Dispose();$raw.Dispose()
    $report.finishedUtc=[DateTime]::UtcNow.ToString('o');$report.technicalProjectionFailures=$failures.Count
    ConvertTo-Json -InputObject ($failures.ToArray()) -Depth 8|Set-Content (Join-Path $ResultsRoot 'projection-failures.json') -Encoding utf8
    ConvertTo-Json -InputObject ($contexts.ToArray()) -Depth 8|Set-Content (Join-Path $ResultsRoot 'contexts.json') -Encoding utf8
    $report|ConvertTo-Json -Depth 12|Set-Content (Join-Path $ResultsRoot 'results.json') -Encoding utf8
}
if($report.status-eq'FAIL'){throw $report.error}
Write-Output "PASS: $($contexts.Count) factory/original read contexts; complete compatibility qualification remains separate."
