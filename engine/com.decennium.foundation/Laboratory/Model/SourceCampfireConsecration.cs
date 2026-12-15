#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireConsecration;

        internal TestOnlySharedWorldPolicy EnableSourceCampfireConsecration()
        {
            if(initializationStarted||!sourceCampfireHealing||sourceCampfireConsecration)
                throw new InvalidOperationException("Source Consecration requires a fresh source healing policy.");
            sourceCampfireConsecration=true;
            ContentFingerprint=CampfireConsecrationProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source-consecrate-ground-v1|fixed-owner-start-expiry|actual-recharge|source-healing-predecessors"
                +"|review-e82e9e9b-26fc-5c49-97ce-2e5d3f51fd4f|wire120");
            return this;
        }

        private static NativeCommandConstraintV1 SourceConsecrateConstraint(string code)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfireConsecration.cs",24);

        private NativeCommandConstraintV1 SourceConsecrateConstraintV1(Snapshot s,Command c)
        {
            if(!CampfireConsecrationProfile.IsSelected(s)||s.SourceConsecration==null)
                return SourceConsecrateConstraint("ConsecrationUnavailable");
            if(!ConsecrationRules.PayloadValid(c)||c.MercySelection!=null)
                return SourceConsecrateConstraint("InvalidConsecrateRequest");
            if(!SourceConsecrationRules.Owns(s,c.Actor,ConsecrationProfile.Consecrate))
                return SourceConsecrateConstraint("ConsecrateNotOwned");
            if(!s.InventoryCombat||s.Encounter==null||s.WorldSchedule==null)
                return SourceConsecrateConstraint("ConsecrateContextUnsupported");
            if(PendingCalendarChoice(s)||s.MercyPending!=null||ManufacturingChoicePending(s)||HasPendingRecoveryOffer(s))
                return SourceConsecrateConstraint("TacticalChoicePending");
            if(s.Encounter.CurrentActor!=c.Actor||s.InventoryTurnActor!=c.Actor
                ||s.WorldSchedule.ProcessedSlot!=s.WorldSchedule.SlotAt(s.RuleClock)
                ||s.WorldSchedule.LatestStart(c.Actor,s.WorldSchedule.ProcessedSlot)!=s.Encounter.TurnOrdinal
                ||Interval(s,c.Actor).LastStart!=s.Encounter.TurnOrdinal)
                return SourceConsecrateConstraint("WrongRegularTurn");
            var character=s.Characters.Single(x=>x.ActorId==c.Actor);
            if(character.Levels.Count(x=>x.ClassName=="Cleric")!=4)
                return SourceConsecrateConstraint("ConsecrateClassUnsupported");
            if(TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s))
                return SourceConsecrateConstraint("ConditionBoundaryPending");
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).Action)
                return SourceConsecrateConstraint("ConditionPreventsAction");
            if(Interval(s,c.Actor).ActionSpent)return SourceConsecrateConstraint("ActionAlreadySpent");
            if(OrdinaryInventory.Busy(s,c.Actor)||CharacterAdvancementRules.Busy(s,c.Actor)
                ||s.WorldTraversals.Any(x=>x.ActorId==c.Actor&&!SourceApproachSpatial.RetainedEntryPose(s,x)))
                return SourceConsecrateConstraint("ConsecrateRequiresStationaryAccess");
            if(s.AbilityRecharges.Any(x=>x.ActorId==c.Actor&&x.AbilityId==ConsecrationProfile.Consecrate&&x.Remaining>0))
                return SourceConsecrateConstraint("ConsecrateRecharging");
            var request=c.GetConsecrateRequest();var actor=s.Actors.Single(x=>x.Id==c.Actor);
            if(!SourceConsecrationRules.PerceivesCenter(s,c.Actor,request.X,request.Y)
                ||!SourceApproachSpatial.WithinCell(s,actor,request.X,request.Y,30)
                ||ObservationRules.Enabled(s)&&!ObservationGeometry.LineOfEffectClearToCell(s,c.Actor,request.X,request.Y))
                return SourceConsecrateConstraint("ConsecratePointUnavailable");
            var pool=s.ResonancePools.SingleOrDefault(x=>x.ActorId==c.Actor);
            if(pool==null||pool.Maximum!=DeriveResonanceMaximum(character))
                return SourceConsecrateConstraint("ResonancePoolUnavailable");
            if(pool.Current<2)return SourceConsecrateConstraint("InsufficientResonance");
            if(s.SourceConsecration.Zones.Count>=CampfireConsecrationProfile.MaxZones)
                return SourceConsecrateConstraint("ConsecrationHistoryFull");
            return null;
        }

        private NativeResolutionFailureV1 ResolveSourceConsecrateFailureV1(Snapshot s,Command c)
        {
            var failure=SourceConsecrateConstraintV1(s,c);if(failure!=null)return failure;
            var epoch=s.WorldSchedule;int turn=s.Encounter.TurnOrdinal;
            var pool=s.ResonancePools.Single(x=>x.ActorId==c.Actor);
            var deadline=GuardArithmeticV1("SourceConsecrate.ownerStartExpiry",()=>epoch.Start(checked(turn+3L*epoch.Order.Count)));
            var request=c.GetConsecrateRequest();
            var zone=new SourceConsecrationZone(c.Id,s.Revision+1,c.Actor,"cleric",SourceHealingClassRules.ClericSourceRevision(s),
                request.X,request.Y,s.RuleClock,epoch.Id,turn,deadline,pool.Current);
            // Preserve the source replacement rule. In this fixed initiative profile,
            // recharge and expiry coincide, so genuine recasts follow Expiry instead.
            var zones=s.SourceConsecration.Zones.Select(x=>x.End!=ConsecrationEnd.Active||x.OwnerId!=c.Actor?x
                :x.ExpiresAt<=s.RuleClock?x.Finish(ConsecrationEnd.Expiry,s.Revision+1,x.ExpiresAt)
                :x.Finish(ConsecrationEnd.Replacement,s.Revision+1,s.RuleClock)).Append(zone);
            SetInterval(s,PayActionWithEvidenceV1(s,Interval(s,c.Actor)));
            s.ResonancePools=s.ResonancePools.Select(x=>x.ActorId==c.Actor?x.Pay(2):x).ToArray();
            s.SourceConsecration=s.SourceConsecration.WithZones(zones);
            s.AbilityRecharges=s.AbilityRecharges.Where(x=>x.ActorId!=c.Actor||x.AbilityId!=ConsecrationProfile.Consecrate)
                .Append(new CharacterAbilityRechargeRecord(c.Actor,ConsecrationProfile.Consecrate,epoch.Id,turn,epoch.Start(turn),3)).ToArray();
            return null;
        }

        private IEnumerable<Command> DiscoverSourceConsecration(Snapshot s,string actor)
        {
            if(!SourceConsecrationRules.Owns(s,actor,ConsecrationProfile.Consecrate))yield break;
            // Source134 already admits points on the authored campsite. Enumerate its
            // full floor here; the native constraint below still decides each point.
            // Preserve the five-by-five discovery surface for predecessor sessions.
            bool campsite=CampfireCompletionProfile.IsSelected(s);
            if(campsite&&(!s.InventoryCombat||s.Encounter?.CurrentActor!=actor||Interval(s,actor).ActionSpent))yield break;
            int width=campsite?CampfireApproachProfile.Width:5,height=campsite?CampfireApproachProfile.Height:5;
            for(int y=0;y<height;y++)for(int x=0;x<width;x++) {
                var command=new Command("camp.option.consecrate."+s.Revision.ToString(CultureInfo.InvariantCulture)
                    +"."+x.ToString(CultureInfo.InvariantCulture)+"."+y.ToString(CultureInfo.InvariantCulture),
                    actor,s.Revision,CommandKind.UseConsecrate,consecrate:new ConsecrateRequest(x,y));
                if(SourceConsecrateConstraintV1(s,command)==null)yield return command;
            }
        }
    }
}
#endif
