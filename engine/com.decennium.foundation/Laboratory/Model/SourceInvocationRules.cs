#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Invocation's own cure and Mercy follow every recipient's base recovery.
    /// This producer is not a Rite and never invokes Ground, Radiance or Faith healing.</summary>
    internal static class SourceInvocationRules
    {
        private static bool ActualOwnTurn(Snapshot s,string actor,int ordinal)
            =>s.InventoryCombat&&s.Encounter!=null&&s.WorldSchedule!=null
                &&s.Encounter.CurrentActor==actor&&s.InventoryTurnActor==actor&&s.Encounter.TurnOrdinal==ordinal
                &&s.WorldSchedule.ProcessedSlot==s.WorldSchedule.SlotAt(s.RuleClock)
                &&s.WorldSchedule.LatestStart(actor,s.WorldSchedule.ProcessedSlot)==ordinal
                &&s.WorldIntervals.Single(x=>x.ActorId==actor).LastStart==ordinal;

        private static void ValidateStagedProducer(Snapshot s,Command c,SourceDivineInvocationUse use)
        {
            if(!CampfireInvocationProfile.IsSelected(s)||c.Kind!=CommandKind.UseDivineInvocation||c.DivineInvocation==null
                ||use==null||s.SourceInvocation==null||!s.SourceInvocation.Uses.Contains(use)
                ||use.CommandId!=c.Id||use.Revision!=s.Revision+1||c.ExpectedRevision!=s.Revision
                ||use.ActorId!=c.Actor||s.SourceInvocation.OwnerId!=c.Actor||!CampfireInvocationProfile.Owns(s,c.Actor)
                ||use.SourceId!=BishopProfile.Invocation||use.SourceBindingId!="cleric"
                ||use.SourceRevision!=SourceHealingClassRules.ClericSourceRevision(s)
                ||use.CalendarId!=s.WorldSchedule?.Id||!ActualOwnTurn(s,c.Actor,use.TurnOrdinal)||use.At!=s.RuleClock
                ||!use.Choice.TargetIds.SequenceEqual(c.DivineInvocation.TargetIds)
                ||use.Choice.CureTargetId!=c.DivineInvocation.CureTargetId||use.Choice.CurePreference!=c.DivineInvocation.CurePreference
                ||use.RpPaid!=3||use.ConvictionPaid!=2||use.ActionPaid!=1
                ||s.ResonancePools.Single(x=>x.ActorId==c.Actor).Current!=use.RpAfter
                ||s.CampfireResources.Single(x=>x.ActorId==c.Actor&&x.ResourceId=="cleric.conviction").Current!=use.ConvictionAfter
                ||s.SourceInvocation.Dissonance!=use.DissonanceAfter
                ||!s.WorldIntervals.Single(x=>x.ActorId==c.Actor).ActionSpent||s.RandomState!=use.RandomAfter
                ||use.Modifier!=Math.Max(1,CharacterRuleFacts.ForActor(s,c.Actor).AbilityModifier(CharacterAbility.Wisdom))
                ||!use.Recipients.Select(x=>x.TargetId).SequenceEqual(c.DivineInvocation.TargetIds)
                ||use.CureOperationId!=""||use.EndedApplicationIds.Count!=0
                ||s.MercyHealing.Any(x=>x.ProducerKind==SourceHealingProducerKind.DivineInvocation&&x.ProducerCommandId==use.CommandId))
                throw new ArgumentException("Source Invocation effects require their actual staged paid producer before Mercy.");
            foreach(var recipient in use.Recipients) {
                var life=s.Lives.Single(x=>x.ActorId==recipient.TargetId);
                if(life.Dead||life.Hp!=recipient.HpAfter
                    ||recipient.Potential!=TestOnlyClubAttackPolicy.ConditionsFor(s,recipient.TargetId).View().HealingPotential(use.RequestedHealing))
                    throw new ArgumentException("Source Invocation lost a recipient's original base recovery checkpoint.");
            }
            var recharge=s.AbilityRecharges.SingleOrDefault(x=>x.ActorId==c.Actor&&x.AbilityId==BishopProfile.Invocation);
            if(recharge==null||recharge.Remaining!=3||recharge.EpochId!=use.CalendarId||recharge.LastLocalStart!=use.TurnOrdinal
                ||recharge.LastStartAt!=s.WorldSchedule.Start(use.TurnOrdinal))
                throw new ArgumentException("Source Invocation lost its paid owner-start recharge.");
            var draw=DiceStream.Draw(use.RandomBefore,8);
            if(draw.Value+1!=use.Die||draw.NextState!=use.RandomAfter||draw.WordsConsumed!=use.WordsConsumed)
                throw new ArgumentException("Source Invocation shared draw differs from its paid producer.");
        }

        internal static void ValidateCureTrigger(Snapshot s,Command c,SourceDivineInvocationUse use)
        {
            ValidateStagedProducer(s,c,use);
            if(c.DivineInvocation.CurePreference==RadianceCurePreference.None
                ||!use.CureAt.Equals(RadianceRules.TargetStamp(s,c.DivineInvocation.CureTargetId)))
                throw new ArgumentException("Source Invocation cure requires its actual named recipient and checkpoint.");
            // Invocation's source cure is independent of whether any recipient gained HP.
        }

        internal static void SettleAfterBaseHealing(Snapshot s,Command c,SourceDivineInvocationUse use)
        {
            ValidateStagedProducer(s,c,use);
            if(c.DivineInvocation.CurePreference!=RadianceCurePreference.None) {
                string target=c.DivineInvocation.CureTargetId;
                var invocation=ConditionCureInvocation.ForDivineInvocation(s,c,use);
                var journal=s.Conditions.Single(x=>x.Target==target);
                var projected=ConditionResolutionScope.Project(journal,true,new EffectClockMarker(s.RuleClock));
                var kind=c.DivineInvocation.CurePreference==RadianceCurePreference.Frightened?ConditionKind.Frightened:ConditionKind.Poisoned;
                if(projected.Applications.Any(x=>x.Present(projected.Now)&&x.Application.Kind==kind&&x.Application.GenericCureAllowed)) {
                    if(!journal.Now.Equals(use.CureAt))TestOnlyClubAttackPolicy.AppendCondition(s,target,
                        ConditionOperation.Advance(c.Id+".invocation.sync",use.CureAt));
                    var history=ConditionResolutionScope.Read(s.Conditions.Single(x=>x.Target==target));
                    var result=SourceQualifiedConditionCure.Settle(history,invocation,target,kind);
                    TestOnlyClubAttackPolicy.CommitCondition(s,result.Transition);
                    var finished=use.WithCure(invocation.Id+".cure",result.EndedApplications);
                    s.SourceInvocation=s.SourceInvocation.WithUses(s.SourceInvocation.Uses.Select(x=>x==use?finished:x));
                    use=finished;
                }
            }
            // Read current eligibility and healing restrictions after the independent cure,
            // while retaining each recipient's original actual base gain as the trigger.
            foreach(var recipient in use.Recipients)
                SourceMercyRules.HealAfterInvocation(s,c,use,recipient);
        }
    }
}
#endif
