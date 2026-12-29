#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Two explicitly aligned Medium numerical actors, ordinary unarmored AC, one held Standard
    /// Club each, no proficiency grants, armor, shield, independent conditions, damage defenses, features,
    /// effects or extra attacks. Optional schema11 adds an explicit tactical arena, ordinary unarmed/OA,
    /// Press and an optional third actor. The legacy stationary profiles retain their original scope.
    /// This is a bounded source test, not full character creation or combat.</summary>
    public sealed partial class TestOnlyClubAttackPolicy : ICommandPolicy
    {
        public const string ClubProfile="TEST_ONLY.standard-club",ActorClub="TEST_ONLY.actor-club",CompanionClub="TEST_ONLY.companion-club";
        private readonly TestOnlyActorLifePolicy life;
        private readonly TestOnlyEncounterPolicy encounter;
        private readonly TacticalCombatFixture tactical;
        private readonly HashSet<string> deferredConditionTargets;
        private TestOnlyFillingPolicy inventory=new TestOnlyFillingPolicy(movableVessels:true);
        private readonly int companionX,companionY;
        private readonly int? actorBaseSpeed,companionBaseSpeed;
        private bool Posture=>actorBaseSpeed.HasValue;
        public bool TestOnly=>true;
        public string ContentFingerprint { get; }
        public TestOnlyClubAttackPolicy(long actorHp=26,long companionHp=26,long actorTemporaryHp=0,long companionTemporaryHp=0,
            uint seed=1,RuleTime origin=default,int companionX=1,int companionY=0,bool actorProne=false,bool companionProne=false,
            int? actorBaseWalkingSpeed=null,int? companionBaseWalkingSpeed=null,TacticalCombatFixture tactical=null,ConditionCombatFixture conditions=null,
            string[] deferredConditionTargets=null)
        {
            if(actorHp<1||actorHp>26||companionHp<1||companionHp>26||companionX<1||companionX>4||companionY<0||companionY>1||companionY==1&&companionX!=1)
                throw new ArgumentException("Unsupported initial club fixture facts.");
            if(actorBaseWalkingSpeed.HasValue!=companionBaseWalkingSpeed.HasValue||actorBaseWalkingSpeed<0||companionBaseWalkingSpeed<0)
                throw new ArgumentException("Supply both explicit nonnegative fixture walking Speeds, or neither.");
            actorBaseSpeed=actorBaseWalkingSpeed;companionBaseSpeed=companionBaseWalkingSpeed;
            this.tactical=tactical;this.conditions=conditions;
            this.deferredConditionTargets=new HashSet<string>(deferredConditionTargets??Array.Empty<string>(),StringComparer.Ordinal);
            if(conditions!=null&&tactical==null)throw new ArgumentException("Conditions require the explicit tactical fixture.");
            if(tactical!=null&&!Posture)throw new ArgumentException("Tactical movement requires explicit walking Speeds.");
            if(tactical?.Third!=null&&((tactical.Third.X==0&&tactical.Third.Y==0)||(tactical.Third.X==companionX&&tactical.Third.Y==companionY)))throw new ArgumentException("Third actor overlaps an initial body.");
            encounter=new TestOnlyEncounterPolicy(tactical!=null,tactical?.Third==null?new[]{TestOnlyPolicy.ActorId,TestOnlyPolicy.CompanionId}:new[]{TestOnlyPolicy.ActorId,TestOnlyPolicy.CompanionId,AdditionalTacticalActor.Id});
            life=new TestOnlyActorLifePolicy(new LifeState(26,actorHp,actorTemporaryHp),new LifeState(26,companionHp,companionTemporaryHp),origin,seed,
                actorProne:actorProne,companionProne:companionProne);this.companionX=companionX;this.companionY=companionY;
            string key="club-attack-v1|"+life.ContentFingerprint+"|"+N(companionX)+"|"+N(companionY);
            if(Posture)key+="|posture-v1|"+N(actorBaseSpeed.Value)+"|"+N(companionBaseSpeed.Value);
            if(tactical!=null)key+="|"+tactical.Fingerprint;
            if(conditions!=null)key+="|"+conditions.Fingerprint;
            using(var sha=SHA256.Create())ContentFingerprint="TEST_ONLY.club-v1-"+string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(key)).Select(b=>b.ToString("x2",CultureInfo.InvariantCulture)));
        }
        private static string N(long n)=>n.ToString(CultureInfo.InvariantCulture);
        internal void RegisterDeferredConditionTarget(string actorId) => deferredConditionTargets.Add(actorId);
        internal void ConfigureCropWorkers(string[] workerIds)
        {
            if(workerIds==null||workerIds.Length==0)throw new ArgumentException("At least one crop worker is required.",nameof(workerIds));
            inventory=new TestOnlyFillingPolicy(movableVessels:true,cropPolicy:new TestOnlyCropPolicy(workerIds:workerIds));
        }
        public Snapshot Initial()
        {
            var s=life.Initial();s.SchemaVersion=Snapshot.ClubAttackSchema;s.ContentFingerprint=ContentFingerprint;
            foreach(var a in s.Actors){a.X=a.Id==TestOnlyPolicy.ActorId?0:companionX;a.Y=a.Id==TestOnlyPolicy.ActorId?0:companionY;}
            if(tactical?.Third!=null) {
                var third=tactical.Third;var original=s.Characters[0];
                s.Actors=s.Actors.Concat(new[]{new ActorState{Id=AdditionalTacticalActor.Id,X=third.X,Y=third.Y}}).ToArray();
                s.Characters=s.Characters.Concat(new[]{new ActorCharacterRecord(AdditionalTacticalActor.Id,original.ProfileId,original.Abilities,original.Levels)}).ToArray();
                s.Lives=s.Lives.Concat(new[]{ActorLifeRules.Record(AdditionalTacticalActor.Id,new LifeState(third.MaximumHp,third.Hp),false)}).ToArray();
            }
            if(Posture){s.SchemaVersion=tactical==null?Snapshot.PostureSchema:Snapshot.TacticalMovementSchema;s.ActorMovement=s.Actors.Select(a=>new ActorMovementRecord(a.Id,a.Id==TestOnlyPolicy.ActorId?actorBaseSpeed.Value:a.Id==TestOnlyPolicy.CompanionId?companionBaseSpeed.Value:tactical.Third.WalkingSpeed)).ToArray();}
            if(tactical!=null)s.TacticalActors=s.Actors.Select(a=>new ActorTacticalRecord(a.Id)).ToArray();
            s.Clubs=s.Actors.Select(a=>new ClubInstance(a.Id==TestOnlyPolicy.ActorId?ActorClub:a.Id==TestOnlyPolicy.CompanionId?CompanionClub:AdditionalTacticalActor.ClubId,ClubProfile,a.Id,a.Id,a.Id,a.X,a.Y)).ToArray();
            s.Lives=s.Lives.Select(l=>ActorLifeRules.Record(l.ActorId,ActorLifeRules.Read(l),l.Prone,new[]{s.Clubs.Single(w=>w.HeldBy==l.ActorId).Id})).ToArray();
            if(conditions!=null)InitializeConditions(s);return s;
        }
        public static StanceSelectionRecord ActiveStance(Snapshot s,string actor)=>s.Stances.LastOrDefault(t=>t.ActorId==actor&&s.RuleClock<t.ExpiresAt);
        public static DodgeRecord ActiveDodge(Snapshot s,string actor)=>s.SchemaVersion>=Snapshot.DodgeSchema?s.Dodges.LastOrDefault(d=>d.ActorId==actor&&s.RuleClock<d.ExpiresAt):null;
        public static bool DodgeEffective(Snapshot s,string actor)
        {
            if(ActiveDodge(s,actor)==null)return false;
            var life=s.Lives.SingleOrDefault(x=>x.ActorId==actor);
            return life!=null&&!life.Dead&&life.Hp>0&&WalkingSpeed(s,actor)>0&&!ConditionsFor(s,actor).View().Clauses.Incapacitated;
        }
        public static PressRecord ActivePress(Snapshot s,string actor)=>s.Presses.SingleOrDefault(p=>p.ActorId==actor&&s.RuleClock<p.ExpiresAt);
        public static bool ActionSpent(Snapshot s)=>s.WorldSchedule!=null&&s.Encounter!=null?s.WorldIntervals.Single(x=>x.ActorId==s.Encounter.CurrentActor).ActionSpent:FixedEncounterRules.ActionSpent(s)||s.Encounter!=null&&s.MeleeAttacks.Any(a=>a.TurnOrdinal==s.Encounter.TurnOrdinal&&!a.Opportunity&&EncounterHistory.InCurrent(s,a.Revision))
            ||s.Encounter!=null&&s.TacticalActors.Any(a=>a.ActorId==s.Encounter.CurrentActor&&a.DisengageTurn==s.Encounter.TurnOrdinal)
            ||s.Encounter!=null&&s.Dodges.Any(d=>d.ActorId==s.Encounter.CurrentActor&&d.TurnOrdinal==s.Encounter.TurnOrdinal&&EncounterHistory.InCurrent(s,d.Revision));
        internal string AssessDodgeAction(Snapshot s,Command c)=> AssessDodgeActionFailureV1(s,c)?.Code;

        internal NativeResolutionFailureV1 AssessDodgeActionFailureV1(Snapshot s,Command c)=>AssessDodgeConstraintV1(s,c);
        private NativeCommandConstraintV1 AssessDodgeConstraintV1(Snapshot s,Command c)
        {
            if(s.SchemaVersion<Snapshot.DodgeSchema)return new NativeCommandConstraintV1("DodgeRequiresSchema56", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 90);
            if(s.Encounter==null)return new NativeCommandConstraintV1("DodgeRequiresEncounter", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 91);
            if(c.Inventory!=null||c.Combat==null||c.X!=0||c.Y!=0||c.Target!=""||c.Actor!=s.Encounter.CurrentActor
                ||c.Combat.TurnId!=s.Encounter.CurrentTurnId||c.Combat.WeaponId!=""||c.Combat.Stance!=0
                ||c.Combat.Knockout!=AttackKnockoutMode.OrdinaryOutcome||c.Combat.Choice
                ||c.Combat.PressInstruction!=PressHitInstruction.ArmOrReplace)return new NativeCommandConstraintV1("InvalidDodgeRequest", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 95);
            if(s.MeleeAttacks.Any(a=>a.Pending)||tactical!=null&&(PendingMove(s)!=null||CurrentPressOffer(s)!=null))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 96);
            if(!ActorLifeRules.CanAct(s,c.Actor))return new NativeCommandConstraintV1("ActorCannotAct", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 97);
            var restriction=ConditionActionConstraintV1(s,c.Kind,c.Actor);if(restriction!=null)return restriction;
            if(ActionSpent(s))return new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 99);
            if(s.Dodges.Length>=CombatHistoryCapacity.For(s).Turns)return new NativeCommandConstraintV1("DodgeHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 100);
            return null;
        }
        private bool Admitted(CommandKind k)=>k==CommandKind.AdvanceClock||k==CommandKind.BeginFixedEncounter||k==CommandKind.EndRegularTurn
            ||k==CommandKind.EncounterDash||k==CommandKind.SelectCombatStance||k==CommandKind.AttackClub||k==CommandKind.ResolveKnockout||k==CommandKind.Dodge
            ||Posture&&(k==CommandKind.StandFromProne||k==CommandKind.DropProne)
            ||conditions!=null&&k==CommandKind.DispatchConditionEvent
            ||tactical!=null&&(k==CommandKind.AttackMeleeWeapon||k==CommandKind.AttackUnarmed||k==CommandKind.AttackCreatureFeature||k==CommandKind.TacticalStep||k==CommandKind.TacticalRepositionStep||k==CommandKind.RespondOpportunityAttack||k==CommandKind.RespondPress||k==CommandKind.Disengage);
        public static long WalkingSpeed(Snapshot s,string actor)
        {
            var m=s.ActorMovement.Single(x=>x.ActorId==actor);var l=s.Lives.Single(x=>x.ActorId==actor);
            var strain=ExpeditionStrainRules.Current(s,actor);
            long flat=(ActiveStance(s,actor)?.Kind==CombatStance.Guarded?-5:0)-(l.LinkedInjuries.Contains((int)Injury.MobilityTrauma)?5:0)
                -(l.LinkedInjuries.Count==3?10:0)-CharacterAdvancementRules.ArmorStrengthSpeedPenalty(s,actor)
                +strain.FlatSpeedModifier;
            long speed=l.Dead||l.Hp==0?0:WithConditions(s)?PlaytestConditions.EffectiveSpeed(m.BaseWalkingSpeed,flat,CombatConditions(s,actor)):Math.Max(0,m.BaseWalkingSpeed+flat);
            if(s.SchemaVersion>=Snapshot.OverwatchExecutionSchema&&s.OverwatchRiderChoices.Any(x=>x.TargetId==actor
                &&x.Choice==OverwatchRider.Snare&&x.Status==OverwatchRiderChoiceStatus.Resolved&&s.Encounter!=null
                &&s.Encounter.TurnOrdinal<=x.ExpiresAfterTurnOrdinal))speed=Math.Max(0,speed-10);
            if(s.SchemaVersion>=Snapshot.SuppressionFireSchema&&s.SuppressionSlows.Any(x=>x.TargetActorId==actor
                &&x.Status==SuppressionSlowStatus.Active&&s.WorldSchedule.ProcessedSlot<=x.ExpirySlot))speed=Math.Max(0,speed-10);
            speed=SourcePoisonRules.AdjustSpeed(s,actor,speed);
            if(s.SchemaVersion>=Snapshot.PortableEquipmentSchema&&speed>0&&PortableEquipmentRules.IsBurdened(s,actor))
                speed=PlaytestCarrying.SpeedWithBurden(new RuleQuantity(speed),true).Numerator;
            if(!s.InventoryCombat&&speed>0&&strain.SlowTravel)speed/=2;
            return speed;
        }
        public static MovementLedger WalkingLedger(Snapshot s)
        {
            if(s.WorldSchedule!=null)throw new ArgumentException("Use exact shared-world movement ledger.");
            if(s.Encounter==null)throw new ArgumentException("No current regular turn.");
            var m=s.ActorMovement.Single(x=>x.ActorId==s.Encounter.CurrentActor);
            if(m.TurnOrdinal!=s.Encounter.TurnOrdinal)throw new ArgumentException("Movement turn is not current.");
            return new MovementLedger(m.Spent,s.EncounterDashes.Count(d=>d.TurnOrdinal==m.TurnOrdinal&&EncounterHistory.InCurrent(s,d.Revision)));
        }
        internal static RuleQuantity RemainingMovement(Snapshot s,string actor) {
            if(s.WorldSchedule==null)return new RuleQuantity(WalkingLedger(s).Remaining(WalkingSpeed(s,actor)));
            var a=s.WorldIntervals.Single(x=>x.ActorId==actor);var maximum=new RuleQuantity(WalkingSpeed(s,actor)).Scale(a.DashPaid?2:1);
            return maximum>a.MovementSpent?maximum-a.MovementSpent:default;
        }
        private static void SpendMovement(Snapshot s,string actor,long cost) {
            if(s.WorldSchedule!=null) {
                if(new RuleQuantity(cost)>RemainingMovement(s,actor))throw new ArgumentException("Insufficient shared movement.");
                s.WorldIntervals=s.WorldIntervals.Select(a=>a.ActorId==actor?a.Spend(new RuleQuantity(cost)):a).ToArray();
                NativeExecutionCaptureV1.Record(s,actor,NativeExecutionEventKindV1.MovementFeet,new RuleQuantity(cost));return;
            }
            var ledger=WalkingLedger(s).Spend(cost,WalkingSpeed(s,actor));
            s.ActorMovement=s.ActorMovement.Select(m=>m.ActorId==actor?new ActorMovementRecord(m.ActorId,m.BaseWalkingSpeed,m.TurnOrdinal,ledger.Spent):m).ToArray();
            NativeExecutionCaptureV1.Record(s,actor,NativeExecutionEventKindV1.MovementFeet,new RuleQuantity(cost));
        }
        private static void StartMovement(Snapshot s)
        {
            if(s.SchemaVersion>=Snapshot.TacticalMovementSchema)StartTactical(s);
            if(s.SchemaVersion<Snapshot.PostureSchema)return;
            s.ActorMovement=s.ActorMovement.Select(m=>m.ActorId==s.Encounter.CurrentActor?new ActorMovementRecord(m.ActorId,m.BaseWalkingSpeed,s.Encounter.TurnOrdinal):m).ToArray();
        }
        internal static bool HasStance(Snapshot s)=>s.Stances.Any(t=>t.TurnOrdinal==s.Encounter.TurnOrdinal&&EncounterHistory.InCurrent(s,t.Revision));
        public string Resolve(Snapshot s, Command c) => ResolveFailureV1(s,c)?.Code;

        internal NativeResolutionFailureV1 ResolveFailureV1(Snapshot s, Command c) => ResolveFailureV1(s, c, assessTactical: false);

        internal string Resolve(Snapshot s, Command c, bool assessTactical)
        => ResolveFailureV1(s,c,assessTactical)?.Code;

        internal NativeResolutionFailureV1 ResolveFailureV1(Snapshot s, Command c, bool assessTactical)
        {
            var opening=BodyOpeningConstraintV1(s,c,out bool combat);if(opening!=null)return opening;
            var pending=s.MeleeAttacks.SingleOrDefault(a=>a.Pending);
            if(pending!=null) {
                var knockoutKindFailure=BodyKnockoutKindConstraintV1(c);if(knockoutKindFailure!=null)return knockoutKindFailure;
                NativeResolutionFailureV1 choiceError=CompleteFailureV1(s,c,pending);if(choiceError==null&&tactical!=null)AdvanceTacticalFlow(s);return choiceError;
            }
            if(c.Kind==CommandKind.DispatchConditionEvent)return DispatchConditionFailureV1(s,c);
            if(tactical!=null&&(PendingMove(s)!=null||CurrentPressOffer(s)!=null))return ResolveTacticalChoiceFailureV1(s, c, assessTactical);
            var noMovementChoice=BodyNoMovementChoiceConstraintV1(c);if(noMovementChoice!=null)return noMovementChoice;
            var noKnockout=BodyNoKnockoutConstraintV1(c);if(noKnockout!=null)return noKnockout;
            if(c.Kind==CommandKind.BeginFixedEncounter||c.Kind==CommandKind.AdvanceClock) {
                NativeResolutionFailureV1 error=encounter.ResolveFailureV1(s,c);if(error!=null)return error;
                AdvanceConditions(s);
                if(c.Kind==CommandKind.BeginFixedEncounter){StartMovement(s);ActorLifeRules.RegularStart(s,0);}return null;
            }
            var e=s.Encounter;
            var regularTurnFailure=BodyRegularTurnConstraintV1(s,c,combat);if(regularTurnFailure!=null)return regularTurnFailure;
            if(c.Kind==CommandKind.EndRegularTurn) {
                if(Aware(s,c.Actor)&&!HasStance(s))return "StanceRequired";
                NativeResolutionFailureV1 error=encounter.ResolveFailureV1(s,c);if(error!=null)return error;
                AdvanceConditions(s);StartMovement(s);ActorLifeRules.RegularStart(s,s.Encounter.TurnOrdinal);return null;
            }
            var ability=BodyAbilityConstraintV1(s,c);if(ability!=null)return ability;
            if(c.Kind==CommandKind.StandFromProne||c.Kind==CommandKind.DropProne) {
                var posture=BodyPostureConstraintV1(s,c);if(posture!=null)return posture;
                var before=s.Lives.Single(l=>l.ActorId==c.Actor);bool standing=c.Kind==CommandKind.StandFromProne;
                if(standing) {
                    long speed=WalkingSpeed(s,c.Actor);
                    SpendMovement(s,c.Actor,speed/2);
                }
                // Dropping voluntarily changes no position, spent cost or stance allowance. Zero Speed alone does not prohibit it.
                if(WithConditions(s)) {
                    if(standing)AppendCondition(s,c.Actor,ConditionOperation.Cure("host.stand."+N(s.Revision+1),
                        new ConditionStamp(s.RuleClock),"Prone"));
                    else AddPhysicalProne(s,c.Actor,"voluntary-prone");
                } else s.Lives=s.Lives.Select(l=>l.ActorId==c.Actor?ActorLifeRules.Record(l.ActorId,ActorLifeRules.Read(l),!standing,l.HeldItems):l).ToArray();return null;
            }
            if(c.Kind==CommandKind.SelectCombatStance) {
                var stanceFailure=BodyStanceConstraintV1(s,c);if(stanceFailure!=null)return stanceFailure;
                if (assessTactical) return null;
                s.Stances=s.Stances.Concat(new[]{new StanceSelectionRecord(c.Actor,s.Revision+1,e.TurnOrdinal,(CombatStance)c.Combat.Stance,e.NextOwnStart(e.TurnOrdinal))}).ToArray();return null;
            }
            if(c.Kind==CommandKind.Dodge) {
                NativeResolutionFailureV1 failure=AssessDodgeActionFailureV1(s,c);if(failure!=null)return failure;
                s.Dodges=s.Dodges.Concat(new[]{new DodgeRecord(c.Actor,s.Revision+1,e.TurnOrdinal,
                    e.NextOwnStart(e.TurnOrdinal))}).ToArray();return null;
            }
            if(c.Kind==CommandKind.TacticalStep) {
                var stepFailure=BodyOrdinaryStepConstraintV1(s,c);if(stepFailure!=null)return stepFailure;
                return BeginOrdinaryStepFailureV1(s, c, assessTactical);
            }
            if(c.Kind==CommandKind.TacticalRepositionStep) {
                var stepFailure=BodyRepositionStepConstraintV1(s,c);if(stepFailure!=null)return stepFailure;
                return BeginTacticalRepositionStepFailureV1(s,c);
            }
            var spent=BodyActionSpentConstraintV1(s);if(spent!=null)return spent;
            if(c.Kind==CommandKind.Disengage) {
                var disengage=BodyDisengageConstraintV1(s,c);if(disengage!=null)return disengage;
                var actor=TacticalActor(s,c.Actor);SetTactical(s,new ActorTacticalRecord(actor.ActorId,actor.LastRegularStart,actor.ReactionAvailable,actor.MobileFeet,actor.PressConsumed,e.TurnOrdinal));return null;
            }
            if(c.Kind==CommandKind.EncounterDash)return encounter.ResolveFailureV1(s,c);
            var stance=AttackStanceConstraintV1(s);if(stance!=null)return stance;
            return AttackFailureV1(s, c, assessTactical: assessTactical);
        }
        private NativeCommandConstraintV1 BodyOrdinaryStepConstraintV1(Snapshot s,Command c)
        {
            var e=s.Encounter;
                if(c.Target!=e.CurrentTurnId)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 218);
                if(!HasStance(s))return new NativeCommandConstraintV1("StanceRequired", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 219);
            return null;
        }
        private NativeCommandConstraintV1 BodyRepositionStepConstraintV1(Snapshot s,Command c)
        {
            var e=s.Encounter;
                if(c.Target!=e.CurrentTurnId)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 223);
            return null;
        }
        internal NativeCommandConstraintV1 AssessBodyMovementConstraintV1(Snapshot s,Command c)
        {
            var failure=BodyNonResponseActionConstraintV1(s,c);if(failure!=null)return failure;
            return c.Kind==CommandKind.TacticalStep
                ?BodyOrdinaryStepConstraintV1(s,c)??AssessTacticalMovementConstraintV1(s,c,out _)
                :BodyRepositionStepConstraintV1(s,c)??AssessRepositionStepConstraintV1(s,c);
        }
        private NativeCommandConstraintV1 BodyOpeningConstraintV1(Snapshot s,Command c,out bool combat)
        {
            combat=false;
            if(!Admitted(c.Kind))return new NativeCommandConstraintV1("ClubCommandNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 158);
            combat=c.Kind==CommandKind.SelectCombatStance||c.Kind==CommandKind.AttackClub||c.Kind==CommandKind.AttackMeleeWeapon||c.Kind==CommandKind.ResolveKnockout
                ||c.Kind==CommandKind.AttackUnarmed||c.Kind==CommandKind.AttackCreatureFeature||c.Kind==CommandKind.RespondOpportunityAttack||c.Kind==CommandKind.RespondPress||c.Kind==CommandKind.Dodge;
            if(c.Inventory!=null||combat!=(c.Combat!=null))return new NativeCommandConstraintV1("UnexpectedCombatPayload", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 161);
            return null;
        }
        private static NativeCommandConstraintV1 BodyRegularTurnConstraintV1(Snapshot s,Command c,bool combat)
        {
            var e=s.Encounter;bool moveCommand=c.Kind==CommandKind.TacticalStep||c.Kind==CommandKind.TacticalRepositionStep;
            if(e==null||c.Actor!=e.CurrentActor||!moveCommand&&(c.X!=0||c.Y!=0)||combat&&c.Combat.TurnId!=e.CurrentTurnId)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 178);
            return null;
        }
        private static NativeCommandConstraintV1 BodyAbilityConstraintV1(Snapshot s,Command c)
        {
            if(!ActorLifeRules.CanAct(s,c.Actor))return new NativeCommandConstraintV1("ActorCannotAct", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 184);
            var restriction=ConditionActionConstraintV1(s,c.Kind,c.Actor);if(restriction!=null)return restriction;
            return null;
        }
        private static NativeCommandConstraintV1 BodyPostureConstraintV1(Snapshot s,Command c)
        {
            var e=s.Encounter;
                if(c.Target!=e.CurrentTurnId)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 187);
                var before=s.Lives.Single(l=>l.ActorId==c.Actor);bool standing=c.Kind==CommandKind.StandFromProne;
                if(standing&&!HasStance(s))return new NativeCommandConstraintV1("StanceRequired", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 189); // Standing uses current Speed, including Guarded.
                if(before.Prone!=standing)return standing?new NativeCommandConstraintV1("ActorNotProne", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 190):new NativeCommandConstraintV1("ActorAlreadyProne", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 190);
                if(standing) {
                    long speed=WalkingSpeed(s,c.Actor);
                    if(speed==0)return new NativeCommandConstraintV1("ZeroSpeedCannotStand", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 193);
                    if(RemainingMovement(s,c.Actor)<new RuleQuantity(speed/2))return new NativeCommandConstraintV1("InsufficientMovement", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 194);
                }
            return null;
        }
        private static NativeCommandConstraintV1 BodyStanceConstraintV1(Snapshot s,Command c)
        {
                if(c.Target!=""||c.Combat.WeaponId!=""||c.Combat.Stance==0||c.Combat.Knockout!=AttackKnockoutMode.OrdinaryOutcome||c.Combat.Choice||c.Combat.PressInstruction!=PressHitInstruction.ArmOrReplace)return new NativeCommandConstraintV1("InvalidStanceRequest", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 205);
                if(HasStance(s))return new NativeCommandConstraintV1("StanceAlreadySelected", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 206);
                if((CombatStance)c.Combat.Stance==CombatStance.Carrying)return new NativeCommandConstraintV1("NoApplicableCargoPenalty", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 207);
                if(s.Stances.Length>=CombatHistoryCapacity.For(s).Turns)return new NativeCommandConstraintV1("StanceHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 208);
            return null;
        }
        private static NativeCommandConstraintV1 BodyDisengageConstraintV1(Snapshot s,Command c)
        {
            var e=s.Encounter;
                if(c.Target!=e.CurrentTurnId)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 228);
            return null;
        }
        private static NativeCommandConstraintV1 BodyActionSpentConstraintV1(Snapshot s)
        {
            if(ActionSpent(s))return new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 226);
            return null;
        }
        // Only non-response basic actions and regular melee. Pending choices retain their native priority.
        private NativeCommandConstraintV1 BodyNonResponseActionConstraintV1(Snapshot s,Command c)
        {
            var failure=BodyOpeningConstraintV1(s,c,out bool combat);if(failure!=null)return failure;
            if(s.MeleeAttacks.SingleOrDefault(a=>a.Pending)!=null)
                return new NativeCommandConstraintV1("KnockoutChoicePending","engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs",164);
            if(tactical!=null) {
            if(PendingMove(s)!=null)return new NativeCommandConstraintV1("OpportunityChoicePending","engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs",288);
                if(CurrentPressOffer(s)!=null)return new NativeCommandConstraintV1("PressChoicePending","engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs",304);
            }
            failure=BodyRegularTurnConstraintV1(s,c,combat)??BodyAbilityConstraintV1(s,c);
            if(failure!=null)return failure;
            return null;
        }
        internal NativeCommandConstraintV1 AssessBasicActionConstraintV1(Snapshot s,Command c)
        {
            var failure=BodyNonResponseActionConstraintV1(s,c);if(failure!=null)return failure;
            if(c.Kind==CommandKind.StandFromProne||c.Kind==CommandKind.DropProne)return BodyPostureConstraintV1(s,c);
            if(c.Kind==CommandKind.SelectCombatStance)return BodyStanceConstraintV1(s,c);
            if(c.Kind==CommandKind.Dodge)return AssessDodgeConstraintV1(s,c);
            return BodyActionSpentConstraintV1(s)??BodyDisengageConstraintV1(s,c);
        }
        internal NativeCommandConstraintV1 AssessRegularMeleeConstraintV1(Snapshot s,Command c)
            =>BodyNonResponseActionConstraintV1(s,c)??BodyActionSpentConstraintV1(s)
                ??AttackStanceConstraintV1(s)??AssessMeleeAttackConstraintV1(s,c,out _);

        private static NativeCommandConstraintV1 AttackStanceConstraintV1(Snapshot s)
        {
            if(!HasStance(s))return new NativeCommandConstraintV1("StanceRequired", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 232);
            return null;
        }
        private sealed class MeleeAttackFactsV1
        {
            internal CombatRequest Request;
            internal CoverResult Cover;
            internal bool Unarmed,CreatureAttack;
            internal ClubInstance Weapon;
            internal SourceMeleeWeaponRules.Facts SourceWeapon;
            internal ActorLifeRecord Attacker,Target;
        }
        private static NativeCommandConstraintV1 AssessMeleeAttackConstraintV1(Snapshot s,Command c,out MeleeAttackFactsV1 facts,bool smiteContinuation=false)
        {
            facts=null;
            var physical=PhysicalAttackConstraintV1(s,c.Actor);if(physical!=null)return physical;
            var request=c.Combat;
            if(request.Stance!=0||request.Choice||s.SchemaVersion<Snapshot.TacticalMovementSchema&&request.PressInstruction!=PressHitInstruction.ArmOrReplace)return new NativeCommandConstraintV1("InvalidAttackRequest", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 241);
            if(s.MeleeAttacks.Length>=CombatHistoryCapacity.For(s).MeleeAttacks)return new NativeCommandConstraintV1("AttackHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 242);
            if(s.FerryWraith!=null&&s.TypedDamage.Length>=TypedDamageRecord.MaxRecords)return new NativeCommandConstraintV1("TypedDamageHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 243);
            bool unarmed=c.Kind==CommandKind.AttackUnarmed,creatureAttack=c.Kind==CommandKind.AttackCreatureFeature;
            SourceMeleeWeaponRules.Facts sourceWeapon=null;
            if(CampfireMeleeProfile.IsSelected(s)) {
                if(c.Kind!=CommandKind.AttackMeleeWeapon&&!creatureAttack)
                    return new NativeCommandConstraintV1("SourceMeleeWeaponChoiceRequired","engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs",355);
                var sourceFailure=SourceMeleeWeaponRules.Resolve(s,c.Actor,request.WeaponId,request.FeatureId,
                    request.WeaponAbility,request.WeaponGripHands,out sourceWeapon);
                if(sourceFailure!=null)return new NativeCommandConstraintV1(sourceFailure,"engine/com.decennium.foundation/Laboratory/Model/SourceMeleeWeaponRules.cs",60);
            } else if(c.Kind==CommandKind.AttackMeleeWeapon)
                return new NativeCommandConstraintV1("SourceMeleeProfileUnavailable","engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs",355);
            if(creatureAttack) {
                var source=TestOnlySharedWorldPolicy.CreatureAttackConstraintV1(s,c.Actor,request.FeatureId);
                if(source!=null)return source;
                if(request.WeaponId!="")return new NativeCommandConstraintV1("InvalidCreatureAttackRequest", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 248);
            } else if(request.FeatureId!=""||s.Creatures.Any(x=>x.ActorId==c.Actor))return new NativeCommandConstraintV1("CreatureAttackSourceRequired", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 249);
            if(unarmed&&(s.SchemaVersion<Snapshot.TacticalMovementSchema||request.WeaponId!=""))return new NativeCommandConstraintV1("InvalidUnarmedRequest", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 250);
            var weapon=s.Clubs.SingleOrDefault(w=>w.Id==request.WeaponId);
            var attacker=s.Lives.Single(l=>l.ActorId==c.Actor);
            if(sourceWeapon==null&&!unarmed&&!creatureAttack&&(weapon==null||weapon.ProfileId!=ClubProfile||weapon.HeldBy!=c.Actor||weapon.CustodianId!=c.Actor||!attacker.HeldItems.Contains(weapon.Id)))return new NativeCommandConstraintV1("ClubNotHeld", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 253);
            var target=s.Lives.SingleOrDefault(l=>l.ActorId==c.Target);
            if(target==null||target.ActorId==c.Actor||target.Dead)return new NativeCommandConstraintV1("InvalidLivingTarget", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 255);
            if(!DamageConditionCapacity(s,c.Target))return new NativeCommandConstraintV1("ConditionHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 256);
            var a=s.Actors.Single(x=>x.Id==c.Actor);var t=s.Actors.Single(x=>x.Id==c.Target);
            if(ObservationRules.Enabled(s)&&!ObservationRules.LocationKnown(s,c.Actor,c.Target))return new NativeCommandConstraintV1("TargetLocationUnknown", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 258);
            if(ObservationRules.Enabled(s)&&!ObservationGeometry.LineOfEffectClear(s,c.Actor,c.Target))return new NativeCommandConstraintV1("BlockedLineOfEffect", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 259);
            if(!SourceApproachSpatial.Within(s,a,t,5))return new NativeCommandConstraintV1("TargetOutOfReach", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 260);
            var cover=new CoverResult(CampfireTacticalProfile.Cover(s,c.Actor,c.Target));
            if(!cover.DirectTargetLegal)return new NativeCommandConstraintV1("TotalCover","engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs",382);
            var spellCapacity=TestOnlySharedWorldPolicy.SpellDamageCapacityConstraintV1(s,c.Target);
            if(spellCapacity!=null)return spellCapacity;
            var smiteCapacity=smiteContinuation?null:TestOnlySharedWorldPolicy.SourceSmiteAttackCapacity(s,c,false);if(smiteCapacity!=null)return smiteCapacity;
            var poisonCapacity=smiteContinuation?null:SourcePoisonRules.AssessAttackCapacity(s,c.Actor,c.Target,request.WeaponId);if(poisonCapacity!=null)return poisonCapacity;
            facts=new MeleeAttackFactsV1{Request=request,Cover=cover,Unarmed=unarmed,CreatureAttack=creatureAttack,Weapon=weapon,SourceWeapon=sourceWeapon,Attacker=attacker,Target=target};
            return null;
        }
        private static CombatDamageRoll DamageRecord(int[] dice,long total,long diceWords,uint seed,RolledDamage result,MeleeDamageProvenance provenance=null,SourceSmiteDamageRecord smite=null)
            =>new CombatDamageRoll(dice,total,diceWords,seed,result.NextRandomState,result.WordsConsumed,result.WoundRoll?.Natural??0,result.InjuryD6??0,result.StableD4??0,provenance,smite);
        private static string Attack(Snapshot s, Command c, bool opportunity = false, bool assessTactical = false)
        => AttackFailureV1(s,c,opportunity,assessTactical)?.Code;

        // Shared by the admitted forecast and actual roll. This is deliberately
        // upstream of the RNG, attack audit consumption and any Smite prompt.
        private static (int Modifier,int ArmorClass,int Other,int Assessment,CampfirePosition Position,
            bool Advantage,bool Disadvantage,bool CriticalIfHit) MeleeRollFacts(Snapshot s,Command c,
                MeleeAttackFactsV1 facts,bool opportunity)
        {
            var sourceWeapon=facts.SourceWeapon;var attacker=facts.Attacker;
            bool attackerInvisibleKnown=!ObservationRules.Enabled(s)||ObservationRules.InvisibleRevealed(s,c.Target,c.Actor);
            bool targetInvisibleKnown=!ObservationRules.Enabled(s)||ObservationRules.InvisibleRevealed(s,c.Actor,c.Target);
            var modifiers=PlaytestConditions.Attack(CombatConditions(s,c.Actor),CombatConditions(s,c.Target),
                attackerInvisibleLocationKnown:attackerInvisibleKnown,targetInvisibleLocationKnown:targetInvisibleKnown,
                frightenedSourceVisible:FrightenedRules.VisibleSource(s,c.Actor));
            var incomingEffects=SoldierTacticalFeatures.ForAttack(s,c.Actor,c.Target);
            bool advantage=modifiers.AdvantagePresent||(!opportunity&&SourceMeleeClassRules.ScoutedBackstab(s,c))
                ||SourceThiefRules.HiddenAdvantage(s,c.Actor,c.Target)||SourceFeintRules.Advantage(s,c.Actor,c.Target);
            bool disadvantage=modifiers.DisadvantagePresent||incomingEffects.WarningShot
                ||SourceGuardianRules.Disadvantage(s,c.Actor,c.Target)
                ||DodgeEffective(s,c.Target)&&CanSee(s,c.Target,c.Actor);
            var attackerFacts=ActorNumericFacts.ForActor(s,c.Actor);
            int strengthModifier=attackerFacts.AbilityModifier(CharacterAbility.Strength);
            var position=CampfirePositionRules.ForAttack(s,opportunity?null:c,c.Actor,c.Target,false);
            int otherAttack=checked((attacker.LinkedInjuries.Contains((int)Injury.OffensiveTrauma)?-1:0)-incomingEffects.CoveringFirePenalty
                +incomingEffects.TacticalAssessmentBonus+ExpeditionStrainRules.Current(s,c.Actor).AttackModifier+ConsecrationRules.AttackModifier(s,c.Actor)
                +SourcePoisonRules.AttackPenalty(s,c.Actor)+position.Bonus);
            int modifier=checked((sourceWeapon!=null?sourceWeapon.AbilityAttack+sourceWeapon.Proficiency:facts.CreatureAttack?3:strengthModifier)+otherAttack);
            int dexterity=ActorNumericFacts.ForActor(s,c.Target).AbilityScore(CharacterAbility.Dexterity);
            int ac=checked(TestOnlySharedWorldPolicy.EffectiveArmorClass(s,c.Target,dexterity)+facts.Cover.DefenseBonus.Value);
            return (modifier,ac,otherAttack,incomingEffects.TacticalAssessmentBonus,position,advantage,disadvantage,modifiers.CriticalIfHit);
        }

        internal static CampfireAttackPreview PreviewTacticalMelee(Snapshot s,Command c)
        {
            if(!CampfireTacticalProfile.IsSelected(s)||!s.InventoryCombat||s.Encounter==null||c?.Combat==null
                ||c.ExpectedRevision!=s.Revision||!CampfireSourceScenario.Party.Contains(c.Actor))return null;
            bool opportunity=c.Kind==CommandKind.RespondOpportunityAttack;
            if(opportunity){
                var move=PendingMove(s);
                if(!c.Combat.Choice||move==null||c.Target!=move.Id||move.ResponseIndex>=move.Reactors.Count
                    ||move.Reactors[move.ResponseIndex]!=c.Actor)return null;
                c=OpportunityAttackCommand(s,c,move);
            }
            if(c.Kind!=CommandKind.AttackMeleeWeapon||!CanSee(s,c.Actor,c.Target)
                ||AssessMeleeAttackConstraintV1(s,c,out var facts)!=null||facts.SourceWeapon==null)return null;
            // Withhold based on the actor's own attempt, before reading any
            // observer-specific success. Successful and failed Hide look alike.
            var opening=s.SourceApproach.Opening;
            bool privateOpening=!opportunity&&c.Actor==CampfireSourceRosterContent.Thief
                &&opening?.Status==SourceOpeningIntentStatus.Pending&&opening.Intent.Id==c.Id
                &&opening.Intent.Target==c.Target&&s.ObservationActions.Any(x=>x.ActorId==c.Actor
                    &&x.Kind==ObservationActionKind.Hide&&x.Revision>s.SourceApproach.BeginRevision&&x.Revision<opening.Revision);
            if(privateOpening||!opportunity&&CampfireCoordination.IsPlannedStrike(s,c)||SourceThiefRules.Redact(s,c.Actor))
                return new CampfireAttackPreview(c.Target,0,0,0,0,"",facts.Cover.Cover,
                false,default,false,false,exact:false);
            var f=MeleeRollFacts(s,c,facts,opportunity);
            var weapon=facts.SourceWeapon;
            return new CampfireAttackPreview(c.Target,f.Modifier,f.ArmorClass,weapon.AbilityAttack,weapon.Proficiency,
                weapon.Ability==CharacterAbility.Dexterity?"DEX":"STR",facts.Cover.Cover,false,f.Position,
                f.Advantage,f.Disadvantage,assessment:f.Assessment);
        }

        private static NativeResolutionFailureV1 AttackFailureV1(Snapshot s, Command c, bool opportunity = false, bool assessTactical = false)
        {
            var failure=AssessMeleeAttackConstraintV1(s,c,out var facts);if(failure!=null)return failure;
            if (assessTactical) return SoldierTacticalFeatures.AttackAuditCapacityFailureFailureV1(s);
            var request=facts.Request;var sourceWeapon=facts.SourceWeapon;var target=facts.Target;
            var f=MeleeRollFacts(s,c,facts,opportunity);
            int modifier=f.Modifier,ac=f.ArmorClass,otherAttack=f.Other;
            bool advantage=f.Advantage,disadvantage=f.Disadvantage;
            string attackId="attack."+N(s.Revision+1);
            uint before=s.RandomState;var roll=PlaytestDice.RollD20(before,advantage?1:0,disadvantage?1:0);
            var hit=PlaytestRolls.AttackRoll(roll.Natural,modifier,ac);bool critical=hit.Hit&&(hit.Critical||f.CriticalIfHit);
            var attack=new CombatAttackRoll(roll.First,roll.Second??0,roll.Natural,modifier,ac,hit.Hit,critical,before,roll.NextRandomState,roll.WordsConsumed);
            SourceGuardRules.OnRoll(s,c.Target);
            SourcePoisonRules.CaptureMeleeAttempt(s,c,attackId,s.Revision+1,request.WeaponId,attack);
            if(hit.Hit&&TestOnlySharedWorldPolicy.SourceSmiteCanOffer(s,c,opportunity)) {
                if(CampfireCommanderProfile.IsSelected(s)) {
                    var attempted=SoldierTacticalFeatures.CaptureAndConsumeFailureV1(
                        s,attackId,c.Actor,c.Target,"",out _,s.Revision+1);if(attempted!=null)return attempted;
                }
                TestOnlySharedWorldPolicy.SourceMeleeSetGrip(s,sourceWeapon.Item.Id,sourceWeapon.Hands);
                TestOnlySharedWorldPolicy.OpenSourceSmiteHit(s,c,attackId,attack,sourceWeapon.Source(otherAttack,
                    ActiveStance(s,c.Actor)?.Kind==CombatStance.Aggressive?2:0),sourceWeapon.DieSides,target);
                return null;
            }
            return CompleteMeleeDamage(s,c,opportunity,facts,attackId,s.Revision+1,attack,advantage,disadvantage,otherAttack);
        }

        internal static NativeCommandConstraintV1 AssessSourceSmiteResume(Snapshot s,SourceSmiteOfferRecord offer)
        {
            var command=new Command(offer.CommandId,offer.ActorId,offer.Revision-1,CommandKind.AttackMeleeWeapon,
                offer.TargetId,combat:offer.Request);
            // The original Action is already paid. Recheck unchanged physical facts, not another Action.
            var failure=AssessMeleeAttackConstraintV1(s,command,out var facts,smiteContinuation:true);if(failure!=null)return failure;
            if(facts.SourceWeapon==null||facts.SourceWeapon.DieSides!=offer.WeaponDieSides
                ||!facts.SourceWeapon.Source(offer.WeaponSource.OtherAttackModifier,offer.WeaponSource.OtherDamageModifier).SameAs(offer.WeaponSource)
                ||facts.SourceWeapon.Item.OwnerId!=offer.WeaponOwnerId||facts.SourceWeapon.Item.CustodianId!=offer.WeaponCustodianId
                ||!facts.Target.SameAs(offer.TargetBefore)||s.RandomState!=offer.Attack.RandomAfter)
                return TestOnlySharedWorldPolicy.SourceSmiteConstraint("MercifulSmiteFrozenFactsChanged");
            return null;
        }
        internal static NativeResolutionFailureV1 ResumeSourceSmite(Snapshot s,SourceSmiteOfferRecord offer,int rpPaid)
        {
            var failure=AssessSourceSmiteResume(s,offer);if(failure!=null)return failure;
            var c=new Command(offer.CommandId,offer.ActorId,offer.Revision-1,CommandKind.AttackMeleeWeapon,
                offer.TargetId,combat:offer.Request);
            failure=AssessMeleeAttackConstraintV1(s,c,out var facts,smiteContinuation:true);if(failure!=null)return failure;
            return CompleteMeleeDamage(s,c,false,facts,offer.AttackId,offer.Revision,offer.Attack,false,false,
                offer.WeaponSource.OtherAttackModifier,offer,rpPaid);
        }
        private static NativeResolutionFailureV1 CompleteMeleeDamage(Snapshot s,Command c,bool opportunity,
            MeleeAttackFactsV1 facts,string attackId,long attackRevision,CombatAttackRoll attack,
            bool advantage,bool disadvantage,int otherAttack,SourceSmiteOfferRecord smiteOffer=null,int smiteRp=0)
        {
            var request=facts.Request;bool unarmed=facts.Unarmed,creatureAttack=facts.CreatureAttack;
            var weapon=facts.Weapon;var sourceWeapon=facts.SourceWeapon;var attacker=facts.Attacker;var target=facts.Target;
            var attackerFacts=ActorNumericFacts.ForActor(s,c.Actor);
            int strengthModifier=attackerFacts.AbilityModifier(CharacterAbility.Strength);
            bool critical=attack.Critical;
            if(CampfireCommanderProfile.IsSelected(s)&&smiteOffer!=null) {
                // The c1 roll already consumed the assessment before the Smite prompt.
                var retained=s.TacticalAttackAudits.SingleOrDefault(x=>x.AttackId==attackId);
                if(retained==null||retained.AttackerId!=c.Actor||retained.TargetId!=c.Target||retained.TechniqueFeatureId!="")
                    return TestOnlySharedWorldPolicy.SourceSmiteConstraint("MercifulSmiteAttemptAuditUnavailable");
            } else {
                NativeResolutionFailureV1 captureFailure=SoldierTacticalFeatures.CaptureAndConsumeFailureV1(
                    s,attackId,c.Actor,c.Target,"",out _,attackRevision);if(captureFailure!=null)return captureFailure;
            }
            ConsecrationRules.RecordAttack(s,attackId,c.Actor,attack.Modifier);
            if(sourceWeapon!=null)TestOnlySharedWorldPolicy.SourceMeleeSetGrip(s,sourceWeapon.Item.Id,sourceWeapon.Hands);
            uint next=attack.RandomAfter;CombatDamageRoll damage;bool pending=false;
            if(attack.Hit) {
                var dice=new int[unarmed?0:critical?2:1];long words=0;
                for(int i=0;i<dice.Length;i++){var d=DiceStream.Draw(next,sourceWeapon?.DieSides??4);dice[i]=d.Value+1;next=d.NextState;words=checked(words+d.WordsConsumed);}
                int flat=ActiveStance(s,c.Actor)?.Kind==CombatStance.Aggressive?2:0;
                var groups=new System.Collections.Generic.List<MeleeDamageDiceGroup>();
                var applied=new System.Collections.Generic.List<string>();
                bool sneak=sourceWeapon!=null&&sourceWeapon.Finesse&&SourceMeleeClassRules.QualifiesSneakAttack(s,c.Actor,c.Target,advantage,disadvantage,opportunity);
                int ignored=sourceWeapon==null?0:SourceMeleeClassRules.IgnoreFlatReduction(s,c.Actor,sneak);
                if(sourceWeapon!=null) {
                    groups.Add(new MeleeDamageDiceGroup(sourceWeapon.FeatureId!=""?sourceWeapon.FeatureId:sourceWeapon.Item.ProfileId,sourceWeapon.DieSides,1,dice,true));
                    if(sneak) {
                        var extra=new int[critical?4:2];
                        for(int i=0;i<extra.Length;i++){var d=DiceStream.Draw(next,6);extra[i]=d.Value+1;next=d.NextState;words=checked(words+d.WordsConsumed);}
                        groups.Add(new MeleeDamageDiceGroup(SourceMeleeClassRules.SneakFeatureId,6,2,extra,true));
                        dice=dice.Concat(extra).ToArray();applied.Add(SourceMeleeClassRules.SneakFeatureId);
                        if(ignored>0)applied.Add(SourceMeleeClassRules.SneakUpgradeFeatureId);
                    }
                    if(SourceMeleeClassRules.CanEarnOathEntitlement(s,c.Actor))applied.Add(SourceMeleeClassRules.OathEntitlementFeatureId);
                }
                long total=unarmed?PrototypeUnarmed.Damage(attackerFacts.AbilityScore(CharacterAbility.Strength),flat)
                    :Math.Max(0L,dice.Sum(x=>(long)x)+(sourceWeapon?.DamageModifier??(creatureAttack?0:strengthModifier))+flat);
                var provenance=sourceWeapon==null?null:new MeleeDamageProvenance(sourceWeapon.Source(otherAttack,flat),groups,total,ignored,applied);
                SourceSmiteDamageRecord smite=null;
                if(smiteOffer!=null&&smiteRp>0) {
                    smite=SourceSmiteDamageRules.RollAndResolve(s,smiteOffer,smiteRp,total,next);
                    next=smite.RandomAfter;words=checked(words+smite.WordsConsumed);total=smite.CombinedEffective;
                } else total=SharedTypedDamage.Resolve(s,attackId,c.Target,sourceWeapon?.DamageType??(creatureAttack?"fire":"bludgeoning"),total,ignoredFlatReduction:ignored).Effective;
                if(creatureAttack && sourceWeapon!=null && request.FeatureId==CampfireMeleeProfile.HeavyBlowFeature
                    && total>0 && SourceProtectiveRules.CanProtect(s,c.Actor,c.Target)) {
                    var held=new CombatDamageRoll(dice,total,words,next,next,0,0,0,0,provenance);
                    return HoldInterpose(s,new MeleeAttackRecord(attackId,attackRevision,0,s.Encounter.TurnOrdinal,
                        c.Actor,c.Target,request.FeatureId,s.RuleClock,request.Knockout,attack,held,opportunity,request.PressInstruction));
                }
                int constitutionSave=checked(ActorNumericFacts.ForActor(s,c.Target).AbilityModifier(CharacterAbility.Constitution)
                    +CharacterAdvancementRules.SaveProficiencyBonus(s,c.Target,"CON")
                    +ExpeditionStrainRules.Current(s,c.Target).SavingThrowModifier);
                var result=AuraOfFaithRules.Damage(s,target,attackId,total,s.RuleClock,next,constitutionSaveModifier:constitutionSave,
                    critical:critical,melee:true,knockout:(KnockoutInstruction)request.Knockout);
                if(smite!=null&&result.Pending==null)smite=SourceSmiteDamageRules.Complete(smite,result.Outcome);
                damage=DamageRecord(dice,total,words,next,result,provenance,smite);next=result.NextRandomState;pending=result.Pending!=null;
                if(pending&&s.Receipts.Length>=CombatHistoryCapacity.For(s).ReceiptsBeforeExit-1)return NativeResolutionFailureV1.AtOrigin("ContinuationCapacityReached","engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs",299,NativeAssessmentEnforcementStageV1.NativeContinuation);
                if(!pending)ApplyLife(s,target,result.Outcome.State);
                if(!(sourceWeapon!=null&&creatureAttack)&&request.PressInstruction==PressHitInstruction.ArmOrReplace&&(s.SchemaVersion<Snapshot.TacticalMovementSchema||s.Encounter.CurrentActor==c.Actor&&!TacticalActor(s,c.Actor).PressConsumed)) {
                    var press=new PressRecord(c.Actor,c.Target,attackRevision,s.Encounter.NextOwnStart(s.Encounter.TurnOrdinal));
                    s.Presses=s.Presses.Where(p=>p.ActorId!=c.Actor).Concat(new[]{press}).ToArray();
                }
            } else damage=new CombatDamageRoll(Array.Empty<int>(),0,0,next,next,0,0,0,0,
                sourceWeapon==null?null:new MeleeDamageProvenance(sourceWeapon.Source(otherAttack,ActiveStance(s,c.Actor)?.Kind==CombatStance.Aggressive?2:0),Array.Empty<MeleeDamageDiceGroup>(),0,0,Array.Empty<string>()));
            s.RandomState=next;
            var record=new MeleeAttackRecord(attackId,attackRevision,pending?0:s.Revision+1,s.Encounter.TurnOrdinal,c.Actor,c.Target,creatureAttack?request.FeatureId:sourceWeapon!=null?sourceWeapon.Item.Id:unarmed?CombatProfileIds.OrdinaryUnarmed:weapon.Id,s.RuleClock,request.Knockout,attack,damage,opportunity,request.PressInstruction);
            s.MeleeAttacks=s.MeleeAttacks.Concat(new[]{record}).ToArray();
            SourceThiefRules.AfterAttack(s,c.Actor);
            if(!pending) {
                TestOnlySharedWorldPolicy.SettleSpellDamage(s,c.Target,c.Actor,c.Id,damage.Total);
                SourcePoisonRules.ResolveAfterMelee(s,c,record);
            }
            return null;
        }
        internal static string ResolveReadyAttack(Snapshot s,string commandId,string actorId,string targetId,string weaponId,
            AttackKnockoutMode knockout)
        => ResolveReadyAttackFailureV1(s,commandId,actorId,targetId,weaponId,knockout)?.Code;

        internal static NativeResolutionFailureV1 ResolveReadyAttackFailureV1(Snapshot s,string commandId,string actorId,string targetId,string weaponId,
            AttackKnockoutMode knockout)
        {
            if(s==null||s.Encounter==null||!Validation.ValidId(commandId)||!Validation.ValidId(actorId)||!Validation.ValidId(targetId)
                ||weaponId==null||weaponId!=""&&!Validation.ValidId(weaponId))return NativeResolutionFailureV1.AtOrigin("InvalidReadyAttack","engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs",316);
            bool unarmed=weaponId=="";
            var command=new Command(commandId,actorId,s.Revision,unarmed?CommandKind.AttackUnarmed:CommandKind.AttackClub,targetId,
                combat:new CombatRequest(s.Encounter.CurrentTurnId,weaponId,knockout:knockout,pressInstruction:PressHitInstruction.KeepExisting));
            return AttackFailureV1(s,command,opportunity:false)?.ForCommand(command);
        }
        private static NativeCommandConstraintV1 BodyKnockoutKindConstraintV1(Command c)
        {
            if(c.Kind!=CommandKind.ResolveKnockout)return new NativeCommandConstraintV1("KnockoutChoicePending", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 164);
            return null;
        }
        private static NativeCommandConstraintV1 BodyNoMovementChoiceConstraintV1(Command c)
        {
            if(c.Kind==CommandKind.RespondOpportunityAttack||c.Kind==CommandKind.RespondPress)return new NativeCommandConstraintV1("NoPendingMovementChoice", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 169);
            return null;
        }
        private static NativeCommandConstraintV1 BodyNoKnockoutConstraintV1(Command c)
        {
            if(c.Kind==CommandKind.ResolveKnockout)return new NativeCommandConstraintV1("NoPendingKnockout", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 170);
            return null;
        }
        private static NativeCommandConstraintV1 KnockoutInitialConstraintV1(Snapshot s,Command c,MeleeAttackRecord pending,
            out ActorLifeRecord before,out CombatDamageRoll d)
        {
            before=null;d=null;
            var r=c.Combat;
            if(r==null||c.Actor!=pending.AttackerId||c.Target!=pending.Id||r.TurnId!=s.Encounter.CurrentTurnId||c.X!=0||c.Y!=0
                ||r.WeaponId!=""||r.Stance!=0||r.Knockout!=AttackKnockoutMode.OrdinaryOutcome||r.PressInstruction!=PressHitInstruction.ArmOrReplace)return new NativeCommandConstraintV1("InvalidKnockoutChoice", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs", 326);
            before=s.Lives.Single(l=>l.ActorId==pending.TargetId);d=pending.Damage;
            var spellCapacity=TestOnlySharedWorldPolicy.SpellDamageCapacityConstraintV1(s,pending.TargetId);
            if(spellCapacity!=null)return spellCapacity;
            return null;
        }
        internal NativeCommandConstraintV1 AssessReactionInitialConstraintV1(Snapshot s,Command c,bool sanctuaryPreflight)
        {
            var opening=BodyOpeningConstraintV1(s,c,out _);if(opening!=null)return opening;
            var pending=s.MeleeAttacks.SingleOrDefault(a=>a.Pending);
            if(pending!=null)return BodyKnockoutKindConstraintV1(c)??KnockoutInitialConstraintV1(s,c,pending,out _,out _);
            if(tactical!=null&&(PendingMove(s)!=null||CurrentPressOffer(s)!=null))
                return TacticalChoiceInitialConstraintV1(s,c,sanctuaryPreflight);
            return BodyNoMovementChoiceConstraintV1(c)??BodyNoKnockoutConstraintV1(c);
        }
        private static string Complete(Snapshot s,Command c,MeleeAttackRecord pending)
        => CompleteFailureV1(s,c,pending)?.Code;

        private static NativeResolutionFailureV1 CompleteFailureV1(Snapshot s,Command c,MeleeAttackRecord pending)
        {
            var failure=KnockoutInitialConstraintV1(s,c,pending,out var before,out var d);if(failure!=null)return failure;
            var r=c.Combat;
            // Reconstruct the immutable continuation from its retained seed and unchanged target facts.
            // The prior rolls are verified, never applied to the world random stream a second time.
            int constitutionSave=checked(ActorNumericFacts.ForActor(s,pending.TargetId).AbilityModifier(CharacterAbility.Constitution)
                +CharacterAdvancementRules.SaveProficiencyBonus(s,pending.TargetId,"CON")
                +ExpeditionStrainRules.Current(s,pending.TargetId).SavingThrowModifier);
            var prior=AuraOfFaithRules.Damage(s,before,pending.Id,d.Total,pending.At,d.EffectsSeed,constitutionSaveModifier:constitutionSave,
                critical:pending.Attack.Critical,melee:true,knockout:KnockoutInstruction.AskIfEligible,reconstructPending:true);
            if(prior.Pending==null||!d.SameAs(DamageRecord(d.Dice.ToArray(),d.Total,d.DiceWords,d.EffectsSeed,prior,d.Provenance,d.Smite))||s.RandomState!=prior.NextRandomState)return NativeResolutionFailureV1.AtOrigin("InvalidPendingKnockout","engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs",337);
            var result=prior.Pending.Complete(r.Choice);s.RandomState=result.NextRandomState;ApplyLife(s,before,result.Outcome.State);
            var resolved=new MeleeAttackRecord(pending.Id,pending.Revision,s.Revision+1,pending.TurnOrdinal,pending.AttackerId,pending.TargetId,pending.WeaponId,pending.At,
                pending.Instruction,pending.Attack,DamageRecord(d.Dice.ToArray(),d.Total,d.DiceWords,d.EffectsSeed,result,d.Provenance,
                    d.Smite==null?null:SourceSmiteDamageRules.Complete(d.Smite,result.Outcome)),pending.Opportunity,pending.PressInstruction);
            s.MeleeAttacks=s.MeleeAttacks.Select(a=>a.Id==pending.Id?resolved:a).ToArray();
            TestOnlySharedWorldPolicy.SettleSpellDamage(s,pending.TargetId,pending.AttackerId,c.Id,d.Total);
            SourcePoisonRules.ResolveAfterMelee(s,c,resolved);
            if(s.SourceProtective?.Last?.Offer.AttackId==pending.Id)
                ApplyInterposeTransfer(s,c.Id,s.SourceProtective.Last.Transferred);
            TestOnlySharedWorldPolicy.FinishSourceSmiteWithoutRecipients(s,c);return null;
        }
        internal static void ApplyLife(Snapshot s,ActorLifeRecord before,LifeState after)
        {
            bool newlyUnconscious=!after.Dead&&after.Hp==0&&before.Hp>0;
            // The initial HP/Wound facts and bounded Club damage exclude death while still holding equipment.
            bool dropEquipment=newlyUnconscious||after.Dead;
            var record=ActorLifeRules.RecordFromResolution(before,after,before.Prone||newlyUnconscious&&!WithConditions(s),
                dropEquipment&&!CampfireMeleeProfile.IsSelected(s)?Array.Empty<string>():before.HeldItems);
            s.Lives=s.Lives.Select(l=>l.ActorId==record.ActorId?record:l).ToArray();
            TestOnlySharedWorldPolicy.ReconcileTemporaryHpLoss(s, before, after);
            ExpeditionStrainRules.ClampLife(s, before.ActorId, s.RuleClock, s.Revision + 1);
            TestOnlySharedWorldPolicy.EndCastingForLife(s,before,after);
            if(before.ActorId==CampfireProtectiveProfile.OwnerId && (after.Dead||after.Hp==0)) SourceProtectiveRules.CheckEnd(s);
            if(newlyUnconscious) {
                if(WithConditions(s))AddPhysicalProne(s,before.ActorId,"zero-hp");
            }
            if(dropEquipment) {
                var a=s.Actors.Single(x=>x.Id==before.ActorId);
                TestOnlySharedWorldPolicy.DropSourceMeleeEquipment(s,a);
                TestOnlySharedWorldPolicy.DropConnectedVial(s, a);
                TestOnlySharedWorldPolicy.DropCastingFocus(s, a);
                s.Clubs=s.Clubs.Select(w=>w.HeldBy==a.Id?new ClubInstance(w.Id,w.ProfileId,w.OwnerId,w.CustodianId,"",a.X,a.Y):w).ToArray();
                s.RepeatingCrossbows=s.RepeatingCrossbows.Select(w=>w.HeldBy==a.Id?w.DropAt(a.X,a.Y):w).ToArray();
            }
        }
        public string ValidateState(Snapshot s)
        {
            try {
                if(s.SchemaVersion!=(conditions!=null?Snapshot.ConditionSchema:tactical!=null?Snapshot.TacticalMovementSchema:Posture?Snapshot.PostureSchema:Snapshot.ClubAttackSchema))return "WrongClubSchema";
                string error=inventory.ValidateFillingState(s,true,true,true,Posture,tactical!=null,conditions!=null);if(error!=null)return error;
                if(s.Crops.Length+s.CropFood.Length+s.Handling.Length+s.VesselMoves.Length+s.Intakes.Length+s.WaterFills.Length!=0
                    ||s.Work.WorkerIntervals.Count+s.Work.Reservations.Count!=0||s.Receipts.Length!=s.Revision)return "InvalidClubFixture";
                var replay=Initial();
                foreach(var receipt in s.Receipts.OrderBy(r=>r.Revision)) {
                    var command=CommandHistory.Read(receipt);
                    if(!Admitted(command.Kind)||!replay.Actors.Any(a=>a.Id==command.Actor)||command.Inventory!=null
                        ||s.SchemaVersion<Snapshot.TacticalMovementSchema&&command.Combat?.PressInstruction==PressHitInstruction.KeepExisting)return "InvalidClubReceipt";
                    if(command.ExpectedRevision!=replay.Revision||Resolve(replay,command)!=null)return "InvalidClubCommandHistory";
                    replay.Revision=receipt.Revision;replay.Receipts=replay.Receipts.Concat(new[]{receipt}).ToArray();
                }
                return SameState(s,replay)?null:"InvalidClubReplay";
            } catch(Exception ex) when(ex is ArgumentException||ex is InvalidOperationException||ex is OverflowException){return "InvalidClubState";}
        }
        private static bool Tables<T>(T[] a,T[] b,Func<T,T,bool> same)=>a.Length==b.Length&&a.All(x=>b.Count(y=>same(x,y))==1)&&b.All(y=>a.Count(x=>same(x,y))==1);
        private static bool SameState(Snapshot s,Snapshot r)
        {
            if(s.Clock!=r.Clock||s.RuleClock!=r.RuleClock||s.RandomState!=r.RandomState||s.InventoryCombat!=r.InventoryCombat||s.InventoryTurnActor!=r.InventoryTurnActor||s.InventoryInteractions!=r.InventoryInteractions
                ||(s.Encounter==null)!=(r.Encounter==null)||s.Encounter!=null&&(s.Encounter.Id!=r.Encounter.Id||s.Encounter.Origin!=r.Encounter.Origin
                    ||!s.Encounter.Order.SequenceEqual(r.Encounter.Order)||!s.Encounter.StartRevisions.SequenceEqual(r.Encounter.StartRevisions)))return false;
            return Tables(s.ClosedEncounters,r.ClosedEncounters,(a,b)=>a.ClosedRevision==b.ClosedRevision&&a.ClosedAt==b.ClosedAt&&a.Reason==b.Reason
                    &&a.Encounter.Id==b.Encounter.Id&&a.Encounter.Origin==b.Encounter.Origin&&a.Encounter.Order.SequenceEqual(b.Encounter.Order)&&a.Encounter.StartRevisions.SequenceEqual(b.Encounter.StartRevisions))
                &&Tables(s.Conditions,r.Conditions,(a,b)=>a.SameAs(b))
                &&Tables(s.Actors,r.Actors,(a,b)=>a.Id==b.Id&&a.X==b.X&&a.Y==b.Y&&a.Tokens==b.Tokens)
                &&Tables(s.Objects,r.Objects,(a,b)=>a.Id==b.Id&&a.X==b.X&&a.Y==b.Y&&a.Opened==b.Opened)
                &&Tables(s.Characters,r.Characters,(a,b)=>a.ActorId==b.ActorId&&a.ProfileId==b.ProfileId&&a.Abilities.SequenceEqual(b.Abilities)
                    &&a.Levels.Count==b.Levels.Count&&!a.Levels.Where((x,i)=>x.ClassName!=b.Levels[i].ClassName||x.BaseHp!=b.Levels[i].BaseHp).Any())
                &&Tables(s.Lives,r.Lives,(a,b)=>a.SameAs(b))&&s.LifeEvents.Length==r.LifeEvents.Length
                &&!s.LifeEvents.Where((a,i)=>a.Revision!=r.LifeEvents[i].Revision||!a.SameOutcome(r.LifeEvents[i])).Any()
                &&Tables(s.EncounterDashes,r.EncounterDashes,(a,b)=>a.ActorId==b.ActorId&&a.Revision==b.Revision&&a.TurnOrdinal==b.TurnOrdinal)
                &&Tables(s.Clubs,r.Clubs,(a,b)=>a.SameAs(b))&&Tables(s.Stances,r.Stances,(a,b)=>a.SameAs(b))&&Tables(s.Dodges,r.Dodges,(a,b)=>a.SameAs(b))
                &&Tables(s.ActorMovement,r.ActorMovement,(a,b)=>a.SameAs(b))
                &&Tables(s.TacticalActors,r.TacticalActors,(a,b)=>a.SameAs(b))&&Tables(s.TacticalMoves,r.TacticalMoves,(a,b)=>a.SameAs(b))&&Tables(s.PressOffers,r.PressOffers,(a,b)=>a.SameAs(b))
                &&Tables(s.MeleeAttacks,r.MeleeAttacks,(a,b)=>a.SameAs(b))&&Tables(s.Presses,r.Presses,(a,b)=>a.SameAs(b))
                &&Tables(s.CropPlots,r.CropPlots,(a,b)=>a.Id==b.Id&&a.OwnerId==b.OwnerId&&a.Suitable==b.Suitable)
                &&Tables(s.Work.Lots.ToArray(),r.Work.Lots.ToArray(),(a,b)=>a.Id==b.Id&&a.UnitId==b.UnitId&&a.Amount==b.Amount&&a.LocationId==b.LocationId&&a.CustodianId==b.CustodianId)
                &&Tables(s.InventoryLots,r.InventoryLots,(a,b)=>a.LotId==b.LotId&&a.ParentId==b.ParentId&&a.OwnerId==b.OwnerId&&a.CreatedAmount==b.CreatedAmount&&a.CreatedAt==b.CreatedAt
                    &&a.Nutrition==b.Nutrition&&a.FreshUntil==b.FreshUntil&&a.Access==b.Access)
                &&Tables(s.Vessels,r.Vessels,(a,b)=>a.Id==b.Id&&a.Profile==b.Profile&&a.OwnerId==b.OwnerId&&a.LocationId==b.LocationId&&a.CustodianId==b.CustodianId)
                &&Tables(s.VesselContents,r.VesselContents,(a,b)=>a.LotId==b.LotId&&a.VesselId==b.VesselId);
        }
    }
}
#endif
