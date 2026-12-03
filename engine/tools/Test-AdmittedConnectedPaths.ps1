param(
    [Parameter(Mandatory)][string]$AssemblyRoot,
    [Parameter(Mandatory)][string]$ResultsRoot,
    [Parameter(Mandatory)][ValidateSet('TypedUninterrupted','TypedRestored','ConsoleUninterrupted','ConsoleRestored','ReceiptReplay')][string]$Mode,
    [int]$StopAfter=244,
    [string]$RoutePlan=''
)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$AssemblyRoot=(Resolve-Path -LiteralPath $AssemblyRoot).Path
$ResultsRoot=[IO.Path]::GetFullPath($ResultsRoot)
if(Test-Path -LiteralPath $ResultsRoot){throw 'Use a fresh evidence directory.'}
$null=New-Item -ItemType Directory -Path $ResultsRoot
function Require($value,[string]$message){if(!$value){throw $message}}
function Digest([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
$planPath=Join-Path $repo 'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/PRINCIPAL_ROUTE_ALLOCATION.json'
if($RoutePlan){$planPath=(Resolve-Path -LiteralPath $RoutePlan).Path}
$plan=Get-Content -LiteralPath $planPath -Raw|ConvertFrom-Json -AsHashtable
$build=Get-Content -LiteralPath (Join-Path $AssemblyRoot 'results.json') -Raw|ConvertFrom-Json
Require ($build.coreCompilation-eq'PASS') 'Missing compiled candidate.'
if($RoutePlan){$StopAfter=$plan.commandCount}
Require ($StopAfter-ge1-and$StopAfter-le$plan.commandCount) 'Invalid route boundary.'
$empty=Join-Path $ResultsRoot 'empty.jsonl';[IO.File]::WriteAllText($empty,'')
. (Join-Path $PSScriptRoot 'Open-ConnectedExpedition.ps1') -AssemblyRoot $AssemblyRoot -InputPath $empty -ConnectedWorkControl
$typedHelper=Join-Path $repo 'docs/unity/evidence/2026-11-23-mgt02-connected-work-control/support/TypedCommand.ps1'
. $typedHelper
$qualificationHelper=Join-Path $PSScriptRoot 'AdmittedQualificationCommands.ps1'
. $qualificationHelper
$checkpointHelper=Join-Path $PSScriptRoot 'AdmittedCheckpointControls.ps1'
. $checkpointHelper
$script:checkpointControls=[Collections.Generic.List[object]]::new()
$grant=[Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority()
$codec=[Decennium.Foundation.SnapshotCodec]::new()
$simulationField=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession].GetField('simulation',[Reflection.BindingFlags]'Instance,NonPublic')
$auditType=[Decennium.Foundation.NativeReadInspectionV1].Assembly.GetType('Decennium.Foundation.NativeReadAuditV1',$true)
$auditBegin=$auditType.GetMethod('Begin',[Reflection.BindingFlags]'Static,NonPublic')
$auditAttempts=$auditType.GetMethod('Attempts',[Reflection.BindingFlags]'Instance,NonPublic')
$auditEntries=$auditType.GetProperty('ScopeEntries',[Reflection.BindingFlags]'Instance,NonPublic')
function Simulation{$simulationField.GetValue($session)}
function State{(Simulation).Capture()}
function Json($value){ConvertTo-Json -InputObject (ConvertTo-ConsoleValueV1 $value) -Depth 64 -Compress}
function CommandWire($command){(Json $command)|ConvertFrom-Json -AsHashtable}
function FreshSession{
    if($RoutePlan){return (New-QualificationSession $plan.factory)}
    [Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::StartWithConnectedWorkControl(
        [Decennium.Foundation.Laboratory.ClericInitialSelection]::AuthoredExample(),
        [Decennium.Foundation.Laboratory.ClericRepertoireSelection]::AuthoredExample(),
        [Decennium.Foundation.ClericMilestoneDeclaration]::AuthoredExample(),
        [Decennium.Foundation.BishopEntryRecord]::Announced())
}
$session=FreshSession
$report=[ordered]@{status='RUNNING';mode=$Mode;commands=0;checkpoints=0;calls=0;sourceHashes=$build.sourceHashes;
    planSha256=(Digest $planPath);assemblies=@(Get-ChildItem -LiteralPath $AssemblyRoot -Filter '*.dll'|ForEach-Object{@{name=$_.Name;sha256=(Digest $_.FullName)}});
    hostInputs=@($PSCommandPath,$typedHelper,$qualificationHelper,$checkpointHelper,(Join-Path $PSScriptRoot 'Open-ConnectedExpedition.ps1'),(Join-Path $PSScriptRoot 'ConnectedExpeditionV1.ps1'),(Join-Path $PSScriptRoot 'ConsoleProjectionV1.cs')|ForEach-Object{@{path=$_;sha256=(Digest $_)}});
    startedUtc=[DateTime]::UtcNow.ToString('o');fullPath=($StopAfter-eq$plan.commandCount);moduleAcceptance='OPEN';nativeReadAudit=@()}
$measurements=[Collections.Generic.List[object]]::new()
$auditRows=[Collections.Generic.List[object]]::new()
$technicalFailures=[Collections.Generic.List[object]]::new()
$inputs=[IO.StreamWriter]::new((Join-Path $ResultsRoot 'inputs.jsonl'),$false,[Text.UTF8Encoding]::new($false))
$outputFile=[IO.FileStream]::new((Join-Path $ResultsRoot 'outputs.jsonl.gz'),[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::Read)
$outputCompression=$null
try{
    $outputCompression=[IO.Compression.GZipStream]::new($outputFile,[IO.Compression.CompressionLevel]::Fastest,$false)
    $outputs=[IO.StreamWriter]::new($outputCompression,[Text.UTF8Encoding]::new($false))
}catch{
    if($null-ne$outputCompression){$outputCompression.Dispose()}else{$outputFile.Dispose()}
    $inputs.Dispose();throw
}
function InvokeTyped($r,$command){
    switch -CaseSensitive ($r.op){
        'describe-v1' {return (Json ($session.DescribeCommandsV1($r.seat,$r.actor,$r.expectedObservationRevision)))}
        'discover-v1' {return (Json ($session.DiscoverCommandsV1($r.seat,$r.actor,$r.expectedObservationRevision)))}
        'choices-v1' {return (Json ($session.DescribeChoicesV1($r.seat,$r.actor,$r.expectedObservationRevision)))}
        'describe-session-v1' {return (Json ($session.DescribeSessionCommandsV1($r.expectedObservationRevision)))}
        'describe-defender-v1' {return (Json ($session.DescribeDefenderCommandsV1($grant,$r.expectedObservationRevision)))}
        'choices-defender-v1' {return (Json ($session.DescribeDefenderChoicesV1($grant,$r.expectedObservationRevision)))}
        'assess-v1' {return (Json ($session.AssessCommandV1($r.seat,$command,$r.expectedObservationRevision)))}
        'assess-session-v1' {return (Json ($session.AssessSessionCommandV1($command,$r.expectedObservationRevision)))}
        'assess-defender-v1' {return (Json ($session.AssessDefenderCommandV1($grant,$command,$r.expectedObservationRevision)))}
        'explain-v1' {return (Json ($session.ExplainResultV1($r.seat,$command,$r.expectedObservationRevision)))}
        'explain-session-v1' {return (Json ($session.ExplainSessionResultV1($command,$r.expectedObservationRevision)))}
        'explain-defender-v1' {return (Json ($session.ExplainDefenderResultV1($grant,$command,$r.expectedObservationRevision)))}
        'submit-v1' {return (Json ($session.SubmitCommandV1($r.seat,$command)))}
        'submit-session-v1' {return (Json ($session.SubmitSessionCommandV1($command)))}
        'defender-presence-v1' {return (Json ($session.SubmitDefenderIntimidatingPresenceV1($grant,$command)))}
        'defender-sanctuary-v1' {return (Json ($session.SubmitDefenderSanctuaryV1($grant,$command)))}
        'auto-v1' {return (Json ($session.AdvanceAutomaticDefenderV1()))}
        default {throw 'Unregistered typed qualification operation.'}
    }
}
function RequireV1Shape($value,[string]$op){
    Require ($value-is[Collections.IDictionary]-and$value.ApiVersion-eq1-and$value.TestOnly-eq$true) "Missing V1 envelope: $op."
    $required=@('ApiVersion','ObservedRevision','Profile','TestOnly','Disposition','Diagnostic')
    if($op.StartsWith('describe-')){$required+='Operations'}
    elseif($op-eq'discover-v1'){$required+=@('Operations','Candidates','CandidateCoverage')}
    elseif($op.StartsWith('choices-')){$required+=@('Operations','Choices','EmbeddedElections')}
    elseif($op.StartsWith('assess-')){$required+=@('Admissible','InitialEligibility','CommitFeasibility','KnownFacts')}
    elseif($op.StartsWith('explain-')){$required+=@('OperationId','MatchingReceiptRevision','DetailAvailability','Facts','CurrentContinuation')}
    else{$required+=@('Legacy','BeforeObservationRevision','AfterObservationRevision','CoreExecutionReached','DetailAvailability','CurrentContinuation')}
    foreach($key in $required){Require ($value.Contains($key)) "Missing V1 field $key in $op."}
    Require ($value.Disposition-is[string]) "Missing V1 disposition: $op."
}
# The checkpoint caller discards catalog bodies, but still retains the complete
# unchanged response JSON for exact cross-path comparison. A JSON DOM validates
# the same envelope keys without materializing every nested object in PowerShell.
# Responses containing ProjectionUnavailable retain the original full parse and
# recursive diagnostic-path scan in InvokePath.
function RequireV1CatalogJson([string]$json,[string]$op){
    $document=[System.Text.Json.JsonDocument]::Parse($json)
    try{
        $root=$document.RootElement
        Require ($root.ValueKind-eq[System.Text.Json.JsonValueKind]::Object) "Missing V1 envelope: $op."
        $required=@('ApiVersion','ObservedRevision','Profile','TestOnly','Disposition','Diagnostic')
        if($op.StartsWith('describe-')){$required+='Operations'}
        elseif($op-eq'discover-v1'){$required+=@('Operations','Candidates','CandidateCoverage')}
        elseif($op.StartsWith('choices-')){$required+=@('Operations','Choices','EmbeddedElections')}
        foreach($key in $required){
            $field=[System.Text.Json.JsonElement]::new()
            Require ($root.TryGetProperty($key,[ref]$field)) "Missing V1 field $key in $op."
        }
        $api=$root.GetProperty('ApiVersion');$testOnly=$root.GetProperty('TestOnly')
        $version=[long]0
        Require ($api.ValueKind-eq[System.Text.Json.JsonValueKind]::Number-and$api.TryGetInt64([ref]$version)-and$version-eq1 `
            -and$testOnly.ValueKind-eq[System.Text.Json.JsonValueKind]::True) "Missing V1 envelope: $op."
        $disposition=$root.GetProperty('Disposition')
        Require ($disposition.ValueKind-eq[System.Text.Json.JsonValueKind]::String) "Missing V1 disposition: $op."
        return $disposition.GetString()
    }finally{$document.Dispose()}
}
function RecordTechnicalFailures($value,[string]$path='response'){
    if($value-is[Collections.IDictionary]){
        foreach($key in $value.Keys){
            if($key-in@('Availability','DetailAvailability','Disposition','Status','Code')){
                if($value[$key]-ceq'ProjectionUnavailable'){
                    $technicalFailures.Add(@{callZeroBased=($report.calls-1);path=($path+'.'+$key)})
                }
            }
            RecordTechnicalFailures $value[$key] ($path+'.'+$key)
        }
    }elseif($value-is[Collections.IEnumerable]-and$value-isnot[string]){
        $i=0;foreach($item in $value){RecordTechnicalFailures $item ($path+'['+$i+']');$i++}
    }
}
function InvokePath($r,$command=$null,[switch]$DiscardCatalog){
    Require (!$DiscardCatalog-or$r.op-in@('describe-v1','discover-v1','choices-v1','describe-session-v1','describe-defender-v1','choices-defender-v1')) 'Only discarded catalog bodies use the DOM validator.'
    $line=ConvertTo-Json -InputObject $r -Depth 64 -Compress -EnumsAsStrings
    $inputs.WriteLine($line);$inputs.Flush()
    $isRead=$r.op-notin@('submit-v1','submit-session-v1','defender-presence-v1','defender-sanctuary-v1','auto-v1')
    $audit=if($isRead){$auditBegin.Invoke($null,$null)}else{$null}
    $watch=[Diagnostics.Stopwatch]::StartNew()
    try{
        if($Mode.StartsWith('Console')){
            $responses=@(Write-SessionResponse $line);Require ($responses.Count-eq1) 'Console response count.';$json=$responses[0]
        }else{$json=InvokeTyped $r $command}
    }finally{
        $watch.Stop()
        if($null-ne$audit){
            $attempts=$auditAttempts.Invoke($audit,$null);$entries=$auditEntries.GetValue($audit);$audit.Dispose()
            $auditRows.Add(@{op=$r.op;call=$report.calls;scopeEntries=$entries;prohibitedAttempts=$attempts})
        }
    }
    $outputs.WriteLine($json);$outputs.Flush();$report.calls++
    if($isRead){Require (@($attempts|Where-Object{$_-ne0}).Count-eq0) "Prohibited work during $($r.op)."}
    $hasTechnicalFailure=$json.Contains('ProjectionUnavailable')
    if($DiscardCatalog-and!$hasTechnicalFailure){
        $disposition=RequireV1CatalogJson $json $r.op
        $value=$null
    }else{
        $value=ConvertFrom-Json -AsHashtable -InputObject $json
        RequireV1Shape $value $r.op
        # Preserve the complete original diagnostic scan for every response that
        # contains the technical-failure token, including nested fields.
        if($hasTechnicalFailure){RecordTechnicalFailures $value}
        $disposition=$value.Disposition
    }
    if($isRead-and$disposition-in@('Available','AlreadyCommitted')){
        Require ($entries-gt0) "Successful current read did not enter an owning inspection: $($r.op)."
    }
    $measurements.Add(@{op=$r.op;revision=(State).Revision;elapsedTicks=$watch.ElapsedTicks;frequency=[Diagnostics.Stopwatch]::Frequency})
    return $value
}
function Mark([long]$revision){
    if($revision-notin$plan.checkpointRevisions){return}
    $stem=Join-Path $ResultsRoot ('r'+$revision.ToString('D3'));$session.Save($stem+'.ddsave')
    if($RoutePlan){
        foreach($pin in $plan.checkpointPins|Where-Object{$_.revision-eq$revision}){
            Require ((Digest $pin.path)-ceq$pin.sha256-and(Digest ($stem+'.ddsave'))-ceq$pin.sha256) 'Original branch checkpoint differs.'
        }
    }
    foreach($seat in 'Player','FirstOpponent','RecoveryOpponent','FerryOpponent'){
        # Retain the original ordered disclosed view through its established console projection.
        foreach($legacyOp in 'view','ferry','terrain','terrain-healing','seal','discover','work'){
            $legacy=@(Write-SessionResponse (ConvertTo-Json -Compress @{op=$legacyOp;seat=$seat;actor='TEST_ONLY.companion'}))
            Require ($legacy.Count-eq1) 'Legacy view response count.'
            [IO.File]::WriteAllText($stem+'.'+$seat+'.'+$legacyOp+'.json',$legacy[0])
        }
        foreach($legacyOp in 'discover','work'){
            $legacy=@(Write-SessionResponse (ConvertTo-Json -Compress @{op=$legacyOp;seat=$seat;actor='TEST_ONLY.actor'}))
            Require ($legacy.Count-eq1) 'Legacy hero view response count.'
            [IO.File]::WriteAllText($stem+'.'+$seat+'.hero.'+$legacyOp+'.json',$legacy[0])
        }
        $actors=@('TEST_ONLY.actor','TEST_ONLY.companion')
        switch($seat){
            'FirstOpponent' {$actors+=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::FirstOpponent}
            'RecoveryOpponent' {$actors+='TEST_ONLY.recovery-defender'}
            'FerryOpponent' {$actors+='TEST_ONLY.ferry-wraith'}
        }
        foreach($actor in $actors){
            foreach($op in 'describe-v1','discover-v1','choices-v1'){
                $null=InvokePath @{op=$op;seat=$seat;actor=$actor;expectedObservationRevision=$revision} -DiscardCatalog
            }
        }
    }
    foreach($op in 'describe-session-v1','describe-defender-v1','choices-defender-v1'){
        $null=InvokePath @{op=$op;expectedObservationRevision=$revision} -DiscardCatalog
    }
    $session.Save($stem+'.after-reads.ddsave')
    Require ((Digest ($stem+'.ddsave'))-ceq(Digest ($stem+'.after-reads.ddsave'))) 'Checkpoint reads mutated canonical state.'
    if($Mode.EndsWith('Restored')){
        $script:session=FreshSession;$session.Restore($stem+'.ddsave');$session.Save($stem+'.restored.ddsave')
        Require ((Digest ($stem+'.ddsave'))-ceq(Digest ($stem+'.restored.ddsave'))) 'Strict restore changed canonical state.'
    }
    # In restored modes the controls exercise the newly restored session. Other
    # modes execute the same calls in the same order without a restore boundary.
    Test-AdmittedCheckpointControls $revision
    $report.checkpoints++;$report|ConvertTo-Json -Depth 12|Set-Content -LiteralPath (Join-Path $ResultsRoot 'progress.json') -Encoding utf8
    Write-Output "$Mode checkpoint $revision"
}
try{
    $original=Join-Path $repo 'engine/artifacts/connected-work-control/five-paths-02/TypedUninterrupted/r244.ddsave'
    if($RoutePlan){$original=$plan.originalSave}
    Require ((Digest $original)-ceq$plan.predecessorFinalSaveSha256) 'Original replay source hash mismatch.'
    $source=[Decennium.Foundation.FileSaveStore]::new().Load($original)
    Mark 0
    foreach($r in $plan.orderedCommands){
        if($report.commands-ge$StopAfter){break}
        $command=if($Mode-eq'ReceiptReplay'){[Decennium.Foundation.CommandHistory]::Read($source.Receipts[$report.commands])}
            elseif($RoutePlan-and$r.op-ne'auto'){New-QualificationCommand $r.command}
            elseif($r.op-ne'auto'){New-TypedCommand $r}else{$null}
        # Auto trace rows deliberately omit nested command payloads. The controller owns
        # actual command production; bind its complete actual receipt after dispatch.
        if($r.op-ne'auto'){Require ($command.MatchesReceipt($source.Receipts[$report.commands])) 'Source command fingerprint mismatch.'}
        $op=switch($r.op){'auto'{'auto-v1'}'clock'{'submit-session-v1'}'close'{'submit-session-v1'}'defender-presence'{'defender-presence-v1'}'defender-sanctuary'{'defender-sanctuary-v1'}default{'submit-v1'}}
        $request=@{op=$op}
        if($op-ne'auto-v1'){$request.command=CommandWire $command}
        if($op-eq'submit-v1'){$request.seat=$r.seat}
        if($op-ne'auto-v1'){
            $beforePath=Join-Path $ResultsRoot 'attempt-before-read.ddsave';$session.Save($beforePath)
            $assessment=@{op=if($op-eq'submit-session-v1'){'assess-session-v1'}elseif($op.StartsWith('defender-')){'assess-defender-v1'}else{'assess-v1'};
                command=(CommandWire $command);expectedObservationRevision=$report.commands}
            if($assessment.op-eq'assess-v1'){$assessment.seat=$r.seat}
            $read=InvokePath $assessment $command;Require ($read.Admissible-eq$true) "Actual source command was not assessed admissible: $($command.Id)."
            $session.Save($beforePath+'.after');Require ((Digest $beforePath)-ceq(Digest ($beforePath+'.after'))) 'Assessment changed state.'
        }
        $result=InvokePath $request $command;$report.commands++
        Require ($result.Legacy.Response-ceq'Committed'-and$result.Legacy.Revision-eq$report.commands) "Source dispatch failed: $($r.id)."
        $actualReceipt=(State).Receipts[-1];$expectedReceipt=$source.Receipts[$report.commands-1]
        Require ($actualReceipt.Id -ceq $expectedReceipt.Id -and $actualReceipt.Principal -ceq $expectedReceipt.Principal -and
            $actualReceipt.Revision -eq $expectedReceipt.Revision -and $actualReceipt.Fingerprint -ceq $expectedReceipt.Fingerprint) 'Actual receipt differs from original route.'
        if($op-eq'auto-v1'){$command=[Decennium.Foundation.CommandHistory]::Read($actualReceipt)}
        $explain=@{op=if($op-eq'submit-session-v1'){'explain-session-v1'}elseif($op.StartsWith('defender-')-or$op-eq'auto-v1'){'explain-defender-v1'}else{'explain-v1'};
            command=(CommandWire $command);expectedObservationRevision=$report.commands}
        if($explain.op-eq'explain-v1'){$explain.seat=$r.seat}
        if($op-eq'auto-v1'-and$actualReceipt.Principal-ceq'TEST_ONLY.ferry-controller'){
            $explain.op='explain-v1';$explain.seat='FerryOpponent'
        }
        $history=InvokePath $explain $command
        Require ($history.MatchingReceiptRevision-eq$actualReceipt.Revision-and$history.OperationId-ceq$actualReceipt.Id) 'Explanation lost its actual receipt binding.'
        Mark $report.commands
    }
    $session.Save((Join-Path $ResultsRoot 'final.ddsave'))
    Require ($technicalFailures.Count-eq0) "Technical projection failures retained: $($technicalFailures.Count)."
    if($StopAfter-eq$plan.commandCount){
        Require ($report.commands-eq$plan.commandCount-and$report.checkpoints-eq$plan.checkpointRevisions.Count) 'Incomplete allocated path.'
        Require ((Digest (Join-Path $ResultsRoot 'final.ddsave'))-ceq$plan.predecessorFinalSaveSha256) 'Final state differs from accepted original route.'
        $report.status='PASS'
    }else{$report.status='SMOKE_ONLY_NOT_QUALIFICATION'}
}catch{
    $report.status='FAIL';$report.error=$_.Exception.ToString();$report.stack=$_.ScriptStackTrace
}finally{
    $inputs.Dispose();$outputs.Dispose();$report.finishedUtc=[DateTime]::UtcNow.ToString('o')
    $report.technicalProjectionFailures=$technicalFailures.Count
    ConvertTo-Json -InputObject ($technicalFailures.ToArray()) -Depth 6|Set-Content -LiteralPath (Join-Path $ResultsRoot 'projection-failures.json') -Encoding utf8
    $auditRows|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $ResultsRoot 'native-read-audit.json') -Encoding utf8
    $report.nativeReadAudit=@{reads=$auditRows.Count;scopeEntries=($auditRows|Measure-Object -Property scopeEntries -Sum).Sum;
        violatingReads=@($auditRows|Where-Object{@($_.prohibitedAttempts|Where-Object{$_-ne0}).Count-gt0}).Count}
    $measurements|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $ResultsRoot 'measurements.json') -Encoding utf8
    ConvertTo-Json -InputObject $script:checkpointControls.ToArray() -Depth 8|Set-Content -LiteralPath (Join-Path $ResultsRoot 'checkpoint-controls.json') -Encoding utf8
    $report|ConvertTo-Json -Depth 12|Set-Content -LiteralPath (Join-Path $ResultsRoot 'results.json') -Encoding utf8
}
if($report.status-eq'FAIL'){throw $report.error}
Write-Output "$Mode $($report.status): $($report.commands) commands, $($report.checkpoints) checkpoints. Cross-path equality remains a separate comparison."
