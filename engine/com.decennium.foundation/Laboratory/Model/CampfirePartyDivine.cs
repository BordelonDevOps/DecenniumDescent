#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public static partial class CampfirePartyGuide
    {
        // Rank the current actor's admitted choices only. The caller has already
        // removed unseen enemies. The simulation owns all costs and outcomes.
        private static Command DivineAction(Snapshot s,string actor,Command[] choices)
        {
            bool paladin=actor==CampfireSourceRosterContent.Paladin;
            if(!paladin&&actor!=CampfireSourceRosterContent.Cleric)return null;
            var party=s.Lives.Where(x=>CampfireSourceScenario.Party.Contains(x.ActorId)&&!x.Dead)
                .ToDictionary(x=>x.ActorId,StringComparer.Ordinal);
            bool DivineDown(string id)=>party.TryGetValue(id,out var life)&&life.Hp==0;
            long DivineMissing(string id)=>party.TryGetValue(id,out var life)?life.MaximumHp-life.Hp:0;
            bool DivineUrgent(string id)=>party.TryGetValue(id,out var life)&&(life.Hp*2<=life.MaximumHp
                ||CampfireScoutedProfile.IsSelected(s)&&!paladin&&id==CampfireSourceRosterContent.Paladin&&life.Hp*3<=life.MaximumHp*2);

            if(paladin) {
                // These Target fields name pending decisions. The people are in the payloads.
                var mercy=choices.Where(c=>c.Kind==CommandKind.SelectMercyBeneficiaries)
                    .OrderByDescending(c=>c.MercySelection.BeneficiaryIds.Count(DivineDown))
                    .ThenByDescending(c=>c.MercySelection.BeneficiaryIds.Count)
                    .ThenByDescending(c=>c.MercySelection.BeneficiaryIds.Sum(DivineMissing))
                    .ThenBy(c=>c.Id,StringComparer.Ordinal).FirstOrDefault();
                if(mercy!=null)return mercy;
                var payment=choices.Where(c=>c.Kind==CommandKind.ResolveMercifulSmite)
                    .OrderByDescending(c=>c.MercifulSmite.RpPaid).FirstOrDefault();
                if(payment!=null)return payment;
                // Once paid, all points must be assigned even if everyone is already healthy.
                var split=choices.Where(c=>c.Kind==CommandKind.AllocateMercifulSmiteHealing)
                    .OrderByDescending(c=>c.SmiteHealing.Allocations.Count(x=>DivineDown(x.TargetId)))
                    .ThenByDescending(c=>c.SmiteHealing.Allocations.Sum(x=>Math.Min(x.Points,DivineMissing(x.TargetId))))
                    .ThenBy(c=>c.SmiteHealing.Allocations.Count(x=>DivineMissing(x.TargetId)==0))
                    .ThenBy(c=>c.Id,StringComparer.Ordinal).FirstOrDefault();
                if(split!=null)return split;
            }

            if(choices.Any(c=>c.Kind==CommandKind.SelectCombatStance||c.Kind==CommandKind.EndFixedEncounter
                ||c.Kind==CommandKind.StandFromProne))return null;
            if(paladin) {
                // Spend the separate touch pool first when it can bring an ally back up.
                return choices.Where(c=>(c.Kind==CommandKind.UseLayOnHands&&c.LayOnHands.Mode==LayOnHandsMode.Heal
                        ||c.Kind==CommandKind.CastKnownSpell&&c.SpellCast.SpellId==CampfireBlessingProfile.SpellId)
                        &&DivineUrgent(c.Target))
                    .OrderByDescending(c=>DivineDown(c.Target))
                    .ThenByDescending(c=>DivineMissing(c.Target))
                    .ThenByDescending(c=>DivineDown(c.Target)?c.Kind==CommandKind.UseLayOnHands:c.Kind==CommandKind.CastKnownSpell)
                    .ThenByDescending(c=>c.LayOnHands?.Points??0)
                    .ThenBy(c=>c.Target,StringComparer.Ordinal).FirstOrDefault();
            }

            // Use Radiance for a group that includes an urgent patient. Save Conviction
            // by using a Rite for a single patient when possible.
            var invocation=choices.Where(c=>c.Kind==CommandKind.UseDivineInvocation
                    &&c.DivineInvocation.CurePreference==RadianceCurePreference.None
                    &&c.DivineInvocation.TargetIds.All(id=>DivineMissing(id)>0)
                    &&c.DivineInvocation.TargetIds.Any(DivineUrgent))
                .OrderByDescending(c=>c.DivineInvocation.TargetIds.Count(DivineDown))
                .ThenByDescending(c=>c.DivineInvocation.TargetIds.Count)
                .ThenByDescending(c=>c.DivineInvocation.TargetIds.Sum(DivineMissing))
                .ThenBy(c=>c.Id,StringComparer.Ordinal).FirstOrDefault();
            var rite=choices.Where(c=>c.Kind==CommandKind.UseHealingRite&&DivineUrgent(c.Target)
                    &&(c.HealingRite?.CurePreference??RadianceCurePreference.None)==RadianceCurePreference.None)
                .OrderByDescending(c=>DivineDown(c.Target)).ThenByDescending(c=>DivineMissing(c.Target))
                .ThenBy(c=>c.Target,StringComparer.Ordinal).FirstOrDefault();
            if(invocation!=null&&(rite==null||invocation.DivineInvocation.TargetIds.Count>1
                &&(!DivineDown(rite.Target)||invocation.DivineInvocation.TargetIds.Contains(rite.Target))))return invocation;
            if(rite!=null)return rite;

            var conviction=s.CampfireResources.FirstOrDefault(x=>x.ActorId==actor&&x.ResourceId=="cleric.conviction");
            var rp=s.ResonancePools.FirstOrDefault(x=>x.ActorId==actor);
            if(conviction==null||conviction.Current==0||conviction.Current<=2&&rp?.Current>=3)return null;
            return choices.Where(c=>c.Kind==CommandKind.UseDivineSmite)
                .Select(c=>new { Command=c, Life=s.Lives.FirstOrDefault(x=>x.ActorId==c.Target) })
                .Where(x=>x.Life!=null&&!x.Life.Dead&&x.Life.Hp>0)
                .OrderBy(x=>x.Life.Hp).ThenBy(x=>x.Command.Target,StringComparer.Ordinal)
                .Select(x=>x.Command).FirstOrDefault();
        }
    }
}
#endif
