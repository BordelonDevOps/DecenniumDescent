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
        private bool sourceCampfireLayOnHands;

        internal TestOnlySharedWorldPolicy EnableSourceCampfireLayOnHands()
        {
            if(initializationStarted||!sourceCampfireInvocation||sourceCampfireLayOnHands)
                throw new InvalidOperationException("Source Lay on Hands requires a fresh source Invocation policy.");
            sourceCampfireLayOnHands=true;
            ContentFingerprint=CampfireLayOnHandsProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source-lay-on-hands-v1|finite-pool20|touch|separate-five-point-cleansing|typed-mercy"
                +"|review-f81adcfe-7b03-58d3-ad9f-9630c5ca767d|wire122");
            return this;
        }

        private static NativeCommandConstraintV1 SourceLayOnHandsConstraint(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfireLayOnHands.cs",line);

        private NativeCommandConstraintV1 SourceLayOnHandsConstraintV1(Snapshot s,Command c)
        {
            if(!CampfireLayOnHandsProfile.IsSelected(s)||s.SourceLayOnHands==null)
                return SourceLayOnHandsConstraint("LayOnHandsUnavailable");
            var shape=CampfireLayOnHandsProfile.PayloadConstraintV1(s,c);if(shape!=null)return shape;
            if(!CampfireLayOnHandsProfile.Owns(s,c.Actor))return SourceLayOnHandsConstraint("LayOnHandsNotOwned");
            if(c.LayOnHands.Mode==LayOnHandsMode.DiseaseSave)
                return SourceLayOnHandsConstraint("LayOnHandsDiseaseSaveSourceUnavailable");
            if(!s.InventoryCombat||s.Encounter==null||s.WorldSchedule==null)
                return SourceLayOnHandsConstraint("LayOnHandsContextUnsupported");
            if(PendingCalendarChoice(s)||s.MercyPending!=null||ManufacturingChoicePending(s)||HasPendingRecoveryOffer(s))
                return SourceLayOnHandsConstraint("TacticalChoicePending");
            if(s.Encounter.CurrentActor!=c.Actor||s.InventoryTurnActor!=c.Actor
                ||s.WorldSchedule.ProcessedSlot!=s.WorldSchedule.SlotAt(s.RuleClock)
                ||s.WorldSchedule.LatestStart(c.Actor,s.WorldSchedule.ProcessedSlot)!=s.Encounter.TurnOrdinal
                ||Interval(s,c.Actor).LastStart!=s.Encounter.TurnOrdinal)
                return SourceLayOnHandsConstraint("WrongRegularTurn");
            if(TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s))
                return SourceLayOnHandsConstraint("ConditionBoundaryPending");
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).Action)
                return SourceLayOnHandsConstraint("ConditionPreventsAction");
            if(Interval(s,c.Actor).ActionSpent)return SourceLayOnHandsConstraint("ActionAlreadySpent");
            // Only the Paladin's supported touch modes waive the hand requirement.
            // Equipment, interaction budgets and every other hand check stay intact.
            if(!CampfireEquippedTouchProfile.IsSelected(s)&&SourceMeleeFreeHands(s,c.Actor)<1)
                return SourceLayOnHandsConstraint("LayOnHandsFreeHandRequired");
            if(OrdinaryInventory.Busy(s,c.Actor)||CharacterAdvancementRules.Busy(s,c.Actor)
                ||s.WorldTraversals.Any(x=>(x.ActorId==c.Actor||x.ActorId==c.Target)&&!SourceApproachSpatial.RetainedEntryPose(s,x)))
                return SourceLayOnHandsConstraint("LayOnHandsRequiresStationaryAccess");
            var pool=s.CampfireResources.SingleOrDefault(x=>x.ActorId==c.Actor&&x.ResourceId==CampfireLayOnHandsProfile.PoolId);
            if(pool==null)return SourceLayOnHandsConstraint("LayOnHandsPoolUnavailable");
            if(pool.Current<c.LayOnHands.Points)return SourceLayOnHandsConstraint("InsufficientLayOnHandsPoints");
            if(s.SourceLayOnHands.Uses.Count>=CampfireLayOnHandsProfile.MaxUses)
                return SourceLayOnHandsConstraint("LayOnHandsHistoryFull");
            var actor=s.Actors.Single(x=>x.Id==c.Actor);
            var target=s.Actors.SingleOrDefault(x=>x.Id==c.Target);
            var life=s.Lives.SingleOrDefault(x=>x.ActorId==c.Target);
            var creature=s.Creatures.SingleOrDefault(x=>x.ActorId==c.Target);
            if(target==null||life==null||life.Dead||!s.Encounter.Order.Contains(c.Target)
                ||creature!=null&&creature.LivingRecipient!=LivingRecipientQualification.Living)
                return SourceLayOnHandsConstraint("LayOnHandsTargetUnavailable");
            if(!SourceApproachSpatial.Within(s,actor,target,5)
                ||ObservationRules.Enabled(s)&&!ObservationGeometry.LineOfEffectClear(s,c.Actor,c.Target)
                ||c.Target!=c.Actor&&!TestOnlyClubAttackPolicy.CanSee(s,c.Actor,c.Target))
                return SourceLayOnHandsConstraint("LayOnHandsTouchUnavailable");
            if(s.PeriodicRiders.Any(x=>x.TargetId==c.Target&&x.Present
                &&!(CampfirePoisonProfile.IsSelected(s)&&SourcePoisonRules.IsBloodleech(x))
                &&!(CampfireOverwatchProfile.IsSelected(s)&&SourceOverwatchRules.IsBleed(x))
                &&(!SoldierSniperContent.IsEnabled(s)||!AmmunitionBleedRules.IsValidProfile(x))))
                return SourceLayOnHandsConstraint("LayOnHandsSourceInteractionUnsupported");
            if(c.LayOnHands.Mode==LayOnHandsMode.Heal) {
                var mercy=SourceMercyRules.QualifyCurrent(s,c.Target);
                if(mercy?.Eligible==true&&!SourceMercyRules.HealingUsed(s,mercy)
                    &&s.MercyHealing.Length>=CampfireHealingProfile.MaxMercyUses)
                    return SourceLayOnHandsConstraint("MercyHealingHistoryFull");
            } else {
                if(!Validation.ValidId(c.Id+".hands.cure")||!Validation.ValidId(c.Id+".hands.sync"))
                    return SourceLayOnHandsConstraint("LayOnHandsIdentityCapacityReached");
                var journal=s.Conditions.Single(x=>x.Target==c.Target);
                if(journal.Now.Time>s.RuleClock)return SourceLayOnHandsConstraint("ConditionCalendarMismatch");
                int count=journal.Now.Equals(RadianceRules.TargetStamp(s,c.Target))?1:2;
                if(journal.Operations.Count+count>CampfireContinuationProfile.Limit(s,ConditionJournal.MaxOperations))
                    return SourceLayOnHandsConstraint("ConditionHistoryCapacityReached");
            }
            return c.LayOnHands.Mode==LayOnHandsMode.Heal?SourcePoisonRules.AssessHealingCapacity(s,new[]{c.Target}):null;
        }

        private NativeResolutionFailureV1 ResolveSourceLayOnHandsFailureV1(Snapshot s,Command c)
        {
            var failure=SourceLayOnHandsConstraintV1(s,c);if(failure!=null)return failure;
            var pool=s.CampfireResources.Single(x=>x.ActorId==c.Actor&&x.ResourceId==CampfireLayOnHandsProfile.PoolId);
            var before=s.Lives.Single(x=>x.ActorId==c.Target);
            SetInterval(s,PayActionWithEvidenceV1(s,Interval(s,c.Actor)));
            s.CampfireResources=s.CampfireResources.Select(x=>x==pool?x.Pay(c.LayOnHands.Points):x).ToArray();
            long potential=0;
            if(c.LayOnHands.Mode==LayOnHandsMode.Heal) {
                potential=View(s,c.Target).HealingPotential(c.LayOnHands.Points);
                var healed=PlaytestLife.Heal(ActorLifeRules.ReadForResolution(s,before),potential);
                TestOnlyClubAttackPolicy.ApplyLife(s,before,healed);
                AmmunitionBleedRules.CureFromPositiveMagicalHealing(s,c.Target,potential);
                SourcePoisonRules.CureBloodleechFromMagicalHealing(s,c,c.Target,c.LayOnHands.Points,healed.Hp-before.Hp);
                SourceOverwatchRules.CureFromMagicalHealing(s,c,c.Target,c.LayOnHands.Points,potential,healed.Hp-before.Hp);
            }
            var at=c.LayOnHands.Mode==LayOnHandsMode.CurePoisoned?RadianceRules.TargetStamp(s,c.Target):new ConditionStamp(s.RuleClock);
            var source=s.CampfireGenesis.Sources.Single(x=>x.Id=="paladin");
            var use=new SourceLayOnHandsUse(c.Id,s.Revision+1,c.Actor,"paladin",source.Revision,s.WorldSchedule.Id,
                s.Encounter.TurnOrdinal,s.RuleClock,c.Target,c.LayOnHands,pool.Current,before.Hp,potential,
                s.Lives.Single(x=>x.ActorId==c.Target).Hp,s.RandomState,at);
            s.SourceLayOnHands=s.SourceLayOnHands.WithUses(s.SourceLayOnHands.Uses.Append(use));
            RecordSourceBlessingActivity(s,c,new SpellTurnIdentity(c.Actor,s.WorldSchedule.Id,s.Encounter.TurnOrdinal,s.Encounter.TurnOrdinal),
                CastingActivityKind.MagicalClassAbility);
            SourceLayOnHandsRules.SettleAfterBaseEffect(s,c,use);
            ReconcileDyingCadences(s);PauseIncompatibleWork(s);
            return null;
        }

        private CommandQueryResult QuerySourceLayOnHands(Snapshot s,Command c)
        {
            var failure=SourceLayOnHandsConstraintV1(s,c);
            return new CommandQueryResult(true,failure==null,failure?.NativeCode??"Available",s.Revision,failure==null?
                new[]{new CommandCost("action","",1),new CommandCost("lay-on-hands",c.Actor,c.LayOnHands.Points)}:null);
        }

        private IEnumerable<Command> DiscoverSourceLayOnHands(Snapshot s,Authority authority,string actor)
        {
            if(!CampfireLayOnHandsProfile.Owns(s,actor)||!s.InventoryCombat||s.Encounter?.CurrentActor!=actor
                ||PendingCalendarChoice(s)||s.MercyPending!=null)yield break;
            int index=0;
            foreach(var target in s.Actors.Where(x=>authority.Controls(x.Id)).OrderBy(x=>x.Id,StringComparer.Ordinal)) {
                foreach(var choice in Enumerable.Range(1,4).Select(points=>new LayOnHandsRequest(LayOnHandsMode.Heal,points))
                    .Append(new LayOnHandsRequest(LayOnHandsMode.CurePoisoned,5))) {
                    var command=new Command("camp.option.hands."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."
                        +(index++).ToString(CultureInfo.InvariantCulture),actor,s.Revision,CommandKind.UseLayOnHands,target.Id,layOnHands:choice);
                    if(SourceLayOnHandsConstraintV1(s,command)==null)yield return command;
                }
            }
        }
    }
}
#endif
