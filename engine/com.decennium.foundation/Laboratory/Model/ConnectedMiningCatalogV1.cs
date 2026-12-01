#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private List<CommandDescriptionDraftV1> BuildMiningCatalogDraftsV1(Snapshot s,ExpeditionSeat seat,string actor,
            Authority grant,CommandKind[] selected,ConnectedCommandExampleIdsV1 ids)
        {
            var result=new List<CommandDescriptionDraftV1>();
            bool own=seat==ExpeditionSeat.Player&&Party.Contains(actor)&&OwnPhysicalActorV1(s,grant,actor);
            var mining=own?MiningParameters(s,grant):null;
            var targets=mining==null?Array.Empty<string>():new[]{mining.DepositId};
            var categories=mining?.CategoryIds.ToArray()??Array.Empty<string>();
            var units=mining?.Units.ToArray()??Array.Empty<ExpeditionMiningUnitView>();
            var parameters=new List<ExpeditionParameterDomainV1>{
                CatalogIdentityV1("Command.MiningSelection.DepositVersionId",mining==null?Array.Empty<string>():new[]{mining.VersionId}),
                new ExpeditionParameterDomainV1("Command.MiningSelection.CategoryIds",ExpeditionValueKindV1.Identity,
                    ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.Constrained,examples:categories.Select(ExpeditionValueV1.OfParameterIdentityV1),
                    cardinality:ExpeditionCardinalityV1.List,constraints:new[]{"mining.nonempty-distinct-category-set-maximum-64","mining.canonical-ordinal-category-order","mining.combined-native-selection-text-maximum-400"}),
                CatalogCodesV1("Command.MiningSelection.Ability",nameof(MiningAbilityChoice),new[]{MiningAbilityChoice.Strength,MiningAbilityChoice.Wisdom}.Select(ExpeditionValueV1.OfMiningAbilityChoice),ExpeditionParameterRequirementV1.Required),
                new ExpeditionParameterDomainV1("Command.MiningSelection.Hurried",ExpeditionValueKindV1.Boolean,ExpeditionParameterRequirementV1.Optional,
                    ExpeditionDomainKindV1.FiniteComplete,new[]{ExpeditionValueV1.OfBoolean(false),ExpeditionValueV1.OfBoolean(true)}),
                new ExpeditionParameterDomainV1("Command.MiningSelection.AssistantId",ExpeditionValueKindV1.Identity,ExpeditionParameterRequirementV1.Optional,ExpeditionDomainKindV1.FiniteComplete,new[]{ExpeditionValueV1.OfParameterIdentityV1("")})};
            foreach(string field in new[]{"FailureVictimPreference","CriticalRecoveryPreference"})
                parameters.Add(new ExpeditionParameterDomainV1("Command.MiningSelection."+field,ExpeditionValueKindV1.Identity,
                    ExpeditionParameterRequirementV1.Optional,ExpeditionDomainKindV1.Constrained,
                    examples:new[]{""}.Concat(units.Select(u=>u.Id).OrderBy(id=>id,StringComparer.Ordinal)).Select(ExpeditionValueV1.OfParameterIdentityV1),
                    constraints:new[]{"mining.nonempty-preference-must-belong-to-selected-category","mining.preference-is-input-not-private-rank-or-damage","mining.combined-native-selection-text-maximum-400"}));
            var recipes=new List<Command>();
            // Keep the accepted producer gate. History count itself is never disclosed.
            if(mining!=null&&s.MiningAttempts.Length==0) {
                var sets=categories.Select(id=>new[]{id}).ToList();if(categories.Length>1)sets.Add(categories);
                foreach(var set in sets)foreach(var ability in new[]{MiningAbilityChoice.Strength,MiningAbilityChoice.Wisdom})foreach(bool hurry in new[]{false,true}) {
                    var preferences=new List<(string failure,string recovery)>{("","")};
                    foreach(var unit in units.Where(u=>set.Contains(u.CategoryId)).OrderBy(u=>u.Id,StringComparer.Ordinal)) {
                        preferences.Add((unit.Id,""));preferences.Add(("",unit.Id));
                    }
                    foreach(var preference in preferences) {
                        // Exact constructor bound; no native eligibility, private ranking, roll or work query.
                        if(mining.VersionId.Length+string.Join(",",set).Length+preference.failure.Length+preference.recovery.Length>400)continue;
                        recipes.Add(new Command("hc1.temporary",actor,s.Revision,CommandKind.StartMining,mining.DepositId,
                            miningSelection:new MiningSelectionRequest(mining.VersionId,set,ability,hurry,preference.failure,preference.recovery)));
                    }
                }
            }
            var costs=new List<ExpeditionCostDescriptionV1>{WorkZeroV1(),new ExpeditionCostDescriptionV1("mining.whole-selected-units",
                ExpeditionCostKindV1.ReservedInventory,ExpeditionCostTriggerV1.NativeWorkReservation,null,"Command.Target","Command.MiningSelection.CategoryIds")};
            // M_LOCAL discloses unit identity/category/status, not raw pre-claim MassPounds.
            // Keep the whole-unit reservation symbolic until an independently authorized claim exists.
            if(categories.Length>0)costs.Add(new ExpeditionCostDescriptionV1("mining.duration",ExpeditionCostKindV1.ReservedWorkDuration,
                ExpeditionCostTriggerV1.NativeWorkReservation,ExpeditionCostFormulaV1.MiningSelectedCategoryDuration,
                new[]{ExpeditionValueV1.OfInteger(categories.Length)},"Command.MiningSelection.CategoryIds","Command.MiningSelection.Hurried"));
            var completion=new[]{WorkObligationV1("mining.commit-and-check",ExpeditionObligationConditionV1.NativeMiningWork,
                ExpeditionObligationConsequenceV1.MiningWholeSelectedUnitsAndCheck)};
            if(selected.Contains(CommandKind.StartMining))result.Add(WorkDraftV1(s,actor,ids,CommandKind.StartMining,"mining.start",0,targets,recipes,costs,completion,
                extra:parameters,payload:"Command.MiningSelection",exampleCosts:c=>costs.Where(cost=>cost.Formula==ExpeditionCostFormulaV1.None)
                    .Append(WorkDurationV1("mining.duration",new RuleTime(MiningExtractionRules.DurationSeconds(categories.Length,c.MiningSelection.CategoryIds.Length,c.MiningSelection.Hurried)))).ToArray()));
            foreach(var kind in new[]{CommandKind.PauseMining,CommandKind.ResumeMining}) {
                if(!selected.Contains(kind))continue;
                var statuses=kind==CommandKind.PauseMining?new[]{MiningAttemptStatus.Working}:new[]{MiningAttemptStatus.Paused,MiningAttemptStatus.AwaitingCheck};
                for(int n=0;n<statuses.Length;n++) {
                    var status=statuses[n];var jobs=own?s.MiningAttempts.Where(j=>j.WorkerId==actor&&j.Status==status).OrderBy(j=>j.Id,StringComparer.Ordinal).ToArray():Array.Empty<MiningAttemptRecord>();
                    var known=new List<ExpeditionCostDescriptionV1>{WorkZeroV1()};
                    if(kind==CommandKind.ResumeMining&&status==MiningAttemptStatus.Paused)known.AddRange(jobs.Select(j=>WorkDurationV1("mining.remaining."+j.Id,
                        CampGreens.Subtract(new RuleTime(j.DurationSeconds),j.WorkDone),j.Id)));
                    var obligations=new List<ExpeditionConditionalObligationV1>(completion);
                    obligations.Add(WorkObligationV1("mining.retained-selection",ExpeditionObligationConditionV1.NativeMiningWork,ExpeditionObligationConsequenceV1.RetainWorkAndOriginalSelection));
                    if(kind==CommandKind.PauseMining)obligations.Add(WorkObligationV1("mining.release-worker",ExpeditionObligationConditionV1.NativeMiningWork,ExpeditionObligationConsequenceV1.CancelFutureWorkerBooking));
                    result.Add(WorkDraftV1(s,actor,ids,kind,"mining."+(kind==CommandKind.PauseMining?"pause":"resume")+"."+status.ToString().ToLowerInvariant(),n,
                        jobs.Select(j=>j.Id),jobs.Select(j=>new Command("hc1.temporary",actor,s.Revision,kind,j.Id)),known,obligations));
                }
            }
            return result;
        }
    }
}
#endif
