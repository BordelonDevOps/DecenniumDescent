$ErrorActionPreference='Stop'
$build=Join-Path $PSScriptRoot 'run-20261204T071617605Z-1dcdaf37'
$binaries=@()
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')) {
    $path=Join-Path $build ('Decennium.Foundation.'+$name+'.dll')
    $binaries+=@{path=[IO.Path]::GetFileName($path);sha256=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant()}
    Add-Type -Path $path
}
$type=[Decennium.Foundation.Tests.FoundationCases]
$flags=[Reflection.BindingFlags]'Static,NonPublic'
function Invoke-Test([string]$name,[object[]]$arguments) { $type.GetMethod($name,$flags).Invoke($null,$arguments) }
$seed=Invoke-Test 'CampPoisonCriticalSeed' @($false,$false)
$sim=Invoke-Test 'CampPoisonEnemyReady' @([uint32]$seed)
$coat=Invoke-Test 'CampPoisonCoat' @($sim,'poison.venombite',$null)
Invoke-Test 'CampPoisonCommit' @($sim,$coat,$null,$null)
$enemy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::Enemies[1]
$command=Invoke-Test 'CampPoisonAttack' @($sim,$enemy,$false,'')
$rows=@()
foreach($kind in @('bareCreatureDeclaration','owningConditionJournal')) {
    $candidate=$sim.Capture()
    $actual=@($candidate.Creatures|Where-Object ActorId -eq $enemy)[0]
    if($kind -eq 'bareCreatureDeclaration') {
        $replacement=[Decennium.Foundation.CreatureActorRecord]::new($actual.ActorId,$actual.SourceId,$actual.SourceRevision,$actual.SourcePath,$actual.SourceSha256,
            $actual.Abilities,$actual.ArmorClass,$actual.MaximumHp,$actual.WalkingSpeed,$actual.ClassificationKnown,$actual.Types,$actual.LivingRecipient,
            $actual.DamageResistances,$actual.DamageImmunities,[string[]]@('Poisoned'))
        $candidate.Creatures=[Decennium.Foundation.CreatureActorRecord[]]@($candidate.Creatures|ForEach-Object {if($_.ActorId -eq $enemy){$replacement}else{$_}})
    } else {
        $journal=@($candidate.Conditions|Where-Object Target -eq $enemy)[0]
        $history=[Decennium.Foundation.Laboratory.ConditionHistory]::Restore($journal)
        $at=[Decennium.Foundation.ConditionStamp]::new($candidate.RuleClock)
        if(-not $history.Journal.Now.Equals($at)) {$history=$history.Append([Decennium.Foundation.ConditionOperation]::Advance('mechanical.immune.sync',$at)).State}
        $immunity=[Decennium.Foundation.ConditionImmunityData]::new('mechanical.immune','TEST_ONLY.mechanical-owner','TEST_ONLY.mechanical-source',[string[]]@('Poisoned'),$null,'mechanical-end')
        $history=$history.Append([Decennium.Foundation.ConditionOperation]::Grant('mechanical.immune.grant',$at,$immunity)).State
        $candidate.Conditions=[Decennium.Foundation.ConditionJournal[]]@($candidate.Conditions|ForEach-Object {if($_.Target -eq $enemy){$history.Journal}else{$_}})
    }
    $immune=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::ConditionsFor($candidate,$enemy).ImmuneTo([Decennium.Foundation.Laboratory.ConditionKind]::Poisoned)
    $result=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreatePoisonPolicy([uint32]$seed).Resolve($candidate,$command)
    $save=$candidate.SourcePoison.Saves[0];$app=$candidate.SourcePoison.Applications[0]
    $rows+=@{inputKind=$kind;mechanicalOnly=$true;resolution=$result;owningImmuneBefore=$immune;saveSuccess=$save.Success;words=$save.WordsConsumed;
        normalComponentId=$app.NormalComponentId;normalPrevention=$app.NormalPrevention;criticalComponentId=$app.CriticalComponentId;
        poisoned=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::ConditionsFor($candidate,$enemy).View().Has([Decennium.Foundation.Laboratory.ConditionKind]::Poisoned)}
}
$report=[ordered]@{diagnosticOnly=$true;buildDirectory=$build;seed=$seed;binaryHashes=$binaries;noSourceChanges=$true;fullCampaignRestoreClaimed=$false;controls=$rows}
$json=$report|ConvertTo-Json -Depth 10
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'immunity-candidate04-diagnostic.json'),$json,[Text.UTF8Encoding]::new($false))
$json
