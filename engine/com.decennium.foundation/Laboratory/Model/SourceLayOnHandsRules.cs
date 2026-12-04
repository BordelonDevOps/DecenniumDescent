#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>The actual finite touch producer settles either its own Poisoned cure or
    /// eligible Mercy after base healing. Neither branch is a Rite or an ordinary spell.</summary>
    internal static class SourceLayOnHandsRules
    {
        private static bool ActualOwnTurn(Snapshot s,string actor,int ordinal)
            =>s.InventoryCombat&&s.Encounter!=null&&s.WorldSchedule!=null
                &&s.Encounter.CurrentActor==actor&&s.InventoryTurnActor==actor&&s.Encounter.TurnOrdinal==ordinal
                &&s.WorldSchedule.ProcessedSlot==s.WorldSchedule.SlotAt(s.RuleClock)
                &&s.WorldSchedule.LatestStart(actor,s.WorldSchedule.ProcessedSlot)==ordinal
                &&s.WorldIntervals.Single(x=>x.ActorId==actor).LastStart==ordinal;

        private static void ValidateStagedProducer(Snapshot s,Command c,SourceLayOnHandsUse use)
        {
            if(!CampfireLayOnHandsProfile.IsSelected(s)||c.Kind!=CommandKind.UseLayOnHands||c.LayOnHands==null
                ||use==null||s.SourceLayOnHands==null||!s.SourceLayOnHands.Uses.Contains(use)
                ||use.CommandId!=c.Id||use.Revision!=s.Revision+1||c.ExpectedRevision!=s.Revision
                ||use.ActorId!=c.Actor||use.TargetId!=c.Target||s.SourceLayOnHands.OwnerId!=c.Actor
                ||!CampfireLayOnHandsProfile.Owns(s,c.Actor)||use.SourceId!=CampfireLayOnHandsProfile.FeatureId
                ||use.SourceBindingId!="paladin"||use.SourceRevision!=s.CampfireGenesis.Sources.Single(x=>x.Id=="paladin").Revision
                ||use.CalendarId!=s.WorldSchedule?.Id||!ActualOwnTurn(s,c.Actor,use.TurnOrdinal)||use.At!=s.RuleClock
                ||use.Mode!=c.LayOnHands.Mode||use.PointsPaid!=c.LayOnHands.Points||use.Mode==LayOnHandsMode.DiseaseSave
                ||use.ActionPaid!=1||!s.WorldIntervals.Single(x=>x.ActorId==c.Actor).ActionSpent
                ||s.CampfireResources.Single(x=>x.ActorId==c.Actor&&x.ResourceId==CampfireLayOnHandsProfile.PoolId).Current!=use.PoolAfter
                ||use.RandomBefore!=use.RandomAfter||s.RandomState!=use.RandomAfter||use.WordsConsumed!=0
                ||use.CureOperationId!=""||use.EndedApplicationIds.Count!=0
                ||s.MercyHealing.Any(x=>x.ProducerKind==SourceHealingProducerKind.LayOnHands&&x.ProducerCommandId==use.CommandId))
                throw new ArgumentException("Lay on Hands effects require their actual staged paid source producer before Mercy.");
            var life=s.Lives.Single(x=>x.ActorId==use.TargetId);
            long potential=use.Mode==LayOnHandsMode.Heal
                ?TestOnlyClubAttackPolicy.ConditionsFor(s,use.TargetId).View().HealingPotential(use.RequestedHealing):0;
            if(life.Dead||life.Hp!=use.HpAfter||use.Potential!=potential
                ||use.Mode==LayOnHandsMode.CurePoisoned&&use.HpBefore!=use.HpAfter)
                throw new ArgumentException("Lay on Hands lost its actual target and base effect checkpoint.");
        }

        internal static void ValidateHealingTrigger(Snapshot s,Command c,SourceLayOnHandsUse use)
        {
            ValidateStagedProducer(s,c,use);
            if(use.Mode!=LayOnHandsMode.Heal)
                throw new ArgumentException("Cure-only Lay on Hands creates no HP healing trigger.");
        }

        internal static void ValidateCureTrigger(Snapshot s,Command c,SourceLayOnHandsUse use)
        {
            ValidateStagedProducer(s,c,use);
            if(use.Mode!=LayOnHandsMode.CurePoisoned||use.PointsPaid!=5
                ||!use.CureAt.Equals(RadianceRules.TargetStamp(s,use.TargetId)))
                throw new ArgumentException("Lay on Hands cure requires its actual five-point Poisoned producer and checkpoint.");
        }

        internal static void SettleAfterBaseEffect(Snapshot s,Command c,SourceLayOnHandsUse use)
        {
            ValidateStagedProducer(s,c,use);
            if(use.Mode==LayOnHandsMode.Heal) {
                SourceMercyRules.HealAfterLayOnHands(s,c,use);
                return;
            }
            var invocation=ConditionCureInvocation.ForLayOnHands(s,c,use);
            var journal=s.Conditions.Single(x=>x.Target==use.TargetId);
            var projected=ConditionResolutionScope.Project(journal,true,new EffectClockMarker(s.RuleClock));
            if(!projected.Applications.Any(x=>x.Present(projected.Now)&&x.Application.Kind==ConditionKind.Poisoned
                &&x.Application.GenericCureAllowed))return;
            if(!journal.Now.Equals(use.CureAt))TestOnlyClubAttackPolicy.AppendCondition(s,use.TargetId,
                ConditionOperation.Advance(c.Id+".hands.sync",use.CureAt));
            var history=ConditionResolutionScope.Read(s.Conditions.Single(x=>x.Target==use.TargetId));
            var result=SourceQualifiedConditionCure.Settle(history,invocation,use.TargetId,ConditionKind.Poisoned);
            TestOnlyClubAttackPolicy.CommitCondition(s,result.Transition);
            var finished=use.WithCure(invocation.Id+".cure",result.EndedApplications);
            s.SourceLayOnHands=s.SourceLayOnHands.WithUses(s.SourceLayOnHands.Uses.Select(x=>x==use?finished:x));
        }
    }
}
#endif
