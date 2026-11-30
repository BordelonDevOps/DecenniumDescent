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
        // Isolated projection regressions below use detached copies of genuine public
        // states. Altered observation/record controls are not executable gameplay saves.
        private static ExpeditionFactV1 AttackProjectionProbe(Snapshot state,Command command,Authority observation,CommandReceipt receipt,string key)
        {
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
            var definitions=(System.Collections.IDictionary)typeof(ConnectedExpeditionSession).GetField("TacticalFactDefinitionsV1",flags).GetValue(null);
            var facts=new List<ExpeditionFactV1>();
            typeof(ConnectedExpeditionSession).GetMethod("ProjectAttackFactV1",flags)
                .Invoke(null,new object[]{facts,definitions[key],state,command,observation,observation,receipt,false});
            return facts.Single();
        }
        private static void AssertAttackFactShape(ExpeditionAssessmentV1 read)
        {
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==78,"Attack omitted a registered field.");
            foreach(var f in read.KnownFacts) {
                bool available=f.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent||f.Availability==ExpeditionFactAvailabilityV1.Retained;
                Require(f.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&f.Availability!=ExpeditionFactAvailabilityV1.Immediate,
                    "Attack projection failed or invented execution: "+f.Key+"/"+f.Availability);
                Require(available?(f.Cardinality==ExpeditionCardinalityV1.Scalar?f.Value!=null&&f.Value.Kind==f.ValueKind&&f.Values==null
                    :f.Value==null&&f.Values!=null&&f.Values.All(x=>x.Kind==f.ValueKind))
                    :f.Value==null&&f.Values==null&&f.Causes.Count==0&&f.Instance==null,"Attack value/context shape violated: "+f.Key);
            }
            Require(read.ConditionalObligations.Select(x=>x.Key).SequenceEqual(new[]{"attack.conditional_knockout","attack.conditional_press","sanctuary.conditional_response"}),
                "Attack lost separate conditional obligations.");
        }
        private static void AssertRetainedAttackFacts(ConnectedExpeditionSession session,ExpeditionSeat seat,Command command)
        {
            var sim=CastingSimulation(session);var state=sim.Capture();var before=Bytes(sim);
            var read=session.AssessCommandV1(seat,command,state.Revision);AssertAttackFactShape(read);
            var receipt=state.Receipts.Single(x=>x.Id==command.Id);var attack=state.MeleeAttacks.Single(x=>x.Revision==receipt.Revision);
            Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                &&OperatorFact(read,"attack.id").Value.Identity=="attack."+receipt.Revision
                &&OperatorFact(read,"attack.original_revision").Value.Integer==receipt.Revision
                &&OperatorFact(read,"attack.original_revision").Value.IntegerWidth==ExpeditionIntegerWidthV1.Int64
                &&OperatorFact(read,"attack.original_turn_ordinal").Value.Integer==attack.TurnOrdinal
                &&OperatorFact(read,"attack.original_turn_ordinal").Value.IntegerWidth==ExpeditionIntegerWidthV1.Int32
                &&OperatorFact(read,"attack.attacker_id").Value.Identity==command.Actor
                &&OperatorFact(read,"attack.target_id").Value.Identity==command.Target
                &&OperatorFact(read,"attack.weapon_or_feature_id").Value.Identity==attack.WeaponId
                &&OperatorFact(read,"attack.at").Value.Time==attack.At
                &&OperatorFact(read,"attack.hit").Value.Boolean==attack.Attack.Hit
                &&OperatorFact(read,"attack.critical").Value.Boolean==attack.Attack.Critical
                &&OperatorFact(read,"attack.incoming_damage.effective").Value.Integer==attack.Damage.Total
                &&OperatorFact(read,"attack.knockout_instruction").Value.Code==command.Combat.Knockout.ToString()
                &&OperatorFact(read,"attack.press_instruction").Value.Code==command.Combat.PressInstruction.ToString()
                &&OperatorFact(read,"attack.pending.current").Value.Boolean==attack.Pending,
                "Retained attack facts lost their actual native source or numeric width.");
            Require(!attack.Pending&&attack.ResolvedRevision==attack.Revision
                &&OperatorFact(read,"attack.resolving_revision").Value.Integer==attack.ResolvedRevision
                &&OperatorFact(read,"attack.resolving_revision").Causes.Single().OperationId==command.Id
                &&OperatorFact(read,"attack.id").Causes.Single().OperationId==command.Id
                &&OperatorFact(read,"attack.knockout_chosen").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                &&OperatorFact(read,"attack.resolved_at.historical").Availability==ExpeditionFactAvailabilityV1.NotRetained
                &&OperatorFact(read,"attack.resolved_at.actual").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                &&OperatorFact(read,"cost.action.count.actual").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                "Assessment invented a resolving time, chosen response or actual attempt delta.");
            foreach(string key in new[]{"life.hp.current","life.dead.current","life.temporary_hp.current","life.conditions.current","life.hp.delta.historical"})
                Require(OperatorFact(read,key).Availability==ExpeditionFactAvailabilityV1.Withheld&&OperatorFact(read,key).Instance==null,
                    "Visible attack target disclosed its private life: "+key);
            var press=TestOnlyClubAttackPolicy.ActivePress(state,command.Actor);
            if(press!=null&&press.ArmedRevision==attack.Revision) {
                Require(OperatorFact(read,"press.active.target_id.current").Value.Identity==attack.TargetId
                    &&OperatorFact(read,"press.active.armed_revision.current").Value.Integer==attack.Revision
                    &&OperatorFact(read,"press.active.expiry_boundary.current").Value.Time==press.ExpiresAt
                    &&OperatorFact(read,"press.active.target_id.current").Causes.Count==0,"Current Press lost its native link or gained a historical cause.");
            } else Require(OperatorFact(read,"press.active.target_id.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                "Expired/replaced Press was reparented to the old attack.");
            Require(before.SequenceEqual(Bytes(sim))&&session.Submit(seat,command).Response==ExpeditionResponse.Duplicate
                &&before.SequenceEqual(Bytes(sim)),"Attack assessment/retry changed authoritative state.");
        }
        private static void AddAdmittedAttackFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_attack_facts_sanctuary_original_and_resolving_causes",()=> {
                string archive=Path.Combine(Directory.GetCurrentDirectory(),"docs/unity/evidence/2026-11-16-tac10-ferry-wraith-runtime/sanctuary-checkpoint/development-sanctuary.zip");
                ConnectedExpeditionSession Load(string member,string expectedHash,string name) {
                    byte[] bytes;
                    using(var zip=System.IO.Compression.ZipFile.OpenRead(archive))
                    using(var stream=zip.GetEntry("regular/"+member+".ddsave").Open())
                    using(var memory=new MemoryStream()){stream.CopyTo(memory);bytes=memory.ToArray();}
                    using(var hash=System.Security.Cryptography.SHA256.Create())
                        Require(BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()==expectedHash,"Qualified Sanctuary input changed.");
                    string path=Path.Combine(directory,name+".ddsave");File.WriteAllBytes(path,bytes);
                    var result=NewFerryExpedition();result.Restore(path);return result;
                }
                foreach(var branch in new[]{
                    new{Member="forgo-resolved",Hash="d1d76cee7f749355a00791e06b7ef7f8d94ab0fd187a4bd847287da35be66086"},
                    new{Member="retarget-resolved",Hash="a8cf4e7dd59ca88715e8c9323b9cd80f4e38ba5779d328b7eb3adee61821ef27"}}) {
                    var qualified=Load(branch.Member,branch.Hash,branch.Member+"-qualified");var expected=CastingSimulation(qualified).Capture();
                    var resolved=expected.SanctuaryAdmissions.Last();
                    var response=CommandHistory.Read(expected.Receipts.Single(x=>x.Id==resolved.ResolutionCauseId));
                    if(resolved.ResolvedTargetId!="") {
                        var detached=CastingSimulation(qualified).Capture();detached.InventoryCombat=false;
                        var receipt=detached.Receipts.Single(x=>x.Id==resolved.SourceCommandId);var source=CommandHistory.Read(receipt);
                        var observation=new Authority(receipt.Principal,new[]{source.Actor,resolved.ResolvedTargetId});
                        var target=AttackProjectionProbe(detached,source,observation,receipt,"sanctuary.resolved_target_id");
                        Require(target.Availability==ExpeditionFactAvailabilityV1.Retained&&target.Value.Identity==resolved.ResolvedTargetId
                            &&target.Causes.Single().OperationId==response.Id
                            &&AttackProjectionProbe(detached,source,observation,receipt,"sanctuary.original_target_id").Availability==ExpeditionFactAvailabilityV1.Withheld,
                            "Independent resolved-target permission was conflated with protected original-target context.");
                        var hidden=new Authority(receipt.Principal,new[]{source.Actor});
                        Require(AttackProjectionProbe(detached,source,hidden,receipt,"sanctuary.resolved_target_id").Availability==ExpeditionFactAvailabilityV1.Withheld,
                            "Hidden resolved target was exposed by its old receipt.");
                    }
                    var sessions=new[]{Load("pending-source-claw","328f6bfade08e10bea863ed78a1ef59e9c407439e361ae8e81329b0eba518042",branch.Member+"-before"),
                        Load("pending-source-claw","328f6bfade08e10bea863ed78a1ef59e9c407439e361ae8e81329b0eba518042",branch.Member+"-restored")};
                    foreach(var current in sessions) {
                        var sim=CastingSimulation(current);var state=sim.Capture();var admission=state.SanctuaryAdmissions.Last();
                        var original=CommandHistory.Read(state.Receipts.Single(x=>x.Id==admission.SourceCommandId));
                        var detached=sim.Capture();detached.InventoryCombat=false;
                        var sourceReceipt=detached.Receipts.Single(x=>x.Id==original.Id);
                        Require(AttackProjectionProbe(detached,original,new Authority(sourceReceipt.Principal,new[]{original.Actor}),sourceReceipt,"sanctuary.resolved_target_id")
                            .Availability==ExpeditionFactAvailabilityV1.Withheld,"Hidden pending original exposed absence of a resolved target.");
                        var before=Bytes(sim);var pending=current.AssessCommandV1(ExpeditionSeat.FerryOpponent,original,state.Revision);AssertAttackFactShape(pending);
                        Require(pending.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                            &&OperatorFact(pending,"sanctuary.pending.current").Value.Boolean==true
                            &&OperatorFact(pending,"sanctuary.source_command_id").Value.Identity==original.Id
                            &&OperatorFact(pending,"sanctuary.admission_id").Causes.Single().OperationId==original.Id
                            &&OperatorFact(pending,"sanctuary.resolution_status").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&pending.KnownFacts.Where(x=>x.Key.StartsWith("attack.",StringComparison.Ordinal)).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable)
                            &&before.SequenceEqual(Bytes(sim)),"Pending Sanctuary was mistaken for an attack or resolution.");
                        Require(current.Submit(ExpeditionSeat.FerryOpponent,response).Response==ExpeditionResponse.Committed,"Qualified Sanctuary response failed through public submission.");
                        state=sim.Capture();before=Bytes(sim);
                        var history=current.AssessCommandV1(ExpeditionSeat.FerryOpponent,original,state.Revision);AssertAttackFactShape(history);
                        Require(history.KnownFacts.Where(x=>x.Key.StartsWith("attack.",StringComparison.Ordinal)).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable)
                            &&OperatorFact(history,"sanctuary.pending.current").Value.Boolean==false
                            &&OperatorFact(history,"sanctuary.source_command_id").Value.Identity==original.Id
                            &&OperatorFact(history,"sanctuary.resolution_command_id").Value.Identity==response.Id
                            &&OperatorFact(history,"sanctuary.resolution_status").Value.Code==resolved.Status.ToString()
                            &&OperatorFact(history,"sanctuary.resolved_revision").Value.Integer==state.Revision
                            &&OperatorFact(history,"sanctuary.resolved_revision").Causes.Single().OperationId==response.Id
                            &&OperatorFact(history,"sanctuary.admission_id").Causes.Single().OperationId==original.Id
                            &&before.SequenceEqual(Bytes(sim)),"Original blocked attack was reparented to the resolving response.");
                        if(resolved.ResolvedTargetId=="")Require(OperatorFact(history,"sanctuary.resolved_target_id").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                            "Forgone attack fabricated a resolved target.");
                        else Require(OperatorFact(history,"sanctuary.resolved_target_id").Value.Identity==resolved.ResolvedTargetId
                            &&state.MeleeAttacks.Any(x=>x.Revision==state.Revision&&x.TargetId==resolved.ResolvedTargetId),"Retarget lost its separate native attack/target.");
                        Require(before.SequenceEqual(Bytes(CastingSimulation(qualified)))
                            &&current.Submit(ExpeditionSeat.FerryOpponent,response).Response==ExpeditionResponse.Duplicate
                            &&before.SequenceEqual(Bytes(sim)),"Sanctuary continuation differs from retained genuine outcome or retried payment.");
                    }
                    Require(Bytes(CastingSimulation(sessions[0])).SequenceEqual(Bytes(CastingSimulation(sessions[1]))),"Sanctuary branch diverged after restore.");
                }
                var fallback=typeof(ConnectedExpeditionSession).GetMethod("UnavailableTacticalFactsV1",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
                var denied=(IReadOnlyList<ExpeditionFactV1>)fallback.Invoke(null,new object[]{CommandKind.AttackClub,ExpeditionFactAvailabilityV1.ProjectionUnavailable,true,false});
                Require(denied.Where(x=>x.Key.StartsWith("life.",StringComparison.Ordinal)&&!x.Key.StartsWith("life.event.",StringComparison.Ordinal))
                    .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Instance==null&&x.Value==null&&x.Values==null),
                    "Technical failure changed independently protected target-life disclosure.");
            });
            cases.Add("int05_attack_facts_actual_club_history_press_privacy_restore",()=> {
                var session=ConnectedExpeditionSession.Start();
                foreach(var input in QualityWalkthrough().Take(9))CommitVialRoute(session,input);
                var command=QualityWalkthrough().Skip(9).First();var sim=CastingSimulation(session);var initial=sim.Capture();
                string path=Path.Combine(directory,"club-facts-before.ddsave");session.Save(path);
                var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                foreach(var current in new[]{session,restored}) {
                    var source=CastingSimulation(current);var before=Bytes(source);
                    var fresh=current.AssessCommandV1(ExpeditionSeat.Player,command,initial.Revision);AssertAttackFactShape(fresh);
                    Require(fresh.Admissible&&OperatorFact(fresh,"attack.id").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(fresh,"life.hp.current").Availability==ExpeditionFactAvailabilityV1.Withheld
                        &&OperatorFact(fresh,"sanctuary.pending.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                        "Fresh attack invented history or exposed hidden target life.");
                    for(int i=0;i<3;i++)Require(OperatorFactSignature(fresh)==OperatorFactSignature(current.AssessCommandV1(ExpeditionSeat.Player,command,initial.Revision))
                        &&before.SequenceEqual(Bytes(source)),"Repeated attack assessment changed RNG/state or disclosure.");
                    var stale=current.AssessCommandV1(ExpeditionSeat.Player,command,initial.Revision-1);
                    Require(stale.KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Instance==null),"Stale attack leaked facts.");
                    Require(current.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Committed,"Actual club attack failed.");
                    AssertRetainedAttackFacts(current,ExpeditionSeat.Player,command);
                    var after=source.Capture();
                    Require(after.MeleeAttacks.Last().Attack.Hit&&TestOnlyClubAttackPolicy.ActivePress(after,command.Actor)!=null
                        &&after.RandomState!=initial.RandomState&&after.WorldIntervals.Single(x=>x.ActorId==command.Actor).ActionSpent,
                        "Genuine witness did not pay once, draw RNG and arm actual Press.");
                    var receipt=after.Receipts.Single(x=>x.Id==command.Id);
                    var detached=source.Capture();detached.InventoryCombat=false;
                    var noInventory=new Authority(receipt.Principal,new[]{command.Actor,command.Target});
                    Require(AttackProjectionProbe(detached,command,noInventory,receipt,"press.active.target_id.current").Value.Identity==command.Target
                        &&AttackProjectionProbe(detached,command,noInventory,receipt,"attack.id").Availability==ExpeditionFactAvailabilityV1.Withheld,
                        "Current Press acquired the separate physical weapon-inventory disclosure requirement.");
                    detached.MeleeAttacks=Array.Empty<MeleeAttackRecord>();
                    var owner=new Authority(receipt.Principal,detached.Actors.Select(x=>x.Id),inventoryOwners:detached.Clubs.Select(x=>x.OwnerId));
                    bool missingRequired=false;
                    try {AttackProjectionProbe(detached,command,owner,receipt,"attack.id");}
                    catch(System.Reflection.TargetInvocationException error) {missingRequired=error.InnerException is InvalidOperationException;}
                    Require(missingRequired,"Missing required attack history was silently treated as a blocked Sanctuary request.");
                    foreach(var input in QualityWalkthrough().Skip(10).Take(3))CommitVialRoute(current,input);
                    AssertRetainedAttackFacts(current,ExpeditionSeat.Player,command);
                    Require(TestOnlyClubAttackPolicy.ActivePress(source.Capture(),command.Actor)==null,"Press did not expire at its native boundary.");
                    current.SetSeatEnabled(ExpeditionSeat.Player,false);
                    var revoked=current.AssessCommandV1(ExpeditionSeat.Player,command,source.Capture().Revision);
                    Require(revoked.Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized&&revoked.KnownFacts.Count==0,"Current revocation exposed old attack facts.");
                    current.SetSeatEnabled(ExpeditionSeat.Player,true);
                }
                Require(Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&OperatorFactSignature(session.AssessCommandV1(ExpeditionSeat.Player,command,sim.Capture().Revision))
                        ==OperatorFactSignature(restored.AssessCommandV1(ExpeditionSeat.Player,command,sim.Capture().Revision)),"Club facts/continuation diverged across restore.");
            });
            cases.Add("int05_attack_facts_saved_claw_source_and_private_life",()=> {
                string input=Path.Combine(Directory.GetCurrentDirectory(),"docs/unity/evidence/2026-11-23-int05-admitted-command-surface/melee-assessment/public-ferry-before-claw.ddsave");
                byte[] bytes=File.ReadAllBytes(input);
                using(var hash=System.Security.Cryptography.SHA256.Create())
                    Require(BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()=="5a1eab68c3d484823a333012f58c29c3c42e9fbd59f40c16118a80abf6ae1f54","Retained genuine Claw predecessor changed.");
                string path=Path.Combine(directory,"claw-facts-before.ddsave");File.WriteAllBytes(path,bytes);
                var session=NewFerryExpedition();session.Restore(path);var restored=NewFerryExpedition();restored.Restore(path);
                var initial=CastingSimulation(session).Capture();
                var command=session.DiscoverCastingCommands(ExpeditionSeat.FerryOpponent,FerryWraithProfile.Actor)
                    .First(x=>x.Command.Kind==CommandKind.AttackCreatureFeature&&x.Query.Admissible).Command;
                foreach(var current in new[]{session,restored}) {
                    var sim=CastingSimulation(current);var before=Bytes(sim);
                    var fresh=current.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,initial.Revision);AssertAttackFactShape(fresh);
                    Require(fresh.Admissible&&OperatorFact(fresh,"attack.id").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(fresh,"life.hp.current").Availability==ExpeditionFactAvailabilityV1.Withheld
                        &&before.SequenceEqual(Bytes(sim)),"Claw preflight exposed target life or changed state.");
                    Require(current.Submit(ExpeditionSeat.FerryOpponent,command).Response==ExpeditionResponse.Committed,"Retained genuine Claw failed.");
                    AssertRetainedAttackFacts(current,ExpeditionSeat.FerryOpponent,command);
                    Require(sim.Capture().MeleeAttacks.Last().WeaponId==FerryWraithProfile.Feature
                        &&sim.Capture().RandomState!=initial.RandomState&&sim.Capture().WorldIntervals.Single(x=>x.ActorId==command.Actor).ActionSpent,
                        "Claw lost creature source, native RNG or paid Action.");
                }
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&OperatorFactSignature(session.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,CastingSimulation(session).Capture().Revision))
                        ==OperatorFactSignature(restored.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,CastingSimulation(restored).Capture().Revision)),
                    "Claw facts/outcome diverged across strict restore.");
            });
        }
    }
}
#endif
