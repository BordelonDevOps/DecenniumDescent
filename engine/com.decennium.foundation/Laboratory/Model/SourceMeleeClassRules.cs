#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Selected source-build effects for the versioned Campfire melee profile. Reads do
    /// not acquire grants, repair condition journals or manufacture prior feature use.</summary>
    public static class SourceMeleeClassRules
    {
        internal const string SneakFeatureId="thief.engine.sneak-attack";
        internal const string SneakUpgradeFeatureId="thief.base.sneak-attack";
        internal const string OathEntitlementFeatureId="paladin.engine.oath-melee-entitlement";

        internal static bool Owns(Snapshot s,string actor,string feature)
            =>CampfireMeleeProfile.IsSelected(s)&&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor
                &&x.FeatureId==feature&&CampfireGenesisProfile.ValidGrant(s,x));

        internal static void Initialize(Snapshot s)
        {
            if(!CampfireMeleeProfile.IsSelected(s)||s.Revision!=0||s.ShieldStationarity.Length!=0)
                throw new ArgumentException("Source melee initialization requires its fresh creation profile.");
            s.ShieldStationarity=s.CharacterFeatureGrants.Where(x=>x.FeatureId==CharacterFeatureIds.ShieldTrained
                &&CampfireGenesisProfile.ValidGrant(s,x)).Select(x=>x.ActorId).Distinct(StringComparer.Ordinal)
                .Select(actor=> {
                    int start=checked((int)s.WorldIntervals.Single(x=>x.ActorId==actor).LastStart);
                    return new ShieldStationarityRecord(actor,start,false,sourceBootstrap:start<0);
                }).ToArray();
        }

        /// <summary>The caller supplies an actual finesse/ranged weapon hit. Opportunity status
        /// alone does not decide eligibility: the hit must occur on this actor's regular turn.</summary>
        internal static bool QualifiesSneakAttack(Snapshot s,string actor,string target,bool rawAdvantage,bool rawDisadvantage,bool opportunity)
        {
            if(!Owns(s,actor,SneakFeatureId)||rawDisadvantage||!s.InventoryCombat||s.Encounter==null
                ||s.Encounter.CurrentActor!=actor)return false;
            long currentStart=s.WorldSchedule.LatestStart(actor,s.WorldSchedule.SlotAt(s.RuleClock));
            if(currentStart<0||s.Encounter.TurnOrdinal!=currentStart)return false;
            if(s.MeleeAttacks.Any(x=>x.AttackerId==actor&&x.Attack.Hit&&x.Damage.Provenance!=null
                &&x.Damage.Provenance.Groups.Any(g=>g.SourceId==SneakFeatureId)
                &&s.WorldSchedule.LatestStart(actor,s.WorldSchedule.SlotAt(x.At))==currentStart))return false;
            if(rawAdvantage)return true;
            var targetBody=s.Actors.Single(x=>x.Id==target);
            if(s.Actors.Any(ally=>ally.Id!=actor&&ally.Id!=target&&SoldierTacticalFeatures.IsAlly(s,actor,ally.Id)
                &&PlanarCombatGeometry.DistanceFeet(new CombatCell(ally.X,ally.Y),new CombatCell(targetBody.X,targetBody.Y))<=5
                &&SourceMeleeWeaponRules.CanThreaten(s,ally.Id,target)))return true;
            var ledger=TestOnlyClubAttackPolicy.ConditionsFor(s,target);
            var poisoned=ledger.View().Sources(ConditionKind.Poisoned);
            if(ledger.Applications.Any(x=>x.Application.Owner==actor&&x.Application.Target==target
                &&x.Application.Kind==ConditionKind.Poisoned&&poisoned.Contains(x.Id,StringComparer.Ordinal)))return true;
            if(SourcePoisonRules.IsCrippledBy(s,actor,target))return true;
            // Only a genuine, currently operative owner-attributed Bleed may qualify.
            return !s.PeriodicImmunities.Any(x=>x.TargetId==target&&x.FamilyId=="family.bleeding"&&x.Present)
                &&s.PeriodicRiders.Any(x=>x.TargetId==target&&x.OwnerId==actor&&x.FamilyId=="family.bleeding"
                    &&x.Present&&!x.Suppressed);
        }

        internal static int IgnoreFlatReduction(Snapshot s,string actor,bool sneak)
            =>sneak&&Owns(s,actor,SneakUpgradeFeatureId)?1:0;

        internal static bool CanEarnOathEntitlement(Snapshot s,string actor)
            =>CampfireMeleeProfile.IsSelected(s)&&CampfireGenesisProfile.Character(s,actor)?.Levels.Any(x=>x.ClassName=="Paladin")==true;

        /// <summary>Retained direct melee hits include lawful opportunity hits. The next actual
        /// actor turn supplies the exclusive end boundary; no spell use or RP discount is granted.</summary>
        public static RuleTime? OathEntitlementExpiresAt(Snapshot s,string actor)
        {
            if(CampfireBlessingProfile.IsSelected(s))return CampfireBlessingProfile.CurrentOathEntitlement(s,actor)?.ExpiresAt;
            if(!CanEarnOathEntitlement(s,actor))return null;
            RuleTime? latest=null;
            foreach(var attack in s.MeleeAttacks.Where(x=>x.AttackerId==actor&&x.Attack.Hit&&x.Damage.Provenance!=null
                &&x.Damage.Provenance.AppliedFeatureIds.Contains(OathEntitlementFeatureId,StringComparer.Ordinal))) {
                long slot=s.WorldSchedule.SlotAt(attack.At),prior=s.WorldSchedule.LatestStart(actor,slot);
                long next=prior<0?s.WorldSchedule.Order.ToList().IndexOf(actor):checked(prior+s.WorldSchedule.Order.Count);
                var end=s.WorldSchedule.Start(checked(next+1));
                if(!latest.HasValue||end>latest.Value)latest=end;
            }
            return latest;
        }
        public static bool OathEntitlementAvailable(Snapshot s,string actor)
        {
            var end=OathEntitlementExpiresAt(s,actor);return end.HasValue&&s.RuleClock<end.Value;
        }

        internal static SourceAuraOfFaithQualification QualifyAura(Snapshot s,string target)
        {
            if(!CampfireMeleeProfile.IsSelected(s))return null;
            var grant=s.CharacterFeatureGrants.SingleOrDefault(x=>x.FeatureId==BishopProfile.Aura&&CampfireGenesisProfile.ValidGrant(s,x));
            if(grant==null)throw new ArgumentException("Source melee lost its declared Aura owner.");
            string owner=grant.ActorId;
            var ownerLife=s.Lives.Single(x=>x.ActorId==owner);var targetLife=s.Lives.Single(x=>x.ActorId==target);
            var ownerConditions=TestOnlyClubAttackPolicy.ConditionsFor(s,owner).View();
            var targetConditions=TestOnlyClubAttackPolicy.ConditionsFor(s,target).View();
            bool conscious=!ownerLife.Dead&&ownerLife.Hp>0&&!ownerConditions.Unaware
                &&(!CampfirePoisonProfile.IsSelected(s)||CampfirePoisonProfile.IsLocal(s,owner));
            bool recipientConscious=!targetLife.Dead&&targetLife.Hp>0&&!targetConditions.Unaware
                &&(!CampfirePoisonProfile.IsSelected(s)||CampfirePoisonProfile.IsLocal(s,target));
            bool perceived=recipientConscious&&!targetConditions.BlocksSight&&(target==owner||TestOnlyClubAttackPolicy.CanSee(s,target,owner));
            var a=ObservationGeometry.Position(s,owner);var b=ObservationGeometry.Position(s,target);
            return new SourceAuraOfFaithQualification(owner,target,"cleric",0,conscious,
                SoldierTacticalFeatures.IsAlly(s,owner,target),recipientConscious,perceived,a.X,a.Y,b.X,b.Y);
        }
        internal static int AuraModifier(SourceAuraOfFaithQualification qualification,int basis,int otherTemporary=0)
        {
            if(otherTemporary<0)throw new ArgumentOutOfRangeException(nameof(otherTemporary));
            return checked(basis+Math.Max(otherTemporary,qualification?.Bonus??0));
        }
        internal static bool HasDamageEvidenceCapacity(Snapshot s)
            =>CampfireMeleeProfile.IsSelected(s)&&s.SourceAuraSaves.Length<CampfireMeleeProfile.MaxAuraSaves;

        /// <summary>Wound qualification is event-time evidence, including a zero bonus. Pending
        /// knockout reconstructs the retained draw and never qualifies against the later world.</summary>
        internal static RolledDamage Damage(Snapshot s,ActorLifeRecord before,string cause,long resolvedDamage,RuleTime at,uint randomState,
            int constitutionSaveModifier=0,bool critical=false,bool maiming=false,bool melee=false,
            KnockoutInstruction knockout=KnockoutInstruction.OrdinaryOutcome,bool reconstructPending=false)
        {
            if(!CampfireMeleeProfile.IsSelected(s))throw new ArgumentException("Source melee damage requires its selected profile.");
            var life=ActorLifeRules.ReadForResolution(s,before);
            var prior=reconstructPending?s.SourceAuraSaves.SingleOrDefault(x=>x.Consumer==AuraSaveConsumer.Wound
                &&x.Qualification.TargetId==before.ActorId&&x.At==at&&x.RandomBefore==randomState&&x.CauseId==cause):null;
            var qualified=reconstructPending?prior?.Qualification:QualifyAura(s,before.ActorId);
            int poisonPenalty=SourcePoisonRules.SavePenalty(s,before.ActorId,cause,reconstructPending);
            int basis=checked(constitutionSaveModifier-life.Wounds.Count+poisonPenalty);
            if(prior!=null&&prior.BaseModifier!=basis)throw new ArgumentException("Pending Wound base modifier changed.");
            var result=PlaytestDamageDice.Resolve(life,resolvedDamage,at,randomState,
                AuraModifier(qualified,checked(constitutionSaveModifier+poisonPenalty),prior?.OtherTemporaryBonus??0),critical,maiming,melee,knockout);
            if(result.WoundRoll!=null) {
                long post=resolvedDamage-Math.Min(life.TemporaryHp,resolvedDamage),dc=Math.Max(10,post/2);
                var roll=result.WoundRoll;
                if(!reconstructPending)SourcePoisonRules.ConsumeSavePenalty(s,before.ActorId,cause);
                bool success=(long)roll.Natural+AuraModifier(qualified,basis,prior?.OtherTemporaryBonus??0)>=dc;
                if(reconstructPending) {
                    if(prior==null||prior.Natural!=roll.Natural||prior.Success!=success||prior.Dc!=dc
                        ||prior.RandomAfter!=roll.NextRandomState||prior.WordsConsumed!=roll.WordsConsumed)
                        throw new ArgumentException("Pending Wound lost its original source Aura contribution.");
                } else {
                    if(!HasDamageEvidenceCapacity(s))throw new InvalidOperationException("Source Aura save history is full.");
                    string id="source.aura.save."+(s.Revision+1).ToString(CultureInfo.InvariantCulture)+"."+s.SourceAuraSaves.Length.ToString(CultureInfo.InvariantCulture);
                    s.SourceAuraSaves=s.SourceAuraSaves.Append(new SourceAuraOfFaithSaveRecord(id,cause,s.Revision+1,at,
                        AuraSaveConsumer.Wound,qualified,basis,0,dc,roll.Natural,false,success,randomState,roll.NextRandomState,roll.WordsConsumed)).ToArray();
                }
            } else if(prior!=null)throw new ArgumentException("Pending Wound no longer requires its retained source save.");
            return result;
        }
    }
}
#endif
