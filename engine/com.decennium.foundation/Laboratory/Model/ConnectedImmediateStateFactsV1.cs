#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // Called only after the existing family projector has independently authorized
        // this exact field. These are real transaction observations, never rule costs
        // inferred from differences or historical state reconstructed from receipts.
        private static ExpeditionFactV1 ProjectImmediateStateFactV1(Snapshot current,Command c,Authority observation,
            Authority grant,CommandReceipt receipt,SubmissionAttemptV1 attempt,bool explain,ExpeditionFactDefinitionV1 definition)
        {
            string key=definition.Key;bool life=ImmediateLifeKeyV1(key),magicAction=ImmediateMagicActionKeyV1(key);
            bool resonance=key=="advancement.rp.before"||key=="advancement.rp.after"
                ||key=="advancement.rp-maximum.before"||key=="advancement.rp-maximum.after";
            bool hide=key=="hide.attempt.status.after_attempt",search=key=="search.attempt.status.after_attempt";
            if(!life&&!magicAction&&!resonance&&!hide&&!search&&key!="presence.recharge.remaining.after_attempt"&&key!="seal.torn.after_attempt")return null;
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            ExpeditionFactV1 Present(ExpeditionValueV1 value,ExpeditionFactInstanceV1 instance=null)
                =>new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.Immediate,value,
                    causes:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)},instance:instance);
            string subject=c.Actor;ExpeditionFactInstanceV1 subjectContext=null;
            if(life) {
                bool affected=DirectAttackFactsKindV1(c.Kind)||c.Kind==CommandKind.ResolveKnockout||ResponseFactsKindV1(c.Kind);
                subject=c.Kind==CommandKind.ResolveKnockout?KnockoutLifeSubjectV1(current,c,observation,grant,receipt)
                    :ResponseFactsKindV1(c.Kind)?ResponseLifeSubjectV1(current,c,observation,grant,receipt)
                    :affected?c.Target:c.Actor;
                // The same owning life predicate/subject selector used by current facts.
                if(observation==null||!observation.Controls(c.Actor)||!observation.Controls(subject)
                    ||!current.Actors.Any(x=>x.Id==subject))return Absent(ExpeditionFactAvailabilityV1.Withheld);
                if(key.StartsWith("life.temporary_hp.",StringComparison.Ordinal)
                    &&!(current.ConnectedClericLongRest||current.ConnectedConsumeDecay&&subject==ConsumeDecaySite.Actor))return Absent();
                if(affected)subjectContext=new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.AffectedTarget,0,subject);
            }
            if(hide||search) {
                bool cancel=c.Kind==CommandKind.CancelExplorationHide||c.Kind==CommandKind.CancelExplorationSearch;
                var h=hide?current.ExplorationHide.Attempts.SingleOrDefault(x=>cancel?x.Id==c.Target:x.CommandId==receipt.Id&&x.Revision==receipt.Revision):null;
                var q=search?current.ExplorationSearch.Attempts.SingleOrDefault(x=>cancel?x.Id==c.Target:x.CommandId==receipt.Id&&x.Revision==receipt.Revision):null;
                // The family has already checked exact start/end receipt ownership and
                // the distinct ordinary/tactical branch. No ordinary record is invented.
                if(h==null&&q==null)return Absent();
                if(explain)return Absent(ExpeditionFactAvailabilityV1.NotRetained);
                if(hide)return Present(ExpeditionValueV1.OfExplorationHideStatus(new ExplorationHideView(h).Status));
                var action=q.Status==ExplorationSearchStatus.Completed?current.ObservationActions.Single(x=>x.Id==q.End.ObservationId):null;
                return Present(ExpeditionValueV1.OfExplorationSearchStatus(new ExplorationSearchView(q,action).Status));
            }
            if(explain)return Absent(ExpeditionFactAvailabilityV1.NotRetained);
            var before=attempt.Before;var after=attempt.After;
            bool pre=key.EndsWith(".before",StringComparison.Ordinal);var selected=pre?before:after;
            if(life) {
                var left=before.Lives.Single(x=>x.ActorId==subject);var right=after.Lives.Single(x=>x.ActorId==subject);
                var selectedLife=pre?left:right;ExpeditionValueV1 value;
                switch(key) {
                    case "life.hp.before":case "life.hp.after":value=ExpeditionValueV1.OfInteger(selectedLife.Hp);break;
                    case "life.dead.before":case "life.dead.after":value=ExpeditionValueV1.OfBoolean(selectedLife.Dead);break;
                    case "life.temporary_hp.before":case "life.temporary_hp.after":value=ExpeditionValueV1.OfInteger(selectedLife.TemporaryHp);break;
                    case "life.hp.delta.actual":value=ExpeditionValueV1.OfInteger((long)right.Hp-left.Hp);break;
                    case "life.temporary_hp.delta.actual":value=ExpeditionValueV1.OfInteger((long)right.TemporaryHp-left.TemporaryHp);break;
                    default:throw new InvalidOperationException("Missing actual life field.");
                }
                return Present(value,subjectContext);
            }
            if(magicAction) {
                var interval=selected.WorldIntervals.SingleOrDefault(x=>x.ActorId==c.Actor);
                return interval==null?Absent():Present(ExpeditionValueV1.OfBoolean(interval.ActionSpent));
            }
            if(resonance) {
                var pool=selected.ResonancePools.SingleOrDefault(x=>x.ActorId==c.Actor);
                return pool==null?Absent():Present(ExpeditionValueV1.OfInteger(key.StartsWith("advancement.rp-maximum.",StringComparison.Ordinal)?pool.Maximum:pool.Current));
            }
            if(key=="presence.recharge.remaining.after_attempt") {
                var recharge=after.AbilityRecharges.Single(x=>x.ActorId==c.Actor&&x.AbilityId==FrightenedProfile.SourceId);
                return Present(ExpeditionValueV1.OfInteger(recharge.Remaining));
            }
            return Present(ExpeditionValueV1.OfBoolean(after.FerryWraith.SealDestroyed));
        }

        private static bool ImmediateLifeKeyV1(string key)
            =>key=="life.hp.before"||key=="life.hp.after"||key=="life.dead.before"||key=="life.dead.after"
                ||key=="life.temporary_hp.before"||key=="life.temporary_hp.after"
                ||key=="life.hp.delta.actual"||key=="life.temporary_hp.delta.actual";
        private static bool ImmediateMagicActionKeyV1(string key)
        {
            switch(key) {
                case "cast.action-spent.before":case "cast.action-spent.after":
                case "ground.action-spent.before":case "ground.action-spent.after":
                case "aura.focus.action-spent.before":case "aura.focus.action-spent.after":
                case "concentration.end.action-spent.before":case "concentration.end.action-spent.after":
                case "rite.action-spent.before":case "rite.action-spent.after":
                case "invocation.action-spent.before":case "invocation.action-spent.after":
                case "consecrate.action-spent.before":case "consecrate.action-spent.after":return true;
                default:return false;
            }
        }
    }
}
#endif
