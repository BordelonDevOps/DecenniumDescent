#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        public ExpeditionDiscoveryV1 DiscoverCommandsV1(ExpeditionSeat seat,string actor,long expectedObservationRevision)
        {
            lock(gate) {
                var catalog=DescribeCommandsV1(seat,actor,expectedObservationRevision);
                var examples=new List<ExpeditionCommandExampleV1>();var associations=new List<List<ExpeditionDiscoveryRecipeV1>>();
                var indices=new SortedDictionary<Command,int>(Comparer<Command>.Create(CommandCanonicalOrderV1.Compare));
                // Preserve numeric kind/fixed variant order and first canonical occurrence.
                // Only the existing Core comparator sees fingerprints; no alternate serializer.
                foreach(var description in catalog.Operations)foreach(var example in description.Examples) {
                    if(!indices.TryGetValue(example.Command,out int index)) {
                        index=examples.Count;indices.Add(example.Command,index);examples.Add(example);
                        associations.Add(new List<ExpeditionDiscoveryRecipeV1>());
                    }
                    associations[index].Add(new ExpeditionDiscoveryRecipeV1(description,example));
                }
                return new ExpeditionDiscoveryV1(catalog,examples.Select((e,i)=>new ExpeditionDiscoveredCommandV1(e,associations[i])));
            }
        }
        private static bool PendingResponseKindV1(CommandKind kind)=>kind==CommandKind.RespondSanctuary
            ||kind==CommandKind.ResolveKnockout||kind==CommandKind.RespondOpportunityAttack||kind==CommandKind.RespondPress
            ||kind==CommandKind.ResolveManufacturingQuality||kind==CommandKind.ResolveExpeditionStrainRecovery;

        public ExpeditionChoiceCatalogV1 DescribeChoicesV1(ExpeditionSeat seat,string actor,long expectedObservationRevision)
        {
            lock(gate) {
                var catalog=DescribeCommandsV1(seat,actor,expectedObservationRevision);
                return BuildChoiceCatalogV1(catalog,seat,defender:false);
            }
        }
        public ExpeditionChoiceCatalogV1 DescribeDefenderChoicesV1(Authority grant,long expectedObservationRevision)
        {
            lock(gate) {
                var catalog=DescribeDefenderCommandsV1(grant,expectedObservationRevision);
                return BuildChoiceCatalogV1(catalog,ExpeditionSeat.Player,defender:true);
            }
        }
        private ExpeditionChoiceCatalogV1 BuildChoiceCatalogV1(ExpeditionCommandCatalogV1 catalog,ExpeditionSeat seat,bool defender)
        {
            var elections=catalog.Operations.Where(d=>!PendingResponseKindV1(d.Kind)).ToArray();
            if(catalog.Disposition!=ExpeditionCatalogDispositionV1.Available)
                return new ExpeditionChoiceCatalogV1(catalog,null,elections);
            bool read=simulation.TryReadCurrentV1((Snapshot s,NativeReadContextV1 context,
                Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                using var conditions=ConditionResolutionScope.EnterRead(context,s);
                var choices=new List<ExpeditionChoiceV1>();string actor=catalog.Actor;
                string acting=ActingActor(s,out var decision,out string id);
                if(acting==actor&&!string.IsNullOrEmpty(id)&&(!defender||policy.UsesLaterDefenderController(s))) {
                    CommandKind kind;ExpeditionChoiceKindV1 choice;int priority;
                    switch(decision) {
                        case ExpeditionDecisionKind.Sanctuary:kind=CommandKind.RespondSanctuary;choice=ExpeditionChoiceKindV1.Sanctuary;priority=0;break;
                        case ExpeditionDecisionKind.Knockout:kind=CommandKind.ResolveKnockout;choice=ExpeditionChoiceKindV1.Knockout;priority=1;break;
                        case ExpeditionDecisionKind.Opportunity:kind=CommandKind.RespondOpportunityAttack;choice=ExpeditionChoiceKindV1.Opportunity;priority=2;break;
                        case ExpeditionDecisionKind.Press:kind=CommandKind.RespondPress;choice=ExpeditionChoiceKindV1.Press;priority=3;break;
                        case ExpeditionDecisionKind.ManufacturingQuality:kind=CommandKind.ResolveManufacturingQuality;choice=ExpeditionChoiceKindV1.ManufacturingQuality;priority=4;break;
                        default:return choices;
                    }
                    var supported=catalog.Operations.Where(d=>d.Kind==kind).ToArray();
                    var responses=supported.Where(d=>d.Parameters.Any(p=>p.ParameterPath=="Command.Target"
                        &&p.Alternatives.Any(v=>v.Identity==id))).ToArray();
                    // A trusted controller's unsupported response kind grants no new view/route.
                    if(supported.Length>0)choices.Add(new ExpeditionChoiceV1(id,actor,s.Revision,choice,
                        ExpeditionChoiceContextV1.TacticalAndManufacturing,priority,responses));
                }
                // Recovery is a separate native conflict/clock lane. It is not appended
                // as a sixth ActingActor priority or suppressed by another owned choice.
                if(!defender&&seat==ExpeditionSeat.Player&&actor==Companion&&s.ConnectedClericLongRest) {
                    var offer=s.ExpeditionStrainRecoveryOffers.SingleOrDefault(o=>o.Pending&&o.ActorId==actor);
                    var responses=catalog.Operations.Where(d=>d.Kind==CommandKind.ResolveExpeditionStrainRecovery).ToArray();
                    if(offer!=null&&responses.Length>0)choices.Add(new ExpeditionChoiceV1(offer.Id,actor,s.Revision,
                        ExpeditionChoiceKindV1.StrainRecovery,ExpeditionChoiceContextV1.StrainRecovery,null,responses));
                }
                return choices;
            },out List<ExpeditionChoiceV1> current);
            return new ExpeditionChoiceCatalogV1(catalog,read?current:null,elections,!read);
        }
    }
}
#endif
