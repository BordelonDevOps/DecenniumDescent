#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireContinuationLongCases(Dictionary<string,Action> cases)
        {
            cases.Add("campfire_continuation_long_history",()=>{
                const uint seed=9;
                const string paladin=CampfireSourceRosterContent.Paladin;
                var policy=CampfireSourceScenario.CreateContinuationPolicy(seed);
                var live=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                var first=EntryOptions(policy,live,paladin).Single(c=>c.Kind==CommandKind.BeginCampfireApproach);
                EntryCommit(live,first);
                EntryCommit(live,EntryOptions(policy,live,paladin).First(c=>c.Kind==CommandKind.DeclareCampfireOpening
                    &&c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon&&c.Target==""));
                if(live.Capture().SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                    EntryCommit(live,EntryOptions(policy,live,paladin).First(c=>c.Kind==CommandKind.ResolveCampfireInitiativeTie));
                EntryCommit(live,EntryOptions(policy,live,paladin).Single(c=>c.Kind==CommandKind.DiscardCampfireOpening));

                // Wait through real turns without attacking. Every boundary, receipt and
                // optional Mercy offer must be produced by the simulation itself.
                string Id(Snapshot s)=>"camp.long."+s.Revision.ToString(CultureInfo.InvariantCulture);
                Snapshot Commit(Simulation simulation,Command command)
                {
                    var result=simulation.Execute(EntryGrant(command),command);
                    Require(result.Outcome==Outcome.Committed,
                        "Long encounter rejected "+command.Kind+" at "+command.ExpectedRevision+" with "+result.Code);
                    return simulation.Capture();
                }
                var state=live.Capture();
                Command next;
                while(true) {
                    string actor=state.Encounter.CurrentActor,turn=state.Encounter.CurrentTurnId;
                    if(state.MercyPending!=null)
                        state=Commit(live,new Command(Id(state),paladin,state.Revision,CommandKind.SelectMercyBeneficiaries,
                            state.MercyPending.OfferId,mercySelection:new MercySelectionRequest(Array.Empty<string>())));
                    var stance=new Command(Id(state),actor,state.Revision,CommandKind.SelectCombatStance,
                        combat:new CombatRequest(turn,stance:(int)CombatStance.Guarded));
                    if(policy.QueryCommand(state,EntryGrant(stance),stance).Admissible)state=Commit(live,stance);
                    next=new Command(Id(state),actor,state.Revision,CommandKind.EndRegularTurn,turn);
                    if(state.Encounter.StartRevisions.Count>512&&state.Revision>1024)break;
                    state=Commit(live,next);
                }
                Require(CampfireContinuationProfile.IsSelected(state)&&state.InventoryCombat
                    &&state.Receipts.Length==state.Revision&&state.Receipts[0].Id==first.Id
                    &&state.MercySelections.Length>0,"Extended encounter lost command history or Mercy selections.");
                var saved=Bytes(live);
                CheckContinuationSegments(saved);
                var restored=new Simulation(CampfireSourceScenario.CreateContinuationPolicy(seed),
                    new SnapshotCodec().Decode(saved),ExecutionProfile.Laboratory,CommandVerification.FullReplay);
                Require(saved.SequenceEqual(Bytes(restored)),"Full replay changed the extended encounter.");

                var authority=EntryGrant(first);
                var conflict=new Command(first.Id,first.Actor,first.ExpectedRevision+1,first.Kind,first.Target);
                var revoked=new Authority(authority.Principal,Array.Empty<string>());
                RejectUnchanged(restored,revoked,first,"NotAuthorized");
                RejectUnchanged(restored,revoked,conflict,"NotAuthorized");
                RejectUnchanged(restored,authority,conflict,"CommandIdConflict");
                var retry=restored.Execute(authority,first);
                Require(retry.Outcome==Outcome.Duplicate&&retry.Revision==1&&saved.SequenceEqual(Bytes(restored)),
                    "Retry did not return the original receipt without mutation.");

                var continued=Commit(live,next);
                Commit(restored,next);
                var after=Bytes(restored);
                Require(continued.Revision==state.Revision+1
                    &&continued.Encounter.StartRevisions.Count==state.Encounter.StartRevisions.Count+1
                    &&after.SequenceEqual(Bytes(live)),"Next Start diverged after restoring the long history.");
                Console.WriteLine("campfire_continuation_long_history seed={0} starts={1} revision={2} receipts={3} mercy={4} bytes={5} nextStarts={6} nextRevision={7} nextBytes={8}",
                    seed,state.Encounter.StartRevisions.Count,state.Revision,state.Receipts.Length,state.MercySelections.Length,
                    saved.Length,continued.Encounter.StartRevisions.Count,continued.Revision,after.Length);
            });
        }
    }
}
#endif
