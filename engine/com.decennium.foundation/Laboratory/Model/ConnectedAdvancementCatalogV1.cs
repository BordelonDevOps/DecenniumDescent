#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static void AddAdvancementCatalogDraftsV1(List<CommandDescriptionDraftV1> result,Snapshot s,
            ExpeditionSeat seat,string actor,Authority observation,CommandKind[] selected,ConnectedCommandExampleIdsV1 ids)
        {
            bool own=seat==ExpeditionSeat.Player&&OwnSettlementFactAccessV1(s,observation,actor);
            var milestones=new List<string>();
            // This is the same command-specific award override used by submission.
            // Merely enumerating its selected declarations never awards a milestone.
            bool awardGrant=own&&(observation.CanModifyWorld||s.ConnectedClericSettlement||s.BishopEntry!=null);
            if(awardGrant&&s.ClericMilestone!=null)milestones.Add(s.ClericMilestone.MilestoneId);
            if(awardGrant&&s.BishopEntry!=null)milestones.Add(BishopProfile.Milestone);
            if(selected.Contains(CommandKind.AwardCharacterMilestone))result.Add(MagicDraftV1(s,actor,ids,
                CommandKind.AwardCharacterMilestone,"AwardCharacterMilestone.native",0,milestones,
                milestones.Select(t=>new Command("hc1.temporary",actor,s.Revision,CommandKind.AwardCharacterMilestone,t)),
                obligations:new[]{MagicObligationV1("milestone.actual-objective",ExpeditionObligationConsequenceV1.DeclarationRequiresActualObjectiveBeforeAward)}));
            if(!selected.Contains(CommandKind.AdvanceCharacterLevel))return;
            for(int ordinal=0;ordinal<2;ordinal++) {
                bool bishop=ordinal==1,profile=bishop?s.BishopEntry!=null:s.ConnectedClericSettlement&&s.ClericMilestone!=null;
                var features=(bishop?BishopProfile.SelectedCards:ClericSettlementProfile.SelectedCards).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
                string target=bishop?BishopProfile.Milestone:ClericMilestoneDeclaration.FixedId;
                var request=new CharacterAdvancementRequest(features,bishop?"":ClericSettlementProfile.Radiance,
                    bishop?BishopProfile.Dispel:ClericRepertoireProfile.FutureChoice);
                var parameters=new List<ExpeditionParameterDomainV1>{
                    MagicIdentityListV1("Command.Advancement.FeatureIds",features,"advancement.exact-selected-feature-array"),
                    CatalogIdentityV1("Command.Advancement.InvocationPath",new[]{request.InvocationPath}),
                    CatalogIdentityV1("Command.Advancement.EarnedSpell",new[]{request.EarnedSpell}),
                    new ExpeditionParameterDomainV1("Command.Advancement.AsiAbilityIncreases",ExpeditionValueKindV1.Code,
                        ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.FiniteComplete,
                        codeFamily:nameof(CharacterAbility),cardinality:ExpeditionCardinalityV1.List,constraints:new[]{"advancement.exact-empty-array"}),
                    CatalogIdentityV1("Command.Advancement.FeatId",new[]{""}),
                    MagicBooleanV1("Command.Advancement.UsesClericSettlementReceipt",new[]{true},callerSettable:false),
                    MagicBooleanV1("Command.Advancement.UsesLegacyPairReceipt",new[]{false},callerSettable:false),
                    new ExpeditionParameterDomainV1("Command.Advancement.FeatureOne",ExpeditionValueKindV1.Identity,
                        ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.FiniteComplete,
                        new[]{ExpeditionValueV1.OfParameterIdentityV1(request.FeatureOne)},callerSettable:false),
                    new ExpeditionParameterDomainV1("Command.Advancement.FeatureTwo",ExpeditionValueKindV1.Identity,
                        ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.FiniteComplete,
                        new[]{ExpeditionValueV1.OfParameterIdentityV1(request.FeatureTwo)},callerSettable:false)};
                result.Add(MagicDraftV1(s,actor,ids,CommandKind.AdvanceCharacterLevel,bishop?"advance.bishop3":"advance.cleric2",ordinal,
                    own&&profile?new[]{target}:Array.Empty<string>(),own&&profile?new[]{new Command("hc1.temporary",actor,s.Revision,
                        CommandKind.AdvanceCharacterLevel,target,advancement:request)}:Array.Empty<Command>(),parameters,
                    obligations:new[]{MagicObligationV1("advancement.atomic-earned-grants",ExpeditionObligationConsequenceV1.AtomicAdvancementDoesNotRefillCurrentHealthOrFunding)},
                    payload:"Command.Advancement",support:profile?ExpeditionOperationSupportV1.Selected:ExpeditionOperationSupportV1.NotSelected));
            }
        }

        private static void AddInvocationAndConsecrateCatalogV1(List<CommandDescriptionDraftV1> result,Snapshot s,
            ExpeditionSeat seat,string actor,Authority observation,CommandKind[] selected,ConnectedCommandExampleIdsV1 ids)
        {
            bool own=seat==ExpeditionSeat.Player&&actor==Companion&&OwnPhysicalActorV1(s,observation,actor);
            if(selected.Contains(CommandKind.UseDivineInvocation)) {
                bool profile=s.BishopEntry!=null;
                var targets=own&&profile?Party.Where(t=>observation.Controls(t)&&s.Actors.Any(a=>a.Id==t))
                    .OrderBy(t=>t,StringComparer.Ordinal).ToArray():Array.Empty<string>();
                var examples=new List<Command>();
                for(int mask=1;mask<(1<<targets.Length);mask++) {
                    var subset=targets.Where((t,i)=>(mask&(1<<i))!=0).ToArray();
                    if(subset.Length>3)continue;
                    examples.Add(new Command("hc1.temporary",actor,s.Revision,CommandKind.UseDivineInvocation,
                        divineInvocation:new DivineInvocationRequest(subset)));
                    foreach(var cure in new[]{RadianceCurePreference.Frightened,RadianceCurePreference.Poisoned})
                        foreach(var target in subset)examples.Add(new Command("hc1.temporary",actor,s.Revision,CommandKind.UseDivineInvocation,
                            divineInvocation:new DivineInvocationRequest(subset,target,cure)));
                }
                var parameters=new[]{MagicIdentityListV1("Command.DivineInvocation.TargetIds",targets,
                        "invocation.one-to-three-distinct-controlled-recipients","invocation.canonical-ordinal-subset"),
                    CatalogIdentityV1("Command.DivineInvocation.CureTargetId",new[]{""}.Concat(targets)),
                    new ExpeditionParameterDomainV1("Command.DivineInvocation.CurePreference",ExpeditionValueKindV1.Code,
                        ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.FiniteComplete,
                        new[]{RadianceCurePreference.None,RadianceCurePreference.Frightened,RadianceCurePreference.Poisoned}.Select(ExpeditionValueV1.OfRadianceCurePreference),
                        codeFamily:nameof(RadianceCurePreference),constraints:new[]{"invocation.none-requires-empty-cure-target-otherwise-one-subset-member"})};
                result.Add(MagicDraftV1(s,actor,ids,CommandKind.UseDivineInvocation,"UseDivineInvocation.native",0,
                    own&&profile?new[]{""}:Array.Empty<string>(),examples,parameters,MagicCostsV1(3,2),
                    new[]{MagicObligationV1("invocation.single-payment-and-roll",ExpeditionObligationConsequenceV1.InvocationPaysOnceAndSharesOneHealingRoll),
                        MagicObligationV1("invocation.native-cure",ExpeditionObligationConsequenceV1.NativeHealingCapsAndElectedCureRemainIndependent),
                        MagicObligationV1("invocation.owner-cadence",ExpeditionObligationConsequenceV1.RechargeRequiresThreeActualOwnStarts)},
                    "Command.DivineInvocation",support:profile?ExpeditionOperationSupportV1.Selected:ExpeditionOperationSupportV1.NotSelected,
                    idConstraints:new[]{"invocation.elected-cure-command-id-derived-cure-and-sync-must-be-native-valid-ids"}));
            }
            if(selected.Contains(CommandKind.UseConsecrate)) {
                bool profile=s.Consecration!=null;var record=own&&profile?s.Actors.Single(a=>a.Id==actor):null;
                var examples=record!=null&&ConsecrationRules.PerceivesCenter(s,actor,record.X,record.Y)
                    ?new[]{new Command("hc1.temporary",actor,s.Revision,CommandKind.UseConsecrate,
                        consecrate:new ConsecrateRequest(record.X,record.Y))}:Array.Empty<Command>();
                var parameters=new[]{"X","Y"}.Select(axis=>new ExpeditionParameterDomainV1("Command.GetConsecrateRequest()."+axis,
                    ExpeditionValueKindV1.Integer,ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.Constrained,
                    lower:ExpeditionValueV1.OfInteger(int.MinValue),upper:ExpeditionValueV1.OfInteger(int.MaxValue),width:ExpeditionIntegerWidthV1.Int32,
                    constraints:new[]{"consecrate.current-supported-perceived-anchor","consecrate.chebyshev-at-most-six-using-long-differences",
                        "consecrate.current-native-line-of-effect"}));
                result.Add(MagicDraftV1(s,actor,ids,CommandKind.UseConsecrate,"UseConsecrate.native",0,
                    own&&profile?new[]{""}:Array.Empty<string>(),examples,parameters,MagicCostsV1(2),
                    new[]{MagicObligationV1("consecrate.zone-lifecycle",ExpeditionObligationConsequenceV1.ZoneExpiryReplacementAndContributionsRequireNativeSourceAndGeometry),
                        MagicObligationV1("consecrate.owner-cadence",ExpeditionObligationConsequenceV1.RechargeRequiresThreeActualOwnStarts)},
                    "Command.GetConsecrateRequest()",support:profile?ExpeditionOperationSupportV1.Selected:ExpeditionOperationSupportV1.NotSelected));
            }
        }
    }
}
#endif
