param([Parameter(Mandatory)][string]$AssemblyRoot,[Parameter(Mandatory)][string]$ResultsRoot,[string]$CaseFilter='.')
$ErrorActionPreference='Stop'
$ResultsRoot=[IO.Path]::GetFullPath($ResultsRoot)
if (Test-Path -LiteralPath $ResultsRoot) { throw 'Use a new results directory.' }
[IO.Directory]::CreateDirectory($ResultsRoot) | Out-Null
$empty=Join-Path $ResultsRoot 'empty.jsonl'
[IO.File]::WriteAllText($empty,'')
. (Join-Path $PSScriptRoot 'Open-ConnectedExpedition.ps1') -AssemblyRoot $AssemblyRoot -InputPath $empty -ConnectedWorkControl
$cases=[Collections.Generic.List[object]]::new()
$script:assertions=0
function Check($condition,[string]$message) { $script:assertions++; if (!$condition) { throw $message } }
function Json($value) { ConvertTo-Json -InputObject (ConvertTo-ConsoleValueV1 $value) -Depth 64 -Compress }
function Wire($request) {
    $line=ConvertTo-Json -InputObject $request -Depth 64 -Compress -EnumsAsStrings
    $result=@(Write-SessionResponse $line)
    Check ($result.Count -eq 1) 'Console must emit one JSON response.'
    return $result[0]
}
function CommandWire($command) { (Json $command) | ConvertFrom-Json -AsHashtable }
function EqualJson($expected,[string]$actual,[string]$message) {
    Check ((Json $expected) -ceq $actual) $message
}
function RoundTrip($command) {
    $wire=CommandWire $command
    $restored=Read-ConsoleValueV1 $wire ([Decennium.Foundation.Command])
    # Compare native receipt identity, not just the transport's own representation.
    $fingerprint=[Decennium.Foundation.Command].GetProperty('Fingerprint',[Reflection.BindingFlags]'Instance,NonPublic').GetValue($command)
    $receipt=[Decennium.Foundation.CommandReceipt]::new()
    $receipt.Id=$command.Id; $receipt.Revision=$command.ExpectedRevision+1; $receipt.Fingerprint=$fingerprint
    Check ($restored.MatchesReceipt($receipt)) 'Command changed its native receipt fingerprint.'
    Check ((Json $command) -ceq (Json $restored)) 'Command wire form changed.'
}
function Case([string]$name,[scriptblock]$body) {
    if ($name -notmatch $CaseFilter) { return }
    $watch=[Diagnostics.Stopwatch]::StartNew(); $before=$script:assertions
    try { & $body; $cases.Add(@{name=$name;status='PASS';assertions=$script:assertions-$before;elapsedMs=$watch.ElapsedMilliseconds}) }
    catch { $cases.Add(@{name=$name;status='FAIL';assertions=$script:assertions-$before;elapsedMs=$watch.ElapsedMilliseconds;error=$_.ToString();stack=$_.ScriptStackTrace}) }
}

