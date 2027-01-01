#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Exact source-built roster in a bounded, fully exposed calibration arena.
    /// The fixed calendar is supplied test chronology, not rolled initiative or an ambush procedure.</summary>
    public static class CampfireSourceScenario
    {
        public static IReadOnlyList<string> Party=>CampfireSourceRosterContent.Party;
        public static IReadOnlyList<string> Enemies=>CampfireSourceRosterContent.Enemies;
        internal static string[] Order=>Party.Concat(Enemies).ToArray();
        internal static readonly int[,] Starts={{0,0},{1,0},{2,0},{3,0},{4,2},{3,2},{3,4},{4,3},{2,3},{2,2}};
        public static TestOnlySharedWorldPolicy CreatePolicy(uint seed=1)
            =>new TestOnlySharedWorldPolicy(new SharedCombatFixture(seed:seed)).EnableSourceCampfire();
        public static TestOnlySharedWorldPolicy CreateMeleePolicy(uint seed=1)
            =>new TestOnlySharedWorldPolicy(new SharedCombatFixture(seed:seed)).EnableSourceCampfire().EnableSourceCampfireMelee();
        public static TestOnlySharedWorldPolicy CreateHealingPolicy(uint seed=1)
            =>CreateMeleePolicy(seed).EnableSourceCampfireHealing();
        public static TestOnlySharedWorldPolicy CreateConsecrationPolicy(uint seed=1)
            =>CreateHealingPolicy(seed).EnableSourceCampfireConsecration();
        public static TestOnlySharedWorldPolicy CreateInvocationPolicy(uint seed=1)
            =>CreateConsecrationPolicy(seed).EnableSourceCampfireInvocation();
        public static TestOnlySharedWorldPolicy CreateLayOnHandsPolicy(uint seed=1)
            =>CreateInvocationPolicy(seed).EnableSourceCampfireLayOnHands();
        public static TestOnlySharedWorldPolicy CreateSmitePolicy(uint seed=1)
            =>CreateLayOnHandsPolicy(seed).EnableSourceCampfireSmite();
        public static TestOnlySharedWorldPolicy CreateBlessingPolicy(uint seed=1)
            =>CreateSmitePolicy(seed).EnableSourceCampfireBlessing();
        public static TestOnlySharedWorldPolicy CreatePoisonPolicy(uint seed=1)
            =>CreateBlessingPolicy(seed).EnableSourceCampfirePoison();
        public static TestOnlySharedWorldPolicy CreateOverwatchPolicy(uint seed=1)
            =>CreatePoisonPolicy(seed).EnableSourceCampfireOverwatch();
        public static TestOnlySharedWorldPolicy CreateTechniquesPolicy(uint seed=1)
            =>CreateOverwatchPolicy(seed).EnableSourceCampfireTechniques();
        public static TestOnlySharedWorldPolicy CreateRepositionPolicy(uint seed=1)
            =>CreateTechniquesPolicy(seed).EnableSourceCampfireReposition();
        public static TestOnlySharedWorldPolicy CreateHazardPolicy(uint seed=1)
            =>CreateRepositionPolicy(seed).EnableSourceCampfireHazard();
        public static TestOnlySharedWorldPolicy CreateDivineSmitePolicy(uint seed=1)
            =>CreateHazardPolicy(seed).EnableSourceCampfireDivineSmite();
        public static TestOnlySharedWorldPolicy CreateApproachPolicy(uint seed=1)
            =>CreateDivineSmitePolicy(seed).EnableSourceCampfireApproach();
        public static TestOnlySharedWorldPolicy CreateCompletionPolicy(uint seed=1)
            =>CreateApproachPolicy(seed).EnableSourceCampfireCompletion();
        public static TestOnlySharedWorldPolicy CreateTenShotPolicy(uint seed=1)
            =>CreateCompletionPolicy(seed).EnableSourceCampfireTenShot();
        public static TestOnlySharedWorldPolicy CreateScoutedPolicy(uint seed=1)
            =>CreateTenShotPolicy(seed).EnableScoutedCampfire();
        public static TestOnlySharedWorldPolicy CreateFlankPolicy(uint seed=1)
            =>CreateTeamPolicy(seed).EnableCampfireFlank();
        public static TestOnlySharedWorldPolicy CreateShelterPolicy(uint seed=1)
            =>CreateFlankPolicy(seed).EnableCampfireShelter();
        public static TestOnlySharedWorldPolicy CreateRampartPolicy(uint seed=1)
            =>CreateShelterPolicy(seed).EnableCampfireRampart();
        public static TestOnlySharedWorldPolicy CreateBastionPolicy(uint seed=1)
            =>CreateRampartPolicy(seed).EnableCampfireBastion();
        public static TestOnlySharedWorldPolicy CreateInfiltrationPolicy(uint seed=1)
            =>CreateBastionPolicy(seed).EnableCampfireInfiltration();
        public static TestOnlySharedWorldPolicy CreateTeamPolicy(uint seed=1)
            =>CreateShadePolicy(seed).EnableCampfireTeam();
        public static TestOnlySharedWorldPolicy CreateShadePolicy(uint seed=1)
            =>CreateSentinelPolicy(seed).EnableCampfireShade();
        public static TestOnlySharedWorldPolicy CreateSentinelPolicy(uint seed=1)
            =>CreateBulwarkPolicy(seed).EnableCampfireSentinel();
        public static TestOnlySharedWorldPolicy CreateBulwarkPolicy(uint seed=1)
            =>CreateMedicPolicy(seed).EnableCampfireBulwark();
        public static TestOnlySharedWorldPolicy CreateMedicPolicy(uint seed=1)
            =>CreateWardPolicy(seed).EnableCampfireMedic();
        public static TestOnlySharedWorldPolicy CreateWardPolicy(uint seed=1)
            =>CreateChantPolicy(seed).EnableCampfireWard();
        public static TestOnlySharedWorldPolicy CreateChantPolicy(uint seed=1,bool healingChant=true)
            =>CreateContinuationPolicy(seed).EnableCampfireChant(healingChant);
        public static TestOnlySharedWorldPolicy CreateContinuationPolicy(uint seed=1)
            =>CreateCoordinatedPolicy(seed).EnableCampfireContinuation();
        public static TestOnlySharedWorldPolicy CreateCoordinatedPolicy(uint seed=1)
            =>CreateTacticalPolicy(seed).EnableCampfireCoordination();
        public static TestOnlySharedWorldPolicy CreateTacticalPolicy(uint seed=1)
            =>CreateEquippedTouchPolicy(seed).EnableCampfireTactical();
        public static TestOnlySharedWorldPolicy CreateEquippedTouchPolicy(uint seed=1)
            =>CreatePincerPolicy(seed).EnableCampfireEquippedTouch();
        public static TestOnlySharedWorldPolicy CreatePincerPolicy(uint seed=1)
            =>CreateCommanderPolicy(seed).EnableCampfirePincer();
        public static TestOnlySharedWorldPolicy CreateCommanderPolicy(uint seed=1)
            =>CreateProtectivePolicy(seed).EnableCampfireCommander();
        public static TestOnlySharedWorldPolicy CreateProtectivePolicy(uint seed=1)
            =>CreateGuardianPolicy(seed).EnableCampfireProtective();
        public static TestOnlySharedWorldPolicy CreateGuardianPolicy(uint seed=1)
            =>CreateFeintPolicy(seed).EnableCampfireGuardian();
        public static TestOnlySharedWorldPolicy CreateFeintPolicy(uint seed=1)
            =>CreateScoutedPolicy(seed).EnableCampfireFeint();
        public static Authority ApproachClockAuthority()=>new Authority("camp.approach-clock",Party,true);
        public static Authority PreparationClockAuthority()=>new Authority("camp.preparation-clock",new[]{CampfirePoisonProfile.OwnerId},true);
        public static Authority PlayerAuthority()=>new Authority("camp.player",Party,false,true,Party,Party);
        public static Authority EnemyAuthority()=>new Authority("camp.enemies",Enemies,false,true,Enemies,Enemies);
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfire;
        private bool coordinatedCampfire;
        private bool medicCampfire;
        internal TestOnlySharedWorldPolicy EnableCampfireInfiltration()
        {
            if(initializationStarted||!ContentFingerprint.StartsWith(CampfireBastionProfile.Prefix,StringComparison.Ordinal))
                throw new InvalidOperationException("Infiltration requires the complete Bastion profile.");
            ContentFingerprint=CampfireInfiltrationProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint+"|"+CampfireInfiltrationProfile.Binding);
            return this;
        }
        internal TestOnlySharedWorldPolicy EnableCampfireMedic()
        {
            if(initializationStarted||!wardCampfire||!ContentFingerprint.StartsWith(CampfireWardProfile.Prefix,StringComparison.Ordinal))
                throw new InvalidOperationException("Battlefield Medic requires the original Ward profile.");
            medicCampfire=true;
            ContentFingerprint=CampfireMedicProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint+"|"+CampfireMedicProfile.Binding);
            return this;
        }
        private bool wardCampfire;
        internal TestOnlySharedWorldPolicy EnableCampfireWard()
        {
            if(initializationStarted||!chantCampfire||!ContentFingerprint.StartsWith(CampfireChantProfile.HealingPrefix,StringComparison.Ordinal))
                throw new InvalidOperationException("Cleric defense requires the healing trial.");
            wardCampfire=true;
            ContentFingerprint=CampfireWardProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint+"|"+CampfireWardProfile.Binding);
            return this;
        }
        private bool chantCampfire;
        internal TestOnlySharedWorldPolicy EnableCampfireChant(bool healingChant)
        {
            if(initializationStarted||!coordinatedCampfire||!ContentFingerprint.StartsWith(CampfireContinuationProfile.Prefix,StringComparison.Ordinal))
                throw new InvalidOperationException("Sacred Chant requires the original continuation profile.");
            chantCampfire=true;
            ContentFingerprint=(healingChant?CampfireChantProfile.HealingPrefix:CampfireChantProfile.Prefix)
                +TestOnlyContentManifest.Hash(ContentFingerprint+"|"+CampfireChantProfile.Binding(healingChant));
            return this;
        }
        internal TestOnlySharedWorldPolicy EnableCampfireContinuation()
        {
            if(initializationStarted||!coordinatedCampfire||!ContentFingerprint.StartsWith(CampfireCoordinatedProfile.Prefix,StringComparison.Ordinal))
                throw new InvalidOperationException("Continuation requires the coordinated source profile.");
            ContentFingerprint=CampfireContinuationProfile.Prefix+TestOnlyContentManifest.Hash(
                ContentFingerprint+"|"+CampfireContinuationProfile.Binding);
            return this;
        }
        internal TestOnlySharedWorldPolicy EnableCampfireCoordination()
        {
            if(initializationStarted||!ContentFingerprint.StartsWith(CampfireTacticalProfile.Prefix,StringComparison.Ordinal))
                throw new InvalidOperationException("Coordination requires the original tactical profile.");
            coordinatedCampfire=true;
            ContentFingerprint=CampfireCoordinatedProfile.Prefix+TestOnlyContentManifest.Hash(
                ContentFingerprint+"|"+CampfireCoordinatedProfile.Binding);
            return this;
        }
        internal TestOnlySharedWorldPolicy EnableCampfireTactical()
        {
            if(initializationStarted||!sourceCampfireCommander||
                !ContentFingerprint.StartsWith(CampfireEquippedTouchProfile.Prefix,StringComparison.Ordinal))
                throw new InvalidOperationException("Campfire tactical combat requires fresh Equipped Touch content.");
            ContentFingerprint=CampfireTacticalProfile.Prefix+TestOnlyContentManifest.Hash(
                ContentFingerprint+"|"+CampfireTacticalProfile.Binding);
            return this;
        }
        private bool sourceCampfireMelee;
        internal TestOnlySharedWorldPolicy EnableSourceCampfireMelee()
        {
            if(initializationStarted||!sourceCampfire||sourceCampfireMelee)
                throw new InvalidOperationException("Source melee requires a fresh source Campfire policy.");
            sourceCampfireMelee=true;
            ContentFingerprint=CampfireMeleeProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint+"|issued-melee-v1|body-readiness|source-class-effects|wire118");
            return this;
        }
        internal TestOnlySharedWorldPolicy EnableSourceCampfire()
        {
            if(initializationStarted||sourceCampfire||campfireAmbush||connectedCombat==null)
                throw new InvalidOperationException("Source Campfire requires a fresh shared simulation.");
            sourceCampfire=true;soldierSniperShotEnabled=true;ammunitionBleedEnabled=true;
            ContentFingerprint=CampfireGenesisProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint+"|"
                +CampfireSourceRosterContent.ContentBinding+"|open-calibration-v1|fixed-party-then-enemies|"
                +"0,0;1,0;2,0;3,0;4,2;3,2;3,4;4,3;2,3;2,2|empty-magazine");
            return this;
        }

        private Snapshot InitialSourceCampfire()
        {
            var order=CampfireSourceScenario.Order;
            var s=new Snapshot {SchemaVersion=Snapshot.SharedCharacterAdvancementSchema,ContentFingerprint=ContentFingerprint,
                TestOnly=true,RandomState=connectedCombat.Seed,Actors=order.Select((id,i)=>new ActorState {
                    Id=id,X=CampfireSourceScenario.Starts[i,0],Y=CampfireSourceScenario.Starts[i,1]}).ToArray(),
                Objects=Array.Empty<ObjectState>(),Receipts=Array.Empty<CommandReceipt>(),Work=new WorkLedger()};
            CampfireSourceRosterContent.PopulateGenesis(s);
            s.WorldSchedule=new WorldScheduleRecord("camp.source-calendar",default,order);
            s.WorldIntervals=order.Select(id=>new WorldIntervalRecord(id,s.WorldSchedule.LatestStart(id,0))).ToArray();
            s.ActorMovement=order.Select(id=>new ActorMovementRecord(id,CampfireSourceRosterContent.WalkingSpeed(id),
                checked((int)s.WorldSchedule.LatestStart(id,0)))).ToArray();
            s.TacticalActors=order.Select(id=>new ActorTacticalRecord(id,checked((int)s.WorldSchedule.LatestStart(id,0)))).ToArray();
            s.BonusActions=order.Select(id=>new ActorBonusActionRecord(id,checked((int)s.WorldSchedule.LatestStart(id,0)))).ToArray();
            s.Conditions=order.Select(id=>new ConditionJournal(s,ConditionHistory.PolicyId,id,new ConditionStamp(s.RuleClock))).ToArray();
            var allies=new List<TacticalAllyRecord>();
            foreach(var side in new[]{CampfireSourceScenario.Party,CampfireSourceScenario.Enemies})
                for(int i=0;i<side.Count;i++)for(int j=i+1;j<side.Count;j++)allies.Add(new TacticalAllyRecord(side[i],side[j]));
            s.TacticalAllies=allies.ToArray();
            if(sourceCampfireMelee) {
                InitializeSourceMeleeEquipment(s);
                SourceMeleeClassRules.Initialize(s);
            }
            if(sourceCampfireConsecration)s.SourceConsecration=new SourceConsecrationRecord();
            if(sourceCampfireInvocation)s.SourceInvocation=new SourceInvocationRecord(CampfireSourceRosterContent.Cleric,
                "cleric",SourceHealingClassRules.ClericSourceRevision(s));
            if(sourceCampfireLayOnHands)s.SourceLayOnHands=new SourceLayOnHandsRecord(CampfireSourceRosterContent.Paladin,
                "paladin",s.CampfireGenesis.Sources.Single(x=>x.Id=="paladin").Revision);
            if(sourceCampfireSmite)s.SourceSmite=new SourceSmiteRecord(CampfireSourceRosterContent.Paladin,
                "paladin-oaths",s.CampfireGenesis.Sources.Single(x=>x.Id=="paladin-oaths").Revision);
            if(sourceCampfireBlessing)s.SourceBlessing=new SourceBlessingRecord(CampfireSourceRosterContent.Paladin,
                "paladin-oaths",s.CampfireGenesis.Sources.Single(x=>x.Id=="paladin-oaths").Revision);
            if(sourceCampfirePoison)s.SourcePoison=new SourcePoisonRecord(CampfireSourceRosterContent.Thief,
                "thief",s.CampfireGenesis.Sources.Single(x=>x.Id=="thief").Revision,
                doses:CampfireInfiltrationProfile.IsSelected(s)
                    ?Enumerable.Range(0,3).Select(CampfireInfiltrationProfile.IssuedDose):null);
            if(sourceCampfireOverwatch)InitializeSourceOverwatch(s);
            if(sourceCampfireHazard)s.SourceHazard=new SourceCampfireHazardRecord();
            if(sourceCampfireDivineSmite)s.SourceDivineSmite=new SourceDivineSmiteRecord(CampfireSourceRosterContent.Cleric,
                "cleric",SourceHealingClassRules.ClericSourceRevision(s));
            if(chantCampfire)s.SourceChant=new SourceChantState();
            if(wardCampfire)s.SourceWard=new SourceWardState();
            InitializeSourceApproach(s);
            return s;
        }

        private bool SourceCampfireCommand(CommandKind kind)=>sourceCampfireCompletion&&kind==CommandKind.EndFixedEncounter
            ||sourceCampfireApproach&&(CampfireApproachProfile.IsCommand(kind)
            ||kind==CommandKind.BeginWorldStep||kind==CommandKind.SuspendWorldStep||kind==CommandKind.ResumeWorldStep||kind==CommandKind.Hide||kind==CommandKind.Search)
            ||kind==CommandKind.BeginFixedEncounter
            ||kind==CommandKind.EndRegularTurn||kind==CommandKind.TacticalStep
            ||kind==CommandKind.SelectCombatStance||kind==CommandKind.ReloadRepeatingCrossbow
            ||kind==CommandKind.AttackRepeatingCrossbow||kind==CommandKind.SniperShot
            ||kind==CommandKind.DoffPortableShield||kind==CommandKind.EquipPortableItem||kind==CommandKind.HandlePortableEquipment
            ||sourceCampfireHealing&&(kind==CommandKind.UseHealingRite||kind==CommandKind.SelectMercyBeneficiaries)
            ||sourceCampfireConsecration&&kind==CommandKind.UseConsecrate
            ||sourceCampfireInvocation&&kind==CommandKind.UseDivineInvocation
            ||sourceCampfireCommander&&CampfireCommanderProfile.IsCommand(kind)
            ||sourceCampfireProtective&&CampfireProtectiveProfile.IsCommand(kind)
            ||sourceCampfireGuardian&&CampfireGuardianProfile.IsCommand(kind)
            ||bulwarkCampfire&&kind==CommandKind.TakeGuard
            ||medicCampfire&&kind==CommandKind.UseTraumaResponse
            ||wardCampfire&&CampfireWardProfile.Own(kind)
            ||chantCampfire&&CampfireChantCommands.Own(kind)
            ||coordinatedCampfire&&CampfireCoordinatedProfile.Own(kind)
            ||sourceCampfireFeint&&kind==CommandKind.UseFeint
            ||sourceCampfireDivineSmite&&kind==CommandKind.UseDivineSmite
            ||sourceCampfireLayOnHands&&kind==CommandKind.UseLayOnHands
            ||sourceCampfireSmite&&(kind==CommandKind.ResolveMercifulSmite||kind==CommandKind.AllocateMercifulSmiteHealing)
            ||sourceCampfireBlessing&&kind==CommandKind.CastKnownSpell
            ||sourceCampfirePoison&&(SourcePoisonCommand(kind)||kind==CommandKind.AdvanceClock||kind==CommandKind.CurePeriodicRider)
            ||sourceCampfireOverwatch&&SourceOverwatchCommand(kind)
            ||sourceCampfireTechniques&&CampfireTechniquesProfile.IsCommand(kind)
            ||sourceCampfireReposition&&CampfireRepositionProfile.IsCommand(kind)
            ||sourceCampfireMelee&&(kind==CommandKind.AttackMeleeWeapon||kind==CommandKind.AttackCreatureFeature
                ||kind==CommandKind.HandleMeleeWeapon||kind==CommandKind.ReleaseMeleeGrip
                ||kind==CommandKind.RespondOpportunityAttack||kind==CommandKind.RespondPress||kind==CommandKind.ResolveKnockout
                ||kind==CommandKind.DropProne||kind==CommandKind.StandFromProne||kind==CommandKind.Disengage
                ||kind==CommandKind.OfferCommandStep||kind==CommandKind.RespondCommandStep);

        private static bool CoordinatedThiefAction(Snapshot s,Command c)=>CampfireCoordinatedProfile.IsSelected(s)
            &&(CampfireCoordinatedProfile.ThiefAction(c.Kind)||c.Kind==CommandKind.Hide&&s.InventoryCombat);

        private NativeCommandConstraintV1 SourceCampfireQueryConstraint(Snapshot s,Command c)
        {
            var outer=WorldOpeningConstraintV1(s,c);if(outer!=null)return outer;
            if(SourceApproachOwnCommand(s,c))return SourceApproachCommandConstraintV1(s,c);
            if(CampfireProtectiveProfile.IsCommand(c.Kind))return SourceProtectiveConstraintV1(s,c);
            if(CampfireGuardianProfile.IsCommand(c.Kind))return SourceGuardianConstraintV1(s,c);
            if(c.Kind==CommandKind.TakeGuard)return GuardConstraint(s,c);
            if(c.Kind==CommandKind.UseTraumaResponse)return TraumaConstraint(s,c);
            if(CampfireWardProfile.Own(c.Kind))return WardConstraint(s,c);
            if(CampfireChantCommands.Own(c.Kind))return SacredChantConstraint(s,c);
            if(CoordinatedThiefAction(s,c))return CoordinatedThiefConstraintV1(s,c);
            if(c.Kind==CommandKind.UseFeint)return SourceFeintConstraintV1(s,c);
            if(CampfireDivineSmiteProfile.IsSelected(s)&&c.Kind==CommandKind.UseDivineSmite)return SourceDivineSmiteConstraintV1(s,c);
            if(CampfireOverwatchProfile.IsSelected(s)&&SourceOverwatchCommand(c.Kind))return SourceOverwatchCommandConstraintV1(s,c);
            if(CampfirePoisonProfile.IsSelected(s)) {
                if(SourcePoisonCommand(c.Kind))return SourcePoisonCommandConstraintV1(s,c);
                if(c.Kind==CommandKind.AdvanceClock)return SourcePoisonClockConstraintV1(s,c);
            }
            if(CampfireMeleeProfile.IsSelected(s)) {
                outer=ActiveLongRestInterruptionV1(s,c);if(outer!=null)return outer;
                if(IsRegularMeleeKindV1(c.Kind))return MeleeInitialConstraintV1(s,c);
                if(IsReactionAssessmentKindV1(c.Kind))return ReactionInitialConstraintV1(s,c);
                if(c.Kind!=CommandKind.BeginFixedEncounter)return GuidanceChoiceConstraintV1(s,c)
                    ??SpellCastingProfile.PhysicalConstraintV1(s,c)??SelectedInitialConstraintV1(s,c);
            }
            if(c.Kind==CommandKind.BeginFixedEncounter)return CalendarEntryConstraintV1(s,c);
            if(!s.InventoryCombat||s.Encounter==null)return SharedUnimplementedConstraintV1(c);
            if(PortableCommand(c.Kind))return BeforeWorkBranchConstraintV1(s,c)??AssessPortableEquipmentConstraintV1(s,c,out _);
            return c.Kind==CommandKind.TacticalStep?TacticalDeclarationCalendarConstraintV1(s,c):BasicCalendarActionConstraintV1(s,c);
        }

        private static bool SourceCampfireShieldItem(Snapshot s,string actor,PortableEquipmentRecord item)
            =>CampfireGenesisProfile.IsSelected(s)&&actor==CampfireSourceRosterContent.Soldier&&item!=null
                &&item.OwnerId==actor&&item.ProfileId=="armor-and-shields.shield"
                &&s.CampfireGenesis.Allocations.Any(x=>x.ActorId==actor&&x.Kind=="PhysicalItem"&&x.ParentId==item.Id
                    &&x.ProfileId==item.ProfileId&&x.Placement=="Worn");

        private static void SynchronizeSourceCampfireShieldHeld(Snapshot s,PortableEquipmentRecord item)
        {
            if(!SourceCampfireShieldItem(s,CampfireSourceRosterContent.Soldier,item))return;
            var actor=CampfireSourceRosterContent.Soldier;var life=s.Lives.Single(x=>x.ActorId==actor);
            var held=life.HeldItems.Where(x=>x!=item.Id);
            if(item.CustodianId==actor&&item.ParentId==""&&(item.Placement==PortablePlacement.Worn||item.HeldHands==1))held=held.Concat(new[]{item.Id});
            var changed=new ActorLifeRecord(life.ActorId,life.MaximumHp,life.Hp,life.TemporaryHp,life.LinkedInjuries,life.Stable,life.Dead,
                life.UsesDeathSaves,life.DeathSuccesses,life.DeathFailures,life.StableUntil,life.LastDeathTurn,life.Prone,held.OrderBy(x=>x,StringComparer.Ordinal));
            s.Lives=s.Lives.Select(x=>x.ActorId==actor?changed:x).ToArray();
        }

        internal static int SourceCampfireHands(Snapshot s,string actor)
        {
            if(CampfireMeleeProfile.IsSelected(s))return SourceMeleeFreeHands(s,actor);
            var life=s.Lives.Single(x=>x.ActorId==actor);
            int native=s.RepeatingCrossbows.Where(x=>x.HeldBy==actor).Sum(x=>x.GripHands)
                +s.PortableEquipment.Where(x=>x.CustodianId==actor&&x.ParentId==""&&x.Placement==PortablePlacement.Carried).Sum(x=>x.HeldHands)
                +(CharacterAdvancementRules.ShieldOccupiesHand(s,actor)?1:0);
            foreach(var allocation in s.CampfireGenesis.Allocations.Where(x=>x.ActorId==actor&&x.Kind=="PhysicalItem"
                &&life.HeldItems.Contains(x.ParentId)&&!s.RepeatingCrossbows.Any(w=>w.Id==x.ParentId)
                &&s.PortableEquipment.Any(p=>p.Id==x.ParentId&&p.CustodianId==actor&&p.ParentId==""
                    &&p.Placement==PortablePlacement.Carried&&p.HeldHands==0)))
                native+=allocation.Placement=="HeldTwoHands"?2:allocation.Placement=="HeldOneHand"?1:0;
            // Preserve the negative occupancy used by the existing Shield Trained
            // attack exception; clamping would invent a free loading hand.
            return 2-native;
        }

        private static NativeCommandConstraintV1 SourceCampfireMovementConstraint(Snapshot s,Command c)
        {
            if(CampfireMeleeProfile.IsSelected(s))return null;
            if(c.Kind!=CommandKind.TacticalStep||!s.InventoryCombat)return null;
            var actor=s.Actors.SingleOrDefault(x=>x.Id==c.Actor);if(actor==null)return null;
            var from=new CombatCell(actor.X,actor.Y);var to=new CombatCell(c.X,c.Y);
            // Heavy Blow and the party's actual melee weapons have no admitted native
            // reaction producer in this composition increment. Do not substitute an
            // unarmed/Club reaction or silently forfeit a possible attack opportunity.
            bool unsupported=s.Actors.Where(x=>x.Id!=c.Actor&&!SoldierTacticalFeatures.IsAlly(s,c.Actor,x.Id))
                .Any(x=>ActorLifeRules.CanAct(s,x.Id)&&s.TacticalActors.Any(t=>t.ActorId==x.Id&&t.ReactionAvailable)
                    &&PlanarCombatGeometry.DistanceFeet(from,new CombatCell(x.X,x.Y))<=5
                    &&PlanarCombatGeometry.DistanceFeet(to,new CombatCell(x.X,x.Y))>5);
            return unsupported?new NativeCommandConstraintV1("SourceCampfireReactionCapabilityUnavailable",
                "engine/com.decennium.foundation/Laboratory/Model/CampfireSourceScenario.cs",100):null;
        }

        private IEnumerable<Command> DiscoverSourceCampfire(Snapshot s,Authority authority,string actor,bool clocksOnly=false)
        {
            if(!CampfireGenesisProfile.IsSelected(s)||!s.Actors.Any(x=>x.Id==actor))yield break;
            if(wardCampfire&&s.InventoryCombat){
                foreach(var command in DiscoverWard(s,actor))yield return command;
                if(s.SourceWard.PendingRevision!=0)yield break;
            }
            if(sourceCampfireProtective) {
                foreach(var command in DiscoverSourceProtective(s,actor))yield return command;
                if(s.SourceProtective?.Pending!=null)yield break;
            }
            if(sourceCampfireApproach&&!s.InventoryCombat) {
                if(sourceCampfireCompletion&&s.SourceApproach.Entry!=null)yield break;
                foreach(var command in DiscoverSourceApproach(s,authority,actor,clocksOnly))yield return command;
                yield break;
            }
            if(coordinatedCampfire&&actor==CampfireSourceRosterContent.Thief&&s.Encounter?.CurrentActor==actor
                &&CampfireCoordination.BackstabPlan(s) is Command plan)
                yield return CancelBackstab(s,plan);
            if(sourceCampfireApproach)
                foreach(var command in DiscoverSourceApproachOpeningExecution(s,actor))yield return command;
            if(sourceCampfirePoison) {
                if(!CampfirePoisonProfile.IsLocal(s,actor))yield break;
                foreach(var command in DiscoverSourcePoison(s,authority,actor))yield return command;
                if(!s.SourcePoison.EnemiesLocal) {
                    if(s.SourcePoison.Active==null&&authority.CanModifyWorld)yield return new Command("poison.option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".entry",actor,s.Revision,CommandKind.BeginFixedEncounter);
                    yield break;
                }
                foreach(var rider in s.PeriodicRiders.Where(x=>x.Present&&(x.ProfileId=="thief.bloodleech.bleed"
                    ||CampfireOverwatchProfile.IsSelected(s)&&SourceOverwatchRules.IsBleed(x)))) {
                    var medicine=new Command("poison.option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".medicine."+rider.Id,actor,s.Revision,CommandKind.CurePeriodicRider,rider.Id);
                    if(AssessPeriodicMedicineConstraintV1(s,medicine,out _,out _,out _,out _)==null)yield return medicine;
                }
            }
            if(sourceCampfireOverwatch) {
                foreach(var command in DiscoverSourceOverwatch(s,actor))yield return command;
                if(s.OverwatchRiderChoices.Any(x=>x.Status==OverwatchRiderChoiceStatus.Pending)
                    ||NextPostStepChoice(s)==PostStepChoiceKind.Overwatch)yield break;
            }
            if(sourceCampfireSmite) {
                foreach(var command in DiscoverSourceSmite(s,authority,actor))yield return command;
                if(s.SourceSmite.PendingHit!=null||CampfireSmiteProfile.PendingAllocation(s)!=null)yield break;
            }
            if(sourceCampfireHealing) {
                foreach(var command in DiscoverSourceHealing(s,actor))yield return command;
                if(s.MercyPending!=null)yield break;
            }
            if(sourceCampfireConsecration)
                foreach(var command in DiscoverSourceConsecration(s,actor))yield return command;
            if(sourceCampfireInvocation)
                foreach(var command in DiscoverSourceInvocation(s,actor))yield return command;
            if(sourceCampfireGuardian)
                foreach(var command in DiscoverSourceGuardian(s,actor))yield return command;
            if(coordinatedCampfire&&s.InventoryCombat&&actor==CampfireSourceRosterContent.Thief)
                foreach(var command in DiscoverCoordinatedThief(s,actor))yield return command;
            if(bulwarkCampfire&&s.InventoryCombat&&authority.Principal=="camp.player"
                &&actor==CampfireBulwarkProfile.OwnerId&&authority.Controls(actor)&&s.Encounter?.CurrentActor==actor)
                yield return new Command("guard."+s.Revision.ToString(CultureInfo.InvariantCulture),actor,s.Revision,CommandKind.TakeGuard);
            if(medicCampfire&&s.InventoryCombat&&authority.Principal=="camp.player"
                &&authority.Controls(actor)&&authority.MayUseInventory(CampfireMedicProfile.OwnerId))
                foreach(var command in DiscoverTrauma(s,actor))
                    if(authority.Controls(command.Target))yield return command;
            if(chantCampfire)
                foreach(var command in DiscoverSacredChant(s,actor))yield return command;
            if(sourceCampfireFeint)
                foreach(var command in DiscoverSourceFeint(s,actor))yield return command;
            if(sourceCampfireDivineSmite)
                foreach(var command in DiscoverSourceDivineSmite(s,actor))yield return command;
            if(sourceCampfireLayOnHands)
                foreach(var command in DiscoverSourceLayOnHands(s,authority,actor))yield return command;
            if(sourceCampfireBlessing)
                foreach(var command in DiscoverSourceBlessing(s,authority,actor))yield return command;
            if(sourceCampfireMelee) {
                foreach(var command in DiscoverSourceMelee(s,actor))yield return command;
                if(PendingCalendarChoice(s))yield break;
            }
            int index=0;
            Command Make(CommandKind kind,string target="",int x=0,int y=0,CombatRequest combat=null,RangedRequest ranged=null,InventoryRequest inventory=null)
                =>new Command("camp.option."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."+(index++).ToString(CultureInfo.InvariantCulture),
                    actor,s.Revision,kind,target,x,y,combat:combat,ranged:ranged,inventory:inventory);
            if(!s.InventoryCombat) {yield return Make(CommandKind.BeginFixedEncounter);yield break;}
            if(s.Encounter==null||s.Encounter.CurrentActor!=actor||PendingCalendarChoice(s))yield break;
            string turn=s.Encounter.CurrentTurnId;
            // Keep every pre-existing option identity stable for replay and exact retries.
            if(sourceCampfireCompletion&&authority.CanModifyWorld&&ResolvedConflict(s)
                &&s.SourceApproach.Opening?.Status!=SourceOpeningIntentStatus.Pending)
                yield return new Command("camp.finish."+s.Revision.ToString(CultureInfo.InvariantCulture),actor,s.Revision,CommandKind.EndFixedEncounter,turn);
            yield return Make(CommandKind.EndRegularTurn,turn);
            foreach(CombatStance stance in Enum.GetValues(typeof(CombatStance)))
                yield return Make(CommandKind.SelectCombatStance,combat:new CombatRequest(turn,stance:(int)stance));
            var body=s.Actors.Single(x=>x.Id==actor);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)if(x!=0||y!=0)
                yield return Make(CommandKind.TacticalStep,turn,body.X+x,body.Y+y);
            // A retained source133 position lies between anchors. Returning to its
            // From endpoint is real paid movement even though the integer anchor is
            // unchanged; the ordinary eight-neighbor loop cannot discover that choice.
            if(CampfireApproachProfile.IsSelected(s)) {
                var edge=s.WorldTraversals.SingleOrDefault(x=>x.ActorId==actor&&SourceApproachSpatial.RetainedEntryPose(s,x));
                if(edge!=null&&edge.DistanceFeet>default(RuleQuantity))
                    yield return Make(CommandKind.TacticalStep,turn,edge.FromX,edge.FromY);
            }
            if(actor!=CampfireSourceRosterContent.Soldier)yield break;
            if(sourceCampfireCommander)
                foreach(var command in DiscoverCommander(s,actor))yield return command;
            if(sourceCampfireReposition&&CampfireRepositionProfile.Owns(s,actor)) {
                yield return Make(CommandKind.ActivateTacticalReposition,turn);
                if(CharacterAdvancementRules.RepositionBudget(s,actor,s.Encounter.TurnOrdinal)>0)
                    for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)if(x!=0||y!=0)
                        yield return Make(CommandKind.TacticalRepositionStep,turn,body.X+x,body.Y+y);
            }
            foreach(var shield in s.PortableEquipment.Where(x=>SourceCampfireShieldItem(s,actor,x))) {
                yield return Make(CommandKind.DoffPortableShield,shield.Id);
                yield return Make(CommandKind.EquipPortableItem,shield.Id);
                yield return Make(CommandKind.HandlePortableEquipment,shield.Id,inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Drop));
                yield return Make(CommandKind.HandlePortableEquipment,shield.Id,inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Pickup));
            }
            var weapon=s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==CampfireSourceRosterContent.SoldierWeaponId&&x.CustodianId==actor&&x.HeldBy==actor);
            if(weapon==null)yield break;
            foreach(var lot in s.AmmunitionLots.Where(x=>x.OwnerId==actor&&x.CustodianId==actor&&x.Accessible&&x.AvailableQuantity>0)) {
                int amount=RepeatingFiveMagazine.ReloadMaximum(s,weapon,lot);
                if(amount>0)yield return Make(CommandKind.ReloadRepeatingCrossbow,ranged:new RangedRequest(turn,weapon.Id,lot.Id,amount));
            }
            foreach(string target in CampfireSourceScenario.Enemies) {
                yield return Make(CommandKind.AttackRepeatingCrossbow,target,ranged:new RangedRequest(turn,weapon.Id,"",0));
                if(SoldierSniperShotRules.Owns(s,actor))yield return Make(CommandKind.SniperShot,target,ranged:new RangedRequest(turn,weapon.Id,"",0));
                if(sourceCampfireTechniques)foreach(var technique in new[]{CommandKind.CoveringFire,CommandKind.WarningShot})
                    if(CampfireTechniquesProfile.Owns(s,actor,technique))
                        yield return Make(technique,target,ranged:new RangedRequest(turn,weapon.Id,"",0));
            }
        }

        private string ValidateSourceCampfire(Snapshot s,Func<string> verifyHistory)
        {
            if(!CampfireGenesisProfile.IsSelected(s)||s.SchemaVersion!=Snapshot.SharedCharacterAdvancementSchema
                ||s.ContentFingerprint!=ContentFingerprint||s.Receipts.Length!=s.Revision||s.Clubs.Length!=0
                ||s.WorldSchedule==null||!sourceCampfireApproach&&!s.WorldSchedule.Order.SequenceEqual(CampfireSourceScenario.Order,StringComparer.Ordinal)
                ||s.ConnectedClericRp||s.FerryWraith!=null)return "InvalidSourceCampfireState";
            // These fixed historical grants are immutable and local to this one
            // validation. Live commands always require their caller's current authority.
            Authority players=null,enemies=null,preparationClock=null,approachClock=null;
            foreach(var receipt in s.Receipts) {
                var c=CommandHistory.Read(receipt);
                var grant=receipt.Principal=="camp.player"?(players??=CampfireSourceScenario.PlayerAuthority())
                    :receipt.Principal=="camp.enemies"?(enemies??=CampfireSourceScenario.EnemyAuthority())
                    :sourceCampfirePoison&&receipt.Principal=="camp.preparation-clock"&&c.Kind==CommandKind.AdvanceClock?(preparationClock??=CampfireSourceScenario.PreparationClockAuthority())
                    :sourceCampfireApproach&&receipt.Principal=="camp.approach-clock"&&c.Kind==CommandKind.AdvanceClock?(approachClock??=CampfireSourceScenario.ApproachClockAuthority()):null;
                if(grant==null||!grant.Controls(c.Actor)||!SourceCampfireCommand(c.Kind))return "InvalidSourceCampfireAuthorityHistory";
            }
            return verifyHistory();
        }
    }
}
#endif
