#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Actual prepared-dose consequences. All reads are projections; only a committed
    /// native attack/save/healing producer may append a consumption or consequence.</summary>
    internal static partial class SourcePoisonRules
    {
        internal const string Bloodleech="poison.bloodleech",Crippler="poison.crippler",Venombite="poison.venombite";
        internal const string BleedProfile="thief.bloodleech.bleed",BleedFamily="family.bleeding";
        private static bool Enabled(Snapshot s)=>CampfirePoisonProfile.IsSelected(s)&&s.SourcePoison!=null;
        private static NativeCommandConstraintV1 Constraint(string code)=>new NativeCommandConstraintV1(code,
            "engine/com.decennium.foundation/Laboratory/Model/SourcePoisonRules.cs",1);
        internal static string Identity(string kind,string value)
        {
            using(var sha=SHA256.Create())return "poison."+kind+"."+string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(value))
                .Take(12).Select(x=>x.ToString("x2",CultureInfo.InvariantCulture)));
        }
        internal static bool IsBloodleech(PeriodicRiderRecord x)=>x!=null&&x.ProfileId==BleedProfile;
        private static SourcePoisonCoatingRecord Coating(Snapshot s,string weapon)
            =>!Enabled(s)?null:s.SourcePoison.Coatings.SingleOrDefault(x=>x.WeaponId==weapon&&x.Present&&x.ExpiresAt>s.RuleClock);
        private static long NextStart(Snapshot s,string target)
        {
            int index=s.WorldSchedule.Order.ToList().IndexOf(target);if(index<0)throw new ArgumentException("Poison target has no actual calendar.");
            long first=checked(s.WorldSchedule.ProcessedSlot+1);
            return checked(first+(index-first%s.WorldSchedule.Order.Count+s.WorldSchedule.Order.Count)%s.WorldSchedule.Order.Count);
        }
        private static IEnumerable<SourcePoisonApplicationRecord> Latest(Snapshot s,string target,string recipe,SourcePoisonComponentKind kind)
        {
            if(!Enabled(s))return Array.Empty<SourcePoisonApplicationRecord>();
            return s.SourcePoison.Applications.Where(x=>x.TargetId==target&&x.RecipeId==recipe
                &&(kind==SourcePoisonComponentKind.Normal?x.NormalComponentId:x.CriticalComponentId)!="")
                .GroupBy(x=>x.OwnerId,StringComparer.Ordinal).Select(g=>g.OrderByDescending(x=>x.Revision).ThenByDescending(x=>x.Id,StringComparer.Ordinal).First());
        }
        private static bool Present(Snapshot s,SourcePoisonApplicationRecord x,SourcePoisonComponentKind kind)
        {
            if(kind==SourcePoisonComponentKind.Critical) {
                if(!x.CriticalExpiresAt.HasValue||s.RuleClock>=x.CriticalExpiresAt.Value)return false;
            } else if(x.RecipeId==Bloodleech)
                return s.PeriodicRiders.Any(r=>r.Id==x.NormalComponentId&&r.Present);
            else if(x.RecipeId==Venombite)
                return TestOnlyClubAttackPolicy.ConditionsFor(s,x.TargetId).Applications.Any(a=>a.Id==x.NormalComponentId&&a.Present(new EffectClockMarker(s.RuleClock)));
            else if(s.RuleClock>=x.NormalExpiresAt)return false;
            return !s.SourcePoison.Consumptions.Any(c=>c.ApplicationId==x.Id&&c.Component==kind);
        }
        private static IEnumerable<SourcePoisonApplicationRecord> Active(Snapshot s,string actor,string recipe,SourcePoisonComponentKind kind)
            =>Latest(s,actor,recipe,kind).Where(x=>Present(s,x,kind));
        internal static int AttackPenalty(Snapshot s,string actor)=>Active(s,actor,Crippler,SourcePoisonComponentKind.Normal).Any()?-1:0;
        internal static long AdjustSpeed(Snapshot s,string actor,long speed)
            =>Active(s,actor,Crippler,SourcePoisonComponentKind.Critical).Any()?speed/2:speed;
        internal static bool IsCrippledBy(Snapshot s,string owner,string target)
            =>Active(s,target,Crippler,SourcePoisonComponentKind.Normal).Concat(Active(s,target,Crippler,SourcePoisonComponentKind.Critical)).Any(x=>x.OwnerId==owner);
        internal static int SavePenalty(Snapshot s,string actor,string cause,bool reconstruct=false)
        {
            if(!Enabled(s))return 0;
            if(reconstruct)return s.SourcePoison.Consumptions.Any(c=>c.CauseId==cause&&c.Component==SourcePoisonComponentKind.Critical
                &&s.SourcePoison.Applications.Any(a=>a.Id==c.ApplicationId&&a.TargetId==actor&&a.RecipeId==Venombite))?-1:0;
            return Active(s,actor,Venombite,SourcePoisonComponentKind.Critical).Any()?-1:0;
        }
        private static void Consume(Snapshot s,string actor,string cause,string recipe,SourcePoisonComponentKind kind)
        {
            if(!Enabled(s))return;
            foreach(var a in Active(s,actor,recipe,kind).ToArray()) {
                if(s.SourcePoison.Consumptions.Count>=CampfirePoisonProfile.MaxConsumptions)throw new InvalidOperationException("Poison consumption history is full.");
                var row=new SourcePoisonConsumptionRecord(Identity("consume",cause+"|"+a.Id+"|"+kind),a.Id,kind,cause,s.Revision+1,s.RuleClock);
                s.SourcePoison=s.SourcePoison.WithConsumptions(s.SourcePoison.Consumptions.Append(row));
            }
        }
        internal static void ConsumeAttackPenalty(Snapshot s,string actor,string cause)=>Consume(s,actor,cause,Crippler,SourcePoisonComponentKind.Normal);
        internal static void ConsumeSavePenalty(Snapshot s,string actor,string cause)=>Consume(s,actor,cause,Venombite,SourcePoisonComponentKind.Critical);
        internal static NativeCommandConstraintV1 AssessAttackCapacity(Snapshot s,string actor,string target,string weapon)
        {
            if(!Enabled(s))return null;
            if(s.SourcePoison.Consumptions.Count>CampfirePoisonProfile.MaxConsumptions-2)return Constraint("PoisonConsumptionHistoryFull");
            var coating=Coating(s,weapon);if(coating==null)return null;
            if(s.SourcePoison.AttackAttempts.Count>=CampfirePoisonProfile.MaxAttackAttempts
                ||s.SourcePoison.Saves.Count>=CampfirePoisonProfile.MaxSaves
                ||s.SourcePoison.Applications.Count>=CampfirePoisonProfile.MaxApplications
                ||s.SourcePoison.CriticalHealing.Count>=CampfirePoisonProfile.MaxCriticalHealing
                ||s.SourceAuraSaves.Length>CampfireContinuationProfile.Limit(s,CampfireMeleeProfile.MaxAuraSaves)-2
                ||s.PeriodicRiders.Length>=PeriodicRiderValidation.MaxRiders
                ||s.PeriodicRiderEvents.Length>PeriodicRiderValidation.MaxEvents-4
                ||s.MercyHealing.Length>=CampfireHealingProfile.MaxMercyUses)
                return Constraint("PoisonEffectHistoryFull");
            var journal=s.Conditions.Single(x=>x.Target==target);
            if(journal.Operations.Count>CampfireContinuationProfile.Limit(s,ConditionJournal.MaxOperations)-5)return Constraint("ConditionHistoryCapacityReached");
            return null;
        }
        internal static NativeCommandConstraintV1 AssessHealingCapacity(Snapshot s,IEnumerable<string> targets)
        {
            if(!Enabled(s))return null;
            int events=targets.Distinct(StringComparer.Ordinal).Sum(target=>(s.PeriodicRiders.Any(x=>IsBloodleech(x)&&x.TargetId==target&&x.Present)?1:0)
                +(CampfireOverwatchProfile.IsSelected(s)&&s.PeriodicRiders.Any(x=>SourceOverwatchRules.IsBleed(x)&&x.TargetId==target&&x.Present)?1:0));
            return s.PeriodicRiderEvents.Length>PeriodicRiderValidation.MaxEvents-events?Constraint("PoisonCureHistoryFull"):null;
        }
        internal static void CaptureMeleeAttempt(Snapshot s,Command c,string attackId,long revision,string weaponId,CombatAttackRoll attack)
        {
            if(!Enabled(s))return;
            ConsumeAttackPenalty(s,c.Actor,attackId);
            var coating=Coating(s,weaponId);if(coating==null)return;
            if(s.SourcePoison.AttackAttempts.Any(x=>x.AttackId==attackId))throw new InvalidOperationException("Poison attempt already consumed.");
            int remaining=2-s.SourcePoison.AttackAttempts.Count(x=>x.CoatingId==coating.Id);
            if(remaining<1)throw new InvalidOperationException("Poison coating has no attempts.");
            var row=new SourcePoisonAttackAttempt(attackId,c.Id,revision,coating.Id,coating.DoseId,coating.ActorId,c.Actor,c.Target,
                weaponId,s.RuleClock,remaining,attack.Hit,attack.Critical);
            s.SourcePoison=s.SourcePoison.WithAttackAttempts(s.SourcePoison.AttackAttempts.Append(row));
            if(remaining==1)s.SourcePoison=s.SourcePoison.WithCoatings(s.SourcePoison.Coatings.Select(x=>x.Id==coating.Id
                ?x.WithEnd(c.Id,s.Revision+1,s.RuleClock,SourcePoisonCoatingEndReason.AttemptsSpent):x));
        }
        internal static RuleTime? NextBoundary(Snapshot s)
        {
            if(!Enabled(s))return null;
            var times=s.SourcePoison.Coatings.Where(x=>x.Present).Select(x=>x.ExpiresAt)
                .Concat(s.SourcePoison.Applications.Select(x=>x.NormalExpiresAt))
                .Concat(s.SourcePoison.Applications.Where(x=>x.CriticalExpiresAt.HasValue).Select(x=>x.CriticalExpiresAt.Value))
                .Where(x=>x>s.RuleClock).ToArray();
            return times.Length==0?(RuleTime?)null:times.Min();
        }
        internal static void Expire(Snapshot s,Command cause)
        {
            if(!Enabled(s))return;
            var due=s.SourcePoison.Coatings.Where(x=>x.Present&&x.ExpiresAt<=s.RuleClock).ToArray();
            if(due.Length==0)return;
            if(cause==null)throw new InvalidOperationException("Poison expiry requires its actual clock command.");
            s.SourcePoison=s.SourcePoison.WithCoatings(s.SourcePoison.Coatings.Select(x=>due.Contains(x)
                ?x.WithEnd(cause.Id,s.Revision+1,x.ExpiresAt,SourcePoisonCoatingEndReason.Expired):x));
        }
    }
}
#endif
