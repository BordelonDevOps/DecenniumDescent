#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public static partial class CampfirePartyGuide
    {
        // SourceCampfireHealing and SourceCampfireInvocation are class actions
        // with fixed prices. Only the ranked defense uses a strain surcharge.
        private static int HealingReserve(Snapshot s)
        {
            const int rite=2, invocation=3;
            bool group=s.CampfireResources.Any(r=>r.ActorId==CampfireSourceRosterContent.Cleric
                &&r.ResourceId=="cleric.conviction"&&r.Current>=2);
            return rite+(group?invocation:rite);
        }

        private static int ExistingArmorBonus(Snapshot s,string id)
        {
            if(s.SourceWard.ShieldTarget==id)return 5;
            return Math.Max(s.SourceWard.WardTarget==id?1:0,
                (id==CampfireBulwarkProfile.OwnerId&&SourceGuardRules.Ready(s)?2:0)+SourceProtectiveRules.ArmorBonus(
                TestOnlyClubAttackPolicy.ActiveStance(s,id)?.Kind==CombatStance.Guarded?1:0,
                CharacterAdvancementRules.DefensivePositioningBonus(s,id),CampfireBlessingProfile.ArmorBonus(s,id),
                id==CampfireProtectiveProfile.OwnerId&&SourceProtectiveRules.Active(s),true));
        }

        // Both regular and opportunity attacks use this target's melee AC plus
        // cover. Do not expose an unseen attacker's geometry through the quote.
        public static (int Before,int After)? PendingShieldArmor(Snapshot s)
        {
            var w=s?.SourceWard;
            if(w?.ShieldPending!=true||!CampfireWardProfile.IsSelected(s)
                ||!CampfireApproachProfile.IsLocal(s,w.PendingAttacker)
                ||!CampfireSourceScenario.Party.Any(id=>CampfireApproachProfile.IsLocal(s,id)
                    &&ObservationRules.CanSee(s,id,w.PendingAttacker)))return null;
            string target=w.PendingTarget;
            int dex=ActorNumericFacts.ForActor(s,target).AbilityScore(CharacterAbility.Dexterity);
            var cover=new CoverResult(CampfireTacticalProfile.Cover(s,w.PendingAttacker,target));
            if(!cover.DefenseBonus.HasValue)return null;
            int ac=checked(TestOnlySharedWorldPolicy.EffectiveArmorClass(s,target,dex)+cover.DefenseBonus.Value);
            return (ac,checked(ac+Math.Max(0,5-ExistingArmorBonus(s,target))));
        }

        // Rank the current actor's admitted choices only. The caller has already
        // removed unseen enemies. The simulation owns all costs and outcomes.
        private static Command DivineAction(Snapshot s,string actor,Command[] choices)
        {
            bool paladin=actor==CampfireSourceRosterContent.Paladin;
            if(!paladin&&actor!=CampfireSourceRosterContent.Cleric)return null;
            var party=s.Lives.Where(x=>CampfireSourceScenario.Party.Contains(x.ActorId)&&!x.Dead)
                .ToDictionary(x=>x.ActorId,StringComparer.Ordinal);
            bool guardian=CampfireGuardianProfile.IsSelected(s);
            bool support=CampfireContinuationProfile.IsSelected(s);
            bool DivineDown(string id)=>party.TryGetValue(id,out var life)&&life.Hp==0;
            long DivineMissing(string id)=>party.TryGetValue(id,out var life)?life.MaximumHp-life.Hp:0;
            // Leave room for a full Rite and its riders. Attend to the
            // front line earlier than other patients, with revivals first.
            bool DivineUrgent(string id)=>party.TryGetValue(id,out var life)&&(life.Hp*2<=life.MaximumHp
                ||CampfireScoutedProfile.IsSelected(s)&&!paladin&&id==CampfireSourceRosterContent.Paladin
                    &&(support?life.Hp*4<=life.MaximumHp*3:guardian?life.Hp*5<=life.MaximumHp*4:life.Hp*3<=life.MaximumHp*2));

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
                if(payment!=null){
                    // Preserve the opening burst. Later, prefer to spend on
                    // critical hits, a foe inside the two-die damage ceiling,
                    // or a patient missing at least the full healing budget.
                    var hit=s.SourceSmite?.PendingHit;
                    if(support&&hit!=null&&s.Encounter.Round>1&&!hit.Attack.Critical
                        &&ObservationRules.CanSee(s,actor,hit.TargetId)
                        &&s.Lives.Any(l=>l.ActorId==hit.TargetId&&l.Hp>16)
                        &&!party.Keys.Any(id=>DivineMissing(id)>=3&&SourceSmiteHealingRules.EligibleRecipient(s,actor,id))){
                        var hold=choices.FirstOrDefault(c=>c.Kind==CommandKind.ResolveMercifulSmite&&c.MercifulSmite.RpPaid==0);
                        if(hold!=null)return hold;
                    }
                    return payment;
                }
                // Once paid, all points must be assigned even if everyone is already healthy.
                var split=choices.Where(c=>c.Kind==CommandKind.AllocateMercifulSmiteHealing)
                    .OrderByDescending(c=>c.SmiteHealing.Allocations.Count(x=>DivineDown(x.TargetId)))
                    .ThenByDescending(c=>c.SmiteHealing.Allocations.Sum(x=>Math.Min(x.Points,DivineMissing(x.TargetId))))
                    // Preserve revival and usable points first. Resolve equal
                    // allocations toward the wounded bearer on the front line.
                    .ThenByDescending(c=>CampfireBastionProfile.IsSelected(s)
                        &&party.TryGetValue(actor,out var bearer)&&bearer.Hp*2<=bearer.MaximumHp
                        ?c.SmiteHealing.Allocations.Where(x=>x.TargetId==actor)
                            .Sum(x=>Math.Min(x.Points,DivineMissing(actor))):0)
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
                // A depleted healer cannot follow up with a Rite. Under pressure,
                // spend the existing touch pool before the bearer is nearly down.
                // In Flank, keep the quarter-health emergency threshold below.
                // Above it, retain the Action to attack, Guard or shift the line.
                bool coverGap=CampfireTeamProfile.IsSelected(s)&&!CampfireFlankProfile.IsSelected(s)
                    &&(!party.TryGetValue(CampfireSourceRosterContent.Cleric,out var healer)
                        ||healer.Hp==0||s.ResonancePools.Any(r=>r.ActorId==healer.ActorId&&r.Current<2))
                    &&choices.Where(c=>c.Kind==CommandKind.AttackMeleeWeapon&&ActorLifeRules.CanAct(s,c.Target))
                        .Select(c=>c.Target).Distinct().Count()>=2;
                // Spend the separate touch pool first when it can bring an ally back up.
                return choices.Where(c=>(c.Kind==CommandKind.UseLayOnHands&&c.LayOnHands.Mode==LayOnHandsMode.Heal
                        ||c.Kind==CommandKind.CastKnownSpell&&c.SpellCast.SpellId==CampfireBlessingProfile.SpellId)
                        &&DivineUrgent(c.Target)
                        &&(!support||c.Target!=actor||coverGap||party[actor].Hp*4<=party[actor].MaximumHp
                            ||!choices.Any(x=>x.Kind==CommandKind.AttackMeleeWeapon&&s.Lives.Any(l=>l.ActorId==x.Target&&l.Hp>0))))
                    .OrderByDescending(c=>DivineDown(c.Target))
                    .ThenByDescending(c=>DivineMissing(c.Target))
                    .ThenByDescending(c=>DivineDown(c.Target)?c.Kind==CommandKind.UseLayOnHands:c.Kind==CommandKind.CastKnownSpell)
                    .ThenByDescending(c=>c.LayOnHands?.Points??0)
                    .ThenBy(c=>c.Target,StringComparer.Ordinal).FirstOrDefault();
            }

            // Maintaining spends a Bonus Action, leaving an Action for emergency healing.
            var sustain=choices.FirstOrDefault(c=>c.Kind==CommandKind.MaintainSacredChant);
            if(sustain!=null)return sustain;

            // Use Radiance for a group that includes an urgent patient. Save Conviction
            // by using a Rite for a single patient when possible.
            var invocation=choices.Where(c=>c.Kind==CommandKind.UseDivineInvocation
                    &&c.DivineInvocation.CurePreference==RadianceCurePreference.None
                    &&c.DivineInvocation.TargetIds.All(id=>DivineMissing(id)>0)
                    &&(!support||c.DivineInvocation.TargetIds.Any(DivineDown)
                        ||c.DivineInvocation.TargetIds.All(id=>DivineMissing(id)>=6))
                    &&c.DivineInvocation.TargetIds.Any(DivineUrgent))
                .OrderByDescending(c=>c.DivineInvocation.TargetIds.Count(DivineDown))
                .ThenByDescending(c=>c.DivineInvocation.TargetIds.Count)
                .ThenByDescending(c=>c.DivineInvocation.TargetIds.Sum(DivineMissing))
                .ThenBy(c=>c.Id,StringComparer.Ordinal).FirstOrDefault();
            var rite=choices.Where(c=>c.Kind==CommandKind.UseHealingRite&&DivineUrgent(c.Target)
                    &&(c.HealingRite?.CurePreference??RadianceCurePreference.None)==RadianceCurePreference.None)
                .OrderByDescending(c=>DivineDown(c.Target)).ThenByDescending(c=>DivineMissing(c.Target))
                .ThenBy(c=>c.Target,StringComparer.Ordinal).FirstOrDefault();
            // When one ally is down, a Rite has its own healing bonuses. Keep the extra
            // RP and both Conviction unless another ally also needs immediate help.
            bool medic=CampfireMedicProfile.IsSelected(s);
            if(medic&&rite!=null&&DivineDown(rite.Target)&&invocation!=null
                &&!invocation.DivineInvocation.TargetIds.Any(id=>id!=rite.Target&&DivineUrgent(id)))return rite;
            if(invocation!=null&&(rite==null||invocation.DivineInvocation.TargetIds.Count>1
                &&(!DivineDown(rite.Target)||invocation.DivineInvocation.TargetIds.Contains(rite.Target))))return invocation;
            if(s.SourceWard!=null&&invocation==null&&(rite==null||!DivineDown(rite.Target))){
                // A kit can restore consciousness without magic. Prefer a proper
                // healing rescue when one is offered, then aid, then stabilization.
                var aid=choices.Where(c=>c.Kind==CommandKind.UseTraumaResponse)
                    .OrderByDescending(c=>party[c.Target].DeathFailures)
                    .ThenBy(c=>c.Target,StringComparer.Ordinal).FirstOrDefault();
                if(aid!=null)return aid;
                var rescue=choices.FirstOrDefault(c=>c.Kind==CommandKind.CastSpareTheDying);
                if(rescue!=null)return medic?(MedicStep(s,actor,choices,rescue.Target)??rescue):rescue;
            }
            if(rite!=null)return rite;

            var conviction=s.CampfireResources.FirstOrDefault(x=>x.ActorId==actor&&x.ResourceId=="cleric.conviction");
            var rp=s.ResonancePools.FirstOrDefault(x=>x.ActorId==actor);
            var chant=choices.FirstOrDefault(c=>c.Kind==CommandKind.StartSacredChant);
            int listeners=chant!=null&&s.SourceWard!=null?party.Keys.Count(id=>SourceChantRules.Recipient(s,id)):0;
            bool canChant=chant!=null&&(s.SourceWard==null||s.SourceWard.SanctuaryTarget=="")&&conviction!=null
                &&(conviction.Current<conviction.Maximum||(medic&&listeners>=2))&&(rp.Current>=3||rp.Current==1)
                &&party.Values.Any(x=>x.Hp>0&&x.Hp<x.MaximumHp)&&!party.Keys.Any(DivineDown);
            // A pulse can help several allies now. Never replace urgent healing
            // with a defensive cast, or assume a future pulse will complete.
            if(canChant&&listeners>=2)return chant;
            if(s.SourceWard!=null&&s.SourceWard.SanctuaryTarget==""&&!s.SourceChant.Active
                &&rp.Current-TestOnlySharedWorldPolicy.WardCost(s,CommandKind.CastSanctuary)>=HealingReserve(s)
                &&party[actor].Hp<party[actor].MaximumHp
                &&CampfireSourceScenario.Enemies.Any(id=>s.Lives.Any(l=>l.ActorId==id&&l.Hp>0)
                    &&ObservationRules.CanSee(s,actor,id)&&SourceApproachSpatial.DistanceFeet(s,actor,id)<=new RuleQuantity(5))){
                var shelter=choices.FirstOrDefault(c=>c.Kind==CommandKind.CastSanctuary&&c.Target==actor);
                if(shelter!=null)return shelter;
            }
            // With a single listener retain a Rite, or a group rescue if still
            // affordable. One remaining RP can no longer fund either rescue.
            if(canChant&&(!medic||rp.Current==1
                ||listeners==1&&rp.Current>=(conviction.Current>=2?4:3)))return chant;
            if(s.SourceWard!=null&&(conviction.Current==0||s.SourceWard.SanctuaryTarget==actor)){
                // Ward can improve only an ally without a competing temporary AC bonus.
                var guard=choices.Where(c=>c.Kind==CommandKind.CastArcaneWard&&party.ContainsKey(c.Target)
                        &&party[c.Target].Hp>0&&ExistingArmorBonus(s,c.Target)==0&&CampfireSourceScenario.Enemies.Any(enemy=>
                            ObservationRules.CanSee(s,actor,enemy)&&s.Lives.Any(l=>l.ActorId==enemy&&l.Hp>0)
                            &&SourceApproachSpatial.DistanceFeet(s,c.Target,enemy)<=new RuleQuantity(10)))
                    .OrderByDescending(c=>DivineMissing(c.Target)).FirstOrDefault();
                if(guard!=null)return guard;
                if(s.SourceWard.SanctuaryTarget==actor)return null;
            }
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

        // A legal Spare is already available. Only approach if one offered
        // step puts the kit in reach. Reassess after the step and any responses.
        private static Command MedicStep(Snapshot s,string actor,Command[] choices,string patient)
        {
            if(!CampfireMedicProfile.IsSelected(s)||CampfireMedicProfile.Remaining(s)==0
                ||!TestOnlySharedWorldPolicy.TraumaKitAccessible(s,actor)
                ||s.TacticalMoves.Any(m=>m.ActorId==actor&&m.TurnOrdinal==s.Encounter.TurnOrdinal))return null;
            var self=s.Actors.Single(a=>a.Id==actor);
            var ally=s.Actors.Single(a=>a.Id==patient);
            if(SourceApproachSpatial.Within(s,self,ally,5)||!SourceApproachSpatial.Within(s,self,ally,10))return null;
            var visible=s.Actors.Where(a=>CampfireSourceScenario.Enemies.Contains(a.Id)
                &&CampfireApproachProfile.IsLocal(s,a.Id)&&ObservationRules.CanSee(s,actor,a.Id)
                &&ActorLifeRules.CanAct(s,a.Id)).ToArray();
            var engaged=visible.Where(e=>SourceApproachSpatial.Within(s,self,e,5)).ToArray();
            bool Reach(Command c,ActorState a)=>SourceApproachSpatial.WithinCell(s,a,c.X,c.Y,5);
            // No withdrawal from an enemy in reach. Never cross fire or
            // enter a new melee while seriously wounded or already engaged.
            bool exposed=engaged.Length>0||s.Lives.Any(l=>l.ActorId==actor&&l.Hp*2<=l.MaximumHp);
            return choices.Where(c=>c.Kind==CommandKind.TacticalStep&&!CampfireHazardProfile.IsCell(s,c.X,c.Y)
                    &&Reach(c,ally)&&ObservationGeometry.LineOfEffectClearFromCell(s,c.X,c.Y,patient)
                    &&engaged.All(e=>Reach(c,e)))
                .Select(c=>new {Step=c,Threats=visible.Count(e=>Reach(c,e))})
                .Where(x=>x.Threats<=engaged.Length+(exposed?0:1))
                .OrderBy(x=>x.Threats).ThenBy(x=>x.Step.X).ThenBy(x=>x.Step.Y)
                .Select(x=>x.Step).FirstOrDefault();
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
            if(challenge!=null||presence!=null)return challenge??presence;
            // Keep the group buffs and adjacent protection above. The bearer can
            // still use the armor bonus when isolated under multiple attacks.
            if(stance!=null&&CampfireTeamProfile.IsSelected(s)&&s.SourceWard?.ShieldTarget!=actor)
            {
                var bearer=allies.FirstOrDefault(a=>a.Id==actor);
                var life=s.Lives.Single(l=>l.ActorId==actor);
                if(bearer!=null&&life.Hp*2<=life.MaximumHp
                    &&(!CampfireFlankProfile.IsSelected(s)||ReserveStanceForBearer(s))
                    &&threats.Count(t=>SourceApproachSpatial.Within(s,bearer,t,5))>=2)
                    return stance;
            }
            return null;
        }
    }
}
#endif
