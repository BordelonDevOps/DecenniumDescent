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
            bool guardian=CampfireGuardianProfile.IsSelected(s);
            bool DivineDown(string id)=>party.TryGetValue(id,out var life)&&life.Hp==0;
            long DivineMissing(string id)=>party.TryGetValue(id,out var life)?life.MaximumHp-life.Hp:0;
            // Start tending the armored front line at 20% missing HP. A downed
            // ally still comes first, and a group heal may cover both patients.
            bool DivineUrgent(string id)=>party.TryGetValue(id,out var life)&&(life.Hp*2<=life.MaximumHp
                ||CampfireScoutedProfile.IsSelected(s)&&!paladin&&id==CampfireSourceRosterContent.Paladin
                    &&(guardian?life.Hp*5<=life.MaximumHp*4:life.Hp*3<=life.MaximumHp*2));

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
                if(guardian) {
                    var protection=GuardianAction(s,actor,choices);
                    if(protection!=null)return protection;
                }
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
            // With no urgent patient, spend an available Smite instead of
            // waiting indefinitely behind the frontline with full health.
            if(conviction==null||conviction.Current==0||conviction.Current<=2&&rp?.Current>=3
                &&(!CampfireCoordinatedProfile.IsSelected(s)||party.Keys.Any(DivineUrgent)))return null;
            return choices.Where(c=>c.Kind==CommandKind.UseDivineSmite)
                .Select(c=>new { Command=c, Life=s.Lives.FirstOrDefault(x=>x.ActorId==c.Target) })
                .Where(x=>x.Life!=null&&!x.Life.Dead&&x.Life.Hp>0)
                .OrderBy(x=>x.Life.Hp).ThenBy(x=>x.Command.Target,StringComparer.Ordinal)
                .Select(x=>x.Command).FirstOrDefault();
        }

        private static Command GuardianAction(Snapshot s,string actor,Command[] choices)
        {
            // Protect the largest exposed group, including the shield bearer.
            // Spend neither limited use on an empty field or an unseen contact.
            if(!choices.Any(c=>c.Kind==CommandKind.UseBolsteringPresence||c.Kind==CommandKind.UseRighteousChallenge
                ||c.Kind==CommandKind.UseProtectiveStance))return null;
            var threats=s.Actors.Where(a=>CampfireSourceScenario.Enemies.Contains(a.Id)
                &&CampfireApproachProfile.IsLocal(s,a.Id)&&ObservationRules.CanSee(s,actor,a.Id)
                &&s.Lives.Any(l=>l.ActorId==a.Id&&!l.Dead&&l.Hp>0)).ToArray();
            if(threats.Length==0)return null;
            var allies=s.Actors.Where(a=>CampfireSourceScenario.Party.Contains(a.Id)
                &&s.Lives.Any(l=>l.ActorId==a.Id&&!l.Dead&&l.Hp>0)).ToArray();
            // Prefer a short defensive window when a companion in reach is
            // already engaged. Save it when the Paladin cannot react.
            var stance=choices.FirstOrDefault(c=>c.Kind==CommandKind.UseProtectiveStance);
            if(stance!=null&&CampfireProtectiveProfile.IsSelected(s)&&TestOnlySharedWorldPolicy.CanSpendInterpose(s)
                &&allies.Any(a=>a.Id!=actor&&SourceApproachSpatial.DistanceFeet(s,actor,a.Id)<=new RuleQuantity(5)
                    &&threats.Any(t=>SourceApproachSpatial.Within(s,a,t,5))))return stance;
            var presence=choices.Where(c=>c.Kind==CommandKind.UseBolsteringPresence)
                .Select(c=>new { Choice=c, Members=CampfireGuardianProfile.Recipients(c.X) })
                .OrderByDescending(x=>x.Members.Length)
                .ThenByDescending(x=>x.Members.Contains(actor))
                .ThenByDescending(x=>allies.Where(a=>x.Members.Contains(a.Id))
                    .Sum(a=>threats.Count(t=>SourceApproachSpatial.Within(s,a,t,5))))
                .ThenBy(x=>x.Choice.X).Select(x=>x.Choice).FirstOrDefault();
            bool coordinated=CampfireCoordinatedProfile.IsSelected(s);
            if(!coordinated&&presence!=null)return presence;

            // In coordinated combat, a foe in melee with an ally is an
            // immediate concern. Earlier profiles finish their sword swing first.
            if(!coordinated&&choices.Any(c=>c.Kind==CommandKind.AttackMeleeWeapon))return null;
            var challenge=choices.Where(c=>c.Kind==CommandKind.UseRighteousChallenge)
                .Join(threats,c=>c.Target,t=>t.Id,(c,t)=>new { Choice=c,
                    Exposed=allies.Count(a=>a.Id!=actor&&SourceApproachSpatial.Within(s,a,t,5)) })
                .Where(x=>x.Exposed>0)
                .OrderByDescending(x=>x.Exposed)
                .ThenByDescending(x=>s.Lives.Single(l=>l.ActorId==x.Choice.Target).Hp)
                .ThenBy(x=>x.Choice.Target,StringComparer.Ordinal).Select(x=>x.Choice).FirstOrDefault();
            return challenge??presence;
        }
    }
}
#endif
