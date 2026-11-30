#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // The response's target is an attack identity, never an actor identity.
        // Receipt access establishes history entitlement; a supplied pending ID does not.
        private static MeleeAttackRecord KnockoutFactAttackV1(Snapshot s,Command c,Authority observation,
            Authority authority,CommandReceipt response)
        {
            if(observation==null||!observation.Controls(c.Actor))return null;
            var attack=s.MeleeAttacks.SingleOrDefault(x=>x.Id==c.Target&&x.AttackerId==c.Actor);
            if(response!=null&&(attack==null||attack.ResolvedRevision!=response.Revision||attack.Revision==response.Revision))
                throw new InvalidOperationException("Knockout response lacks its exact native attack resolution.");
            if(attack==null||OwnFactReceiptV1(s,authority,attack.Revision)==null&&response==null)return null;
            if(attack.Id!="attack."+attack.Revision.ToString(System.Globalization.CultureInfo.InvariantCulture)
                ||attack.Instruction!=AttackKnockoutMode.AskIfEligible)
                throw new InvalidOperationException("Knockout response differs from its original attack instruction.");
            return attack;
        }
        private static string KnockoutLifeSubjectV1(Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt response)
            =>KnockoutFactAttackV1(s,c,observation,authority,response)?.TargetId??"";

        private static bool OwnsTacticalFactLifeV1(Snapshot s,Command c,Authority observation,Authority authority)
        {
            if(observation==null)return false;
            if(c.Kind!=CommandKind.ResolveKnockout&&!ResponseFactsKindV1(c.Kind))return observation.Controls(c.Target);
            try {
                var response=s.Receipts.SingleOrDefault(x=>x.Principal==authority.Principal&&x.Id==c.Id
                    &&x.Fingerprint==c.Fingerprint);
                string subject=ResponseFactsKindV1(c.Kind)?ResponseLifeSubjectV1(s,c,observation,authority,response)
                    :KnockoutLifeSubjectV1(s,c,observation,authority,response);
                return subject!=""&&observation.Controls(subject);
            } catch(Exception) {return false;}
        }
        private static bool ProjectKnockoutFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt response,bool conflict)
        {
            if(c.Kind!=CommandKind.ResolveKnockout)return false;
            string key=definition.Key;
            bool attackField=key.StartsWith("attack.",StringComparison.Ordinal);
            bool movement=key.StartsWith("move.",StringComparison.Ordinal)||key.StartsWith("press.",StringComparison.Ordinal);
            bool sanctuary=key.StartsWith("sanctuary.",StringComparison.Ordinal);
            if(!attackField&&!movement&&!sanctuary)return false;
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            ExpeditionFactV1 Present(ExpeditionValueV1 value,ExpeditionFactAvailabilityV1 availability,CommandReceipt cause=null)
                =>new ExpeditionFactV1(definition,availability,value,causes:cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)});
            var attack=KnockoutFactAttackV1(s,c,observation,authority,response);
            if(attack==null){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            if(attackField) {
                bool source=s.Clubs.Any(x=>x.Id==attack.WeaponId&&observation.MayUseInventory(x.OwnerId)&&observation.Controls(x.CustodianId))
                    ||s.FerryWraith!=null&&attack.AttackerId==FerryWraithProfile.Actor&&attack.WeaponId==FerryWraithProfile.Feature;
                if(!source||!AttackTargetVisibleV1(s,observation,c.Actor,attack.TargetId)) {
                    facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
                }
                return ProjectRetainedAttackFactV1(facts,definition,s,attack,authority,OwnFactReceiptV1(s,authority,attack.Revision));
            }
            // This private join is used only to identify a native dependency. It never
            // grants access to the originating principal's command identity or payload.
            var origin=s.Receipts.SingleOrDefault(x=>x.Revision==attack.Revision);
            if(origin==null)throw new InvalidOperationException("Attack lacks its native originating receipt.");
            var original=CommandHistory.Read(origin);
            if(original.Actor!=attack.AttackerId)throw new InvalidOperationException("Attack origin actor differs.");
            if(movement) {
                if(!AttackTargetVisibleV1(s,observation,c.Actor,attack.TargetId)) {
                    facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
                }
                TacticalMoveRecord move=null;
                if(attack.Opportunity) {
                    if(original.Kind!=CommandKind.RespondOpportunityAttack||original.Combat==null||!original.Combat.Choice)
                        throw new InvalidOperationException("Opportunity attack lacks its native response link.");
                    move=s.TacticalMoves.SingleOrDefault(x=>x.Id==original.Target&&x.ActorId==attack.TargetId);
                    if(move==null)throw new InvalidOperationException("Opportunity response lacks its exact provoking move.");
                }
                if(move==null&&!key.StartsWith("press.",StringComparison.Ordinal)){facts.Add(Absent());return true;}
                return ProjectRetainedMovementFactV1(facts,definition,s,c,observation,authority,response??(origin.Principal==authority.Principal?origin:null),move,null);
            }
            // A KO choice is not itself entitlement to its earlier Sanctuary admission.
            // The original block or retarget response must independently be this caller's.
            var admission=s.SanctuaryAdmissions.SingleOrDefault(x=>x.ResolvedRevision==attack.Revision
                &&x.ResolutionCauseId==origin.Id&&x.ActorId==attack.AttackerId&&x.ResolvedTargetId==attack.TargetId);
            if(admission==null){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            var sourceReceipt=s.Receipts.SingleOrDefault(x=>x.Principal==authority.Principal&&x.Id==admission.SourceCommandId&&x.Revision==admission.SourceRevision);
            var resolvingReceipt=origin.Principal==authority.Principal?origin:null;
            if(sourceReceipt==null&&resolvingReceipt==null){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            if(original.Kind!=CommandKind.RespondSanctuary||original.Target!=admission.Id||admission.Pending)
                throw new InvalidOperationException("Retarget attack lacks its exact Sanctuary resolution.");
            string subject=key=="sanctuary.resolved_target_id"?admission.ResolvedTargetId:admission.OriginalTargetId;
            if(!AttackTargetVisibleV1(s,observation,c.Actor,subject)) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            if(key=="sanctuary.source_command_id"&&sourceReceipt==null||key=="sanctuary.resolution_command_id"&&resolvingReceipt==null) {
                facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            if(key=="sanctuary.pending.current") {facts.Add(Present(ExpeditionValueV1.OfBoolean(false),ExpeditionFactAvailabilityV1.ObservedCurrent));return true;}
            var value=key=="sanctuary.admission_id"?ExpeditionValueV1.OfIdentity(admission.Id)
                :key=="sanctuary.actor_id"?ExpeditionValueV1.OfIdentity(admission.ActorId)
                :key=="sanctuary.original_target_id"?ExpeditionValueV1.OfIdentity(admission.OriginalTargetId)
                :key=="sanctuary.source_revision"?ExpeditionValueV1.OfInteger(admission.SourceRevision)
                :key=="sanctuary.attack_source"?ExpeditionValueV1.OfSanctuarySource(admission.Source)
                :key=="sanctuary.source_command_id"?ExpeditionValueV1.OfIdentity(sourceReceipt.Id)
                :key=="sanctuary.resolution_status"?ExpeditionValueV1.OfSanctuaryStatus(admission.Status)
                :key=="sanctuary.resolved_target_id"?ExpeditionValueV1.OfIdentity(admission.ResolvedTargetId)
                :key=="sanctuary.resolved_revision"?ExpeditionValueV1.OfInteger(admission.ResolvedRevision)
                :key=="sanctuary.resolution_command_id"?ExpeditionValueV1.OfIdentity(resolvingReceipt.Id)
                :throw new InvalidOperationException("Unbound knockout Sanctuary field.");
            facts.Add(Present(value,ExpeditionFactAvailabilityV1.Retained,
                definition.TemporalMeaning==ExpeditionTemporalMeaningV1.ResolvingCommit?resolvingReceipt:sourceReceipt));return true;
        }
    }
}
#endif
