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
        private static string AssertZeroLifeDefenderDescriptionsV1(ConnectedExpeditionSession session)
        {
            var sim=CastingSimulation(session);var state=sim.Capture();var before=Bytes(sim);
            const string actor=TestOnlySharedWorldPolicy.LaterDefenderId;
            var life=state.Lives.Single(x=>x.ActorId==actor);
            Require(state.Revision==182&&life.Hp==0&&!life.Dead&&!life.Stable&&state.Encounter.CurrentActor==actor,
                "Genuine defender midpoint lost its zero-life current-turn premise.");
            var grant=LaterDefenderController.DefenderAuthority();
            var wide=new Authority(grant.Principal,new[]{actor,ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion},
                canAdvanceClock:true,canModifyWorld:true,inventoryOwners:new[]{actor,ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion});
            ExpeditionCommandCatalogV1 catalog;ExpeditionChoiceCatalogV1 choices;Command[] denied;
            void Protected(ExpeditionAssessmentV1 value)
            {
                Require(value.Disposition==ExpeditionAssessmentDispositionV1.Unavailable&&!value.Admissible
                    &&value.Diagnostic?.Code==ExpeditionConstraintCodeV1.RequestUnavailable&&value.Diagnostic.Stage==null
                    &&value.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.Withheld
                    &&value.InitialEligibility==null&&value.CommitFeasibility==null&&value.MatchingReceiptRevision==null,
                    "Trusted zero-life denial disclosed its private reason/progress or became a projection failure.");
            }
#if HEADLESS_TESTS
            var auditType=typeof(NativeReadInspectionV1).Assembly.GetType("Decennium.Foundation.NativeReadAuditV1",true);
            var statics=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
            using(var audit=(IDisposable)auditType.GetMethod("Begin",statics).Invoke(null,null))
#endif
            {
                catalog=session.DescribeDefenderCommandsV1(grant,state.Revision);
                choices=session.DescribeDefenderChoicesV1(grant,state.Revision);
                Require(catalog.Disposition==ExpeditionCatalogDispositionV1.Available&&choices.Disposition==ExpeditionCatalogDispositionV1.Available,
                    "Zero-life trusted descriptions or choices lost their available envelope.");
                // Current-turn recipes retain all eight destinations and all five stances.
                // Mobile reaches its earlier shared-calendar guard; the other four reach body184.
                Require(catalog.Operations.Where(d=>d.Kind==CommandKind.SelectCombatStance).Count()==5
                    &&catalog.Operations.Where(d=>d.Kind==CommandKind.SelectCombatStance).All(d=>d.Examples.Count==1)
                    &&catalog.Operations.Single(d=>d.Kind==CommandKind.TacticalStep).Examples.Count==8,
                    "Zero-life eligibility filtered the existing stance or movement candidate domain.");
                denied=catalog.Operations.Where(d=>d.Kind==CommandKind.TacticalStep
                    ||d.Kind==CommandKind.SelectCombatStance&&d.VariantKey!="stance.mobile").SelectMany(d=>d.Examples).Select(e=>e.Command).ToArray();
                Require(denied.Length==12,"Genuine zero-life denial coverage changed.");
                foreach(var c in denied) {
                    var native=sim.AssessCommandFactsV1(grant,c,state.Revision);
                    Require(native.Status==NativeAssessmentStatusV1.Unavailable&&native.InitialEligibility==false&&native.CommitFeasibility==null
                        &&native.Constraint?.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs"
                        &&native.Constraint.SourceLine==184&&native.Constraint.NativeCode=="ActorCannotAct"
                        &&native.NativeEnforcementStage==NativeAssessmentEnforcementStageV1.NativeEligibility
                        &&native.ProhibitedCallAttempts.Count==9&&native.ProhibitedCallAttempts.All(x=>x==0),
                        "Zero-life assessment lost the original native guard or attempted prohibited work.");
                    var direct=session.AssessDefenderCommandV1(grant,c,state.Revision);Protected(direct);
                    var wideDirect=session.AssessDefenderCommandV1(wide,c,state.Revision);Protected(wideDirect);
                    Require(DiscoverySignature(direct)==DiscoverySignature(wideDirect),"A wider trusted grant acquired own-seat disclosure.");
                    foreach(var operations in new[]{catalog.Operations,choices.Operations,choices.EmbeddedElections}) {
                        var example=operations.SelectMany(d=>d.Examples).Single(e=>e.Command.Id==c.Id);Protected(example.Assessment);
                        Require(DiscoverySignature(example.Assessment)==DiscoverySignature(direct),"Trusted direct and catalog denials disagree.");
                    }
                }
                Require(OperatorCatalogSignature(catalog)==OperatorCatalogSignature(session.DescribeDefenderCommandsV1(wide,state.Revision))
                    &&DiscoverySignature(choices)==DiscoverySignature(session.DescribeDefenderChoicesV1(wide,state.Revision)),
                    "Wider supplied grants changed trusted descriptions or choices.");
                Require(session.AssessDefenderCommandV1(null,denied[0],state.Revision).Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized
                    &&session.DescribeDefenderCommandsV1(null,state.Revision).Disposition==ExpeditionCatalogDispositionV1.NotAuthorized
                    &&session.DescribeDefenderChoicesV1(null,state.Revision).Disposition==ExpeditionCatalogDispositionV1.NotAuthorized,
                    "Trusted zero-life descriptions survived revoked authority.");
#if HEADLESS_TESTS
                var instances=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                var counts=(long[])auditType.GetMethod("Attempts",instances).Invoke(audit,null);
                Require((long)auditType.GetProperty("ScopeEntries",instances).GetValue(audit)>0&&counts.Length==9&&counts.All(x=>x==0),
                    "Trusted zero-life public reads attempted prohibited work.");
#endif
            }
            // Canonical encoding and actual rejection are outside the public-read audit.
            Require(before.SequenceEqual(Bytes(sim)),"Trusted zero-life reads changed canonical state.");
            foreach(var c in denied) {
                Require(session.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.NotAuthorized,
                    "Trusted description added a player dispatch route.");
                var rejected=sim.Execute(grant,c);
                Require(rejected.Outcome==Outcome.Rejected&&rejected.Code=="ActorCannotAct"
                    &&before.SequenceEqual(Bytes(sim))&&sim.Capture().RandomState==state.RandomState
                    &&sim.Capture().RuleClock==state.RuleClock&&sim.Capture().Receipts.Length==state.Receipts.Length,
                    "Zero-life native rejection consumed state, time, RNG or a receipt.");
            }
            return OperatorCatalogSignature(catalog)+"\n"+DiscoverySignature(choices);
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
                // Exact genuine midpoint of the retained TAC-10 seal route, reproduced by
                // final08 TypedUninterrupted. This is not a detached zero-life arrangement.
                string zeroInput=CatalogInput(directory,
                    "2026-11-23-int05-admitted-command-surface/final-read-corrections/defender-r182.ddsave",
                    "723bc54e2ab13f2efac3a4b958f937342b0f7d9bdf06e3627e27c260f72404b4","defender-zero-life-input");
                var zero=NewFerryExpedition();zero.Restore(zeroInput);
                string zeroSignature=AssertZeroLifeDefenderDescriptionsV1(zero);
                string zeroSaved=Path.Combine(directory,"defender-zero-life-roundtrip.ddsave");zero.Save(zeroSaved);
                var zeroRestored=NewFerryExpedition();zeroRestored.Restore(zeroSaved);
                Require(zeroSignature==AssertZeroLifeDefenderDescriptionsV1(zeroRestored)
                    &&File.ReadAllBytes(zeroInput).SequenceEqual(File.ReadAllBytes(zeroSaved))
                    &&Bytes(CastingSimulation(zero)).SequenceEqual(Bytes(CastingSimulation(zeroRestored))),
                    "Trusted zero-life descriptions changed across genuine strict save/restore.");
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
