#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public static partial class CampfirePartyGuide
    {
        private const string PrepShield=CampfireSourceRosterContent.Soldier+".shield.1";
        private const string PrepMace=CampfireSourceRosterContent.Cleric+".mace.1";

        // A shield has no admitted Stow action. Setting it down needs separate
        // player consent, including the loss of the time-zero preparation window.
        public static bool NeedsShieldSetDown(Snapshot s)
        {
            var next=NextPreparation(s,true);
            return next.Kind==CommandKind.DoffPortableShield||next.Kind==CommandKind.HandlePortableEquipment;
        }

        public static string PreparationActor(Snapshot s)=>PreparationActor(s,false);
        public static string PreparationActor(Snapshot s,bool allowSetDownShield)
            =>NextPreparation(s,allowSetDownShield).Actor;

        private static (string Actor,CommandKind Kind) NextPreparation(Snapshot s,bool allowSetDownShield)
        {
            if(!CampfireCompletionProfile.IsSelected(s)||s.Encounter!=null||s.InventoryCombat
                ||s.SourceApproach==null||s.SourcePoison==null||s.SourcePoison.Active!=null
                ||s.WorldTraversals.Length!=0||s.SourceApproach.PendingActivity!=null)return default;

            var phase=s.SourceApproach;
            var last=phase.Activities.LastOrDefault();
            if(last!=null&&last.Revision>phase.BeginRevision&&last.Status==SourceApproachActivityStatus.Cancelled)
                return default;
            if(phase.Phase==CampfireApproachPhase.Approach){
                // Count the player's attempt, irrespective of observers or success.
                // A secured preparation attempt predates real campsite entry.
                const string thief=CampfireSourceRosterContent.Thief;
                if(!ActorLifeRules.CanAct(s,thief)||phase.Activities.Any(a=>a.Revision>phase.BeginRevision
                    &&a.Command.Actor==thief&&a.Command.Kind==CommandKind.Hide))return default;
                return (thief,CommandKind.Hide);
            }

            if(phase.Phase!=CampfireApproachPhase.SecuredPreparation)return default;
            const string soldier=CampfireSourceRosterContent.Soldier;
            if(ActorLifeRules.CanAct(s,soldier)
                &&s.RepeatingCrossbows.Any(w=>w.Id==CampfireSourceRosterContent.SoldierWeaponId
                    &&w.HeldBy==soldier&&w.CustodianId==soldier&&(w.LoadedBoltLots.Count==0
                        ||CampfireTenShotProfile.IsSelected(s)&&w.LoadedBoltLots.Count<CampfireTenShotProfile.Capacity(s,w)))
                &&s.AmmunitionLots.Any(l=>l.Id==CampfireSourceRosterContent.SoldierAmmoLotId
                    &&l.CustodianId==soldier&&l.Accessible&&l.AvailableQuantity>0)){
                var shield=s.PortableEquipment.FirstOrDefault(x=>x.Id==PrepShield&&x.CustodianId==soldier);
                if(shield?.Placement==PortablePlacement.Ground||shield==null&&CampfireTenShotProfile.IsSelected(s))
                    return (soldier,CommandKind.ReloadRepeatingCrossbow);
                if(!allowSetDownShield)return default;
                if(shield?.Placement==PortablePlacement.Worn)return (soldier,CommandKind.DoffPortableShield);
                if(shield?.Placement==PortablePlacement.Carried&&shield.HeldHands==1)
                    return (soldier,CommandKind.HandlePortableEquipment);
                return default;
            }

            const string cleric=CampfireSourceRosterContent.Cleric;
            if(s.RuleClock!=default(RuleTime)&&ActorLifeRules.CanAct(s,cleric)
                &&s.MeleeWeaponReadiness.Any(x=>x.ItemId==PrepMace&&x.Kind==WeaponReadinessKind.BodyStowed)
                &&!phase.Activities.Any(a=>a.Command.Actor==cleric&&a.Command.Target==PrepMace))
                return (cleric,CommandKind.HandleMeleeWeapon);
            return default;
        }

        public static Command PreparationAction(Snapshot s,string actor,Command[] choices)
            =>PreparationAction(s,actor,choices,false);
        public static Command PreparationAction(Snapshot s,string actor,Command[] choices,bool allowSetDownShield)
        {
            var next=NextPreparation(s,allowSetDownShield);
            if(actor==null||actor!=next.Actor||choices==null)return null;
            var current=choices.Where(c=>c!=null&&c.Actor==actor&&c.ExpectedRevision==s.Revision);
            var action=current.FirstOrDefault(c=>c.Kind==next.Kind&&MatchesPreparation(c));
            if(action!=null)return action;

            // Only timed Actions need a wait to reach their own Start. With no
            // traversal, Watch or pending work the offered clock stops there.
            if(next.Kind!=CommandKind.DoffPortableShield&&next.Kind!=CommandKind.ReloadRepeatingCrossbow
                &&next.Kind!=CommandKind.Hide)return null;
            var interval=s.WorldIntervals.FirstOrDefault(i=>i.ActorId==actor);
            if(interval==null||interval.LastStart>=0&&s.WorldSchedule.Start(interval.LastStart)==s.RuleClock)return null;
            return current.FirstOrDefault(c=>c.Kind==CommandKind.AdvanceClock&&c.X>0&&c.Y>0&&new RuleTime(c.X,c.Y)<=new RuleTime(6));
        }

        private static bool MatchesPreparation(Command c)
        {
            switch(c.Kind){
                case CommandKind.DoffPortableShield:return c.Target==PrepShield;
                case CommandKind.HandlePortableEquipment:return c.Target==PrepShield&&c.Inventory?.Handling==HandlingKind.Drop;
                case CommandKind.HandleMeleeWeapon:return c.Target==PrepMace&&c.Inventory?.Handling==HandlingKind.Retrieve;
                case CommandKind.ReloadRepeatingCrossbow:return c.Ranged?.WeaponId==CampfireSourceRosterContent.SoldierWeaponId
                    &&c.Ranged.AmmoLotId==CampfireSourceRosterContent.SoldierAmmoLotId;
                case CommandKind.Hide:return true;
                default:return false;
            }
        }
    }
}
#endif
