#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireInvocation;

        internal TestOnlySharedWorldPolicy EnableSourceCampfireInvocation()
        {
            if(initializationStarted||!sourceCampfireConsecration||sourceCampfireInvocation)
                throw new InvalidOperationException("Source Invocation requires a fresh source Ground policy.");
            sourceCampfireInvocation=true;
            ContentFingerprint=CampfireInvocationProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source-radiance-invocation-v1|shared-paid-roll|independent-cure|typed-mercy-recipient"
                +"|zero-source-strain|actual-vent-recharge|review-d414bb6d-1718-50c1-bc48-04531f0811fc|wire121");
            return this;
        }

        private static NativeCommandConstraintV1 SourceInvocationConstraint(string code)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfireInvocation.cs",24);

        private NativeCommandConstraintV1 SourceInvocationConstraintV1(Snapshot s,Command c)
        {
            if(!CampfireInvocationProfile.IsSelected(s)||s.SourceInvocation==null)
                return SourceInvocationConstraint("DivineInvocationUnavailable");
            var shape=CampfireInvocationProfile.InvocationPayloadConstraintV1(s,c);if(shape!=null)return shape;
            if(!CampfireInvocationProfile.Owns(s,c.Actor))return SourceInvocationConstraint("DivineInvocationNotOwned");
            if(!s.InventoryCombat||s.Encounter==null||s.WorldSchedule==null)
                return SourceInvocationConstraint("InvocationContextUnsupported");
            if(PendingCalendarChoice(s)||s.MercyPending!=null||ManufacturingChoicePending(s)||HasPendingRecoveryOffer(s))
                return SourceInvocationConstraint("TacticalChoicePending");
            if(s.Encounter.CurrentActor!=c.Actor||s.InventoryTurnActor!=c.Actor
                ||s.WorldSchedule.ProcessedSlot!=s.WorldSchedule.SlotAt(s.RuleClock)
                ||s.WorldSchedule.LatestStart(c.Actor,s.WorldSchedule.ProcessedSlot)!=s.Encounter.TurnOrdinal
                ||Interval(s,c.Actor).LastStart!=s.Encounter.TurnOrdinal)
                return SourceInvocationConstraint("WrongRegularTurn");
            var character=s.Characters.Single(x=>x.ActorId==c.Actor);
            if(character.Levels.Count(x=>x.ClassName=="Cleric")!=4)
                return SourceInvocationConstraint("InvocationClassUnsupported");
            if(TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s))
                return SourceInvocationConstraint("ConditionBoundaryPending");
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).Action)
                return SourceInvocationConstraint("ConditionPreventsAction");
            if(Interval(s,c.Actor).ActionSpent)return SourceInvocationConstraint("ActionAlreadySpent");
            if(OrdinaryInventory.Busy(s,c.Actor)||CharacterAdvancementRules.Busy(s,c.Actor)
                ||s.WorldTraversals.Any(x=>x.ActorId==c.Actor&&!SourceApproachSpatial.RetainedEntryPose(s,x)))
                return SourceInvocationConstraint("InvocationRequiresStationaryAccess");
            var pool=s.ResonancePools.SingleOrDefault(x=>x.ActorId==c.Actor);
            if(pool==null||pool.Maximum!=DeriveResonanceMaximum(character))
                return SourceInvocationConstraint("ResonancePoolUnavailable");
            if(pool.Current<3)return SourceInvocationConstraint("InsufficientResonance");
            var conviction=s.CampfireResources.SingleOrDefault(x=>x.ActorId==c.Actor&&x.ResourceId=="cleric.conviction");
            if(conviction==null)return SourceInvocationConstraint("ConvictionBalanceUnavailable");
            if(conviction.Current<2)return SourceInvocationConstraint("InsufficientConviction");
            if(s.AbilityRecharges.Any(x=>x.ActorId==c.Actor&&x.AbilityId==BishopProfile.Invocation&&x.Remaining>0))
                return SourceInvocationConstraint("DivineInvocationRecharging");
            if(s.SourceInvocation.Uses.Count>=CampfireInvocationProfile.MaxUses)
                return SourceInvocationConstraint("InvocationHistoryFull");
            if(s.SourceInvocation.Uses.Any(x=>x.CalendarId==s.WorldSchedule.Id&&x.TurnOrdinal==s.Encounter.TurnOrdinal))
                return SourceInvocationConstraint("InvocationAlreadyUsedThisTurn");
            int possibleMercy=0;
            foreach(string id in c.DivineInvocation.TargetIds) {
                var target=s.Actors.SingleOrDefault(x=>x.Id==id);var life=s.Lives.SingleOrDefault(x=>x.ActorId==id);
                if(target==null||life==null||life.Dead||!s.Encounter.Order.Contains(id)
                    ||!SoldierTacticalFeatures.IsAlly(s,c.Actor,id)
                    ||s.Creatures.Any(x=>x.ActorId==id&&x.LivingRecipient!=LivingRecipientQualification.Living))
                    return SourceInvocationConstraint("InvocationTargetUnavailable");
                if(s.WorldTraversals.Any(x=>x.ActorId==id&&!SourceApproachSpatial.RetainedEntryPose(s,x)))return SourceInvocationConstraint("InvocationRequiresStationaryAccess");
                var actor=s.Actors.Single(x=>x.Id==c.Actor);
                if(!SourceApproachSpatial.Within(s,actor,target,30)
                    ||ObservationRules.Enabled(s)&&!ObservationGeometry.LineOfEffectClear(s,c.Actor,id)
                    ||id!=c.Actor&&!TestOnlyClubAttackPolicy.CanSee(s,c.Actor,id))
                    return SourceInvocationConstraint("InvocationTargetUnavailable");
                if(s.PeriodicRiders.Any(x=>x.TargetId==id&&x.Present
                    &&!(CampfirePoisonProfile.IsSelected(s)&&SourcePoisonRules.IsBloodleech(x))
                    &&!(CampfireOverwatchProfile.IsSelected(s)&&SourceOverwatchRules.IsBleed(x))
                    &&(!SoldierSniperContent.IsEnabled(s)||!AmmunitionBleedRules.IsValidProfile(x))))
                    return SourceInvocationConstraint("InvocationSourceInteractionUnsupported");
                var mercy=SourceMercyRules.QualifyCurrent(s,id);
                if(mercy?.Eligible==true&&!SourceMercyRules.HealingUsed(s,mercy))possibleMercy++;
            }
            if(s.MercyHealing.Length+possibleMercy>CampfireHealingProfile.MaxMercyUses)
                return SourceInvocationConstraint("MercyHealingHistoryFull");
            if(c.DivineInvocation.CurePreference!=RadianceCurePreference.None) {
                if(!Validation.ValidId(c.Id+".invocation.cure")||!Validation.ValidId(c.Id+".invocation.sync"))
                    return SourceInvocationConstraint("InvocationIdentityCapacityReached");
                string target=c.DivineInvocation.CureTargetId;
                var journal=s.Conditions.Single(x=>x.Target==target);
                if(journal.Now.Time>s.RuleClock)return SourceInvocationConstraint("ConditionCalendarMismatch");
                int count=journal.Now.Equals(RadianceRules.TargetStamp(s,target))?1:2;
                if(journal.Operations.Count+count>CampfireContinuationProfile.Limit(s,ConditionJournal.MaxOperations))
                    return SourceInvocationConstraint("ConditionHistoryCapacityReached");
            }
            return SourcePoisonRules.AssessHealingCapacity(s,c.DivineInvocation.TargetIds);
        }

        private NativeResolutionFailureV1 ResolveSourceInvocationFailureV1(Snapshot s,Command c)
        {
            var failure=SourceInvocationConstraintV1(s,c);if(failure!=null)return failure;
            var pool=s.ResonancePools.Single(x=>x.ActorId==c.Actor);
            var conviction=s.CampfireResources.Single(x=>x.ActorId==c.Actor&&x.ResourceId=="cleric.conviction");
            int dissonance=s.SourceWard?.Strain.Dissonance??s.SourceInvocation.Dissonance;
            int modifier=Math.Max(1,CharacterRuleFacts.ForActor(s,c.Actor).AbilityModifier(CharacterAbility.Wisdom));
            uint random=s.RandomState;var draw=DiceStream.Draw(random,8);
            var rows=new List<InvocationHealingRecord>();
            SetInterval(s,PayActionWithEvidenceV1(s,Interval(s,c.Actor)));
            s.ResonancePools=s.ResonancePools.Select(x=>x.ActorId==c.Actor?x.Pay(3):x).ToArray();
            s.CampfireResources=s.CampfireResources.Select(x=>x==conviction?x.Pay(2):x).ToArray();
            foreach(string id in c.DivineInvocation.TargetIds) {
                var before=s.Lives.Single(x=>x.ActorId==id);
                long potential=View(s,id).HealingPotential(draw.Value+1L+modifier);
                var healed=PlaytestLife.Heal(ActorLifeRules.ReadForResolution(s,before),potential);
                TestOnlyClubAttackPolicy.ApplyLife(s,before,healed);
                rows.Add(new InvocationHealingRecord(id,before.Hp,potential,healed.Hp));
                AmmunitionBleedRules.CureFromPositiveMagicalHealing(s,id,potential);
                SourcePoisonRules.CureBloodleechFromMagicalHealing(s,c,id,draw.Value+1L+modifier,healed.Hp-before.Hp);
                SourceOverwatchRules.CureFromMagicalHealing(s,c,id,draw.Value+1L+modifier,potential,healed.Hp-before.Hp);
            }
            s.RandomState=draw.NextState;
            var epoch=s.WorldSchedule;int turn=s.Encounter.TurnOrdinal;
            string target=c.DivineInvocation.CureTargetId;
            var at=target==""?new ConditionStamp(s.RuleClock):RadianceRules.TargetStamp(s,target);
            var use=new SourceDivineInvocationUse(c.Id,s.Revision+1,c.Actor,"cleric",SourceHealingClassRules.ClericSourceRevision(s),
                epoch.Id,turn,s.RuleClock,c.DivineInvocation,pool.Current,conviction.Current,dissonance,draw.Value+1,modifier,
                random,draw.NextState,draw.WordsConsumed,rows,at);
            // This actual paid use owns the protected vent and magical-activity provenance.
            // No legacy Bishop acquisition or spell-casting envelope is manufactured.
            s.SourceInvocation=s.SourceInvocation.WithUses(s.SourceInvocation.Uses.Append(use));
            s.AbilityRecharges=s.AbilityRecharges.Where(x=>x.ActorId!=c.Actor||x.AbilityId!=BishopProfile.Invocation)
                .Append(new CharacterAbilityRechargeRecord(c.Actor,BishopProfile.Invocation,epoch.Id,turn,epoch.Start(turn),3)).ToArray();
            SourceInvocationRules.SettleAfterBaseHealing(s,c,use);
            ReconcileDyingCadences(s);PauseIncompatibleWork(s);
            return null;
        }

        private IEnumerable<Command> DiscoverSourceInvocation(Snapshot s,string actor)
        {
            if(!CampfireInvocationProfile.Owns(s,actor)||!s.InventoryCombat||s.Encounter?.CurrentActor!=actor
                ||PendingCalendarChoice(s)||s.MercyPending!=null)yield break;
            var allies=CampfireSourceScenario.Party.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
            int index=0;
            string Id()=>"camp.option.invocation."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."
                +(index++).ToString(CultureInfo.InvariantCulture);
            for(int mask=1;mask<(1<<allies.Length);mask++) {
                var selected=allies.Where((_,i)=>(mask&(1<<i))!=0).ToArray();
                if(selected.Length>3)continue;
                var command=new Command(Id(),actor,s.Revision,CommandKind.UseDivineInvocation,
                    divineInvocation:new DivineInvocationRequest(selected));
                if(SourceInvocationConstraintV1(s,command)==null)yield return command;
                foreach(string target in selected)
                    foreach(var preference in new[]{RadianceCurePreference.Frightened,RadianceCurePreference.Poisoned}) {
                        var cure=new Command(Id(),actor,s.Revision,CommandKind.UseDivineInvocation,
                            divineInvocation:new DivineInvocationRequest(selected,target,preference));
                        if(SourceInvocationConstraintV1(s,cure)==null)yield return cure;
                    }
            }
        }
    }
}
#endif
