#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireTacticalWardenCases(Dictionary<string,Action> cases)
        {
            const string p=CampfireSourceRosterContent.Paladin,cl=CampfireSourceRosterContent.Cleric;
            const string soldier=CampfireSourceRosterContent.Soldier,thief=CampfireSourceRosterContent.Thief;
            var foes=CampfireSourceScenario.Enemies;
            const uint seed=210;
            TestOnlySharedWorldPolicy policy=null;
            Simulation sim=null;
            Command Find(string actor,CommandKind kind,Func<Command,bool> predicate=null)
            {
                var grant=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority():
                    foes.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
                return policy.DiscoverCommands(sim.Capture(),grant,actor).FirstOrDefault(c=>c.Kind==kind
                    &&(predicate==null||predicate(c))&&sim.QueryCommand(grant,c).Admissible);
            }
            void Play(Command c)
            {
                Require(c!=null,"Missing warden setup action at r"+sim.Capture().Revision);
                var result=sim.Execute(EntryGrant(c),c);
                Require(result.Outcome==Outcome.Committed,"Warden action "+c.Kind+" failed "+result.Code);
            }
            Command[] Menu(string actor)
            {
                var grant=CampfireSourceScenario.EnemyAuthority();
                return policy.DiscoverCommands(sim.Capture(),grant,actor)
                    .Where(c=>sim.QueryCommand(grant,c).Admissible).ToArray();
            }
            // Reach a genuine second-round decision with no intervening attacks.
            Command[] Turn(string warden,bool tactical,params (string Actor,string Path)[] routes)
            {
                policy=tactical?CampfireSourceScenario.CreateTacticalPolicy(seed):CampfireSourceScenario.CreateEquippedTouchPolicy(seed);
                sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Play(Find(thief,CommandKind.BeginCampfireApproach));
                foreach(var route in routes)foreach(char dir in route.Path){
                    int x=dir=='W'?-1:dir=='E'?1:0,y=dir=='N'?1:0;
                    Play(Find(route.Actor,CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==x&&c.Y==y));
                    while(sim.Capture().WorldTraversals.Length!=0)Play(Find(route.Actor,CommandKind.AdvanceClock));
                }
                Play(Find(thief,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon
                    &&c.CampfireOpening.Intent.Target==""));
                if(sim.Capture().SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                    Play(Find(p,CommandKind.ResolveCampfireInitiativeTie));
                for(int i=0;i<22;i++){
                    var s=sim.Capture();
                    string actor=s.Encounter.CurrentActor;
                    if(s.MercyPending!=null)Play(Find(p,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0));
                    var discard=Find(actor,CommandKind.DiscardCampfireOpening);
                    if(discard!=null)Play(discard);
                    var stance=Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded);
                    if(stance!=null)Play(stance);
                    if(actor==warden&&s.Encounter.Round==2)return Menu(warden);
                    Play(Find(actor,CommandKind.EndRegularTurn));
                }
                throw new InvalidOperationException("Missing warden turn.");
            }
            // Detached counterfactuals are never submitted to a simulation or encoded.
            void Place(Snapshot s,string who,int x,int y)
            {
                var body=s.Actors.Single(b=>b.Id==who);
                body.X=x;body.Y=y;
            }
            cases.Add("campfire_tactical_warden_cover",()=>{
                var east=foes[1];
                var menu=Turn(east,true,(soldier,"WWNNNNNNNNE"));
                var initial=sim.Capture();
                var choice=CampfireWardenTactics.Choose(initial,east,menu,out var why);
                Require(ObservationRules.CanSee(initial,east,soldier)
                    &&CampfireTacticalProfile.Cover(initial,soldier,east)==CombatCover.None
                    &&choice?.Kind==CommandKind.TacticalStep&&choice.X==9&&choice.Y==6&&why.Contains("three-quarter cover"),
                    "Main watch did not use the west slate on a short advance. "+why);
                var detached=initial.Copy();
                Place(detached,thief,10,12);
                Require(!ObservationRules.LocationKnown(detached,east,thief)
                    &&CampfireWardenTactics.Choose(detached,east,menu.Reverse().ToArray(),out var hidden)==choice&&hidden==why,
                    "Hidden contact or menu order affected the cover decision.");
                Play(choice);
                Require(CampfireTacticalProfile.Cover(sim.Capture(),soldier,east)==CombatCover.ThreeQuarters,
                    "The emitted route did not reach real three-quarter cover.");
                var legacy=Turn(east,false,(soldier,"WWNNNNNNNNE"));
                var old=CampfireWardenTactics.Choose(sim.Capture(),east,legacy,out var reason);
                Require(old?.Kind==CommandKind.TacticalStep&&old.X==9&&old.Y==8&&!reason.Contains("cover"),
                    "Equipped-touch behavior changed. "+reason);
            });
            cases.Add("campfire_tactical_warden_post",()=>{
                var guard=foes[5];
                var menu=Turn(guard,true,(soldier,"WWNNNNNNNE"));
                var initial=sim.Capture();
                var step=CampfireWardenTactics.Choose(initial,guard,menu,out var why);
                Require(step?.Kind==CommandKind.TacticalStep&&step.X==10&&step.Y==8&&why.Contains("take three-quarter cover"),
                    "An exposed cargo guard did not shelter within post reach. "+why);
                var hidden=initial.Copy();
                Place(hidden,soldier,3,2);
                Require(!ObservationRules.LocationKnown(hidden,guard,soldier)
                    &&CampfireWardenTactics.Choose(hidden,guard,menu,out var concealed)?.Kind==CommandKind.EndRegularTurn
                    &&!concealed.Contains("cover"),"Cargo guard reacted to an unseen crossbow.");
                Play(step);
                var hold=CampfireWardenTactics.Choose(sim.Capture(),guard,Menu(guard),out why);
                Require(hold?.Kind==CommandKind.EndRegularTurn&&why.Contains("hold three-quarter cover"),
                    "Cargo guard oscillated away from cover or deserted its stores. "+why);
                Play(hold);
            });
            cases.Add("campfire_tactical_warden_pincer",()=>{
                var leader=foes[0];
                var menu=Turn(leader,true,(p,"WWNNNNEEEEENN"));
                var initial=sim.Capture();
                var step=CampfireWardenTactics.Choose(initial,leader,menu,out var why);
                Require(step?.Kind==CommandKind.TacticalStep&&step.X==7&&step.Y==6&&why.Contains("set up pincer"),
                    "Watch leader missed the supported diagonal. "+why);
                var alone=initial.Copy();
                Place(alone,foes[2],2,1);
                var unsupported=CampfireWardenTactics.Choose(alone,leader,menu,out var isolated);
                Require(!ObservationRules.CanSee(alone,leader,foes[2])&&unsupported?.Kind==CommandKind.TacticalStep
                    &&unsupported.X==7&&unsupported.Y==7&&!isolated.Contains("pincer"),
                    "Unseen ally influenced the route. "+isolated);
                Play(step);
                var strike=CampfireWardenTactics.Choose(sim.Capture(),leader,Menu(leader),out why);
                Require(strike?.Kind==CommandKind.AttackCreatureFeature&&strike.Target==p&&why.Contains("coordinated pincer"),
                    "Warden did not take the admitted coordinated strike. "+why);
                Play(strike);
                Require(sim.Capture().MeleeAttacks.Last().Attack.Modifier==7,"Heavy Blow failed to earn exactly +2.");
            });
            cases.Add("campfire_tactical_warden_defence",()=>{
                var west=foes[2];
                var menu=Turn(west,true,(p,"WWNNNNEEEEENN"),(cl,"WWWNNNNEEEENNN"));
                var s=sim.Capture();
                var ordinary=CampfireWardenTactics.Choose(s,west,menu,out var why);
                Require(ordinary?.Kind==CommandKind.AttackCreatureFeature&&ordinary.Target==cl,
                    "Missing equal-priority Cleric control. "+why);
                var protectedPair=s.Copy();
                protectedPair.SourceProtective=new SourceProtectiveUse(s.Revision,s.Encounter.TurnOrdinal);
                var defended=CampfireWardenTactics.Choose(protectedPair,west,menu,out why);
                Require(defended?.Target==p&&why.Contains("Protective Stance"),"Visible armed protector ignored. "+why);
                var roll=DiceStream.Draw(1,20);
                s.SourceChallenge=new SourceChallengeUse(s.Revision,s.Encounter.TurnOrdinal,west,roll.Value+1,1,12,1,roll.NextState);
                var challenged=CampfireWardenTactics.Choose(s,west,menu,out why);
                Require(challenged?.Target==p&&why.Contains("Challenge")
                    &&CampfireWardenTactics.Choose(s,west,new[]{ordinary},out _)==ordinary,
                    "Challenge was ignored or forced a non-admitted target. "+why);
                Place(s,p,3,8);Place(protectedPair,p,3,8);
                var only=new[]{ordinary};
                Require(!ObservationRules.CanSee(s,west,p)
                    &&CampfireWardenTactics.Choose(s,west,only,out var one)==ordinary
                    &&CampfireWardenTactics.Choose(protectedPair,west,only,out var two)==ordinary&&one==two
                    &&!one.Contains("Challenge")&&!one.Contains("Protective"),"Hidden Paladin affected the strike.");
            });
        }
    }
}
#endif
