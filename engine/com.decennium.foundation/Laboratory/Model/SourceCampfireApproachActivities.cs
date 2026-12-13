#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static NativeCommandConstraintV1 ApproachActivityConstraint(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfireApproachActivities.cs",line);
        private static bool SourceApproachActivityCommand(CommandKind kind)=>SourceMeleeHandlingCommand(kind)&&kind!=CommandKind.ReleaseMeleeGrip
            ||kind==CommandKind.ReloadRepeatingCrossbow||kind==CommandKind.ApplyPreparedPoison
            ||kind==CommandKind.Hide||kind==CommandKind.Search||kind==CommandKind.CancelCampfireActivity;
        private static bool ApproachActivityAction(CommandKind kind)=>kind==CommandKind.ReloadRepeatingCrossbow
            ||kind==CommandKind.DoffPortableShield||kind==CommandKind.EquipPortableItem||kind==CommandKind.Hide||kind==CommandKind.Search;
        private static int ApproachActivitySeconds(CommandKind kind)=>ApproachActivityAction(kind)||kind==CommandKind.ApplyPreparedPoison?6:1;

        private NativeCommandConstraintV1 SourceApproachActivityPhysicalConstraint(Snapshot s,Command c)
        {
            if(SourceMeleeHandlingCommand(c.Kind))return AssessSourceMeleeHandlingConstraintV1(s,c,true);
            if(c.Kind==CommandKind.ReloadRepeatingCrossbow)return AssessRepeatingCrossbowConstraintV1(s,c,out _,true);
            if(c.Kind==CommandKind.ApplyPreparedPoison){
                var shape=CampfirePoisonProfile.PayloadConstraintV1(s,c);if(shape!=null)return shape;
                if(c.Actor!=CampfirePoisonProfile.OwnerId)return ApproachActivityConstraint("PreparationNotOwned");
                return SourcePoisonCoatingConstraintV1(s,c,true);
            }
            if(SourceApproachObservationActivity(c.Kind))return SourceApproachObservationConstraintV1(s,c);
            return ApproachActivityConstraint("OrdinaryActivityUnsupported");
        }

        private NativeCommandConstraintV1 SourceApproachActivityConstraintV1(Snapshot s,Command c)
        {
            if(!CampfireApproachProfile.IsSelected(s)||s.Encounter!=null
                ||s.SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice||!CampfireSourceScenario.Party.Contains(c.Actor))
                return ApproachActivityConstraint("OrdinaryActivityUnavailable");
            var pending=s.SourceApproach.PendingActivity;
            if(c.Kind==CommandKind.CancelCampfireActivity){
                if(pending==null||pending.Command.Actor!=c.Actor||pending.Command.Id!=c.Target)return ApproachActivityConstraint("NoMatchingOrdinaryActivity");
                return c.Fingerprint==new Command(c.Id,c.Actor,c.ExpectedRevision,c.Kind,c.Target).Fingerprint?null:ApproachActivityConstraint("InvalidActivityCancellation");
            }
            if(!SourceApproachActivityCommand(c.Kind))return ApproachActivityConstraint("OrdinaryActivityUnsupported");
            if(pending!=null||s.SourcePoison.Active!=null)return ApproachActivityConstraint("OrdinaryActivityAlreadyPending");
            if(s.SourceApproach.Activities.Count>=64)return ApproachActivityConstraint("OrdinaryActivityHistoryFull");
            if(s.WorldTraversals.Length!=0)return ApproachActivityConstraint("ActivityRequiresStationaryActor");
            if(!CapableWorker(s,c.Actor)||OrdinaryInventory.Busy(s,c.Actor))return ApproachActivityConstraint("WorkerCannotPerformTask");
            var interval=Interval(s,c.Actor);
            bool action=ApproachActivityAction(c.Kind),bonus=c.Kind==CommandKind.ApplyPreparedPoison;
            if(action||bonus){
                if(interval.LastStart<0||s.RuleClock!=s.WorldSchedule.Start(interval.LastStart))return ApproachActivityConstraint("ActivityMustBeginAtOwnStart");
                if(action&&(interval.ActionSpent||!Permissions(s,c.Actor).Action))return ApproachActivityConstraint("ActionUnavailable");
                if(bonus&&(!Permissions(s,c.Actor).BonusAction||!CharacterAdvancementRules.BonusActionAvailable(s,c.Actor)))return ApproachActivityConstraint("BonusActionUnavailable");
            }
            return SourceApproachActivityPhysicalConstraint(s,c);
        }

        private NativeResolutionFailureV1 BeginSourceApproachActivityFailureV1(Snapshot s,Command c)
        {
            var failure=SourceApproachActivityConstraintV1(s,c);if(failure!=null)return failure;
            if(c.Kind==CommandKind.CancelCampfireActivity){EndApproachActivity(s,c,SourceApproachActivityStatus.Cancelled);return null;}
            var interval=Interval(s,c.Actor);bool action=ApproachActivityAction(c.Kind),bonus=c.Kind==CommandKind.ApplyPreparedPoison;
            if(action)SetInterval(s,PayActionWithEvidenceV1(s,interval));
            if(bonus&&!CharacterAdvancementRules.SpendBonusAction(s,c.Actor))throw new InvalidOperationException("Assessed ordinary Bonus Action disappeared.");
            // The owning phase gate permits only advancement/cancellation while this record
            // is pending. Its exact command reserves the actual item/ammunition/dose; no
            // synthetic stock, transfer, or result exists until successful completion.
            var activity=new SourceApproachActivityRecord(c,s.Revision+1,s.RuleClock,s.RuleClock.AddSeconds(ApproachActivitySeconds(c.Kind)),
                s.WorldSchedule.Id,interval.LastStart,action,bonus);
            s.SourceApproach=s.SourceApproach.WithActivities(s.SourceApproach.Activities.Append(activity));return null;
        }

        private static RuleTime? NextSourceApproachActivityBoundary(Snapshot s)=>s.SourceApproach?.PendingActivity?.DueAt;
        private static void EndApproachActivity(Snapshot s,Command cause,SourceApproachActivityStatus status)
        {
            var pending=s.SourceApproach.PendingActivity;if(pending==null)throw new InvalidOperationException("An actual activity is required.");
            s.SourceApproach=s.SourceApproach.WithActivities(s.SourceApproach.Activities.Select(a=>a==pending?a.WithEnd(status,cause.Id,s.Revision+1,s.RuleClock):a));
        }
        private NativeResolutionFailureV1 CompleteSourceApproachActivitiesFailureV1(Snapshot s,Command clockCommand)
        {
            var pending=s.SourceApproach?.PendingActivity;if(pending==null)return null;
            if(s.RuleClock>pending.DueAt)return NativeResolutionFailureV1.AtOrigin("OrdinaryActivityBoundarySkipped","engine/com.decennium.foundation/Laboratory/Model/SourceCampfireApproachActivities.cs",91);
            var c=pending.Command;
            if(!CapableWorker(s,c.Actor)||s.WorldTraversals.Any(x=>x.ActorId==c.Actor)){
                EndApproachActivity(s,clockCommand,SourceApproachActivityStatus.Cancelled);return null;
            }
            if(s.RuleClock<pending.DueAt)return null;
            var failure=SourceApproachActivityPhysicalConstraint(s,c);
            if(failure!=null){EndApproachActivity(s,clockCommand,SourceApproachActivityStatus.Cancelled);return null;}
            if(SourceMeleeHandlingCommand(c.Kind))ApplySourceMeleeHandling(s,c);
            else if(c.Kind==CommandKind.ReloadRepeatingCrossbow){
                var reload=AssessRepeatingCrossbowConstraintV1(s,c,out var facts,true);
                if(reload!=null)return reload;
                ApplySourceReloadTransfer(s,facts);
            } else if(c.Kind==CommandKind.ApplyPreparedPoison){
                s.SourcePoison=s.SourcePoison.WithCoatings(s.SourcePoison.Coatings.Append(new SourcePoisonCoatingRecord(c.Id,s.Revision+1,c.Actor,
                    c.PoisonApply.DoseId,c.Target,s.WorldSchedule.Id,checked((int)Interval(s,c.Actor).LastStart),s.RuleClock,SourceMeleeFreeHands(s,c.Actor))));
            } else {
                var observed=CompleteSourceApproachObservationFailureV1(s,pending,clockCommand);if(observed!=null)return observed;
            }
            EndApproachActivity(s,clockCommand,SourceApproachActivityStatus.Completed);return null;
        }

        private static IEnumerable<CommandCost> SourceApproachActivityCosts(Snapshot s,Command c)
        {
            if(c.Kind==CommandKind.CancelCampfireActivity)yield break;
            yield return new CommandCost("active-seconds","",ApproachActivitySeconds(c.Kind));
            if(ApproachActivityAction(c.Kind))yield return new CommandCost("action","",1);
            if(c.Kind==CommandKind.ApplyPreparedPoison){yield return new CommandCost("bonus-action","",1);yield return new CommandCost("prepared-poison",c.PoisonApply.DoseId,1);}
            if(c.Kind==CommandKind.ReloadRepeatingCrossbow)yield return new CommandCost("ammunition",c.Ranged.AmmoLotId,c.Ranged.Amount);
        }

        private IEnumerable<Command> DiscoverSourceApproachActivities(Snapshot s,string actor)
        {
            if(!CampfireSourceScenario.Party.Contains(actor)||s.Encounter!=null)yield break;
            var pending=s.SourceApproach.PendingActivity;int index=0;
            string prefix="camp.activity."+s.Revision.ToString(CultureInfo.InvariantCulture)+".";
            Command Make(CommandKind kind,string target="",InventoryRequest inventory=null,RangedRequest ranged=null,SourcePoisonApplyRequest poison=null)
                =>new Command(prefix+(index++).ToString(CultureInfo.InvariantCulture),actor,s.Revision,kind,target,inventory:inventory,ranged:ranged,poisonApply:poison);
            if(pending!=null){if(pending.Command.Actor==actor)yield return Make(CommandKind.CancelCampfireActivity,pending.Command.Id);yield break;}
            foreach(var item in s.PortableEquipment.Where(x=>x.OwnerId==actor).OrderBy(x=>x.Id,StringComparer.Ordinal)){
                if(SourceMeleeWeaponRules.IsWeaponProfile(item.ProfileId)){
                    foreach(var handling in new[]{HandlingKind.Retrieve,HandlingKind.Stow,HandlingKind.Drop,HandlingKind.Pickup})
                        yield return Make(CommandKind.HandleMeleeWeapon,item.Id,new InventoryRequest(new RuleQuantity(1),handling:handling));
                }
                if(item.ProfileId=="armor-and-shields.shield"){
                    yield return Make(CommandKind.DoffPortableShield,item.Id);yield return Make(CommandKind.EquipPortableItem,item.Id);
                    foreach(var handling in new[]{HandlingKind.Drop,HandlingKind.Pickup})yield return Make(CommandKind.HandlePortableEquipment,item.Id,new InventoryRequest(new RuleQuantity(1),handling:handling));
                }
            }
            foreach(var crossbow in s.RepeatingCrossbows.Where(x=>x.OwnerId==actor)){
                foreach(var handling in new[]{HandlingKind.Drop,HandlingKind.Pickup})yield return Make(CommandKind.HandleMeleeWeapon,crossbow.Id,new InventoryRequest(new RuleQuantity(1),handling:handling));
                string marker=Interval(s,actor).LastStart<0?s.WorldSchedule.Id+".bootstrap":s.WorldSchedule.MarkerId(Interval(s,actor).LastStart);
                foreach(var lot in s.AmmunitionLots.Where(x=>x.OwnerId==actor)){
                    int amount=Math.Min(5-crossbow.LoadedBoltLots.Count,lot.AvailableQuantity);
                    if(amount>0)yield return Make(CommandKind.ReloadRepeatingCrossbow,ranged:new RangedRequest(marker,crossbow.Id,lot.Id,amount));
                }
            }
            if(actor==CampfirePoisonProfile.OwnerId)foreach(var dose in s.SourcePoison.Doses.Where(x=>!s.SourcePoison.Coatings.Any(c=>c.DoseId==x.Id)))
                foreach(var weapon in s.MeleeWeaponReadiness.Where(x=>x.Kind==WeaponReadinessKind.Held))
                    yield return Make(CommandKind.ApplyPreparedPoison,weapon.ItemId,poison:new SourcePoisonApplyRequest(dose.Id));
            foreach(var command in DiscoverSourceApproachObservation(s,actor))yield return command;
        }
    }
}
#endif
