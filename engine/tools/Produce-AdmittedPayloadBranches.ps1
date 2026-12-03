param([Parameter(Mandatory)][string]$AssemblyRoot,[Parameter(Mandatory)][string]$ResultsRoot,[string]$RouteFilter='.*')
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
if(Test-Path -LiteralPath $ResultsRoot){throw 'Use a fresh payload producer directory.'}
$ResultsRoot=[IO.Path]::GetFullPath($ResultsRoot);$null=New-Item -ItemType Directory -Path $ResultsRoot
Copy-Item -LiteralPath $PSCommandPath -Destination $ResultsRoot
$empty=Join-Path $ResultsRoot 'empty.jsonl';[IO.File]::WriteAllText($empty,'')
. (Join-Path $PSScriptRoot 'Open-ConnectedExpedition.ps1') -AssemblyRoot $AssemblyRoot -InputPath $empty
. (Join-Path $PSScriptRoot 'AdmittedQualificationCommands.ps1')
$field=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession].GetField('simulation',[Reflection.BindingFlags]'Instance,NonPublic')
$codec=[Decennium.Foundation.SnapshotCodec]::new();$inputs=[Collections.Generic.List[object]]::new()
function Require($ok,$why){if(!$ok){throw $why}}
function Digest($path){(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant()}
function State {($field.GetValue($session)).Capture()}
function EqualBytes($a,$b){[Linq.Enumerable]::SequenceEqual[byte]($a,$b)}
function WriteJson($value,$path){ConvertTo-Json -InputObject $value -Depth 32 -EnumsAsStrings|Set-Content -LiteralPath $path -Encoding utf8}
function Point([string]$name){
    $path=Join-Path $branch ($name+'.ddsave');$session.Save($path)
    $session.Restore($path)
    Require (EqualBytes ([IO.File]::ReadAllBytes($path)) ($codec.Encode((State)))) 'Strict restore changed produced checkpoint.'
    $checkpoints.Add($path)
}
function SubmitOriginal($c,$r){
    if($r.Principal-eq'TEST_ONLY.session-operator'){return $session.SubmitSessionCommand($c)}
    if(($c.Actor-eq'TEST_ONLY.later-defender'-and$r.Principal-eq'TEST_ONLY.tac10-later-defender.v1'-and$c.Id-cmatch'^tac10\.[0-9a-f]{64}$')-or
       ($c.Actor-eq'TEST_ONLY.ferry-wraith'-and$r.Principal-eq'TEST_ONLY.ferry-controller'-and$c.Id-cmatch'^ferry\.[0-9a-f]{64}$')){return $session.AdvanceAutomaticDefender()}
    if($c.Kind-eq'UseIntimidatingPresence'-and$c.Actor-eq'TEST_ONLY.later-defender'){return $session.SubmitDefenderIntimidatingPresence([Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority(),$c)}
    if($c.Kind-eq'RespondSanctuary'-and$r.Principal-eq'TEST_ONLY.tac10-later-defender.v1'){return $session.SubmitDefenderSanctuary([Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority(),$c)}
    $seat=switch($c.Actor){'TEST_ONLY.third-combatant'{'FirstOpponent'};'TEST_ONLY.recovery-defender'{'RecoveryOpponent'};'TEST_ONLY.ferry-wraith'{'FerryOpponent'};default{'Player'}}
    $session.Submit($seat,$c)
}
function ReplayPrefix($source,[long]$through){
    foreach($r in $source.Receipts|Where-Object Revision -le $through){
        $c=[Decennium.Foundation.CommandHistory]::Read($r);$result=SubmitOriginal $c $r
        Require ($result.Response-eq'Committed') "Original prefix rejected $($r.Id): $($result.Response)"
        $actual=(State).Receipts[-1]
        Require ($actual.Revision-eq$r.Revision-and$actual.Id-ceq$r.Id-and$actual.Principal-ceq$r.Principal-and$actual.Fingerprint-ceq$r.Fingerprint) "Original receipt diverged: $($r.Id)"
        if($r.Revision%50-eq0){Write-Output "$($row.id): original prefix r$($r.Revision)"}
    }
    Require ((State).Revision-eq$through) 'Original prefix revision differs.'
    WriteJson @((State).Receipts) (Join-Path $branch 'prefix-receipts.json')
    Point 'prefix'
}
function Retry($c,[string]$seat){
    $bytes=$codec.Encode((State));$response=$session.Submit($seat,$c)
    Require ($response.Response-eq'Duplicate'-and(EqualBytes $bytes ($codec.Encode((State))))) 'Exact source extension retry changed state.'
    $retryRows.Add(@{id=$c.Id;response='Duplicate';revision=(State).Revision;unchangedBytes=$true})
}
function Commit($c,[string]$seat='Player'){
    $bytes=$codec.Encode((State));$query=$session.QueryCastingCommand($seat,$c)
    Require (EqualBytes $bytes ($codec.Encode((State)))) 'Native source query changed state.'
    $response=$session.Submit($seat,$c)
    WriteJson @{command=$c;query=$query;response=$response} (Join-Path $branch ($c.Id+'.json'))
    Require ($response.Response-eq'Committed') "Source payload rejected $($c.Id): $($response.Response) / $($query.Code)"
    Point ('r'+(State).Revision.ToString('D3'));Retry $c $seat
}
$archive='docs/unity/evidence/2026-11-16-tac10-ferry-wraith-runtime/lifecycle-checkpoint/lifecycle.zip'
$clawPlan='engine/artifacts/admitted-command-surface/final02/additional-physical-plans01/physical-knockout-knockout-continued.json'
$invocationPlan='engine/artifacts/admitted-command-surface/final02/branch-plans04/magic-15.json'
$sourcePins=@($archive,$clawPlan,$invocationPlan,'docs/unity/evidence/2026-11-16-tac10-ferry-wraith-runtime/support/Probe-FerryCreatureKnockout.ps1',
    'engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs','engine/com.decennium.foundation/Laboratory/Model/SharedDivineInvocation.cs',
    'engine/com.decennium.foundation/Runtime/Core/DivineInvocationRecords.cs','engine/tools/AdmittedQualificationCommands.ps1'|ForEach-Object{@{path=$_;sha256=Digest $_}})
WriteJson $sourcePins (Join-Path $ResultsRoot 'source-pins.json')
$rows=@(
    @{id='payload-club-automatic-knockout';factory='StartWithFerryWraith';routeIds=@('FERRY','FERRY_KO','MELEE:AttackClub.KnockOutIfEligible');sourceCase='Probe-FerryCreatureKnockout genuine source-creature knockout'},
    @{id='payload-club-ask';factory='StartWithFerryWraith';routeIds=@('FERRY','FERRY_KO','MELEE:AttackClub.AskIfEligible');sourceCase='Probe-FerryCreatureKnockout exact revision436 prefix, permitted AskIfEligible payload'},
    @{id='payload-claw-automatic-knockout';factory='StartWithFerryWraith';routeIds=@('FERRY','FERRY_KO','MELEE:AttackCreatureFeature.KnockOutIfEligible');sourceCase='int05_knockout_facts_genuine_choices_original_history_restore exact revision392 prefix'},
    @{id='payload-invocation-hero-only';factory='StartWithBishopEntry';routeIds=@('M-BISHOP');sourceCase='chr03_bishop_connected_earned_funded_cure_aura_dispel_continue exact revision311 prefix'}
)|Where-Object{$_.id-match$RouteFilter}
try{
    Require ($rows.Count-gt0) 'No registered payload routes selected.'
    foreach($row in $rows){
        $branch=Join-Path $ResultsRoot $row.id;$null=New-Item -ItemType Directory -Path $branch
        $checkpoints=[Collections.Generic.List[string]]::new();$retryRows=[Collections.Generic.List[object]]::new()
        $session=New-QualificationSession $row.factory
        if($row.id-like'payload-club-*'){
            Require ((Digest $archive)-ceq'a23eabaaab3a1e84803098898c7f541f1d5a012077f622e31232fb2557cfd362') 'Source archive differs.'
            $zip=[IO.Compression.ZipFile]::OpenRead([IO.Path]::GetFullPath($archive))
            try{
                foreach($pair in @(@('creature/before-lawful-knockout.ddsave','original-prefix.ddsave'),@('creature/actual-stable-next-start.ddsave','original-final.ddsave'))){
                    $entry=$zip.GetEntry($pair[0]);Require ($null-ne$entry) 'Missing exact source member.'
                    [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,(Join-Path $branch $pair[1]),$false)
                }
            }finally{$zip.Dispose()}
            $sourcePath=Join-Path $branch 'original-final.ddsave';$source=$codec.Decode([IO.File]::ReadAllBytes($sourcePath))
            $prefixPath=Join-Path $branch 'original-prefix.ddsave'
            Require ((Digest $prefixPath)-ceq'cc37f97b7038d3e90bbb76d61a1a3b0ff28fa3fe274875d30d8821e57091e1dc') 'Original prefix member differs.'
            Require ((Digest $sourcePath)-ceq'3e08470323e87673b8846d9e091b6546e71272ab4139b9566577a1a793e9d1de') 'Original endpoint member differs.'
            ReplayPrefix $source 436
            Require (EqualBytes ($codec.Encode((State))) ([IO.File]::ReadAllBytes($prefixPath))) 'Fresh factory prefix differs from canonical archive.'
            $before=State
            if($row.id-eq'payload-club-automatic-knockout'){
                foreach($r in $source.Receipts|Where-Object Revision -gt 436){
                    $c=[Decennium.Foundation.CommandHistory]::Read($r);Commit $c
                    Require ($c.MatchesReceipt($r)) 'Original KO continuation receipt differs.'
                }
                Require (EqualBytes ($codec.Encode((State))) ([IO.File]::ReadAllBytes($sourcePath))) 'Original automatic KO final bytes differ.'
                $attack=@((State).MeleeAttacks|Where-Object Revision -eq 437)[0]
                $life=@((State).Lives|Where-Object ActorId -eq 'TEST_ONLY.ferry-wraith')[0]
                Require ($attack.Instruction-eq'KnockOutIfEligible'-and!$attack.Pending-and$attack.Damage.StableD4-ge1-and$life.Hp-eq0-and$life.Stable-and!$life.Dead-and!$life.UsesDeathSaves) 'Original Club knockout result diverged.'
            }else{
                $c=[Decennium.Foundation.Command]::new('int05.payload.club.ask','TEST_ONLY.actor',$before.Revision,'AttackClub','TEST_ONLY.ferry-wraith',0,0,$null,
                    [Decennium.Foundation.CombatRequest]::new($before.Encounter.CurrentTurnId,'TEST_ONLY.actor-club',0,'AskIfEligible',$false,'KeepExisting'))
                Commit $c
                $pending=@((State).MeleeAttacks|Where-Object Pending);Require ($pending.Count-eq1-and$pending[0].Instruction-eq'AskIfEligible'-and!$pending[0].Opportunity) 'Regular Club Ask did not produce its genuine pending choice.'
                $complete=[Decennium.Foundation.Command]::new('int05.payload.club.ask.decline','TEST_ONLY.actor',(State).Revision,'ResolveKnockout',$pending[0].Id,0,0,$null,
                    [Decennium.Foundation.CombatRequest]::new((State).Encounter.CurrentTurnId,'',0,'OrdinaryOutcome',$false))
                Commit $complete
                $attack=@((State).MeleeAttacks|Where-Object Id -eq $pending[0].Id)[0]
                Require (!$attack.Pending-and$attack.ResolvedRevision-eq(State).Revision-and$attack.Damage.StableD4-eq0) 'Declined regular Club choice did not settle its retained actual attack.'
                Retry $c 'Player'
            }
            WriteJson @{attack=$attack;targetLife=@((State).Lives|Where-Object ActorId -eq 'TEST_ONLY.ferry-wraith')[0];actualNativeOutcomeOnly=$true} (Join-Path $branch 'outcome.json')
        }elseif($row.id-eq'payload-claw-automatic-knockout'){
            $plan=Get-Content -LiteralPath $clawPlan -Raw|ConvertFrom-Json -AsHashtable
            $sourcePath=$plan.originalSave;$source=$codec.Decode([IO.File]::ReadAllBytes($sourcePath))
            $original=@($plan.orderedCommands|Where-Object id -eq 'ferry.Knockout.claw.392')[0].command
            Require ($original.Kind-eq'AttackCreatureFeature'-and$original.Combat.Knockout-eq'AskIfEligible'-and$original.ExpectedRevision-eq392) 'Exact fatal Claw source is absent.'
            ReplayPrefix $source $original.ExpectedRevision
            $original.Id='int05.payload.claw.automatic-knockout';$original.Combat.Knockout='KnockOutIfEligible'
            $c=New-QualificationCommand $original;Commit $c 'FerryOpponent'
            $attack=@((State).MeleeAttacks|Where-Object Revision -eq (State).Revision)[0]
            $life=@((State).Lives|Where-Object ActorId -eq $c.Target)[0]
            Require ($attack.Instruction-eq'KnockOutIfEligible'-and!$attack.Pending-and!$attack.Opportunity-and$attack.Damage.StableD4-ge1-and$life.Hp-eq0-and$life.Stable-and!$life.Dead) 'Direct Claw instruction did not resolve actual eligible knockout.'
            Require ((State).Revision-eq393-and$attack.ResolvedRevision-eq393) 'Implicit Claw fabricated an extra resolution receipt.'
            WriteJson @{attack=$attack;targetLife=$life;originalCommandId='ferry.Knockout.claw.392';originalInstruction='AskIfEligible';actualNativeOutcomeOnly=$true} (Join-Path $branch 'outcome.json')
        }else{
            $plan=Get-Content -LiteralPath $invocationPlan -Raw|ConvertFrom-Json -AsHashtable
            Require ($plan.factory-ceq$row.factory) 'Invocation original factory differs.'
            $sourcePath=$plan.originalSave;$source=$codec.Decode([IO.File]::ReadAllBytes($sourcePath))
            $original=@($plan.orderedCommands|Where-Object id -eq 'bishop.typed.campaign.81')[0].command
            Require ($original.ExpectedRevision-eq311-and$original.DivineInvocation.TargetIds.Count-eq2-and$original.DivineInvocation.CureTargetId-eq'TEST_ONLY.actor') 'Exact Invocation source differs.'
            ReplayPrefix $source $original.ExpectedRevision
            $original.Id='int05.payload.invocation.hero-only';$original.DivineInvocation.TargetIds=@('TEST_ONLY.actor')
            $c=New-QualificationCommand $original;Commit $c
            $use=@((State).BishopEntry.Invocations|Where-Object CommandId -eq $c.Id)
            Require ($use.Count-eq1-and$use[0].Recipients.Count-eq1-and$use[0].Recipients[0].TargetId-eq'TEST_ONLY.actor'-and$use[0].RpPaid-eq3-and$use[0].ConvictionPaid-eq2) 'Hero-only Invocation native recipient/cost record differs.'
            Require ($use[0].Choice.CureTargetId-eq'TEST_ONLY.actor'-and$use[0].Choice.CurePreference-eq'Frightened') 'Invocation changed the source cure choice.'
            WriteJson @{use=$use[0];originalCommandId='bishop.typed.campaign.81';originalRecipients=@('TEST_ONLY.actor','TEST_ONLY.companion');actualNativeOutcomeOnly=$true} (Join-Path $branch 'outcome.json')
        }
        WriteJson $retryRows (Join-Path $branch 'exact-retries.json')
        $final=Join-Path $branch 'final.ddsave';$session.Save($final)
        WriteJson @((State).Receipts) (Join-Path $branch 'final-receipts.json')
        $inputs.Add(@{id=$row.id;routeIds=$row.routeIds;sourceCase=$row.sourceCase;factory=$row.factory;path=$final;sha256=Digest $final;checkpointPaths=$checkpoints.ToArray();sourcePath=$sourcePath;sourceSha256=Digest $sourcePath})
        WriteJson $inputs (Join-Path $ResultsRoot 'inputs.json')
        Write-Output "Produced $($row.id) r$((State).Revision)"
    }
    WriteJson @{status='PASS_SOURCE_PRODUCERS_NOT_FIVE_PATH_QUALIFICATION';count=$inputs.Count;assemblies=@(Get-ChildItem -LiteralPath $AssemblyRoot -Filter '*.dll'|ForEach-Object{@{name=$_.Name;sha256=Digest $_.FullName}})} (Join-Path $ResultsRoot 'results.json')
}catch{
    WriteJson @{status='FAIL';route=$row.id;completed=$inputs.Count;error=$_.Exception.ToString();stack=$_.ScriptStackTrace} (Join-Path $ResultsRoot 'results.json')
    throw
}