Case 'catalog_and_read_api_console_parity' {
    $seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player
    $actor=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero
    $revision=$session.View($seat).Revision
    $before=Join-Path $ResultsRoot 'reads-before.ddsave'; $after=Join-Path $ResultsRoot 'reads-after.ddsave'
    $session.Save($before)
    $catalog=$session.DescribeCommandsV1($seat,$actor,$revision)
    EqualJson $catalog (Wire @{op='describe-v1';seat='Player';actor=$actor;expectedObservationRevision=$revision}) 'Description parity.'
    $examples=@($catalog.Operations | ForEach-Object Examples)
    Check ($examples.Count -gt 10) 'Expected genuine current examples.'
    foreach ($example in $examples) { RoundTrip $example.Command }
    EqualJson ($session.DiscoverCommandsV1($seat,$actor,$revision)) (Wire @{op='discover-v1';seat='Player';actor=$actor;expectedObservationRevision=$revision}) 'Discovery parity.'
    EqualJson ($session.DescribeChoicesV1($seat,$actor,$revision)) (Wire @{op='choices-v1';seat='Player';actor=$actor;expectedObservationRevision=$revision}) 'Choice parity.'
    $command=$examples[0].Command
    EqualJson ($session.AssessCommandV1($seat,$command,$revision)) (Wire @{op='assess-v1';seat='Player';command=(CommandWire $command);expectedObservationRevision=$revision}) 'Assessment parity.'
    EqualJson ($session.ExplainResultV1($seat,$command,$revision)) (Wire @{op='explain-v1';seat='Player';command=(CommandWire $command);expectedObservationRevision=$revision}) 'Missing receipt parity.'
    EqualJson ($session.DescribeCommandsV1($seat,$actor,$revision+1)) (Wire @{op='describe-v1';seat='Player';actor=$actor;expectedObservationRevision=($revision+1)}) 'Stale observation parity.'
    $operator=$session.DescribeSessionCommandsV1($revision)
    EqualJson $operator (Wire @{op='describe-session-v1';expectedObservationRevision=$revision}) 'Operator description parity.'
    foreach ($example in @($operator.Operations | ForEach-Object Examples)) { RoundTrip $example.Command }
    $grant=[Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority()
    EqualJson ($session.DescribeDefenderCommandsV1($grant,$revision)) (Wire @{op='describe-defender-v1';expectedObservationRevision=$revision}) 'Defender description parity.'
    EqualJson ($session.DescribeDefenderChoicesV1($grant,$revision)) (Wire @{op='choices-defender-v1';expectedObservationRevision=$revision}) 'Defender choices parity.'
    EqualJson ($session.AssessDefenderCommandV1($grant,$command,$revision)) (Wire @{op='assess-defender-v1';command=(CommandWire $command);expectedObservationRevision=$revision}) 'Defender assessment parity.'
    EqualJson ($session.ExplainDefenderResultV1($grant,$command,$revision)) (Wire @{op='explain-defender-v1';command=(CommandWire $command);expectedObservationRevision=$revision}) 'Defender explanation parity.'
    $session.Save($after)
    Check ((Get-FileHash $before).Hash -ceq (Get-FileHash $after).Hash) 'Read operations mutated canonical save.'
}

Case 'submission_retry_restore_operator_and_automatic_parity' {
    $script:session=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Start()
    $typed=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Start()
    $actor=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero
    $step=[Decennium.Foundation.Command]::new('console.step',$actor,0,'BeginWorldStep','walk',1,0)
    $request=@{op='submit-v1';seat='Player';command=(CommandWire $step)}
    EqualJson ($typed.SubmitCommandV1('Player',$step)) (Wire $request) 'Seat submission parity.'
    Check ($session.View('Player').Revision -eq 1) 'Seat must dispatch exactly once.'
    EqualJson ($typed.SubmitCommandV1('Player',$step)) (Wire $request) 'Exact retry parity.'
    Check ($session.View('Player').Revision -eq 1) 'Retry advanced state.'
    $clock=[Decennium.Foundation.Command]::new('console.clock',$actor,1,'AdvanceClock','',2,1)
    EqualJson ($typed.AssessSessionCommandV1($clock,1)) (Wire @{op='assess-session-v1';command=(CommandWire $clock);expectedObservationRevision=1}) 'Operator assessment parity.'
    EqualJson ($typed.SubmitSessionCommandV1($clock)) (Wire @{op='submit-session-v1';command=(CommandWire $clock)}) 'Operator execution parity.'
    EqualJson ($typed.ExplainSessionResultV1($clock,2)) (Wire @{op='explain-session-v1';command=(CommandWire $clock);expectedObservationRevision=2}) 'Operator history parity.'
    $save=Join-Path $ResultsRoot 'console-after.ddsave'; $typedSave=Join-Path $ResultsRoot 'typed-after.ddsave'
    $session.Save($save); $typed.Save($typedSave)
    Check ((Get-FileHash $save).Hash -ceq (Get-FileHash $typedSave).Hash) 'Typed/console canonical saves differ.'
    $session.Restore($save); $typed.Restore($typedSave)
    EqualJson ($typed.ExplainResultV1('Player',$step,2)) (Wire @{op='explain-v1';seat='Player';command=(CommandWire $step);expectedObservationRevision=2}) 'Strict-restored history parity.'
    EqualJson ($typed.AdvanceAutomaticDefenderV1()) (Wire @{op='auto-v1'}) 'Automatic waiting parity.'
    $grant=[Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority()
    EqualJson ($typed.SubmitDefenderIntimidatingPresenceV1($grant,$step)) (Wire @{op='defender-presence-v1';command=(CommandWire $step)}) 'Explicit defender presence denial parity.'
    EqualJson ($typed.SubmitDefenderSanctuaryV1($grant,$step)) (Wire @{op='defender-sanctuary-v1';command=(CommandWire $step)}) 'Explicit defender sanctuary denial parity.'
}

Case 'all_payloads_preserve_exact_native_receipt_identity' {
    # Transport controls, not invented gameplay witnesses. Native constructors
    # create each payload; receipt comparison independently checks every field.
    $payloads=@{
        Inventory=[Decennium.Foundation.InventoryRequest]::new([Decennium.Foundation.RuleQuantity]::new(2,3),'target','Handover')
        Combat=[Decennium.Foundation.CombatRequest]::new('turn','weapon',2,'AskIfEligible',$true,'KeepExisting','')
        Ranged=[Decennium.Foundation.RangedRequest]::new('turn','weapon','ammo',2)
        SuppressionFire=[Decennium.Foundation.SuppressionFireRequest]::new('turn','weapon',[string[]]@('target.b','target.a'))
        DefensiveFormation=[Decennium.Foundation.DefensiveFormationRequest]::new('turn',[string[]]@('target.b','target.a'))
        ExpeditionAssignment=[Decennium.Foundation.ExpeditionAssignmentRequest]::new('ToolRepair','tool','',$null)
        HarvestSelection=[Decennium.Foundation.HarvestSelectionRequest]::new('manifest',[string[]]@('category.b','category.a'),'victim','recovery')
        MiningSelection=[Decennium.Foundation.MiningSelectionRequest]::new('deposit',[string[]]@('category.b','category.a'),'Wisdom',$true,'victim','recovery','assistant')
        ProspectingExposure=[Decennium.Foundation.ProspectingExposureRequest]::new('exposure','cause')
        RouteMappingWork=[Decennium.Foundation.RouteMappingWorkRequest]::new([string[]]@('assistant.b','assistant.a'))
        IntimidatingPresence=[Decennium.Foundation.IntimidatingPresenceRequest]::new([string[]]@('target.b','target.a'))
        HealingRite=[Decennium.Foundation.HealingRiteRequest]::new('Poisoned')
        SpellCast=[Decennium.Foundation.SpellCastRequest]::new('spell','focus',$true,$true)
        Guidance=[Decennium.Foundation.GuidanceChoice]::new('effect')
        SanctuaryResponse=[Decennium.Foundation.SanctuaryResponseRequest]::new('Retarget','target')
        DivineInvocation=[Decennium.Foundation.DivineInvocationRequest]::new([string[]]@('target.b','target.a'),'target.b','Frightened')
        Consecrate=[Decennium.Foundation.ConsecrateRequest]::new(-2,3)
    }
    foreach ($entry in $payloads.GetEnumerator()) {
        $base=[Decennium.Foundation.Command]::new(('transport.'+$entry.Key),'actor',7,'Interact','target',3,4)
        $wire=CommandWire $base
        $wire[$entry.Key]=((Json $entry.Value) | ConvertFrom-Json -AsHashtable)
        $restored=Read-ConsoleValueV1 $wire ([Decennium.Foundation.Command])
        $actual=if ($entry.Key -ceq 'Consecrate') { $restored.GetConsecrateRequest() } else { $restored.($entry.Key) }
        Check ((Json $entry.Value) -ceq (Json $actual)) ('Payload changed: '+$entry.Key)
        RoundTrip $restored
    }
    foreach ($advance in @(
        [Decennium.Foundation.CharacterAdvancementRequest]::new('feature.a','feature.b'),
        [Decennium.Foundation.CharacterAdvancementRequest]::new([string[]]@('feature.a')),
        [Decennium.Foundation.CharacterAdvancementRequest]::new([string[]]@()),
        [Decennium.Foundation.CharacterAdvancementRequest]::new([string[]]@('feature.a'),[Decennium.Foundation.CharacterAbility[]]@('Wisdom'),'feat'),
        [Decennium.Foundation.CharacterAdvancementRequest]::new([string[]]@('feature.a'),'path','spell')
    )) {
        $command=[Decennium.Foundation.Command]::new('transport.advance','actor',7,'AdvanceCharacterLevel','',0,0,$null,$null,$advance)
        RoundTrip $command
    }
}

Case 'formatting_fault_preserves_commit_without_second_dispatch' {
    $script:session=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Start()
    $command=[Decennium.Foundation.Command]::new('format.fault','TEST_ONLY.actor',0,'BeginWorldStep','walk',1,0)
    $request=@{op='submit-v1';seat='Player';command=(CommandWire $command)}
    function ConvertTo-ConsoleValueV1($value) { throw 'Controlled formatting fault.' }
    $response=(Wire $request) | ConvertFrom-Json -AsHashtable
    Check ($response.Disposition -ceq 'Committed' -and $response.Legacy.Response -ceq 'Committed') 'Formatting failure hid committed outcome.'
    Check ($response.DetailAvailability -ceq 'ProjectionUnavailable' -and $response.MatchingReceiptRevision -eq 1) 'Formatting fallback lost safe receipt metadata.'
    Check ($session.View('Player').Revision -eq 1) 'Formatting failure caused another dispatch.'
    $repeat=(Wire $request) | ConvertFrom-Json -AsHashtable
    Check ($repeat.Disposition -ceq 'Duplicate' -and $session.View('Player').Revision -eq 1) 'Formatting fallback broke idempotency.'
}

Case 'jsonl_launcher_matches_typed_commands_and_legacy_save' {
    $typed=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Start()
    $step=[Decennium.Foundation.Command]::new('file.step','TEST_ONLY.actor',0,'BeginWorldStep','walk',1,0)
    $clock=[Decennium.Foundation.Command]::new('file.clock','TEST_ONLY.actor',1,'AdvanceClock','',2,1)
    $save=Join-Path $ResultsRoot 'jsonl-after.ddsave'; $typedSave=Join-Path $ResultsRoot 'jsonl-typed-after.ddsave'
    $inputFile=Join-Path $ResultsRoot 'requests.jsonl'
    $lines=@(
        (@{op='submit-v1';seat='Player';command=(CommandWire $step)} | ConvertTo-Json -Depth 64 -Compress),
        (@{op='submit-session-v1';command=(CommandWire $clock)} | ConvertTo-Json -Depth 64 -Compress),
        (@{op='save';path=$save} | ConvertTo-Json -Compress)
    )
    [IO.File]::WriteAllLines($inputFile,$lines)
    $output=@(& (Join-Path $PSScriptRoot 'Open-ConnectedExpedition.ps1') -AssemblyRoot $AssemblyRoot -InputPath $inputFile)
    [IO.File]::WriteAllLines((Join-Path $ResultsRoot 'responses.jsonl'),[string[]]$output)
    Check ($output.Count -eq 3) 'JSONL launcher did not emit one response per request.'
    EqualJson ($typed.SubmitCommandV1('Player',$step)) $output[0] 'JSONL seat response differs.'
    EqualJson ($typed.SubmitSessionCommandV1($clock)) $output[1] 'JSONL operator response differs.'
    Check (($output[2] | ConvertFrom-Json).Response -ceq 'Saved') 'Legacy save route changed.'
    $typed.Save($typedSave)
    Check ((Get-FileHash $save).Hash -ceq (Get-FileHash $typedSave).Hash) 'JSONL replay canonical state differs.'
}

Case 'transport_rejects_coercion_and_authority_without_mutation' {
    $before=Join-Path $ResultsRoot 'invalid-before.ddsave'; $after=Join-Path $ResultsRoot 'invalid-after.ddsave'
    $session.Save($before)
    foreach ($request in @(
        @{op='auto-v1';authority=@{Principal='TEST_ONLY.host'}},
        @{op='describe-v1';seat='Player';actor='TEST_ONLY.actor';expectedObservationRevision=2.5},
        @{op='describe-v1';seat=0;actor='TEST_ONLY.actor';expectedObservationRevision=2},
        @{op='describe-v1';seat='Player';actor='TEST_ONLY.actor'},
        @{op='submit-v1';seat='Player';command=@{Kind='BeginWorldStep'}},
        @{op='unknown-v1'}
    )) { Check ((Wire $request) -ceq '{"Response":"Unavailable"}') 'Malformed request was not bounded.' }
    $session.Save($after)
    Check ((Get-FileHash $before).Hash -ceq (Get-FileHash $after).Hash) 'Malformed input mutated state.'
}

$report=@{sourceCommit=(& git rev-parse HEAD);cases=$cases.ToArray();assertions=$script:assertions;
    fullQualification=$false;assemblyRoot=[IO.Path]::GetFullPath($AssemblyRoot);
    binaries=@(Get-ChildItem -LiteralPath $AssemblyRoot -Filter '*.dll' | ForEach-Object { @{name=$_.Name;sha256=(Get-FileHash $_.FullName).Hash.ToLowerInvariant()} });
    scripts=@('Open-ConnectedExpedition.ps1','ConnectedExpeditionV1.ps1','Test-ConnectedExpeditionV1.ps1') | ForEach-Object { @{path=('engine/tools/'+$_);sha256=(Get-FileHash (Join-Path $PSScriptRoot $_)).Hash.ToLowerInvariant()} }}
$report | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $ResultsRoot 'results.json')
$cases | ForEach-Object { '{0}: {1}' -f $_.status,$_.name }
if (@($cases | Where-Object status -eq 'FAIL').Count) { exit 1 }
