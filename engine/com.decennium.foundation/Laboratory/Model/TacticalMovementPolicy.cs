#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlyClubAttackPolicy
    {
        private Func<Snapshot,string,int,int,int,int,bool,NativeCommandConstraintV1> pressureMovementAssessment;
        private Func<Snapshot,string,int,int,int,int,bool> pressureRetreatDeparture;
        private Action<Snapshot,string,RuleTime,long> pressureRetreatCompletion;
        internal void ConfigurePressureMovement(Func<Snapshot,string,int,int,int,int,bool,NativeCommandConstraintV1> assessment,
            Func<Snapshot,string,int,int,int,int,bool> departure, Action<Snapshot,string,RuleTime,long> completion)
        {
            if (assessment == null || departure == null || completion == null || pressureMovementAssessment != null)
                throw new ArgumentException("Configure one explicit shared pressure movement authority.");
            pressureMovementAssessment = assessment; pressureRetreatDeparture = departure;
            pressureRetreatCompletion = completion;
        }
        private static ActorTacticalRecord TacticalActor(Snapshot s,string actor)=>s.TacticalActors.Single(x=>x.ActorId==actor);
        private static void SetTactical(Snapshot s,ActorTacticalRecord record) {
            s.TacticalActors=s.TacticalActors.Select(x=>x.ActorId==record.ActorId?record:x).ToArray();
            if(s.WorldSchedule!=null)s.WorldIntervals=s.WorldIntervals.Select(x=>x.ActorId==record.ActorId?x.WithReaction(record.ReactionAvailable):x).ToArray();
        }
        private static void StartTactical(Snapshot s)
        {
            var e=s.Encounter;var before=TacticalActor(s,e.CurrentActor);
            var reaction=new ReactionClock(before.ReactionAvailable,lastRegularStart:before.LastRegularStart).RegularStart(e.TurnOrdinal);
            SetTactical(s,new ActorTacticalRecord(e.CurrentActor,e.TurnOrdinal,reaction.Available));
        }
        public static TacticalMoveRecord PendingMove(Snapshot s)=>s.TacticalMoves.SingleOrDefault(m=>m.Pending);
        public static PressOfferRecord CurrentPressOffer(Snapshot s)=>s.PressOffers.Where(p=>p.Status==PressOfferStatus.Pending)
            .OrderByDescending(p=>p.CreatedRevision).ThenBy(p=>p.ArmedRevision).ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
        private static void SetMove(Snapshot s,TacticalMoveRecord move)=>s.TacticalMoves=s.TacticalMoves.Select(m=>m.Id==move.Id?move:m).ToArray();
        private static void SetOffer(Snapshot s,PressOfferRecord offer)=>s.PressOffers=s.PressOffers.Select(p=>p.Id==offer.Id?offer:p).ToArray();
        private static bool Adjacent(int ax,int ay,int bx,int by)=>WorldSpatialQueries.DistanceInCells(ax,ay,bx,by)==1;
        private long StepCost(Snapshot s,string actor,int x,int y)=>PlaytestCombatBudgets.MovementCost(5,SharedDeclaredGeometry.TerrainAt(s,tactical,x,y),EffectiveProne(s,actor));
        internal bool DefensiveFormationCanMove(Snapshot s,string actor)
            =>ActorLifeRules.CanAct(s,actor)&&WalkingSpeed(s,actor)>0
                &&(!WithConditions(s)||Aware(s,actor)&&CurrentPermissions(s,actor).VoluntarySpeed);
        private string StepFailure(Snapshot s,string actor,int fromX,int fromY,int x,int y,TacticalMoveKind kind,string commandStepOffer="",string defensiveFormationId="")
            => StepFailureFailureV1(s,actor,fromX,fromY,x,y,kind,commandStepOffer,defensiveFormationId)?.Code;

        private NativeResolutionFailureV1 StepFailureFailureV1(Snapshot s,string actor,int fromX,int fromY,int x,int y,TacticalMoveKind kind,string commandStepOffer="",string defensiveFormationId="")
            =>StepConstraintV1(s,actor,fromX,fromY,x,y,kind,commandStepOffer,defensiveFormationId);

        private NativeCommandConstraintV1 StepConstraintV1(Snapshot s,string actor,int fromX,int fromY,int x,int y,TacticalMoveKind kind,string commandStepOffer="",string defensiveFormationId="")
        {
            if(!ActorLifeRules.CanAct(s,actor))return new NativeCommandConstraintV1("MoverCannotAct", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 43);
            if(WithConditions(s)&&(!Aware(s,actor)||!CurrentPermissions(s,actor).VoluntarySpeed))return new NativeCommandConstraintV1("ConditionPreventsMovement", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 44);
            var body=s.Actors.Single(a=>a.Id==actor);
            if(body.X!=fromX||body.Y!=fromY)return new NativeCommandConstraintV1("MovementOriginChanged", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 46);
            if(HuntingTrapValidation.BlocksGridMove(s,actor,x,y))return new NativeCommandConstraintV1("HuntingTrapTetherPreventsMovement", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 47);
            var hazardFailure=SourceCampfireHazardRules.EntryCapacity(s,actor,x,y);if(hazardFailure!=null)return hazardFailure;
            var pressureFailure=pressureMovementAssessment?.Invoke(s,actor,fromX,fromY,x,y,true);
            if(pressureFailure!=null)return pressureFailure;
            var entryEdge=SourceApproachEntryEdge(s,actor);
            if(entryEdge!=null&&(kind!=TacticalMoveKind.Ordinary
                ||!((x==entryEdge.FromX&&y==entryEdge.FromY)||(x==entryEdge.ToX&&y==entryEdge.ToY))))
                return new NativeCommandConstraintV1("CompleteExactEntryEdgeBeforeOtherMovement","engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs",52);
            if(entryEdge!=null&&x==entryEdge.FromX&&y==entryEdge.FromY&&entryEdge.DistanceFeet==default(RuleQuantity))
                return new NativeCommandConstraintV1("NoMovementToCurrentExactPosition","engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs",52);
            var spatial=entryEdge!=null
                ?!SharedDeclaredGeometry.SupportsAnchorAt(s,x,y,ObservationRules.Enabled(s))?SpatialStepFailure.Blocked
                    :s.Actors.Any(a=>a.Id!=actor&&a.X==x&&a.Y==y)?SpatialStepFailure.Occupied:SpatialStepFailure.None
                :WorldSpatialQueries.Step(s,actor,fromX,fromY,x,y,true,true,
                    (px,py)=>SharedDeclaredGeometry.SupportsAnchorAt(s,px,py,ObservationRules.Enabled(s)));
            if(spatial==SpatialStepFailure.NotNeighbor)return new NativeCommandConstraintV1("InvalidTacticalStep", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 52);
            if(spatial==SpatialStepFailure.Blocked)return new NativeCommandConstraintV1("BlockedTacticalStep", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 53);
            if(spatial==SpatialStepFailure.Occupied&&!(kind==TacticalMoveKind.CunningMovement&&CampfireCoordinatedProfile.IsSelected(s)
                &&s.Actors.Any(a=>a.X==x&&a.Y==y&&CampfireApproachProfile.Enemies.Contains(a.Id))))return new NativeCommandConstraintV1("OccupiedTacticalStep", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 54);
            var fearFailure=FrightenedRules.WillingStepFailureConstraintV1(s,actor,(new RuleQuantity(x),new RuleQuantity(y)));
            if(fearFailure!=null)return fearFailure;
            long speed=WalkingSpeed(s,actor);if(speed==0)return new NativeCommandConstraintV1("ZeroSpeedCannotMove", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 57);
            long cost=StepCost(s,actor,x,y);
            // CunningPath already assessed the entire independent half-Speed budget.
            if(kind==TacticalMoveKind.CunningMovement&&actor==CampfireThiefValidation.Owner&&CampfireCoordinatedProfile.IsSelected(s))return null;
            if(kind==TacticalMoveKind.Press)return cost>PlaytestCombatBudgets.SpecialBudget(SpecialMovement.Press,speed)?new NativeCommandConstraintV1("InsufficientPressMovement", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 59):null;
            if(kind==TacticalMoveKind.CommandStep) {
                var offer=s.CommandStepOffers.SingleOrDefault(x=>x.Id==commandStepOffer
                    &&(x.Status==CommandStepOfferStatus.Accepted||x.Status==CommandStepOfferStatus.Pending)&&x.AllyActorId==actor);
                if(offer==null)return new NativeCommandConstraintV1("CommandStepOfferUnavailable", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 63);
                return cost>5?new NativeCommandConstraintV1("InsufficientCommandStepMovement", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 64):null;
            }
            if(kind==TacticalMoveKind.DefensiveFormationShift) {
                var activation=s.DefensiveFormations.SingleOrDefault(f=>f.Id==defensiveFormationId&&f.Active);
                if(activation==null||!activation.Shifts.Any(x=>x.RecipientActorId==actor
                    &&(x.Status==DefensiveFormationShiftStatus.AwaitingResponse||x.Status==DefensiveFormationShiftStatus.Moving)))
                    return new NativeCommandConstraintV1("DefensiveFormationShiftUnavailable", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 70);
                return cost>5?new NativeCommandConstraintV1("InsufficientDefensiveFormationMovement", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 71):null;
            }
            if(s.Encounter.CurrentActor!=actor)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 73);
            if(kind==TacticalMoveKind.TacticalReposition)return cost>CharacterAdvancementRules.RepositionBudget(s,actor,s.Encounter.TurnOrdinal)?new NativeCommandConstraintV1("InsufficientRepositionMovement", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 74):null;
            var exactCost=entryEdge==null?new RuleQuantity(cost):SourceApproachStepContext(s,actor,x,y).CostFeet;
            return exactCost>RemainingMovement(s,actor)?new NativeCommandConstraintV1("InsufficientMovement", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 75):null;
        }
        internal static bool EligibleOpportunity(Snapshot s,string reactor,TacticalMoveRecord move)
        {
            if(move.Kind==TacticalMoveKind.TacticalReposition||move.Kind==TacticalMoveKind.CommandStep
                ||move.Kind==TacticalMoveKind.DefensiveFormationShift||move.Kind==TacticalMoveKind.CunningMovement)return false;
            if (!CanReactToOrdinaryDeparture(s, reactor, move.ActorId)) return false;
            // Reactions strike the committed departure pose, before the traveler moves.
            if(CampfireTacticalProfile.Cover(s,reactor,move.ActorId)==CombatCover.Total)return false;
            var body=s.Actors.Single(a=>a.Id==reactor);
            // This admitted fixture supplies hostility and sight for legal adjacent melee attacks.
            // A creature must own an available source; suppression cannot fall back to unarmed.
            return TestOnlySharedWorldPolicy.HasOrdinaryMeleeSource(s,reactor)
                &&(CampfireApproachProfile.IsSelected(s)
                    ?SourceApproachSpatial.Within(s,body,s.Actors.Single(x=>x.Id==move.ActorId),5)
                        &&!SourceApproachSpatial.WithinCell(s,body,move.ToX,move.ToY,5)
                    :Adjacent(body.X,body.Y,move.FromX,move.FromY)&&!Adjacent(body.X,body.Y,move.ToX,move.ToY));
        }
        private static bool CanReactToOrdinaryDeparture(Snapshot state, string reactor, string traveler)
        {
            if (reactor == traveler || SoldierTacticalFeatures.IsAlly(state, reactor, traveler)
                || !ActorLifeRules.CanAct(state, reactor) || !TacticalActor(state, reactor).ReactionAvailable
                || ActiveStance(state, reactor)?.Kind == CombatStance.Focused) return false;
            if (WithConditions(state) && (!CurrentPermissions(state, reactor).Reaction
                || PhysicalAttackFailure(state, reactor) != null || !CanSee(state, reactor, traveler))) return false;
            var moving = TacticalActor(state, traveler);
            return moving.DisengageTurn != state.Encounter.TurnOrdinal
                && (ActiveStance(state, traveler)?.Kind != CombatStance.Mobile || moving.MobileFeet >= 5);
        }

        internal static bool ReinforcementWouldTriggerOpportunity(Snapshot state, WorldTraversalRecord edge)
        {
            var point = WorldPositionResolver.Position(state, edge.ActorId);
            bool WithinReach(RuleQuantity coordinate, int anchor)
                => coordinate >= new RuleQuantity(Math.Max(0, anchor - 1)) && coordinate <= new RuleQuantity(anchor + 1);
            return state.Encounter.Order.Any(reactor => {
                var body = state.Actors.Single(x => x.Id == reactor);
                return WithinReach(point.X, body.X) && WithinReach(point.Y, body.Y)
                    && !Adjacent(body.X, body.Y, edge.ToX, edge.ToY)
                    && CanReactToOrdinaryDeparture(state, reactor, edge.ActorId);
            });
        }

        private string BeginOrdinaryStep(Snapshot s, Command c, bool assessTactical)
        => BeginOrdinaryStepFailureV1(s,c,assessTactical)?.Code;

        private NativeResolutionFailureV1 BeginOrdinaryStepFailureV1(Snapshot s, Command c, bool assessTactical)
        {
            NativeResolutionFailureV1 error = AssessTacticalMovementCommandFailureV1(s, c, out _);
            if (error != null || assessTactical) return error;
            BeginStep(s,c.Actor,c.X,c.Y,TacticalMoveKind.Ordinary);AdvanceTacticalFlow(s);return null;
        }
        private string OrdinaryStepCapacityFailure(Snapshot s)
            => OrdinaryStepCapacityFailureFailureV1(s)?.Code;

        private NativeResolutionFailureV1 OrdinaryStepCapacityFailureFailureV1(Snapshot s)
            =>OrdinaryStepCapacityConstraintV1(s);

        private NativeCommandConstraintV1 OrdinaryStepCapacityConstraintV1(Snapshot s)
        {
            // Reserve room for the entire bounded chain before any reaction can be paid. Every
            // accepted follow consumes one interval entitlement, with no clock/start inside it.
            if(s.Actors.Any(a=>!DamageConditionCapacity(s,a.Id)))return new NativeCommandConstraintV1("ConditionContinuationCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 123);
            int n=s.Actors.Length,steps=n+1,offers=steps*(n-1);
            if(!CombatHistoryCapacity.For(s).CanReserveStep(s,steps,offers))return new NativeCommandConstraintV1("ContinuationCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 125);
            return null;
        }
        private NativeCommandConstraintV1 AssessRepositionStepConstraintV1(Snapshot s,Command c)
        {
            var body=s.Actors.Single(a=>a.Id==c.Actor);var error=StepConstraintV1(s,c.Actor,body.X,body.Y,c.X,c.Y,TacticalMoveKind.TacticalReposition);if(error!=null)return error;
            error=TacticalRepositionCapacityConstraintV1(s,c.Actor);if(error!=null)return error;
            return null;
        }

        private string BeginTacticalRepositionStep(Snapshot s,Command c)
        => BeginTacticalRepositionStepFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 BeginTacticalRepositionStepFailureV1(Snapshot s,Command c)
        {
            var failure=AssessRepositionStepConstraintV1(s,c);if(failure!=null)return failure;
            BeginStep(s,c.Actor,c.X,c.Y,TacticalMoveKind.TacticalReposition);AdvanceTacticalFlow(s);return null;
        }
        private string TacticalRepositionCapacityFailure(Snapshot s,string actor)
            => TacticalRepositionCapacityFailureFailureV1(s,actor)?.Code;

        private NativeResolutionFailureV1 TacticalRepositionCapacityFailureFailureV1(Snapshot s,string actor)
            =>TacticalRepositionCapacityConstraintV1(s,actor);

        private NativeCommandConstraintV1 TacticalRepositionCapacityConstraintV1(Snapshot s,string actor)
        {
            int pendingPress=s.Presses.Count(x=>x.TargetId==actor&&s.RuleClock<x.ExpiresAt);
            if(!CombatHistoryCapacity.For(s).CanReserveStep(s,1,pendingPress))return new NativeCommandConstraintV1("ContinuationCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 138);
            return null;
        }
        internal string AssessTacticalMovementCommand(Snapshot s,Command c,out long movementCost)
            => AssessTacticalMovementCommandFailureV1(s,c,out movementCost)?.Code;

        internal NativeResolutionFailureV1 AssessTacticalMovementCommandFailureV1(Snapshot s,Command c,out long movementCost)
            =>AssessTacticalMovementConstraintV1(s,c,out movementCost);

        internal NativeCommandConstraintV1 AssessTacticalMovementConstraintV1(Snapshot s,Command c,out long movementCost)
        {
            movementCost=0;
            if(tactical==null)return new NativeCommandConstraintV1("TacticalMovementNotSelected", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 144);
            if(s==null||c==null||c.Inventory!=null||c.Combat!=null||c.Target==""||c.Kind!=CommandKind.TacticalStep&&c.Kind!=CommandKind.TacticalRepositionStep)
                return new NativeCommandConstraintV1("InvalidTacticalStep", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 146);
            if(s.MeleeAttacks.Any(x=>x.Pending))return new NativeCommandConstraintV1("KnockoutChoicePending", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 147);
            if(PendingMove(s)!=null||CurrentPressOffer(s)!=null)return new NativeCommandConstraintV1("TacticalMovementChoicePending", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 148);
            var encounter=s.Encounter;
            if(encounter==null||c.Actor!=encounter.CurrentActor||c.Target!=encounter.CurrentTurnId)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 150);
            if(c.Kind==CommandKind.TacticalStep&&!HasStance(s))return new NativeCommandConstraintV1("StanceRequired", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 151);
            var body=s.Actors.Single(x=>x.Id==c.Actor);
            var kind=c.Kind==CommandKind.TacticalStep?TacticalMoveKind.Ordinary:TacticalMoveKind.TacticalReposition;
            var error=StepConstraintV1(s,c.Actor,body.X,body.Y,c.X,c.Y,kind);
            if(error!=null)return error;
            error=c.Kind==CommandKind.TacticalStep?OrdinaryStepCapacityConstraintV1(s):TacticalRepositionCapacityConstraintV1(s,c.Actor);
            if(error!=null)return error;
            movementCost=StepCost(s,c.Actor,c.X,c.Y);
            return null;
        }
        internal string BeginCommandStep(Snapshot s,CommandStepOfferRecord offer,int x,int y)
        => BeginCommandStepFailureV1(s,offer,x,y)?.Code;

        internal NativeResolutionFailureV1 BeginCommandStepFailureV1(Snapshot s,CommandStepOfferRecord offer,int x,int y)
        {
            if(offer==null||offer.Status!=CommandStepOfferStatus.Accepted)return NativeResolutionFailureV1.AtOrigin("CommandStepOfferUnavailable","engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs",163);
            var body=s.Actors.Single(a=>a.Id==offer.AllyActorId);
            NativeResolutionFailureV1 error=StepFailureFailureV1(s,offer.AllyActorId,body.X,body.Y,x,y,TacticalMoveKind.CommandStep,offer.Id);if(error!=null)return error;
            int pressCount=s.Presses.Count(p=>p.TargetId==offer.AllyActorId&&s.RuleClock<p.ExpiresAt);
            int movementOverwatchCount=s.OverwatchDesignations.Count(z=>z.Status==OverwatchDesignationStatus.Active&&z.OwnerId!=offer.AllyActorId);
            if(!CombatHistoryCapacity.For(s).CanReserveStep(s,1+pressCount,pressCount)||s.OverwatchOffers.Length+movementOverwatchCount>OverwatchExecutionValidation.MaxOffers)
                return NativeResolutionFailureV1.AtOrigin("ContinuationCapacityReached","engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs",170);
            BeginStep(s,offer.AllyActorId,x,y,TacticalMoveKind.CommandStep,parentCommandStep:offer.Id);AdvanceTacticalFlow(s);return null;
        }
        internal string CommandStepDestinationFailure(Snapshot s,CommandStepOfferRecord offer,int fromX,int fromY,int x,int y)
            => CommandStepDestinationFailureFailureV1(s,offer,fromX,fromY,x,y)?.Code;

        internal NativeResolutionFailureV1 CommandStepDestinationFailureFailureV1(Snapshot s,CommandStepOfferRecord offer,int fromX,int fromY,int x,int y)
            =>CommandStepDestinationConstraintV1(s,offer,fromX,fromY,x,y);

        internal NativeCommandConstraintV1 CommandStepDestinationConstraintV1(Snapshot s,CommandStepOfferRecord offer,int fromX,int fromY,int x,int y)
        {
            if(offer==null||offer.Status!=CommandStepOfferStatus.Pending)return new NativeCommandConstraintV1("CommandStepOfferUnavailable", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 175);
            return StepConstraintV1(s,offer.AllyActorId,fromX,fromY,x,y,TacticalMoveKind.CommandStep,offer.Id);
        }
        internal string BeginDefensiveFormationShift(Snapshot s,string activationId,string actor,int x,int y)
        => BeginDefensiveFormationShiftFailureV1(s,activationId,actor,x,y)?.Code;

        internal NativeResolutionFailureV1 BeginDefensiveFormationShiftFailureV1(Snapshot s,string activationId,string actor,int x,int y)
        {
            var activation=s.DefensiveFormations.SingleOrDefault(f=>f.Id==activationId&&f.Active);
            var shift=activation?.Shifts.SingleOrDefault(x=>x.RecipientActorId==actor&&x.Status==DefensiveFormationShiftStatus.Moving);
            if(shift==null)return NativeResolutionFailureV1.AtOrigin("DefensiveFormationShiftUnavailable","engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs",182);
            var body=s.Actors.Single(a=>a.Id==actor);
            NativeResolutionFailureV1 error=StepFailureFailureV1(s,actor,body.X,body.Y,x,y,TacticalMoveKind.DefensiveFormationShift,
                defensiveFormationId:activationId);if(error!=null)return error;
            int pressCount=s.Presses.Count(p=>p.TargetId==actor&&s.RuleClock<p.ExpiresAt);
            int movementOverwatchCount=s.OverwatchDesignations.Count(z=>z.Status==OverwatchDesignationStatus.Active&&z.OwnerId!=actor);
            if(!CombatHistoryCapacity.For(s).CanReserveStep(s,1+pressCount,pressCount)||s.OverwatchOffers.Length+movementOverwatchCount>OverwatchExecutionValidation.MaxOffers)
                return NativeResolutionFailureV1.AtOrigin("ContinuationCapacityReached","engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs",190);
            BeginStep(s,actor,x,y,TacticalMoveKind.DefensiveFormationShift,parentDefensiveFormation:activationId);
            AdvanceTacticalFlow(s);return null;
        }
        internal string DefensiveFormationDestinationFailure(Snapshot s,string activationId,string actor,int fromX,int fromY,int x,int y)
            => DefensiveFormationDestinationFailureFailureV1(s,activationId,actor,fromX,fromY,x,y)?.Code;

        internal NativeResolutionFailureV1 DefensiveFormationDestinationFailureFailureV1(Snapshot s,string activationId,string actor,int fromX,int fromY,int x,int y)
            =>DefensiveFormationDestinationConstraintV1(s,activationId,actor,fromX,fromY,x,y);

        internal NativeCommandConstraintV1 DefensiveFormationDestinationConstraintV1(Snapshot s,string activationId,string actor,int fromX,int fromY,int x,int y)
        {
            return StepConstraintV1(s,actor,fromX,fromY,x,y,TacticalMoveKind.DefensiveFormationShift,defensiveFormationId:activationId);
        }
        private TacticalMoveRecord NewStep(Snapshot s,string actor,int x,int y,TacticalMoveKind kind,string parent="",string parentCommandStep="",string parentDefensiveFormation="")
        {
            string id="move."+N(s.Revision+1);
            if(kind==TacticalMoveKind.CunningMovement)id+=".cunning."+N(s.TacticalMoves.Length);
            var body=s.Actors.Single(a=>a.Id==actor);var move=new TacticalMoveRecord(id,s.Revision+1,0,s.Encounter.TurnOrdinal,
                actor,body.X,body.Y,x,y,kind,TacticalMoveStatus.AwaitingReactions,Array.Empty<string>(),parentPressOffer:parent,
                parentCommandStepOffer:parentCommandStep,parentDefensiveFormationId:parentDefensiveFormation);
            var context=SourceApproachStepContext(s,actor,x,y);
            return context==null?move:move.WithSourceApproachContext(context);
        }
        private void BeginStep(Snapshot s,string actor,int x,int y,TacticalMoveKind kind,string parent="",string parentCommandStep="",string parentDefensiveFormation="")
        {
            var step=NewStep(s,actor,x,y,kind,parent,parentCommandStep,parentDefensiveFormation);
            var reactors=s.Encounter.Order.Where(id=>EligibleOpportunity(s,id,step)).ToArray();
            var context=step.SourceApproachContext;
            step=new TacticalMoveRecord(step.Id,step.Revision,0,step.TurnOrdinal,actor,step.FromX,step.FromY,x,y,kind,step.Status,reactors,
                parentPressOffer:parent,parentCommandStepOffer:parentCommandStep,parentDefensiveFormationId:parentDefensiveFormation);
            if(context!=null)step=step.WithSourceApproachContext(context);
            s.TacticalMoves=s.TacticalMoves.Concat(new[]{step}).ToArray();
        }
        private bool PressLegal(Snapshot s,PressOfferRecord offer)
        {
            var source=ActivePress(s,offer.ActorId);if(source==null||source.ArmedRevision!=offer.ArmedRevision||source.TargetId!=offer.TargetId||TacticalActor(s,offer.ActorId).PressConsumed)return false;
            var moved=s.TacticalMoves.Single(m=>m.Id==offer.MoveId);var holder=s.Actors.Single(a=>a.Id==offer.ActorId);
            return moved.SourceApproachContext==null&&moved.Status==TacticalMoveStatus.Completed&&moved.ActorId==offer.TargetId
                &&Adjacent(holder.X,holder.Y,moved.FromX,moved.FromY)&&!Adjacent(holder.X,holder.Y,moved.ToX,moved.ToY)
                &&StepFailure(s,offer.ActorId,holder.X,holder.Y,moved.FromX,moved.FromY,TacticalMoveKind.Press)==null;
        }
        private void QueuePress(Snapshot s,TacticalMoveRecord move)
        {
            foreach(var press in s.Presses.Where(p=>p.TargetId==move.ActorId&&s.RuleClock<p.ExpiresAt).OrderBy(p=>p.ArmedRevision).ThenBy(p=>p.ActorId,StringComparer.Ordinal)) {
                var offer=new PressOfferRecord("press."+N(s.Revision+1)+"."+press.ActorId,move.Id,press.ActorId,move.ActorId,s.Revision+1,press.ArmedRevision);
                if(PressLegal(s,offer))s.PressOffers=s.PressOffers.Concat(new[]{offer}).ToArray();
            }
        }
        private void AdvanceTacticalFlow(Snapshot s)
        {
            while(!s.MeleeAttacks.Any(a=>a.Pending)) {
                if(s.SchemaVersion>=Snapshot.OverwatchExecutionSchema&&TestOnlySharedWorldPolicy.EarlierPostStepChoiceThanPress(s))return;
                var move=PendingMove(s);
                if(move!=null) {
                    if(StepFailure(s,move.ActorId,move.FromX,move.FromY,move.ToX,move.ToY,move.Kind,move.ParentCommandStepOffer,move.ParentDefensiveFormationId)!=null) {
                        SetMove(s,move.Progress(move.ResponseIndex,TacticalMoveStatus.Interrupted,s.Revision+1));continue;
                    }
                    int index=move.ResponseIndex;
                    while(index<move.Reactors.Count&&!EligibleOpportunity(s,move.Reactors[index],move))index++;
                    if(index!=move.ResponseIndex){move=move.Progress(index,move.Status);SetMove(s,move);}
                    if(index<move.Reactors.Count)return;
                    long cost=StepCost(s,move.ActorId,move.ToX,move.ToY);
                    if(move.Kind==TacticalMoveKind.Ordinary) {
                        if(move.SourceApproachContext==null)SpendMovement(s,move.ActorId,cost);
                        else SpendExactApproachMovement(s,move.ActorId,move.SourceApproachContext.CostFeet);
                    }
                    else if(move.Kind==TacticalMoveKind.TacticalReposition)CharacterAdvancementRules.SpendReposition(s,move.ActorId,cost);
                    var actor=s.Actors.Single(a=>a.Id==move.ActorId);actor.X=move.ToX;actor.Y=move.ToY;
                    if(move.SourceApproachContext!=null)s.WorldTraversals=s.WorldTraversals.Where(x=>x.ActorId!=move.ActorId).ToArray();
                    if(pressureRetreatDeparture?.Invoke(s,move.ActorId,move.FromX,move.FromY,move.ToX,move.ToY)==true)
                        pressureRetreatCompletion(s,move.ActorId,s.RuleClock,s.Revision+1);
                    if(ObservationRules.Enabled(s))ObservationRules.Refresh(s,s.RuleClock,s.Revision+1);
                    if(cost>0)CharacterAdvancementRules.MarkMoved(s,move.ActorId);
                    s.Clubs=s.Clubs.Select(w=>w.HeldBy==actor.Id?new ClubInstance(w.Id,w.ProfileId,w.OwnerId,w.CustodianId,w.HeldBy,actor.X,actor.Y):w).ToArray();
                    if(s.SchemaVersion>=Snapshot.OverwatchExecutionSchema)
                        s.RepeatingCrossbows=s.RepeatingCrossbows.Select(w=>w.HeldBy==actor.Id
                            ?new RepeatingCrossbowRecord(w.Id,w.ProfileId,w.OwnerId,w.CustodianId,w.HeldBy,w.GripHands,actor.X,actor.Y,w.LoadedBoltLots.ToArray()):w).ToArray();
                    var resources=TacticalActor(s,actor.Id);
                    if(ActiveStance(s,actor.Id)?.Kind==CombatStance.Mobile)SetTactical(s,new ActorTacticalRecord(actor.Id,resources.LastRegularStart,resources.ReactionAvailable,5,resources.PressConsumed,resources.DisengageTurn));
                    move=move.Progress(index,TacticalMoveStatus.Completed,s.Revision+1,cost);SetMove(s,move);
                    if(!CampfireHazardProfile.IsCell(s,move.FromX,move.FromY))SourceCampfireHazardRules.Apply(s,move.ActorId,SourceCampfireHazardTrigger.Movement,move.Id);
                    QueuePress(s,move);continue;
                }
                var offer=CurrentPressOffer(s);
                if(offer!=null) {
                    if(PressLegal(s,offer))return;
                    SetOffer(s,offer.Resolve(PressOfferStatus.Invalidated,s.Revision+1));continue;
                }
                var accepted=s.PressOffers.Where(x=>x.Status==PressOfferStatus.Accepted
                    &&!s.TacticalMoves.Any(m=>m.ParentPressOffer==x.Id)).OrderByDescending(x=>x.CreatedRevision)
                    .ThenBy(x=>x.ArmedRevision).ThenBy(x=>x.Id,StringComparer.Ordinal).FirstOrDefault();
                if(accepted!=null) {
                    var departed=s.TacticalMoves.Single(m=>m.Id==accepted.MoveId);
                    BeginStep(s,accepted.ActorId,departed.FromX,departed.FromY,TacticalMoveKind.Press,accepted.Id);continue;
                }
                return;
            }
        }
        internal void ContinueTacticalFlow(Snapshot s)=>AdvanceTacticalFlow(s);

        private static Command OpportunityAttackCommand(Snapshot s,Command response, TacticalMoveRecord move)
        {
            var request = response.Combat;
            bool unarmed = request.WeaponId == CombatProfileIds.OrdinaryUnarmed;
            return new Command(response.Id, response.Actor, response.ExpectedRevision,
                request.FeatureId!=""?CommandKind.AttackCreatureFeature:CampfireMeleeProfile.IsSelected(s)?CommandKind.AttackMeleeWeapon:unarmed ? CommandKind.AttackUnarmed : CommandKind.AttackClub, move.ActorId,
                combat: new CombatRequest(request.TurnId, unarmed ? "" : request.WeaponId,
                    knockout: request.Knockout, pressInstruction: request.PressInstruction,featureId:request.FeatureId,
                    weaponAbility:request.WeaponAbility,weaponGripHands:request.WeaponGripHands));
        }
        private NativeCommandConstraintV1 OpportunityResponseConstraintV1(Snapshot s,Command c,TacticalMoveRecord move)
        {
            var r=c.Combat;
            if(c.Kind!=CommandKind.RespondOpportunityAttack)return new NativeCommandConstraintV1("OpportunityChoicePending", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 288);
            if(r==null||r.TurnId!=s.Encounter.CurrentTurnId||c.Target!=move.Id||c.X!=0||c.Y!=0||r.Stance!=0)return new NativeCommandConstraintV1("InvalidOpportunityResponse", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 289);
            if(move.ResponseIndex>=move.Reactors.Count||c.Actor!=move.Reactors[move.ResponseIndex])return new NativeCommandConstraintV1("WrongReactionController", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 290);
            if(r.Choice&&TestOnlySharedWorldPolicy.SourceOverwatchAttackTriggerUnavailable(s,c.Actor,move.ActorId))
                return new NativeCommandConstraintV1("OverwatchAttackTriggerNotImplemented","engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs",345);
            if(!EligibleOpportunity(s,c.Actor,move))return new NativeCommandConstraintV1("OpportunityNoLongerEligible", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 291);
            if(!r.Choice&&(r.WeaponId!=""||r.FeatureId!=""||r.Knockout!=AttackKnockoutMode.OrdinaryOutcome||r.PressInstruction!=PressHitInstruction.ArmOrReplace))return new NativeCommandConstraintV1("InvalidOpportunityResponse", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 292);
            return null;
        }
        private NativeCommandConstraintV1 PressResponseConstraintV1(Snapshot s,Command c,PressOfferRecord offer)
        {
            var r=c.Combat;
            if(c.Kind!=CommandKind.RespondPress)return new NativeCommandConstraintV1("PressChoicePending", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 304);
            if(offer==null||r==null||c.Actor!=offer.ActorId||c.Target!=offer.Id||r.TurnId!=s.Encounter.CurrentTurnId||r.WeaponId!=""||r.Stance!=0
                ||r.Knockout!=AttackKnockoutMode.OrdinaryOutcome||r.PressInstruction!=PressHitInstruction.ArmOrReplace||c.X!=0||c.Y!=0)return new NativeCommandConstraintV1("InvalidPressResponse", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 306);
            if(!PressLegal(s,offer))return new NativeCommandConstraintV1("PressNoLongerEligible", "engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs", 307);
            return null;
        }
        private NativeCommandConstraintV1 TacticalChoiceInitialConstraintV1(Snapshot s,Command c,bool sanctuaryPreflight)
        {
            var move=PendingMove(s);
            if(move==null)return PressResponseConstraintV1(s,c,CurrentPressOffer(s));
            var failure=OpportunityResponseConstraintV1(s,c,move);if(failure!=null)return failure;
            // The Sanctuary pre-save branch already enforces these checks before rolling.
            // Ordinary OA reaches Attack only after index advancement and Reaction spending.
            if(!sanctuaryPreflight||!c.Combat.Choice)return null;
            return AssessMeleeAttackConstraintV1(s,OpportunityAttackCommand(s,c,move),out _)
                ??SoldierTacticalFeatures.AttackAuditCapacityConstraintV1(s);
        }
        // Called only after the full shared initial route has succeeded. Native execution
        // advances ResponseIndex and spends Reaction before this Attack prefix; neither
        // field is read by these predicates. Do not invoke a resolver or spend either here.
        internal NativeCommandConstraintV1 OpportunityCommitPrefixConstraintV1(Snapshot s,Command c)
        {
            var move=PendingMove(s);
            if(c.Kind!=CommandKind.RespondOpportunityAttack||c.Combat?.Choice!=true||move==null)return null;
            return AssessMeleeAttackConstraintV1(s,OpportunityAttackCommand(s,c,move),out _);
        }
        private string ResolveTacticalChoice(Snapshot s, Command c, bool assessTactical)
        => ResolveTacticalChoiceFailureV1(s,c,assessTactical)?.Code;

        private NativeResolutionFailureV1 ResolveTacticalChoiceFailureV1(Snapshot s, Command c, bool assessTactical)
        {
            var move=PendingMove(s);var r=c.Combat;
            if(move!=null) {
                var responseFailure=OpportunityResponseConstraintV1(s,c,move);if(responseFailure!=null)return responseFailure;
                var attack = r.Choice ? OpportunityAttackCommand(s,c, move) : null;
                if (assessTactical) return attack == null ? null : AttackFailureV1(s, attack, opportunity: true, assessTactical: true)?.ForCommand(attack);
                SetMove(s,move.Progress(move.ResponseIndex+1,move.Status));
                if (attack != null) {
                    var actor=TacticalActor(s,c.Actor);var reaction=new ReactionClock(actor.ReactionAvailable,lastRegularStart:actor.LastRegularStart).Spend();
                    SetTactical(s,new ActorTacticalRecord(actor.ActorId,actor.LastRegularStart,reaction.Available,actor.MobileFeet,actor.PressConsumed,actor.DisengageTurn));
                    NativeExecutionCaptureV1.Record(s,c.Actor,NativeExecutionEventKindV1.Reaction,new RuleQuantity(1));
                    NativeResolutionFailureV1 error=AttackFailureV1(s,attack,true);if(error!=null)return error.ForCommand(attack).AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                }
                AdvanceTacticalFlow(s);return null;
            }
            var offer=CurrentPressOffer(s);
            var pressFailure=PressResponseConstraintV1(s,c,offer);if(pressFailure!=null)return pressFailure;
            SetOffer(s,offer.Resolve(r.Choice?PressOfferStatus.Accepted:PressOfferStatus.Declined,s.Revision+1));
            if(r.Choice) {
                var actor=TacticalActor(s,c.Actor);SetTactical(s,new ActorTacticalRecord(actor.ActorId,actor.LastRegularStart,actor.ReactionAvailable,actor.MobileFeet,true,actor.DisengageTurn));
                NativeExecutionCaptureV1.Record(s,c.Actor,NativeExecutionEventKindV1.PressEntitlement,new RuleQuantity(1));
                if(s.SchemaVersion<Snapshot.OverwatchExecutionSchema||TestOnlySharedWorldPolicy.NextPostStepAllowsPressFollow(s)) {
                    var departed=s.TacticalMoves.Single(m=>m.Id==offer.MoveId);BeginStep(s,c.Actor,departed.FromX,departed.FromY,TacticalMoveKind.Press,offer.Id);
                }
            }
            AdvanceTacticalFlow(s);return null;
        }
    }
}
#endif
