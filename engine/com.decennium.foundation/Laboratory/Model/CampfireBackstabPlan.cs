#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public static partial class CampfireCoordination
    {
        // Return only the player's intent. Neither planning nor expiry consults
        // any observer's Stealth result. A failed attempt presents the same UI.
        public static Command BackstabPlan(Snapshot s)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s))return null;
            var carries=s.SourceApproach?.Entry?.Actors;
            if(carries!=null&&(!s.InventoryCombat||carries.Single(x=>x.ActorId==CampfireSourceRosterContent.Thief).FirstEndRevision!=0))
                return null;
            for(int i=s.Receipts.Length-1;i>=0;i--) {
                var row=s.Receipts[i];
                var kind=CampfireCoordinatedProfile.ReceiptKind(row);
                if(kind==CommandKind.CancelPreparedBackstab)return null;
                if(kind!=CommandKind.PrepareBackstab)continue;
                var plan=CommandHistory.Read(row);
                if(carries!=null){
                    var target=carries.Single(x=>x.ActorId==plan.Target);
                    if(!target.Surprised||target.FirstEndRevision!=0)return null;
                }
                return CampfirePreparedOpening.Undisturbed(s,plan.CampfireOpening.Intent,row.Revision)?plan:null;
            }
            return null;
        }

        public static bool IsPlannedStrike(Snapshot s,Command c)
        {
            if(c?.Kind!=CommandKind.AttackMeleeWeapon||c.Actor!=CampfireSourceRosterContent.Thief||
                s.Encounter?.CurrentActor!=c.Actor||!s.InventoryCombat||c.ExpectedRevision!=s.Revision)return false;
            var plan=BackstabPlan(s);
            if(plan==null||plan.Target!=c.Target||
                s.SourceApproach.Entry.Actors.Single(x=>x.ActorId==c.Actor).FirstTurnOrdinal!=s.Encounter.TurnOrdinal)return false;
            // Compare the full weapon choice. The live command still has its
            // own idempotency key, revision, payment and current turn.
            return plan.CampfireOpening.Rebind(s.Revision,s.Encounter.CurrentTurnId).Fingerprint==c.Fingerprint;
        }

        internal static bool EarnedStrike(Snapshot s,string target)
        {
            var plan=BackstabPlan(s);
            if(plan==null||plan.Target!=target||!ObservationRules.CanSee(s,plan.Actor,target))return false;
            var attempt=s.ObservationActions.LastOrDefault(x=>x.ActorId==plan.Actor&&x.Kind==ObservationActionKind.Hide
                &&x.Revision>s.SourceApproach.BeginRevision&&x.Revision<=plan.ExpectedRevision);
            return attempt!=null&&s.ObservationHideResults.Any(x=>x.AttemptId==attempt.Id&&x.ObserverId==target&&x.HiddenEstablished);
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static Command CancelBackstab(Snapshot s,Command plan)
            =>new Command("ambush.discard."+s.Revision.ToString(CultureInfo.InvariantCulture),
                plan.Actor,s.Revision,CommandKind.CancelPreparedBackstab,plan.Id);

        private IEnumerable<Command> DiscoverBackstabPlans(Snapshot s,string actor)
        {
            var current=CampfireCoordination.BackstabPlan(s);
            if(current!=null)yield return CancelBackstab(s,current);
            if(!s.ObservationActions.Any(x=>x.ActorId==actor&&x.Kind==ObservationActionKind.Hide
                &&x.Revision>s.SourceApproach.BeginRevision))yield break;
            foreach(var declaration in DiscoverSourceApproachDeclarations(s,actor)) {
                var intent=declaration.CampfireOpening.Intent;
                if(intent.Kind!=CommandKind.AttackMeleeWeapon||intent.Target=="")continue;
                var held=s.PortableEquipment.Single(x=>x.Id==intent.Combat.WeaponId);
                if(SourceMeleeWeaponRules.Profile(held.ProfileId)?.Finesse!=true)continue;
                yield return new Command(declaration.Id+".plan",actor,s.Revision,CommandKind.PrepareBackstab,
                    intent.Target,campfireOpening:declaration.CampfireOpening);
            }
        }

        private NativeCommandConstraintV1 BackstabPlanConstraint(Snapshot s,Command c)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s)||c.Actor!=CampfireSourceRosterContent.Thief)
                return ApproachConstraint("IndependentStrikeUnavailable");
            if(c.Kind==CommandKind.CancelPreparedBackstab) {
                if(s.InventoryCombat&&(s.Encounter?.CurrentActor!=c.Actor||PendingCalendarChoice(s)))
                    return ApproachConstraint("NotThiefDecision");
                return CampfireCoordination.BackstabPlan(s)?.Id==c.Target?null:ApproachConstraint("PlanUnavailable");
            }
            if(!CampfireScoutedProfile.Staging(s)||s.SourceApproach.Phase!=CampfireApproachPhase.Approach
                ||s.WorldTraversals.Length!=0||s.SourceApproach.PendingActivity!=null||c.CampfireOpening==null)
                return ApproachConstraint("RequiresStationaryScoutedApproach");
            var intent=c.CampfireOpening.Intent;
            if(intent.Kind!=CommandKind.AttackMeleeWeapon||intent.Id==c.Id||intent.ExpectedRevision!=s.Revision
                ||!s.ObservationActions.Any(x=>x.ActorId==c.Actor&&x.Kind==ObservationActionKind.Hide
                    &&x.Revision>s.SourceApproach.BeginRevision))return ApproachConstraint("AttemptHideFirst");
            var item=s.PortableEquipment.FirstOrDefault(x=>x.Id==intent.Combat?.WeaponId&&x.CustodianId==c.Actor);
            if(item==null||SourceMeleeWeaponRules.Profile(item.ProfileId)?.Finesse!=true)
                return ApproachConstraint("ReadyFinesseWeaponRequired");
            if(!IsScoutedOpeningTarget(s,intent,c.Target)||!DiscoverSourceApproachIntentChoices(s,c.Actor).Any(x=>
                x.Kind==CommandKind.AttackMeleeWeapon&&x.Id==intent.Id&&
                new CampfireOpeningRequest(x).Rebind(s.Revision,SourceApproachTurnId(s,c.Actor),c.Target).Fingerprint==intent.Fingerprint))
                return ApproachConstraint("PlannedFinesseStrikeUnavailable");
            return null;
        }
    }
}
#endif
