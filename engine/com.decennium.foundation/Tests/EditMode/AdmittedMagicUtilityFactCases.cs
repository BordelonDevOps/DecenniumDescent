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
        private static ExpeditionAssessmentV1 ReadMagicUtilityFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var before=Bytes(CastingSimulation(session));var read=session.AssessCommandV1(ExpeditionSeat.Player,c,ShortRestCapture(session).Revision);
            int count=c.Kind==CommandKind.GroundCastingStrain?35:c.Kind==CommandKind.EndSpellConcentration?17:24;
            Require(read.KnownFacts.Count==count&&read.KnownFacts.Select(x=>x.Key).Distinct().Count()==count
                &&read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                "Magic utility fact failed: "+c.Id+"/"+string.Join(",",read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(before.SequenceEqual(Bytes(CastingSimulation(session))),"Magic utility read changed canonical state.");
            foreach(var fact in read.KnownFacts) {
                if(fact.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent)Require(fact.Causes.Count==0,"Current magic fact invented a cause.");
                if(fact.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval)Require(fact.Availability==ExpeditionFactAvailabilityV1.NotRetained
                    ||fact.Availability==ExpeditionFactAvailabilityV1.Withheld,"Utility read reconstructed a transaction.");
            }
            return read;
        }
        private static IReadOnlyList<ExpeditionFactV1> ProbeMagicUtilityFactsV1(Command c,Snapshot state,Authority observation)
        {
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var receipt=state.Receipts.SingleOrDefault(x=>x.Id==c.Id&&x.Principal==owner.Principal);
            return (IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectMagicUtilityAssessmentFactsV1",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{state,c,observation,owner,receipt,false});
        }
        private static void UtilityRetryV1(ConnectedExpeditionSession session,Command command)
        {
            var before=Bytes(CastingSimulation(session));
            Require(ReadMagicUtilityFactsV1(session,command).Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                &&session.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Duplicate
                &&before.SequenceEqual(Bytes(CastingSimulation(session))),"Utility exact retry changed state or failed receipt identity.");
        }
        private static void CheckGroundPendingV1(ConnectedExpeditionSession session,Command ground)
        {
            var read=ReadMagicUtilityFactsV1(session,ground);
            Require(OperatorFact(read,"ground.settlement.status-now").Value.Code=="PendingAsObserved"
                &&OperatorFact(read,"ground.settlement.dissonance.after").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                "Grounding predicted a settlement before its actual boundary.");
        }
        private static ConnectedExpeditionSession RunMagicUtilityPathV1(string directory)
        {
            const string actor=ClericRpProfile.Actor,hero=ConnectedExpeditionSession.Hero;
            var session=EarnClericObjective(false,selected:NewWorkControlExpedition());
            CommitVialRoute(session,new Command("utility.facts.award",actor,ShortRestCapture(session).Revision,CommandKind.AwardCharacterMilestone,ClericMilestoneDeclaration.FixedId));
            CommitVialRoute(session,new Command("utility.facts.advance",actor,ShortRestCapture(session).Revision,CommandKind.AdvanceCharacterLevel,
                ClericMilestoneDeclaration.FixedId,advancement:ClericEarnedChoices()));
            ReachClericOwnSlot(session);
            CommitVialRoute(session,new Command("utility.facts.guidance",actor,ShortRestCapture(session).Revision,CommandKind.CastKnownSpell,hero,
                spellCast:new SpellCastRequest("guidance",willingTarget:true)));
            ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
            var detect=new Command("utility.facts.detect",actor,ShortRestCapture(session).Revision,CommandKind.CastKnownSpell,actor,
                spellCast:new SpellCastRequest("detect-magic",SpellCastingProfile.FocusId));CommitVialRoute(session,detect);
            var view=session.View(ExpeditionSeat.Player);var recipient=view.Actors.Single(x=>x.Position.Id==hero);
            var aura=view.Actors.Single(x=>x.Position.Id==actor).Casting.Auras.Single(x=>x.X==recipient.Position.X&&x.Y==recipient.Position.Y);
            ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
            var focus=new Command("utility.facts.focus",actor,ShortRestCapture(session).Revision,CommandKind.FocusDetectedAura,aura.ObservationId);
            var fresh=ReadMagicUtilityFactsV1(session,focus);
            Require(OperatorFact(fresh,"aura.current.focused").Value.Boolean==false
                &&OperatorFact(fresh,"aura.current.school").Availability==ExpeditionFactAvailabilityV1.NotApplicable,"Unfocused aura fabricated a school.");
            var beforeFocus=ShortRestCapture(session);CommitVialRoute(session,focus);var focused=ReadMagicUtilityFactsV1(session,focus);
            Require(OperatorFact(focused,"aura.focus.school").Value.Code=="Universal"
                &&OperatorFact(focused,"aura.current.school").Value.Code=="Universal"
                &&OperatorFact(focused,"aura.focus.observation").Value.Identity==aura.ObservationId
                &&OperatorFact(focused,"aura.focus.at").Value.Time==beforeFocus.RuleClock,
                "Paid Focus lost its source Universal school or opaque observation.");
            var current=ShortRestCapture(session);var effect=current.SpellEffects.Single(x=>x.Present&&x.SpellId=="detect-magic");
            Require(current.WorldIntervals.Single(x=>x.ActorId==actor).ActionSpent&&current.RandomState==beforeFocus.RandomState
                &&current.RuleClock==beforeFocus.RuleClock&&current.ResonancePools.Single().Current==beforeFocus.ResonancePools.Single().Current,
                "Focus no longer pays only its Action.");
            UtilityRetryV1(session,focus);
            // Detached later protection input: the native cohort has no gameplay school-protection producer.
            var protectedFocus=current.Copy();var originalFocus=current.DetectMagicFocuses.Single(x=>x.CommandId==focus.Id);
            protectedFocus.DetectMagicFocuses=protectedFocus.DetectMagicFocuses.Append(new DetectMagicFocusRecord("utility.protected-focus",current.Revision+1,
                actor,originalFocus.DetectionEffectId,originalFocus.ObservedEffectId,originalFocus.ObservationId,originalFocus.Turn,originalFocus.At,true,"")).ToArray();
            var readContext=ProbeReadContext(CastingSimulation(session),protectedFocus);
            var scope=typeof(ConditionHistory).Assembly.GetType("Decennium.Foundation.Laboratory.ConditionResolutionScope");
            var projectionOwner=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            using((IDisposable)scope.GetMethod("EnterRead",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{readContext,protectedFocus})) {
                var protectedFacts=ProbeMagicUtilityFactsV1(focus,protectedFocus,projectionOwner);
                Require(protectedFacts.Single(x=>x.Key=="aura.focus.school").Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&protectedFacts.Single(x=>x.Key=="aura.current.school").Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&protectedFacts.Single(x=>x.Key=="aura.focus.observation").Value.Identity==focus.Target,
                    "Earlier Focus disclosed a school withheld by the later current aura view.");
            }
            string focusedSave=Path.Combine(directory,"magic-utility-focused.ddsave");session.Save(focusedSave);
            var restored=NewWorkControlExpedition();restored.Restore(focusedSave);
            Require(OperatorFactSignature(focused)==OperatorFactSignature(ReadMagicUtilityFactsV1(restored,focus)),"Restored Focus facts differ.");
            var end=new Command("utility.facts.end",actor,current.Revision,CommandKind.EndSpellConcentration,effect.Id);
            ReadMagicUtilityFactsV1(session,end);CommitVialRoute(session,end);CommitVialRoute(restored,end);
            var ended=ReadMagicUtilityFactsV1(session,end);
            Require(OperatorFact(ended,"concentration.end.reason").Value.Code=="Voluntary"
                &&OperatorFact(ended,"concentration.end.original-cast").Value.Identity==detect.Id
                &&OperatorFact(ended,"concentration.end.at").Value.Time==current.RuleClock
                &&OperatorFact(ended,"concentration.end.effect").Causes.Single().OperationId==end.Id,
                "Concentration end lost its distinct original cast and actual ending cause.");
            Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),"Restored free End continuation differs.");
            UtilityRetryV1(session,end);var afterEnd=ReadMagicUtilityFactsV1(session,focus);
            Require(OperatorFact(afterEnd,"aura.focus.observation").Value.Identity==aura.ObservationId
                &&OperatorFact(afterEnd,"aura.focus.school").Availability==ExpeditionFactAvailabilityV1.Withheld
                &&afterEnd.KnownFacts.Where(x=>x.Key.StartsWith("aura.current.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                "Ended detection leaked historical school/current aura or erased safe opaque history.");
            // Detached integrity/privacy controls; these are not supported saved histories.
            var state=ShortRestCapture(session);var owner=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var foreign=state.Copy();foreign.Receipts=foreign.Receipts.Select(x=>x.Copy()).ToArray();foreign.Receipts.Single(x=>x.Id==detect.Id).Principal="foreign-cast";
            var foreignFacts=ProbeMagicUtilityFactsV1(end,foreign,owner);
            Require(foreignFacts.Single(x=>x.Key=="concentration.end.reason").Value.Code=="Voluntary"
                &&foreignFacts.Where(x=>x.Key.StartsWith("concentration.end.original-cast")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                &&foreignFacts.SelectMany(x=>x.Causes).All(x=>x.OperationId!=detect.Id),"Foreign cast identity leaked or erased safe own End outcome.");
            var missingCast=state.Copy();missingCast.Receipts=missingCast.Receipts.Where(x=>x.Id!=detect.Id).ToArray();
            var missingCastFacts=ProbeMagicUtilityFactsV1(end,missingCast,owner);
            Require(missingCastFacts.Where(x=>x.Key.StartsWith("concentration.end.original-cast")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                &&missingCastFacts.Single(x=>x.Key=="concentration.end.reason").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                "Missing original receipt exposed protected cause integrity or fabricated a proven End outcome.");
            ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
            var ground=new Command("utility.facts.ground",actor,ShortRestCapture(session).Revision,CommandKind.GroundCastingStrain);
            ReadMagicUtilityFactsV1(session,ground);CommitVialRoute(session,ground);CheckGroundPendingV1(session,ground);
            var pending=ShortRestCapture(session);int strain=pending.CastingStrain.Single().Dissonance;
            string groundSave=Path.Combine(directory,"magic-utility-ground-pending.ddsave");session.Save(groundSave);restored.Restore(groundSave);CheckGroundPendingV1(restored,ground);
            var clock=new Command("utility.facts.settle",hero,pending.Revision,CommandKind.AdvanceClock,x:6,y:1);
            CommitVialRoute(session,clock);CommitVialRoute(restored,clock);
            var read=ReadMagicUtilityFactsV1(session,ground);
            Require(OperatorFact(read,"ground.settlement.status-now").Value.Code=="Settled"
                &&OperatorFact(read,"ground.settlement.oma.reason").Value.Code=="OutsideDeadline"
                &&OperatorFact(read,"ground.settlement.dissonance.before").Value.Integer==strain
                &&OperatorFact(read,"ground.settlement.dissonance.after").Value.Integer==Math.Max(0,strain-2)
                &&OperatorFact(read,"ground.settlement.grounding").Value.Boolean==true
                &&OperatorFact(read,"ground.settlement.magical-activity").Value.Boolean==false
                &&OperatorFact(read,"ground.settlement.cause").Availability==ExpeditionFactAvailabilityV1.Withheld
                &&OperatorFact(read,"ground.settlement.revision").Availability==ExpeditionFactAvailabilityV1.Withheld
                &&read.KnownFacts.Where(x=>x.Key.StartsWith("ground.settlement.")).All(x=>x.Causes.Count==0),
                "Ordinary Ground settlement differs from the native PB2 accounting boundary.");
            Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                &&OperatorFactSignature(read)==OperatorFactSignature(ReadMagicUtilityFactsV1(restored,ground)),"Restored Ground continuation differs.");
            UtilityRetryV1(session,ground);
            state=ShortRestCapture(session);foreign=state.Copy();foreign.Receipts=foreign.Receipts.Select(x=>x.Copy()).ToArray();foreign.Receipts.Single(x=>x.Id==clock.Id).Principal="foreign-clock";
            foreignFacts=ProbeMagicUtilityFactsV1(ground,foreign,owner);
            Require(foreignFacts.Single(x=>x.Key=="ground.settlement.dissonance.after").Value.Integer==Math.Max(0,strain-2)
                &&foreignFacts.Single(x=>x.Key=="ground.settlement.cause").Availability==ExpeditionFactAvailabilityV1.Withheld
                &&foreignFacts.Single(x=>x.Key=="ground.settlement.revision").Availability==ExpeditionFactAvailabilityV1.Withheld
                &&foreignFacts.SelectMany(x=>x.Causes).All(x=>x.OperationId!=clock.Id),"Foreign settling cause leaked or erased retained outcome.");
            var missingReceipt=state.Copy();missingReceipt.Receipts=missingReceipt.Receipts.Where(x=>x.Id!=clock.Id).ToArray();
            Require(ProbeMagicUtilityFactsV1(ground,missingReceipt,owner).Single(x=>x.Key=="ground.settlement.status-now").Availability
                ==ExpeditionFactAvailabilityV1.ProjectionUnavailable,"A settlement with no resolving receipt was reported as Settled.");
            Require(ProbeMagicUtilityFactsV1(ground,missingReceipt,owner).Where(x=>x.Key=="ground.settlement.cause"||x.Key=="ground.settlement.revision")
                .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Missing resolving receipt disclosed protected cause integrity.");
            var missing=state.Copy();missing.CastingActivities=missing.CastingActivities.Where(x=>x.CommandId!=ground.Id).ToArray();
            Require(ProbeMagicUtilityFactsV1(ground,missing,owner).Where(x=>x.Key.StartsWith("ground.")&&x.TemporalMeaning!=ExpeditionTemporalMeaningV1.AttemptInterval)
                .All(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable),"Missing activity became pending or a fabricated value.");
            var denied=new Authority("narrow",new[]{hero});
            string Denied(Snapshot x)=>System.Text.Json.JsonSerializer.Serialize(ProbeMagicUtilityFactsV1(ground,x,denied));
            Require(Denied(state)==Denied(missing),"Denied Ground disclosure distinguished missing private activity.");
            // A changed segment ordinal alone must not destroy the exact origin join.
            var context=state.OrdinaryMagic.Activities.Single(x=>x.CommandId==ground.Id);var settlement=state.OrdinaryMagic.Settlements.Single(x=>x.Origin.SameAs(context.Origin));
            var shifted=state.Copy();var altered=new MagicalSettlementRecord(settlement.Ordinal,settlement.Origin,1,settlement.ContextEpoch,
                settlement.CauseId,settlement.Revision,settlement.At,settlement.Reason,settlement.IdleEligible,settlement.MagicalActivity,settlement.Grounding,
                settlement.Proficiency,settlement.Before,settlement.After);
            shifted.OrdinaryMagic=state.OrdinaryMagic.With(state.OrdinaryMagic.NextOrdinal,state.OrdinaryMagic.Current,
                settlements:state.OrdinaryMagic.Settlements.Select(x=>x==settlement?altered:x));
            Require(ProbeMagicUtilityFactsV1(ground,shifted,owner).Single(x=>x.Key=="ground.settlement.status-now").Value.Code=="Settled",
                "Ground incorrectly joins settlement by context segment instead of full origin.");
            session.Save(Path.Combine(directory,"magic-utility-settled.ddsave"));
            return session;
        }
        private static void AddAdmittedMagicUtilityFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_magic_utility_facts_genuine_focus_end_ground_restore_replay",()=> {
                string first=Path.Combine(directory,"first"),second=Path.Combine(directory,"replay");Directory.CreateDirectory(first);Directory.CreateDirectory(second);
                var a=RunMagicUtilityPathV1(first);var b=RunMagicUtilityPathV1(second);
                Require(Bytes(CastingSimulation(a)).SequenceEqual(Bytes(CastingSimulation(b))),"Entire earned magic utility route did not replay deterministically.");
            });
            cases.Add("int05_magic_utility_facts_tactical_ground_and_free_end",()=> {
                const string actor=ClericRpProfile.Actor,hero=ConnectedExpeditionSession.Hero;
                var session=CastingFirstOwnTurn();
                CommitVialRoute(session,new Command("utility.tactical.cast",actor,ShortRestCapture(session).Revision,CommandKind.CastKnownSpell,actor,
                    spellCast:new SpellCastRequest("sanctuary",SpellCastingProfile.FocusId,true)));
                var effect=ShortRestCapture(session).SpellEffects.Single(x=>x.Present&&x.RequiresConcentration);
                var end=new Command("utility.tactical.end",actor,ShortRestCapture(session).Revision,CommandKind.EndSpellConcentration,effect.Id);
                CommitVialRoute(session,end);ReadMagicUtilityFactsV1(session,end);UtilityRetryV1(session,end);
                ClericEnd(session,actor);ClericGuard(session,hero);ClericEnd(session,hero);ClericDefender(session);ClericGuard(session,actor);
                var before=ShortRestCapture(session);int strain=before.CastingStrain.Single().Dissonance;Require(strain>0,"Positive tactical strain producer missing.");
                var ground=new Command("utility.tactical.ground",actor,before.Revision,CommandKind.GroundCastingStrain);
                CommitVialRoute(session,ground);CheckGroundPendingV1(session,ground);UtilityRetryV1(session,ground);
                ClericEnd(session,actor);var read=ReadMagicUtilityFactsV1(session,ground);
                Require(OperatorFact(read,"ground.settlement.status-now").Value.Code=="Settled"
                    &&OperatorFact(read,"ground.settlement.dissonance.after").Value.Integer==Math.Max(0,strain-2)
                    &&read.KnownFacts.Where(x=>x.Key.StartsWith("ground.context.")||x.Key.StartsWith("ground.settlement.oma.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                    "Tactical Ground acquired OMA fields or lost actual turn-end settlement.");
                string save=Path.Combine(directory,"magic-utility-tactical.ddsave");session.Save(save);var bytes=Bytes(CastingSimulation(session));session.Restore(save);
                Require(bytes.SequenceEqual(Bytes(CastingSimulation(session)))&&OperatorFactSignature(read)==OperatorFactSignature(ReadMagicUtilityFactsV1(session,ground)),
                    "Tactical Ground failed restore and continued explanation.");
                session.SetSeatEnabled(ExpeditionSeat.Player,false);bytes=Bytes(CastingSimulation(session));
                Require(session.AssessCommandV1(ExpeditionSeat.Player,ground,ShortRestCapture(session).Revision).KnownFacts.Count==0
                    &&session.Submit(ExpeditionSeat.Player,ground).Response==ExpeditionResponse.NotAuthorized&&bytes.SequenceEqual(Bytes(CastingSimulation(session))),
                    "Revoked magic receipt retained authority.");
            });
        }
    }
}
#endif
