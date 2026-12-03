$ErrorActionPreference='Stop'
$taskRoot=$PSScriptRoot
$frozen=Join-Path $taskRoot 'run-20261203T190819258Z-2d234057'
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')) {
    Add-Type -Path (Join-Path $frozen ('Decennium.Foundation.'+$name+'.dll'))
}
$caseType=[Decennium.Foundation.Tests.FoundationCases]
function Invoke-PrivateCase([string]$Name,[object[]]$Arguments) {
    $method=$caseType.GetMethod($Name,[Reflection.BindingFlags]'NonPublic,Static')
    if($null -eq $method){throw ('Missing helper '+$Name)}
    return $method.Invoke($null,$Arguments)
}
$rows=@()
foreach($natural in @(18,1)) {foreach($hp in @(26,1)) {foreach($sight in @(30,0)) {
    $seed=Invoke-PrivateCase 'SeedForNatural' @([int]$natural)
    $policy=Invoke-PrivateCase 'SoldierFiringPolicy' @([uint32]$seed,[long]$hp,[long]$sight)
    $simulation=Invoke-PrivateCase 'World' @($policy)
    [void](Invoke-PrivateCase 'PrepareSoldierTechniqueTurn' @($simulation))
    $before=$simulation.Capture()
    $command=Invoke-PrivateCase 'SniperCommand' @($simulation)
    [void](Invoke-PrivateCase 'WorldCommit' @($simulation,$command))
    $after=$simulation.Capture()
    $observers=@()
    foreach($observer in @([Decennium.Foundation.Laboratory.TestOnlyPolicy]::CompanionId,[Decennium.Foundation.Laboratory.AdditionalTacticalActor]::Id)) {
        $prior=@($before.ObserverKnowledge | Where-Object { $_.ObserverId -eq $observer -and $_.TargetId -eq $command.Actor })
        $current=@($after.ObserverKnowledge | Where-Object { $_.ObserverId -eq $observer -and $_.TargetId -eq $command.Actor })
        $life=$after.Lives | Where-Object ActorId -eq $observer
        $observers+=@{ observer=$observer; hp=$life.Hp; dead=$life.Dead; before=$prior; after=$current }
    }
    $rows+=@{ requestedNatural=$natural; targetHpBefore=$hp; targetSight=$sight; actualHit=$after.RangedAttacks[0].Attack.Hit;
        revision=$after.Revision; ruleClock=$after.RuleClock; observers=$observers }
}}}
$record=@{ source='Frozen compiled native gameplay reproduction'; frozenDirectory=$frozen;
    assemblies=@(Get-ChildItem -LiteralPath $frozen -Filter '*.dll' | ForEach-Object { @{path=$_.FullName;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash} });
    cases=$rows }
$path=Join-Path $taskRoot 'firing-evidence-reproduction-20261203.json'
$record | ConvertTo-Json -Depth 14 | Set-Content -LiteralPath $path -Encoding utf8
$rows | ForEach-Object { $row=$_; foreach($observer in $row.observers) { [PSCustomObject]@{
    Natural=$row.requestedNatural; TargetHp=$row.targetHpBefore; Sight=$row.targetSight; Hit=$row.actualHit;
    Observer=$observer.observer; HpAfter=$observer.hp; Evidence=($observer.after.Evidence -join ','); Revision=($observer.after.EvidenceRevision -join ',')
} } } | Format-Table -AutoSize
Write-Output $path
