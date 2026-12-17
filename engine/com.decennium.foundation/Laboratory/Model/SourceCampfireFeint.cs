#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation.Laboratory
{
    // The fixed calendar retains every real start. Read the cooldown and the
    // consumed benefit from those starts and paid attacks, including misses.
    public static class SourceFeintRules
    {
        public static int Recharge(Snapshot s)
        {
            if(!CampfireFeintProfile.IsSelected(s)||s.Encounter==null||s.SourceFeints.Length==0)return 0;
            long turn=s.SourceFeints.Last().TurnOrdinal;
            int remaining=2;
            foreach(int ordinal in s.Encounter.ObservedOrdinals)
                if(ordinal>turn&&s.Encounter.ActorAt(ordinal)==CampfireFeintProfile.OwnerId&&--remaining==0)break;
            return remaining;
        }

        public static bool Advantage(Snapshot s,string actor,string target)
        {
            if(actor!=CampfireFeintProfile.OwnerId||!CampfireFeintProfile.IsSelected(s)
                ||!s.InventoryCombat||s.Encounter?.CurrentActor!=actor||s.SourceFeints.Length==0)return false;
            var use=s.SourceFeints.Last();
            return use.Success&&use.TargetId==target&&use.TurnOrdinal==s.Encounter.TurnOrdinal
                &&!s.MeleeAttacks.Any(x=>x.Revision>use.Revision&&x.AttackerId==actor&&x.TargetId==target);
        }

        public static int Modifier(Snapshot s,CharacterAbility ability)
        {
            if(ability!=CharacterAbility.Dexterity&&ability!=CharacterAbility.Charisma)
                throw new ArgumentOutOfRangeException(nameof(ability));
            return CharacterStateFacts.ForActor(s,CampfireFeintProfile.OwnerId,"deception").TotalWithInjury(ability);
        }

        internal static int PassiveInsight(Snapshot s,string target)
            =>checked(10+AbilityCheckRules.Derive(s,target,"insight",CharacterAbility.Wisdom).Total);
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireFeint;

        internal TestOnlySharedWorldPolicy EnableCampfireFeint()
        {
            if(initializationStarted||!sourceCampfireCompletion||sourceCampfireFeint||
                !ContentFingerprint.StartsWith(CampfireScoutedProfile.Prefix,StringComparison.Ordinal))
                throw new InvalidOperationException("Feint requires fresh scouted Campfire content.");
            sourceCampfireFeint=true;
            ContentFingerprint=CampfireFeintProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|"+CampfireFeintProfile.ContentBinding+"|mutual-sight|insight=10+wis-skill|task-check|wire134");
            return this;
        }

        private static NativeCommandConstraintV1 FeintFailure(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfireFeint.cs",line);

        private NativeCommandConstraintV1 SourceFeintConstraintV1(Snapshot s,Command c)
        {
            if(!sourceCampfireFeint||!CampfireFeintProfile.IsSelected(s))return FeintFailure("FeintUnsupported");
            var shape=CampfireFeintProfile.PayloadConstraintV1(s,c);if(shape!=null)return shape;
            if(!CampfireFeintProfile.Owns(s,c.Actor))return FeintFailure("FeintNotOwned");
            if(!s.InventoryCombat||s.Encounter==null||s.WorldSchedule==null)return FeintFailure("FeintRequiresCombat");
            if(PendingCalendarChoice(s)||s.MercyPending!=null||ManufacturingChoicePending(s)||HasPendingRecoveryOffer(s))
                return FeintFailure("TacticalChoicePending");
            if(s.Encounter.CurrentActor!=c.Actor||s.InventoryTurnActor!=c.Actor
                ||s.WorldSchedule.ProcessedSlot!=s.WorldSchedule.SlotAt(s.RuleClock)
                ||s.WorldSchedule.LatestStart(c.Actor,s.WorldSchedule.ProcessedSlot)!=s.Encounter.TurnOrdinal
                ||Interval(s,c.Actor).LastStart!=s.Encounter.TurnOrdinal)return FeintFailure("WrongRegularTurn");
            if(TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s))return FeintFailure("ConditionBoundaryPending");
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).BonusAction||!TestOnlyClubAttackPolicy.Aware(s,c.Actor))
                return FeintFailure("ConditionPreventsBonusAction");
            if(!TestOnlyClubAttackPolicy.HasStance(s))return FeintFailure("StanceRequired");
            if(!CharacterAdvancementRules.BonusActionAvailable(s,c.Actor))return FeintFailure("BonusActionUnavailable");
            if(SourceFeintRules.Recharge(s)!=0)return FeintFailure("FeintRecharging");
            if(OrdinaryInventory.Busy(s,c.Actor)||CharacterAdvancementRules.Busy(s,c.Actor)
                ||s.WorldTraversals.Any(x=>(x.ActorId==c.Actor||x.ActorId==c.Target)&&!SourceApproachSpatial.RetainedEntryPose(s,x)))
                return FeintFailure("FeintRequiresStationaryAccess");
            var from=s.Actors.Single(x=>x.Id==c.Actor);
            var to=s.Actors.SingleOrDefault(x=>x.Id==c.Target);
            if(to==null||!CampfireSourceScenario.Enemies.Contains(c.Target)||!s.Encounter.Order.Contains(c.Target)
                ||!CampfireApproachProfile.IsLocal(s,c.Target)||!s.Lives.Any(x=>x.ActorId==c.Target&&!x.Dead&&x.Hp>0)
                ||!SourceApproachSpatial.Within(s,from,to,10)||!ObservationGeometry.LineOfEffectClear(s,c.Actor,c.Target)
                ||!ObservationRules.CanSee(s,c.Actor,c.Target)||!ObservationRules.CanSee(s,c.Target,c.Actor))
                return FeintFailure("FeintTargetUnavailable");
            return null;
        }

        private NativeResolutionFailureV1 ResolveSourceFeintFailureV1(Snapshot s,Command c)
        {
            var constraint=SourceFeintConstraintV1(s,c);if(constraint!=null)return constraint;
            var ability=(CharacterAbility)c.X;
            int modifier=SourceFeintRules.Modifier(s,ability);
            int dc=SourceFeintRules.PassiveInsight(s,c.Target);
            bool disadvantage=TestOnlyClubAttackPolicy.ConditionsFor(s,c.Actor).View().Has(ConditionKind.Poisoned)
                ||FrightenedRules.VisibleSource(s,c.Actor);
            var roll=PlaytestDice.RollD20(s.RandomState,disadvantageSources:disadvantage?1:0);
            var check=PlaytestRolls.TaskCheck(roll.Natural,modifier,dc);
            var use=new SourceFeintUse(s.Revision+1,s.Encounter.TurnOrdinal,c.Target,ability,modifier,dc,
                roll.First,roll.Second??0,roll.Natural,s.RandomState,roll.NextRandomState,check.Success);
            if(!CharacterAdvancementRules.SpendBonusAction(s,c.Actor))throw new InvalidOperationException("Assessed Feint lost its Bonus Action.");
            s.RandomState=roll.NextRandomState;
            s.SourceFeints=s.SourceFeints.Append(use).ToArray();
            return null;
        }

        private IEnumerable<Command> DiscoverSourceFeint(Snapshot s,string actor)
        {
            if(s.Encounter?.CurrentActor!=actor||!s.InventoryCombat||!CampfireFeintProfile.Owns(s,actor))yield break;
            foreach(string target in CampfireSourceScenario.Enemies)
                foreach(var ability in new[]{CharacterAbility.Dexterity,CharacterAbility.Charisma}){
                    var c=new Command("camp.option.feint."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."+target+"."+ability,
                        actor,s.Revision,CommandKind.UseFeint,target,(int)ability);
                    if(SourceFeintConstraintV1(s,c)==null)yield return c;
                }
        }
    }
}
#endif
