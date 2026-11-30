#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool DirectAttackFactsKindV1(CommandKind kind)
            =>kind==CommandKind.AttackClub||kind==CommandKind.AttackCreatureFeature;
        private static readonly ExpeditionConditionalObligationV1[] AttackObligationsV1 = {
            new ExpeditionConditionalObligationV1("attack.conditional_knockout",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativeAttackResolution,ExpeditionObligationConsequenceV1.MayRequireKnockoutChoice),
            new ExpeditionConditionalObligationV1("attack.conditional_press",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativePressInstruction,ExpeditionObligationConsequenceV1.MayArmOrReplacePress),
            new ExpeditionConditionalObligationV1("sanctuary.conditional_response",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativeSanctuaryGate,ExpeditionObligationConsequenceV1.MayRequireSanctuaryResponse)
        };
        private static bool AttackTargetVisibleV1(Snapshot s,Authority observation,string actor,string target)
        {
            if(observation==null||!s.Actors.Any(x=>x.Id==target))return false;
            return observation.Controls(target)||s.InventoryCombat&&s.Encounter.Order.Contains(actor)
                &&s.Encounter.Order.Contains(target)&&ObservationRules.CanSee(s,actor,target);
        }
        private static bool ProjectAttackFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            string key=definition.Key;
            bool sanctuary=key.StartsWith("sanctuary.",StringComparison.Ordinal);
            bool press=key.StartsWith("press.active.",StringComparison.Ordinal);
            if(!sanctuary&&!press&&!key.StartsWith("attack.",StringComparison.Ordinal))return false;
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            ExpeditionFactV1 Present(ExpeditionValueV1 value,ExpeditionFactAvailabilityV1 availability,CommandReceipt cause=null)
                =>new ExpeditionFactV1(definition,availability,value,causes:cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)});
            bool owned=observation!=null&&observation.Controls(c.Actor)&&s.Actors.Any(x=>x.Id==c.Actor);
            bool originalVisible=owned&&AttackTargetVisibleV1(s,observation,c.Actor,c.Target);
            bool independentResolvedTarget=key=="sanctuary.resolved_target_id";
            if(!owned||!originalVisible&&!independentResolvedTarget) {
                facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            if(sanctuary) {
                if(receipt==null){facts.Add(Absent(conflict||!originalVisible?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));return true;}
                var admission=s.SanctuaryAdmissions.SingleOrDefault(x=>x.SourceCommandId==receipt.Id&&x.SourceRevision==receipt.Revision);
                if(admission==null){facts.Add(Absent(originalVisible?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.Withheld));return true;}
                var expected=c.Kind==CommandKind.AttackClub?SanctuaryAttackSource.RegularMelee:SanctuaryAttackSource.RegularCreatureFeature;
                if(admission.ActorId!=c.Actor||admission.OriginalTargetId!=c.Target||admission.SourceFingerprint!=receipt.Fingerprint||admission.Source!=expected)
                    throw new InvalidOperationException("Sanctuary source differs from its exact accepted attack request.");
                if(key=="sanctuary.pending.current") {
                    facts.Add(Present(ExpeditionValueV1.OfBoolean(admission.Pending),ExpeditionFactAvailabilityV1.ObservedCurrent));return true;
                }
                bool resolving=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.ResolvingCommit;
                if(resolving&&admission.Pending){facts.Add(Absent(originalVisible?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.Withheld));return true;}
                var resolution=admission.Pending?null:s.Receipts.SingleOrDefault(x=>x.Principal==authority.Principal
                    &&x.Id==admission.ResolutionCauseId&&x.Revision==admission.ResolvedRevision);
                if(key=="sanctuary.resolution_command_id"&&resolution==null){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                if(key=="sanctuary.resolved_target_id") {
                    if(admission.ResolvedTargetId==""){facts.Add(Absent(originalVisible?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.Withheld));return true;}
                    if(!AttackTargetVisibleV1(s,observation,c.Actor,admission.ResolvedTargetId)){
                        facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
                    }
                }
                var value=key=="sanctuary.admission_id"?ExpeditionValueV1.OfIdentity(admission.Id)
                    :key=="sanctuary.actor_id"?ExpeditionValueV1.OfIdentity(admission.ActorId)
                    :key=="sanctuary.original_target_id"?ExpeditionValueV1.OfIdentity(admission.OriginalTargetId)
                    :key=="sanctuary.source_revision"?ExpeditionValueV1.OfInteger(admission.SourceRevision)
                    :key=="sanctuary.attack_source"?ExpeditionValueV1.OfSanctuarySource(admission.Source)
                    :key=="sanctuary.source_command_id"?ExpeditionValueV1.OfIdentity(receipt.Id)
                    :key=="sanctuary.resolution_status"?ExpeditionValueV1.OfSanctuaryStatus(admission.Status)
                    :key=="sanctuary.resolved_target_id"?ExpeditionValueV1.OfIdentity(admission.ResolvedTargetId)
                    :key=="sanctuary.resolved_revision"?ExpeditionValueV1.OfInteger(admission.ResolvedRevision)
                    :key=="sanctuary.resolution_command_id"?ExpeditionValueV1.OfIdentity(resolution.Id)
                    :throw new InvalidOperationException("Unbound Sanctuary field.");
                facts.Add(Present(value,ExpeditionFactAvailabilityV1.Retained,resolving?resolution:receipt));return true;
            }
            string weapon=c.Kind==CommandKind.AttackClub?c.Combat.WeaponId:c.Combat.FeatureId;
            bool sourceAllowed=c.Kind==CommandKind.AttackClub
                ?s.Clubs.Any(x=>x.Id==weapon&&observation.MayUseInventory(x.OwnerId)&&observation.Controls(x.CustodianId))
                :s.FerryWraith!=null&&c.Actor==FerryWraithProfile.Actor&&weapon==FerryWraithProfile.Feature;
            if(!press&&!sourceAllowed){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            if(receipt==null){facts.Add(Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));return true;}
            var attack=s.MeleeAttacks.SingleOrDefault(x=>x.Revision==receipt.Revision);
            if(attack==null) {
                var blocked=s.SanctuaryAdmissions.SingleOrDefault(x=>x.SourceCommandId==receipt.Id&&x.SourceRevision==receipt.Revision);
                var expected=c.Kind==CommandKind.AttackClub?SanctuaryAttackSource.RegularMelee:SanctuaryAttackSource.RegularCreatureFeature;
                if(blocked==null||blocked.ActorId!=c.Actor||blocked.OriginalTargetId!=c.Target
                    ||blocked.SourceFingerprint!=receipt.Fingerprint||blocked.Source!=expected)
                    throw new InvalidOperationException("Accepted attack lacks required native history or its exact Sanctuary block.");
                facts.Add(Absent());return true; // The original blocked request never becomes the later response attack.
            }
            var encounter=EncounterHistory.AtRevision(s,attack.Revision);
            if(attack.Id!="attack."+receipt.Revision.ToString(System.Globalization.CultureInfo.InvariantCulture)
                ||attack.AttackerId!=c.Actor||attack.TargetId!=c.Target||attack.WeaponId!=weapon||attack.Opportunity
                ||!EncounterHistory.MatchesTurn(encounter,attack.TurnOrdinal,c.Actor)
                ||c.Combat.TurnId!=encounter.Id+".turn."+attack.TurnOrdinal.ToString(System.Globalization.CultureInfo.InvariantCulture)
                ||attack.Instruction!=c.Combat.Knockout||attack.PressInstruction!=c.Combat.PressInstruction)
                throw new InvalidOperationException("Attack differs from its exact accepted source.");
            if(press) {
                var active=TestOnlyClubAttackPolicy.ActivePress(s,c.Actor);
                if(active==null||active.ArmedRevision!=attack.Revision||active.TargetId!=attack.TargetId){facts.Add(Absent());return true;}
                var value=key=="press.active.target_id.current"?ExpeditionValueV1.OfIdentity(active.TargetId)
                    :key=="press.active.armed_revision.current"?ExpeditionValueV1.OfInteger(active.ArmedRevision)
                    :ExpeditionValueV1.OfTime(active.ExpiresAt);
                facts.Add(Present(value,ExpeditionFactAvailabilityV1.ObservedCurrent));return true;
            }
            return ProjectRetainedAttackFactV1(facts,definition,s,attack,authority,receipt);
        }
        private static bool ProjectRetainedAttackFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,MeleeAttackRecord attack,Authority authority,CommandReceipt receipt)
        {
            string key=definition.Key;
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            ExpeditionFactV1 Present(ExpeditionValueV1 value,ExpeditionFactAvailabilityV1 availability,CommandReceipt cause=null)
                =>new ExpeditionFactV1(definition,availability,value,causes:cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)});
            if(key=="attack.pending.current") {
                facts.Add(Present(ExpeditionValueV1.OfBoolean(attack.Pending),ExpeditionFactAvailabilityV1.ObservedCurrent));return true;
            }
            bool resolved=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.ResolvingCommit;
            if(resolved&&attack.Pending||key=="attack.resolved_at.actual"){facts.Add(Absent());return true;}
            if(key=="attack.resolved_at.historical"){facts.Add(Absent(ExpeditionFactAvailabilityV1.NotRetained));return true;}
            var resolvingReceipt=resolved?s.Receipts.SingleOrDefault(x=>x.Principal==authority.Principal&&x.Revision==attack.ResolvedRevision):null;
            if(key=="attack.knockout_chosen") {
                if(attack.ResolvedRevision==attack.Revision){facts.Add(Absent());return true;}
                if(resolvingReceipt==null){facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                var response=CommandHistory.Read(resolvingReceipt);
                if(response.Kind!=CommandKind.ResolveKnockout||response.Target!=attack.Id||response.Actor!=attack.AttackerId||response.Combat==null)
                    throw new InvalidOperationException("Knockout choice lacks its exact resolving command.");
                facts.Add(Present(ExpeditionValueV1.OfBoolean(response.Combat.Choice),ExpeditionFactAvailabilityV1.Retained,resolvingReceipt));return true;
            }
            var retained=key=="attack.id"?ExpeditionValueV1.OfIdentity(attack.Id)
                :key=="attack.original_revision"?ExpeditionValueV1.OfInteger(attack.Revision)
                :key=="attack.original_turn_ordinal"?ExpeditionValueV1.OfInteger(attack.TurnOrdinal)
                :key=="attack.attacker_id"?ExpeditionValueV1.OfIdentity(attack.AttackerId)
                :key=="attack.target_id"?ExpeditionValueV1.OfIdentity(attack.TargetId)
                :key=="attack.weapon_or_feature_id"?ExpeditionValueV1.OfIdentity(attack.WeaponId)
                :key=="attack.at"?ExpeditionValueV1.OfTime(attack.At)
                :key=="attack.knockout_instruction"?ExpeditionValueV1.OfKnockoutInstruction(attack.Instruction)
                :key=="attack.press_instruction"?ExpeditionValueV1.OfPressInstruction(attack.PressInstruction)
                :key=="attack.opportunity"?ExpeditionValueV1.OfBoolean(attack.Opportunity)
                :key=="attack.hit"?ExpeditionValueV1.OfBoolean(attack.Attack.Hit)
                :key=="attack.critical"?ExpeditionValueV1.OfBoolean(attack.Attack.Critical)
                :key=="attack.incoming_damage.effective"?ExpeditionValueV1.OfInteger(attack.Damage.Total)
                :key=="attack.resolving_revision"?ExpeditionValueV1.OfInteger(attack.ResolvedRevision)
                :throw new InvalidOperationException("Unbound attack field.");
            facts.Add(Present(retained,ExpeditionFactAvailabilityV1.Retained,resolved?resolvingReceipt:receipt));return true;
        }
    }
}
#endif
