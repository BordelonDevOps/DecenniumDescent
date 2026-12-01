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
        private static ExpeditionCommandCatalogV1 ReadDefenderCatalog(ConnectedExpeditionSession session)
        {
            var sim=CastingSimulation(session);var state=sim.Capture();var before=Bytes(sim);
            var grant=LaterDefenderController.DefenderAuthority();
            var catalog=session.DescribeDefenderCommandsV1(grant,state.Revision);
            Require(catalog.Disposition==ExpeditionCatalogDispositionV1.Available,"Defender catalog unavailable.");
            foreach(var d in catalog.Operations) {
                bool explicitRoute=d.Kind==CommandKind.UseIntimidatingPresence||d.Kind==CommandKind.RespondSanctuary;
                Require(d.DispatchRoute==(explicitRoute?ExpeditionDispatchRouteV1.ExplicitDefender:ExpeditionDispatchRouteV1.AutomaticDefender),
                    "Defender description changed dispatch authority.");
                if(d.Kind==CommandKind.TacticalStep)Require(d.Examples.All(e=>e.KnownCosts.All(c=>c.Amount==null)),
                    "Trusted defender movement costs exposed private condition modifiers.");
                for(int i=0;i<d.Examples.Count;i++) {
                    var e=d.Examples[i];
                    Require(e.ExampleOrdinal==i&&e.Command.Actor==TestOnlySharedWorldPolicy.LaterDefenderId
                        &&e.Command.ExpectedRevision==state.Revision,"Defender example lost its fixed actor/revision/order.");
                    if(i>0)Require(CommandCanonicalOrderV1.Compare(d.Examples[i-1].Command,e.Command)<0,"Defender examples are not unique canonical requests.");
                    if(e.Assessment.Disposition==ExpeditionAssessmentDispositionV1.ProjectionUnavailable) {
                        var origin=sim.AssessCommandFactsV1(grant,e.Command,state.Revision).Constraint;
                        throw new Exception("Defender projection failed: "+d.VariantKey+"/"+e.Command.Target+"/"+origin?.SourcePath+":"+origin?.SourceLine+"/"+origin?.NativeCode);
                    }
                    if(e.Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.RequestUnavailable)
                        Require(e.Assessment.Diagnostic.Stage==null&&e.Assessment.InitialEligibility==null&&e.Assessment.CommitFeasibility==null,
                            "Defender denial disclosed protected stage or eligibility.");
                }
            }
            var wide=new Authority(grant.Principal,new[]{TestOnlySharedWorldPolicy.LaterDefenderId,ConnectedExpeditionSession.Hero,
                ConnectedExpeditionSession.Companion},canAdvanceClock:true,canModifyWorld:true,
                inventoryOwners:new[]{TestOnlySharedWorldPolicy.LaterDefenderId,ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion});
            string signature=OperatorCatalogSignature(catalog);
            Require(signature==OperatorCatalogSignature(session.DescribeDefenderCommandsV1(grant,state.Revision))
                &&signature==OperatorCatalogSignature(session.DescribeDefenderCommandsV1(wide,state.Revision))
                &&before.SequenceEqual(Bytes(sim)),"Defender read mutated state, was nondeterministic or widened disclosure with the supplied grant.");
            return catalog;
        }
        private static void AddAdmittedDefenderCatalogCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_defender_catalog_generated_sanctuary_choices",()=> {
                var live=CastingFirstOwnTurn();const string hero=ConnectedExpeditionSession.Hero,ally=ClericRpProfile.Actor;
                CommitVialRoute(live,new Command("defender.catalog.ward",ally,CastingSimulation(live).Capture().Revision,
                    CommandKind.CastKnownSpell,hero,spellCast:new SpellCastRequest("sanctuary",SpellCastingProfile.FocusId,true)));
                for(int round=0;round<5&&CastingSimulation(live).Capture().SanctuaryAdmissions.All(x=>!x.Pending);round++) {
                    if(round>0)ClericGuard(live,ally);
                    ClericEnd(live,ally);ClericGuard(live,hero);ClericEnd(live,hero);
                    for(int step=0;step<12&&live.View(ExpeditionSeat.Player).NextSeat==ExpeditionTurnSeat.AutomaticDefender;step++) {
                        ReadDefenderCatalog(live);
                        Require(live.AdvanceAutomaticDefender().Response==ExpeditionResponse.Committed,"Ward approach automatic step failed.");
                        if(CastingSimulation(live).Capture().SanctuaryAdmissions.Any(x=>x.Pending))break;
                    }
                }
                var state=CastingSimulation(live).Capture();var pending=state.SanctuaryAdmissions.Single(x=>x.Pending);
                string path=Path.Combine(directory,"defender-catalog-pending-sanctuary.ddsave");live.Save(path);
                var grant=LaterDefenderController.DefenderAuthority();
                foreach(bool retarget in new[]{false,true}) {
                    live.Restore(path);var restored=NewCastingExpedition();restored.Restore(path);
                    var catalog=ReadDefenderCatalog(live);
                    Require(OperatorCatalogSignature(catalog)==OperatorCatalogSignature(ReadDefenderCatalog(restored)),"Sanctuary descriptions changed across strict restore.");
                    Require(catalog.Operations.Where(d=>d.DispatchRoute==ExpeditionDispatchRouteV1.AutomaticDefender
                        ||d.Kind==CommandKind.UseIntimidatingPresence).All(d=>d.Examples.Count==0),"Sanctuary priority disclosed queued or ordinary turn requests.");
                    var d=catalog.Operations.Single(x=>x.VariantKey==(retarget?"sanctuary.retarget-regular":"sanctuary.forgo"));
                    var command=d.Examples.Single(e=>!retarget||e.Command.SanctuaryResponse.TargetId==ally).Command;
                    Require(command.Target==pending.Id&&command.Combat==null
                        &&command.SanctuaryResponse.TargetId==(retarget?ally:""),"Sanctuary catalog invented pending identity or replaced captured attack elections.");
                    Require(live.SubmitDefenderSanctuary(grant,command).Response==ExpeditionResponse.Committed
                        &&restored.SubmitDefenderSanctuary(grant,command).Response==ExpeditionResponse.Committed
                        &&Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored))),"Generated Sanctuary response failed or diverged.");
                    var after=CastingSimulation(live).Capture();
                    if(retarget)Require(after.MeleeAttacks.Length==state.MeleeAttacks.Length+1&&after.MeleeAttacks.Last().TargetId==ally
                        &&after.WorldIntervals.Single(x=>x.ActorId==pending.ActorId).ActionSpent,"Retarget did not execute its original attack budget.");
                    else Require(after.RandomState==state.RandomState&&after.MeleeAttacks.Length==state.MeleeAttacks.Length
                        &&!after.WorldIntervals.Single(x=>x.ActorId==pending.ActorId).ActionSpent,"Forgo spent attack resources or RNG.");
                    var bytes=Bytes(CastingSimulation(live));
                    Require(live.SubmitDefenderSanctuary(grant,command).Response==ExpeditionResponse.Duplicate
                        &&bytes.SequenceEqual(Bytes(CastingSimulation(live))),"Sanctuary retry repeated continuation.");
                    live.Save(Path.Combine(directory,"defender-catalog-sanctuary-"+(retarget?"retarget":"forgo")+".ddsave"));
                }
            });
            cases.Add("int05_defender_catalog_authority_automatic_restore",()=> {
                var grant=LaterDefenderController.DefenderAuthority();var genesis=NewCastingExpedition();
                Require(genesis.DescribeDefenderCommandsV1(null,99).Disposition==ExpeditionCatalogDispositionV1.NotAuthorized
                    &&genesis.DescribeDefenderCommandsV1(new Authority(grant.Principal,new[]{TestOnlySharedWorldPolicy.LaterDefenderId}),99)
                        .Disposition==ExpeditionCatalogDispositionV1.NotAuthorized,"Defender grant did not precede freshness.");
                Require(genesis.DescribeDefenderCommandsV1(grant,99).Disposition==ExpeditionCatalogDispositionV1.StaleObservation,
                    "Defender catalog omitted observation fence.");
                var initial=ReadDefenderCatalog(genesis);
                Require(initial.Operations.Count==15&&initial.Operations.All(d=>d.Examples.Count==0),"Genesis disclosed future defender identities or fabricated examples.");
                var live=CastingFirstOwnTurn();
                var waiting=ReadDefenderCatalog(live).Operations.Single(d=>d.Kind==CommandKind.TacticalStep);
                Require(waiting.Examples.Count==0&&waiting.Parameters.Where(p=>p.ParameterPath=="Command.X"||p.ParameterPath=="Command.Y")
                    .All(p=>p.Examples.Count==0),"Waiting defender catalog exposed cell coordinates.");
                ClericEnd(live,ClericRpProfile.Actor);
                ClericGuard(live,ConnectedExpeditionSession.Hero);ClericEnd(live,ConnectedExpeditionSession.Hero);
                string path=Path.Combine(directory,"defender-catalog-before-automatic.ddsave");live.Save(path);
                var restored=NewCastingExpedition();restored.Restore(path);int delivered=0;
                for(int step=0;step<12&&live.View(ExpeditionSeat.Player).NextSeat==ExpeditionTurnSeat.AutomaticDefender;step++) {
                    var read=ReadDefenderCatalog(live);
                    Require(OperatorCatalogSignature(read)==OperatorCatalogSignature(ReadDefenderCatalog(restored)),"Defender catalog changed across strict restore/continuation.");
                    Require(read.Operations.Single(d=>d.Kind==CommandKind.TacticalStep).Examples.Count==8,
                        "Automatic tactical preference filtered representable adjacent cells.");
                    var state=CastingSimulation(live).Capture();
                    var visible=state.Encounter.Order.Where(t=>t!=TestOnlySharedWorldPolicy.LaterDefenderId
                        &&ObservationRules.CanSee(state,TestOnlySharedWorldPolicy.LaterDefenderId,t)).OrderBy(t=>t,StringComparer.Ordinal).ToArray();
                    Require(read.Operations.Single(d=>d.Kind==CommandKind.AttackClub).Parameters.Single(p=>p.ParameterPath=="Command.Target")
                        .Alternatives.Select(v=>v.Identity).SequenceEqual(visible),"Attack targets were filtered by private eligibility or controller preference.");
                    var sample=read.Operations.SelectMany(d=>d.Examples).First().Command;var bytes=Bytes(CastingSimulation(live));
                    Require(live.Submit(ExpeditionSeat.Player,sample).Response==ExpeditionResponse.NotAuthorized&&bytes.SequenceEqual(Bytes(CastingSimulation(live))),
                        "Description added a player dispatch route.");
                    Require(live.AdvanceAutomaticDefender().Response==ExpeditionResponse.Committed
                        &&restored.AdvanceAutomaticDefender().Response==ExpeditionResponse.Committed
                        &&Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored))),"Automatic continuation diverged after catalog reads.");
                    delivered++;
                }
                Require(delivered>=2,"No complete genuine automatic turn was exercised.");
            });
            cases.Add("int05_defender_catalog_presence_recharge_generated_restore",()=> {
                var live=FrightenedArrival();var grant=LaterDefenderController.DefenderAuthority();
                Require(ReadDefenderCatalog(live).Operations.Count==12,"Frightened profile omitted its distinct defender variant.");
                for(int round=0;round<3;round++) {
                    ClericGuard(live,ConnectedExpeditionSession.Companion);ClericEnd(live,ConnectedExpeditionSession.Companion);
                    ClericGuard(live,ConnectedExpeditionSession.Hero);ClericEnd(live,ConnectedExpeditionSession.Hero);
                    var d=ReadDefenderCatalog(live).Operations.Single(x=>x.VariantKey=="presence.later-defender");
                    Require(d.VariantOrdinal==1&&d.Examples.Count==3,"Presence must preserve all three visible party subsets regardless of recharge.");
                    if(round<2) {
                        Require(d.Examples.All(e=>!e.Assessment.Admissible),"Recharging presence became admissible.");ClericDefender(live);
                    }
                }
                var command=ReadDefenderCatalog(live).Operations.Single(d=>d.VariantKey=="presence.later-defender")
                    .Examples.Single(e=>e.Command.IntimidatingPresence.TargetIds.Count==2).Command;
                string path=Path.Combine(directory,"defender-catalog-before-presence.ddsave");live.Save(path);
                var restored=NewFrightenedExpedition();restored.Restore(path);
                Require(OperatorCatalogSignature(ReadDefenderCatalog(live))==OperatorCatalogSignature(ReadDefenderCatalog(restored)),"Presence description changed across restore.");
                Require(live.SubmitDefenderIntimidatingPresence(grant,command).Response==ExpeditionResponse.Committed
                    &&restored.SubmitDefenderIntimidatingPresence(grant,command).Response==ExpeditionResponse.Committed
                    &&Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored))),"Generated recharged presence failed or diverged.");
                var bytes=Bytes(CastingSimulation(live));
                Require(live.SubmitDefenderIntimidatingPresence(grant,command).Response==ExpeditionResponse.Duplicate
                    &&bytes.SequenceEqual(Bytes(CastingSimulation(live))),"Generated presence retry repeated payment or saves.");
                Require(ReadDefenderCatalog(live).Operations.Single(d=>d.VariantKey=="presence.later-defender").Examples.Count==3,
                    "Spent action filtered presence candidates.");
                live.Save(Path.Combine(directory,"defender-catalog-after-presence.ddsave"));
            });
        }
    }
}
#endif
