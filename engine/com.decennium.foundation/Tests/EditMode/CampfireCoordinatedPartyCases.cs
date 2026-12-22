#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireCoordinatedPartyCases(Dictionary<string,Action> cases)
        {
            const string soldier=CampfireSourceRosterContent.Soldier,thief=CampfireSourceRosterContent.Thief,
                paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
            var enemies=CampfireSourceScenario.Enemies;
            TestOnlySharedWorldPolicy policy=null;
            Simulation sim=null;
            Authority Grant(string actor)=>enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
            Command Find(string actor,CommandKind kind,Func<Command,bool> filter=null)
            {
                var grant=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority():Grant(actor);
                return policy.DiscoverCommands(sim.Capture(),grant,actor).FirstOrDefault(c=>c.Kind==kind
                    &&(filter==null||filter(c))&&sim.QueryCommand(grant,c).Admissible);
            }
            Command[] Menu(string actor)
            {
                var grant=Grant(actor);
                return policy.DiscoverCommands(sim.Capture(),grant,actor).Where(c=>sim.QueryCommand(grant,c).Admissible).ToArray();
            }
            void Play(Command c)
            {
                Require(c!=null,"Missing coordinated choice at r"+sim.Capture().Revision);
                var result=sim.Execute(EntryGrant(c),c);
                Require(result.Outcome==Outcome.Committed,"Coordinated action "+c.Kind+" failed "+result.Code);
            }
            void Start(uint seed)
            {
                policy=CampfireSourceScenario.CreateCoordinatedPolicy(seed);
                sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Play(Find(thief,CommandKind.BeginCampfireApproach));
            }
            void Walk(string actor,string route)
            {
                foreach(char d in route){
                    int x=d=='W'?-1:d=='E'?1:0,y=d=='N'?1:d=='S'?-1:0;
                    Play(Find(actor,CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==x&&c.Y==y));
                    while(sim.Capture().WorldTraversals.Length!=0)Play(Find(actor,CommandKind.AdvanceClock));
                }
            }
            Command Choose(string actor,Command[] choices)
            {
                var s=sim.Capture();
                var before=Bytes(sim);
                var selected=CampfirePartyGuide.CombatAction(s,actor,choices);
                Require(selected!=null&&choices.Contains(selected)&&before.SequenceEqual(new SnapshotCodec().Encode(s)),
                    "Guide invented a command or mutated the candidate state for "+actor);
                return selected;
            }
            void Turn(string actor,params (string Who,string Route)[] staging)
            {
                Start(210);
                foreach(var item in staging)Walk(item.Who,item.Route);
                Play(Find(thief,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon
                    &&c.CampfireOpening.Intent.Target==""));
                if(sim.Capture().SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                    Play(Find(paladin,CommandKind.ResolveCampfireInitiativeTie));
                for(int i=0;i<22;i++){
                    var s=sim.Capture();string current=s.Encounter.CurrentActor;
                    if(s.MercyPending!=null)Play(Find(paladin,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0));
                    var discard=Find(current,CommandKind.DiscardCampfireOpening);
                    if(discard!=null)Play(discard);
                    if(current==actor&&s.Encounter.Round==2)return;
                    var stance=Find(current,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded);
                    if(stance!=null)Play(stance);
                    Play(Find(current,CommandKind.EndRegularTurn));
                }
                throw new InvalidOperationException("Missing coordinated role turn.");
            }
            void Guard(string actor)=>Play(Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded));

            cases.Add("campfire_coordinated_soldier_guide",()=>{
                Turn(soldier,(thief,"N"),(soldier,"EEEEEENNNN"));
                var stance=Choose(soldier,Menu(soldier));
                Require(stance.Kind==CommandKind.SelectCombatStance&&stance.Combat.Stance==(int)CombatStance.Guarded,
                    "Soldier gave up the Reaction while pinned.");
                Play(stance);
                var menu=Menu(soldier);
                var step=Choose(soldier,menu);
                Require(step.Kind==CommandKind.Disengage,"Expected a paid retreat, got "+step.Kind);
                Play(step);
                var walk=Choose(soldier,Menu(soldier));
                Require(walk.Kind==CommandKind.TacticalStep&&!CampfireHazardProfile.IsCell(sim.Capture(),walk.X,walk.Y),
                    "Soldier did not withdraw safely.");
                Play(walk);
                for(int i=0;i<8;i++){
                    var next=Choose(soldier,Menu(soldier));
                    Play(next);
                    if(next.Kind==CommandKind.DesignateOverwatch){
                        Require(sim.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent,
                            "Retreat refunded the paid Action.");
                        return;
                    }
                    Require(next.Kind==CommandKind.TacticalStep,"Missing paid firing lane after retreat. "+next.Kind);
                }
                throw new InvalidOperationException("Retreat loop.");
            });

            cases.Add("campfire_coordinated_thief_guide",()=>{
                foreach(uint seed in new uint[]{14,9}){
                    Start(seed);
                    Play(Find(thief,CommandKind.AdvanceClock));Play(Find(thief,CommandKind.Hide));
                    Play(Find(thief,CommandKind.AdvanceClock));
                    Walk(thief,"NWWWNNNNNNEEEES");Walk(soldier,"EEEEEENNN");
                    Play(Find(thief,CommandKind.PrepareBackstab,x=>x.Target==enemies[2]
                        &&x.CampfireOpening.Intent.Combat.WeaponAbility==CharacterAbility.Dexterity
                        &&x.CampfireOpening.Intent.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome
                        &&x.CampfireOpening.Intent.Combat.PressInstruction==PressHitInstruction.KeepExisting));
                    Play(Find(soldier,CommandKind.DeclareCampfireOpening,c=>c.Target==enemies[0]
                        &&c.CampfireOpening.Intent.Kind==CommandKind.AttackRepeatingCrossbow));
                    if(seed==14){
                        Guard(soldier);Play(Find(soldier,CommandKind.AttackRepeatingCrossbow));Play(Find(soldier,CommandKind.EndRegularTurn));
                    }
                    Guard(thief);
                    var menu=Menu(thief);
                    var attack=Choose(thief,menu);
                    Require(CampfireCoordination.IsPlannedStrike(sim.Capture(),attack)
                        &&Choose(thief,menu.Reverse().ToArray())==attack,
                        "The player plan was replaced with Feint or depended on a private Hide outcome.");
                    Play(attack);
                    var escape=Choose(thief,Menu(thief));
                    Require(escape.Kind==CommandKind.UseCunningMovement,"Missing post-strike escape. "+escape.Kind);
                    Play(escape);
                    Require(Choose(thief,Menu(thief)).Kind==CommandKind.EndRegularTurn,
                        "Guide walked back into danger without an Action.");
                }
            });

            cases.Add("campfire_coordinated_divine_guide",()=>{
                Turn(cleric,(paladin,"WWNNNNEEEEENN"),(cleric,"WWWNNNNEEEENNN"));
                Guard(cleric);
                var attack=Choose(cleric,Menu(cleric));
                Require(attack.Kind==CommandKind.UseDivineSmite,"Healthy group received no offensive support. "+attack.Kind);
                Play(attack);
                Turn(paladin,(paladin,"WWNNNNEEEEENN"),(cleric,"WWWNNNNEEEENNN"));
                Guard(paladin);
                var protection=Choose(paladin,Menu(paladin));
                Require(protection.Kind==CommandKind.UseProtectiveStance||protection.Kind==CommandKind.UseRighteousChallenge,
                    "A threatened companion did not receive frontline protection. "+protection.Kind);
                Play(protection);
            });

            cases.Add("campfire_coordinated_warden_guide",()=>{
                string west=enemies[2];
                Turn(west,(paladin,"WWNNNNEEEEENN"),(cleric,"WWWNNNNEEEENNN"));
                Guard(west);
                var s=sim.Capture();var menu=Menu(west);
                var attack=CampfireWardenTactics.Choose(s,west,menu,out var why);
                Require(attack?.Kind==CommandKind.AttackCreatureFeature&&why.Contains("engaged in melee")
                    &&CampfireWardenTactics.Choose(s,west,menu.Reverse().ToArray(),out _)==attack,
                    "Guard ignored a visible armed opponent. "+why);
                var detached=s.Copy();
                var body=detached.Actors.Single(a=>a.Id==soldier);body.X=2;body.Y=1;
                Require(!ObservationRules.LocationKnown(detached,west,soldier)
                    &&CampfireWardenTactics.Choose(detached,west,menu,out var reason)==attack&&reason==why,
                    "An unobserved actor changed the guard response.");
                Play(attack);
            });
        }
    }
}
#endif
