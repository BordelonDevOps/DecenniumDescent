#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    internal static class SourceOverwatchRules
    {
        internal static bool IsBleed(PeriodicRiderRecord rider)=>rider!=null
            &&rider.ProfileId==PeriodicRiderFixture.ProfileId&&rider.SourceId==PeriodicRiderFixture.SourceId
            &&rider.FamilyId==PeriodicRiderFixture.FamilyId;

        // The registered automatic-healing endpoint uses positive potential before
        // caps or prohibitions. Corrupted may reduce actual healing to zero without
        // preventing this cure; retain the raw amount for its actual producer join.
        internal static void CureFromMagicalHealing(Snapshot s,Command c,string target,long rawPotential,
            long adjustedPotential,long actualGain,string producer="primary")
        {
            if(!CampfireOverwatchProfile.IsSelected(s)||rawPotential<=0
                ||s.Lives.Single(x=>x.ActorId==target).Dead)return;
            var riders=s.PeriodicRiders.Where(x=>IsBleed(x)&&x.TargetId==target&&x.Present).ToArray();
            if(riders.Length==0)return;
            if(c==null||rawPotential<=0||actualGain<0||s.PeriodicRiderEvents.Length>=PeriodicRiderValidation.MaxEvents)
                throw new InvalidOperationException("Overwatch cure requires its actual healing event and history capacity.");
            string id="overwatch.healing."+TestOnlyContentManifest.Hash(c.Id+"|"+target+"|"+producer).Substring(0,24);
            if(s.PeriodicRiderEvents.Any(x=>x.EventId==id))throw new InvalidOperationException("Overwatch cure already settled.");
            string healer=producer=="mercy"?s.MercyHealing.Single(x=>x.ProducerCommandId==c.Id
                &&x.ProducerTargetId==target&&x.Revision==s.Revision+1).Qualification.OwnerId:c.Actor;
            s.PeriodicRiders=s.PeriodicRiders.Select(x=>riders.Contains(x)?x.End(s.RuleClock,"healing"):x).ToArray();
            s.PeriodicRiderEvents=s.PeriodicRiderEvents.Append(new PeriodicRiderEventRecord(id,
                PeriodicRiderEventKind.MagicalHealing,PeriodicRiderOutcome.HealingCure,s.Revision+1,s.RuleClock,-1,
                healer,target,"",producer=="mercy"?"source.mercy":"source."+c.Kind,true,
                0,0,0,0,rawPotential,actualGain,s.RandomState,s.RandomState,0)).ToArray();
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static void ResolveSourceOverwatchPushSave(Snapshot s,Command c,OverwatchRiderChoiceRecord pending,
            out int natural,out int modifier,out int dc,out long total,out bool success,
            out uint randomBefore,out uint randomAfter,out long words)
        {
            if(!CampfireOverwatchProfile.IsSelected(s)||pending.Status!=OverwatchRiderChoiceStatus.Pending
                ||c.Kind!=CommandKind.ResolveOverwatchRider||c.Actor!=pending.OwnerId||c.Target!=pending.Id
                ||c.OverwatchRider!=OverwatchRider.Push||!s.OverwatchRiderChoices.Contains(pending))
                throw new ArgumentException("Source Push requires the actual pending Overwatch choice.");
            if(s.SourceAuraSaves.Length>=CampfireContinuationProfile.Limit(s,CampfireMeleeProfile.MaxAuraSaves)
                ||s.SourcePoison.Consumptions.Count>=CampfirePoisonProfile.MaxConsumptions)
                throw new InvalidOperationException("Source Push save history is full.");
            var target=ActorNumericFacts.ForActor(s,pending.TargetId);
            var owner=CharacterRuleFacts.ForActor(s,pending.OwnerId);
            var life=s.Lives.Single(x=>x.ActorId==pending.TargetId);
            var aura=SourceMeleeClassRules.QualifyAura(s,pending.TargetId);
            int basis=checked(target.AbilityModifier(CharacterAbility.Strength)
                +CharacterAdvancementRules.SaveProficiencyBonus(s,pending.TargetId,"STR")-life.LinkedInjuries.Count
                +ExpeditionStrainRules.Current(s,pending.TargetId).SavingThrowModifier
                +SourcePoisonRules.SavePenalty(s,pending.TargetId,c.Id));
            modifier=SourceMeleeClassRules.AuraModifier(aura,basis);
            dc=checked(8+owner.ProficiencyBonus+owner.AbilityModifier(CharacterAbility.Constitution));
            randomBefore=s.RandomState;randomAfter=randomBefore;natural=0;total=0;words=0;success=false;
            bool automatic=life.Dead||life.Hp==0||AutomaticPushStrengthSaveFailure(s,pending.TargetId);
            if(!automatic) {
                var roll=PlaytestDice.RollD20(randomBefore);natural=roll.Natural;
                randomAfter=roll.NextRandomState;words=roll.WordsConsumed;
                var save=PlaytestRolls.SavingThrow(natural,modifier,dc);total=save.Total;success=save.Success;
            }
            SourcePoisonRules.ConsumeSavePenalty(s,pending.TargetId,c.Id);
            s.RandomState=randomAfter;
            string id="source.aura.save."+(s.Revision+1).ToString(CultureInfo.InvariantCulture)
                +"."+s.SourceAuraSaves.Length.ToString(CultureInfo.InvariantCulture);
            s.SourceAuraSaves=s.SourceAuraSaves.Append(new SourceAuraOfFaithSaveRecord(id,c.Id,s.Revision+1,s.RuleClock,
                AuraSaveConsumer.Push,aura,basis,0,dc,natural,automatic,success,randomBefore,randomAfter,words)).ToArray();
        }
    }
}
#endif
