#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Only directly perceived physical facts; no creature association or suppression clock.</summary>
    public sealed class ExposedSealView
    {
        public string Id => FerryWraithProfile.Seal;
        public string Description => "Exposed paper seal on a fixed post";
        public int X => 9;
        public int Y => 3;
        public bool Torn { get; }
        internal ExposedSealView(bool torn) { Torn=torn; }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal static bool CanSeeFerrySeal(Snapshot s,string actor)
        {
            if(s.FerryWraith==null||!s.Actors.Any(x=>x.Id==actor)||!ActorLifeRules.CanAct(s,actor))return false;
            var view=View(s,actor);
            return !view.Unaware&&!view.BlocksSight&&ObservationGeometry.GeometricSight(s,actor,
                ObservationGeometry.Position(s,actor),new ObservationPoint(new RuleQuantity(9),new RuleQuantity(3)));
        }

        private string AssessFerrySeal(Snapshot s,Command c)
            => AssessFerrySealFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 AssessFerrySealFailureV1(Snapshot s,Command c)
            =>AssessFerrySealConstraintV1(s,c);

        private NativeCommandConstraintV1 AssessFerrySealConstraintV1(Snapshot s,Command c)
        {
            if(s.FerryWraith==null)return new NativeCommandConstraintV1("ExposedSealUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 31);
            if(!FerryWraithProfile.SealPayloadValid(c))return new NativeCommandConstraintV1("InvalidSealRequest", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 32);
            if(!CanSeeFerrySeal(s,c.Actor))return new NativeCommandConstraintV1("ExposedSealUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 33);
            if(s.FerryWraith.SealDestroyed)return new NativeCommandConstraintV1("ExposedSealAlreadyTorn", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 34);
            if(PendingCalendarChoice(s)||ManufacturingChoicePending(s)||HasPendingRecoveryOffer(s)||s.ManufacturingAdvance!=null)
                return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 36);
            if(TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s))return new NativeCommandConstraintV1("ConditionBoundaryPending", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 37);
            var body=s.Actors.Single(x=>x.Id==c.Actor);
            if(!SharedDeclaredGeometry.SupportsAnchorAt(s,body.X,body.Y))return new NativeCommandConstraintV1("SealActorUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 39);
            if(Math.Max(Math.Abs((long)body.X-9),Math.Abs((long)body.Y-3))>1)return new NativeCommandConstraintV1("SealOutOfReach", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 40);
            if(!ObservationGeometry.LineOfEffectClearToCell(s,c.Actor,9,3))return new NativeCommandConstraintV1("SealEffectLineBlocked", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 41);
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).Action)return new NativeCommandConstraintV1("ConditionPreventsAction", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 42);
            if(AvailableHands(s,c.Actor)<1)return new NativeCommandConstraintV1("UsableHandRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 43);
            if(OrdinaryInventory.Busy(s,c.Actor)||CharacterAdvancementRules.Busy(s,c.Actor)
                ||s.WorldTraversals.Any(x=>x.ActorId==c.Actor)||IsOffCalendarActivity(s,c.Actor)&&ActivityHasLabor(s,c.Actor)
                ||s.ExplorationSearch?.Pending!=null&&s.ExplorationSearch.Definition.SearcherId==c.Actor
                ||s.ExplorationHide?.Pending!=null&&s.ExplorationHide.Definition.HiderId==c.Actor)
                return new NativeCommandConstraintV1("SealRequiresStationaryAccess", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 48);
            var epoch=WorldTiming.ForActor(s,c.Actor);
            if(s.InventoryCombat&&(epoch==null||s.Encounter?.CurrentActor!=c.Actor||s.InventoryTurnActor!=c.Actor))
                return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 51);
            if(epoch!=null)return Interval(s,c.Actor).ActionSpent?new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 52):null;
            if(!IsOffCalendarActivity(s,c.Actor))return new NativeCommandConstraintV1("SealActionLedgerUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 53);
            return ActivityInterval(s,c.Actor).Action!=WorldActionCommitment.None?new NativeCommandConstraintV1("OffCalendarActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs", 54):null;
        }

        private string ResolveFerrySeal(Snapshot s,Command c,bool assess)
        => ResolveFerrySealFailureV1(s,c,assess)?.Code;

        private NativeResolutionFailureV1 ResolveFerrySealFailureV1(Snapshot s,Command c,bool assess)
        {
            NativeResolutionFailureV1 failure=AssessFerrySealFailureV1(s,c);if(failure!=null||assess)return failure;
            var body=s.Actors.Single(x=>x.Id==c.Actor);var epoch=WorldTiming.ForActor(s,c.Actor);
            bool scheduled=epoch!=null;
            string calendar=scheduled?epoch.Id:ActivityInterval(s,c.Actor).CalendarId;
            long interval=scheduled?Interval(s,c.Actor).LastStart:ActivityInterval(s,c.Actor).IntervalIndex;
            var original=s.InventoryCombat?WorldTiming.ForEncounter(s):null;
            long cycle=original==null?-1:original.SlotAt(s.RuleClock)/original.Order.Count;
            var rupture=new SealRuptureRecord(c.Id,s.Revision+1,c.Actor,body.X,body.Y,s.RuleClock,
                scheduled?SealActionLedger.Scheduled:SealActionLedger.OffCalendar,calendar,interval,s.InventoryCombat,
                original?.Id??"",original?.Origin??default,cycle,
                original==null?s.RuleClock.AddSeconds(6):original.Origin.AddSeconds(checked((cycle+2)*6)));
            if(scheduled)SetInterval(s,PayActionWithEvidenceV1(s,Interval(s,c.Actor)));
            else {
                SetActivityInterval(s,ActivityInterval(s,c.Actor).PaySealTear(c.Id,s.Revision+1));
                NativeExecutionCaptureV1.Record(s,c.Actor,NativeExecutionEventKindV1.Action,new RuleQuantity(1));
            }
            s.FerryWraith=s.FerryWraith.Tear(rupture);
            return null;
        }

        private static RuleTime? NextFerrySealBoundary(Snapshot s)
            =>s.FerryWraith?.ClawSuppressed==true?(RuleTime?)s.FerryWraith.Rupture.ExpiresAt:null;

        // Called after due Ends, before any scheduled or off-calendar Start refresh.
        private static void ExpireFerrySealSuppression(Snapshot s)
        {
            if(s.FerryWraith?.ClawSuppressed==true&&s.RuleClock>=s.FerryWraith.Rupture.ExpiresAt)
                s.FerryWraith=s.FerryWraith.Expire(s.Revision+1);
        }

        private IEnumerable<Command> DiscoverFerrySeal(Snapshot s,string actor)
        {
            if(!CanSeeFerrySeal(s,actor)||s.FerryWraith.SealDestroyed)yield break;
            yield return new Command("query.seal.tear",actor,s.Revision,CommandKind.TearExposedSeal,FerryWraithProfile.Seal);
        }
    }

    public sealed partial class ConnectedExpeditionSession
    {
        public ExposedSealView ObserveExposedSeal(ExpeditionSeat seat,string actor)
        {
            lock(gate) {
                var state=simulation.Capture();var grant=SeatGrant(seat);
                return grant!=null&&grant.Controls(actor)&&TestOnlySharedWorldPolicy.CanSeeFerrySeal(state,actor)
                    ?new ExposedSealView(state.FerryWraith.SealDestroyed):null;
            }
        }
    }
}
#endif
