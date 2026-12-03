#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private bool TryProjectWorkCatalogConstraintV1(Snapshot s,Authority observation,Command c,
            NativeCommandConstraintV1 origin,out ExpeditionConstraintCodeV1 code)
        {
            code=ExpeditionConstraintCodeV1.RequestUnavailable;
            if(origin==null||!WorkCatalogKindsV1.Contains(c.Kind))return false;
            bool own=OwnPhysicalActorV1(s,observation,c.Actor);
            bool Bound(int line,string token)=>origin.SourceLine==line&&origin.NativeCode==token;
            bool fill=c.Kind==CommandKind.StartWaterFill||c.Kind==CommandKind.ResumeWaterFill;
            bool research=c.Kind==CommandKind.StartFormulaResearch||c.Kind==CommandKind.ResumeFormulaWork;
            bool manufacture=c.Kind==CommandKind.StartManufacturing||c.Kind==CommandKind.ResumeManufacturing;
            // Exact reached native PendingCalendarChoice guards. OWN_PENDING follows
            // the actual owning seat decision; command actor need not be its owner.
            bool pendingOrigin=research&&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs"&&Bound(1036,"TacticalChoicePending")
                ||manufacture&&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedManufacturing.cs"&&Bound(450,"TacticalChoicePending");
            if(pendingOrigin) {
                string acting=ActingActor(s,out var decision,out var id);
                if(own&&observation.Controls(acting)&&!string.IsNullOrEmpty(id)
                    &&(decision==ExpeditionDecisionKind.Sanctuary||decision==ExpeditionDecisionKind.Knockout
                        ||decision==ExpeditionDecisionKind.Opportunity||decision==ExpeditionDecisionKind.Press))
                    code=ExpeditionConstraintCodeV1.ChoicePending;
                return true;
            }
            bool PublicResearchKnowledge()=>own&&s.FormulaWork.Any(j=>j.WorkerId==c.Actor&&j.RecipeId==Recipe&&j.Kind==FormulaWorkKind.Research
                &&policy.ResearchOutcomeFactAccessV1(j.WorkerId,j.RecipeId,j.EvidenceId,j.MethodId)
                &&KnowledgeWorkOriginV1(s,observation,j,null)!=null);
            bool PublicBooking() {
                if(!own||!WorkControlSelected(s))return false;
                var jobs=s.WaterFills.Where(j=>j.WorkerId==c.Actor).Select(j=>j.Id)
                    .Concat(s.MiningAttempts.Where(j=>j.WorkerId==c.Actor).Select(j=>j.Id))
                    .Concat(s.FormulaWork.Where(j=>j.WorkerId==c.Actor&&j.Kind==FormulaWorkKind.Research).Select(j=>j.Id))
                    .Concat(s.ManufacturingOrders.Where(j=>j.WorkerId==c.Actor&&j.RecipeId==Recipe).Select(j=>j.Id)).ToArray();
                return s.Work.WorkerIntervals.Any(b=>b.WorkerId==c.Actor&&jobs.Contains(b.JobId)&&b.Start<=s.RuleClock&&b.End>s.RuleClock);
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Runtime/Core/SpellCastingProfile.cs"&&c.Kind==CommandKind.StartWaterFill) {
                // Exact GPT supplement: both hidden causes have the same protected projection.
                if(Bound(37,"ContaminationPropagationUnsupported"))return true;
                if(Bound(41,"ContaminationPropagationUnsupported"))return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedMining.cs"
                &&c.Kind==CommandKind.StartMining&&Bound(622,"MiningWorkerUnsupported")) {
                if(own&&c.Actor==Hero)code=ExpeditionConstraintCodeV1.OperationNotSelected;
                return true;
            }
            // Accepted PROFILE mapping /nativeMappings/51. The selected connected
            // profile exposes an empty assistant domain; no assistant state is read.
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedMining.cs"
                &&c.Kind==CommandKind.StartMining&&Bound(1130,"MiningAssistantRequiresSchema77")) {
                if(own&&WorkControlSelected(s))code=ExpeditionConstraintCodeV1.OperationNotSelected;
                return true;
            }
            // Accepted OWN_PENDING mapping /nativeMappings/131. Disclose only the
            // caller's invalid election for the independently visible current token.
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedManufacturing.cs"
                &&c.Kind==CommandKind.ResolveManufacturingQuality&&Bound(180,"NoManufacturingQualityChoice")) {
                string acting=ActingActor(s,out var decision,out var id);
                if(own&&WorkControlSelected(s)&&observation.Controls(acting)&&acting==c.Actor
                    &&decision==ExpeditionDecisionKind.ManufacturingQuality&&id==c.Target&&(c.X<1||c.X>2))
                    code=ExpeditionConstraintCodeV1.ChoiceUnavailable;
                return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedMining.cs"
                &&(c.Kind==CommandKind.StartMining||c.Kind==CommandKind.ResumeMining)&&Bound(625,"WorkerBusy")) {
                if(PublicBooking())code=ExpeditionConstraintCodeV1.ActorBusy;
                return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs"
                &&fill&&Bound(407,"ActorOutsideEncounter")) {
                if(own&&s.InventoryCombat&&s.Encounter!=null&&!s.Encounter.Order.Contains(c.Actor))code=ExpeditionConstraintCodeV1.ContextRequired;
                return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs") {
                // This compound ledger has no complete public projection.
                if(Bound(990,"OffCalendarActionAlreadySpent")&&(fill||research||manufacture||c.Kind==CommandKind.StartMining||c.Kind==CommandKind.ResumeMining))return true;
                if(Bound(1124,"TraversalRequiresStationaryInteraction")&&fill) {
                    if(own&&s.WorldTraversals.Any(t=>t.ActorId==c.Actor))code=ExpeditionConstraintCodeV1.ContextRequired;
                    return true;
                }
                if(Bound(1003,"ManufacturingChoicePending")&&(fill||research||manufacture||c.Kind==CommandKind.CancelManufacturing)) {
                    var actor=ActingActor(s,out var decision,out var id);
                    if(own&&observation.Controls(actor)&&decision==ExpeditionDecisionKind.ManufacturingQuality)code=ExpeditionConstraintCodeV1.ChoicePending;
                    return true;
                }
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs"
                &&(c.Kind==CommandKind.StartWaterFill&&Bound(71,"WorkerBusy")||c.Kind==CommandKind.ResumeWaterFill&&Bound(89,"WorkerBusy"))) {
                if(PublicBooking())code=ExpeditionConstraintCodeV1.ActorBusy;
                return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedFormulaResearch.cs"&&research) {
                // Station identity does not independently disclose its coordinates.
                if(Bound(166,"ResearchStationOutOfReach"))return true;
                if(c.Kind==CommandKind.StartFormulaResearch&&Bound(261,"FormulaAlreadyKnown")) {
                    if(PublicResearchKnowledge()&&FormulaResearchRules.Knows(s,c.Actor,Recipe))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                    return true;
                }
                if(c.Kind==CommandKind.StartFormulaResearch&&Bound(262,"WorkerBusy")) {
                    if(PublicBooking()||own&&s.FormulaWork.Any(j=>j.WorkerId==c.Actor&&j.Kind==FormulaWorkKind.Research
                        &&(j.Status==FormulaWorkStatus.Working||j.Status==FormulaWorkStatus.Paused||j.Status==FormulaWorkStatus.AwaitingCheck)))code=ExpeditionConstraintCodeV1.ActorBusy;
                    return true;
                }
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedManufacturing.cs"&&manufacture) {
                if(Bound(267,"ManufacturingStationOutOfReach"))return true;
                if(Bound(260,"ManufacturingCredentialMissing")) {
                    // Explain only independently disclosed absent knowledge; trade/tool credentials remain private.
                    if(PublicResearchKnowledge()&&!FormulaResearchRules.Knows(s,c.Actor,Recipe))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                    return true;
                }
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedConnectedRecipe4Batch.cs"
                &&c.Kind==CommandKind.StartManufacturing&&Bound(68,"ConnectedRecipe4BatchAlreadyDeclared")) {
                if(own&&s.ConnectedBatch!=null&&s.ManufacturingOrders.Any(j=>j.Id==s.ConnectedBatch.OrderId&&j.WorkerId==c.Actor&&j.RecipeId==Recipe))
                    code=ExpeditionConstraintCodeV1.WorkStateRequired;
                return true;
            }
            return false;
        }
    }
}
#endif
