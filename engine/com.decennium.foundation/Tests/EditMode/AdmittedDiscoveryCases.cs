#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;
namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static string DiscoverySignature(object value)=>System.Text.Json.JsonSerializer.Serialize(value);
        private static ExpeditionChoiceCatalogV1 ReadChoices(ConnectedExpeditionSession session,ExpeditionSeat seat,string actor,bool defender=false)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);long revision=sim.Capture().Revision;
            ExpeditionChoiceCatalogV1 Read()=>defender?session.DescribeDefenderChoicesV1(LaterDefenderController.DefenderAuthority(),revision)
                :session.DescribeChoicesV1(seat,actor,revision);
            var read=Read();
            Require(read.Disposition==ExpeditionCatalogDispositionV1.Available&&DiscoverySignature(read)==DiscoverySignature(Read())
                &&before.SequenceEqual(Bytes(sim)),"Choice read failed, mutated state or changed on repetition.");
            foreach(var choice in read.Choices) {
                Require(choice.Owner==actor&&choice.ObservedRevision==revision&&!string.IsNullOrEmpty(choice.DecisionId),"Choice identity is not the actual requested owner/current revision.");
                Require(choice.Responses.Count>0&&choice.Responses.SelectMany(d=>d.Examples).Any(),"Genuine choice lost all response alternatives.");
                foreach(var e in choice.Responses.SelectMany(d=>d.Examples))
                    Require(e.Assessment.Disposition!=ExpeditionAssessmentDispositionV1.ProjectionUnavailable,"Choice response lost its pure assessment.");
            }
            Require(read.EmbeddedElections.All(d=>d.Kind!=CommandKind.RespondSanctuary&&d.Kind!=CommandKind.ResolveKnockout
                &&d.Kind!=CommandKind.RespondOpportunityAttack&&d.Kind!=CommandKind.RespondPress
                &&d.Kind!=CommandKind.ResolveManufacturingQuality&&d.Kind!=CommandKind.ResolveExpeditionStrainRecovery),"Actual response was relabelled an embedded election.");
            return read;
        }
        private static void AddAdmittedDiscoveryCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_discovery_domains_authority_purity_and_order",()=> {
                var live=NewWorkControlExpedition();var sim=CastingSimulation(live);var s=sim.Capture();var bytes=Bytes(sim);
                const string actor=ConnectedExpeditionSession.Companion;
                var discovery=live.DiscoverCommandsV1(ExpeditionSeat.Player,actor,s.Revision);
                var descriptions=live.DescribeCommandsV1(ExpeditionSeat.Player,actor,s.Revision);
                Require(discovery.Disposition==ExpeditionCatalogDispositionV1.Available&&discovery.CandidateCoverage==ExpeditionDomainKindV1.IllustrativeOnly
                    &&DiscoverySignature(discovery.Operations)==DiscoverySignature(descriptions.Operations),"Discovery lost supported domains or falsely claimed exhaustive sampling.");
                var ordered=new List<Command>();int associations=0;
                foreach(var d in descriptions.Operations)foreach(var e in d.Examples) {
                    if(!ordered.Any(c=>CommandCanonicalOrderV1.Compare(c,e.Command)==0))ordered.Add(e.Command);
                    associations++;
                }
                Require(ordered.Count>0&&discovery.Candidates.Select(e=>e.Command.Id).SequenceEqual(ordered.Select(c=>c.Id))
                    &&discovery.Candidates.Sum(e=>e.Recipes.Count)==associations,"Discovery lost canonical first-occurrence order or recipe associations.");
                foreach(var candidate in discovery.Candidates) {
                    Require(candidate.Recipes.Count>0&&candidate.Command.ExpectedRevision==s.Revision,"Discovery fabricated an unbound command.");
                    Require(DiscoverySignature(candidate.Assessment)==DiscoverySignature(live.AssessCommandV1(ExpeditionSeat.Player,candidate.Command,s.Revision)),
                        "Discovery replaced the authoritative pure assessment.");
                }
                Require(discovery.Candidates.Any(e=>!e.Assessment.Admissible),"Discovery silently filtered denied candidates.");
                Require(discovery.Operations.SelectMany(d=>d.Parameters).Any(p=>p.ValueKind==ExpeditionValueKindV1.Quantity&&p.DomainKind==ExpeditionDomainKindV1.Constrained),
                    "Discovery reduced rational domains to a finite quantity quantum.");
                Require(DiscoverySignature(discovery)==DiscoverySignature(live.DiscoverCommandsV1(ExpeditionSeat.Player,actor,s.Revision))
                    &&bytes.SequenceEqual(Bytes(sim)),"Discovery changed state, RNG or deterministic IDs.");
                var choices=ReadChoices(live,ExpeditionSeat.Player,actor);
                Require(choices.Choices.Count==0&&choices.EmbeddedElections.Any(d=>d.Kind==CommandKind.AttackClub)
                    &&choices.Operations.Any(d=>d.Kind==CommandKind.RespondOpportunityAttack),"No-offer state fabricated a choice or erased supported elections.");
                Require(live.DiscoverCommandsV1(ExpeditionSeat.Player,actor,s.Revision+1).Disposition==ExpeditionCatalogDispositionV1.StaleObservation
                    &&live.DescribeChoicesV1(ExpeditionSeat.Player,actor,s.Revision+1).Choices.Count==0,"Stale read exposed choice identities.");
                live.SetSeatEnabled(ExpeditionSeat.Player,false);
                Require(live.DiscoverCommandsV1(ExpeditionSeat.Player,actor,s.Revision+1).Disposition==ExpeditionCatalogDispositionV1.NotAuthorized
                    &&live.DescribeChoicesV1(ExpeditionSeat.Player,actor,s.Revision+1).Disposition==ExpeditionCatalogDispositionV1.NotAuthorized,
                    "Revoked authority did not precede freshness.");
                live.SetSeatEnabled(ExpeditionSeat.Player,true);
                Require(bytes.SequenceEqual(Bytes(sim)),"Read/seat admission probes changed gameplay state.");
            });
            cases.Add("int05_choices_genuine_opportunity_knockout_restore",()=> {
                var live=ConnectedExpeditionSession.Start();foreach(var c in QualityWalkthrough().Take(7))CommitVialRoute(live,c);
                var state=CastingSimulation(live).Capture();const string hero=ConnectedExpeditionSession.Hero;
                var departure=live.DiscoverCommandsV1(ExpeditionSeat.FirstOpponent,ConnectedExpeditionSession.FirstOpponent,state.Revision)
                    .Candidates.Single(e=>e.Command.Kind==CommandKind.TacticalStep&&e.Command.X==4&&e.Command.Y==0).Command;
                Require(live.Submit(ExpeditionSeat.FirstOpponent,departure).Response==ExpeditionResponse.Committed,"Discovered departure failed.");
                string path=Path.Combine(directory,"choices-before-opportunity.ddsave");live.Save(path);
                foreach(bool take in new[]{false,true}) {
                    live.Restore(path);var replay=ConnectedExpeditionSession.Start();replay.Restore(path);
                    var choice=ReadChoices(live,ExpeditionSeat.Player,hero).Choices.Single();
                    var pending=TestOnlyClubAttackPolicy.PendingMove(CastingSimulation(live).Capture());
                    Require(choice.Kind==ExpeditionChoiceKindV1.Opportunity&&choice.NativePriority==2&&choice.DecisionId==pending.Id,
                        "Opportunity choice substituted an example ID or wrong priority.");
                    Require(ReadChoices(live,ExpeditionSeat.Player,ConnectedExpeditionSession.Companion).Choices.Count==0,
                        "Requested non-owner acquired another character's choice.");
                    Require(DiscoverySignature(ReadChoices(live,ExpeditionSeat.Player,hero))==DiscoverySignature(ReadChoices(replay,ExpeditionSeat.Player,hero)),
                        "Pending choice changed across restore.");
                    var e=choice.Responses.Single(d=>d.VariantKey==(take?"oa.take-club":"oa.decline")).Examples.First(x=>!take
                        ||x.Command.Combat.Knockout==AttackKnockoutMode.AskIfEligible&&x.Command.Combat.PressInstruction==PressHitInstruction.ArmOrReplace);
                    ExecuteCatalogPair(live,replay,ExpeditionSeat.Player,e);
                    if(take) {
                        choice=ReadChoices(live,ExpeditionSeat.Player,hero).Choices.Single();
                        Require(choice.Kind==ExpeditionChoiceKindV1.Knockout&&choice.NativePriority==1
                            &&choice.DecisionId==CastingSimulation(live).Capture().MeleeAttacks.Single(a=>a.Pending).Id,
                            "After reaction, choices did not recompute the actual higher-priority knockout.");
                        ExecuteCatalogPair(live,replay,ExpeditionSeat.Player,choice.Responses.Single(d=>d.VariantKey=="ko.ordinary").Examples.Single());
                    }
                    Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(replay))),"Choice continuation diverged.");
                    live.Save(Path.Combine(directory,"choices-opportunity-"+(take?"take":"decline")+"-continued.ddsave"));
                }
            });
            cases.Add("int05_choices_genuine_press_and_trusted_sanctuary",()=> {
                string path=CatalogInput(directory,"2026-11-16-tac10-ferry-wraith-runtime/press-knockout-checkpoint/press-knockout.zip",
                    "109eb9daee84d3cdedb7e4ee1d718356f7981a682d99db0bfd4662d1284210fd","choices-press-input","executed/press/source-press-pending.ddsave");
                foreach(bool follow in new[]{false,true}) {
                    var live=NewFerryExpedition();live.Restore(path);var replay=NewFerryExpedition();replay.Restore(path);
                    var choice=ReadChoices(live,ExpeditionSeat.FerryOpponent,FerryWraithProfile.Actor).Choices.Single();
                    Require(choice.Kind==ExpeditionChoiceKindV1.Press&&choice.NativePriority==3
                        &&choice.DecisionId==TestOnlyClubAttackPolicy.CurrentPressOffer(CastingSimulation(live).Capture()).Id,"Press choice lost its actual offer.");
                    var e=choice.Responses.Single(d=>d.VariantKey==(follow?"press.follow":"press.decline")).Examples.Single();
                    Require(e.Command.X==0&&e.Command.Y==0,"Press response invented an arbitrary destination.");
                    ExecuteCatalogPair(live,replay,ExpeditionSeat.FerryOpponent,e);
                    live.Save(Path.Combine(directory,"choices-press-"+(follow?"follow":"decline")+".ddsave"));
                }
                path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/defender-catalog/CONNECTED_SAVES.zip",
                    "6887ad38692d56b84a4d19428d6975bc05d83c44eb7687290ef0260e2bce3461","choices-sanctuary-input",
                    "focused/cases/int05_defender_catalog_generated_sanctuary_choices/defender-catalog-pending-sanctuary.ddsave");
                foreach(bool retarget in new[]{false,true}) {
                    var live=NewCastingExpedition();live.Restore(path);var replay=NewCastingExpedition();replay.Restore(path);
                    var choice=ReadChoices(live,ExpeditionSeat.Player,TestOnlySharedWorldPolicy.LaterDefenderId,true).Choices.Single();
                    var state=CastingSimulation(live).Capture();
                    Require(choice.Kind==ExpeditionChoiceKindV1.Sanctuary&&choice.NativePriority==0
                        &&choice.DecisionId==state.SanctuaryAdmissions.Single(a=>a.Pending).Id&&choice.Responses.Count==2
                        &&choice.Responses.All(d=>d.DispatchRoute==ExpeditionDispatchRouteV1.ExplicitDefender),"Trusted Sanctuary lost priority, source variants or explicit route.");
                    Require(live.DescribeDefenderChoicesV1(null,state.Revision+1).Disposition==ExpeditionCatalogDispositionV1.NotAuthorized
                        &&live.DescribeDefenderChoicesV1(LaterDefenderController.DefenderAuthority(),state.Revision+1).Choices.Count==0,
                        "Trusted authority/freshness exposed pending identity.");
                    var e=choice.Responses.Single(d=>d.VariantKey==(retarget?"sanctuary.retarget-regular":"sanctuary.forgo")).Examples.Single();
                    foreach(var session in new[]{live,replay}) {
                        Require(session.SubmitDefenderSanctuary(LaterDefenderController.DefenderAuthority(),e.Command).Response==ExpeditionResponse.Committed,"Choice-generated Sanctuary response failed.");
                        var bytes=Bytes(CastingSimulation(session));
                        Require(session.SubmitDefenderSanctuary(LaterDefenderController.DefenderAuthority(),e.Command).Response==ExpeditionResponse.Duplicate
                            &&bytes.SequenceEqual(Bytes(CastingSimulation(session))),"Sanctuary choice retry repeated continuation.");
                    }
                    Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(replay))),"Trusted choice restore continuation diverged.");
                    Require(ReadChoices(live,ExpeditionSeat.Player,TestOnlySharedWorldPolicy.LaterDefenderId,true).Choices.All(c=>c.DecisionId!=choice.DecisionId),
                        "Resolved Sanctuary remained an active choice.");
                    live.Save(Path.Combine(directory,"choices-sanctuary-"+(retarget?"retarget":"forgo")+".ddsave"));
                }
            });
            cases.Add("int05_choices_quality_and_recovery_distinct_contexts",()=> {
                const string actor=ConnectedExpeditionSession.Companion;
                var live=NewWorkControlExpedition();foreach(var c in QualityWalkthrough())CommitVialRoute(live,c);
                var choice=ReadChoices(live,ExpeditionSeat.Player,actor).Choices.Single();
                Require(choice.Kind==ExpeditionChoiceKindV1.ManufacturingQuality&&choice.NativePriority==4&&choice.Responses.Count==2
                    &&choice.Responses.SelectMany(d=>d.Examples).All(e=>e.Command.Y==0),"Exceptional quality invented Masterwork or nonexceptional decisions.");
                string path=Path.Combine(directory,"choices-before-quality.ddsave");live.Save(path);var replay=NewWorkControlExpedition();replay.Restore(path);
                ExecuteCatalogPair(live,replay,ExpeditionSeat.Player,choice.Responses.Single(d=>d.VariantKey=="manufacture.quality.exceptional.durability").Examples.Single());
                Require(CastingSimulation(live).Capture().ManufacturingOrders.Single().Status==ManufacturingStatus.Complete
                    &&ReadChoices(live,ExpeditionSeat.Player,actor).Choices.Count==0,"Quality choice failed to finish native work.");
                live.Save(Path.Combine(directory,"choices-quality-continued.ddsave"));
                path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/rest-facts/int05-strain-pending-offer.ddsave",
                    "4a00b9639affa48f46f520020fe3106d28ac56c5787a77b52f4aa719a2206518","choices-recovery-input");
                live=NewWorkControlExpedition();live.Restore(path);replay=NewWorkControlExpedition();replay.Restore(path);
                choice=ReadChoices(live,ExpeditionSeat.Player,actor).Choices.Single();var offer=CastingSimulation(live).Capture().ExpeditionStrainRecoveryOffers.Single(o=>o.Pending);
                Require(choice.Kind==ExpeditionChoiceKindV1.StrainRecovery&&choice.Context==ExpeditionChoiceContextV1.StrainRecovery
                    &&choice.NativePriority==null&&choice.DecisionId==offer.Id,"Recovery was flattened into tactical priority or a point became the offer ID.");
                var examples=choice.Responses.Single().Examples;
                Require(examples.Select(e=>e.Command.Target).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(offer.PointIds.OrderBy(x=>x,StringComparer.Ordinal))
                    &&examples.All(e=>e.Command.Target!=choice.DecisionId),"Recovery failed to preserve the whole offered point domain.");
                ExecuteCatalogPair(live,replay,ExpeditionSeat.Player,examples.First());
                Require(CastingSimulation(live).Capture().RuleClock==new RuleTime(172806)
                    &&ReadChoices(live,ExpeditionSeat.Player,actor).Choices.Count==0,"Recovery did not resume the existing clock continuation exactly.");
                live.Save(Path.Combine(directory,"choices-recovery-continued.ddsave"));
            });
            cases.Add("int05_choices_trusted_automatic_opportunity",()=> {
                var live=CastingFirstOwnTurn();var state=CastingSimulation(live).Capture();
                var departure=live.DiscoverCommandsV1(ExpeditionSeat.Player,ClericRpProfile.Actor,state.Revision).Candidates
                    .Single(e=>e.Command.Kind==CommandKind.TacticalStep&&e.Command.X==2&&e.Command.Y==3).Command;
                Require(live.Submit(ExpeditionSeat.Player,departure).Response==ExpeditionResponse.Committed,"Genuine defender opportunity departure failed.");
                var choice=ReadChoices(live,ExpeditionSeat.Player,TestOnlySharedWorldPolicy.LaterDefenderId,true).Choices.Single();
                Require(choice.Kind==ExpeditionChoiceKindV1.Opportunity&&choice.Responses.All(d=>d.DispatchRoute==ExpeditionDispatchRouteV1.AutomaticDefender),
                    "Defender opportunity became a manual submission route.");
                string path=Path.Combine(directory,"choices-before-defender-opportunity.ddsave");live.Save(path);var replay=NewCastingExpedition();replay.Restore(path);
                Require(DiscoverySignature(ReadChoices(live,ExpeditionSeat.Player,TestOnlySharedWorldPolicy.LaterDefenderId,true))
                    ==DiscoverySignature(ReadChoices(replay,ExpeditionSeat.Player,TestOnlySharedWorldPolicy.LaterDefenderId,true)),"Trusted opportunity changed across restore.");
                Require(live.AdvanceAutomaticDefender().Response==ExpeditionResponse.Committed&&replay.AdvanceAutomaticDefender().Response==ExpeditionResponse.Committed
                    &&Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(replay))),"Trusted automatic response did not continue identically.");
                live.Save(Path.Combine(directory,"choices-defender-opportunity-continued.ddsave"));
            });
        }
    }
}
#endif
