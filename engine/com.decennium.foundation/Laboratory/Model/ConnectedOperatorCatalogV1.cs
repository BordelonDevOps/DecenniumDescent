#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static ExpeditionParameterDomainV1 OperatorIntegerDomainV1(string path,int minimum,int maximum)
            =>new ExpeditionParameterDomainV1(path,ExpeditionValueKindV1.Integer,ExpeditionParameterRequirementV1.Required,
                minimum==maximum?ExpeditionDomainKindV1.FiniteComplete:ExpeditionDomainKindV1.Constrained,
                alternatives:minimum==maximum?new[]{ExpeditionValueV1.OfInteger(minimum)}:null,
                lower:minimum!=maximum?ExpeditionValueV1.OfInteger(minimum):null,
                upper:minimum!=maximum?ExpeditionValueV1.OfInteger(maximum):null,
                width:ExpeditionIntegerWidthV1.Int32,constraints:minimum==maximum?null:new[]{"operator.clock.exact-positive-int32-ratio"});

        /// <summary>Trusted operator descriptions. A current turn token is permitted by
        /// the selected close route; it supplies no party or pending-choice observation.
        /// Illustrative requests are pure assessments, not reservations or dispatch.</summary>
        public ExpeditionCommandCatalogV1 DescribeSessionCommandsV1(long expectedObservationRevision)
        {
            lock(gate) {
                var state=simulation.Capture();
                string profile=state.BishopEntry!=null?"TEST_ONLY.bishop-entry-v1"
                    :state.PostRecoveryEncounter!=null?"TEST_ONLY.post-recovery-encounter-v1":Profile;
                if(expectedObservationRevision!=state.Revision)
                    return new ExpeditionCommandCatalogV1(state.Revision,profile,Hero,ExpeditionCatalogDispositionV1.StaleObservation,
                        diagnostic:new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation));
                // Construction and token selection occur within the established owning
                // read. Assessment follows after that scope ends, under this same gate.
                bool read=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    var ids=new ConnectedCommandExampleIdsV1(current.Receipts,SessionPrincipal);
                    var result=new List<Command[]>();
                    var recipes=new[]{new Command("hc1.temporary",Hero,current.Revision,CommandKind.AdvanceClock,x:1,y:1),
                        new Command("hc1.temporary",Hero,current.Revision,CommandKind.AdvanceClock,x:1,y:2),
                        new Command("hc1.temporary",Hero,current.Revision,CommandKind.AdvanceClock,x:6,y:1)};
                    Array.Sort(recipes,CommandCanonicalOrderV1.Compare);
                    result.Add(recipes.Select((c,i)=>new Command(ids.Allocate(current.Revision,c.Kind,0,i),Hero,current.Revision,c.Kind,x:c.X,y:c.Y)).ToArray());
                    result.Add(current.InventoryCombat&&current.Encounter!=null&&!string.IsNullOrEmpty(current.Encounter.CurrentTurnId)
                        ?new[]{new Command(ids.Allocate(current.Revision,CommandKind.EndFixedEncounter,0,0),Hero,
                            current.Revision,CommandKind.EndFixedEncounter,current.Encounter.CurrentTurnId)}:Array.Empty<Command>());
                    return result;
                },out List<Command[]> candidates);
                if(!read)return new ExpeditionCommandCatalogV1(state.Revision,profile,Hero,ExpeditionCatalogDispositionV1.ProjectionUnavailable,
                    diagnostic:new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.ProjectionUnavailable,ExpeditionDiagnosticStageV1.Projection));
                var operations=new List<ExpeditionCommandDescriptionV1>();
                foreach(var kind in new[]{CommandKind.AdvanceClock,CommandKind.EndFixedEncounter}) {
                    bool clock=kind==CommandKind.AdvanceClock;
                    var commands=candidates[clock?0:1];
                    var parameters=new List<ExpeditionParameterDomainV1> {
                        new ExpeditionParameterDomainV1("Command.Id",ExpeditionValueKindV1.Identity,ExpeditionParameterRequirementV1.Required,
                            ExpeditionDomainKindV1.Constrained,constraints:new[]{"Command.Id.native-ascii-1-through-96","Command.Id.principal-scoped-retry"}),
                        new ExpeditionParameterDomainV1("Command.Actor",ExpeditionValueKindV1.Identity,ExpeditionParameterRequirementV1.Required,
                            ExpeditionDomainKindV1.FiniteComplete,new[]{ExpeditionValueV1.OfIdentity(Hero)}),
                        new ExpeditionParameterDomainV1("Command.ExpectedRevision",ExpeditionValueKindV1.Integer,ExpeditionParameterRequirementV1.Required,
                            ExpeditionDomainKindV1.Constrained,examples:new[]{ExpeditionValueV1.OfInteger(state.Revision)},
                            width:ExpeditionIntegerWidthV1.Int64,constraints:new[]{"Command.ExpectedRevision.fresh-current-or-original-exact-retry"}),
                        new ExpeditionParameterDomainV1("Command.Kind",ExpeditionValueKindV1.Code,ExpeditionParameterRequirementV1.Required,
                            ExpeditionDomainKindV1.FiniteComplete,new[]{ExpeditionValueV1.OfCommandKindV1(kind)},codeFamily:nameof(CommandKind)),
                        new ExpeditionParameterDomainV1("Command.Target",ExpeditionValueKindV1.Identity,ExpeditionParameterRequirementV1.Required,
                            ExpeditionDomainKindV1.FiniteComplete,clock?new[]{ExpeditionValueV1.OfParameterIdentityV1("")}
                                :commands.Select(c=>ExpeditionValueV1.OfIdentity(c.Target))),
                        OperatorIntegerDomainV1("Command.X",clock?1:0,clock?int.MaxValue:0),
                        OperatorIntegerDomainV1("Command.Y",clock?1:0,clock?int.MaxValue:0)
                    };
                    var examples=commands.Select((c,i)=>new ExpeditionCommandExampleV1(i,c,AssessSessionCommandV1(c,state.Revision))).ToArray();
                    operations.Add(new ExpeditionCommandDescriptionV1(kind,clock?"operator.clock":"operator.end-fixed",0,
                        ExpeditionDispatchRouteV1.SessionOperator,ExpeditionOperationSupportV1.Selected,parameters,
                        clock?new[]{new ExpeditionCostDescriptionV1("clock.requested-duration",ExpeditionCostKindV1.RequestedElapsedTime,
                            parameters:new[]{"Command.X","Command.Y"})}
                            :new[]{new ExpeditionCostDescriptionV1("exit.outgoing-turn-boundary",ExpeditionCostKindV1.OutgoingTurnBoundary)},
                        clock?ClockObligationsV1:CloseObligationsV1,
                        new[]{new ExpeditionPublicSourceV1(profile,ExpeditionSourceStatusV1.ExplicitFixture)},
                        clock?ExpeditionDomainKindV1.IllustrativeOnly:ExpeditionDomainKindV1.FiniteComplete,examples,
                        new[]{"Command.Combat","Command.Inventory","Command.IntimidatingPresence","Command.Guidance","Command.SanctuaryResponse"}));
                }
                return new ExpeditionCommandCatalogV1(state.Revision,profile,Hero,ExpeditionCatalogDispositionV1.Available,operations);
            }
        }
    }
}
#endif
