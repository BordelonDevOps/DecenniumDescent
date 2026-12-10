param(
    [string]$BuildDirectory=(Join-Path $PSScriptRoot 'run-20261210T150902236Z-b075e4a6'),
    [string]$InputSave='',
    [string]$OutputDirectory=''
)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
if((Split-Path $build -Leaf) -ne 'run-20261210T150902236Z-b075e4a6'){throw 'This reviewed harness binds the exact corrected frozen build.'}
if(!$InputSave){$InputSave=Join-Path $build 'focused-20261210T151052135Z/saves/campfire_overwatch_bloodleech_family_and_medicine/campfire-overwatch-two-bleed-families.ddsave'}
$inputPath=(Resolve-Path -LiteralPath $InputSave).Path
if(!$OutputDirectory){$OutputDirectory=Join-Path $build 'ow-cure-01-component-controls'}
$out=[IO.Path]::GetFullPath($OutputDirectory)
[IO.Directory]::CreateDirectory($out)|Out-Null
$repo=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../..')).Path
function FileFact([string]$Path){
    $p=(Resolve-Path -LiteralPath $Path).Path
    [ordered]@{path=$p;rawSha256=(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant();bytes=(Get-Item -LiteralPath $p).Length}
}
function ArtifactFact([string]$Path){
    $fact=FileFact $Path
    $relative=[IO.Path]::GetRelativePath($PSScriptRoot,$fact.path).Replace('\','/')
    [ordered]@{path=$relative;sha256=$fact.rawSha256;rawSha256=$fact.rawSha256;bytes=$fact.bytes}
}
function Require([bool]$Value,[string]$Message){if(!$Value){throw $Message}}
function JsonText($Value){ConvertTo-Json -InputObject $Value -Depth 15 -Compress}
function WriteJson([string]$Name,$Value){
    $p=Join-Path $out $Name
    [IO.File]::WriteAllText($p,((ConvertTo-Json -InputObject $Value -Depth 15)+"`n"),[Text.UTF8Encoding]::new($false))
    ArtifactFact $p
}
$binaries=@()
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){
    $p=Join-Path $build ('Decennium.Foundation.'+$name+'.dll')
    $binaries+=FileFact $p
    Add-Type -Path $p
}
$cases=[Decennium.Foundation.Tests.FoundationCases]
$lab=[Decennium.Foundation.Laboratory.CampfireSourceScenario].Assembly
$mercyType=$lab.GetType('Decennium.Foundation.Laboratory.SourceMercyRules',$true)
$cureType=$lab.GetType('Decennium.Foundation.Laboratory.SourceOverwatchRules',$true)
$flags=[Reflection.BindingFlags]'NonPublic,Static'
function CallStatic([type]$Type,[string]$Name,[object[]]$Arguments){
    $method=$Type.GetMethod($Name,$flags)
    if(!$method){throw "Missing exact component seam $($Type.FullName).$Name"}
    $method.Invoke($null,$Arguments)
}
$sourcePaths=@(
    'engine/com.decennium.foundation/Laboratory/Model/SourceOverwatchEffects.cs',
    'engine/com.decennium.foundation/Laboratory/Model/SourceMercyRules.cs',
    'engine/com.decennium.foundation/Runtime/Core/SourceMercyRecords.cs',
    'engine/com.decennium.foundation/Runtime/Core/SourcePoisonValidation.cs',
    'engine/com.decennium.foundation/Tests/EditMode/CampfireHealingMechanicalCases.cs',
    'engine/com.decennium.foundation/Tests/EditMode/CampfireOverwatchEffectsCases.cs'
)
$sources=@($sourcePaths|ForEach-Object{FileFact (Join-Path $repo $_)})
Require ($sources[0].rawSha256 -eq 'e8ea0be33fbba357814105dfa7264ec3954c1391127306b7fbdb8e6ae3768c5b') 'Corrected source hook differs from the independently reviewed frozen bytes.'
Require ($sources[-1].rawSha256 -eq '6116bd25e9c041bfd99da6d56c9e276086d0a3c9bb6566dd17a2817145e2e057') 'Corrected focused test differs from the reviewed frozen bytes.'
$report=[ordered]@{
    schemaVersion=1;reviewId='OW-CURE-01-component-boundaries';status='RUNNING';diagnosticOnly=$true;mechanicalOnly=$true
    compiledByThisHarness=$false;buildDirectory=$build;build=(Split-Path $build -Leaf);classification='DETACHED_MECHANICAL_CONTROL'
    script=ArtifactFact $PSCommandPath;runner=FileFact $PSCommandPath;binaryFiles=$binaries;sourceFiles=$sources
    binaryHashes=@($binaries|ForEach-Object{[ordered]@{path=(Split-Path $_.path -Leaf);sha256=$_.rawSha256}})
    inputSave=FileFact $inputPath;invokedSeams=@(
        'FoundationCases.CampHealingMechanicalCondition(Snapshot,string,string,string,bool,bool): accepted detached condition helper',
        'SourceMercyRules.QualifyCurrent(Snapshot,string): real current selection/source/geometry eligibility',
        'SourceMercyRules.HealFromProducer(Snapshot,Command,string,long,SourceHealingProducerKind): declared positive base-gain component stimulus',
        'SourceMercyRules.HealAfterRite(Snapshot,Command,HealingRiteRecord): zero-gain producer boundary',
        'SourceOverwatchRules.CureFromMagicalHealing(Snapshot,Command,string,long,long,long,string): raw-zero no-op'
    )
    arrangements=@(
        'Decode an actual genuine two-Bleed source126 checkpoint; never modify that snapshot or save file.',
        'Detached copies only: redirect the existing Overwatch record recipient from its actual enemy to the actually selected allied Cleric. All other rider fields remain copied; this is not a valid campaign provenance claim.',
        'Add unearned Corrupted to that Cleric through the established mechanical helper. No new production condition producer is claimed.',
        'Positive Mercy control declares a synthetic HealingRite initiating command and baseGain=1 at the real component entry seam. It does not claim a paid base action, parent healing receipt, campaign restore or end-to-end Mercy-only cure.',
        'The native Mercy component itself resolves actual current qualification, appends the real typed Mercy allowance row, computes raw1/Corrupted-adjusted0 and invokes the source126 cure hook.',
        'Zero-gain wrapper control uses a declared immutable Rite result as a component input, not a funded or committed gameplay history.'
    )
    noCampaignSaveClaim=$true;noPaidParentActionClaim=$true;controls=@();artifacts=@()
}
function ComponentView($s){
    [ordered]@{
        revision=$s.Revision;at=$s.RuleClock.ToString();randomState=$s.RandomState
        lives=@($s.Lives|ForEach-Object{[ordered]@{actor=$_.ActorId;hp=$_.Hp;temporaryHp=$_.TemporaryHp;dead=$_.Dead}})
        riders=@($s.PeriodicRiders|ForEach-Object{[ordered]@{id=$_.Id;target=$_.TargetId;profile=$_.ProfileId;owner=$_.OwnerId;source=$_.SourceId;origin=$_.OriginEventId;present=$_.Present;ending=$_.EndingMethod;ticks=$_.RemainingTicks}})
        mercy=@($s.MercyHealing|ForEach-Object{[ordered]@{command=$_.ProducerCommandId;producer=$_.ProducerKind.ToString();target=$_.ProducerTargetId;owner=$_.Qualification.OwnerId;source=$_.Qualification.SourceBindingId;calendar=$_.Qualification.CalendarId;round=$_.Qualification.Round;revision=$_.Revision;baseGain=$_.BaseGain;requested=$_.Requested;potential=$_.Potential;actualGain=$_.ActualGain;consumed=$_.AllowanceConsumed}})
        events=@($s.PeriodicRiderEvents|ForEach-Object{[ordered]@{id=$_.EventId;kind=$_.Kind.ToString();outcome=$_.Outcome.ToString();actor=$_.ActorId;target=$_.TargetId;source=$_.SourceId;revision=$_.Revision;amount=$_.Amount;gain=$_.HitPointGain;randomBefore=$_.RandomBefore;randomAfter=$_.RandomAfter;words=$_.WordsConsumed}})
        conditions=@($s.Conditions|ForEach-Object{[ordered]@{target=$_.Target;operations=$_.Operations.Count}})
    }
}
try {
    $originalBytes=[IO.File]::ReadAllBytes($inputPath)
    $codec=[Decennium.Foundation.SnapshotCodec]::new()
    $original=$codec.Decode($originalBytes)
    Require ([Decennium.Foundation.CampfireOverwatchProfile]::IsSelected($original)) 'Input is not selected source126.'
    $originalEncoded=$codec.Encode($original)
    Require ([Convert]::ToBase64String($originalBytes) -eq [Convert]::ToBase64String($originalEncoded)) 'Genuine input codec bytes differ.'
    $target='camp.party.cleric';$owner='camp.party.paladin'
    $ow=@($original.PeriodicRiders|Where-Object{$_.SourceId -eq 'soldier.overwatch' -and $_.Present})
    Require ($ow.Count -eq 1) 'Expected one actual present Overwatch rider in the genuine checkpoint.'
    Require ($original.MercyHealing.Length -eq 0) 'Expected no earlier Mercy healing allowance in this checkpoint.'
    $template=CallStatic $cases 'CampHealingMechanicalCondition' @($original,$target,'Corrupted','ow.component.corrupted',$true,$false)
    $old=$ow[0]
    $redirected=[Decennium.Foundation.PeriodicRiderRecord]::new($old.Id,$old.ProfileId,$old.FamilyId,$old.OwnerId,$old.SourceId,$target,$old.OriginEventId,$old.DamageType,$old.ApplyingDc,$old.ApplicationOrder,$old.AppliedAt,$old.NextStartSlot,$old.RemainingTicks,$old.Suppressed,$null,'')
    $template.PeriodicRiders=[Decennium.Foundation.PeriodicRiderRecord[]]@($template.PeriodicRiders|ForEach-Object{if($_.Id -eq $old.Id){$redirected}else{$_}})
    $qualification=CallStatic $mercyType 'QualifyCurrent' @($template,$target)
    Require ($null -ne $qualification -and $qualification.Eligible -and $qualification.OwnerId -eq $owner) 'Actual source selection/perception/range does not qualify the chosen Cleric.'
    $command=[Decennium.Foundation.Command]::new('ow.component.mercy.parent',$target,$template.Revision,[Decennium.Foundation.CommandKind]::UseHealingRite,$target)
    $report.artifacts+=WriteJson 'component-input.json' ([ordered]@{classification='MECHANICAL ONLY';arrangements=$report.arrangements;originalEnemyTarget=$old.TargetId;componentTarget=$target;declaredBaseGain=1;command=$command.Id;state=ComponentView $template})
    $positive=$template.Copy();$before=ComponentView $positive
    CallStatic $mercyType 'HealFromProducer' @($positive,$command,$target,[long]1,[Decennium.Foundation.SourceHealingProducerKind]::HealingRite)|Out-Null
    $mercy=@($positive.MercyHealing);$events=@($positive.PeriodicRiderEvents|Where-Object{$_.SourceId -eq 'source.mercy'})
    $afterLife=@($positive.Lives|Where-Object{$_.ActorId -eq $target})[0];$beforeLife=@($template.Lives|Where-Object{$_.ActorId -eq $target})[0]
    Require ($mercy.Count -eq 1 -and $mercy[0].Requested -eq 1 -and $mercy[0].Potential -eq 0 -and $mercy[0].ActualGain -eq 0 -and $mercy[0].AllowanceConsumed) 'Native Mercy row lost raw1/adjusted0/gain0 consumption.'
    Require ($mercy[0].ProducerCommandId -eq $command.Id -and $mercy[0].ProducerTargetId -eq $target -and $mercy[0].Qualification.OwnerId -eq $owner -and $mercy[0].Revision -eq $template.Revision+1) 'Mercy source/recipient/command/revision is incorrect.'
    Require ($events.Count -eq 1 -and $events[0].EventId.StartsWith('overwatch.healing.') -and $events[0].ActorId -eq $owner -and $events[0].ActorId -ne $command.Actor -and $events[0].TargetId -eq $target -and $events[0].Amount -eq 1 -and $events[0].HitPointGain -eq 0) 'Mercy cure lost actual Paladin identity or raw amount/gain.'
    Require ($events[0].Revision -eq $mercy[0].Revision -and $events[0].WordsConsumed -eq 0 -and $events[0].RandomBefore -eq $template.RandomState -and $events[0].RandomAfter -eq $template.RandomState -and $positive.RandomState -eq $template.RandomState -and $afterLife.Hp -eq $beforeLife.Hp) 'Mercy cure changed HP/RNG or cause revision.'
    Require (@($positive.PeriodicRiders|Where-Object{$_.Id -eq $old.Id -and !$_.Present -and $_.EndingMethod -eq 'healing'}).Count -eq 1) 'Corrected source126 endpoint failed to end the present arranged OW record.'
    Require (@($positive.PeriodicRiders|Where-Object{$_.ProfileId -eq 'thief.bloodleech.bleed' -and $_.Present -and $_.TargetId -eq $old.TargetId}).Count -eq 1) 'Mercy cure changed a different recipient Bloodleech record.'
    $report.controls+=@{name='mercy_raw1_corrupted_adjusted0';status='PASS';passed=$true;classification='declared positive-parent-gain component stimulus; native Mercy row and cure execution';before=$before;after=ComponentView $positive}
    $rawZero=$template.Copy();$zeroBefore=JsonText (ComponentView $rawZero)
    CallStatic $cureType 'CureFromMagicalHealing' @($rawZero,$command,$target,[long]0,[long]0,[long]0,'primary')|Out-Null
    Require ((JsonText (ComponentView $rawZero)) -eq $zeroBefore) 'Raw-zero helper input changed component state or created a cure event.'
    $report.controls+=@{name='raw_zero_no_cure_event';status='PASS';passed=$true;classification='direct raw-zero component input';state=ComponentView $rawZero}
    $noMercy=$template.Copy();$noMercyBefore=JsonText (ComponentView $noMercy)
    $draw=[Decennium.Foundation.DiceStream]::Draw($noMercy.RandomState,8)
    $source=@($noMercy.CampfireGenesis.Sources|Where-Object{$_.Id -eq 'cleric'})[0]
    $zeroRite=[Decennium.Foundation.HealingRiteRecord]::new($command.Id,$noMercy.Revision+1,$target,$target,[Decennium.Foundation.ClericRpProfile]::HealingRite,$source.Revision,$noMercy.Encounter.TurnOrdinal,$noMercy.RuleClock,9,2,7,$draw.Value+1,4,0,$beforeLife.Hp,$beforeLife.Hp,$noMercy.RandomState,$draw.NextState,$draw.WordsConsumed)
    CallStatic $mercyType 'HealAfterRite' @($noMercy,$command,$zeroRite)|Out-Null
    Require ((JsonText (ComponentView $noMercy)) -eq $noMercyBefore) 'Zero-gain wrapper manufactured a Mercy allowance or cure event.'
    $report.controls+=@{name='zero_base_gain_no_mercy_producer';status='PASS';passed=$true;classification='declared zero-gain immutable Rite component result; no real payment or receipt claimed';declaredRiteActualGain=$zeroRite.ActualGain;state=ComponentView $noMercy}
    $originalStill=$codec.Encode($original)
    Require ([Convert]::ToBase64String($originalStill) -eq [Convert]::ToBase64String($originalBytes)) 'Mechanical copies mutated the original genuine snapshot.'
    Require ((FileFact $inputPath).rawSha256 -eq $report.inputSave.rawSha256) 'Mechanical harness changed the input save file.'
    $report.originalGenuineSnapshotAndFileUnchanged=$true
    $report.artifacts+=WriteJson 'component-output.json' ([ordered]@{classification='MECHANICAL ONLY';controls=$report.controls;originalUnchanged=$true})
    $report.status='PASS'
} catch {
    $report.status='FAIL';$report.failure=$_.Exception.ToString();$report.failurePosition=$_.InvocationInfo.PositionMessage
} finally {
    $report.completedAtUtc=[DateTime]::UtcNow.ToString('o')
    $reportPath=Join-Path $out 'OW_CURE_01_COMPONENT_CONTROLS.json'
    [IO.File]::WriteAllText($reportPath,((ConvertTo-Json -InputObject $report -Depth 15)+"`n"),[Text.UTF8Encoding]::new($false))
    [ordered]@{status=$report.status;report=FileFact $reportPath;controls=@($report.controls|ForEach-Object{@{name=$_.name;status=$_.status}})}|ConvertTo-Json -Depth 5
}
if($report.status -ne 'PASS'){exit 1}
