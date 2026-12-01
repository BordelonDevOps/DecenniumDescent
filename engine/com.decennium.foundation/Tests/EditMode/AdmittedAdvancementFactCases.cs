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
        private static ExpeditionAssessmentV1 ReadAdvancementFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var before=Bytes(CastingSimulation(session));var read=session.AssessCommandV1(ExpeditionSeat.Player,c,ShortRestCapture(session).Revision);
            int expected=c.Kind==CommandKind.AwardCharacterMilestone?12:c.Kind==CommandKind.AdvanceCharacterLevel?68:10;
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==expected
                &&read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                "Advancement fact projection failed: "+c.Id+"/"+string.Join(",",read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(before.SequenceEqual(Bytes(CastingSimulation(session))),"Advancement read mutated state.");
            foreach(var fact in read.KnownFacts) {
                if(fact.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent)Require(fact.Causes.Count==0,"Current character view invented a cause.");
                if(fact.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval)Require(fact.Availability==ExpeditionFactAvailabilityV1.NotRetained
                    ||fact.Availability==ExpeditionFactAvailabilityV1.Withheld,"Assessment reconstructed transaction-only history.");
            }
            return read;
        }
        private static IReadOnlyList<ExpeditionFactV1> ProbeAdvancementFactsV1(ConnectedExpeditionSession session,Command c,Snapshot state,Authority observation)
        {
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var receipt=state.Receipts.SingleOrDefault(x=>x.Id==c.Id&&x.Principal==owner.Principal);
            return (IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectAdvancementAssessmentFactsV1",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{state,c,observation,owner,receipt,false});
        }
        private static void CheckEarnedAdvancementFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var read=ReadAdvancementFactsV1(session,c);bool bishop=c.Target==BishopProfile.Milestone;
            Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                &&OperatorFact(read,"advancement.new-total-level").Value.Integer==(bishop?3:2)
                &&OperatorFact(read,"advancement.base-hp-gain").Value.Integer==5
                &&OperatorFact(read,"advancement.maximum-hp.before").Value.Integer==(bishop?13:8)
                &&OperatorFact(read,"advancement.maximum-hp.after").Value.Integer==(bishop?18:13)
                &&OperatorFact(read,"advancement.hp-method").Value.Code=="FixedAverage"
                &&OperatorFact(read,"advancement.spell.id").Value.Identity==(bishop?BishopProfile.Dispel:ClericRepertoireProfile.FutureChoice)
                &&OperatorFact(read,"advancement.hit-die.size").Value.Integer==8
                &&OperatorFact(read,"advancement.hit-die.spent-now").Availability==ExpeditionFactAvailabilityV1.ObservedCurrent,
                "Earned advancement lost exact historical capacities, grant or current die bookkeeping.");
            foreach(var fact in read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.Retained))
                Require(fact.Causes.Single().OperationId==c.Id&&fact.Causes.Single().Revision==c.ExpectedRevision+1,"Earned fact used a different transaction cause.");
            Require(read.KnownFacts.Where(x=>x.Key.StartsWith("advancement.path.")||x.Key.StartsWith("advancement.conviction-capacity."))
                .All(x=>x.Availability==(bishop?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.Retained)),
                "Bishop advancement reacquired the Cleric2 path/capacity.");
            var features=read.KnownFacts.Where(x=>x.Key=="advancement.feature.id").ToArray();
            Require(features.Select(x=>x.Instance.PublicOrdinal).SequenceEqual(Enumerable.Range(0,features.Length)),"Earned feature ordinals are not compact.");
            foreach(var fact in read.KnownFacts.Where(x=>x.IdentityRole.HasValue&&x.Value!=null))
                Require(fact.Value.Kind==ExpeditionValueKindV1.Identity&&fact.Value.Identity.Length==(fact.IdentityRole==ExpeditionIdentityRoleV1.PublicSourceRevision?40:64),
                    "Public source identity lost its exact role/width.");
        }
        private static void AddAdmittedAdvancementFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_advancement_facts_two_earned_levels_restore_replay_and_privacy",()=> {
                string a=Path.Combine(directory,"primary"),b=Path.Combine(directory,"replay");Directory.CreateDirectory(a);Directory.CreateDirectory(b);
                var session=FundBishop(a,expedition:NewWorkControlExpedition());var replay=FundBishop(b,expedition:NewWorkControlExpedition());
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(replay))),"Genuine two-level advancement replay diverged.");
                var state=ShortRestCapture(session);var history=state.Receipts.Select(CommandHistory.Read)
                    .Where(x=>x.Kind==CommandKind.AwardCharacterMilestone||x.Kind==CommandKind.AdvanceCharacterLevel).ToArray();
                Require(history.Length==4,"Genuine route lost the two separate award/advance transactions.");
                foreach(var c in history) {
                    if(c.Kind==CommandKind.AdvanceCharacterLevel)CheckEarnedAdvancementFactsV1(session,c);
                    else {
                        var read=ReadAdvancementFactsV1(session,c);var consume=history.Single(x=>x.Kind==CommandKind.AdvanceCharacterLevel&&x.Target==c.Target);
                        Require(OperatorFact(read,"milestone.awarded-revision").Value.Integer==c.ExpectedRevision+1
                            &&OperatorFact(read,"milestone.consumed-now").Value.Boolean==true
                            &&OperatorFact(read,"milestone.consumed-revision").Value.Integer==consume.ExpectedRevision+1
                            &&OperatorFact(read,"milestone.consumed-revision").Causes.Single().OperationId==consume.Id,
                            "Award and later consumption were conflated.");
                    }
                    var before=Bytes(CastingSimulation(session));Require(session.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.Duplicate
                        &&before.SequenceEqual(Bytes(CastingSimulation(session))),"Progression retry granted resources again.");
                }
                var acquire=new Command("advancement-facts-denied",ClericRpProfile.Actor,state.Revision,CommandKind.AcquireEarnedSpell,"detect-magic");
                var denied=ReadAdvancementFactsV1(session,acquire);var beforeDenied=Bytes(CastingSimulation(session));
                Require(!denied.Admissible&&denied.KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent&&x.Causes.Count==0)
                    &&denied.KnownFacts.Count(x=>x.Key=="repertoire.current.spell")==7
                    &&session.Submit(ExpeditionSeat.Player,acquire).Response==ExpeditionResponse.Unavailable
                    &&beforeDenied.SequenceEqual(Bytes(CastingSimulation(session))),"Denied acquisition created entitlement or hid current owned repertoire.");
                var advanced=history.Last();var owner=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                var narrow=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Hero});var missing=state.Copy();missing.CharacterAdvancements=Array.Empty<CharacterAdvancementRecord>();
                Require(ProbeAdvancementFactsV1(session,advanced,state,narrow).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                    &&ProbeAdvancementFactsV1(session,advanced,missing,narrow).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                    &&ProbeAdvancementFactsV1(session,advanced,missing,owner).Single(x=>x.Key=="advancement.new-total-level").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                    "Advancement integrity read bypassed current ownership or hid missing authorized history.");
                missing=state.Copy();missing.CharacterFeatureGrants=state.CharacterFeatureGrants.Where(x=>x.FeatureId!=BishopProfile.SelectedCards.First()).ToArray();
                Require(ProbeAdvancementFactsV1(session,advanced,missing,owner).Where(x=>x.Key.StartsWith("advancement.feature.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable),
                    "Missing one required feature silently shrank earned history.");
                missing=state.Copy();missing.KnownSpells=state.KnownSpells.Where(x=>x.SpellId!=BishopProfile.Dispel).ToArray();
                Require(ProbeAdvancementFactsV1(session,advanced,missing,owner).Where(x=>x.Key.StartsWith("advancement.spell.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable),
                    "Missing required earned spell became withheld absence.");
                var awardCommand=history.Single(x=>x.Kind==CommandKind.AwardCharacterMilestone&&x.Target==advanced.Target);
                missing=state.Copy();missing.Receipts=state.Receipts.Select(x=>x.Copy()).ToArray();
                missing.Receipts.Single(x=>x.Id==awardCommand.Id).Principal="TEST_ONLY.foreign-awarder";
                var foreignProof=ProbeAdvancementFactsV1(session,advanced,missing,owner);
                Require(foreignProof.Single(x=>x.Key=="advancement.new-total-level").Value.Integer==3
                    &&foreignProof.All(x=>x.Causes.All(y=>y.OperationId!=awardCommand.Id)),
                    "Foreign internal award proof erased own advancement or exposed its cause.");
                missing=state.Copy();missing.Receipts=state.Receipts.Select(x=>x.Copy()).ToArray();
                missing.Receipts.Single(x=>x.Id==advanced.Id).Principal="TEST_ONLY.foreign-advancer";
                var foreignConsume=ProbeAdvancementFactsV1(session,awardCommand,missing,owner);
                Require(foreignConsume.Single(x=>x.Key=="milestone.consumed-now").Value.Boolean==true
                    &&foreignConsume.Single(x=>x.Key=="milestone.consumed-revision").Availability==ExpeditionFactAvailabilityV1.Withheld,
                    "Foreign consumption cause was disclosed or erased independent consumed status.");
                missing=state.Copy();missing.ConvictionBalance=null;
                Require(ProbeAdvancementFactsV1(session,advanced,missing,owner).Single(x=>x.Key=="character.current.conviction").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                    "Missing supported Conviction balance became optional absence.");
                missing=state.Copy();missing.CharacterHitDice=state.CharacterHitDice.Where(x=>x.ActorId!=ClericRpProfile.Actor||x.LevelOrdinal!=3).ToArray();
                Require(ProbeAdvancementFactsV1(session,advanced,missing,owner).Single(x=>x.Key=="advancement.hit-die.spent-now").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                    "Missing required acquired die became a fresh unspent die.");
                missing=state.Copy();missing.CharacterHitDice=state.CharacterHitDice.Select(x=>x.ActorId==ClericRpProfile.Actor&&x.LevelOrdinal==3
                    ?new CharacterHitDieRecord(x.ActorId,x.LevelOrdinal,x.ClassName,x.DieSize,true):x).ToArray();
                var spent=ProbeAdvancementFactsV1(session,advanced,missing,owner);
                Require(spent.Single(x=>x.Key=="advancement.hit-die.spent-now").Value.Boolean==true
                    &&spent.Single(x=>x.Key=="advancement.hit-die.initial-spent").Availability==ExpeditionFactAvailabilityV1.NotRetained,
                    "Current die expenditure was backfilled into historical acquisition.");
                session.SetSeatEnabled(ExpeditionSeat.Player,false);var frozen=Bytes(CastingSimulation(session));
                Require(!session.AssessCommandV1(ExpeditionSeat.Player,advanced,state.Revision).Admissible
                    &&session.Submit(ExpeditionSeat.Player,advanced).Response==ExpeditionResponse.NotAuthorized
                    &&frozen.SequenceEqual(Bytes(CastingSimulation(session))),"Revoked seat obtained an advancement retry.");session.SetSeatEnabled(ExpeditionSeat.Player,true);
                string path=Path.Combine(directory,"advancement-facts-funded.ddsave");session.Save(path);session=NewWorkControlExpedition();session.Restore(path);
                foreach(var c in history.Where(x=>x.Kind==CommandKind.AdvanceCharacterLevel))CheckEarnedAdvancementFactsV1(session,c);
                var clock=new Command("advancement-facts-continue",ConnectedExpeditionSession.Hero,state.Revision,CommandKind.AdvanceClock,"",6,1);
                BishopCommit(session,clock);BishopCommit(replay,clock);
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(replay))),"Restored advancement continuation diverged.");
                session.Save(Path.Combine(directory,"advancement-facts-continued.ddsave"));
            });
            cases.Add("int05_advancement_facts_predecessor_and_genesis_provenance",()=> {
                var unfunded=NewWorkControlExpedition();
                var unfundedAward=new Command("advancement-facts-unfunded",ClericRpProfile.Actor,0,
                    CommandKind.AwardCharacterMilestone,ClericMilestoneDeclaration.FixedId);
                Require(ShortRestCapture(unfunded).ConnectedClericLongRest&&ShortRestCapture(unfunded).ConvictionBalance==null
                    &&OperatorFact(ReadAdvancementFactsV1(unfunded,unfundedAward),"character.current.conviction").Availability
                        ==ExpeditionFactAvailabilityV1.NotApplicable,
                    "Before actual eligible rest funding, the current Conviction balance must remain unavailable without a projection failure.");
                string unfundedPath=Path.Combine(directory,"advancement-facts-unfunded.ddsave");
                unfunded.Save(unfundedPath);unfunded=NewWorkControlExpedition();unfunded.Restore(unfundedPath);
                Require(OperatorFact(ReadAdvancementFactsV1(unfunded,unfundedAward),"character.current.conviction").Availability
                    ==ExpeditionFactAvailabilityV1.NotApplicable,"Strict restore invented an unfunded Conviction balance.");
                var initial=NewRepertoireExpedition();var acquire=new Command("advancement-facts-genesis",ClericRpProfile.Actor,0,CommandKind.AcquireEarnedSpell,"detect-magic");
                var genesis=ReadAdvancementFactsV1(initial,acquire);
                Require(genesis.KnownFacts.Where(x=>x.Key=="repertoire.current.acquired-revision").All(x=>x.Value.Integer==0&&x.Value.IntegerWidth==ExpeditionIntegerWidthV1.Int64&&x.Causes.Count==0)
                    &&genesis.KnownFacts.Where(x=>x.Key=="repertoire.current.origin").All(x=>x.Value.Code=="InitialClassRepertoire"),"Genesis knowledge became an earned command outcome.");
                var session=EarnClericObjective(false,selected:NewClericSettlement());var before=ShortRestCapture(session);
                var award=new Command("advancement-facts-predecessor-award",ClericRpProfile.Actor,before.Revision,CommandKind.AwardCharacterMilestone,ClericMilestoneDeclaration.FixedId);
                ReadAdvancementFactsV1(session,award);
                var actualAward=SubmitStateResultV1(session,ExpeditionSeat.Player,award,directory,"milestone.awarded-at");
                Require(ResultFactV1(actualAward,"milestone.awarded-at").Value.Time==before.RuleClock
                    &&ShortRestCapture(session).RuleClock==before.RuleClock,
                    "Actual milestone time must match the source's zero-time award at the existing clock.");
                var advance=new Command("advancement-facts-predecessor-advance",ClericRpProfile.Actor,ShortRestCapture(session).Revision,
                    CommandKind.AdvanceCharacterLevel,ClericMilestoneDeclaration.FixedId,advancement:ClericEarnedChoices());
                ReadAdvancementFactsV1(session,advance);CommitVialRoute(session,advance);CheckEarnedAdvancementFactsV1(session,advance);
                var read=ReadAdvancementFactsV1(session,advance);
                Require(OperatorFact(read,"character.current.conviction").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                    &&OperatorFact(read,"character.current.conviction-maximum").Value.Integer==5
                    &&read.KnownFacts.Where(x=>x.Key.StartsWith("magic.current.")&&x.Key!="magic.current.rp"&&x.Key!="magic.current.rp-maximum")
                        .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Predecessor gained a balance or unsupported casting view.");
                string path=Path.Combine(directory,"advancement-facts-predecessor.ddsave");session.Save(path);session=NewClericSettlement();session.Restore(path);CheckEarnedAdvancementFactsV1(session,advance);
            });
        }
    }
}
#endif
