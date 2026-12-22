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
        private static void AddCampfirePreparedWatchCases(Dictionary<string,Action> cases,string directory)
        {
            const string soldier=CampfireSourceRosterContent.Soldier,thief=CampfireSourceRosterContent.Thief,
                paladin=CampfireSourceRosterContent.Paladin;
            uint seed=9;
            var policy=default(TestOnlySharedWorldPolicy);
            var sim=default(Simulation);
            Command Find(string actor,CommandKind kind,Func<Command,bool> filter=null)
            {
                var grant=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority()
                    :CampfireSourceScenario.Enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
                return policy.DiscoverCommands(sim.Capture(),grant,actor)
                    .FirstOrDefault(x=>x.Kind==kind&&(filter==null||filter(x))&&sim.QueryCommand(grant,x).Admissible);
            }
            Command Play(string actor,CommandKind kind,Func<Command,bool> filter=null)
            {
                var c=Find(actor,kind,filter);
                Require(c!=null,"Missing "+actor+" "+kind+" at "+sim.Capture().Revision+" ("+sim.Capture().Encounter?.CurrentActor+")");
                var result=sim.Execute(EntryGrant(c),c);
                Require(result.Outcome==Outcome.Committed,"Rejected "+kind+" "+result.Code);
                return c;
            }
            void Retry(Command c)
            {
                var before=Bytes(sim);var result=sim.Execute(EntryGrant(c),c);
                Require(result.Outcome==Outcome.Duplicate&&before.SequenceEqual(Bytes(sim)),"Retry changed "+c.Kind);
            }
            void Save(string name)
            {
                byte[] state=Bytes(sim);
                var replay=new CampfireSourceSession(seed:seed,saved:state,fullReplay:true);
                Require(replay.Save().SequenceEqual(state),"Replay divergence "+name);
                EntrySave(sim,Path.Combine(directory,name+".ddsave"));
            }
            void Walk(string actor,string path)
            {
                foreach(char d in path) {
                    Play(actor,CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==(d=='E'?1:d=='W'?-1:0)&&c.Y==(d=='N'?1:0));
                    while(sim.Capture().WorldTraversals.Length!=0)Play(actor,CommandKind.AdvanceClock);
                }
            }
            void Start()
            {
                policy=CampfireSourceScenario.CreateCoordinatedPolicy(seed);
                sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Play(thief,CommandKind.BeginCampfireApproach);
                Play(thief,CommandKind.AdvanceClock);Play(thief,CommandKind.Hide);Play(thief,CommandKind.AdvanceClock);
                Walk(thief,"N");
                Walk(soldier,"EEEEEENN");
            }
            void Prepare()=>Play(soldier,CommandKind.PrepareOverwatch,c=>c.X==9&&c.Y==6);
            void Enter(string target="")
            {
                Play(paladin,CommandKind.DeclareCampfireOpening,c=>c.Target==target
                    &&c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon);
                if(sim.Capture().SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                    Play(paladin,CommandKind.ResolveCampfireInitiativeTie);
                var s=sim.Capture();var z=s.OverwatchDesignations.Single();
                Require(s.OverwatchOffers.Length==0&&z.Status==OverwatchDesignationStatus.Active&&z.X0==9&&z.Y0==6
                    &&z.CreatedRevision==s.SourceApproach.Entry.Revision&&s.OverwatchIntervals.Single().LastRegularStart==
                        s.SourceApproach.Entry.Actors.Single(a=>a.ActorId==soldier).FirstTurnOrdinal
                    &&!s.BonusActions.Single(x=>x.ActorId==soldier).Available,"Entry must pay once, with no entry shot.");
            }
            void Until(string actor,int round)
            {
                for(int i=0;i<24;i++) {
                    var s=sim.Capture();string who=s.Encounter.CurrentActor;
                    if(s.MercyPending!=null)Play(paladin,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0);
                    if(Find(who,CommandKind.SelectCombatStance)!=null)
                        Play(who,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded);
                    if(who==actor&&s.Encounter.Round==round)return;
                    if(Find(who,CommandKind.DiscardCampfireOpening)!=null)Play(who,CommandKind.DiscardCampfireOpening);
                    Play(who,CommandKind.EndRegularTurn);
                }
                throw new Exception("Unable to reach "+actor);
            }
            cases.Add("campfire_prepared_watch",()=>{
                Start();
                var plan=Play(soldier,CommandKind.PrepareOverwatch,c=>c.X!=9||c.Y!=6);
                Retry(plan);
                Prepare();
                var s=sim.Capture();
                Require(CampfireCoordination.OverwatchPlan(s).Y==6&&s.OverwatchDesignations.Length==0
                    &&s.BonusActions.Single(x=>x.ActorId==soldier).Available
                    &&s.RepeatingCrossbows.Single().LoadedBoltLots.Count==10,"Staging spent or activated a plan.");
                Save("planned");
                Require(Find(soldier,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.SniperShot)==null,
                    "Opening used the Soldier's reserved Bonus Action.");
                Retry(Play(soldier,CommandKind.CancelPreparedOverwatch));
                Require(CampfireCoordination.OverwatchPlan(sim.Capture())==null
                    &&Find(soldier,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.SniperShot)!=null,
                    "Cancellation failed to release the reserved Bonus Action.");
                Prepare();Walk(soldier,"N");
                Require(CampfireCoordination.OverwatchPlan(sim.Capture())==null,"Moving retained a stale plan.");
                Prepare();Enter();
                Until(soldier,1);s=sim.Capture();
                Require(s.OverwatchDesignations.Single().Status==OverwatchDesignationStatus.Active
                    &&!s.BonusActions.Single(x=>x.ActorId==soldier).Available
                    &&Find(soldier,CommandKind.DesignateOverwatch)==null,"First Start replaced the plan or refunded it.");
                Until(soldier,2);s=sim.Capture();
                Require(s.OverwatchDesignations.Single().Status==OverwatchDesignationStatus.Expired
                    &&s.BonusActions.Single(x=>x.ActorId==soldier).Available,"Second Start failed to close preparation.");
                Save("expired");
            });
            cases.Add("campfire_watch_actions",()=>{
                string sentry=CampfireSourceScenario.Enemies[1],reinforcement=CampfireSourceScenario.Enemies[4];
                const string cleric=CampfireSourceRosterContent.Cleric;
                Start();Prepare();Enter();
                var initial=Bytes(sim);
                void Restore()=>sim=new Simulation(policy,new SnapshotCodec().Decode(initial),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                void Step(string enemy,int x,int y)
                {
                    Until(enemy,2);
                    Play(enemy,CommandKind.TacticalStep,c=>c.X==x&&c.Y==y);
                    var moved=sim.Capture();
                    var offer=moved.OverwatchOffers.Single();
                    Require(offer.Status==OverwatchOfferStatus.Pending&&offer.TargetId==enemy
                        &&moved.TacticalMoves.Any(m=>m.Id==offer.MoveId&&m.ActorId==enemy&&m.ResolvedRevision==offer.CreatedRevision),
                        "Movement needs exactly one paid-step occurrence.");
                    Play(soldier,CommandKind.RespondOverwatch,c=>!c.Combat.Choice);
                }
                Step(sentry,10,6);
                Restore();Step(reinforcement,9,8);
                Save("inside");
                Start();Prepare();
                Walk(cleric,"EEEEEENNNNN");
                Walk(paladin,"EEEEEEEENNNNN");
                Enter(sentry);
                Until(paladin,1);
                Play(paladin,CommandKind.AttackMeleeWeapon,c=>c.Target==sentry);
                Play(paladin,CommandKind.UseProtectiveStance);
                Until(sentry,2);
                Play(sentry,CommandKind.AttackCreatureFeature,c=>c.Target==cleric);
                Require(!sim.Capture().MeleeAttacks.Last().Attack.Hit,"Expected an actual missed attack trigger.");
                var finished=sim.Capture();
                Require(finished.OverwatchOffers.Single().TargetId==sentry&&finished.OverwatchOffers.Single().CreatedRevision==
                    finished.MeleeAttacks.Last().ResolvedRevision,"Missing completed attack reaction on a miss.");
                Play(soldier,CommandKind.RespondOverwatch,c=>!c.Combat.Choice);
                Save("watch-miss");
            });
            cases.Add("campfire_watch_interpose",()=>{
                // Same real departure as the accepted protective_opportunity
                // fixture, with a prepared Soldier watching the assailant.
                seed=1;
                policy=CampfireSourceScenario.CreateCoordinatedPolicy(seed);
                sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                string enemy=CampfireSourceScenario.Enemies[0];
                Play(thief,CommandKind.BeginCampfireApproach);
                Walk(thief,"EEEEENNNNW");
                Walk(paladin,"WNNEEEEEEENNWW");
                Walk(soldier,"EEEEEENNN");
                Play(soldier,CommandKind.PrepareOverwatch,c=>c.X==7&&c.Y==6);
                Play(thief,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon&&c.Target=="");
                Play(thief,CommandKind.DiscardCampfireOpening);
                Until(paladin,1);
                Play(paladin,CommandKind.UseProtectiveStance);
                Until(thief,2);
                Play(thief,CommandKind.TacticalStep,c=>c.X==8&&c.Y==5);
                Play(enemy,CommandKind.RespondOpportunityAttack,c=>c.Combat.Choice);
                var pending=sim.Capture();
                Require(pending.SourceProtective.Pending!=null&&pending.OverwatchOffers.Length==0
                    &&Find(soldier,CommandKind.RespondOverwatch)==null,"Interpose must precede the shot.");
                Save("interpose");
                Play(paladin,CommandKind.RespondInterpose,c=>c.X==1);
                var finished=sim.Capture();
                Require(finished.OverwatchOffers.Single().TargetId==enemy&&finished.OverwatchOffers.Single().CreatedRevision==
                    finished.MeleeAttacks.Last().ResolvedRevision,"Missing completed attack reaction after Interpose.");
                Play(soldier,CommandKind.RespondOverwatch,c=>!c.Combat.Choice);
                Save("post-interpose");
            });
            cases.Add("campfire_watch_triggers",()=>{
                // After ending its surprised turn, the sentry can legally
                // respond to a retreat before the Soldier reaches first Start.
                string sentry=CampfireSourceScenario.Enemies[1];
                Start();Prepare();
                Walk(paladin,"NEEEEEEENNNN");
                Enter(sentry);Until(paladin,1);
                Play(paladin,CommandKind.AttackMeleeWeapon,c=>c.Target==sentry);
                Play(paladin,CommandKind.TacticalStep,c=>c.X==10&&c.Y==5);
                Require(sim.Capture().OverwatchOffers.Length==0,"Overwatch anticipated an attack.");
                Play(sentry,CommandKind.RespondOpportunityAttack,c=>c.Combat.Choice);
                var s=sim.Capture();
                var offer=s.OverwatchOffers.Single();
                Require(offer.Status==OverwatchOfferStatus.Pending&&offer.TargetId==sentry
                    &&offer.MoveId==CampfireOverwatchProfile.EventReference(true,s.MeleeAttacks.Last().ResolvedRevision)
                    &&s.WorldIntervals.Single(x=>x.ActorId==soldier).LastStart<0,
                    "Expected a single post-attack event before first Start.");
                Save("pending");
                var checkpoint=Bytes(sim);
                Retry(Play(soldier,CommandKind.RespondOverwatch,c=>!c.Combat.Choice));
                s=sim.Capture();
                Require(s.OverwatchIntervals.Single().ShotStatus==OverwatchShotStatus.Forfeited
                    &&s.WorldIntervals.Single(x=>x.ActorId==soldier).ReactionAvailable&&s.RepeatingCrossbows.Single().LoadedBoltLots.Count==10,
                    "Hold spent a bolt or reaction or refreshed the shot.");
                Save("hold");
                sim=new Simulation(policy,new SnapshotCodec().Decode(checkpoint),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Retry(Play(soldier,CommandKind.RespondOverwatch,c=>c.Combat.Choice));
                s=sim.Capture();
                Require(s.OverwatchIntervals.Single().ShotStatus==OverwatchShotStatus.Spent
                    &&!s.WorldIntervals.Single(x=>x.ActorId==soldier).ReactionAvailable&&s.RepeatingCrossbows.Single().LoadedBoltLots.Count==9
                    &&s.RangedAttacks.Single().TargetId==sentry,"Fire failed to pay exactly one bolt and reaction.");
                if(s.OverwatchRiderChoices.Any(x=>x.Status==OverwatchRiderChoiceStatus.Pending)){
                    Save("rider");
                    Play(soldier,CommandKind.ResolveOverwatchRider,c=>c.OverwatchRider==OverwatchRider.Snare);
                }
                Until(soldier,1);s=sim.Capture();
                Require(s.OverwatchIntervals.Single().ShotStatus==OverwatchShotStatus.Spent
                    &&s.WorldIntervals.Single(x=>x.ActorId==soldier).ReactionAvailable
                    &&s.TacticalActors.Single(x=>x.ActorId==soldier).ReactionAvailable
                    &&!s.BonusActions.Single(x=>x.ActorId==soldier).Available,"First Start must only refresh the ordinary Reaction.");
                Save("first-turn");
                Until(sentry,2);
                Play(sentry,CommandKind.TacticalStep,c=>c.X==11&&c.Y==7);
                s=sim.Capture();
                Require(s.OverwatchOffers.Length==1&&s.OverwatchOffers.Single().Status==OverwatchOfferStatus.Accepted
                    &&s.OverwatchIntervals.Single().ShotStatus==OverwatchShotStatus.Spent&&s.RangedAttacks.Length==1
                    &&Find(soldier,CommandKind.RespondOverwatch)==null,"A refreshed Reaction restored a second shot.");
                Save("no-second-shot");
            });
        }
    }
}
#endif
