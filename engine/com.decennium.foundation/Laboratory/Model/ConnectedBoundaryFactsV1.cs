#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly ExpeditionConditionalObligationV1[] TurnBoundaryObligationsV1 = {
            new ExpeditionConditionalObligationV1("turn.native_boundary_order",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativeTurnEnd,ExpeditionObligationConsequenceV1.NativeDueEventsAndNextSlot)
        };
        private static readonly ExpeditionConditionalObligationV1[] SealObligationsV1 = {
            new ExpeditionConditionalObligationV1("seal.physical_action_cost",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativePhysicalSealTear,ExpeditionObligationConsequenceV1.SealRequiresNativeActionPayment)
        };

        // Invoked only inside the existing owning read scope. Permission checks precede
        // collection lookup and repeated public ordinals are assigned after filtering.
        private static bool ProjectBoundaryFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict,bool ledgerAllowed)
        {
            string key=definition.Key;
            bool owned=observation!=null&&observation.Controls(c.Actor)&&s.Actors.Any(x=>x.Id==c.Actor);
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            ExpeditionFactV1 Present(ExpeditionValueV1 value,ExpeditionFactAvailabilityV1 availability,
                ExpeditionFactInstanceV1 instance=null,bool causal=false)
                =>new ExpeditionFactV1(definition,availability,value,causes:causal?new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)}:null,instance:instance);
            ExpeditionFactAvailabilityV1 MissingHistory()=>conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable;
            if(key=="turn.ended_id") {
                facts.Add(receipt==null?Absent(MissingHistory()):Present(ExpeditionValueV1.OfIdentity(c.Target),ExpeditionFactAvailabilityV1.Retained,causal:true));return true;
            }
            if(key.StartsWith("life.",StringComparison.Ordinal)) {
                if(!owned) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                if(key.StartsWith("life.event.",StringComparison.Ordinal)) {
                    if(receipt==null) {facts.Add(Absent(MissingHistory()));return true;}
                    var events=s.LifeEvents.Where(x=>x.Revision==receipt.Revision&&observation.Controls(x.ActorId)
                        &&s.Actors.Any(a=>a.Id==x.ActorId)).ToArray();
                    if(events.Length==0) {facts.Add(Absent());return true;}
                    for(int i=0;i<events.Length;i++) {
                        var e=events[i];var instance=new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.LifeEvent,i,e.ActorId);
                        var value=key=="life.event.subject_id"?ExpeditionValueV1.OfIdentity(e.ActorId)
                            :key=="life.event.kind"?ExpeditionValueV1.OfLifeEvent(e.Kind)
                            :key=="life.event.at"?ExpeditionValueV1.OfTime(e.At):ExpeditionValueV1.OfInteger(e.Revision);
                        facts.Add(Present(value,ExpeditionFactAvailabilityV1.Retained,instance,true));
                    }
                    return true;
                }
                bool attackSubject=DirectAttackFactsKindV1(c.Kind)||c.Kind==CommandKind.ResolveKnockout||ResponseFactsKindV1(c.Kind);
                string subject=c.Kind==CommandKind.ResolveKnockout?KnockoutLifeSubjectV1(s,c,observation,authority,receipt)
                    :ResponseFactsKindV1(c.Kind)?ResponseLifeSubjectV1(s,c,observation,authority,receipt)
                    :attackSubject?c.Target:c.Actor;
                bool ownsLife=observation!=null&&observation.Controls(subject)&&s.Actors.Any(x=>x.Id==subject);
                if(!ownsLife){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                var subjectContext=attackSubject?new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.AffectedTarget,0,subject):null;
                if(key=="life.conditions.current") {
                    var values=TestOnlyClubAttackPolicy.CombatConditions(s,subject).Active.Select(ExpeditionValueV1.OfCondition).ToArray();
                    facts.Add(new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.ObservedCurrent,values:values,instance:subjectContext));return true;
                }
                if(key=="life.hp.delta.historical") {
                    facts.Add(Absent(receipt==null?MissingHistory():ExpeditionFactAvailabilityV1.NotRetained));return true;
                }
                if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {facts.Add(Absent());return true;}
                if(key=="life.temporary_hp.current"&&!(s.ConnectedClericLongRest||s.ConnectedConsumeDecay&&subject==ConsumeDecaySite.Actor)) {
                    facts.Add(Absent());return true;
                }
                var life=s.Lives.Single(x=>x.ActorId==subject);
                var current=key=="life.hp.current"?ExpeditionValueV1.OfInteger(life.Hp)
                    :key=="life.dead.current"?ExpeditionValueV1.OfBoolean(life.Dead)
                    :key=="life.temporary_hp.current"?ExpeditionValueV1.OfInteger(life.TemporaryHp)
                    :throw new InvalidOperationException("Unbound life field.");
                facts.Add(Present(current,ExpeditionFactAvailabilityV1.ObservedCurrent,subjectContext));return true;
            }
            if(key.StartsWith("turn.boundary.",StringComparison.Ordinal)) {
                if(!ledgerAllowed){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                if(receipt==null){facts.Add(Absent(MissingHistory()));return true;}
                var boundaries=EncounterHistory.All(s).SelectMany(e=>e.StartRevisions.Select((r,i)=>new{Encounter=e,Revision=r,Ordinal=e.ObservedOrdinals[i]}))
                    .Where(x=>x.Revision==receipt.Revision).ToArray();
                if(boundaries.Length==0){facts.Add(Absent());return true;}
                for(int i=0;i<boundaries.Length;i++) {
                    var b=boundaries[i];var instance=new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.TurnBoundary,i);
                    var value=key=="turn.boundary.revision"?ExpeditionValueV1.OfInteger(b.Revision)
                        :key=="turn.boundary.ordinal"?ExpeditionValueV1.OfInteger(b.Ordinal):ExpeditionValueV1.OfTime(b.Encounter.StartAt(b.Ordinal));
                    facts.Add(Present(value,ExpeditionFactAvailabilityV1.Retained,instance,true));
                }
                return true;
            }
            if(c.Kind==CommandKind.EndRegularTurn&&key.StartsWith("stance.",StringComparison.Ordinal)&&key!="stance.active.current") {
                facts.Add(Absent(ledgerAllowed?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            if(key.StartsWith("presence.recharge.",StringComparison.Ordinal)) {
                bool allowed=owned&&s.ConnectedFrightened&&c.Actor==FrightenedProfile.Actor
                    &&s.FrightenedUses.Any(x=>x.ActorId==c.Actor&&s.Receipts.Any(r=>r.Principal==authority.Principal&&r.Id==x.CommandId&&r.Revision==x.Revision));
                if(!allowed){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval){facts.Add(Absent());return true;}
                var recharge=s.AbilityRecharges.SingleOrDefault(x=>x.ActorId==c.Actor&&x.AbilityId==FrightenedProfile.SourceId);
                if(recharge==null)throw new InvalidOperationException("An owned Presence use requires its native recharge row.");
                var value=key=="presence.recharge.remaining.current"?ExpeditionValueV1.OfInteger(recharge.Remaining)
                    :key=="presence.recharge.last_local_start.current"?ExpeditionValueV1.OfInteger(recharge.LastLocalStart)
                    :ExpeditionValueV1.OfTime(recharge.LastStartAt);
                facts.Add(Present(value,ExpeditionFactAvailabilityV1.ObservedCurrent));return true;
            }
            if(key.StartsWith("seal.",StringComparison.Ordinal)) {
                if(!owned||!TestOnlySharedWorldPolicy.CanSeeFerrySeal(s,c.Actor)) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval){facts.Add(Absent());return true;}
                if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation) {
                    var view=new ExposedSealView(s.FerryWraith.SealDestroyed);
                    var value=key=="seal.id.current"?ExpeditionValueV1.OfIdentity(view.Id)
                        :key=="seal.cell.x.current"?ExpeditionValueV1.OfInteger(view.X)
                        :key=="seal.cell.y.current"?ExpeditionValueV1.OfInteger(view.Y):ExpeditionValueV1.OfBoolean(view.Torn);
                    facts.Add(Present(value,ExpeditionFactAvailabilityV1.ObservedCurrent));return true;
                }
                if(receipt==null){facts.Add(Absent(MissingHistory()));return true;}
                var tear=s.FerryWraith.Rupture;
                if(tear==null||tear.CommandId!=receipt.Id||tear.Revision!=receipt.Revision||tear.ActorId!=c.Actor)
                    throw new InvalidOperationException("Missing exact physical seal receipt binding.");
                var retained=key=="seal.tear.revision"?ExpeditionValueV1.OfInteger(tear.Revision)
                    :key=="seal.tear.actor_id"?ExpeditionValueV1.OfIdentity(tear.ActorId)
                    :key=="seal.tear.actor_cell.x"?ExpeditionValueV1.OfInteger(tear.ActorX)
                    :key=="seal.tear.actor_cell.y"?ExpeditionValueV1.OfInteger(tear.ActorY)
                    :key=="seal.tear.at"?ExpeditionValueV1.OfTime(tear.At)
                    :key=="seal.tear.action_ledger"?ExpeditionValueV1.OfSealLedger(tear.ActionLedger)
                    :key=="seal.tear.action_calendar_id"?ExpeditionValueV1.OfIdentity(tear.ActionCalendarId)
                    :key=="seal.tear.action_interval"?ExpeditionValueV1.OfInteger(tear.ActionInterval)
                    :key=="seal.tear.in_initiative"?ExpeditionValueV1.OfBoolean(tear.InInitiative)
                    :throw new InvalidOperationException("Unbound physical seal field.");
                facts.Add(Present(retained,ExpeditionFactAvailabilityV1.Retained,causal:true));return true;
            }
            if(key.StartsWith("activity.",StringComparison.Ordinal)) {
                if(!ledgerAllowed){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                var activity=s.WorldActivityIntervals.SingleOrDefault(x=>x.ActorId==c.Actor);
                if(activity==null&&s.SchemaVersion>=Snapshot.OffCalendarActivitySchema&&WorldTiming.ForActor(s,c.Actor)==null)
                    throw new InvalidOperationException("An off-calendar actor requires its native activity interval.");
                bool causal=key=="activity.action.command_id.current"||key=="activity.action.revision.current";
                if(causal) {
                    if(activity==null||activity.Action==WorldActionCommitment.None||activity.Action==WorldActionCommitment.ActiveLabor) {
                        facts.Add(Absent());return true;
                    }
                    if(!s.Receipts.Any(r=>r.Principal==authority.Principal&&r.Id==activity.ActionReference&&r.Revision==activity.ActionReferenceRevision)) {
                        facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
                    }
                }
                if(activity==null){facts.Add(Absent());return true;}
                var value=key=="activity.calendar_id.current"?ExpeditionValueV1.OfIdentity(activity.CalendarId)
                    :key=="activity.interval_index.current"?ExpeditionValueV1.OfInteger(activity.IntervalIndex)
                    :key=="activity.action.current"?ExpeditionValueV1.OfActivityAction(activity.Action)
                    :key=="activity.movement_spent.current"?ExpeditionValueV1.OfQuantity(activity.MovementSpent,ExpeditionQuantityDimensionV1.DistanceFeet)
                    :key=="activity.dash_paid.current"?ExpeditionValueV1.OfBoolean(activity.DashPaid)
                    :key=="activity.action.command_id.current"?ExpeditionValueV1.OfIdentity(activity.ActionReference)
                    :ExpeditionValueV1.OfInteger(activity.ActionReferenceRevision);
                facts.Add(Present(value,ExpeditionFactAvailabilityV1.ObservedCurrent));return true;
            }
            return false;
        }
    }
}
#endif
