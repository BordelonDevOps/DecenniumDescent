#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    internal static partial class SourcePoisonRules
    {
        private static void HealBloodleech(Snapshot s,Command c,SourcePoisonAttackAttempt attempt)
        {
            if(s.SourcePoison.CriticalHealing.Any(x=>x.DoseId==attempt.DoseId))return;
            var before=s.Lives.Single(x=>x.ActorId==attempt.SourceOwnerId);
            uint random=s.RandomState;var roll=DiceStream.Draw(random,4);
            var life=ActorLifeRules.ReadForResolution(s,before);
            long potential=TestOnlyClubAttackPolicy.ConditionsFor(s,before.ActorId).View().HealingPotential(roll.Value+1);
            var healed=PlaytestLife.Heal(life,potential);
            TestOnlyClubAttackPolicy.ApplyLife(s,before,healed);s.RandomState=roll.NextState;
            var row=new SourcePoisonCriticalHealingRecord(Identity("recovery",attempt.AttackId),attempt.AttackId,attempt.DoseId,c.Id,
                s.Revision+1,s.RuleClock,before.ActorId,roll.Value+1,before.Hp,life.MaximumHp,potential,healed.Hp,random,roll.NextState,roll.WordsConsumed);
            s.SourcePoison=s.SourcePoison.WithCriticalHealing(s.SourcePoison.CriticalHealing.Append(row));
            // The base recovery is nonmagical. Its finite, positive actual gain can qualify
            // the separately magical Mercy event; capped zero recovery cannot trigger Mercy.
            SourceMercyRules.HealAfterBloodleech(s,c,row);
        }
        internal static void ValidateBloodleechHealingTrigger(Snapshot s,Command c,SourcePoisonCriticalHealingRecord use)
        {
            if(!Enabled(s)||use==null||!s.SourcePoison.CriticalHealing.Contains(use)||use.SettlementCommandId!=c.Id
                ||use.Revision!=s.Revision+1||use.At!=s.RuleClock||s.Lives.Single(x=>x.ActorId==use.ActorId).Hp!=use.HpAfter
                ||!s.SourcePoison.AttackAttempts.Any(x=>x.AttackId==use.AttackId&&x.DoseId==use.DoseId&&x.SourceOwnerId==use.ActorId&&x.Hit&&x.Critical)
                ||!s.SourcePoison.Saves.Any(x=>x.AttackId==use.AttackId&&x.RecipeId==Bloodleech&&!x.Success))
                throw new ArgumentException("Bloodleech Mercy requires its actual once-per-dose recovery.");
        }
        internal static void CureBloodleechFromMagicalHealing(Snapshot s,Command c,string target,long rawPotential,long actualGain=0,string producer="primary")
        {
            if(!Enabled(s)||rawPotential<=0||s.Lives.Single(x=>x.ActorId==target).Dead)return;
            var riders=s.PeriodicRiders.Where(x=>IsBloodleech(x)&&x.TargetId==target&&x.Present).ToArray();
            if(riders.Length==0)return;
            if(c==null||actualGain<0||s.PeriodicRiderEvents.Length>=PeriodicRiderValidation.MaxEvents)
                throw new InvalidOperationException("Bloodleech cure requires actual healing and available history.");
            string id=Identity("healing",c.Id+"|"+target+"|"+producer);
            string healer=producer=="mercy"?s.MercyHealing.Single(x=>x.ProducerCommandId==c.Id&&x.ProducerTargetId==target
                &&x.Revision==s.Revision+1).Qualification.OwnerId:c.Actor;
            if(s.PeriodicRiderEvents.Any(x=>x.EventId==id))throw new InvalidOperationException("Magical healing cure already settled.");
            s.PeriodicRiders=s.PeriodicRiders.Select(x=>riders.Contains(x)?x.End(s.RuleClock,"healing"):x).ToArray();
            s.PeriodicRiderEvents=s.PeriodicRiderEvents.Append(new PeriodicRiderEventRecord(id,PeriodicRiderEventKind.MagicalHealing,
                PeriodicRiderOutcome.HealingCure,s.Revision+1,s.RuleClock,-1,healer,target,"",
                producer=="mercy"?"source.mercy":"source."+c.Kind,true,0,0,0,0,rawPotential,actualGain,s.RandomState,s.RandomState,0)).ToArray();
        }
        internal static void RecordTick(Snapshot s,PeriodicRiderRecord rider,string eventId,TypedDamageRecord defense)
        {
            if(!Enabled(s)||!IsBloodleech(rider))return;
            if(s.SourcePoison.Ticks.Count>=CampfirePoisonProfile.MaxTicks)throw new InvalidOperationException("Poison tick history is full.");
            s.SourcePoison=s.SourcePoison.WithTicks(s.SourcePoison.Ticks.Append(new SourcePoisonTickRecord(eventId,rider.Id,s.Revision+1,s.RuleClock,defense)));
        }
    }
}
#endif
