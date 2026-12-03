param([Parameter(Mandatory)][string]$AssemblyRoot,[Parameter(Mandatory)][string]$ResultsRoot,[string]$RouteFilter='.*')
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $ResultsRoot){throw 'Use a fresh source evidence directory.'}
$ResultsRoot=[IO.Path]::GetFullPath($ResultsRoot);$null=New-Item -ItemType Directory -Path $ResultsRoot
$empty=Join-Path $ResultsRoot 'empty.jsonl';[IO.File]::WriteAllText($empty,'')
. (Join-Path $PSScriptRoot 'Open-ConnectedExpedition.ps1') -AssemblyRoot $AssemblyRoot -InputPath $empty -ConnectedWorkControl
. (Join-Path $PSScriptRoot 'AdmittedQualificationCommands.ps1')
. 'docs/unity/evidence/2026-11-23-mgt02-connected-work-control/support/TypedCommand.ps1'
$planPath='docs/unity/evidence/2026-11-23-int05-admitted-command-surface/MANAGEMENT_BRANCH_QUALIFICATION_PLAN.json'
$plan=Get-Content $planPath -Raw|ConvertFrom-Json -AsHashtable
$principal=Get-Content 'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/PRINCIPAL_ROUTE_ALLOCATION.json' -Raw|ConvertFrom-Json -AsHashtable
$sourcePath='engine/artifacts/connected-work-control/five-paths-02/TypedUninterrupted/r244.ddsave'
if((Get-FileHash $sourcePath).Hash.ToLowerInvariant()-cne$principal.predecessorFinalSaveSha256){throw 'Changed original principal source.'}
$original=[Decennium.Foundation.FileSaveStore]::new().Load($sourcePath)
$field=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession].GetField('simulation',[Reflection.BindingFlags]'Instance,NonPublic')
$codec=[Decennium.Foundation.SnapshotCodec]::new()
$inputs=[Collections.Generic.List[object]]::new();$outcomes=[Collections.Generic.List[object]]::new()
function State {($field.GetValue($session)).Capture()}
function Require($condition,$why){if(!$condition){throw $why}}
function SavePoint {$session.Save((Join-Path $branch ('r'+(State).Revision.ToString('D3')+'.ddsave')))}
function Execute($request,[bool]$checkpoint=$true){
    $c=if($request.op-ne'auto'){New-TypedCommand $request}else{$null}
    $r=switch($request.op){
        'auto' {$session.AdvanceAutomaticDefender()}
        'clock' {$session.SubmitSessionCommand($c)}
        'close' {$session.SubmitSessionCommand($c)}
        'defender-presence' {$session.SubmitDefenderIntimidatingPresence([Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority(),$c)}
        'defender-sanctuary' {$session.SubmitDefenderSanctuary([Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority(),$c)}
        default {$session.Submit($request.seat,$c)}
    }
    Require ($r.Response-eq'Committed') "Genuine source command failed: $($request.id) / $($r.Response)"
    if($checkpoint){SavePoint}
}
function Clock([int]$amount,[int]$denominator=1){
    Execute @{op='clock';seat='Player';id=('int05.branch.clock.'+(State).Revision);actor='TEST_ONLY.actor';revision=(State).Revision;kind='AdvanceClock';target='';x=$amount;y=$denominator}
}
function Quality([int]$choice){
    $s=State;Require ($s.ManufacturingOrders.Count-eq1-and$s.ManufacturingOrders[0].Status-eq'AwaitingChoice') 'Actual quality choice was not generated.'
    Execute @{op='submit';seat='Player';id=('int05.branch.quality.'+$s.Revision);actor='TEST_ONLY.companion';revision=$s.Revision;kind='ResolveManufacturingQuality';target=$s.ManufacturingOrders[0].Id;x=$choice;y=0}
}
$selected=@($plan.routes|Where-Object{$_.id-in@('MW-FillCancelPaused','MW-ManufacturingCompletedPhasePause','MW-MiningFiniteChoices','MW-QualityContinuation','MW-QualityUnfunded')-and$_.id-match$RouteFilter})
$expectedCount=($selected|ForEach-Object {if($_.id-eq'MW-MiningFiniteChoices'){$_.independentCommandVectors.Count}else{1}}|Measure-Object -Sum).Sum
Require ($expectedCount-gt0) 'Empty management route selection.'
try{
 foreach($route in $selected){
  $variants=if($route.id-eq'MW-MiningFiniteChoices'){@($route.independentCommandVectors)}else{@{sourceRoute=$route.id}}
  $variant=0
  foreach($vector in $variants){
    if($route.id-ne'MW-MiningFiniteChoices'){$vector=$null}
    $id=$route.id+$(if($null-ne$vector){'-'+$variant}else{''});$variant++
    $branch=Join-Path $ResultsRoot $id;$null=New-Item -ItemType Directory -Path $branch
    $session=New-QualificationSession 'StartWithConnectedWorkControl'
    foreach($r in ($principal.orderedCommands|Select-Object -First $route.completePrefix.firstCommands)){
        Execute $r $false
        $actual=(State).Receipts[-1];$expected=$original.Receipts[$actual.Revision-1]
        Require ($actual.Id-ceq$expected.Id-and$actual.Principal-ceq$expected.Principal-and$actual.Fingerprint-ceq$expected.Fingerprint) 'Original prefix receipt mismatch.'
    }
    SavePoint;$before=State
    foreach($r in @($route.commands)+@($route.commandsOverride)+@($route.prefixReplacement)){if($null-ne$r){Execute $r}}
    switch($route.id){
        'MW-FillCancelPaused' {
            $after=State;$old=@($before.WaterFills|Where-Object Pending)[0];$new=@($after.WaterFills|Where-Object Id -eq $old.Id)[0]
            Require ($old.Progress.Equals([Decennium.Foundation.RuleTime]::new(3,2))-and$new.Progress.Equals($old.Progress)-and$new.Status-eq'Cancelled') 'Cancelled fill lost genuine fractional progress.'
            Require ($after.RuleClock.Equals($before.RuleClock)-and$after.RandomState-eq$before.RandomState) 'Cancellation advanced clock/RNG.'
            foreach($lot in $before.Work.Lots){$now=@($after.Work.Lots|Where-Object Id -eq $lot.Id)[0];Require ($now.Amount.Equals($lot.Amount)) 'Cancellation moved inventory.'}
            Require (@($after.Work.Reservations|Where-Object{$_.JobId-eq$old.Id-and$_.RemainingAmount.Numerator-gt0}).Count-eq0) 'Cancellation retained a source claim.'
        }
        'MW-ManufacturingCompletedPhasePause' {
            $paused=[Decennium.Foundation.FileSaveStore]::new().Load((Join-Path $branch 'r107.ddsave'))
            Require ($paused.ManufacturingOrders[0].Work.Retained.Equals([Decennium.Foundation.RuleTime]::new(900))-and$paused.ManufacturingOrders[0].Work.Labor.Equals([Decennium.Foundation.RuleTime]::new(1801,2))) 'Pause changed completed-phase retention or actual labor.'
            Require ((State).ManufacturingOrders[0].StabilizedAt.Equals($before.ManufacturingOrders[0].StabilizedAt)) 'Pause reset specimen stabilization.'
        }
        'MW-MiningFiniteChoices' {
            Execute $vector;$started=State;$attempt=$started.MiningAttempts[0]
            Require ($started.RandomState-eq$before.RandomState-and$null-eq$attempt.CommittedAt) 'Mining start rolled or committed extraction.'
            Clock $attempt.SetupSeconds;$setup=State
            Require ($null-eq$setup.MiningAttempts[0].CommittedAt-and$setup.RandomState-eq$before.RandomState) 'Exact setup endpoint committed extraction or rolled.'
            Clock ($attempt.DurationSeconds-$attempt.SetupSeconds)
            $resolved=(State).MiningAttempts[0]
            Require ($null-ne$resolved.CommittedAt-and$null-ne$resolved.ResolvedAt) 'Actual mining duration did not resolve selected extraction.'
        }
        'MW-QualityContinuation' {
            $pending=State
            Require ($pending.ManufacturingOrders[0].Status-eq'AwaitingChoice'-and$null-ne$pending.ManufacturingAdvance) 'No genuine suspended quality continuation.'
            $expectedStop=[Decennium.Foundation.RuleTime]::new(($before.RuleClock.Numerator+13500*$before.RuleClock.Denominator),$before.RuleClock.Denominator)
            $expectedTarget=[Decennium.Foundation.RuleTime]::new(($before.RuleClock.Numerator+13501*$before.RuleClock.Denominator),$before.RuleClock.Denominator)
            Require ($pending.RuleClock.Equals($expectedStop)-and$pending.ManufacturingAdvance.Target.Equals($expectedTarget)) 'Suspended target lost exact extra second.'
            $target=$pending.ManufacturingAdvance.Target;Quality 1
            Require ((State).RuleClock.Equals($target)-and$null-eq(State).ManufacturingAdvance) 'Quality settlement failed to finish the original target once.'
        }
        'MW-QualityUnfunded' {
            $pending=State;Require ($pending.ManufacturingOrders[0].ExtraVials-eq0-and$pending.ManufacturingOrders[0].Status-eq'AwaitingChoice') 'No genuine unfunded pending quality.'
            $bad=[Decennium.Foundation.Command]::new('int05.branch.unfunded.denial','TEST_ONLY.companion',$pending.Revision,'ResolveManufacturingQuality',$pending.ManufacturingOrders[0].Id,1,0)
            $bytes=$codec.Encode($pending);$query=$session.QueryCommand('Player',$bad);$denied=$session.Submit('Player',$bad)
            Require ($query.Code-eq'ManufacturingFullYieldUnavailable'-and$denied.Response-eq'Unavailable'-and[Linq.Enumerable]::SequenceEqual[byte]($bytes,$codec.Encode((State)))) 'Unfunded FullYield denial or atomicity changed.'
            Quality 2;$after=State
            Require ($after.AlchemyDoses.Length-eq5-and@($after.AlchemyDoses|Where-Object Hp -ne 2).Count-eq0) 'Unfunded Durability settlement changed native output.'
        }
    }
    $final=Join-Path $branch 'final.ddsave';$session.Save($final)
    $inputs.Add(@{id=$id;routeIds=@($route.id);sourceCase=$route.sourceCase;factory='StartWithConnectedWorkControl';path=$final;sha256=(Get-FileHash $final).Hash.ToLowerInvariant();checkpointPaths=@(Get-ChildItem $branch -Filter 'r*.ddsave'|ForEach-Object FullName)})
    $outcomes.Add(@{id=$id;status='PASS_SOURCE_PRODUCER_NOT_FIVE_PATH_QUALIFICATION';revision=(State).Revision;sourcePlanSha256=(Get-FileHash $planPath).Hash;assertions='Exact approved branch invariants checked against actual source execution.'})
    $inputs|ConvertTo-Json -Depth 8|Set-Content (Join-Path $ResultsRoot 'inputs.json') -Encoding utf8
    $outcomes|ConvertTo-Json -Depth 8|Set-Content (Join-Path $ResultsRoot 'outcomes.json') -Encoding utf8
    Write-Output "Produced $id r$((State).Revision)"
  }
 }
 Require ($inputs.Count-eq$expectedCount) 'Incomplete allocated source branch production.'
 @{status='PASS';branches=$inputs.Count;expected=$expectedCount;routeFilter=$RouteFilter;assemblies=@(Get-ChildItem $AssemblyRoot -Filter '*.dll'|ForEach-Object{@{name=$_.Name;sha256=(Get-FileHash $_.FullName).Hash}})}|ConvertTo-Json -Depth 6|Set-Content (Join-Path $ResultsRoot 'results.json') -Encoding utf8
}catch{
 @{status='FAIL';completed=$inputs.Count;route=$id;error=$_.Exception.ToString();stack=$_.ScriptStackTrace}|ConvertTo-Json -Depth 6|Set-Content (Join-Path $ResultsRoot 'results.json') -Encoding utf8
 throw
}
