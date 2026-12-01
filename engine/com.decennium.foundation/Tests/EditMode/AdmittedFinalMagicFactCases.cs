#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static ExpeditionAssessmentV1 ReadFinalMagicFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var before=Bytes(CastingSimulation(session));var read=session.AssessCommandV1(ExpeditionSeat.Player,c,ShortRestCapture(session).Revision);
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==(c.Kind==CommandKind.UseDivineInvocation?42:31)
                &&read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                "Final magic projection failed: "+c.Id+"/"+string.Join(",",read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(before.SequenceEqual(Bytes(CastingSimulation(session))),"Final magic assessment changed state.");
            Require(read.KnownFacts.Where(x=>x.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotRetained),
                "Magic read reconstructed original recharge or Action spending.");
            Require(read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent).All(x=>x.Causes.Count==0),"Current magic view inherited historical causes.");
            return read;
        }
        private static IReadOnlyList<ExpeditionFactV1> ProbeFinalMagicFactsV1(Command c,Snapshot state,Authority observation)
        {
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            return (IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectFinalMagicAssessmentFactsV1",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{state,c,observation,owner,state.Receipts.SingleOrDefault(x=>x.Id==c.Id&&x.Principal==owner.Principal),false});
        }
        private static void AssertFinalMagicFactsV1(ConnectedExpeditionSession session,Command c,bool controls=false)
        {
            var read=ReadFinalMagicFactsV1(session,c);var state=ShortRestCapture(session);
            var owner=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted,"Magic history lost its exact receipt.");
            if(c.Kind==CommandKind.UseDivineInvocation) {
                var use=state.BishopEntry.Invocations.Single(x=>x.CommandId==c.Id);
                Require(OperatorFact(read,"invocation.rp.paid").Value.Integer==3&&OperatorFact(read,"invocation.conviction.paid").Value.Integer==2
                    &&OperatorFact(read,"invocation.vent.actual").Value.Integer==Math.Min(1,use.DissonanceBefore)
                    &&OperatorFact(read,"invocation.requested-healing").Value.Integer==use.Die+2,"Invocation lost source payment/shared healing/vent.");
                foreach(var row in use.Recipients) {
                    var facts=read.KnownFacts.Where(x=>x.Instance?.SubjectId==row.TargetId).ToArray();
                    Require(facts.Length==5&&facts.Single(x=>x.Key=="invocation.recipient.hp-before").Value.Integer==row.HpBefore
                        &&facts.Single(x=>x.Key=="invocation.recipient.hp-after").Value.Integer==row.HpAfter
                        &&facts.Single(x=>x.Key=="invocation.recipient.actual-gain").Value.Integer==row.HpAfter-row.HpBefore
                        &&facts.All(x=>x.Instance.PublicOrdinal==use.Choice.TargetIds.ToList().IndexOf(row.TargetId)),"Invocation recipient HP/order differs.");
                }
                if(use.Choice.CurePreference==RadianceCurePreference.None)Require(read.KnownFacts.Where(x=>x.Key.StartsWith("invocation.cure.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                    "Invocation invented a selected cure where there was no election.");
                if(controls) {
                    var onlyCaster=new Authority(owner.Principal,new[]{c.Actor},inventoryOwners:new[]{c.Actor});var filtered=ProbeFinalMagicFactsV1(c,state,onlyCaster);
                    Require(filtered.Single(x=>x.Key=="invocation.rp.paid").Value.Integer==3
                        &&filtered.Where(x=>x.Key.StartsWith("invocation.recipient.")).All(x=>x.Instance.SubjectId==c.Actor&&x.Instance.PublicOrdinal==0),
                        "Denied recipient erased own payment or leaked hidden row count/ordinal.");
                    var absent=state.Copy();absent.AbilityRecharges=state.AbilityRecharges.Where(x=>x.AbilityId!=BishopProfile.Invocation).ToArray();
                    Require(ProbeFinalMagicFactsV1(c,absent,owner).Single(x=>x.Key=="invocation.recharge.current").Value.Integer==0,"Invocation current view lost its native absent-counter zero.");
                }
            } else {
                var zone=state.Consecration.Zones.Single(x=>x.CommandId==c.Id);
                Require(OperatorFact(read,"consecrate.center-x").Value.Integer==zone.X&&OperatorFact(read,"consecrate.center-y").Value.Integer==zone.Y
                    &&OperatorFact(read,"consecrate.rp.before").Value.Integer-OperatorFact(read,"consecrate.rp.after").Value.Integer==2
                    &&OperatorFact(read,"consecrate.expires-at").Value.Time==zone.ExpiresAt,"Terrain lost exact paid cell/deadline.");
                var protectedFact=OperatorFact(read,"consecrate.attack-contributions");
                Require(protectedFact.Availability==ExpeditionFactAvailabilityV1.Withheld&&protectedFact.Value==null&&protectedFact.Values==null&&protectedFact.Causes.Count==0,
                    "Terrain disclosed hidden attack contribution population.");
                if(zone.End==ConsecrationEnd.Active) {
                    Require(new[]{"consecrate.end.at","consecrate.end.revision","consecrate.end.cause"}.All(x=>OperatorFact(read,x).Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                        "Active terrain invented an ending.");
                    var fresh=new Command(c.Id+".fresh",c.Actor,state.Revision,CommandKind.UseConsecrate,consecrate:c.GetConsecrateRequest());
                    var current=ProbeFinalMagicFactsV1(fresh,state,owner);
                    Require(current.Single(x=>x.Key=="consecrate.current.center").Availability==ExpeditionFactAvailabilityV1.ObservedCurrent
                        &&current.Single(x=>x.Key=="consecrate.at").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                        "Current visible terrain incorrectly required an original receipt.");
                } else {
                    var endFact=OperatorFact(read,"consecrate.end.at");var ending=state.Receipts.Single(x=>x.Revision==zone.EndRevision);
                    Require(endFact.Value.Time==zone.EndAt&&(ending.Principal==owner.Principal
                        ?endFact.Causes.Single().OperationId==ending.Id&&endFact.Causes.Single().Revision==ending.Revision:endFact.Causes.Count==0),
                        "Ended terrain lost its actual time or independently permitted resolving cause.");
                }
                if(controls) {
                    var absent=state.Copy();absent.AbilityRecharges=state.AbilityRecharges.Where(x=>x.AbilityId!=ConsecrationProfile.Consecrate).ToArray();
                    Require(ProbeFinalMagicFactsV1(c,absent,owner).Single(x=>x.Key=="consecrate.recharge.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                        "Terrain invented Invocation's absent-counter zero.");
                    var fallback=(IReadOnlyList<ExpeditionFactV1>)typeof(ConnectedExpeditionSession).GetMethod("UnavailableRequestedFactsV1",BindingFlags.Static|BindingFlags.NonPublic)
                        .Invoke(null,new object[]{c,ExpeditionFactAvailabilityV1.ProjectionUnavailable,true,true});
                    Require(fallback.Single(x=>x.Key=="consecrate.attack-contributions").Availability==ExpeditionFactAvailabilityV1.Withheld,"Terrain fallback leaked protected population availability.");
                    if(zone.End!=ConsecrationEnd.Active) {
                        var foreign=state.Copy();foreign.Receipts=state.Receipts.Select(x=>x.Revision!=zone.EndRevision?x:new CommandReceipt {
                            Id=x.Id,Revision=x.Revision,Fingerprint=x.Fingerprint,Principal="TEST_ONLY.foreign" }).ToArray();
                        var hidden=ProbeFinalMagicFactsV1(c,foreign,owner);
                        Require(hidden.Single(x=>x.Key=="consecrate.end.at").Value.Time==zone.EndAt
                            &&hidden.Single(x=>x.Key=="consecrate.end.at").Causes.Count==0
                            &&hidden.Where(x=>x.Key=="consecrate.end.cause"||x.Key=="consecrate.end.revision").All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                            "Foreign ending cause erased allowed scalar or leaked identity.");
                        var missing=state.Copy();missing.Receipts=state.Receipts.Where(x=>x.Revision!=zone.EndRevision).ToArray();hidden=ProbeFinalMagicFactsV1(c,missing,owner);
                        Require(hidden.Single(x=>x.Key=="consecrate.end.at").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable
                            &&hidden.Where(x=>x.Key=="consecrate.end.cause"||x.Key=="consecrate.end.revision").All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                            "Missing protected ending proof bypassed disclosure order.");
                        var noOriginal=state.Copy();noOriginal.Consecration=state.Consecration.WithZones(Array.Empty<ConsecrationZone>());
                        hidden=ProbeFinalMagicFactsV1(c,noOriginal,owner);
                        Require(hidden.Single(x=>x.Key=="consecrate.end.at").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable
                            &&hidden.Where(x=>x.Key=="consecrate.end.cause"||x.Key=="consecrate.end.revision").All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                            "Missing original terrain disclosed unproven resolving-cause availability.");
                    }
                }
            }
            var bytes=Bytes(CastingSimulation(session));Require(session.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.Duplicate
                &&bytes.SequenceEqual(Bytes(CastingSimulation(session))),"Final magic exact retry paid or rolled twice.");
        }
        private static void AddAdmittedFinalMagicFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_final_magic_original_consecration_checkpoint_history",()=> {
                var fresh=NewWorkControlExpedition();var before=Bytes(CastingSimulation(fresh));
                var unelected=new Command("invocation.before-earning",ClericRpProfile.Actor,ShortRestCapture(fresh).Revision,CommandKind.UseDivineInvocation,
                    divineInvocation:new DivineInvocationRequest(new[]{ClericRpProfile.Actor}));
                var current=fresh.AssessCommandV1(ExpeditionSeat.Player,unelected,ShortRestCapture(fresh).Revision);
                Require(OperatorFact(current,"invocation.recharge.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                    &&OperatorFact(current,"invocation.rp.paid").Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&before.SequenceEqual(Bytes(CastingSimulation(fresh))),"Pre-earned Bishop current view was confused with Invocation history permission.");
                // Genuine retained predecessor inputs; not a fresh campaign or any of the five final paths.
                string root=Path.Combine(Directory.GetCurrentDirectory(),"docs/unity/evidence/2026-11-23-int05-admitted-command-surface/rite-facts/saves/focused/cases/chr05_consecration_genuine_paid_zone_rite_and_expiry");
                foreach(string name in new[]{"consecration-rite","consecration-expired"}) {
                    var session=NewConsecrationExpedition();session.Restore(Path.Combine(root,name+".ddsave"));
                    var state=ShortRestCapture(session);var c=CommandHistory.Read(state.Receipts.Single(x=>x.Id=="consecrate.first"));
                    AssertFinalMagicFactsV1(session,c,true);var signature=OperatorFactSignature(ReadFinalMagicFactsV1(session,c));
                    if(name=="consecration-rite") {
                        // Detached replacement-binding probe; no claim of a lawful early recharge or supported replacement save.
                        var owner=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                        var changed=state.Copy();var zone=state.Consecration.Zones.Single();var origin=state.CastingActivities.Single(x=>x.CommandId=="consecrate.rite");
                        var command=new Command("terrain.detached-replacement",c.Actor,state.Revision,CommandKind.UseConsecrate,consecrate:new ConsecrateRequest(zone.X+1,zone.Y));
                        long revision=state.Revision+1;var epoch=WorldTiming.FindEpoch(state,origin.Turn.EpochId);
                        var next=new ConsecrationZone(command.Id,revision,c.Actor,zone.X+1,zone.Y,state.RuleClock,true,origin.Turn.EpochId,origin.Turn.LocalStart,
                            epoch.Start(origin.Turn.LocalStart+3L*epoch.Order.Count),3);
                        changed.Revision=revision;changed.Receipts=state.Receipts.Append(new CommandReceipt {Id=command.Id,Revision=revision,Principal=owner.Principal,
                            Fingerprint=(string)typeof(Command).GetProperty("Fingerprint",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(command)}).ToArray();
                        changed.CastingActivities=state.CastingActivities.Append(new CastingActivityRecord(command.Id,revision,origin.Turn,state.RuleClock,CastingActivityKind.MagicalClassAbility)).ToArray();
                        changed.Consecration=state.Consecration.WithZones(new[]{zone.Finish(ConsecrationEnd.Replacement,revision,state.RuleClock),next});
                        var facts=ProbeFinalMagicFactsV1(c,changed,owner);
                        Require(facts.Single(x=>x.Key=="consecrate.end.cause").Value.Identity==command.Id
                            &&facts.Single(x=>x.Key=="consecrate.center-x").Value.Integer==zone.X
                            &&facts.Single(x=>x.Key=="consecrate.current.center").Value.GridCell.Value.X==zone.X+1,
                            "Current replacement terrain was relabeled as the old historical cell, or its ending lost the exact new receipt.");
                        changed.Consecration=state.Consecration.WithZones(new[]{zone.Finish(ConsecrationEnd.Replacement,revision,state.RuleClock)});
                        Require(ProbeFinalMagicFactsV1(c,changed,owner).Single(x=>x.Key=="consecrate.end.at").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                            "Replacement ending accepted an absent replacement zone.");
                    }
                    BishopCheckpoint(session,directory,"int05-"+name);
                    Require(signature==OperatorFactSignature(ReadFinalMagicFactsV1(session,c)),"Original-profile terrain facts changed across another strict restore.");
                }
            });
        }
    }
}
#endif
