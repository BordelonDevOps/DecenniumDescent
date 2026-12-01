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
        // Selected Player descriptions are complete; trusted routes have separate descriptions.
        // A complete selected catalog does not assert module or whole-engine completion.
        private static ExpeditionCatalogDispositionV1 ExpectedPlayerCatalogDispositionV1(Snapshot s)
            =>ExpeditionCatalogDispositionV1.Available;
        private static ExpeditionCommandCatalogV1 ReadCombatCatalog(ConnectedExpeditionSession session,ExpeditionSeat seat,string actor)
        {
            var sim=CastingSimulation(session);var s=sim.Capture();var before=Bytes(sim);
            var read=session.DescribeCommandsV1(seat,actor,s.Revision);
            int count=15+(seat==ExpeditionSeat.FerryOpponent&&s.FerryWraith!=null?4:0)
                +(seat==ExpeditionSeat.RecoveryOpponent&&s.PostRecoveryEncounter!=null?1+(s.ConnectedClericCasting?3:0):0)
                +(seat==ExpeditionSeat.Player?(s.ConnectedClericCasting?3:0)+(s.FerryWraith!=null?3:0)
                    +(s.ConnectedClericRepertoire?10:0)+(s.ConnectedClericCasting?3:0)+(s.ConnectedClericSettlement?3:0)
                    +(s.ConnectedClericRp?1:0)+(s.BishopEntry!=null?1:0)+(s.Consecration!=null?1:0)+59+(ConnectedWorkControlProfile.SelectedFingerprint(s.ContentFingerprint)?17:0)+(s.ConnectedCompanionStabilization||s.ConnectedClericCasting?2:0)+(s.ConnectedWoundTreatment?2:0)
                    +(s.ConnectedConsumeDecay?1:0)+(s.ConnectedShortRest||s.ConnectedClericRp?2:0)+(s.ConnectedShortRest||s.ConnectedClericRp?1:0)
                    +(s.ConnectedShortRest||s.ConnectedClericRp?2:0)+(s.ConnectedClericLongRest?3:0)+(s.ConnectedClericCasting?7:0)+(s.DeclaredGeometry!=null?3:0)+(s.ConnectedCompanionDose||s.ConnectedClericRp?1:0):0);
            Require(read.Operations.Count==count&&read.Operations.Select(x=>x.VariantKey).Distinct().Count()==count,
                "Combat catalog lost registered variants: "+seat+"/"+read.Disposition);
            Require(read.Disposition==(seat!=ExpeditionSeat.Player?ExpeditionCatalogDispositionV1.Available:ExpectedPlayerCatalogDispositionV1(s)),
                "Missing selected family became unsupported or falsely complete.");
            Require(read.Operations.Select(x=>(int)x.Kind*100+x.VariantOrdinal).SequenceEqual(read.Operations.Select(x=>(int)x.Kind*100+x.VariantOrdinal).OrderBy(x=>x)),
                "Native kind/variant order changed.");
            foreach(var d in read.Operations) {
                Require(d.ConditionalObligations.Select(x=>x.Key).Distinct().Count()==d.ConditionalObligations.Count,"Duplicate future obligation in "+d.VariantKey);
                for(int i=0;i<d.Examples.Count;i++) {
                    var e=d.Examples[i];Require(e.ExampleOrdinal==i&&e.Command.ExpectedRevision==s.Revision&&e.Command.Actor==actor,
                        "Example ordinal or request origin changed.");
                    if(i>0)Require(CommandCanonicalOrderV1.Compare(d.Examples[i-1].Command,e.Command)<0,"Examples are not strictly canonical/coalesced.");
                    Require(e.Assessment.Disposition!=ExpeditionAssessmentDispositionV1.ProjectionUnavailable,"Example pure assessment failed: "+d.VariantKey);
                }
            }
            Require(read.Operations.Where(x=>x.VariantKey=="stance.mobile"||x.VariantKey=="stance.carrying")
                .All(x=>x.Support==ExpeditionOperationSupportV1.NativeUnavailable&&!x.Examples.Any(e=>e.Assessment.Admissible)),
                "Known unavailable stance became gameplay permission.");
            Require(read.Operations.Single(x=>x.VariantKey=="oa.decline").ConditionalObligations.Select(x=>x.Key).SequenceEqual(new[]{"move.conditional_opportunity"}),
                "Declining a reaction acquired attack obligations.");
            Require(read.Operations.Single(x=>x.VariantKey=="oa.take-club").ConditionalObligations.Select(x=>x.Key)
                .SequenceEqual(new[]{"sanctuary.conditional_response","attack.conditional_knockout","attack.conditional_press","move.conditional_opportunity"}),
                "Taken reaction lost native future requirements.");
            var again=session.DescribeCommandsV1(seat,actor,s.Revision);
            Require(OperatorCatalogSignature(read)==OperatorCatalogSignature(again)&&before.SequenceEqual(Bytes(sim)),"Catalog read altered state or ordering.");
            var stale=session.DescribeCommandsV1(seat,actor,s.Revision+1);
            Require(stale.Disposition==ExpeditionCatalogDispositionV1.StaleObservation&&stale.Operations.Count==0,"Stale domains leaked.");
            return read;
        }
        private static Command CatalogEquivalent(ExpeditionCommandCatalogV1 catalog,Command expected)
        {
            var matches=catalog.Operations.Where(x=>x.Kind==expected.Kind).SelectMany(x=>x.Examples)
                .Where(x=>CommandCanonicalOrderV1.Compare(x.Command,expected)==0).ToArray();
            Require(matches.Length==1&&matches[0].Assessment.Admissible,"Genuine request missing from finite recipe: "+expected.Kind);
            return matches[0].Command;
        }
        private static void AddAdmittedPlayerCatalogCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_player_catalog_genuine_combat_generated_commands_restore",()=> {
                var live=ConnectedExpeditionSession.Start();var clone=ConnectedExpeditionSession.Start();
                var denied=live.DescribeCommandsV1(ExpeditionSeat.FirstOpponent,ConnectedExpeditionSession.Hero,100);
                Require(denied.Disposition==ExpeditionCatalogDispositionV1.NotAuthorized&&denied.Operations.Count==0&&denied.Actor=="",
                    "Wrong controller reached freshness or selected-domain disclosure.");
                live.SetSeatEnabled(ExpeditionSeat.Player,false);
                Require(live.DescribeCommandsV1(ExpeditionSeat.Player,ConnectedExpeditionSession.Hero,0).Disposition==ExpeditionCatalogDispositionV1.NotAuthorized,
                    "Revoked seat reached its catalog.");live.SetSeatEnabled(ExpeditionSeat.Player,true);
                ReadCombatCatalog(live,ExpeditionSeat.Player,ConnectedExpeditionSession.Hero);
                bool sawNativeCost=false,sawDeadTarget=false;int generated=0;
                foreach(var expected in QualityWalkthrough().Take(15)) {
                    var s=CastingSimulation(live).Capture();var seat=expected.Actor==ConnectedExpeditionSession.FirstOpponent?ExpeditionSeat.FirstOpponent:ExpeditionSeat.Player;
                    bool op=expected.Kind==CommandKind.AdvanceClock||expected.Kind==CommandKind.EndFixedEncounter;
                    bool combat=expected.Kind==CommandKind.SelectCombatStance||expected.Kind==CommandKind.TacticalStep||expected.Kind==CommandKind.AttackClub||expected.Kind==CommandKind.EndRegularTurn;
                    Command chosen=expected;
                    if(combat) {
                        var read=ReadCombatCatalog(live,seat,expected.Actor);chosen=CatalogEquivalent(read,expected);generated++;
                        Require(OperatorCatalogSignature(read)==OperatorCatalogSignature(clone.DescribeCommandsV1(seat,expected.Actor,s.Revision)),"Replay catalog differs.");
                        if(s.Encounter.CurrentActor==ConnectedExpeditionSession.Hero) {
                            var companion=ReadCombatCatalog(live,ExpeditionSeat.Player,ConnectedExpeditionSession.Companion);
                            Require(companion.Operations.Where(x=>x.Kind==CommandKind.SelectCombatStance||x.Kind==CommandKind.AttackClub
                                ||x.Kind==CommandKind.TacticalStep||x.Kind==CommandKind.EndRegularTurn).All(x=>x.Examples.Count==0),
                                "Hero turn manufactured Companion regular commands.");
                        }
                        if(expected.Kind==CommandKind.TacticalStep) {
                            var move=read.Operations.Single(x=>x.Kind==CommandKind.TacticalStep);
                            Require(move.Examples.Count==8,"Geometric candidates were filtered by current legality.");
                            Require(move.Examples.All(x=>x.KnownCosts.Single().Amount.Quantity==new RuleQuantity(5)
                                &&x.KnownCosts.Single().Amount.Dimension==ExpeditionQuantityDimensionV1.DistanceFeet
                                &&x.KnownCosts.Single().Trigger==ExpeditionCostTriggerV1.NativeMovementCompletion),
                                "Original plain standing fixture did not preserve native five-foot step cost.");
                            sawNativeCost=true;
                        }
                    }
                    if(expected.Kind==CommandKind.EndFixedEncounter) {
                        var read=ReadCombatCatalog(live,ExpeditionSeat.Player,ConnectedExpeditionSession.Hero);
                        var targets=read.Operations.Single(x=>x.Kind==CommandKind.AttackClub).Parameters.Single(x=>x.ParameterPath=="Command.Target").Alternatives;
                        Require(targets.Any(x=>x.Identity==ConnectedExpeditionSession.FirstOpponent),"Private dead-state filtered visible roster target.");sawDeadTarget=true;
                    }
                    foreach(var session in new[]{live,clone}) {
                        var result=op?session.SubmitSessionCommand(chosen):session.Submit(seat,chosen);
                        Require(result.Response==ExpeditionResponse.Committed,"Generated connected route failed: "+expected.Id);
                    }
                    Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(clone))),"Generated route diverged.");
                    if(expected.Id=="tactical.command.7"||expected.Id=="tactical.command.14") {
                        string path=Path.Combine(directory,expected.Id+".ddsave");live.Save(path);clone=ConnectedExpeditionSession.Start();clone.Restore(path);
                        Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(clone))),"Generated route strict restore failed.");
                    }
                }
                Require(generated==9&&sawNativeCost&&sawDeadTarget,"Genuine catalog branch coverage was not executed.");
            });
            cases.Add("int05_player_catalog_exact_diagnostic_disclosure_boundaries",()=> {
                var live=ConnectedExpeditionSession.Start();foreach(var c in QualityWalkthrough().Take(6))CommitVialRoute(live,c);
                var state=CastingSimulation(live).Capture();
                var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Static;
                var grant=(Authority)typeof(ConnectedExpeditionSession).GetMethod("SeatGrant",flags).Invoke(live,new object[]{ExpeditionSeat.FirstOpponent});
                var project=typeof(ConnectedExpeditionSession).GetMethod("TryProjectCatalogConstraintV1",flags);
                const string body="engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs";
                const string movement="engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs";
                ExpeditionConstraintCodeV1 Check(Snapshot s,Authority observation,CommandKind kind,string path,int line,string token,bool mapped=true,int x=0,int y=0) {
                    var command=new Command("catalog.disclosure",ConnectedExpeditionSession.FirstOpponent,s.Revision,kind,s.Encounter?.CurrentTurnId??"",x,y);
                    object[] args={s,observation,command,new NativeCommandConstraintV1(token,path,line),null};
                    Require((bool)project.Invoke(null,args)==mapped,"Exact origin/operation scope changed: "+token+"/"+line);
                    return (ExpeditionConstraintCodeV1)args[4];
                }
                foreach(var pair in new[]{(219,CommandKind.TacticalStep),(232,CommandKind.AttackClub)}) {
                    Require(Check(state,grant,pair.Item2,body,pair.Item1,"StanceRequired")==ExpeditionConstraintCodeV1.PrerequisiteRequired,
                        "Own current-turn prerequisite disclosure was lost.");
                    Require(Check(state,null,pair.Item2,body,pair.Item1,"StanceRequired")==ExpeditionConstraintCodeV1.RequestUnavailable,
                        "Submission without observation revealed a stance reason.");
                    Check(state,grant,CommandKind.EncounterDash,body,pair.Item1,"StanceRequired",false);
                }
                Require(Check(state,grant,CommandKind.AttackClub,body,226,"ActionAlreadySpent")==ExpeditionConstraintCodeV1.AllowanceUnavailable,
                    "Exact world action-ledger entitlement was lost.");
                var detached=CastingSimulation(live).Capture();detached.WorldSchedule=null;
                Require(Check(detached,grant,CommandKind.AttackClub,body,226,"ActionAlreadySpent")==ExpeditionConstraintCodeV1.RequestUnavailable,
                    "Current turn alone disclosed the distinct fixed-encounter composite ledger.");
                Check(state,grant,CommandKind.EncounterDash,body,226,"ActionAlreadySpent",false);
                Check(state,grant,CommandKind.AttackClub,body,99999,"ActionAlreadySpent",false);
                var hidden=state.Actors.Single(a=>a.Id==ConnectedExpeditionSession.Companion);
                Require(!state.Encounter.Order.Contains(hidden.Id),"Boundary setup needs a real non-roster actor.");
                Require(Check(state,grant,CommandKind.TacticalStep,movement,54,"OccupiedTacticalStep",x:hidden.X,y:hidden.Y)==ExpeditionConstraintCodeV1.RequestUnavailable,
                    "Hidden non-roster occupancy became public path detail.");
                var visible=state.Actors.Single(a=>a.Id==ConnectedExpeditionSession.Hero);
                Require(Check(state,grant,CommandKind.TacticalStep,movement,54,"OccupiedTacticalStep",x:visible.X,y:visible.Y)==ExpeditionConstraintCodeV1.PathUnavailable,
                    "Independently visible sufficient occupancy cause was lost.");
                var malformed=CastingSimulation(NewDeclaredGeometryExpedition()).Capture();malformed.DeclaredGeometry=null;
                Require(Check(malformed,grant,CommandKind.TacticalStep,movement,53,"BlockedTacticalStep",x:-1,y:0)==ExpeditionConstraintCodeV1.RequestUnavailable,
                    "Invalid declared metadata was presented as known static obstruction.");
                // This is an isolated disclosure-predicate probe, not native execution,
                // a reachable private-state pair, or a supported-save assertion.
            });
            cases.Add("int05_player_catalog_declared_undefined_cost_keeps_candidates",()=> {
                var live=NewDeclaredGeometryExpedition();
                foreach(var c in QualityWalkthrough().Take(6))CommitVialRoute(live,c);
                var s=CastingSimulation(live).Capture();
                var read=ReadCombatCatalog(live,ExpeditionSeat.FirstOpponent,ConnectedExpeditionSession.FirstOpponent);
                var move=read.Operations.Single(x=>x.Kind==CommandKind.TacticalStep);
                Require(move.Examples.Count==8,"Undefined terrain removed geometric candidates.");
                var undefined=move.Examples.Where(x=>!DeclaredGeometryProfile.SupportsAnchorAt(s,x.Command.X,x.Command.Y)).ToArray();
                Require(undefined.Length>0&&undefined.All(x=>x.KnownCosts.Single().Amount==null),
                    "Unsupported declared cells invented a cost or failed the complete catalog.");
                Require(move.Examples.Where(x=>DeclaredGeometryProfile.SupportsAnchorAt(s,x.Command.X,x.Command.Y))
                    .All(x=>x.KnownCosts.Single().Amount!=null),"Defined native terrain cost was lost.");
            });
            cases.Add("int05_player_catalog_real_opportunity_knockout_and_press",()=> {
                var pending=ConnectedExpeditionSession.Start();foreach(var c in QualityWalkthrough().Take(7))CommitVialRoute(pending,c);
                var state=CastingSimulation(pending).Capture();var step=new Command("catalog.oa.depart",ConnectedExpeditionSession.FirstOpponent,state.Revision,
                    CommandKind.TacticalStep,state.Encounter.CurrentTurnId,x:4);
                var stepRead=ReadCombatCatalog(pending,ExpeditionSeat.FirstOpponent,step.Actor);step=CatalogEquivalent(stepRead,step);
                Require(pending.Submit(ExpeditionSeat.FirstOpponent,step).Response==ExpeditionResponse.Committed,"Real departure failed.");
                string path=Path.Combine(directory,"catalog-oa-before.ddsave");pending.Save(path);
                foreach(bool take in new[]{false,true}) {
                    var live=ConnectedExpeditionSession.Start();live.Restore(path);var clone=ConnectedExpeditionSession.Start();clone.Restore(path);
                    var read=ReadCombatCatalog(live,ExpeditionSeat.Player,ConnectedExpeditionSession.Hero);
                    Require(read.Operations.Single(x=>x.VariantKey=="oa.decline").Examples.Count==1
                        &&read.Operations.Single(x=>x.VariantKey=="oa.take-club").Examples.Count==6,"Actual response lost complete six elections.");
                    var companionRead=ReadCombatCatalog(live,ExpeditionSeat.Player,ConnectedExpeditionSession.Companion);
                    Require(companionRead.Operations.Where(x=>x.Kind==CommandKind.RespondOpportunityAttack).All(x=>x.Examples.Count==0),
                        "Another controlled actor acquired the actual response.");
                    foreach(string variant in new[]{"research.start","manufacture.recipe4.start"}) {
                        var examples=companionRead.Operations.Single(d=>d.VariantKey==variant).Examples;
                        Require(examples.Count>0&&examples.All(e=>e.Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.ChoicePending),
                            "Work refusal lost the same seat's actual pending opportunity choice: "+variant);
                    }
                    var selected=read.Operations.Single(x=>x.VariantKey==(take?"oa.take-club":"oa.decline")).Examples
                        .First(x=>!take||x.Command.Combat.Knockout==AttackKnockoutMode.AskIfEligible&&x.Command.Combat.PressInstruction==PressHitInstruction.ArmOrReplace);
                    Require(selected.Assessment.Admissible,"Actual owned reaction was unavailable.");
                    foreach(var session in new[]{live,clone})Require(session.Submit(ExpeditionSeat.Player,selected.Command).Response==ExpeditionResponse.Committed,"Generated reaction failed.");
                    if(take) {
                        read=ReadCombatCatalog(live,ExpeditionSeat.Player,ConnectedExpeditionSession.Hero);
                        Require(read.Operations.Where(x=>x.Kind==CommandKind.RespondOpportunityAttack).All(x=>x.Examples.Count==0),"Queued OA leaked past current KO priority.");
                        var choice=read.Operations.Single(x=>x.VariantKey=="ko.ordinary").Examples.Single();
                        foreach(var session in new[]{live,clone})Require(session.Submit(ExpeditionSeat.Player,choice.Command).Response==ExpeditionResponse.Committed,"Generated retained KO response failed.");
                    }
                    Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(clone))),"Response continuation diverged after restore.");
                }
                var inactive=NewFerryExpedition();
                var inactiveRead=ReadCombatCatalog(inactive,ExpeditionSeat.FerryOpponent,FerryWraithProfile.Actor);
                var inactiveFeature=inactiveRead.Operations.Single(x=>x.VariantKey=="oa.take-ferry-feature");
                Require(inactiveFeature.Support==ExpeditionOperationSupportV1.Selected&&inactiveFeature.Examples.Count==0,
                    "Selected Ferry feature depended on an active encounter or invented a pending response.");
                // Reuse original accepted genuine Ferry Press checkpoint, not detached setup.
                string archive=Path.Combine(Directory.GetCurrentDirectory(),"docs/unity/evidence/2026-11-16-tac10-ferry-wraith-runtime/press-knockout-checkpoint/press-knockout.zip");
                byte[] bytes;using(var zip=System.IO.Compression.ZipFile.OpenRead(archive))using(var stream=zip.GetEntry("executed/press/source-press-pending.ddsave").Open())
                using(var memory=new MemoryStream()){stream.CopyTo(memory);bytes=memory.ToArray();}
                using(var hash=System.Security.Cryptography.SHA256.Create())Require(BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()
                    =="109eb9daee84d3cdedb7e4ee1d718356f7981a682d99db0bfd4662d1284210fd","Original Press input hash changed.");
                path=Path.Combine(directory,"catalog-original-press.ddsave");File.WriteAllBytes(path,bytes);
                foreach(bool follow in new[]{false,true}) {
                    var live=NewFerryExpedition();live.Restore(path);var clone=NewFerryExpedition();clone.Restore(path);
                    var read=ReadCombatCatalog(live,ExpeditionSeat.FerryOpponent,FerryWraithProfile.Actor);
                    var choice=read.Operations.Single(x=>x.VariantKey==(follow?"press.follow":"press.decline")).Examples.Single();
                    Require(choice.Assessment.Admissible&&choice.Command.X==0&&choice.Command.Y==0,"Press invented a destination election.");
                    foreach(var session in new[]{live,clone})Require(session.Submit(ExpeditionSeat.FerryOpponent,choice.Command).Response==ExpeditionResponse.Committed,"Actual generated Press response failed.");
                    Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(clone))),"Press strict-restored execution diverged.");
                }
            });
        }
    }
}
#endif
