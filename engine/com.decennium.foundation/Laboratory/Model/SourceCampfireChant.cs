#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation.Laboratory
{
    public static class SourceChantRules
    {
        internal const string Owner=CampfireDivineSmiteProfile.OwnerId;
        internal const string Chant="cleric.base.sacred-chant", Sermon="cleric.arch.sermon-of-purpose";
        internal static bool ActiveFor(Snapshot s,string actor)=>actor==Owner&&s.SourceChant?.Active==true;

        public static bool ReadyToMaintain(Snapshot s)
            =>ActiveFor(s,Owner)&&s.InventoryCombat&&s.Encounter?.CurrentActor==Owner
                &&s.Encounter.TurnOrdinal==s.SourceChant.LastTurn+s.Encounter.Order.Count;

        internal static void End(Snapshot s)
        {
            if(s.SourceChant?.Active!=true)return;
            s.SourceChant.Active=false;
            s.SourceChant.Pulse=0;
            s.SourceChant.LastTurn=0;
        }

        public static bool Recipient(Snapshot s,string id)
        {
            if(s?.Encounter==null||!s.InventoryCombat||!CampfireChantProfile.Healing(s)||!CampfireSourceScenario.Party.Contains(id)||!s.Encounter.Order.Contains(id)
                ||!CampfirePoisonProfile.IsLocal(s,id)||!SoldierTacticalFeatures.IsAlly(s,Owner,id))return false;
            var life=s.Lives.Single(x=>x.ActorId==id);
            var view=TestOnlyClubAttackPolicy.ConditionsFor(s,id).View();
            return !life.Dead&&life.Hp>0&&life.Hp<life.MaximumHp&&!view.Unaware&&!view.BlocksHearing&&view.HealingPotential(1)>0
                &&SourceApproachSpatial.DistanceFeet(s,Owner,id)<=new RuleQuantity(15)
                &&(id==Owner||ObservationGeometry.LineOfEffectClear(s,Owner,id));
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static NativeCommandConstraintV1 ChantFailure(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfireChant.cs",line);

        private NativeCommandConstraintV1 SacredChantConstraint(Snapshot s,Command c)
        {
            if(!CampfireChantProfile.IsSelected(s)||s.SourceChant==null||!CampfireChantCommands.ValidShape(c))
                return ChantFailure("InvalidChantPayload");
            if(!s.InventoryCombat||s.Encounter==null||s.WorldSchedule==null||ResolvedConflict(s))
                return ChantFailure("ChantRequiresCombat");
            if(PendingCalendarChoice(s)||s.MercyPending!=null||ManufacturingChoicePending(s)||HasPendingRecoveryOffer(s))
                return ChantFailure("TacticalChoicePending");
            if(s.Encounter.CurrentActor!=c.Actor||s.InventoryTurnActor!=c.Actor||s.Encounter.CurrentTurnId!=c.Target
                ||s.WorldSchedule.ProcessedSlot!=s.WorldSchedule.SlotAt(s.RuleClock)
                ||s.WorldSchedule.LatestStart(c.Actor,s.WorldSchedule.ProcessedSlot)!=s.Encounter.TurnOrdinal
                ||Interval(s,c.Actor).LastStart!=s.Encounter.TurnOrdinal)return ChantFailure("WrongRegularTurn");
            if(TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s))return ChantFailure("ConditionBoundaryPending");
            if(c.Kind==CommandKind.EndSacredChant)
                return s.SourceChant.Active?null:ChantFailure("ChantNotActive");
            if(!TestOnlyClubAttackPolicy.HasStance(s))return ChantFailure("StanceRequired");
            if(!SourceMeleeClassRules.Owns(s,c.Actor,SourceChantRules.Chant))return ChantFailure("ChantNotOwned");
            if(!CapableWorker(s,c.Actor)||!TestOnlyClubAttackPolicy.Aware(s,c.Actor))return ChantFailure("ActorCannotAct");
            var rights=Permissions(s,c.Actor);
            if(!rights.ConcentrationMayContinue||View(s,c.Actor).BlocksAudibleFeatures)return ChantFailure("ChantCannotConcentrate");
            if(OrdinaryInventory.Busy(s,c.Actor)||CharacterAdvancementRules.Busy(s,c.Actor)
                ||s.WorldTraversals.Any(x=>x.ActorId==c.Actor&&!SourceApproachSpatial.RetainedEntryPose(s,x)))
                return ChantFailure("ChantRequiresStationaryAccess");
            if(c.Kind==CommandKind.MaintainSacredChant){
                if(!SourceChantRules.ReadyToMaintain(s))return ChantFailure("ChantMaintenanceNotDue");
                if(!rights.BonusAction)return ChantFailure("ConditionPreventsBonusAction");
                if(!CharacterAdvancementRules.BonusActionAvailable(s,c.Actor))return ChantFailure("BonusActionUnavailable");
                return null;
            }
            if(s.SourceChant.Active)return ChantFailure("ChantAlreadyActive");
            if(!rights.Action)return ChantFailure("ConditionPreventsAction");
            if(Interval(s,c.Actor).ActionSpent)return ChantFailure("ActionAlreadySpent");
            var pool=s.ResonancePools.SingleOrDefault(x=>x.ActorId==c.Actor);
            if(pool==null||pool.Current<1)return ChantFailure("InsufficientResonance");
            return null;
        }

        private NativeResolutionFailureV1 ResolveSacredChant(Snapshot s,Command c)
        {
            var error=SacredChantConstraint(s,c);
            if(error!=null)return error;
            if(c.Kind==CommandKind.EndSacredChant){
                SourceChantRules.End(s);
                return null;
            }
            if(c.Kind==CommandKind.StartSacredChant){
                EndCastingConcentration(s,c.Actor,c.Id,s.RuleClock,SpellEffectEndReason.Replaced);
                SetInterval(s,PayActionWithEvidenceV1(s,Interval(s,c.Actor)));
                s.ResonancePools=s.ResonancePools.Select(p=>p.ActorId==c.Actor?p.Pay(1):p).ToArray();
                s.SourceChant=new SourceChantState{Active=true};
            }else if(!CharacterAdvancementRules.SpendBonusAction(s,c.Actor))
                throw new InvalidOperationException("Chant maintenance lost its Bonus Action.");

            var chant=s.SourceChant;
            chant.LastTurn=s.Encounter.TurnOrdinal;
            chant.Pulse++;
            // The Bishop moves the award. A capped award cannot be banked for a later pulse.
            int award=SourceMeleeClassRules.Owns(s,c.Actor,SourceChantRules.Sermon)?2:3;
            if(chant.Pulse==award){
                var pool=s.CampfireResources.Single(p=>p.ActorId==c.Actor&&p.ResourceId=="cleric.conviction");
                if(pool.Current<pool.Maximum)
                    s.CampfireResources=s.CampfireResources.Select(p=>p!=pool?p:
                        new CampfireResourcePoolRecord(p.ActorId,p.ResourceId,p.Maximum,p.Current+1,p.FundingId,p.InitialAmount)).ToArray();
            }
            // A pulse is ordinary healing, with no Rite, cure or revival riders.
            if(CampfireChantProfile.Healing(s)){
                foreach(string id in CampfireSourceScenario.Party.Where(id=>SourceChantRules.Recipient(s,id))){
                    var before=s.Lives.Single(l=>l.ActorId==id);
                    long gain=View(s,id).HealingPotential(1);
                    if(gain>0)TestOnlyClubAttackPolicy.ApplyLife(s,before,
                        PlaytestLife.Heal(ActorLifeRules.ReadForResolution(s,before),gain));
                }
            }
            if(chant.Pulse==3)SourceChantRules.End(s);
            PauseIncompatibleWork(s);
            return null;
        }

        private IEnumerable<Command> DiscoverSacredChant(Snapshot s,string actor)
        {
            if(actor!=SourceChantRules.Owner||!s.InventoryCombat||s.Encounter?.CurrentActor!=actor)yield break;
            var kind=s.SourceChant.Active?CommandKind.MaintainSacredChant:CommandKind.StartSacredChant;
            var option=new Command("camp.chant."+s.Revision.ToString(CultureInfo.InvariantCulture),
                actor,s.Revision,kind,s.Encounter.CurrentTurnId);
            if(SacredChantConstraint(s,option)==null)yield return option;
            if(s.SourceChant.Active){
                var end=new Command("camp.chant.end."+s.Revision.ToString(CultureInfo.InvariantCulture),
                    actor,s.Revision,CommandKind.EndSacredChant,s.Encounter.CurrentTurnId);
                if(SacredChantConstraint(s,end)==null)yield return end;
            }
        }
    }
}
#endif
