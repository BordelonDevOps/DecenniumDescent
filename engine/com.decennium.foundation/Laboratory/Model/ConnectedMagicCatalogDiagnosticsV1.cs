#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool TryProjectMagicCatalogConstraintV1(Snapshot s,Authority observation,Command c,
            NativeCommandConstraintV1 origin,out ExpeditionConstraintCodeV1 code)
        {
            code=ExpeditionConstraintCodeV1.RequestUnavailable;
            if(origin==null)return false;
            bool Bound(string file,int line,string token)=>origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/"+file+".cs"
                &&origin.SourceLine==line&&origin.NativeCode==token;
            // Exact accepted origin408 / physical-tactical row110. A published
            // owned choice is sufficient; source recharge/use history is unrelated.
            if(c.Kind==CommandKind.UseIntimidatingPresence&&Bound("SharedFrightened",45,"TacticalChoicePending")) {
                string acting=ActingActor(s,out var decision,out var id);
                bool actorKnown=observation!=null&&observation.Controls(c.Actor)&&s.Actors.Any(x=>x.Id==c.Actor);
                bool choice=actorKnown&&observation.Controls(acting)&&!string.IsNullOrEmpty(id)
                    &&(decision==ExpeditionDecisionKind.Sanctuary||decision==ExpeditionDecisionKind.Knockout
                        ||decision==ExpeditionDecisionKind.Opportunity||decision==ExpeditionDecisionKind.Press
                        ||decision==ExpeditionDecisionKind.ManufacturingQuality);
                bool recovery=OwnPhysicalActorV1(s,observation,c.Actor)&&s.ConnectedClericLongRest
                    &&observation.Controls(Companion)&&s.ExpeditionStrainRecoveryOffers.Any(x=>x.Pending&&x.ActorId==Companion);
                if(choice||recovery)code=ExpeditionConstraintCodeV1.ChoicePending;
                return true;
            }
            // Exact accepted origin415 / physical-tactical row117 / correction3.
            // Recovery's own-use/current-recharge route is distinct from Cleric magic
            // and the trusted defender route, which has no observation grant.
            if(c.Kind==CommandKind.UseIntimidatingPresence&&Bound("SharedFrightened",56,"IntimidatingPresenceRecharging")) {
                if(OwnPresenceRouteV1(s,c,observation)&&s.ConnectedFrightened&&PostRecoveryProfile.Active(s)
                    &&s.FrightenedUses.Any(use=>use.ActorId==c.Actor&&use.SourceId==FrightenedProfile.SourceId
                        &&s.Receipts.Any(receipt=>receipt.Principal==observation.Principal
                            &&receipt.Id==use.CommandId&&receipt.Revision==use.Revision))
                    &&s.AbilityRecharges.Any(x=>x.ActorId==c.Actor&&x.AbilityId==FrightenedProfile.SourceId&&x.Remaining>0))
                    code=ExpeditionConstraintCodeV1.RechargeRequired;
                return true;
            }
            if(!MagicCatalogKindsV1.Contains(c.Kind))return false;
            bool progression=c.Kind==CommandKind.AwardCharacterMilestone||c.Kind==CommandKind.AdvanceCharacterLevel;
            bool own=OwnPhysicalActorV1(s,observation,c.Actor);
            // Accepted MAGIC_CARE_DENIAL_ORIGIN_MAPPING rows69-71. Repertoire
            // knowledge and selected profile capabilities are independently public;
            // these exact denials never create a casting or acquisition entitlement.
            if(origin.SourcePath=="engine/com.decennium.foundation/Runtime/Core/SpellRepertoireRecords.cs") {
                bool cast=c.Kind==CommandKind.CastKnownSpell&&origin.SourceLine==126&&origin.NativeCode=="OrdinarySpellcastingUnsupported";
                bool atomic=c.Kind==CommandKind.AcquireEarnedSpell&&origin.SourceLine==127&&origin.NativeCode=="EarnedSpellAcquisitionRequiresAdvancementTransaction";
                bool unselected=c.Kind==CommandKind.AcquireEarnedSpell&&origin.SourceLine==127&&origin.NativeCode=="ClericEarnedAdvancementUnavailable";
                if(cast||atomic||unselected) {
                    if(OwnRepertoireFactAccessV1(s,observation,c.Actor)
                        &&(cast&&!s.ConnectedClericCasting||atomic&&OwnSettlementFactAccessV1(s,observation,c.Actor)
                            ||unselected&&!s.ConnectedClericSettlement))
                        code=ExpeditionConstraintCodeV1.OperationNotSelected;
                    return true;
                }
            }
            // Accepted vocabulary mappings294/237/238. Permission precedes subject lookup.
            if(c.Kind==CommandKind.CastKnownSpell&&Bound("SharedSpellCasting",119,"SpellNotKnown")) {
                if(OwnRepertoireFactAccessV1(s,observation,c.Actor))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                return true;
            }
            if(c.Kind==CommandKind.CastKnownSpell&&Bound("SharedSpellCasting",128,"SpellFocusUnavailable")) {
                if(own&&c.SpellCast!=null&&PhysicalItemV1(s,observation,c.SpellCast.FocusItemId)!=null)
                    code=ExpeditionConstraintCodeV1.EquipmentRequired;
                return true;
            }
            if(c.Kind==CommandKind.CastKnownSpell&&Bound("SharedSpellCasting",133,"FocusedSpellBenefitUnavailable")) {
                // Input and the current owned stance can establish the failure independently.
                // A prior election's existence is not inferred from this rejection.
                if(own&&c.SpellCast!=null&&PhysicalItemV1(s,observation,c.SpellCast.FocusItemId)!=null
                    &&(c.SpellCast.SpellId!="sanctuary"||TestOnlyClubAttackPolicy.ActiveStance(s,c.Actor)?.Kind!=CombatStance.Focused))
                    code=ExpeditionConstraintCodeV1.EquipmentRequired;
                return true;
            }
            bool award=Bound("SharedClericSettlement",61,"MilestoneAlreadyAwarded")||Bound("SharedBishopEntry",55,"MilestoneAlreadyAwarded");
            bool consumed=Bound("SharedClericSettlement",67,"MilestoneAlreadyConsumed")||Bound("SharedBishopEntry",61,"MilestoneAlreadyConsumed");
            if(progression&&(Bound("SharedClericSettlement",58,"MilestoneObjectiveIncomplete")||Bound("SharedBishopEntry",52,"MilestoneObjectiveIncomplete")
                ||Bound("SharedClericSettlement",66,"MilestoneNotAvailable")||Bound("SharedBishopEntry",60,"MilestoneNotAvailable"))) {
                // The selected own objective and existence of its award are public independently.
                if(OwnAdvancementFactAccessV1(s,observation,c))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                return true;
            }
            if(award&&c.Kind==CommandKind.AwardCharacterMilestone||consumed&&c.Kind==CommandKind.AdvanceCharacterLevel) {
                var milestone=OwnAdvancementFactAccessV1(s,observation,c)?s.CharacterMilestones.SingleOrDefault(x=>x.ActorId==c.Actor&&x.MilestoneId==c.Target):null;
                if(milestone!=null) {
                    long revision=consumed?milestone.ConsumedRevision:milestone.AwardedRevision;
                    var receipt=OwnFactReceiptV1(s,observation,revision);
                    if(receipt!=null) {
                        var original=CommandHistory.Read(receipt);
                        if(original.Actor==c.Actor&&original.Target==c.Target&&original.Kind==c.Kind)code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                    }
                }
                return true;
            }
            if(c.Kind==CommandKind.UseDivineInvocation&&Bound("SharedDivineInvocation",33,"DivineInvocationNotOwned")
                ||c.Kind==CommandKind.UseHealingRite&&Bound("SharedRadiance",82,"RadianceNotOwned")) {
                if(OwnSettlementFactAccessV1(s,observation,c.Actor)&&OwnClericFactAccessV1(s,observation,c.Actor))
                    code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                return true;
            }
            if(c.Kind==CommandKind.UseHealingRite&&Bound("SharedResonance",132,"ActionAlreadySpent")
                ||(c.Kind==CommandKind.CastKnownSpell||c.Kind==CommandKind.GroundCastingStrain||c.Kind==CommandKind.FocusDetectedAura
                    ||c.Kind==CommandKind.UseDivineInvocation)&&Bound("SharedSpellCasting",98,"ActionAlreadySpent")
                ||c.Kind==CommandKind.UseConsecrate&&Bound("SharedConsecration",132,"ActionAlreadySpent")) {
                bool ledger=own&&(s.InventoryCombat&&s.Encounter.CurrentActor==c.Actor||ActingActor(s,out _,out _)==c.Actor);
                if(ledger&&s.WorldIntervals.Count(x=>x.ActorId==c.Actor)==1)code=ExpeditionConstraintCodeV1.AllowanceUnavailable;
                return true;
            }
            if(c.Kind==CommandKind.UseHealingRite&&Bound("SharedResonance",148,"InsufficientResonance")
                ||c.Kind==CommandKind.CastKnownSpell&&Bound("SharedSpellCasting",158,"InsufficientResonance")
                ||c.Kind==CommandKind.UseDivineInvocation&&Bound("SharedDivineInvocation",36,"InsufficientResonance")
                ||c.Kind==CommandKind.UseConsecrate&&Bound("SharedConsecration",144,"InsufficientResonance")) {
                if(OwnClericFactAccessV1(s,observation,c.Actor))code=ExpeditionConstraintCodeV1.OwnedResourceUnavailable;
                return true;
            }
            if(c.Kind==CommandKind.UseDivineInvocation&&Bound("SharedDivineInvocation",41,"DivineInvocationRecharging")) {
                if(OwnSettlementFactAccessV1(s,observation,c.Actor)&&s.BishopEntry!=null&&BishopProfile.Earned(s)
                    &&s.AbilityRecharges.Any(x=>x.ActorId==c.Actor&&x.AbilityId==BishopProfile.Invocation&&x.Remaining>0))
                    code=ExpeditionConstraintCodeV1.RechargeRequired;
                return true;
            }
            if(c.Kind==CommandKind.UseConsecrate&&Bound("SharedConsecration",136,"ConsecrateRecharging")) {
                if(OwnConsecrateFactsV1(s,observation,c.Actor)
                    &&s.AbilityRecharges.Any(x=>x.ActorId==c.Actor&&x.AbilityId==ConsecrationProfile.Consecrate&&x.Remaining>0))
                    code=ExpeditionConstraintCodeV1.RechargeRequired;
                return true;
            }
            if(c.Kind==CommandKind.UseDivineInvocation&&Bound("SharedDivineInvocation",38,"InsufficientConviction")) {
                if(OwnSettlementFactAccessV1(s,observation,c.Actor)&&s.ConnectedClericLongRest&&s.ConvictionBalance!=null)
                    code=ExpeditionConstraintCodeV1.OwnedResourceUnavailable;
                return true;
            }
            // Current context consumption is not a public field. Retained consumed-at-use
            // belongs to an earlier receipt and grants no current-origin disclosure.
            if(c.Kind==CommandKind.GroundCastingStrain&&Bound("SharedSpellCasting",369,"GroundingSettlementAlreadyConsumed"))return true;
            if(c.Kind==CommandKind.CastKnownSpell&&(Bound("SharedSpellCasting",193,"PurifyBatchLocationUnsupported")
                ||Bound("SharedSpellCasting",147,"SpellTargetUnavailable"))) {
                // A public lot/actor identity does not establish all native geometry or life predicates.
                // Preserve the truthful refusal without disclosing the protected cause or stage.
                return true;
            }
            return false;
        }
    }
}
#endif
