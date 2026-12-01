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
        private static readonly CommandKind[] ManagementDescriptionKinds={CommandKind.StartHavenAppraisal,CommandKind.StartHavenSale,
            CommandKind.PurchaseHavenMeal,CommandKind.StartExpeditionBill,CommandKind.CloseExpeditionEpisode,
            CommandKind.StartNextCharterPlan,CommandKind.AcceptNextCharter,CommandKind.StartCharterAttempt,CommandKind.ObserveCharterApproach};
        private static ExpeditionCommandDescriptionV1 ManagementDescription(ConnectedExpeditionSession live,string actor,CommandKind kind)
        {
            var sim=CastingSimulation(live);var before=Bytes(sim);
            var catalog=live.DescribeCommandsV1(ExpeditionSeat.Player,actor,sim.Capture().Revision);
            var descriptions=catalog.Operations.Where(d=>ManagementDescriptionKinds.Contains(d.Kind)).ToArray();
            Require(descriptions.Length==9&&descriptions.All(d=>d.VariantKey==d.Kind.ToString()&&d.VariantOrdinal==0),"Management fixed variants changed.");
            Require(before.SequenceEqual(Bytes(sim)),"Management description mutated simulation.");
            return descriptions.Single(d=>d.Kind==kind);
        }
        private static void AddAdmittedManagementCatalogCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_management_catalog_generated_connected_restore",()=>{
                var live=ConnectedExpeditionSession.Start();var replay=ConnectedExpeditionSession.Start();
                var missing=new SortedSet<string>(StringComparer.Ordinal);int generated=0;
                foreach(var native in QualityWalkthrough().Take(90)) {
                    var state=ShortRestCapture(live);
                    foreach(var actor in new[]{ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion}) {
                        var before=Bytes(CastingSimulation(live));
                        var catalog=live.DescribeCommandsV1(ExpeditionSeat.Player,actor,state.Revision);
                        foreach(var d in catalog.Operations.Where(d=>ManagementDescriptionKinds.Contains(d.Kind)))foreach(var e in d.Examples) {
                            bool protectedGeometry=(state.Revision==17&&d.Kind==CommandKind.StartHavenAppraisal)
                                ||(state.Revision==39&&d.Kind==CommandKind.StartExpeditionBill)
                                ||(state.Revision==53&&d.Kind==CommandKind.StartNextCharterPlan)
                                ||(state.Revision==68&&d.Kind==CommandKind.AcceptNextCharter)
                                ||(state.Revision==79&&d.Kind==CommandKind.StartCharterAttempt)
                                ||(state.Revision==83&&d.Kind==CommandKind.ObserveCharterApproach);
                            if(protectedGeometry)Require(e.Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.RequestUnavailable
                                &&e.Assessment.Diagnostic.Stage==null&&e.Assessment.InitialEligibility==null&&e.Assessment.CommitFeasibility==null,
                                "Service identity/report leaked protected location or native stage: "+state.Revision+"/"+d.Kind);
                            bool publicReport=(state.Revision==24&&d.Kind==CommandKind.StartHavenAppraisal)
                                ||(state.Revision==28&&d.Kind==CommandKind.StartHavenSale)
                                ||(state.Revision==30&&d.Kind==CommandKind.PurchaseHavenMeal)
                                ||(state.Revision==52&&d.Kind==CommandKind.StartExpeditionBill)
                                ||(state.Revision==53&&d.Kind==CommandKind.CloseExpeditionEpisode)
                                ||(state.Revision==67&&d.Kind==CommandKind.StartNextCharterPlan)
                                ||(state.Revision==78&&d.Kind==CommandKind.AcceptNextCharter);
                            if(publicReport)Require(e.Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.PrerequisiteRequired,
                                "Authorized exact report prerequisite was lost: "+state.Revision+"/"+d.Kind);
                            if(e.Assessment.Disposition==ExpeditionAssessmentDispositionV1.ProjectionUnavailable) {
                                var grant=(Authority)typeof(ConnectedExpeditionSession).GetMethod("SeatCommandGrant",BindingFlags.Instance|BindingFlags.NonPublic)
                                    .Invoke(live,new object[]{state,ExpeditionSeat.Player,e.Command});
                                grant=(Authority)typeof(ConnectedExpeditionSession).GetMethod("SubmissionGrantAfterHostPrefixV1",BindingFlags.Static|BindingFlags.NonPublic)
                                    .Invoke(null,new object[]{state,ExpeditionSeat.Player,e.Command,grant});
                                var diagnostic=CastingSimulation(live).AssessCommandFactsV1(grant,e.Command,state.Revision).Constraint;
                                missing.Add(d.Kind+"/"+diagnostic?.SourcePath+":"+diagnostic?.SourceLine+"/"+diagnostic?.NativeCode);
                            }
                        }
                        Require(before.SequenceEqual(Bytes(CastingSimulation(live))),"Generated management assessments mutated state.");
                    }
                    if(ManagementDescriptionKinds.Contains(native.Kind)) {
                        var d=ManagementDescription(live,native.Actor,native.Kind);var e=d.Examples.Single();
                        Require(CommandCanonicalOrderV1.Compare(e.Command,native)==0,"Generated request lost native parameters.");
                        Require(d.RequiredAbsentPayloads.Contains("Command.MiningSelection"),"Management lost its actual initial mining-payload mask.");
                        if(native.Kind==CommandKind.StartHavenSale) {
                            Require(d.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(1800),"Bilateral sale double-counted shared duration.");
                            Require(d.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.QuotedValue).Amount.Quantity==new RuleQuantity(7,3),"Quote rounded to payment.");
                            Require(d.KnownCosts.Single(c=>c.Key=="sale.tender").Amount.Quantity==new RuleQuantity(2),"Tender confused with quoted value.");
                        }
                        if(native.Kind==CommandKind.PurchaseHavenMeal) {
                            Require(d.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ConditionalAcquisition).Amount.Quantity==new RuleQuantity(2,3),"Meal acquisition changed.");
                            Require(d.KnownCosts.Single(c=>c.Key=="meal.reserved-tender").Kind==ExpeditionCostKindV1.ReservedInventory
                                &&d.KnownCosts.Single(c=>c.Key=="meal.reserved-serving").Amount.Quantity==new RuleQuantity(2,3),"Meal lost pre-advance reservations.");
                            Require(d.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ImmediateElapsedTime).Trigger==ExpeditionCostTriggerV1.NativeMealDelivery,"Conditional shared second became unconditional time.");
                        }
                        if(native.Kind==CommandKind.StartNextCharterPlan||native.Kind==CommandKind.AcceptNextCharter) {
                            Require(d.KnownCosts.All(c=>c.Kind!=ExpeditionCostKindV1.ReservedInventory),"Planned/designated support became reserved stock.");
                            var support=d.KnownCosts.Where(c=>c.Kind==ExpeditionCostKindV1.PlannedSupport||c.Kind==ExpeditionCostKindV1.NonexclusiveDesignation).ToArray();
                            Require(support.Length==4&&support.Count(c=>c.Amount.Quantity==new RuleQuantity(2))==2
                                &&support.Count(c=>c.Amount.Quantity==new RuleQuantity(4))==2,"Food partition or distinct water requirements changed.");
                        }
                        ExecuteCatalogPair(live,replay,ExpeditionSeat.Player,e);generated++;
                        var after=ShortRestCapture(live);
                        Require(after.RuleClock==state.RuleClock.AddSeconds(native.Kind==CommandKind.PurchaseHavenMeal?1:0),"Management start advanced unearned work or movement.");
                    } else {CommitVialRoute(live,native);CommitVialRoute(replay,native);}
                    Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(replay))),"Generated management continuation diverged.");
                    if(new long[]{23,27,30,51,52,53,66,67,78,83,85,86,88,90}.Contains(ShortRestCapture(live).Revision)) {
                        var path=Path.Combine(directory,"management-"+ShortRestCapture(live).Revision+".ddsave");live.Save(path);
                        var restored=ConnectedExpeditionSession.Start();restored.Restore(path);live=restored;
                        Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(replay))),"Management pending/report/return restore diverged.");
                    }
                }
                File.WriteAllLines(Path.Combine(directory,"unmapped-management-origins.txt"),missing);
                Require(generated==9,"Connected route did not execute all nine descriptions.");
                Require(missing.Count==0,"Unmapped management origins: "+string.Join(";",missing));
            });
            cases.Add("int05_management_catalog_terms_and_stock_separate",()=>{
                var live=ConnectedExpeditionSession.Start();foreach(var c in QualityWalkthrough().Take(26))CommitVialRoute(live,c);
                var actor=ConnectedExpeditionSession.Companion;var kind=CommandKind.StartHavenSale;
                var visible=ManagementDescription(live,actor,kind);
                Require(visible.KnownCosts.Any(c=>c.Kind==ExpeditionCostKindV1.QuotedValue),"Authorized current terms missing.");
                Require(visible.Parameters.Where(p=>p.ParameterPath=="Command.Target").Single().Alternatives.Single().Identity==TestOnlyHavenSaleProfile.OfferVersionId,"Service target lost.");
                var flags=BindingFlags.Instance|BindingFlags.NonPublic;
                var policy=typeof(ConnectedExpeditionSession).GetField("policy",flags).GetValue(live);
                var field=policy.GetType().GetField("havenSaleProfile",flags);var original=field.GetValue(policy);
                try {
                    field.SetValue(policy,new TestOnlyHavenSaleProfile(writtenExemption:false));
                    var denied=ManagementDescription(live,actor,kind);
                    Require(denied.Examples.Count==1&&!denied.Examples.Single().Assessment.Admissible,"Revoked offer vanished or became admissible.");
                    Require(denied.KnownCosts.All(c=>c.Kind==ExpeditionCostKindV1.ImmediateElapsedTime),"Revoked terms disclosed quote or reservations.");
                } finally {field.SetValue(policy,original);}
                Require(ManagementDescription(live,ConnectedExpeditionSession.Hero,kind).Examples.Count==0,"Buyer transaction authority became a different actor's candidate.");
                Require(ManagementDescription(live,ConnectedExpeditionSession.Hero,CommandKind.ObserveCharterApproach).Examples.Count==0,"Future attempt ID guessed.");
            });
        }
    }
}
#endif
