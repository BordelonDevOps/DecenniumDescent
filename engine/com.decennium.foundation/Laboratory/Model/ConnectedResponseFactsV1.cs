#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool ResponseFactsKindV1(CommandKind kind)
            =>kind==CommandKind.RespondOpportunityAttack||kind==CommandKind.RespondSanctuary;
        private static ExpeditionConditionalObligationV1[] OpportunityResponseObligationsV1 => new ExpeditionConditionalObligationV1[]
            { AttackObligationsV1[0],AttackObligationsV1[1],MovementObligationsV1[0],AttackObligationsV1[2] };
        private static ExpeditionConditionalObligationV1[] SanctuaryResponseObligationsV1 => new ExpeditionConditionalObligationV1[]
            { AttackObligationsV1[2],AttackObligationsV1[0],AttackObligationsV1[1],MovementObligationsV1[0] };

        private static CommandReceipt OwnAdmissionSourceV1(Snapshot s,Authority authority,SanctuaryAdmissionRecord admission)
            =>s.Receipts.SingleOrDefault(x=>x.Principal==authority.Principal&&x.Id==admission.SourceCommandId
                &&x.Revision==admission.SourceRevision&&x.Fingerprint==admission.SourceFingerprint);
        private static CommandReceipt OwnAdmissionResolutionV1(Snapshot s,Authority authority,SanctuaryAdmissionRecord admission)
            =>admission.Pending?null:s.Receipts.SingleOrDefault(x=>x.Principal==authority.Principal
                &&x.Id==admission.ResolutionCauseId&&x.Revision==admission.ResolvedRevision);
        private static SanctuaryAdmissionRecord ResponseAdmissionV1(Snapshot s,Command c,Authority authority,CommandReceipt receipt)
        {
            var admission=c.Kind==CommandKind.RespondSanctuary
                ?s.SanctuaryAdmissions.SingleOrDefault(x=>x.Id==c.Target&&x.ActorId==c.Actor)
                :receipt==null?null:s.SanctuaryAdmissions.SingleOrDefault(x=>x.SourceCommandId==receipt.Id&&x.SourceRevision==receipt.Revision);
            if(c.Kind==CommandKind.RespondSanctuary&&receipt!=null&&(admission==null
                ||admission.ResolutionCauseId!=receipt.Id||admission.ResolvedRevision!=receipt.Revision
                ||admission.Status!=(c.SanctuaryResponse.Kind==SanctuaryResponseKind.Retarget?SanctuaryAdmissionStatus.Retargeted:SanctuaryAdmissionStatus.Forgone)
                ||admission.ResolvedTargetId!=c.SanctuaryResponse.TargetId))
                throw new InvalidOperationException("Sanctuary response differs from its native resolution.");
            if(admission==null||OwnAdmissionSourceV1(s,authority,admission)==null&&OwnAdmissionResolutionV1(s,authority,admission)==null)return null;
            if(admission.ActorId!=c.Actor||c.Kind==CommandKind.RespondOpportunityAttack
                &&(admission.Source!=SanctuaryAttackSource.Opportunity||admission.OpportunityId!=c.Target||admission.SourceFingerprint!=receipt.Fingerprint))
                throw new InvalidOperationException("Sanctuary admission differs from its exact originating response.");
            return admission;
        }
        private static Command AdmissionOriginalV1(Snapshot s,SanctuaryAdmissionRecord admission)
        {
            var receipt=s.Receipts.SingleOrDefault(x=>x.Id==admission.SourceCommandId&&x.Revision==admission.SourceRevision
                &&x.Fingerprint==admission.SourceFingerprint);
            if(receipt==null)throw new InvalidOperationException("Sanctuary admission lacks its exact originating receipt.");
            var original=CommandHistory.Read(receipt);
            bool opportunity=admission.Source==SanctuaryAttackSource.Opportunity;
            var expected=opportunity?CommandKind.RespondOpportunityAttack:admission.Source==SanctuaryAttackSource.RegularMelee
                ?CommandKind.AttackClub:admission.Source==SanctuaryAttackSource.RegularCreatureFeature?CommandKind.AttackCreatureFeature:CommandKind.AttackUnarmed;
            if(original.Actor!=admission.ActorId||original.Kind!=expected||original.Combat==null
                ||original.Target!=(opportunity?admission.OpportunityId:admission.OriginalTargetId)||opportunity&&!original.Combat.Choice)
                throw new InvalidOperationException("Sanctuary source command does not match its retained admission.");
            return original;
        }
        private static string ResponseLifeSubjectV1(Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt)
        {
            if(observation==null||!observation.Controls(c.Actor))return "";
            if(c.Kind==CommandKind.RespondOpportunityAttack) {
                var move=s.TacticalMoves.SingleOrDefault(x=>x.Id==c.Target);
                return move!=null&&(receipt!=null||OwnFactReceiptV1(s,authority,move.Revision)!=null)?move.ActorId:"";
            }
            var admission=ResponseAdmissionV1(s,c,authority,receipt);
            return admission==null?"":admission.Status==SanctuaryAdmissionStatus.Retargeted?admission.ResolvedTargetId:admission.OriginalTargetId;
        }
        private static bool ProjectResponseFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            if(!ResponseFactsKindV1(c.Kind))return false;
            string key=definition.Key;
            bool sanctuary=key.StartsWith("sanctuary.",StringComparison.Ordinal),attackField=key.StartsWith("attack.",StringComparison.Ordinal);
            bool opportunityField=key.StartsWith("opportunity.",StringComparison.Ordinal);
            bool movement=key.StartsWith("move.",StringComparison.Ordinal)||key.StartsWith("press.",StringComparison.Ordinal);
            if(!sanctuary&&!attackField&&!opportunityField&&!movement)return false;
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            ExpeditionFactV1 Present(ExpeditionValueV1 value,CommandReceipt cause)
                =>new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.Retained,value,
                    causes:cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)});
            if(observation==null||!observation.Controls(c.Actor)||!s.Actors.Any(x=>x.Id==c.Actor)) {
                facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            var admission=ResponseAdmissionV1(s,c,authority,receipt);
            Command source=c;CommandReceipt sourceReceipt=receipt;
            if(c.Kind==CommandKind.RespondSanctuary) {
                if(admission==null){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                source=AdmissionOriginalV1(s,admission);sourceReceipt=OwnAdmissionSourceV1(s,authority,admission);
            }
            TacticalMoveRecord move=null;
            if(source.Kind==CommandKind.RespondOpportunityAttack) {
                move=s.TacticalMoves.SingleOrDefault(x=>x.Id==source.Target);
                if((sourceReceipt!=null||receipt!=null)&&move==null)throw new InvalidOperationException("Response lacks its exact native move.");
                if(move!=null&&admission!=null&&move.ActorId!=admission.OriginalTargetId)
                    throw new InvalidOperationException("Sanctuary opportunity target differs from its provoking mover.");
            }
            if(sanctuary) {
                if(admission!=null)return ProjectResponseAdmissionFactV1(facts,definition,s,c,observation,authority,admission);
                // A real own OA can truthfully have no blocked admission. Fresh supplied
                // move IDs do not authorize historical absence or another ward's state.
                bool allowed=receipt!=null&&move!=null&&AttackTargetVisibleV1(s,observation,c.Actor,move.ActorId);
                facts.Add(Absent(allowed?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            if(opportunityField) {
                if(sourceReceipt==null){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                string target=move?.ActorId??admission?.OriginalTargetId;
                if(!AttackTargetVisibleV1(s,observation,c.Actor,target)){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                if(source.Kind!=CommandKind.RespondOpportunityAttack){facts.Add(Absent());return true;}
                var value=key=="opportunity.response.move_id"?ExpeditionValueV1.OfIdentity(move.Id)
                    :key=="opportunity.response.taken"?ExpeditionValueV1.OfBoolean(source.Combat.Choice)
                    :key=="opportunity.response.knockout_instruction"?ExpeditionValueV1.OfKnockoutInstruction(source.Combat.Knockout)
                    :ExpeditionValueV1.OfPressInstruction(source.Combat.PressInstruction);
                facts.Add(Present(value,sourceReceipt));return true;
            }
            if(movement) {
                string target=move?.ActorId??admission?.OriginalTargetId;
                if(!AttackTargetVisibleV1(s,observation,c.Actor,target)){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                if(move==null&&!key.StartsWith("press.",StringComparison.Ordinal)){facts.Add(Absent());return true;}
                return ProjectRetainedMovementFactV1(facts,definition,s,c,observation,authority,receipt??sourceReceipt,move,null);
            }
            string weapon=source.Combat.FeatureId!=""?source.Combat.FeatureId:source.Combat.WeaponId;
            bool sourceAllowed=s.Clubs.Any(x=>x.Id==weapon&&observation.MayUseInventory(x.OwnerId)&&observation.Controls(x.CustodianId))
                ||s.FerryWraith!=null&&c.Actor==FerryWraithProfile.Actor&&weapon==FerryWraithProfile.Feature;
            if(c.Kind==CommandKind.RespondSanctuary&&!sourceAllowed){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            // For Sanctuary, a prospective retarget is not an existing attack. A
            // completed forgo also never acquires the original blocked attack's packet.
            if(c.Kind==CommandKind.RespondSanctuary&&(receipt==null||admission.Status==SanctuaryAdmissionStatus.Forgone)) {
                facts.Add(Absent(AttackTargetVisibleV1(s,observation,c.Actor,admission.OriginalTargetId)
                    ?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            if(receipt==null){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            string attackTarget=c.Kind==CommandKind.RespondSanctuary?admission.ResolvedTargetId:move.ActorId;
            if(!AttackTargetVisibleV1(s,observation,c.Actor,attackTarget)){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            if(c.Kind==CommandKind.RespondOpportunityAttack&&!source.Combat.Choice){facts.Add(Absent());return true;}
            if(!sourceAllowed){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            var attack=s.MeleeAttacks.SingleOrDefault(x=>x.Revision==receipt.Revision);
            if(attack==null) {
                if(c.Kind==CommandKind.RespondOpportunityAttack&&admission!=null){facts.Add(Absent());return true;}
                throw new InvalidOperationException("Accepted response lacks required native attack history.");
            }
            if(attack.Id!="attack."+receipt.Revision.ToString(System.Globalization.CultureInfo.InvariantCulture)
                ||attack.AttackerId!=c.Actor||attack.TargetId!=attackTarget||attack.WeaponId!=weapon
                ||attack.Opportunity!=(c.Kind==CommandKind.RespondOpportunityAttack)
                ||attack.Instruction!=source.Combat.Knockout||attack.PressInstruction!=source.Combat.PressInstruction)
                throw new InvalidOperationException("Response attack differs from its original source instruction.");
            return ProjectRetainedAttackFactV1(facts,definition,s,attack,authority,receipt);
        }
        private static bool ProjectResponseAdmissionFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,SanctuaryAdmissionRecord admission)
        {
            string key=definition.Key;var source=OwnAdmissionSourceV1(s,authority,admission);
            var resolution=OwnAdmissionResolutionV1(s,authority,admission);
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            bool originalVisible=AttackTargetVisibleV1(s,observation,c.Actor,admission.OriginalTargetId);
            bool resolvedTarget=key=="sanctuary.resolved_target_id";
            bool visible=resolvedTarget&&admission.ResolvedTargetId!=""
                ?AttackTargetVisibleV1(s,observation,c.Actor,admission.ResolvedTargetId):originalVisible;
            if(!visible||source==null&&resolution==null){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            if(key=="sanctuary.pending.current") {
                facts.Add(new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.ObservedCurrent,ExpeditionValueV1.OfBoolean(admission.Pending)));return true;
            }
            bool resolving=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.ResolvingCommit;
            if(resolving&&admission.Pending||resolvedTarget&&admission.ResolvedTargetId==""){facts.Add(Absent());return true;}
            if(key=="sanctuary.source_command_id"&&source==null||key=="sanctuary.resolution_command_id"&&resolution==null) {
                facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            var value=key=="sanctuary.admission_id"?ExpeditionValueV1.OfIdentity(admission.Id)
                :key=="sanctuary.actor_id"?ExpeditionValueV1.OfIdentity(admission.ActorId)
                :key=="sanctuary.original_target_id"?ExpeditionValueV1.OfIdentity(admission.OriginalTargetId)
                :key=="sanctuary.source_revision"?ExpeditionValueV1.OfInteger(admission.SourceRevision)
                :key=="sanctuary.attack_source"?ExpeditionValueV1.OfSanctuarySource(admission.Source)
                :key=="sanctuary.source_command_id"?ExpeditionValueV1.OfIdentity(source.Id)
                :key=="sanctuary.resolution_status"?ExpeditionValueV1.OfSanctuaryStatus(admission.Status)
                :key=="sanctuary.resolved_target_id"?ExpeditionValueV1.OfIdentity(admission.ResolvedTargetId)
                :key=="sanctuary.resolved_revision"?ExpeditionValueV1.OfInteger(admission.ResolvedRevision)
                :key=="sanctuary.resolution_command_id"?ExpeditionValueV1.OfIdentity(resolution.Id)
                :throw new InvalidOperationException("Unbound response Sanctuary field.");
            var cause=resolving?resolution:source;
            facts.Add(new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.Retained,value,
                causes:cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)}));return true;
        }
    }
}
#endif
