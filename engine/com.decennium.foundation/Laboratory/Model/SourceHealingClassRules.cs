#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>The source-built Cleric's riders share the original paid Rite transaction.
    /// Each recovery is independently adjusted and capped; none creates another Rite.</summary>
    internal static class SourceHealingClassRules
    {
        private const string Site="engine/com.decennium.foundation/Laboratory/Model/SourceHealingClassRules.cs";

        internal static string ClericSourceRevision(Snapshot s)
            =>s.CampfireGenesis.Sources.Single(x=>x.Id=="cleric").Revision;

        private static bool OwnsRadiance(Snapshot s,string actor)
            =>CampfireHealingProfile.IsSelected(s)
                &&SourceMeleeClassRules.Owns(s,actor,ClericSettlementProfile.Radiance)
                &&SourceMeleeClassRules.Owns(s,actor,ClericSettlementProfile.Attunement);

        private static bool ActualOwnTurn(Snapshot s,string actor)
            =>s.InventoryCombat&&s.Encounter!=null&&s.WorldSchedule!=null
                &&s.Encounter.CurrentActor==actor&&s.InventoryTurnActor==actor
                &&s.WorldSchedule.ProcessedSlot==s.WorldSchedule.SlotAt(s.RuleClock)
                &&s.WorldSchedule.LatestStart(actor,s.WorldSchedule.ProcessedSlot)==s.Encounter.TurnOrdinal
                &&s.WorldIntervals.Single(x=>x.ActorId==actor).LastStart==s.Encounter.TurnOrdinal;

        private static bool RadianceUsed(Snapshot s,string actor)
            =>s.SourceRadianceUses.Any(x=>x.ActorId==actor&&x.CalendarId==s.WorldSchedule.Id
                &&x.TurnOrdinal==s.Encounter.TurnOrdinal);

        internal static NativeCommandConstraintV1 RadianceConstraintV1(Snapshot s,Command c)
        {
            var preference=c.HealingRite?.CurePreference??RadianceCurePreference.None;
            if(!Enum.IsDefined(typeof(RadianceCurePreference),preference))
                return new NativeCommandConstraintV1("InvalidHealingRiteRequest",Site,34);
            if(!OwnsRadiance(s,c.Actor))return preference==RadianceCurePreference.None?null:
                new NativeCommandConstraintV1("RadianceNotOwned",Site,36);
            if(!ActualOwnTurn(s,c.Actor))return new NativeCommandConstraintV1("WrongRegularTurn",Site,37);
            bool used=RadianceUsed(s,c.Actor);
            if(used&&preference!=RadianceCurePreference.None)
                return new NativeCommandConstraintV1("RadianceAlreadyUsedThisTurn",Site,40);
            if(!used&&s.SourceRadianceUses.Length>=CampfireHealingProfile.MaxHealing)
                return new NativeCommandConstraintV1("RadianceHistoryFull",Site,42);
            if(s.SourceAuraHealing.Length>=CampfireHealingProfile.MaxHealing)
                return new NativeCommandConstraintV1("AuraHealingHistoryFull",Site,44);
            var mercy=SourceMercyRules.QualifyCurrent(s,c.Target);
            if(mercy?.Eligible==true&&!SourceMercyRules.HealingUsed(s,mercy)
                &&s.MercyHealing.Length>=CampfireHealingProfile.MaxMercyUses)
                return new NativeCommandConstraintV1("MercyHealingHistoryFull",Site,48);
            if(preference!=RadianceCurePreference.None) {
                if(!Validation.ValidId(c.Id+".radiance.cure")||!Validation.ValidId(c.Id+".radiance.sync"))
                    return new NativeCommandConstraintV1("RadianceIdentityCapacityReached",Site,51);
                var journal=s.Conditions.Single(x=>x.Target==c.Target);
                if(journal.Now.Time>s.RuleClock)return new NativeCommandConstraintV1("ConditionCalendarMismatch",Site,53);
                int worstCase=journal.Now.Equals(RadianceRules.TargetStamp(s,c.Target))?1:2;
                if(journal.Operations.Count+worstCase>CampfireContinuationProfile.Limit(s,ConditionJournal.MaxOperations))
                    return new NativeCommandConstraintV1("ConditionHistoryCapacityReached",Site,56);
            }
            return SourcePoisonRules.AssessHealingCapacity(s,new[]{c.Target});
        }

        internal static void ValidateRadianceCureTrigger(Snapshot s,Command c,HealingRiteRecord rite)
        {
            if(c.Kind!=CommandKind.UseHealingRite||c.HealingRite==null
                ||c.HealingRite.CurePreference==RadianceCurePreference.None
                ||!OwnsRadiance(s,c.Actor)||!ActualOwnTurn(s,c.Actor)||RadianceUsed(s,c.Actor)
                ||rite==null||!s.HealingRites.Contains(rite)||rite.CommandId!=c.Id||rite.Revision!=s.Revision+1
                ||c.ExpectedRevision!=s.Revision||rite.ActorId!=c.Actor||rite.TargetId!=c.Target
                ||rite.SourceId!=ClericRpProfile.HealingRite||rite.SourceRevision!=ClericSourceRevision(s)
                ||rite.At!=s.RuleClock||rite.ActualGain<=0||rite.RpPaid!=2
                ||rite.Modifier!=Math.Max(1,CharacterRuleFacts.ForActor(s,c.Actor).AbilityModifier(CharacterAbility.Wisdom))
                ||s.RandomState!=rite.RandomAfter||s.ResonancePools.Single(x=>x.ActorId==c.Actor).Current!=rite.RpAfter
                ||!s.WorldIntervals.Single(x=>x.ActorId==c.Actor).ActionSpent
                ||s.Lives.Single(x=>x.ActorId==c.Target).Dead
                ||s.Lives.Single(x=>x.ActorId==c.Target).Hp!=ConsecrationProfile.AfterGround(s,rite))
                throw new ArgumentException("Source Radiance requires its actual staged paid healing trigger.");
            var draw=DiceStream.Draw(rite.RandomBefore,8);
            if(draw.Value+1!=rite.Die||draw.NextState!=rite.RandomAfter||draw.WordsConsumed!=rite.WordsConsumed)
                throw new ArgumentException("Source Radiance Rite draw differs from its paid trigger.");
        }

        internal static void HealAfterRite(Snapshot s,Command c,HealingRiteRecord rite)
        {
            if(!CampfireHealingProfile.IsSelected(s)||rite==null||!s.HealingRites.Contains(rite)
                ||rite.CommandId!=c.Id||rite.Revision!=s.Revision+1||rite.ActorId!=c.Actor||rite.TargetId!=c.Target)
                throw new ArgumentException("Source healing riders require the staged original Rite.");
            if(rite.ActualGain<=0)return;
            SettleRadiance(s,c,rite);
            AuraOfFaithRules.HealAfterRite(s,c,rite);
            SourceMercyRules.HealAfterRite(s,c,rite);
        }

        private static void SettleRadiance(Snapshot s,Command c,HealingRiteRecord rite)
        {
            if(!OwnsRadiance(s,c.Actor)||RadianceUsed(s,c.Actor))return;
            if(!ActualOwnTurn(s,c.Actor)||s.SourceRadianceUses.Length>=CampfireHealingProfile.MaxHealing)
                throw new InvalidOperationException("Source Radiance turn or history unavailable.");
            var preference=c.HealingRite?.CurePreference??RadianceCurePreference.None;
            var at=RadianceRules.TargetStamp(s,c.Target);
            // Qualify the cure against the original paid trigger before its separate recovery.
            var invocation=preference==RadianceCurePreference.None?null:ConditionCureInvocation.ForRadiance(s,c,rite);
            var before=s.Lives.Single(x=>x.ActorId==c.Target);
            long potential=TestOnlyClubAttackPolicy.ConditionsFor(s,c.Target).View().HealingPotential(1);
            var healed=PlaytestLife.Heal(ActorLifeRules.ReadForResolution(s,before),potential);
            TestOnlyClubAttackPolicy.ApplyLife(s,before,healed);
            string[] ended=Array.Empty<string>();string operation="";
            if(invocation!=null) {
                var journal=s.Conditions.Single(x=>x.Target==c.Target);
                var projected=ConditionResolutionScope.Project(journal,true,new EffectClockMarker(s.RuleClock));
                var kind=preference==RadianceCurePreference.Frightened?ConditionKind.Frightened:ConditionKind.Poisoned;
                if(projected.Applications.Any(x=>x.Present(projected.Now)&&x.Application.Kind==kind&&x.Application.GenericCureAllowed)) {
                    if(!journal.Now.Equals(at))TestOnlyClubAttackPolicy.AppendCondition(s,c.Target,
                        ConditionOperation.Advance(c.Id+".radiance.sync",at));
                    var history=ConditionResolutionScope.Read(s.Conditions.Single(x=>x.Target==c.Target));
                    var result=SourceQualifiedConditionCure.Settle(history,invocation,c.Target,kind);
                    TestOnlyClubAttackPolicy.CommitCondition(s,result.Transition);
                    ended=result.EndedApplications.ToArray();operation=invocation.Id+".cure";
                }
            }
            s.SourceRadianceUses=s.SourceRadianceUses.Append(new SourceRadianceUseRecord(c.Id,s.Revision+1,c.Actor,c.Target,
                "cleric",ClericSourceRevision(s),s.WorldSchedule.Id,s.Encounter.TurnOrdinal,at,rite.HpAfter,before.Hp,
                potential,healed.Hp,preference,operation,ended)).ToArray();
        }

        internal static void HealAuraAfterRite(Snapshot s,Command c,HealingRiteRecord rite)
        {
            if(rite.ActualGain<=0)return;
            if(s.SourceAuraHealing.Length>=CampfireHealingProfile.MaxHealing
                ||s.SourceAuraHealing.Any(x=>x.RiteCommandId==rite.CommandId))
                throw new InvalidOperationException("Source Aura healing history unavailable.");
            var qualification=SourceMeleeClassRules.QualifyAura(s,rite.TargetId);
            var before=s.Lives.Single(x=>x.ActorId==rite.TargetId);
            long potential=TestOnlyClubAttackPolicy.ConditionsFor(s,rite.TargetId).View().HealingPotential(qualification.Bonus);
            var healed=PlaytestLife.Heal(ActorLifeRules.ReadForResolution(s,before),potential);
            TestOnlyClubAttackPolicy.ApplyLife(s,before,healed);
            s.SourceAuraHealing=s.SourceAuraHealing.Append(new SourceAuraHealingRecord(c.Id,s.Revision+1,s.RuleClock,
                qualification,rite.ActualGain,before.Hp,potential,healed.Hp)).ToArray();
        }
    }
}
#endif
