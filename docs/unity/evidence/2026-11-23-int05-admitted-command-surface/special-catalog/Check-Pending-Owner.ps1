param([string]$AssemblyRoot,[string]$Output)
$ErrorActionPreference='Stop'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $AssemblyRoot "Decennium.Foundation.$part.dll")}
$flags=[Reflection.BindingFlags]'Static,NonPublic,Instance'
$tests=[Decennium.Foundation.Tests.FoundationCases]
$session=$tests.GetMethod('NewFerryExpedition',$flags).Invoke($null,@())
$inputPath='engine/artifacts/admitted-command-surface/special-catalog/candidate01/focused/cases/int05_special_catalog_genuine_sanctuary_forgo_retarget/catalog-sanctuary-before.ddsave'
$digest=(Get-FileHash $inputPath -Algorithm SHA256).Hash.ToLowerInvariant()
if($digest-ne'328f6bfade08e10bea863ed78a1ef59e9c407439e361ae8e81329b0eba518042'){throw 'Original actual pending save changed.'}
$session.Restore([IO.Path]::GetFullPath($inputPath))
$sim=$tests.GetMethod('CastingSimulation',$flags).Invoke($null,@($session))
$s=$sim.Capture()
$pending=@($s.SanctuaryAdmissions|Where-Object Pending)
if($pending.Count-ne1-or$pending[0].ActorId-ne[Decennium.Foundation.FerryWraithProfile]::Actor){throw 'Expected actual Ferry admission.'}
$seatGrant=$session.GetType().GetMethod('SeatGrant',$flags)
$grant=$seatGrant.Invoke($session,@([Decennium.Foundation.Laboratory.ExpeditionSeat]::Player))
$actor=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero
if(!$grant.Controls($actor)){throw 'Foreign actor was not independently authorized.'}
$command=[Decennium.Foundation.Command]::new('catalog.foreign-owned-pending',$actor,$s.Revision,[Decennium.Foundation.CommandKind]::EndRegularTurn,$s.Encounter.CurrentTurnId)
$origin=[Decennium.Foundation.NativeCommandConstraintV1]::new('SanctuaryChoicePending','engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs',91)
$invokeArgs=[object[]]@($s,$grant,$command,$origin,$null)
$project=$session.GetType().GetMethod('TryProjectCatalogConstraintV1',$flags)
$mapped=$project.Invoke($null,$invokeArgs)
if(!$mapped-or$invokeArgs[4]-ne[Decennium.Foundation.Laboratory.ExpeditionConstraintCodeV1]::RequestUnavailable){throw 'Another actor own observation revealed foreign pending cause.'}
$report=[ordered]@{status='PASS';scope='Detached exact projection predicate: own observation of a different requested actor must not disclose actual foreign pending cause';reachableHiddenStatePair=$false;inputSha256=$digest;sourceRun=$AssemblyRoot;observationControlsRequestedActor=$true;pendingOwnedByRequestedActor=$false;mapped=$mapped;code=$invokeArgs[4].ToString();assemblyHashes=@(Get-ChildItem $AssemblyRoot -Filter '*.dll'|ForEach-Object{@{name=$_.Name;sha256=(Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}})}
$report|ConvertTo-Json -Depth 6|Set-Content -LiteralPath $Output
Write-Output 'PASS: exact independently owned foreign-actor pending disclosure withheld.'
