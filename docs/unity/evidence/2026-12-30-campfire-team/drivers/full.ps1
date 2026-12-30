param([Parameter(Mandatory)][string]$CompiledRun,[Parameter(Mandatory)][string]$OutDir,[Parameter(Mandatory)][uint32]$Seed,[Parameter(Mandatory)][ValidateSet('y1')][string]$Arm,[switch]$HoldOpening,[switch]$StallPrefix)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass=[Diagnostics.ProcessPriorityClass]::BelowNormal
$started=[datetime]::UtcNow
$root=(Resolve-Path -LiteralPath $OutDir).Path
if((Get-ChildItem $root -Filter '*.ddsave').Count){throw 'A seed requires an empty destination'}
$mounts=[ordered]@{}
foreach ($name in 'TMP','TEMP','APPDATA','LOCALAPPDATA','USERPROFILE','HOME','XDG_CACHE_HOME','DOTNET_CLI_HOME','PSModuleAnalysisCachePath'){
    $mounts[$name]=[Environment]::GetEnvironmentVariable($name)
}
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
$dlls=[ordered]@{}
foreach($part in 'Core','Persistence','LabModel'){
    $dll=Join-Path (Resolve-Path -LiteralPath $CompiledRun) "Decennium.Foundation.$part.dll"
    Add-Type -Path $dll
    $refs+=$dll
    $dlls[$part]=(Get-FileHash $dll).Hash
}
$path=Join-Path $PSScriptRoot 'full.cs.txt'
$plan=Join-Path $PSScriptRoot 'cold-stage.tsv'
$genpath=Join-Path $PSScriptRoot 'fullBirth.cs.txt'
$code=(Get-Content $path -Raw)+[Environment]::NewLine+(Get-Content $genpath -Raw)
if(($code | Select-String -Pattern 'saved:|\.Decode\(|fullReplay|twin|ReadAllBytes|ReadAllText') -or [regex]::Matches($code,'new CampfireSourceSession\(').Count -ne 1){ throw 'Cold driver contains a restore or second session.' }
Add-Type -TypeDefinition $code -ReferencedAssemblies $refs -CompilerOptions '/langversion:9.0'
$ward=$Arm -eq 'y1'
$game=[TacticalProof]::Fresh($Seed,$ward)
$reference=[ColdGenesis]::Verify($game,$Seed,$ward)
$s=$game.Capture()
if($s.Revision -ne 0 -or $s.Receipts.Length -ne 0 -or $s.InventoryCombat -or $s.Encounter -or $s.SourceChant.Active -or $s.RandomState -ne $Seed){throw "Unexpected fresh state $Seed"}
if($ward -and ($s.SourceWard.ShieldPending -or $s.SourceWard.SanctuaryTarget -or $s.SourceWard.WardTarget -or $s.SourceWard.ShieldTarget)){throw 'Active defense at birth'}
if(!$ward -and $null -ne $s.SourceWard){throw 'Unexpected defenses'}
$genesis=$game.Save()
[IO.File]::WriteAllBytes((Join-Path $root "seed$Seed.genesis.ddsave"),$genesis)
$audit=[ordered]@{
    processId=$PID;hold=$HoldOpening.IsPresent;stall=$StallPrefix.IsPresent;isolatedPaths=$mounts;referenceGenesisSha256=$reference;canonicalEqual=$true;verifierSha256=(Get-FileHash $genpath).Hash;priority=[Diagnostics.Process]::GetCurrentProcess().PriorityClass.ToString();startedUtc=$started.ToString('o');arm=$Arm;seed=$Seed
    profile=$s.ContentFingerprint;dlls=$dlls;driverSha256=(Get-FileHash $path).Hash;inputSha256=(Get-FileHash $plan).Hash
    startup='one fresh CampfireSourceSession per process, no saved argument, no secondary session';automation='fresh process, decision from current snapshot and available commands'
    genesisSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($genesis));genesisBytes=$genesis.Length
    revision=$s.Revision;receipts=$s.Receipts.Length;phase=$s.SourceApproach.Phase.ToString();rng=$s.RandomState;combat=$s.InventoryCombat;encounter=($null -ne $s.Encounter)
    priorEncounters=$s.ClosedEncounters.Length;melee=$s.MeleeAttacks.Length;ranged=$s.RangedAttacks.Length;clock=$s.RuleClock.ToString()
    hp=@($s.Lives|Select-Object ActorId,Hp,MaximumHp,TemporaryHp,Stable,Dead,LinkedInjuries)
    resonance=@($s.ResonancePools|Select-Object ActorId,Current,Maximum)
    resources=@($s.CampfireResources|Select-Object ActorId,ResourceId,Current,Maximum,InitialAmount)
    cooldowns=@($s.AbilityRecharges|Select-Object ActorId,AbilityId,Remaining)
    conditions=@($s.Conditions|ForEach-Object {[ordered]@{actor=$_.Target;operations=$_.Operations.Count;origin=$_.Origin.ToString()}})
    equipment=@($s.PortableEquipment|Select-Object Id,ProfileId,OwnerId,CustodianId,ParentId,Placement,HeldHands)
    readiness=@($s.MeleeWeaponReadiness|Select-Object ItemId,Kind,GripHands)
    crossbows=@($s.RepeatingCrossbows|Select-Object Id,OwnerId,HeldBy,GripHands,LoadedBoltLots)
    ammo=@($s.AmmunitionLots|Select-Object Id,OwnerId,OriginalQuantity,AvailableQuantity,Accessible)
    actions=@($s.WorldIntervals|Select-Object ActorId,LastStart,MovementSpent,ActionSpent,DashPaid,ReactionAvailable,Interactions)
    bonus=@($s.BonusActions|Select-Object ActorId,Available)
    tactical=@($s.TacticalActors|Select-Object ActorId,LastRegularStart,ReactionAvailable)
    actionsSeen=$s.ObservationActions.Length;hideResults=$s.ObservationHideResults.Length;initiative=$s.SourceApproach.Initiative;opening=$s.SourceApproach.Opening
    pendingActivity=$s.SourceApproach.PendingActivity;pendingReaction=$s.SourceWard.PendingRevision;ready=$s.ReadyOccurrences.Length;stanceCount=$s.Stances.Length;preexistingCacheEntries=0
    activeChant=$s.SourceChant.Active;chantPulse=$s.SourceChant.Pulse;spellEffects=$s.SpellEffects.Length;sanctuary=$s.SourceWard.SanctuaryTarget
    ward=$s.SourceWard.WardTarget;shield=$s.SourceWard.ShieldTarget;pendingShield=$s.SourceWard.ShieldPending;strain=$s.SourceWard.Strain.Dissonance
}
$audit|ConvertTo-Json -Depth 8|Set-Content (Join-Path $root 'genesis.json')
[TacticalProof]::Run($game,$plan,$root,$Seed,$ward,$null,$HoldOpening.IsPresent,$StallPrefix.IsPresent)
$end=$game.Capture()
if(!$game.BattleFinished){throw 'Unfinished combat'}
[ordered]@{pid=$PID;arm=$Arm;seed=$Seed;outcome=$game.BattleOutcome;revision=$end.Revision;round=$end.Encounter.Round;rng=$end.RandomState;endedUtc=[datetime]::UtcNow.ToString('o')}|ConvertTo-Json|Set-Content (Join-Path $root 'finished.json')
$hashes=[ordered]@{}
foreach($file in @('thief.tsv','defense.tsv','control.tsv','genesis.json','finished.json',"seed$Seed.genesis.ddsave","seed$Seed.opening.ddsave","seed$Seed.terminal.ddsave","seed$Seed.tsv")){
    $hashes[$file]=(Get-FileHash -LiteralPath (Join-Path $root $file)).Hash
}
[ordered]@{pid=$PID;seed=$Seed;arm=$Arm;sealedUtc=[datetime]::UtcNow.ToString('o');sha256=$hashes}|ConvertTo-Json -Depth 5|Set-Content (Join-Path $root 'sealed.json')
