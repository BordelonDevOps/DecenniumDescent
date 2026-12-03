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
        private static ExpeditionAssessmentV1 ReadPresenceFacts(ConnectedExpeditionSession session,Command c)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);
            var read=session.AssessCommandV1(ExpeditionSeat.RecoveryOpponent,c,sim.Capture().Revision);
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==65,"Presence fixed field shape incomplete.");
            foreach(var f in read.KnownFacts) {
                Require(f.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&f.Availability!=ExpeditionFactAvailabilityV1.Immediate,
                    "Presence projection failed or fabricated execution: "+f.Key+"/"+f.Availability);
                if(f.Key.StartsWith("presence.target.save.",StringComparison.Ordinal))Require(f.Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&f.Value==null&&f.Values==null&&f.Instance==null&&f.Causes.Count==0,"Source owner learned private target save detail.");
            }
            Require(before.SequenceEqual(Bytes(sim)),"Presence assessment mutated native state.");return read;
        }
        private static ExpeditionAssessmentV1 AssertPresenceRechargeDenialV1(ConnectedExpeditionSession session,Command request)
        {
            var sim=CastingSimulation(session);var before=sim.Capture();var bytes=Bytes(sim);
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
            var type=typeof(ConnectedExpeditionSession);
            var grant=(Authority)type.GetField("RecoveryOpponentGrant",flags).GetValue(null);
            NativeCommandAssessmentV1 native;ExpeditionAssessmentV1 read;
#if HEADLESS_TESTS
            var auditType=typeof(NativeReadInspectionV1).Assembly.GetType("Decennium.Foundation.NativeReadAuditV1",true);
            using(var audit=(IDisposable)auditType.GetMethod("Begin",flags).Invoke(null,null))
#endif
            {
                native=sim.AssessCommandFactsV1(grant,request,before.Revision);
                read=session.AssessCommandV1(ExpeditionSeat.RecoveryOpponent,request,before.Revision);
                var collections=new[]{session.DescribeCommandsV1(ExpeditionSeat.RecoveryOpponent,request.Actor,before.Revision).Operations,
                    session.DiscoverCommandsV1(ExpeditionSeat.RecoveryOpponent,request.Actor,before.Revision).Operations,
                    session.DescribeChoicesV1(ExpeditionSeat.RecoveryOpponent,request.Actor,before.Revision).Operations};
                foreach(var operations in collections) {
                    var presence=operations.Single(x=>x.Kind==CommandKind.UseIntimidatingPresence);
                    Require(presence.Examples.Count==3&&presence.Examples.All(x=>x.Assessment.Disposition==ExpeditionAssessmentDispositionV1.Unavailable
                        &&x.Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.RechargeRequired
                        &&x.Assessment.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeEligibility
                        &&x.Assessment.InitialEligibility==false&&x.Assessment.CommitFeasibility==null),
                        "Own recharging Presence catalog/discovery/choices lost its truthful source-bound diagnostic.");
                }
#if HEADLESS_TESTS
                var instance=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                Require((long)auditType.GetProperty("ScopeEntries",instance).GetValue(audit)>0
                    &&((long[])auditType.GetMethod("Attempts",instance).Invoke(audit,null)).All(x=>x==0),
                    "Presence recharge public reads attempted prohibited work.");
#endif
            }
            // Test-owned canonical encoding/validation stays outside the measured API boundary.
            Require(OperatorFactSignature(read)==OperatorFactSignature(ReadPresenceFacts(session,request)),
                "Audited Presence read and separately checked fact projection diverged.");
            Require(native.Status==NativeAssessmentStatusV1.Unavailable&&native.InitialEligibility==false&&native.CommitFeasibility==null
                &&native.Constraint?.NativeCode=="IntimidatingPresenceRecharging"
                &&native.Constraint.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedFrightened.cs"
                &&native.Constraint.SourceLine==56&&native.NativeEnforcementStage==NativeAssessmentEnforcementStageV1.NativeEligibility
                &&native.ProhibitedCallAttempts.Count==9&&native.ProhibitedCallAttempts.All(x=>x==0)
                &&read.Disposition==ExpeditionAssessmentDispositionV1.Unavailable&&read.Diagnostic?.Code==ExpeditionConstraintCodeV1.RechargeRequired
                &&read.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeEligibility&&read.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.ObservedCurrent
                &&read.InitialEligibility==false&&read.CommitFeasibility==null&&bytes.SequenceEqual(Bytes(sim)),
                "Owned current recharge disagreed with the exact native denial or mutated state.");
            // Detached disclosure controls only; no new host grant or gameplay state.
            var mapper=type.GetMethod("TryProjectMagicCatalogConstraintV1",flags);
            foreach(var observation in new Authority[]{null,new Authority("TEST_ONLY.host",new[]{ConnectedExpeditionSession.Companion}),
                new Authority("TEST_ONLY.other-presence-principal",new[]{request.Actor})}) {
                object[] args={before,observation,request,native.Constraint,default(ExpeditionConstraintCodeV1)};
                Require((bool)mapper.Invoke(null,args)&&(ExpeditionConstraintCodeV1)args[4]==ExpeditionConstraintCodeV1.RequestUnavailable,
                    "Presence recharge leaked across its own source-seat disclosure boundary.");
                var diagnostic=(ExpeditionDiagnosticV1)typeof(ExpeditionDiagnosticV1).GetConstructors(
                    System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Single()
                    .Invoke(new object[]{args[4],ExpeditionDiagnosticStageV1.NativeEligibility,ExpeditionFactAvailabilityV1.ObservedCurrent});
                var protectedRead=(ExpeditionAssessmentV1)typeof(ExpeditionAssessmentV1).GetConstructors(
                    System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Single()
                    .Invoke(new object[]{before.Revision,"TEST_ONLY.presence-projection-control",request.Actor,request.Kind,true,
                        ExpeditionAssessmentDispositionV1.Unavailable,diagnostic,false,null,null,null,null});
                Require(protectedRead.InitialEligibility==null&&protectedRead.CommitFeasibility==null
                    &&protectedRead.Diagnostic.Stage==null&&protectedRead.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.Withheld,
                    "Protected Presence reason exposed its native progress.");
            }
            var noOwnUse=before.Copy();noOwnUse.FrightenedUses=Array.Empty<FrightenedUseRecord>();
            object[] noHistory={noOwnUse,grant,request,native.Constraint,default(ExpeditionConstraintCodeV1)};
            Require((bool)mapper.Invoke(null,noHistory)&&(ExpeditionConstraintCodeV1)noHistory[4]==ExpeditionConstraintCodeV1.RequestUnavailable,
                "Source control alone exposed recharge without its exact own-use disclosure route.");
            var noOwnReceipt=before.Copy();
            noOwnReceipt.Receipts=noOwnReceipt.Receipts.Where(receipt=>!before.FrightenedUses.Any(use=>
                use.ActorId==request.Actor&&use.SourceId==FrightenedProfile.SourceId
                &&receipt.Id==use.CommandId&&receipt.Revision==use.Revision&&receipt.Principal==grant.Principal)).ToArray();
            object[] noReceipt={noOwnReceipt,grant,request,native.Constraint,default(ExpeditionConstraintCodeV1)};
            Require((bool)mapper.Invoke(null,noReceipt)&&(ExpeditionConstraintCodeV1)noReceipt[4]==ExpeditionConstraintCodeV1.RequestUnavailable,
                "Owned source use disclosed recharge without its exact same-principal receipt proof.");
            var unrelated=new Command("presence-recharge-wrong-kind",request.Actor,before.Revision,CommandKind.EndRegularTurn);
            object[] wrong={before,grant,unrelated,native.Constraint,default(ExpeditionConstraintCodeV1)};
            Require(!(bool)mapper.Invoke(null,wrong),"Presence recharge origin mapped to an unrelated operation.");
            var actual=session.SubmitCommandV1(ExpeditionSeat.RecoveryOpponent,request);
            Require(actual.Disposition==ExpeditionSubmissionDispositionV1.Rejected&&actual.CoreExecutionReached
                &&actual.Legacy.Response==ExpeditionResponse.Unavailable&&actual.MatchingReceiptRevision==null
                &&actual.DetailAvailability==ExpeditionResultDetailAvailabilityV1.Available
                &&actual.Diagnostic?.Code==ExpeditionConstraintCodeV1.RechargeRequired
                &&actual.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeEligibility
                &&actual.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.Immediate
                &&bytes.SequenceEqual(Bytes(sim)),"Actual recharging Presence rejection changed state or lost its exact diagnostic.");
            var nativeRejected=sim.Execute(grant,request);
            Require(nativeRejected.Outcome==Outcome.Rejected&&nativeRejected.Code=="IntimidatingPresenceRecharging"
                &&bytes.SequenceEqual(Bytes(sim))&&sim.Capture().RandomState==before.RandomState
                &&sim.Capture().RuleClock==before.RuleClock&&sim.Capture().Revision==before.Revision
                &&sim.Capture().Receipts.Length==before.Receipts.Length,
                "Presence recharge rejection consumed RNG/time or fabricated a receipt.");
            return read;
        }
        private static void AssertPresencePendingDenialV1(ConnectedExpeditionSession session)
        {
            var sim=CastingSimulation(session);var state=sim.Capture();var before=Bytes(sim);
            const string source=PostRecoveryEncounterDefinition.Actor;
            var move=state.TacticalMoves.Single(x=>x.Pending);
            Require(state.Encounter.CurrentActor!=source&&move.Reactors[move.ResponseIndex]==source,
                "Genuine pending decision must belong to Recovery during another actor's regular turn.");
            var c=new Command("presence-pending-denial",source,state.Revision,CommandKind.UseIntimidatingPresence,
                intimidatingPresence:new IntimidatingPresenceRequest(new[]{ConnectedExpeditionSession.Hero}));
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
            var type=typeof(ConnectedExpeditionSession);var grant=(Authority)type.GetField("RecoveryOpponentGrant",flags).GetValue(null);
            NativeCommandAssessmentV1 native;ExpeditionAssessmentV1 read;
#if HEADLESS_TESTS
            var auditType=typeof(NativeReadInspectionV1).Assembly.GetType("Decennium.Foundation.NativeReadAuditV1",true);
            using(var audit=(IDisposable)auditType.GetMethod("Begin",flags).Invoke(null,null))
#endif
            {
                native=sim.AssessCommandFactsV1(grant,c,state.Revision);
                read=session.AssessCommandV1(ExpeditionSeat.RecoveryOpponent,c,state.Revision);
                var collections=new[]{session.DescribeCommandsV1(ExpeditionSeat.RecoveryOpponent,source,state.Revision).Operations,
                    session.DiscoverCommandsV1(ExpeditionSeat.RecoveryOpponent,source,state.Revision).Operations,
                    session.DescribeChoicesV1(ExpeditionSeat.RecoveryOpponent,source,state.Revision).Operations};
                foreach(var ops in collections) {
                    var presence=ops.Single(x=>x.Kind==CommandKind.UseIntimidatingPresence);
                    // CURRENT_TURN is an own regular-turn recipe selector, not the owned OA response turn.
                    // The selected descriptor and independently authorized recipient domain remain present.
                    var domain=presence.Parameters.Single(x=>x.ParameterPath=="Command.IntimidatingPresence.TargetIds");
                    Require(presence.Support==ExpeditionOperationSupportV1.Selected&&presence.Examples.Count==0
                        &&domain.Alternatives.Select(x=>x.Identity).SequenceEqual(new[]{ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion}),
                        "Presence response-only context invented regular-turn examples or lost its authorized recipient domain.");
                }
#if HEADLESS_TESTS
                var instance=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                var counts=(long[])auditType.GetMethod("Attempts",instance).Invoke(audit,null);
                Require((long)auditType.GetProperty("ScopeEntries",instance).GetValue(audit)>0&&counts.Length==9&&counts.All(x=>x==0),
                    "Presence pending public reads attempted prohibited work.");
#endif
            }
            Require(native.Status==NativeAssessmentStatusV1.Unavailable&&native.Constraint?.NativeCode=="TacticalChoicePending"
                &&native.Constraint.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedFrightened.cs"&&native.Constraint.SourceLine==45
                &&native.NativeEnforcementStage==NativeAssessmentEnforcementStageV1.NativeEligibility&&native.InitialEligibility==false&&native.CommitFeasibility==null
                &&native.ProhibitedCallAttempts.Count==9&&native.ProhibitedCallAttempts.All(x=>x==0)
                &&read.Diagnostic?.Code==ExpeditionConstraintCodeV1.ChoicePending&&read.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeEligibility
                &&read.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.ObservedCurrent&&before.SequenceEqual(Bytes(sim)),
                "Presence pending read disagreed with its native guard or changed canonical state.");
            var mapper=type.GetMethod("TryProjectMagicCatalogConstraintV1",flags);
            foreach(var observer in new Authority[]{null,new Authority("TEST_ONLY.host",new[]{ConnectedExpeditionSession.Companion})}) {
                object[] args={state,observer,c,native.Constraint,default(ExpeditionConstraintCodeV1)};
                Require((bool)mapper.Invoke(null,args)&&(ExpeditionConstraintCodeV1)args[4]==ExpeditionConstraintCodeV1.RequestUnavailable,
                    "A foreign pending decision was disclosed by the Presence origin.");
            }
            // Detached missing-choice control only; never submitted or saved.
            var noChoice=state.Copy();noChoice.TacticalMoves=Array.Empty<TacticalMoveRecord>();
            object[] absent={noChoice,grant,c,native.Constraint,default(ExpeditionConstraintCodeV1)};
            Require((bool)mapper.Invoke(null,absent)&&(ExpeditionConstraintCodeV1)absent[4]==ExpeditionConstraintCodeV1.RequestUnavailable,
                "Source ownership alone disclosed a pending-choice cause.");
            var actual=session.SubmitCommandV1(ExpeditionSeat.RecoveryOpponent,c);
            Require(actual.Disposition==ExpeditionSubmissionDispositionV1.Rejected&&actual.CoreExecutionReached
                &&actual.Legacy.Response==ExpeditionResponse.Unavailable&&actual.MatchingReceiptRevision==null
                &&actual.DetailAvailability==ExpeditionResultDetailAvailabilityV1.Available
                &&actual.Diagnostic?.Code==ExpeditionConstraintCodeV1.ChoicePending&&actual.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeEligibility
                &&actual.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.Immediate&&before.SequenceEqual(Bytes(sim)),
                "Actual Presence pending rejection changed canonical state or lost its truthful diagnostic.");
        }
        private static void AddAdmittedPresenceFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_presence_facts_recovery_target_subsets_restore_recharge",()=> {
                const string source=PostRecoveryEncounterDefinition.Actor,hero=ConnectedExpeditionSession.Hero,ally=ConnectedExpeditionSession.Companion;
                var ready=EnterPostRecoveryExpedition(directory);
                // Exact genuine pre-first-Start OA route from exp07_post_recovery_initial_reaction_and_carried_spending.
                string entryPath=Path.Combine(directory,"presence-pending-entry.ddsave");ready.Save(entryPath);
                var entry=ShortRestCapture(ready);
                Require(entry.Encounter.CurrentActor==ally,"Original Recovery entry actor changed.");
                PostRecoveryCommit(ready,new Command("presence-pending-stance",ally,entry.Revision,CommandKind.SelectCombatStance,
                    combat:new CombatRequest(entry.Encounter.CurrentTurnId,stance:(int)CombatStance.Aggressive)));
                entry=ShortRestCapture(ready);
                PostRecoveryCommit(ready,new Command("presence-pending-leave",ally,entry.Revision,CommandKind.TacticalStep,entry.Encounter.CurrentTurnId,2,3));
                AssertPresencePendingDenialV1(ready);
                string pendingPath=Path.Combine(directory,"presence-pending-owned-oa.ddsave");ready.Save(pendingPath);ready.Restore(pendingPath);
                AssertPresencePendingDenialV1(ready);ready.Restore(entryPath);
                for(int i=0;i<5&&ShortRestCapture(ready).Encounter.CurrentActor!=source;i++) {PostRecoveryChooseStance(ready);PostRecoveryEnd(ready);}
                Require(ShortRestCapture(ready).Encounter.CurrentActor==source,"Genuine Recovery source turn not reached.");
                PostRecoveryChooseStance(ready);
                string path=Path.Combine(directory,"presence-facts-before-use.ddsave");ready.Save(path);
                foreach(var targets in new[]{new[]{hero},new[]{ally},new[]{hero,ally}}) {
                    var session=NewPostRecoveryExpedition();session.Restore(path);
                    var restored=NewPostRecoveryExpedition();restored.Restore(path);
                    var c=new Command("presence-facts-use-"+targets.Length+"-"+targets[0],source,ShortRestCapture(session).Revision,
                        CommandKind.UseIntimidatingPresence,intimidatingPresence:new IntimidatingPresenceRequest(targets));
                    foreach(var current in new[]{session,restored}) {
                        var fresh=ReadPresenceFacts(current,c);
                        Require(fresh.Admissible&&fresh.ConditionalObligations.Count==0,"Fresh source use unavailable or invented retained future descriptor.");
                        PostRecoveryCommit(current,c);var paid=ShortRestCapture(current);var use=paid.FrightenedUses.Last();var read=ReadPresenceFacts(current,c);
                        Require(OperatorFact(read,"presence.use.id").Value.Identity==use.Id
                            &&OperatorFact(read,"presence.use.command_id").Causes.Single().OperationId==c.Id
                            &&OperatorFact(read,"presence.targets").Values.Select(x=>x.Identity).SequenceEqual(use.TargetIds)
                            &&OperatorFact(read,"presence.recharge.remaining.current").Value.Integer==3
                            &&OperatorFact(read,"presence.recharge.remaining.after_attempt").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&read.ConditionalObligations.Single().Key=="presence.repeat_and_recharge",
                            "Presence use lost exact causal/list/current recharge separation.");
                        // Detached missing-history control only; never submitted or saved.
                        var missing=paid.Copy();missing.FrightenedUses=Array.Empty<FrightenedUseRecord>();
                        var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
                        var type=typeof(ConnectedExpeditionSession);var grant=(Authority)type.GetField("RecoveryOpponentGrant",flags).GetValue(null);
                        var receipt=missing.Receipts.Single(x=>x.Id==c.Id);
                        var descriptors=(ExpeditionConditionalObligationV1[])type.GetMethod("PresenceObligationsV1",flags)
                            .Invoke(null,new object[]{missing,c,grant,receipt});
                        var broken=(IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectTacticalAssessmentFactsV1",flags)
                            .Invoke(null,new object[]{missing,c,grant,grant,receipt,false,true,source,ExpeditionDecisionKind.None,""});
                        Require(descriptors.Length==0&&broken.Single(x=>x.Key=="presence.use.id").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable
                            &&broken.Where(x=>x.Key.StartsWith("presence.target.save.",StringComparison.Ordinal)).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                            "Missing required Presence history invented a descriptor or private target disclosure.");
                        var fallback=(IReadOnlyList<ExpeditionFactV1>)type.GetMethod("UnavailableTacticalFactsV1",flags)
                            .Invoke(null,new object[]{CommandKind.UseIntimidatingPresence,ExpeditionFactAvailabilityV1.ProjectionUnavailable,true,true});
                        Require(fallback.Where(x=>x.Key.StartsWith("presence.target.save.",StringComparison.Ordinal)).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                            "Technical fallback changed fixed target-save privacy.");
                        var before=Bytes(CastingSimulation(current));
                        Require(current.Submit(ExpeditionSeat.RecoveryOpponent,c).Response==ExpeditionResponse.Duplicate
                            &&before.SequenceEqual(Bytes(CastingSimulation(current))),"Presence duplicate spent or rolled again.");
                        var end=new Command("presence-facts-end",source,paid.Revision,CommandKind.EndRegularTurn,paid.Encounter.CurrentTurnId);
                        PostRecoveryCommit(current,end);
                        for(int i=0;i<5&&ShortRestCapture(current).Encounter.CurrentActor!=source;i++) {PostRecoveryChooseStance(current);PostRecoveryEnd(current);}
                        var after=ShortRestCapture(current);var recharge=after.AbilityRecharges.Single(x=>x.ActorId==source&&x.AbilityId==FrightenedProfile.SourceId);
                        Require(after.Encounter.CurrentActor==source&&recharge.Remaining==2,"Native own-start recharge did not progress.");
                        var recharging=new Command(c.Id+".recharging",source,after.Revision,CommandKind.UseIntimidatingPresence,
                            intimidatingPresence:new IntimidatingPresenceRequest(targets));
                        AssertPresenceRechargeDenialV1(current,recharging);
                        read=ReadPresenceFacts(current,c);
                        Require(OperatorFact(read,"presence.use.local_start").Value.Integer==use.LocalStart
                            &&OperatorFact(read,"presence.recharge.remaining.current").Value.Integer==2
                            &&OperatorFact(read,"presence.recharge.last_local_start.current").Value.Integer==recharge.LastLocalStart,
                            "Current recharge was reconstructed as original use or rebound its local start.");
                        var endRead=current.AssessCommandV1(ExpeditionSeat.RecoveryOpponent,end,after.Revision);
                        Require(OperatorFact(endRead,"presence.recharge.remaining.current").Value.Integer==2,
                            "EndRegularTurn incorrectly required automatic-defender identity for owned Recovery recharge.");
                        Require(current.AssessCommandV1(ExpeditionSeat.Player,c,after.Revision).KnownFacts.Count==0,"Player inherited source receipt rights.");
                        Require(current.AssessCommandV1(ExpeditionSeat.RecoveryOpponent,c,after.Revision-1).KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                            "Stale Presence read disclosed retained values.");
                        current.SetSeatEnabled(ExpeditionSeat.RecoveryOpponent,false);
                        Require(current.AssessCommandV1(ExpeditionSeat.RecoveryOpponent,c,after.Revision).KnownFacts.Count==0,"Revoked source retained receipt access.");
                        current.SetSeatEnabled(ExpeditionSeat.RecoveryOpponent,true);
                    }
                    Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                        &&OperatorFactSignature(ReadPresenceFacts(session,c))==OperatorFactSignature(ReadPresenceFacts(restored,c)),"Presence restore/replay diverged.");
                    string afterPath=Path.Combine(directory,"presence-facts-after-"+targets.Length+"-"+(targets[0]==hero?"hero":"companion")+".ddsave");
                    session.Save(afterPath);
                    if(targets.Length==1&&targets[0]==hero) {
                        var strict=NewPostRecoveryExpedition();strict.Restore(afterPath);
                        var recharging=new Command(c.Id+".recharging",source,ShortRestCapture(session).Revision,CommandKind.UseIntimidatingPresence,
                            intimidatingPresence:new IntimidatingPresenceRequest(targets));
                        Require(OperatorFactSignature(AssertPresenceRechargeDenialV1(strict,recharging))==OperatorFactSignature(ReadPresenceFacts(session,recharging))
                            &&Bytes(CastingSimulation(strict)).SequenceEqual(Bytes(CastingSimulation(session))),
                            "Strict-restored own recharge denial or canonical state diverged.");
                    }
                }
            });
            cases.Add("int05_presence_facts_automatic_defender_has_no_observation_grant",()=> {
                var session=FrightenedArrival();var state=ShortRestCapture(session);var use=state.FrightenedUses.Single();
                var command=new Command(use.CommandId,use.ActorId,use.Revision-1,CommandKind.UseIntimidatingPresence,
                    intimidatingPresence:new IntimidatingPresenceRequest(use.TargetIds));
                var bytes=Bytes(CastingSimulation(session));
                var read=session.AssessDefenderCommandV1(LaterDefenderController.DefenderAuthority(),command,state.Revision);
                Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted&&read.KnownFacts.Count==65
                    &&read.KnownFacts.Where(x=>!x.Key.StartsWith("clock.",StringComparison.Ordinal)).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                    &&read.ConditionalObligations.Count==0&&bytes.SequenceEqual(Bytes(CastingSimulation(session))),
                    "Trusted defender acquired source-seat observation rights or repeat execution.");
            });
        }
    }
}
#endif
