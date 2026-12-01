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
        private static string CatalogInput(string directory,string relative,string hash,string name,string member=null)
        {
            string source=Path.Combine(Directory.GetCurrentDirectory(),"docs/unity/evidence",relative);byte[] bytes;
            if(member==null)bytes=File.ReadAllBytes(source);
            else using(var zip=System.IO.Compression.ZipFile.OpenRead(source))using(var stream=zip.GetEntry(member).Open())
                using(var memory=new MemoryStream()){stream.CopyTo(memory);bytes=memory.ToArray();}
            using(var digest=System.Security.Cryptography.SHA256.Create())Require(BitConverter.ToString(digest.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()==hash,
                "Retained genuine catalog input changed: "+relative+"/"+member);
            string path=Path.Combine(directory,name+".ddsave");File.WriteAllBytes(path,bytes);return path;
        }
        private static void ExecuteCatalogPair(ConnectedExpeditionSession live,ConnectedExpeditionSession restored,ExpeditionSeat seat,ExpeditionCommandExampleV1 example)
        {
            Require(example.Assessment.Admissible,"Actual generated request unavailable: "+example.Command.Kind+"/"+example.Assessment.Disposition+"/"+example.Assessment.Diagnostic?.Code);
            foreach(var session in new[]{live,restored}) {
                Require(session.Submit(seat,example.Command).Response==ExpeditionResponse.Committed,"Generated native request failed: "+example.Command.Kind);
                var before=Bytes(CastingSimulation(session));
                Require(session.Submit(seat,example.Command).Response==ExpeditionResponse.Duplicate&&before.SequenceEqual(Bytes(CastingSimulation(session))),
                    "Generated exact retry spent or resolved twice.");
            }
            Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored))),"Strict-restored generated continuation diverged.");
        }
        private static void AssertFerryEmptyCatalog(ExpeditionCommandDescriptionV1 description)
        {
            string[] absent={"Inventory","Combat","Advancement","Ranged","SuppressionFire","DefensiveFormation","ExpeditionAssignment","HarvestSelection",
                "MiningSelection","ProspectingExposure","RouteMappingWork","IntimidatingPresence","HealingRite","SpellCast","Guidance","SanctuaryResponse","DivineInvocation"};
            Require(description.RequiredAbsentPayloads.SequenceEqual(absent.Select(x=>"Command."+x)),"Ferry exact native payload absence changed.");
            var rider=description.Parameters.Single(x=>x.ParameterPath=="Command.OverwatchRider");
            Require(rider.CodeFamily==typeof(OverwatchRider).FullName&&rider.Alternatives.Single().Code=="None","Ferry native no-rider constraint missing.");
        }
        private static void GuardCatalogTurn(ConnectedExpeditionSession session)
        {
            var s=CastingSimulation(session).Capture();string actor=s.Encounter.CurrentActor;
            var seat=actor==FerryWraithProfile.Actor?ExpeditionSeat.FerryOpponent:ExpeditionSeat.Player;
            if(s.Stances.Any(x=>x.ActorId==actor&&x.TurnOrdinal==s.Encounter.TurnOrdinal&&EncounterHistory.InCurrent(s,x.Revision)))return;
            Require(session.Submit(seat,new Command("catalog.guard."+s.Revision,actor,s.Revision,CommandKind.SelectCombatStance,
                combat:new CombatRequest(s.Encounter.CurrentTurnId,stance:(int)CombatStance.Guarded))).Response==ExpeditionResponse.Committed,
                "Genuine catalog preparation could not select Guarded.");
        }
        private static void AssertPendingCatalogDisclosure(ConnectedExpeditionSession session,Snapshot s,Command command,int line,string token,
            ExpeditionConstraintCodeV1 expected)
        {
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Static;
            var project=typeof(ConnectedExpeditionSession).GetMethod("TryProjectCatalogConstraintV1",flags);
            var observation=(Authority)typeof(ConnectedExpeditionSession).GetMethod("SeatGrant",flags).Invoke(session,new object[]{ExpeditionSeat.FerryOpponent});
            ExpeditionConstraintCodeV1 Check(Command c,Authority grant,bool mapped=true) {
                object[] args={s,grant,c,new NativeCommandConstraintV1(token,"engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs",line),null};
                Require((bool)project.Invoke(null,args)==mapped,"Pending origin escaped its exact operation binding.");
                return (ExpeditionConstraintCodeV1)args[4];
            }
            Require(Check(command,observation)==expected&&Check(command,null)==ExpeditionConstraintCodeV1.RequestUnavailable,
                "Pending explanation did not require independent observation rights.");
            var foreign=new Command("catalog.foreign",ConnectedExpeditionSession.Hero,s.Revision,command.Kind,command.Target,sanctuaryResponse:command.SanctuaryResponse);
            Require(Check(foreign,observation)==ExpeditionConstraintCodeV1.RequestUnavailable,"Foreign pending ownership was disclosed.");
            Check(new Command("catalog.wrong-kind",command.Actor,s.Revision,CommandKind.UseIntimidatingPresence),observation,false);
            if(line==100) {
                var wrongToken=new Command("catalog.wrong-token",command.Actor,s.Revision,command.Kind,"not-the-pending-token",sanctuaryResponse:command.SanctuaryResponse);
                Require(Check(wrongToken,observation)==ExpeditionConstraintCodeV1.RequestUnavailable,"Unknown token revealed the pending source restriction.");
                var wrongChoice=new Command("catalog.wrong-choice",command.Actor,s.Revision,command.Kind,command.Target,sanctuaryResponse:new SanctuaryResponseRequest(SanctuaryResponseKind.Forgo));
                Require(Check(wrongChoice,observation)==ExpeditionConstraintCodeV1.RequestUnavailable,"Forgo inherited a retarget-only explanation.");
            }
            // Detached permission/scope checks only; these are not reachable hidden-state-pair qualification.
        }
        private static void EndCatalogTurn(ConnectedExpeditionSession session)
        {
            GuardCatalogTurn(session);var s=CastingSimulation(session).Capture();string actor=s.Encounter.CurrentActor;
            var seat=actor==FerryWraithProfile.Actor?ExpeditionSeat.FerryOpponent:ExpeditionSeat.Player;
            Require(session.Submit(seat,new Command("catalog.end."+s.Revision,actor,s.Revision,CommandKind.EndRegularTurn,s.Encounter.CurrentTurnId))
                .Response==ExpeditionResponse.Committed,"Genuine catalog preparation could not end its actual turn.");
        }
        private static void AddAdmittedSpecialCatalogCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_special_catalog_genuine_claw_elections_and_dash",()=> {
                string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/melee-assessment/public-ferry-before-claw.ddsave",
                    "5a1eab68c3d484823a333012f58c29c3c42e9fbd59f40c16118a80abf6ae1f54","catalog-claw-before");
                var ready=NewFerryExpedition();ready.Restore(path);
                var read=ReadCombatCatalog(ready,ExpeditionSeat.FerryOpponent,FerryWraithProfile.Actor);
                var claw=read.Operations.Single(x=>x.VariantKey=="attack.ferry-claw");
                int targets=claw.Parameters.Single(x=>x.ParameterPath=="Command.Target").Alternatives.Count;
                Require(targets>0&&claw.Examples.Count==targets*6,"Exact creature source lost six embedded attack elections per visible target.");
                var initial=CastingSimulation(ready).Capture();var attacker=initial.Actors.Single(x=>x.Id==FerryWraithProfile.Actor);
                int executed=0,denied=0;
                foreach(var example in claw.Examples) {
                    Require(example.Command.Combat.FeatureId==FerryWraithProfile.Feature&&example.Command.Combat.WeaponId=="","Creature attack invented held-weapon fallback.");
                    var live=NewFerryExpedition();live.Restore(path);var restored=NewFerryExpedition();restored.Restore(path);
                    var target=initial.Actors.Single(x=>x.Id==example.Command.Target);
                    // The source permits five feet: independently use the declared one-cell reach.
                    bool inReach=Math.Abs((long)attacker.X-target.X)<=1&&Math.Abs((long)attacker.Y-target.Y)<=1;
                    if(!inReach) {
                        Require(!example.Assessment.Admissible&&example.Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.RangeConstraint,
                            "Visible out-of-reach target lost its truthful native denial.");
                        var stable=Bytes(CastingSimulation(live));
                        Require(live.Submit(ExpeditionSeat.FerryOpponent,example.Command).Response==ExpeditionResponse.Unavailable
                            &&stable.SequenceEqual(Bytes(CastingSimulation(live))),"Denied visible Claw changed state.");
                        denied++;continue;
                    }
                    ExecuteCatalogPair(live,restored,ExpeditionSeat.FerryOpponent,example);
                    Require(CastingSimulation(live).Capture().WorldIntervals.Single(x=>x.ActorId==FerryWraithProfile.Actor).ActionSpent,"Actual Claw did not spend native Action.");
                    executed++;
                }
                Require(executed==6&&denied==6,"Pinned genuine Claw lost its adjacent and distant visible target elections.");
                path=CatalogInput(directory,"2026-11-16-tac10-ferry-wraith-runtime/public-dash-checkpoint/public-dash.zip",
                    "f8f57a6fe47314d2d9384b7bab20c4f4396133855fb50d0bad9ad5757770baf5","catalog-dash-before","focused-build/saves/dash-companion-before.ddsave");
                var dashLive=NewFerryExpedition();dashLive.Restore(path);var dashRestored=NewFerryExpedition();dashRestored.Restore(path);
                read=ReadCombatCatalog(dashLive,ExpeditionSeat.Player,ConnectedExpeditionSession.Companion);
                var dash=read.Operations.Single(x=>x.VariantKey=="ferry.dash");AssertFerryEmptyCatalog(dash);
                Require(dash.Examples.Single().KnownCosts.Single().Trigger==ExpeditionCostTriggerV1.NativeActionExecution,"Dash payment was described as an attack.");
                ExecuteCatalogPair(dashLive,dashRestored,ExpeditionSeat.Player,dash.Examples.Single());
                var after=CastingSimulation(dashLive).Capture();
                Require(after.WorldIntervals.Single(x=>x.ActorId==ConnectedExpeditionSession.Companion).DashPaid,"Generated Dash did not retain actual payment.");
                var fresh=dashLive.DescribeCommandsV1(ExpeditionSeat.Player,ConnectedExpeditionSession.Companion,after.Revision).Operations.Single(x=>x.VariantKey=="ferry.dash");
                Require(fresh.Examples.Count==1&&fresh.Examples[0].Assessment.Disposition==ExpeditionAssessmentDispositionV1.Unavailable
                    &&fresh.Examples[0].Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.AllowanceUnavailable,
                    "Spent Action filtered the actual Dash token, lost its explanation or granted a second payment.");
            });
            cases.Add("int05_special_catalog_genuine_presence_subsets_and_ordinary_seal",()=> {
                string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/presence-facts/before-recovery-presence.ddsave",
                    "121d57bedcceb073be80a14c388018aaa8e8a91fe150f6d12afb866005c82615","catalog-presence-before");
                var ready=NewPostRecoveryExpedition();ready.Restore(path);
                var read=ReadCombatCatalog(ready,ExpeditionSeat.RecoveryOpponent,PostRecoveryEncounterDefinition.Actor);
                var presence=read.Operations.Single(x=>x.VariantKey=="presence.recovery-source");
                var domain=presence.Parameters.Single(x=>x.ParameterPath=="Command.IntimidatingPresence.TargetIds");
                Require(domain.Cardinality==ExpeditionCardinalityV1.List&&domain.Alternatives.Count==2&&presence.Examples.Count==3,
                    "Two source-visible party members did not produce their three nonempty subsets.");
                Require(presence.RequiredPresentPayloads.SequenceEqual(new[]{"Command.IntimidatingPresence"})
                    &&presence.ConditionalObligations.Single().Key=="presence.repeat_and_recharge","Fresh Presence lost payload or future obligation.");
                foreach(var example in presence.Examples) {
                    var live=NewPostRecoveryExpedition();live.Restore(path);var restored=NewPostRecoveryExpedition();restored.Restore(path);
                    ExecuteCatalogPair(live,restored,ExpeditionSeat.RecoveryOpponent,example);
                    var state=CastingSimulation(live).Capture();var use=state.FrightenedUses.Single(x=>x.CommandId==example.Command.Id);
                    Require(use.TargetIds.SequenceEqual(example.Command.IntimidatingPresence.TargetIds)
                        &&state.AbilityRecharges.Single(x=>x.ActorId==PostRecoveryEncounterDefinition.Actor&&x.AbilityId==FrightenedProfile.SourceId).Remaining==3,
                        "Generated Presence lost actual target set or native recharge.");
                }
                path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/boundary-facts/seal-before.ddsave",
                    "54fc97d2e7ee3ceea76a2737392594870fd2cdb345d2e7327735eacd167509fa","catalog-seal-before");
                var sealLive=NewFerryExpedition();sealLive.Restore(path);var sealRestored=NewFerryExpedition();sealRestored.Restore(path);
                read=ReadCombatCatalog(sealLive,ExpeditionSeat.Player,ConnectedExpeditionSession.Companion);
                var seal=read.Operations.Single(x=>x.VariantKey=="seal.tear-ordinary");AssertFerryEmptyCatalog(seal);
                Require(read.Operations.Single(x=>x.VariantKey=="seal.tear-tactical").Examples.Count==0,"Ordinary seal invented a tactical turn.");
                ExecuteCatalogPair(sealLive,sealRestored,ExpeditionSeat.Player,seal.Examples.Single());
                var after=CastingSimulation(sealLive).Capture();Require(after.FerryWraith.SealDestroyed,"Generated seal action did not tear the actual observed seal.");
                var torn=sealLive.DescribeCommandsV1(ExpeditionSeat.Player,ConnectedExpeditionSession.Companion,after.Revision).Operations.Single(x=>x.VariantKey=="seal.tear-ordinary");
                Require(torn.Examples.Count==1&&torn.Examples[0].Assessment.Disposition==ExpeditionAssessmentDispositionV1.Unavailable
                    &&torn.Examples[0].Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.PrerequisiteRequired,
                    "Already-torn state filtered visible seal, lost its explanation or permitted another tear.");
            });
            cases.Add("int05_special_catalog_genuine_sanctuary_forgo_retarget",()=> {
                string path=CatalogInput(directory,"2026-11-16-tac10-ferry-wraith-runtime/sanctuary-checkpoint/development-sanctuary.zip",
                    "328f6bfade08e10bea863ed78a1ef59e9c407439e361ae8e81329b0eba518042","catalog-sanctuary-before","regular/pending-source-claw.ddsave");
                foreach(bool retarget in new[]{false,true}) {
                    var live=NewFerryExpedition();live.Restore(path);var restored=NewFerryExpedition();restored.Restore(path);
                    var before=CastingSimulation(live).Capture();var pending=before.SanctuaryAdmissions.Single(x=>x.Pending);
                    var read=ReadCombatCatalog(live,ExpeditionSeat.FerryOpponent,FerryWraithProfile.Actor);
                    Require(read.Operations.Single(x=>x.VariantKey=="turn.end").Examples.Single().Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.ChoicePending,
                        "Owned actual Sanctuary decision lost its pending-choice explanation.");
                    AssertPendingCatalogDisclosure(live,before,read.Operations.Single(x=>x.VariantKey=="turn.end").Examples.Single().Command,
                        91,"SanctuaryChoicePending",ExpeditionConstraintCodeV1.ChoicePending);
                    Require(read.Operations.Where(x=>x.Kind==CommandKind.ResolveKnockout||x.Kind==CommandKind.RespondOpportunityAttack||x.Kind==CommandKind.RespondPress)
                        .All(x=>x.Examples.Count==0),"Higher-priority Sanctuary exposed queued combat decisions.");
                    Require(read.Operations.Single(x=>x.VariantKey=="sanctuary.retarget-opportunity").Examples.Count==0,"Regular source invented an OA retarget control.");
                    var response=read.Operations.Single(x=>x.VariantKey==(retarget?"sanctuary.retarget-regular":"sanctuary.forgo"));
                    Require(response.RequiredPresentPayloads.SequenceEqual(new[]{"Command.SanctuaryResponse"})&&response.RequiredAbsentPayloads.Contains("Command.Combat"),
                        "Sanctuary description let the caller replace captured combat elections.");
                    Require(read.Operations.Where(x=>x.Kind==CommandKind.RespondSanctuary)
                        .All(x=>x.Parameters.Single(p=>p.ParameterPath=="Command.SanctuaryResponse.Kind").Requirement==ExpeditionParameterRequirementV1.Required),
                        "Sanctuary constructor kind was advertised optional.");
                    var example=response.Examples.Single();
                    Require(example.Command.Target==pending.Id&&example.Command.Combat==null
                        &&(retarget?example.Command.SanctuaryResponse.TargetId!=pending.OriginalTargetId:example.Command.SanctuaryResponse.TargetId==""),
                        "Response invented pending identity or reused forbidden original target.");
                    ExecuteCatalogPair(live,restored,ExpeditionSeat.FerryOpponent,example);
                    var after=CastingSimulation(live).Capture();
                    Require(!after.SanctuaryAdmissions.Single(x=>x.Id==pending.Id).Pending,"Generated response left its original admission pending.");
                    if(!retarget)Require(after.RandomState==before.RandomState,"Forgo consumed a fresh random value.");
                }
            });
            cases.Add("int05_special_catalog_genuine_tactical_seal",()=> {
                string path=CatalogInput(directory,"2026-11-16-tac10-ferry-wraith-runtime/seal-checkpoint/development-seal.zip",
                    "6a69b36f95e4435705fb175030f7f16aebbfa76bb0752168af65f321d7ab2687","catalog-first-fire",
                    "genuine-seal/original-first-fire.ddsave");
                var live=NewFerryExpedition();live.Restore(path);bool completed=false;
                for(int i=0;i<12&&!completed;i++) {
                    var s=CastingSimulation(live).Capture();
                    if(live.View(ExpeditionSeat.Player).NextSeat==ExpeditionTurnSeat.FerryOpponent) {
                        Require(live.AdvanceAutomaticDefender().Response==ExpeditionResponse.Committed,"Actual seal preparation defender failed.");continue;
                    }
                    GuardCatalogTurn(live);s=CastingSimulation(live).Capture();string actor=s.Encounter.CurrentActor;
                    var catalog=live.DescribeCommandsV1(ExpeditionSeat.Player,actor,s.Revision);
                    var seal=catalog.Operations.Single(x=>x.VariantKey=="seal.tear-tactical");
                    var example=seal.Examples.SingleOrDefault(x=>x.Assessment.Admissible);
                    if(example==null){EndCatalogTurn(live);continue;}
                    AssertFerryEmptyCatalog(seal);
                    Require(catalog.Operations.Single(x=>x.VariantKey=="seal.tear-ordinary").Examples.Count==0,"Tactical context invented ordinary seal authority.");
                    string before=Path.Combine(directory,"catalog-tactical-seal-before.ddsave");live.Save(before);
                    var restored=NewFerryExpedition();restored.Restore(before);
                    ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,example);
                    var after=CastingSimulation(live).Capture();
                    Require(after.FerryWraith.SealDestroyed&&after.FerryWraith.Rupture!=null
                        &&after.WorldIntervals.Single(x=>x.ActorId==actor).ActionSpent&&after.RuleClock.Equals(s.RuleClock)&&after.RandomState==s.RandomState,
                        "Generated tactical tear lost payment, rupture, clock or RNG semantics.");completed=true;
                }
                Require(completed,"Genuine first-fire continuation did not reach generated tactical seal tear.");
            });
            cases.Add("int05_special_catalog_genuine_opportunity_sanctuary_denial",()=> {
                string path=CatalogInput(directory,"2026-11-16-tac10-ferry-wraith-runtime/seal-checkpoint/development-seal.zip",
                    "6a69b36f95e4435705fb175030f7f16aebbfa76bb0752168af65f321d7ab2687","catalog-opportunity-input",
                    "genuine-seal/original-first-fire.ddsave");
                var live=NewFerryExpedition();live.Restore(path);
                // Use the existing first-fire checkpoint before any ward admission. Cast through
                // the actual companion turn, then provoke before a regular Claw caches its save.
                EndCatalogTurn(live);GuardCatalogTurn(live);var castState=CastingSimulation(live).Capture();
                Require(castState.Encounter.CurrentActor==ConnectedExpeditionSession.Companion&&castState.Encounter.TurnOrdinal==2,
                    "Original first-fire source did not reach its actual caster turn.");
                Require(live.Submit(ExpeditionSeat.Player,new Command("catalog.ward.cast",ConnectedExpeditionSession.Companion,castState.Revision,
                    CommandKind.CastKnownSpell,ConnectedExpeditionSession.Hero,spellCast:new SpellCastRequest("sanctuary",SpellCastingProfile.FocusId,true)))
                    .Response==ExpeditionResponse.Committed,"Actual owned Sanctuary cast failed.");
                EndCatalogTurn(live);
                GuardCatalogTurn(live);var s=CastingSimulation(live).Capture();
                Require(s.Encounter.CurrentActor==ConnectedExpeditionSession.Hero&&s.Encounter.TurnOrdinal==3,"Actual warded departure turn was not reached.");
                Require(live.Submit(ExpeditionSeat.Player,new Command("catalog.ward.depart",ConnectedExpeditionSession.Hero,s.Revision,
                    CommandKind.TacticalStep,s.Encounter.CurrentTurnId,7,2)).Response==ExpeditionResponse.Committed,"Genuine warded departure failed.");
                s=CastingSimulation(live).Capture();var move=s.TacticalMoves.Single(x=>x.Pending);
                Require(move.Reactors[move.ResponseIndex]==FerryWraithProfile.Actor,"Departure did not produce the source-owned opportunity.");
                var take=live.DescribeCommandsV1(ExpeditionSeat.FerryOpponent,FerryWraithProfile.Actor,s.Revision).Operations
                    .Single(x=>x.VariantKey=="oa.take-ferry-feature").Examples.First(x=>x.Command.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome
                        &&x.Command.Combat.PressInstruction==PressHitInstruction.KeepExisting);
                Require(take.Assessment.Admissible&&live.Submit(ExpeditionSeat.FerryOpponent,take.Command).Response==ExpeditionResponse.Committed,
                    "Generated actual opportunity did not enter its native ward gate.");
                s=CastingSimulation(live).Capture();var pending=s.SanctuaryAdmissions.Single(x=>x.Pending);
                Require(pending.Source==SanctuaryAttackSource.Opportunity,"Generated occurrence did not produce an actual opportunity Sanctuary decision.");
                string before=Path.Combine(directory,"catalog-opportunity-sanctuary-before.ddsave");live.Save(before);
                var restored=NewFerryExpedition();restored.Restore(before);
                var read=ReadCombatCatalog(live,ExpeditionSeat.FerryOpponent,FerryWraithProfile.Actor);
                var denial=read.Operations.Single(x=>x.VariantKey=="sanctuary.retarget-opportunity");
                Require(denial.Support==ExpeditionOperationSupportV1.NativeUnavailable&&denial.Examples.Count>0
                    &&read.Operations.Single(x=>x.VariantKey=="sanctuary.retarget-regular").Examples.Count==0,"Actual opportunity lost its source-specific denial control.");
                foreach(var example in denial.Examples) {
                    Require(example.Assessment.Disposition==ExpeditionAssessmentDispositionV1.Unavailable
                        &&example.Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.PrerequisiteRequired,"Opportunity retarget lost its source restriction.");
                    AssertPendingCatalogDisclosure(live,s,example.Command,100,"SanctuaryRetargetOutsideOriginalSource",ExpeditionConstraintCodeV1.PrerequisiteRequired);
                    var stable=Bytes(CastingSimulation(live));
                    Require(live.Submit(ExpeditionSeat.FerryOpponent,example.Command).Response==ExpeditionResponse.Unavailable
                        &&stable.SequenceEqual(Bytes(CastingSimulation(live))),"Forbidden opportunity retarget changed state.");
                }
                var forgo=read.Operations.Single(x=>x.VariantKey=="sanctuary.forgo").Examples.Single();
                ExecuteCatalogPair(live,restored,ExpeditionSeat.FerryOpponent,forgo);
                var after=CastingSimulation(live).Capture();
                Require(!after.SanctuaryAdmissions.Single(x=>x.Id==pending.Id).Pending
                    &&!after.TacticalMoves.Single(x=>x.Id==move.Id).Pending&&after.RandomState==s.RandomState,
                    "Opportunity Forgo failed to finish the captured parent move without a fresh draw.");
            });
        }
    }
}
#endif
