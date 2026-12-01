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
        private static ExpeditionAssessmentV1 ReadCloseFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);
            var read=session.AssessCommandV1(ExpeditionSeat.Player,c,sim.Capture().Revision);
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==23
                &&read.KnownFacts.All(x=>x.TemporalMeaning==ExpeditionTemporalMeaningV1.OriginalCommit
                    &&x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                "Close fact shape failed: "+string.Join(",",read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(before.SequenceEqual(Bytes(sim)),"Close assessment mutated simulation.");
            foreach(var f in read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.Retained))
                Require(f.Causes.Count==1&&f.Causes[0].OperationId==c.Id&&f.Causes[0].Revision==c.ExpectedRevision+1,
                    "Captured close fact lost its exact original close receipt.");
            return read;
        }

        private static IReadOnlyList<ExpeditionFactV1> ProbeCloseFactsV1(ConnectedExpeditionSession session,Command c,Snapshot state,Authority observation)
        {
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var receipt=state.Receipts.SingleOrDefault(x=>x.Id==c.Id&&x.Principal==owner.Principal);
            return (IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectCloseAssessmentFactsV1",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(session,new object[]{state,c,observation,owner,receipt,false});
        }

        private static void AddAdmittedCloseFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_close_facts_connected_restore_replay_and_continuation",()=> {
                var session=NewWorkControlExpedition();var replay=NewWorkControlExpedition();
                var route=QualityWalkthrough().Take(84).ToArray();var close=route.Single(x=>x.Kind==CommandKind.CloseExpeditionEpisode);
                Snapshot State()=>CastingSimulation(session).Capture();
                void Same()=>Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(replay))),"Close connected replay diverged.");
                void Restore(string label) {
                    string path=Path.Combine(directory,"close-facts-"+label+".ddsave");session.Save(path);var before=Bytes(CastingSimulation(session));
                    session=NewWorkControlExpedition();session.Restore(path);
                    Require(before.SequenceEqual(Bytes(CastingSimulation(session))),"Close restore changed simulation.");Same();
                    if(State().ExpeditionEpisodeClose!=null)ReadCloseFactsV1(session,close);
                }
                foreach(var c in route) {
                    if(c==close) {
                        var fresh=ReadCloseFactsV1(session,c);
                        Require(OperatorFact(fresh,"close.episode_id").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&fresh.KnownFacts.Where(x=>x.Key.StartsWith("close.stock.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                            "Fresh close invented retained facts or unbound stock authority.");Restore("before-close");
                    }
                    CommitVialRoute(session,c);CommitVialRoute(replay,c);Same();
                    if(State().ExpeditionEpisodeClose!=null) {
                        var read=ReadCloseFactsV1(session,close);var captured=State().ExpeditionEpisodeClose;
                        Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                            &&OperatorFact(read,"close.at").Value.Time==captured.ClosedAt
                            &&OperatorFact(read,"close.bill_report_revision").Value.Integer==52
                            &&OperatorFact(read,"close.outcome.metric").Value.Code=="RealizedNetExpedition"
                            &&OperatorFact(read,"close.outcome.net.copper").Value.Integer==2
                            &&OperatorFact(read,"close.outcome.net.met").Value.Boolean==false
                            &&OperatorFact(read,"close.outcome.gross.copper").Value.Integer==2
                            &&OperatorFact(read,"close.outcome.gross.met").Value.Boolean==true
                            &&OperatorFact(read,"close.profit.knowledge").Value.Code=="Unrepresented",
                            "Close financial history changed after continuing gameplay.");
                        Require(OperatorFact(read,"close.coverage.fields").Values.Select(x=>x.Code).SequenceEqual(Enum.GetNames(typeof(ExpeditionCloseField)))
                            &&read.KnownFacts.Count(x=>x.Key=="close.coverage.knowledge")==28,"Close coverage omitted a category.");
                        var stock=read.KnownFacts.Where(x=>x.Key=="close.stock.amount"&&x.Value!=null).ToArray();
                        foreach(var f in stock) {
                            var original=captured.Stock.Single(x=>x.Stock.Id==f.Instance.SubjectId).Stock;
                            Require(f.Value.Quantity==original.Amount&&f.Value.UnitId==original.UnitId,"Close stock was recaptured or changed units.");
                        }
                        Require(stock.Select(x=>x.Instance.PublicOrdinal).SequenceEqual(Enumerable.Range(0,stock.Length)),"Close stock ordinals exposed filtered rows.");
                        foreach(var f in read.KnownFacts.Where(x=>x.Key=="close.member.hp"))
                            Require(f.Value.Integer==(f.Instance.SubjectId==ConnectedExpeditionSession.Hero?26:8)&&f.Value.IntegerWidth==ExpeditionIntegerWidthV1.Int64,"Captured member life changed or narrowed.");
                    }
                    if(State().Revision==53)Restore("closed");
                    if(State().Revision==67)Restore("prepared");
                }
                Restore("continued");
                var beforeRetry=Bytes(CastingSimulation(session));Require(session.Submit(ExpeditionSeat.Player,close).Response==ExpeditionResponse.Duplicate,"Exact close retry lost its receipt.");
                Require(beforeRetry.SequenceEqual(Bytes(CastingSimulation(session))),"Close retry changed simulation.");Same();
                File.WriteAllText(Path.Combine(directory,"close-facts-connected.txt"),"84 genuine route commands; paired replay; four disk restores; retained close through plan, acceptance and next charter attempt. Target descriptors remain unimplemented.\n");
            });

            cases.Add("int05_close_facts_permissions_before_existence_and_integrity",()=> {
                var session=NewWorkControlExpedition();foreach(var c in QualityWalkthrough().Take(53))CommitVialRoute(session,c);
                var state=CastingSimulation(session).Capture();var close=QualityWalkthrough().Single(x=>x.Kind==CommandKind.CloseExpeditionEpisode);
                var owner=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                var narrow=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Hero});
                var full=ProbeCloseFactsV1(session,close,state,owner);var restricted=ProbeCloseFactsV1(session,close,state,narrow);
                Require(full.Single(x=>x.Key=="close.outcome.net.copper").Value.Integer==2
                    &&restricted.Where(x=>x.Key.StartsWith("close.outcome.")||x.Key.StartsWith("close.stock.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                    &&restricted.Where(x=>x.Key=="close.member.id").Single().Value.Identity==ConnectedExpeditionSession.Hero
                    &&restricted.Single(x=>x.Key=="close.coverage.fields").Values.Count==28
                    &&restricted.Where(x=>x.Key=="close.coverage.knowledge").Count()==28,
                    "Close permissions coupled financial/stock/member detail to independently visible coverage.");
                var absent=state.Copy();absent.ExpeditionEpisodeClose=null;
                var noClose=ProbeCloseFactsV1(session,close,absent,narrow);
                Require(noClose.Where(x=>x.Key.StartsWith("close.outcome.")||x.Key.StartsWith("close.stock.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                    &&noClose.Single(x=>x.Key=="close.episode_id").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                    "Missing report disclosed a protected subset or silently erased authorized retained history.");
                Require(ProbeCloseFactsV1(session,close,absent,owner).Where(x=>x.Key.StartsWith("close.stock.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                    "Unrelated visible inventory authorized missing captured stock.");
                var missingBill=state.Copy();missingBill.ExpeditionBills=Array.Empty<ExpeditionBillRecord>();
                Require(ProbeCloseFactsV1(session,close,missingBill,narrow).Where(x=>x.Key.StartsWith("close.outcome.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                    &&ProbeCloseFactsV1(session,close,missingBill,owner).Where(x=>x.Key.StartsWith("close.outcome.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable),
                    "Missing bill ignored independent disclosure authority.");
                var mismatch=state.Copy();mismatch.ExpeditionEpisodeClose=AlterClose(state.ExpeditionEpisodeClose,sourceRevision:state.ExpeditionEpisodeClose.SourceRevision+1);
                Require(ProbeCloseFactsV1(session,close,mismatch,owner).Single(x=>x.Key=="close.episode_id").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                    "Close accepted the wrong source boundary as its commit cause.");
                var foreign=new Authority("TEST_ONLY.foreign",new[]{ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion});
                Require(ProbeCloseFactsV1(session,close,state,foreign).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Foreign observer obtained close facts.");
                var policy=(TestOnlySharedWorldPolicy)typeof(ConnectedExpeditionSession).GetField("policy",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session);
                var access=typeof(TestOnlySharedWorldPolicy).GetField("expeditionCloseProfile",BindingFlags.Instance|BindingFlags.NonPublic);var original=access.GetValue(policy);
                try {
                    access.SetValue(policy,new TestOnlyExpeditionCloseProfile(evidenceAccessible:false));
                    Require(ProbeCloseFactsV1(session,close,state,owner).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                        &&ProbeCloseFactsV1(session,close,absent,owner).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Revoked close access distinguished hidden existence.");
                } finally {access.SetValue(policy,original);}
                access=typeof(TestOnlySharedWorldPolicy).GetField("expeditionBillProfile",BindingFlags.Instance|BindingFlags.NonPublic);original=access.GetValue(policy);
                try {
                    access.SetValue(policy,new TestOnlyExpeditionBillProfile(recordsAccessible:false));
                    var denied=ProbeCloseFactsV1(session,close,missingBill,owner);
                    Require(denied.Where(x=>x.Key.StartsWith("close.outcome.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                        &&denied.Single(x=>x.Key=="close.bill_id").Value.Identity==state.ExpeditionEpisodeClose.BillId,
                        "Revoked bill permission exposed missing bill or hid separately authorized bill identity.");
                } finally {access.SetValue(policy,original);}
            });

            cases.Add("int05_close_facts_captured_conditions_stock_and_filtered_ordinals",()=> {
                var session=NewWorkControlExpedition();foreach(var c in QualityWalkthrough().Take(53))CommitVialRoute(session,c);
                var state=CastingSimulation(session).Capture();var close=QualityWalkthrough().Single(x=>x.Kind==CommandKind.CloseExpeditionEpisode);
                var owner=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                var captured=state.ExpeditionEpisodeClose;var clone=state.Copy();
                // Detached representation probe, not a new saved/host-produced condition history.
                var members=captured.Members.Select(m=>new ExpeditionCloseMember(m.Life,m.X,m.Y,m.LastMovementRevision,m.AttainedLevels,
                    new[]{new ExpeditionCloseCondition("TEST_ONLY.captured."+m.ActorId,"Poisoned",false,false,null)})).ToArray();
                clone.ExpeditionEpisodeClose=AlterClose(captured,members:members);
                var narrow=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Hero},inventoryOwners:new[]{ConnectedExpeditionSession.Hero});
                var read=ProbeCloseFactsV1(session,close,clone,narrow);
                var condition=read.Single(x=>x.Key=="close.member.condition.kind");
                Require(condition.Value.Code=="Poisoned"&&condition.Instance.SubjectId==ConnectedExpeditionSession.Hero&&condition.Instance.PublicOrdinal==0
                    &&read.Single(x=>x.Key=="close.member.condition.effective").Value.Boolean==false,
                    "Captured condition used current state, leaked hidden member or preserved hidden ordinal.");
                var stocks=read.Where(x=>x.Key=="close.stock.amount"&&x.Value!=null).ToArray();
                Require(stocks.Length>0&&stocks.Select(x=>x.Instance.PublicOrdinal).SequenceEqual(Enumerable.Range(0,stocks.Length)),"Authorized stock subset lost compact order.");
                var water=captured.Stock.Single(x=>x.Stock.Id==PortableKitFixture.Water);
                clone.ExpeditionEpisodeClose=AlterClose(clone.ExpeditionEpisodeClose,stock:captured.Stock.Select(x=>x.Stock.Id!=water.Stock.Id?x:
                    new ExpeditionCloseStock(x.Provenance,new ResourceLot(x.Stock.Id,x.Stock.UnitId,new RuleQuantity(7,3),x.Stock.LocationId,x.Stock.CustodianId))));
                var amount=ProbeCloseFactsV1(session,close,clone,owner).Single(x=>x.Key=="close.stock.amount"&&x.Instance.SubjectId==water.Stock.Id);
                Require(amount.Value.Quantity==new RuleQuantity(7,3)&&amount.Value.UnitId==water.Stock.UnitId,"Captured fractional amount was replaced by current inventory.");
                members=captured.Members.Select(m=>new ExpeditionCloseMember(m.Life,m.X,m.Y,m.LastMovementRevision,m.AttainedLevels,
                    new[]{new ExpeditionCloseCondition("TEST_ONLY.unknown."+m.ActorId,"FutureCondition",false,false,null)})).ToArray();
                clone.ExpeditionEpisodeClose=AlterClose(captured,members:members);
                Require(ProbeCloseFactsV1(session,close,clone,narrow).Single(x=>x.Key=="close.member.condition.kind").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                    "Unregistered captured kind escaped the closed V1 code family.");
            });
        }
    }
}
#endif
