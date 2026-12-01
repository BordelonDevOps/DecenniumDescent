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
        private static ExpeditionAssessmentV1 ReadRiteFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var before=Bytes(CastingSimulation(session));var read=session.AssessCommandV1(ExpeditionSeat.Player,c,ShortRestCapture(session).Revision);
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==49
                &&read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                "Rite fact failed: "+c.Id+"/"+string.Join(",",read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(before.SequenceEqual(Bytes(CastingSimulation(session))),"Rite assessment changed state.");
            Require(read.KnownFacts.Where(x=>x.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval).All(x=>
                x.Availability==ExpeditionFactAvailabilityV1.NotRetained),"Rite assessment reconstructed transaction-only facts.");
            var state=ShortRestCapture(session);var rite=state.HealingRites.Single(x=>x.CommandId==c.Id);
            Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                &&OperatorFact(read,"rite.target").Value.Identity==c.Target&&OperatorFact(read,"rite.rp.paid").Value.Integer==2
                &&OperatorFact(read,"rite.rp.before").Value.Integer-OperatorFact(read,"rite.rp.after").Value.Integer==2
                &&OperatorFact(read,"rite.stage.base.actual-gain").Value.Integer==rite.HpAfter-rite.HpBefore
                &&OperatorFact(read,"rite.stage.base.recorded").Value.Boolean==true,"Rite retained payment/HP/receipt differs.");
            if(!state.ConnectedClericCasting)Require(read.KnownFacts.Where(x=>x.Key.StartsWith("rite.origin.")).All(x=>
                x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),"Earlier profile invented a full casting origin.");
            else {
                var activity=state.CastingActivities.Single(x=>x.CommandId==c.Id);
                Require(OperatorFact(read,"rite.origin.epoch").Value.Identity==activity.Turn.EpochId
                    &&OperatorFact(read,"rite.origin.local-start").Value.Integer==activity.Turn.LocalStart
                    &&OperatorFact(read,"rite.origin.global-start").Value.Integer==activity.Turn.GlobalStart,"Rite lost its full retained origin.");
            }
            return read;
        }
        private static IReadOnlyList<ExpeditionFactV1> ProbeRiteFactsV1(Command c,Snapshot state,Authority observation)
        {
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            return (IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectRiteAssessmentFactsV1",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{state,c,observation,owner,state.Receipts.SingleOrDefault(x=>x.Id==c.Id&&x.Principal==owner.Principal),false});
        }
        private static void AssertFourStageRiteFactsV1(ConnectedExpeditionSession session,Command c,bool controls=false)
        {
            var read=ReadRiteFactsV1(session,c);var state=ShortRestCapture(session);
            foreach(string stage in new[]{"base","ground","radiance","aura"}) {
                string p="rite.stage."+stage+".";
                Require(OperatorFact(read,p+"recorded").Value.Boolean==true
                    &&OperatorFact(read,p+"actual-gain").Value.Integer==OperatorFact(read,p+"hp-after").Value.Integer-OperatorFact(read,p+"hp-before").Value.Integer,
                    "Recorded Rite stage lost its actual zero/positive gain: "+stage);
            }
            Require(OperatorFact(read,"rite.stage.base.hp-after").Value.Integer==OperatorFact(read,"rite.stage.ground.hp-before").Value.Integer
                &&OperatorFact(read,"rite.stage.ground.hp-after").Value.Integer==OperatorFact(read,"rite.stage.radiance.hp-before").Value.Integer
                &&OperatorFact(read,"rite.stage.radiance.hp-after").Value.Integer==OperatorFact(read,"rite.stage.aura.hp-before").Value.Integer,
                "Public Rite HP stages are not sequential.");
            var ground=state.Consecration.Healing.Single(x=>x.RiteCommandId==c.Id);var zone=state.Consecration.Zones.Single(x=>x.CommandId==ground.ZoneCommandId);
            Require(OperatorFact(read,"rite.stage.ground.zone-cause").Value.Identity==zone.CommandId
                &&OperatorFact(read,"rite.stage.ground.zone-cause").Causes.Single().Revision==zone.Revision
                &&OperatorFact(read,"rite.stage.radiance.cure-applied").Value.Boolean==false,"Retained terrain cause/empty cure differs.");
            if(!controls)return;
            var owner=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var noPatient=new Authority(owner.Principal,new[]{c.Actor},inventoryOwners:new[]{c.Actor});
            Require(ProbeRiteFactsV1(c,state,noPatient).Where(x=>x.Key.StartsWith("rite.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld
                &&x.Value==null&&x.Values==null&&x.Causes.Count==0),"Caster-only authority disclosed patient or payment history.");
            // Detached disclosure/integrity controls, not gameplay producers or supported saves.
            foreach(string causeKey in new[]{"rite.stage.ground.zone-cause","rite.stage.aura.acquired-revision"}) {
                long revision=OperatorFact(read,causeKey).Causes.Single().Revision;
                string scalar=causeKey.Contains("ground")?"rite.stage.ground.actual-gain":"rite.stage.aura.actual-gain";
                var foreign=state.Copy();foreign.Receipts=state.Receipts.Select(x=>x.Revision!=revision?x:new CommandReceipt {
                    Id=x.Id,Revision=x.Revision,Fingerprint=x.Fingerprint,Principal="TEST_ONLY.foreign" }).ToArray();
                var facts=ProbeRiteFactsV1(c,foreign,owner);
                Require(facts.Single(x=>x.Key==causeKey).Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&facts.Single(x=>x.Key==scalar).Availability==ExpeditionFactAvailabilityV1.Retained,"Foreign cause erased permitted healing or leaked cause.");
                var missing=state.Copy();missing.Receipts=state.Receipts.Where(x=>x.Revision!=revision).ToArray();facts=ProbeRiteFactsV1(c,missing,owner);
                Require(facts.Single(x=>x.Key==causeKey).Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&facts.Single(x=>x.Key==scalar).Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,"Missing protected proof disclosed cause or invented valid stage.");
            }
            var noBase=state.Copy();noBase.HealingRites=state.HealingRites.Where(x=>x.CommandId!=c.Id).ToArray();
            Require(ProbeRiteFactsV1(c,noBase,owner).Single(x=>x.Key=="rite.stage.base.recorded").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                "Missing required base row became a truthful optional absence.");
            session.SetSeatEnabled(ExpeditionSeat.Player,false);
            Require(session.AssessCommandV1(ExpeditionSeat.Player,c,state.Revision).KnownFacts.Count==0,"Revoked seat read retained Rite facts.");
            session.SetSeatEnabled(ExpeditionSeat.Player,true);
        }
        private static void AddAdmittedRiteFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_rite_facts_genuine_zero_restore_replay",()=> {
                ConnectedExpeditionSession Run(string name) {
                    string path=Path.Combine(directory,name);Directory.CreateDirectory(path);
                    var session=FundBishop(path,expedition:NewWorkControlExpedition());ReachClericOwnSlot(session);
                    var state=ShortRestCapture(session);var life=state.Lives.Single(x=>x.ActorId==ClericRpProfile.Actor);
                    Require(life.Hp==life.MaximumHp,"Actual rest did not restore the Rite patient.");
                    var c=new Command("rite.full-health",ClericRpProfile.Actor,state.Revision,CommandKind.UseHealingRite,ClericRpProfile.Actor);
                    BishopCommit(session,c);var read=ReadRiteFactsV1(session,c);
                    Require(OperatorFact(read,"rite.stage.base.actual-gain").Value.Integer==0,"Full-health Rite gained HP.");
                    foreach(string stage in new[]{"ground","radiance","aura"}) {
                        string p="rite.stage."+stage+".";
                        Require(OperatorFact(read,p+"recorded").Value.Boolean==false
                            &&read.KnownFacts.Where(x=>x.Key.StartsWith(p)&&x.Key!=p+"recorded").All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                            "Authorized absent rider was confused with a recorded zero stage: "+stage);
                    }
                    var before=Bytes(CastingSimulation(session));Require(session.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.Duplicate
                        &&before.SequenceEqual(Bytes(CastingSimulation(session))),"Rite retry spent RP/RNG twice.");
                    var signature=OperatorFactSignature(read);BishopCheckpoint(session,path,"rite-zero-paid");
                    Require(signature==OperatorFactSignature(ReadRiteFactsV1(session,c)),"Restored Rite facts differ.");
                    ClericCommit(session,ConnectedExpeditionSession.Hero,CommandKind.AdvanceClock,x:6,y:1);
                    foreach(var rite in ShortRestCapture(session).HealingRites)ReadRiteFactsV1(session,CommandHistory.Read(ShortRestCapture(session).Receipts.Single(x=>x.Id==rite.CommandId)));
                    BishopCheckpoint(session,path,"rite-zero-continued");return session;
                }
                var a=Run("rite-first");var b=Run("rite-replay");
                Require(Bytes(CastingSimulation(a)).SequenceEqual(Bytes(CastingSimulation(b))),"Genuine Rite route replay diverged.");
            });
        }
    }
}
#endif
