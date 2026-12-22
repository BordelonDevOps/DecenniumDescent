#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfirePartySupportCases(Dictionary<string,Action> cases)
        {
            cases.Add("campfire_party_support",()=>{
                const string soldier=CampfireSourceRosterContent.Soldier,thief=CampfireSourceRosterContent.Thief;
                const uint seed=210;
                var codec=new SnapshotCodec();
                CampfireSourceSession Opening(bool exposed)
                {
                    var policy=CampfireSourceScenario.CreateCoordinatedPolicy(seed);
                    var sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    EntryBegin(policy,sim,thief);
                    void Walk(string actor,int dx,int dy)
                    {
                        EntryCommit(sim,EntryOptions(policy,sim,actor).First(c=>c.Kind==CommandKind.BeginWorldStep
                            &&c.Target=="walk"&&c.X==dx&&c.Y==dy));
                        while(sim.Capture().WorldTraversals.Length>0)
                            EntryCommit(sim,EntryOptions(policy,sim,actor,true).First(c=>c.Kind==CommandKind.AdvanceClock));
                    }
                    if(exposed){
                        Walk(thief,0,1);
                        for(int i=0;i<6;i++)Walk(soldier,1,0);
                        for(int i=0;i<4;i++)Walk(soldier,0,1);
                    }
                    EntryCommit(sim,EntryOptions(policy,sim,soldier).First(c=>c.Kind==CommandKind.DeclareCampfireOpening
                        &&c.Target==""&&c.CampfireOpening.Intent.Kind==CommandKind.AttackRepeatingCrossbow));
                    if(sim.Capture().SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                        EntryCommit(sim,EntryOptions(policy,sim,CampfireSourceRosterContent.Paladin)
                            .First(c=>c.Kind==CommandKind.ResolveCampfireInitiativeTie));
                    while(sim.Capture().Encounter.CurrentActor!=soldier){
                        Require(sim.Capture().Encounter.Round==1,"No Soldier opening turn.");
                        EntryAdvanceTurn(policy,sim);
                    }
                    EntryReady(policy,sim);
                    return new CampfireSourceSession(seed:seed,saved:Bytes(sim));
                }

                // The same actual pending opening is independently owned on both profiles.
                var previous=Opening(true);
                var current=previous.ContinueCombat();
                foreach(var game in new[]{previous,current}){
                    bool support=game==current;
                    var s=game.Capture();
                    var opening=game.Options(soldier);
                    var discard=opening.Single(c=>c.Kind==CommandKind.DiscardCampfireOpening);
                    Require(CampfireContinuationProfile.IsSelected(s)==support
                        &&CampfirePartyGuide.CombatAction(s,soldier,opening)==null,
                        "Guide took over a pending manual opening.");
                    Require(game.SubmitPlayer(discard).Outcome==Outcome.Committed,"Cannot manually discard opening.");
                    s=game.Capture();
                    var before=game.Save();
                    var menu=game.Options(soldier);
                    var volley=menu.First(c=>c.Kind==CommandKind.SuppressionFire&&c.SuppressionFire.TargetIds.Length>=2);
                    var shot=menu.First(c=>c.Kind==CommandKind.AttackRepeatingCrossbow);
                    // Only compare admitted attacks. A paid withdrawal is a separate decision.
                    var pick=CampfirePartyGuide.CombatAction(s,soldier,new[]{shot,volley});
                    Require(pick==(support?volley:shot)&&CampfirePartyGuide.CombatAction(s,soldier,new[]{volley,shot})==pick,
                        "Pinned fire support ignored the version or used list order.");
                    Require(CampfirePartyGuide.CombatAction(s,thief,menu)==null
                        &&CampfirePartyGuide.CombatAction(s,soldier,opening)==null,
                        "Wrong actor or stale choices survived filtering.");
                    Require(before.SequenceEqual(game.Save())&&before.SequenceEqual(codec.Encode(s)),
                        "Suggestions altered the owner or detached snapshot.");
                    var manual=new CampfireSourceSession(seed:seed,saved:before);
                    Require(manual.SubmitPlayer(shot).Outcome==Outcome.Committed,"Manual fire was overridden.");
                    Require(game.SubmitPlayer(pick).Outcome==Outcome.Committed,"Suggested attack failed admission.");
                    if(support)Require(game.Capture().SuppressionFireVolleys.Single().AmmunitionLotIds.Length==3,
                        "Suppression did not pay three bolts.");
                }

                // The starting wall blocks direct sight. A command supplied for a
                // scouted but unseen opponent must not become an aim suggestion.
                var screened=Opening(false).ContinueCombat();
                Require(screened.SubmitPlayer(screened.Options(soldier).Single(c=>
                    c.Kind==CommandKind.DiscardCampfireOpening)).Outcome==Outcome.Committed,"Screened opening failed.");
                var state=screened.Capture();
                var hidden=CampfireSourceScenario.Enemies.First(id=>!ObservationRules.CanSee(state,soldier,id));
                var unseen=new Command("test.support.unseen",soldier,state.Revision,CommandKind.AttackRepeatingCrossbow,
                    hidden,ranged:new RangedRequest(state.Encounter.CurrentTurnId,CampfireSourceRosterContent.SoldierWeaponId));
                Require(CampfirePartyGuide.CombatAction(state,soldier,new[]{unseen})==null
                    &&screened.SubmitPlayer(unseen).Outcome!=Outcome.Committed
                    &&screened.Save().SequenceEqual(codec.Encode(state)),"Unseen shot leaked or mutated the turn.");
            });
        }
    }
}
#endif
