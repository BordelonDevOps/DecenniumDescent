$ErrorActionPreference='Stop'
$run=Resolve-Path engine/artifacts/admitted-command-surface/magic-utility-facts/candidate01/run-20261201T043214678Z-bd3a74ab
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $run "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$s=$t.GetMethod('NewWorkControlExpedition',$flags).Invoke($null,@())
$s.Restore((Join-Path $run 'saves/first/magic-utility-ground-pending.ddsave'))
$state=$t.GetMethod('ShortRestCapture',$flags).Invoke($null,@($s))
$c=[Decennium.Foundation.Command]::new('utility.facts.settle',[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero,$state.Revision,[Decennium.Foundation.CommandKind]::AdvanceClock,'',6,1)
$t.GetMethod('CommitVialRoute',$flags).Invoke($null,@($s,$c)) | Out-Null
$state=$t.GetMethod('ShortRestCapture',$flags).Invoke($null,@($s))
$ground=[Decennium.Foundation.CommandHistory]::Read(($state.Receipts|Where-Object Id -eq 'utility.facts.ground'))
$a=$s.AssessCommandV1([Decennium.Foundation.Laboratory.ExpeditionSeat]::Player,$ground,$state.Revision)
$a.KnownFacts|Where-Object Key -like 'ground.settlement*'|ForEach-Object {[pscustomobject]@{key=$_.Key;availability=$_.Availability.ToString();value=$_.Value;causes=$_.Causes}}|ConvertTo-Json -Depth 8|Tee-Object -FilePath engine/artifacts/admitted-command-surface/magic-utility-facts/candidate01/diagnostic-ground.json
