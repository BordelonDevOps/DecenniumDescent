#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static CommandReceipt CloseBillOriginV1(Snapshot s,Authority authority,ExpeditionEpisodeCloseRecord report)
        {
            const string prefix="expedition.bill.";
            if(!report.BillId.StartsWith(prefix,StringComparison.Ordinal)||!long.TryParse(report.BillId.Substring(prefix.Length),NumberStyles.None,
                CultureInfo.InvariantCulture,out long revision)||revision<1||report.BillId!=prefix+revision.ToString(CultureInfo.InvariantCulture))
                throw new InvalidOperationException("Close report has an invalid bill origin.");
            var origin=OwnFactReceiptV1(s,authority,revision);
            if(origin==null) {
                if(!s.Receipts.Any(x=>x.Revision==revision))throw new InvalidOperationException("Required closing bill origin is missing.");
                return null;
            }
            var c=CommandHistory.Read(origin);
            if(c.Kind!=CommandKind.StartExpeditionBill||c.Actor!=s.ExpeditionBillCharter.RepresentativeId||c.Target!=TestOnlyExpeditionBillProfile.BillVersionId)
                throw new InvalidOperationException("Closing bill origin does not bind its declared source.");
            return origin;
        }

        private IReadOnlyList<ExpeditionFactV1> ProjectCloseAssessmentFactsV1(Snapshot s,Command c,
            Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            var facts=new List<ExpeditionFactV1>();
            foreach(string key in CloseFactKeysV1) {
                var definition=CloseFactDefinitionsV1[key];
                void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>facts.Add(new ExpeditionFactV1(definition,a));
                void Present(ExpeditionValueV1 value,ExpeditionFactInstanceV1 instance=null)=>facts.Add(new ExpeditionFactV1(definition,
                    ExpeditionFactAvailabilityV1.Retained,value,causes:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)},instance:instance));
                try {
                    if(conflict||!OwnPhysicalActorV1(s,observation,c.Actor)||c.Actor!=TestOnlyExpeditionCloseProfile.LeaderId
                        ||c.Target!=TestOnlyExpeditionBillProfile.EpisodeId||!policy.CloseReportAccessV1(s)
                        ||receipt!=null&&(authority==null||receipt.Principal!=authority.Principal||receipt.Id!=c.Id||receipt.Fingerprint!=c.Fingerprint)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    bool financial=key.StartsWith("close.outcome.",StringComparison.Ordinal);
                    if(financial&&(!OwnPhysicalActorV1(s,observation,s.ExpeditionBillCharter.RepresentativeId)||!policy.BillReportAccessV1(s,null))) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    bool member=key.StartsWith("close.member.",StringComparison.Ordinal),stock=key.StartsWith("close.stock.",StringComparison.Ordinal),mining=key.StartsWith("close.mining.",StringComparison.Ordinal);
                    var site=mining?ProjectMiningSite(s,observation):null;
                    if(mining&&(site==null||!site.ObservedLocally)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    // Current I_VIEW authorizes identities only; the amounts below remain the original captured stock.
                    var visible=stock?new HashSet<string>(ProjectItems(s,observation).Select(x=>x.Id),StringComparer.Ordinal):null;
                    if(stock&&(s.ExpeditionEpisodeClose==null||!s.ExpeditionEpisodeClose.Stock.Any(x=>visible.Contains(x.Provenance.LotId)))) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(receipt==null) {Absent();continue;}
                    var report=s.ExpeditionEpisodeClose;
                    if(report==null)throw new InvalidOperationException("Committed close has no required retained report.");
                    if(!policy.CloseReportAccessV1(s,report)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    var origin=CommandHistory.Read(receipt);
                    if(report.CommandId!=receipt.Id||report.CloseRevision!=receipt.Revision||report.CloserId!=c.Actor||report.EpisodeId!=c.Target
                        ||origin.Kind!=CommandKind.CloseExpeditionEpisode||origin.Actor!=report.CloserId||origin.Target!=report.EpisodeId)
                        throw new InvalidOperationException("Closing report does not bind its exact original receipt.");
                    if(financial) {
                        var billOrigin=CloseBillOriginV1(s,authority,report);
                        if(billOrigin==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        var bill=s.ExpeditionBills.SingleOrDefault(x=>x.Id==report.BillId);
                        if(bill==null||bill.StartRevision!=billOrigin.Revision||bill.WorkerId!=s.ExpeditionBillCharter.RepresentativeId
                            ||bill.Status!=ExpeditionBillStatus.Reconciled||bill.Report==null||bill.UpdatedRevision!=report.BillReportRevision)
                            throw new InvalidOperationException("Closing report has no exact reconciled bill.");
                        if(!policy.BillReportAccessV1(s,bill)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    }
                    if(member) {
                        var members=report.Members.Where(x=>OwnPhysicalActorV1(s,observation,x.ActorId)).ToArray();
                        if(members.Length==0) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        if(key.StartsWith("close.member.condition.",StringComparison.Ordinal)) {
                            var conditions=members.SelectMany(m=>m.Conditions.Select(condition=>(member:m,condition))).ToArray();
                            if(conditions.Length==0) {Absent();continue;}
                            for(int i=0;i<conditions.Length;i++) {
                                var row=conditions[i];Present(key=="close.member.condition.kind"?ExpeditionValueV1.OfCapturedConditionKindV1(row.condition.Kind)
                                    :ExpeditionValueV1.OfBoolean(row.condition.Effective),new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.CloseCondition,i,row.member.ActorId));
                            }
                        } else for(int i=0;i<members.Length;i++) {
                            var row=members[i];Present(key=="close.member.id"?ExpeditionValueV1.OfIdentity(row.ActorId)
                                :key=="close.member.dead"?ExpeditionValueV1.OfBoolean(row.Life.Dead)
                                :ExpeditionValueV1.OfInteger(key=="close.member.hp"?row.Life.Hp:key=="close.member.maximum_hp"?row.Life.MaximumHp:row.Life.TemporaryHp),
                                new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.CloseMember,i,row.ActorId));
                        }
                        continue;
                    }
                    if(stock) {
                        var rows=report.Stock.Where(x=>visible.Contains(x.Provenance.LotId)).ToArray();
                        if(rows.Length==0) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        for(int i=0;i<rows.Length;i++) {
                            var row=rows[i];Present(key=="close.stock.id"?ExpeditionValueV1.OfIdentity(row.Provenance.LotId)
                                :ExpeditionValueV1.OfQuantity(row.Stock.Amount,row.Stock.UnitId),new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.CloseStock,i,row.Provenance.LotId));
                        }
                        continue;
                    }
                    if(mining) {
                        var rows=report.MiningDispositions.Where(x=>site.Units.Any(unit=>unit.Id==x.UnitId)).ToArray();
                        if(rows.Length==0) {Absent();continue;}
                        for(int i=0;i<rows.Length;i++) {
                            var row=rows[i];Present(key=="close.mining.unit_id"?ExpeditionValueV1.OfIdentity(row.UnitId):ExpeditionValueV1.OfMiningUnitStatus(row.Status),
                                new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.MiningUnit,i,row.UnitId));
                        }
                        continue;
                    }
                    switch(key) {
                        case "close.episode_id":Present(ExpeditionValueV1.OfIdentity(report.EpisodeId));break;
                        case "close.at":Present(ExpeditionValueV1.OfTime(report.ClosedAt));break;
                        case "close.bill_id":Present(ExpeditionValueV1.OfIdentity(report.BillId));break;
                        case "close.bill_report_revision":Present(ExpeditionValueV1.OfInteger(report.BillReportRevision));break;
                        case "close.outcome.metric":Present(ExpeditionValueV1.OfExpeditionCloseMetric(report.Outcome.PrimaryMetric));break;
                        case "close.outcome.net.copper":Present(ExpeditionValueV1.OfInteger(report.Outcome.RealizedNetCopper));break;
                        case "close.outcome.net.met":Present(ExpeditionValueV1.OfBoolean(report.Outcome.PrimaryTargetMet));break;
                        case "close.outcome.gross.copper":Present(ExpeditionValueV1.OfInteger(report.Outcome.RealizedGrossCopper));break;
                        case "close.outcome.gross.met":Present(ExpeditionValueV1.OfBoolean(report.Outcome.GrossTargetMet));break;
                        case "close.profit.knowledge":Present(ExpeditionValueV1.OfUnrepresentedProfitV1());break;
                        case "close.coverage.fields":facts.Add(new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.Retained,
                            values:report.Coverage.Select(x=>ExpeditionValueV1.OfExpeditionCloseField(x.Field)),causes:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)}));break;
                        case "close.coverage.knowledge":for(int i=0;i<report.Coverage.Count;i++) {
                            var row=report.Coverage[i];Present(ExpeditionValueV1.OfExpeditionCloseKnowledge(row.Knowledge),
                                new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.CloseCoverage,i,row.Field.ToString()));
                            }break;
                        default:throw new InvalidOperationException("Unmapped closing report fact.");
                    }
                } catch(ArgumentException) {Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);}
                  catch(InvalidOperationException) {Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);}
                  catch(OverflowException) {Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);}
            }
            return Array.AsReadOnly(facts.ToArray());
        }
    }
}
#endif
