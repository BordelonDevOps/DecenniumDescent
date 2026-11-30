#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool MovementFactsKindV1(CommandKind kind)=>kind==CommandKind.TacticalStep||kind==CommandKind.RespondPress;
        private static readonly ExpeditionConditionalObligationV1[] MovementObligationsV1={
            new ExpeditionConditionalObligationV1("move.conditional_opportunity",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativeTacticalDeparture,ExpeditionObligationConsequenceV1.MayRequireReactionOrFollow)
        };
        private static CommandReceipt OwnFactReceiptV1(Snapshot s,Authority authority,long revision)
            =>s.Receipts.SingleOrDefault(x=>x.Principal==authority.Principal&&x.Revision==revision);
        private static bool PressOfferAllowedV1(Snapshot s,Authority observation,Authority authority,PressOfferRecord offer,
            Command command,CommandReceipt response)
        {
            if(offer==null||observation==null||!observation.Controls(offer.ActorId)
                ||!AttackTargetVisibleV1(s,observation,offer.ActorId,offer.TargetId))return false;
            if(response!=null&&command.Kind==CommandKind.RespondPress&&command.Target==offer.Id&&command.Actor==offer.ActorId
                &&response.Revision==offer.ResolvedRevision)return true;
            return OwnFactReceiptV1(s,authority,offer.ArmedRevision)!=null
                &&s.MeleeAttacks.Any(x=>x.Revision==offer.ArmedRevision&&x.AttackerId==offer.ActorId&&x.TargetId==offer.TargetId&&x.Attack.Hit);
        }
        private static bool ProjectMovementFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            if(!MovementFactsKindV1(c.Kind))return false;
            string key=definition.Key;
            bool moveField=key.StartsWith("move.",StringComparison.Ordinal),pressField=key.StartsWith("press.",StringComparison.Ordinal);
            if(!moveField&&!pressField)return false;
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            bool owned=observation!=null&&observation.Controls(c.Actor)&&s.Actors.Any(x=>x.Id==c.Actor);
            if(!owned){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            TacticalMoveRecord move=null;PressOfferRecord responseOffer=null;
            if(c.Kind==CommandKind.TacticalStep) {
                if(receipt==null){facts.Add(Absent(pressField||key=="move.parent_press_offer_id"||conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));return true;}
                move=s.TacticalMoves.SingleOrDefault(x=>x.Revision==receipt.Revision&&x.ActorId==c.Actor&&x.Kind==TacticalMoveKind.Ordinary);
                var encounter=EncounterHistory.AtRevision(s,receipt.Revision);
                if(move==null||move.ToX!=c.X||move.ToY!=c.Y||move.ParentPressOffer!=""
                    ||!EncounterHistory.MatchesTurn(encounter,move.TurnOrdinal,c.Actor)
                    ||c.Target!=encounter.Id+".turn."+move.TurnOrdinal.ToString(System.Globalization.CultureInfo.InvariantCulture))
                    throw new InvalidOperationException("Tactical step lacks its exact native move.");
            } else {
                responseOffer=s.PressOffers.SingleOrDefault(x=>x.Id==c.Target&&x.ActorId==c.Actor);
                if(receipt!=null&&(responseOffer==null||responseOffer.ResolvedRevision!=receipt.Revision
                    ||responseOffer.Status!=(c.Combat.Choice?PressOfferStatus.Accepted:PressOfferStatus.Declined)))
                    throw new InvalidOperationException("Press response lacks its exact native offer resolution.");
                if(!PressOfferAllowedV1(s,observation,authority,responseOffer,c,receipt)){
                    facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
                }
                move=s.TacticalMoves.SingleOrDefault(x=>x.ParentPressOffer==responseOffer.Id);
                if(move!=null&&(move.ActorId!=responseOffer.ActorId||move.Kind!=TacticalMoveKind.Press))
                    throw new InvalidOperationException("Press follow differs from its native offer.");
            }
            return ProjectRetainedMovementFactV1(facts,definition,s,c,observation,authority,receipt,move,responseOffer);
        }
        private static bool ProjectRetainedMovementFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,TacticalMoveRecord move,PressOfferRecord responseOffer)
        {
            string key=definition.Key;bool pressField=key.StartsWith("press.",StringComparison.Ordinal);
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            ExpeditionFactV1 Present(ExpeditionValueV1 value,ExpeditionFactAvailabilityV1 availability,CommandReceipt cause=null,ExpeditionFactInstanceV1 instance=null)
                =>new ExpeditionFactV1(definition,availability,value,causes:cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)},instance:instance);
            if(pressField) {
                var offers=c.Kind==CommandKind.RespondPress?new[]{responseOffer}:s.PressOffers.Where(x=>move!=null&&x.MoveId==move.Id
                    &&PressOfferAllowedV1(s,observation,authority,x,c,receipt)).ToArray();
                if(offers.Length==0){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                for(int i=0;i<offers.Length;i++) {
                    var offer=offers[i];var instance=new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.PressOffer,i,offer.ActorId);
                    bool current=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation;
                    bool resolving=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.ResolvingCommit;
                    if(key=="press.arming.expiry_historical"){facts.Add(Absent(ExpeditionFactAvailabilityV1.NotRetained));continue;}
                    if(resolving&&offer.Status==PressOfferStatus.Pending){facts.Add(Absent());continue;}
                    if(key.StartsWith("press.active.",StringComparison.Ordinal)) {
                        var active=TestOnlyClubAttackPolicy.ActivePress(s,offer.ActorId);
                        if(active==null||active.ArmedRevision!=offer.ArmedRevision||active.TargetId!=offer.TargetId){facts.Add(Absent());continue;}
                        var value=key=="press.active.target_id.current"?ExpeditionValueV1.OfIdentity(active.TargetId)
                            :key=="press.active.armed_revision.current"?ExpeditionValueV1.OfInteger(active.ArmedRevision):ExpeditionValueV1.OfTime(active.ExpiresAt);
                        facts.Add(Present(value,ExpeditionFactAvailabilityV1.ObservedCurrent,instance:instance));continue;
                    }
                    var retained=key=="press.offer.id"?ExpeditionValueV1.OfIdentity(offer.Id)
                        :key=="press.offer.provoking_move_id"?ExpeditionValueV1.OfIdentity(offer.MoveId)
                        :key=="press.offer.actor_id"?ExpeditionValueV1.OfIdentity(offer.ActorId)
                        :key=="press.offer.target_id"?ExpeditionValueV1.OfIdentity(offer.TargetId)
                        :key=="press.offer.created_revision"?ExpeditionValueV1.OfInteger(offer.CreatedRevision)
                        :key=="press.offer.armed_revision"?ExpeditionValueV1.OfInteger(offer.ArmedRevision)
                        :key=="press.offer.resolved_revision"?ExpeditionValueV1.OfInteger(offer.ResolvedRevision)
                        :key=="press.offer.response_status"||key=="press.offer.status.current"?ExpeditionValueV1.OfPressOfferStatus(offer.Status)
                        :throw new InvalidOperationException("Unbound Press offer field.");
                    facts.Add(Present(retained,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                        current?null:OwnFactReceiptV1(s,authority,resolving?offer.ResolvedRevision:offer.CreatedRevision),instance));
                }
                return true;
            }
            if(move==null) {
                // The current own pending offer is not a speculative follow. A completed
                // decline has no child; Accepted is distinct from a completed child.
                facts.Add(Absent(receipt==null?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));return true;
            }
            var original=OwnFactReceiptV1(s,authority,move.Revision);
            if(original==null&&receipt==null||!observation.Controls(move.ActorId)
                &&!AttackTargetVisibleV1(s,observation,c.Actor,move.ActorId)){
                facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            if(key=="move.cost_paid"&&!observation.Controls(move.ActorId)){
                facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            if(key=="move.parent_press_offer_id") {
                var parent=s.PressOffers.SingleOrDefault(x=>x.Id==move.ParentPressOffer);
                if(!PressOfferAllowedV1(s,observation,authority,parent,c,receipt)){
                    facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
                }
            }
            bool terminal=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.ResolvingCommit;
            if(terminal&&move.Pending){facts.Add(Absent());return true;}
            var result=key=="move.id"?ExpeditionValueV1.OfIdentity(move.Id)
                :key=="move.original_revision"?ExpeditionValueV1.OfInteger(move.Revision)
                :key=="move.actor_id"?ExpeditionValueV1.OfIdentity(move.ActorId)
                :key=="move.from.x"?ExpeditionValueV1.OfInteger(move.FromX)
                :key=="move.from.y"?ExpeditionValueV1.OfInteger(move.FromY)
                :key=="move.to.x"?ExpeditionValueV1.OfInteger(move.ToX)
                :key=="move.to.y"?ExpeditionValueV1.OfInteger(move.ToY)
                :key=="move.kind"?ExpeditionValueV1.OfMoveKind(move.Kind)
                :key=="move.status.current"||key=="move.terminal_status"?ExpeditionValueV1.OfMoveStatus(move.Status)
                :key=="move.resolved_revision"?ExpeditionValueV1.OfInteger(move.ResolvedRevision)
                :key=="move.cost_paid"?ExpeditionValueV1.OfInteger(move.CostPaid)
                :key=="move.parent_press_offer_id"?ExpeditionValueV1.OfIdentity(move.ParentPressOffer)
                :throw new InvalidOperationException("Unbound tactical movement field.");
            bool currentMove=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation;
            facts.Add(Present(result,currentMove?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                currentMove?null:terminal?OwnFactReceiptV1(s,authority,move.ResolvedRevision):original));return true;
        }
    }
}
#endif
