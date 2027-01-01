#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Playable presentation host over the accepted source128 encounter. The
    /// native Simulation owns every actor, roll, resource, choice and saved fact. Enemy
    /// strategy chooses admitted commands; it never resolves or edits gameplay state.</summary>
    public sealed partial class CampfireSourceSession
    {
        private readonly TestOnlySharedWorldPolicy policy;
        private readonly Simulation simulation;
        private readonly uint sourceSeed;
        public uint SourceSeed=>sourceSeed;
        // The d1, m1, b1, r1 and x1 players only create these fixtures. Explicit test callers
        // continue to supply their own seed to the ordinary constructor.
        public static IReadOnlyList<uint> PlayerSeeds { get; }=Array.AsReadOnly(new uint[]{1,2,3,4,9,14,19,816});

        public static CampfireSourceSession LoadPlayerSnapshot(Snapshot saved)
        {
            if(saved==null)throw new ArgumentNullException(nameof(saved));
            var bytes=new SnapshotCodec().Encode(saved);
            if(!CampfireWardProfile.IsSelected(saved))return new CampfireSourceSession(saved:bytes);
            // RandomState is the *current* stream position. Resolve the original
            // fixture by exact content identity, then perform normal validation.
            bool medic=CampfireMedicProfile.IsSelected(saved);
            foreach(var seed in PlayerSeeds)
                if(string.Equals(saved.ContentFingerprint,
                    (CampfireBastionProfile.IsSelected(saved)?CampfireSourceScenario.CreateBastionPolicy(seed):CampfireRampartProfile.IsSelected(saved)?CampfireSourceScenario.CreateRampartPolicy(seed):CampfireShelterProfile.IsSelected(saved)?CampfireSourceScenario.CreateShelterPolicy(seed):CampfireFlankProfile.IsSelected(saved)?CampfireSourceScenario.CreateFlankPolicy(seed):CampfireTeamProfile.IsSelected(saved)?CampfireSourceScenario.CreateTeamPolicy(seed):CampfireShadeProfile.IsSelected(saved)?CampfireSourceScenario.CreateShadePolicy(seed):CampfireSentinelProfile.IsSelected(saved)?CampfireSourceScenario.CreateSentinelPolicy(seed):CampfireBulwarkProfile.IsSelected(saved)?CampfireSourceScenario.CreateBulwarkPolicy(seed):medic?CampfireSourceScenario.CreateMedicPolicy(seed):CampfireSourceScenario.CreateWardPolicy(seed)).ContentFingerprint,
                    StringComparison.Ordinal))
                    return new CampfireSourceSession(seed:seed,saved:bytes);
            throw new System.IO.InvalidDataException("This Campfire save does not match a supported player seed.");
        }

        private readonly Authority player=CampfireSourceScenario.PlayerAuthority();
        private readonly Authority enemies=CampfireSourceScenario.EnemyAuthority();
        private readonly object gate=new object();
        private readonly Dictionary<string,IReadOnlyList<Command>> cachedOptions=new Dictionary<string,IReadOnlyList<Command>>(StringComparer.Ordinal);
        private readonly Dictionary<string,IReadOnlyList<CampfireActionCard>> cachedCards=new Dictionary<string,IReadOnlyList<CampfireActionCard>>(StringComparer.Ordinal);
        private readonly Dictionary<Command,CampfireShotPreview> cachedShots=new Dictionary<Command,CampfireShotPreview>();
        // Only the two submission paths below can advance this private simulation.
        // Discard projections on commit without deep-copying history for each cache hit.
        private CommandResult Submit(Authority authority, Command command)
        {
            var result=simulation.Execute(authority,command);
            if(result.Outcome==Outcome.Committed){cachedOptions.Clear();cachedCards.Clear();cachedShots.Clear();cachedAttacks.Clear();}
            return result;
        }

        public CampfireSourceSession(uint seed=1,byte[] saved=null,bool fireHazard=false,bool divineSmite=false,bool approach=false,bool finish=false,bool fullReplay=false,bool tenShot=false,bool scouted=false,bool feint=false,bool guardian=false,bool protective=false,bool commander=false,bool pincer=false,bool equippedTouch=false,bool tactical=false,bool coordinated=false,bool continuation=false,bool chant=false,bool healingChant=true,bool ward=false,bool medic=false,bool bulwark=false,bool sentinel=false,bool shade=false,bool team=false,bool flank=false,bool shelter=false,bool rampart=false,bool bastion=false)
        {
            // Existing callers and saved encounters retain their exact profile. The
            // scene opts into a successor only for a genuinely new encounter.
            sourceSeed=seed;
            var restored=saved==null?null:new SnapshotCodec().Decode(saved);
            bool withBastion=restored==null?bastion:CampfireBastionProfile.IsSelected(restored);
            bool withRampart=restored==null?rampart||withBastion:CampfireRampartProfile.IsSelected(restored);
            bool withShelter=restored==null?shelter||withRampart:CampfireShelterProfile.IsSelected(restored);
            bool withFlank=restored==null?flank||withShelter:CampfireFlankProfile.IsSelected(restored);
            bool withTeam=restored==null?team||withFlank:CampfireTeamProfile.IsSelected(restored);
            bool withShade=restored==null?shade||withTeam:CampfireShadeProfile.IsSelected(restored);
            bool withSentinel=restored==null?sentinel||withShade:CampfireSentinelProfile.IsSelected(restored);
            bool withBulwark=restored==null?bulwark||withSentinel:CampfireBulwarkProfile.IsSelected(restored);
            bool withMedic=restored==null?medic||withBulwark:CampfireMedicProfile.IsSelected(restored);
            bool withWard=restored==null?ward||withMedic:CampfireWardProfile.IsSelected(restored);
            bool withChant=restored==null?chant||withWard:CampfireChantProfile.IsSelected(restored);
            bool withJournal=restored==null?continuation||withChant:CampfireContinuationProfile.IsSelected(restored);
            bool withCoordination=restored==null?coordinated||withJournal:CampfireCoordinatedProfile.IsSelected(restored);
            bool withTactical=restored==null?tactical||withCoordination:CampfireTacticalProfile.IsSelected(restored);
            bool withEquippedTouch=restored==null?equippedTouch||withTactical:CampfireEquippedTouchProfile.IsSelected(restored);
            bool withPincer=restored==null?pincer||withEquippedTouch:CampfirePincerProfile.IsSelected(restored);
            bool withCommander=restored==null?commander||withPincer:CampfireCommanderProfile.IsSelected(restored);
            bool withProtection=restored==null?protective||withCommander:CampfireProtectiveProfile.IsSelected(restored);
            bool withGuardian=restored==null?guardian||withProtection:CampfireGuardianProfile.IsSelected(restored);
            bool withFeint=restored==null?feint||withGuardian:CampfireFeintProfile.IsSelected(restored);
            bool withScouting=restored==null?scouted||withFeint:CampfireScoutedProfile.IsSelected(restored);
            bool withTenShot=restored==null?withScouting||tenShot:CampfireTenShotProfile.IsSelected(restored);
            bool withFinish=withTenShot||(restored==null?finish:CampfireCompletionProfile.IsSelected(restored));
            bool withApproach=withFinish||(restored==null?approach:CampfireApproachProfile.IsSelected(restored));
            bool withSmite=restored==null?divineSmite:CampfireDivineSmiteProfile.IsSelected(restored);
            bool withFire=restored==null?fireHazard:CampfireHazardProfile.IsSelected(restored);
            policy=withBastion?CampfireSourceScenario.CreateBastionPolicy(seed):withRampart?CampfireSourceScenario.CreateRampartPolicy(seed):withShelter?CampfireSourceScenario.CreateShelterPolicy(seed):withFlank?CampfireSourceScenario.CreateFlankPolicy(seed):withTeam?CampfireSourceScenario.CreateTeamPolicy(seed):withShade?CampfireSourceScenario.CreateShadePolicy(seed):withSentinel?CampfireSourceScenario.CreateSentinelPolicy(seed):withBulwark?CampfireSourceScenario.CreateBulwarkPolicy(seed):withMedic?CampfireSourceScenario.CreateMedicPolicy(seed):withWard?CampfireSourceScenario.CreateWardPolicy(seed)
                :withChant?CampfireSourceScenario.CreateChantPolicy(seed,restored==null?healingChant:CampfireChantProfile.Healing(restored))
                :withJournal?CampfireSourceScenario.CreateContinuationPolicy(seed)
                :withCoordination?CampfireSourceScenario.CreateCoordinatedPolicy(seed)
                :withTactical?CampfireSourceScenario.CreateTacticalPolicy(seed)
                :withEquippedTouch?CampfireSourceScenario.CreateEquippedTouchPolicy(seed)
                :withPincer?CampfireSourceScenario.CreatePincerPolicy(seed):withCommander?CampfireSourceScenario.CreateCommanderPolicy(seed):withProtection?CampfireSourceScenario.CreateProtectivePolicy(seed):withGuardian?CampfireSourceScenario.CreateGuardianPolicy(seed):withFeint?CampfireSourceScenario.CreateFeintPolicy(seed):withScouting?CampfireSourceScenario.CreateScoutedPolicy(seed)
                :withTenShot?CampfireSourceScenario.CreateTenShotPolicy(seed):withFinish?CampfireSourceScenario.CreateCompletionPolicy(seed)
                :withApproach?CampfireSourceScenario.CreateApproachPolicy(seed):withSmite?CampfireSourceScenario.CreateDivineSmitePolicy(seed)
                :withFire?CampfireSourceScenario.CreateHazardPolicy(seed):CampfireSourceScenario.CreateRepositionPolicy(seed);
            var initial=restored??policy.Initial();
            // Both modes fully validate and reconstruct an external save. Source134
            // subsequently verifies each append from its own sealed predecessor.
            simulation=new Simulation(policy,initial,ExecutionProfile.Laboratory,
                withFinish&&!fullReplay?CommandVerification.VerifiedPrefix:CommandVerification.FullReplay);
            if(restored!=null&&(withCoordination||withJournal)&&!new SnapshotCodec().Encode(simulation.Capture()).SequenceEqual(saved))
                throw new System.IO.InvalidDataException("Noncanonical coordinated save.");
            if(saved==null&&!withApproach) {
                var command=new Command("camp.scene.begin",CampfireSourceRosterContent.Paladin,initial.Revision,CommandKind.BeginFixedEncounter);
                var result=simulation.Execute(player,command);
                if(result.Outcome!=Outcome.Committed)throw new InvalidOperationException("Campfire entry: "+result.Code);
            }
        }

        // The local shared-party host grants this read to today's Soldier controller.
        // A receipt alone does not constitute a current observation grant.
        private readonly Authority soldierObservation=new Authority("camp.player",new[]{CampfireCommanderProfile.OwnerId},false);
        public TacticalAssessmentResultV1 ReadAssessment(Command exactAssessment,long expectedObservationRevision)
        {
            lock(gate)return new TacticalAssessmentResultsV1(simulation)
                .Read(player,soldierObservation,exactAssessment,expectedObservationRevision);
        }

        public Snapshot Capture(){lock(gate)return simulation.Capture();}
        public byte[] Save(){lock(gate)return new SnapshotCodec().Encode(simulation.Capture());}
        public static bool HasPendingResponse(Snapshot s)=>s!=null&&TestOnlySharedWorldPolicy.PendingCalendarChoice(s);
        // Explicit fork only. Reconstruct under the exact old policy and
        // retain the old object and slot intact. A fresh policy checks the
        // complete command history again with only the fingerprint changed.
        public CampfireSourceSession ContinueCombat()
        {
            var bytes=Save();
            var original=new CampfireSourceSession(seed:sourceSeed,saved:bytes,fullReplay:true);
            var state=original.Capture();
            if(!CampfireCoordinatedProfile.IsSelected(state)||CampfireContinuationProfile.IsSelected(state))
                throw new InvalidOperationException("Only an original coordinated game can be continued.");
            void Bind(Snapshot snapshot,string profile)
            {
                snapshot.ContentFingerprint=profile;
                snapshot.Conditions=snapshot.Conditions.Select(j=>new ConditionJournal(snapshot,j.PolicyId,j.Target,j.Origin,j.Operations)).ToArray();
            }
            Bind(state,CampfireSourceScenario.CreateContinuationPolicy(sourceSeed).ContentFingerprint);
            var codec=new SnapshotCodec();
            var branch=new CampfireSourceSession(seed:sourceSeed,saved:codec.Encode(state));
            var comparable=branch.Capture();
            Bind(comparable,original.Capture().ContentFingerprint);
            if(!codec.Encode(comparable).SequenceEqual(bytes))
                throw new System.IO.InvalidDataException("Continuation altered the original state.");
            return branch;
        }

        public bool BattleFinished { get { lock(gate)return IsBattleFinished(simulation.Capture()); } }

        // The final ordinary start still permits actions and may open a lawful exit.
        // Pause only after the active actor has exhausted those choices.
        public bool HistoryLimitReached
        {
            get {
                lock(gate) {
                    var s=simulation.Capture();
                    if(!RequiresHistoryLimitCheck(s))return false;
                    var actor=s.Encounter.CurrentActor;
                    var choices=Options(actor);
                    if(choices.Count==0)return true;
                    // At the last start an enemy can still have legal handling or
                    // movement choices that its policy will never select. Do not
                    // simulate a turn or withhold choices from a human player.
                    return CampfireCommanderProfile.IsSelected(s)&&DecisionActor(s)==actor&&enemies.Controls(actor)
                        &&!choices.Any(c=>c.Kind==CommandKind.EndRegularTurn)&&Choose(s,actor,choices)==null;
                }
            }
        }

        // The final decision still needs this session's actual grants and options.
        // A HUD with the published snapshot can avoid copying unrelated history.
        public static bool RequiresHistoryLimitCheck(Snapshot s)
            => !CampfireContinuationProfile.IsSelected(s)&&CampfireScoutedProfile.IsSelected(s)&&s.InventoryCombat&&s.Encounter!=null
                &&s.Encounter.StartRevisions.Count==CombatHistoryCapacity.For(s).TurnsBeforeExit
                &&!HasPendingResponse(s)&&!NeedsOpeningDiscard(s)&&!CampfireApproachProfile.SideEliminated(s);

        public static bool IsBattleFinished(Snapshot s)=>CampfireApproachProfile.HasClosedEncounter(s)
            &&!TestOnlySharedWorldPolicy.PendingCalendarChoice(s);

        public static bool NeedsOpeningDiscard(Snapshot s)=>CampfireCompletionProfile.IsSelected(s)&&s.InventoryCombat
            &&s.SourceApproach?.Opening?.Status==SourceOpeningIntentStatus.Pending
            &&CampfireApproachProfile.SideEliminated(s)&&!TestOnlySharedWorldPolicy.PendingCalendarChoice(s);

        public string BattleOutcome
        {
            get { lock(gate)return OutcomeFor(simulation.Capture()); }
        }

        public static string OutcomeFor(Snapshot s)
        {
            if(TestOnlySharedWorldPolicy.PendingCalendarChoice(s))return "In progress";
            if(CampfireApproachProfile.HasClosedEncounter(s)) {
                bool alliesDead=CampfireSourceScenario.Party.All(id=>s.Lives.Single(x=>x.ActorId==id).Dead);
                bool foesDead=CampfireSourceScenario.Enemies.All(id=>s.Lives.Single(x=>x.ActorId==id).Dead);
                return alliesDead&&foesDead?"Mutual destruction":foesDead?"Victory":"Defeat";
            }
            return DescribeBattleState(
                s.Lives.Where(x=>CampfireSourceScenario.Party.Contains(x.ActorId)),
                s.Lives.Where(x=>CampfireSourceScenario.Enemies.Contains(x.ActorId)));
        }

        /// <summary>Pure presentation classification; never admits commands or closes an encounter.</summary>
        public static string DescribeBattleState(IEnumerable<ActorLifeRecord> party,IEnumerable<ActorLifeRecord> enemies)
        {
            if(party==null)throw new ArgumentNullException(nameof(party));
            if(enemies==null)throw new ArgumentNullException(nameof(enemies));
            var allies=party.ToArray();var foes=enemies.ToArray();
            bool partyDead=allies.Length>0&&allies.All(x=>x.Dead);
            bool enemiesDead=foes.Length>0&&foes.All(x=>x.Dead);
            if(partyDead&&enemiesDead)return "Both sides dead · encounter active";
            if(enemiesDead)return "All enemies dead · encounter active";
            if(partyDead)return "Party dead · encounter active";
            bool partyDown=allies.Length>0&&allies.All(x=>x.Hp==0);
            bool enemiesDown=foes.Length>0&&foes.All(x=>x.Hp==0);
            if(partyDown&&enemiesDown)return "Both sides downed · encounter active";
            if(partyDown)return "Party downed · encounter active";
            if(enemiesDown)return "Enemies downed · encounter active";
            return "In progress";
        }

        public IReadOnlyList<Command> Options(string actor)
        {
            lock(gate) {
                if(actor==null)return Array.Empty<Command>();
                Authority grant=CampfireSourceScenario.Party.Contains(actor)?player:enemies;
                if(!grant.Controls(actor))return Array.Empty<Command>();
                if(cachedOptions.TryGetValue(actor,out var known))return known;
                bool read=simulation.TryReadCurrentV1((Snapshot s,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    using var scope=ConditionResolutionScope.EnterRead(context,s);
                    var available=new List<Command>();
                    var refusals=new Dictionary<CommandKind,string>();
                    var candidates=policy.DiscoverCommands(s,grant,actor);
                    // Combat discovery cannot offer an approach-clock step. Poison's
                    // preparation clock also requires the enemies to be away.
                    if(CampfireApproachProfile.IsSelected(s)&&player.Controls(actor)
                        && !(CampfireCompletionProfile.IsSelected(s)&&s.InventoryCombat&&s.SourcePoison.EnemiesLocal)){
                        var clocks=policy.DiscoverCommands(s,CampfireSourceScenario.ApproachClockAuthority(),actor)
                            .Where(c=>c.Kind==CommandKind.AdvanceClock);
                        // Ordinary approach emits its only clock before the plans,
                        // declarations and steps already enumerated under the player.
                        // Keep the separate authority and assess the clock as usual.
                        if(!s.InventoryCombat&&s.SourceApproach.Phase==CampfireApproachPhase.Approach&&s.SourcePoison.Active==null)
                            clocks=clocks.Take(1);
                        candidates=candidates.Concat(clocks);
                    }
                    foreach(var command in candidates) {
                        var authority=command.Kind==CommandKind.AdvanceClock&&CampfireApproachProfile.IsSelected(s)?CampfireSourceScenario.ApproachClockAuthority():grant;
                        var admission=assess(authority,command);
                        if(admission.Status==NativeAssessmentStatusV1.ProjectionUnavailable
                            ||admission.Status==NativeAssessmentStatusV1.VerificationUnavailable)
                            throw new InvalidOperationException("Campfire command assessment unavailable.");
                        if(admission.Status==NativeAssessmentStatusV1.Available)available.Add(command);
                        else if(admission.Constraint!=null&&!refusals.ContainsKey(CampfireActionPresentationCatalog.Intent(command).Kind))
                            refusals.Add(CampfireActionPresentationCatalog.Intent(command).Kind,admission.Constraint.NativeCode);
                    }
                    var commands=available.ToArray();
                    return new CampfireActionPresentationCatalog.Projection(commands,
                        CampfireActionPresentationCatalog.Build(s,actor,commands,refusals));
                },out CampfireActionPresentationCatalog.Projection result);
                if(!read)throw new InvalidOperationException("Campfire command projection unavailable.");
                var options=Array.AsReadOnly(result.Commands);cachedOptions.Add(actor,options);
                cachedCards.Add(actor,result.Cards);return options;
            }
        }

        public IReadOnlyList<CampfireActionCard> ActionCards(string actor)
        {
            lock(gate) {
                if(actor==null||!player.Controls(actor))return Array.Empty<CampfireActionCard>();
                Options(actor);
                return cachedCards.TryGetValue(actor,out var cards)?cards:Array.Empty<CampfireActionCard>();
            }
        }

        /// <summary>Only a current shot option from this session can be previewed. An opening
        /// declaration reserves a future action and has no current attack roll.</summary>
        public CampfireShotPreview PreviewShot(Command command)
        {
            lock(gate) {
                if(command==null||command.Actor!=CampfireSourceRosterContent.Soldier||!player.Controls(command.Actor)
                    ||!CampfireShotPreview.IsShot(command))return null;
                if(cachedShots.TryGetValue(command,out var known))return known;
                if(!cachedOptions.TryGetValue(command.Actor,out var options)||!options.Contains(command))return null;
                bool read=simulation.TryReadCurrentV1((Snapshot s,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    using var scope=ConditionResolutionScope.EnterRead(context,s);
                    return policy.PreviewCampfireShot(s,command);
                },out CampfireShotPreview preview);
                if(!read)return null;
                cachedShots.Add(command,preview);
                return preview;
            }
        }

        public CommandResult SubmitPlayer(Command command)
        {
            if(command==null)throw new ArgumentNullException(nameof(command));
            lock(gate) {
                if(!player.Controls(command.Actor)||!policy.SupportsCommand(command.Kind))
                    throw new ArgumentException("Command is outside the party controls.",nameof(command));
                var authority=command.Kind==CommandKind.AdvanceClock&&CampfireApproachProfile.IsSelected(simulation.Capture())
                    ?CampfireSourceScenario.ApproachClockAuthority():player;
                return Submit(authority,command);
            }
        }

        public CommandResult StepEnemy()
        {
            lock(gate) {
                // Only the actual exit or an outstanding player decision stops automatic turns.
                var s=simulation.Capture();string actor=DecisionActor(s);
                if(actor==null||!enemies.Controls(actor))return null;
                var command=Choose(s,actor,Options(actor));
                return command==null?null:Submit(enemies,command);
            }
        }

        public Command SuggestPlayer(string actor)
        {lock(gate)return player.Controls(actor)?Choose(simulation.Capture(),actor,Options(actor)):null;}

        public static bool HasAutomaticDecision(Snapshot s)
            =>s!=null&&CampfireSourceScenario.Enemies.Contains(DecisionActor(s));

        private static string DecisionActor(Snapshot s)
        {
            if(s.SourceWard?.PendingRevision>0)return s.SourceWard.ShieldPending?CampfireSourceRosterContent.Cleric:s.SourceWard.PendingAttacker;
            if(s.SourceProtective?.Pending!=null)return CampfireProtectiveProfile.OwnerId;
            var knockout=s.MeleeAttacks.SingleOrDefault(x=>x.Pending);
            if(knockout!=null)return knockout.AttackerId;
            var movement=TestOnlyClubAttackPolicy.PendingMove(s);
            if(movement!=null&&movement.ResponseIndex<movement.Reactors.Count)return movement.Reactors[movement.ResponseIndex];
            if(CampfireCoordinatedProfile.IsSelected(s)&&(
                s.OverwatchRiderChoices.Any(x=>x.Status==OverwatchRiderChoiceStatus.Pending)
                ||s.OverwatchOffers.Any(x=>x.Status==OverwatchOfferStatus.Pending)
                    &&TestOnlySharedWorldPolicy.EarlierPostStepChoiceThanPress(s)))return null;
            var press=TestOnlyClubAttackPolicy.CurrentPressOffer(s);if(press!=null)return press.ActorId;
            // Remaining mandatory source choices belong to a player character. The UI
            // must resolve them explicitly before any autonomous enemy command.
            if(TestOnlySharedWorldPolicy.PendingCalendarChoice(s)||NeedsOpeningDiscard(s)||IsBattleFinished(s))return null;
            return s.Encounter?.CurrentActor;
        }

        private static Command Choose(Snapshot s,string actor,IReadOnlyList<Command> options)
        {
            if(s.SourceWard?.ShieldPending==true)return CampfirePartyGuide.CombatAction(s,actor,options);
            if(s.SourceWard?.PendingRevision>0)return options.SingleOrDefault();
            foreach(var kind in new[]{CommandKind.ResolveKnockout,CommandKind.RespondOpportunityAttack,CommandKind.RespondPress,
                CommandKind.SelectMercyBeneficiaries,CommandKind.ResolveMercifulSmite,CommandKind.AllocateMercifulSmiteHealing,
                CommandKind.RespondOverwatch,CommandKind.ResolveOverwatchRider,CommandKind.RespondCommandStep}) {
                var responses=options.Where(x=>x.Kind==kind);
                if(kind==CommandKind.RespondOpportunityAttack)responses=responses.OrderByDescending(x=>x.Combat?.Choice==true);
                var response=responses.FirstOrDefault();if(response!=null)return response;
            }
            var close=options.FirstOrDefault(x=>x.Kind==CommandKind.EndFixedEncounter);
            if(close!=null)return close;
            if(CampfirePincerProfile.IsSelected(s)&&CampfireSourceScenario.Enemies.Contains(actor))
                return CampfireWardenTactics.Choose(s,actor,options,out _);
            var stance=options.FirstOrDefault(x=>x.Kind==CommandKind.SelectCombatStance&&x.Combat.Stance==(int)CombatStance.Aggressive);
            if(stance!=null)return stance;
            var stand=options.FirstOrDefault(x=>x.Kind==CommandKind.StandFromProne);if(stand!=null)return stand;
            foreach(var kind in new[]{CommandKind.AttackCreatureFeature,CommandKind.AttackMeleeWeapon,CommandKind.AttackRepeatingCrossbow}) {
                var attack=options.Where(x=>x.Kind==kind&&(x.Combat==null||x.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome))
                    .OrderBy(x=>s.Lives.Single(l=>l.ActorId==x.Target).Hp==0)
                    .ThenBy(x=>s.Lives.Single(l=>l.ActorId==x.Target).Hp).ThenBy(x=>x.Target,StringComparer.Ordinal).FirstOrDefault();
                if(attack!=null)return attack;
            }
            var body=s.Actors.Single(x=>x.Id==actor);
            var targets=s.Actors.Where(x=>!SoldierTacticalFeatures.IsAlly(s,actor,x.Id)
                &&s.Lives.Any(l=>l.ActorId==x.Id&&!l.Dead&&l.Hp>0)
                &&(!CampfireApproachProfile.IsSelected(s)||ObservationRules.LocationKnown(s,actor,x.Id))).ToArray();
            // Adjacent attacks already allow known living, downed opponents. Once
            // no upright foe is known, approach only directly visible survivors.
            if(targets.Length==0&&CampfireCompletionProfile.IsSelected(s)&&CampfireSourceScenario.Enemies.Contains(actor))
                targets=s.Actors.Where(x=>!SoldierTacticalFeatures.IsAlly(s,actor,x.Id)
                    &&ObservationRules.CanSee(s,actor,x.Id)&&s.Lives.Any(l=>l.ActorId==x.Id&&!l.Dead&&l.Hp==0)).ToArray();
            long Distance(int x,int y)=>targets.Length==0?0:targets.Min(t=>WorldSpatialQueries.DistanceInCells(x,y,t.X,t.Y));
            long TieDistance(int x,int y)=>targets.Length==0?0:targets.Min(t=>Math.Abs((long)x-t.X)+Math.Abs((long)y-t.Y));
            var move=options.Where(x=>x.Kind==CommandKind.TacticalStep&&(Distance(x.X,x.Y)<Distance(body.X,body.Y)
                ||Distance(x.X,x.Y)==Distance(body.X,body.Y)&&TieDistance(x.X,x.Y)<TieDistance(body.X,body.Y)))
                .OrderBy(x=>Distance(x.X,x.Y)).ThenBy(x=>TieDistance(x.X,x.Y)).ThenBy(x=>x.X).ThenBy(x=>x.Y).FirstOrDefault();
            return move??options.FirstOrDefault(x=>x.Kind==CommandKind.EndRegularTurn);
        }
    }
}
#endif
