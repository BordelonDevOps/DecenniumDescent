#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireWardenCases(Dictionary<string,Action> cases,string directory)
        {
            const string p=CampfireSourceRosterContent.Paladin,cl=CampfireSourceRosterContent.Cleric;
            const string thief=CampfireSourceRosterContent.Thief,soldier=CampfireSourceRosterContent.Soldier;
            string east=CampfireSourceScenario.Enemies[1],west=CampfireSourceScenario.Enemies[2];

            // Counterfactuals use detached captures only. They never enter the
            // engine, save file or replay. Both worlds receive the same commands.
            void Place(Snapshot s,string actor,int x,int y) {
                var body=s.Actors.Single(b=>b.Id==actor);
                body.X=x;body.Y=y;
            }
            void OneHp(Snapshot s,string actor) {
                s.Lives=s.Lives.Select(x=>x.ActorId!=actor?x:new ActorLifeRecord(x.ActorId,x.MaximumHp,1,x.TemporaryHp,
                    x.LinkedInjuries,x.Stable,x.Dead,x.UsesDeathSaves,x.DeathSuccesses,x.DeathFailures,x.StableUntil,
                    x.LastDeathTurn,x.Prone,x.HeldItems)).ToArray();
            }
            cases.Add("campfire_warden_observation",()=>{
                var s=WardenTurn(1,east,false,out var menu,checkReturn:true);
                Place(s,p,6,6);
                Place(s,thief,2,1);
                Require(!ObservationRules.LocationKnown(s,east,thief)&&ObservationRules.CanSee(s,east,p),"Expected hidden and visible fronts.");
                var first=CampfireWardenTactics.Choose(s,east,menu,out var before);
                // Move from behind the south wall to the far side of the
                // northern wall, concealed on the watch's own side of the fire.
                Place(s,thief,10,12);
                Require(!ObservationRules.LocationKnown(s,east,thief),"Counterfactual revealed the Thief.");
                var second=CampfireWardenTactics.Choose(s,east,menu.Reverse().ToArray(),out var after);
                Require(first?.Kind==CommandKind.TacticalStep&&first==second&&before==after&&!before.Contains(thief),
                    "Unobserved location or offer order affected a warden.");
                OneHp(s,thief);
                Require(CampfireWardenTactics.Choose(s,east,menu,out var wounded)==first&&wounded==before,
                    "Hidden health affected a warden.");
                Require(!ObservationRules.LocationKnown(s,east,soldier),"Soldier must be concealed before the identity swap.");
                var oldSoldier=s.Actors.Single(x=>x.Id==soldier);
                Place(s,thief,oldSoldier.X,oldSoldier.Y);Place(s,soldier,10,12);
                Require(!ObservationRules.LocationKnown(s,east,soldier)&&!ObservationRules.LocationKnown(s,east,thief)
                    &&CampfireWardenTactics.Choose(s,east,menu,out var swapped)==first&&swapped==before,
                    "Swapping two concealed identities changed the watch decision.");
                var old=CampfireSourceScenario.CreateCommanderPolicy().Initial();
                Require(CampfireWardenTactics.Choose(old,east,menu,out _)==null,"Commander inherited the successor policy.");
            });
            cases.Add("campfire_warden_stores",()=>{
                foreach(bool cargo in new[]{false,true}){
                    string keeper=CampfireSourceScenario.Enemies[cargo?5:3];
                    var s=WardenTurn(1,keeper,false,out var menu);
                    // Hold despite a genuinely visible target outside the
                    // defended position. Keep the same paid menu for the breach.
                    Place(s,soldier,cargo?12:5,5);
                    Require(ObservationRules.CanSee(s,keeper,soldier),"Distant contact not visible to "+keeper);
                    var hold=CampfireWardenTactics.Choose(s,keeper,menu,out var why);
                    Require(hold?.Kind==CommandKind.EndRegularTurn&&why.Contains("guard post"),
                        "Unthreatened stores abandoned for a distant contact. "+why);
                    Place(s,soldier,cargo?11:5,cargo?6:7);
                    Require(ObservationRules.CanSee(s,keeper,soldier),"Passage contact not visible to "+keeper);
                    var assist=CampfireWardenTactics.Choose(s,keeper,menu,out why);
                    Require(assist?.Kind==CommandKind.TacticalStep&&menu.Contains(assist)&&why.Contains("support breached passage"),
                        "Threatened neighboring passage did not receive support. "+why);
                }
            });
            cases.Add("campfire_warden_fronts",()=>{
                var s=WardenTurn(1,east,false,out var menu);
                Place(s,p,6,6);Place(s,cl,5,7);Place(s,soldier,5,6);Place(s,thief,6,5);
                Require(ObservationRules.CanSee(s,east,p),"Missing west contact.");
                var reinforce=CampfireWardenTactics.Choose(s,east,menu,out var concentrated);
                Require(reinforce?.Kind==CommandKind.TacticalStep&&reinforce.X==9&&concentrated.Contains("reinforce"),
                    "A warden with no local breach must respond to the concentrated assault. "+concentrated);
                Place(s,cl,12,5);
                Require(ObservationRules.CanSee(s,east,cl),"Missing east contact.");
                var protect=CampfireWardenTactics.Choose(s,east,menu,out var split);
                Require(protect?.Kind==CommandKind.TacticalStep&&protect.X==11&&protect.Y==6&&split.Contains(cl),
                    "Main watch ignored the breach on its side. "+split);
                Require(menu.Contains(protect)&&menu.Contains(reinforce),"Policy invented a step.");
            });
            cases.Add("campfire_warden_challenge",()=>{
                bool resisted=false,failed=false;
                for(uint trial=1;trial<=10&&!(resisted&&failed);trial++) {
                    var s=WardenTurn(trial,west,true,out var menu);
                    var save=s.SourceChallenge;
                    Require(save!=null&&save.TargetId==west&&SourceGuardianRules.Challenged(s,west)!=save.Success,
                        "Challenge did not resolve through the real save.");
                    var ordinary=menu.Single(c=>c.Kind==CommandKind.AttackCreatureFeature&&c.Target==p
                        &&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome);
                    // Both attacks were admitted for this exact turn before the
                    // isolated lost-sight control below.
                    Require(ObservationRules.CanSee(s,west,p)&&ObservationRules.CanSee(s,west,cl),"Both targets must be visible.");
                    var other=menu.Single(c=>c.Kind==CommandKind.AttackCreatureFeature&&c.Target==cl
                            &&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome);
                    var choice=CampfireWardenTactics.Choose(s,west,menu,out var reason);
                    Require(choice==(save.Success?other:ordinary),"Only a failed save can favor the challenger. "+reason);
                    OneHp(s,save.Success?p:cl);
                    Require(CampfireWardenTactics.Choose(s,west,menu,out var wounded)==choice&&wounded==reason,
                        "A conscious target's exact HP overrode the observed threat.");
                    Require(CampfireWardenTactics.Choose(s,west,new[]{other},out _)==other,"Challenge forced an attack.");
                    if(save.Success)resisted=true;
                    else {
                        failed=true;
                        Place(s,p,3,8);
                        Require(!SourceGuardianRules.Disadvantage(s,west,cl)
                            &&CampfireWardenTactics.Choose(s,west,new[]{other},out _)==other,"Unseen challenger affected targeting.");
                    }
                }
                Require(failed&&resisted,"Missing failed or resisted Challenge control.");
            });

            Snapshot WardenTurn(uint seed,string observer,bool challenge,out Command[] menu,bool checkReturn=false)
            {
                var policy=CampfireSourceScenario.CreatePincerPolicy(seed);
                var sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Command Find(string actor,CommandKind kind,Func<Command,bool> match=null) {
                    var grant=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority():
                        CampfireSourceScenario.Enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
                    return policy.DiscoverCommands(sim.Capture(),grant,actor).FirstOrDefault(c=>c.Kind==kind
                        &&(match==null||match(c))&&sim.QueryCommand(grant,c).Admissible);
                }
                void Play(Command c) {
                    Require(c!=null,"Warden fixture missing command at "+sim.Capture().Revision);
                    var result=sim.Execute(EntryGrant(c),c);
                    Require(result.Outcome==Outcome.Committed,"Warden fixture "+c.Kind+" "+result.Code);
                }
                Play(Find(thief,CommandKind.BeginCampfireApproach));
                void Walk(string who,string path) {
                    foreach(char step in path) {
                        int x=step=='W'?-1:step=='E'?1:0,y=step=='N'?1:0;
                        Play(Find(who,CommandKind.BeginWorldStep,c=>c.X==x&&c.Y==y));
                        while(sim.Capture().WorldTraversals.Length!=0)Play(Find(who,CommandKind.AdvanceClock));
                    }
                }
                if(challenge){Walk(p,"WWNNNNEEEEENN");Walk(cl,"WWWNNNNEEEENNN");}
                Play(Find(thief,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon
                    &&c.CampfireOpening.Intent.Target==""));
                if(sim.Capture().SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                    Play(Find(p,CommandKind.ResolveCampfireInitiativeTie));
                int paladinTurns=0;
                for(int i=0;i<32;i++) {
                    string actor=sim.Capture().Encounter.CurrentActor;
                    var discard=Find(actor,CommandKind.DiscardCampfireOpening);
                    if(discard!=null)Play(discard);
                    if(sim.Capture().MercyPending!=null)Play(Find(p,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0));
                    var stance=Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Aggressive);
                    if(actor==observer&&stance!=null) {
                        var guard=Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded);
                        Require(guard!=null,"Missing native Guarded stance.");
                        var start=sim.Capture();
                        var selected=CampfireWardenTactics.Choose(start,actor,new[]{stance,guard},out var reason);
                        Require(selected==(challenge?stance:guard),"Wrong stance for the observed approach. "+reason);
                        var fallback=selected==stance?guard:stance;
                        Require(CampfireWardenTactics.Choose(start,actor,new[]{fallback},out _)==fallback,
                            "Warden ignored the only available stance.");
                        stance=selected;
                    }
                    if(stance!=null)Play(stance);
                    // A first, surprised turn may end without a legal attack.
                    // Wait until both adjacent targets can actually be chosen.
                    if(challenge&&actor==p&&++paladinTurns==2)
                        Play(Find(actor,CommandKind.UseRighteousChallenge,c=>c.Target==observer));
                    var s=sim.Capture();
                    if(actor==observer&&(!challenge||s.SourceChallenge!=null)) {
                        var grant=CampfireSourceScenario.EnemyAuthority();
                        menu=policy.DiscoverCommands(s,grant,actor).Where(c=>sim.QueryCommand(grant,c).Admissible).ToArray();
                        if(menu.Any(c=>c.Kind==(challenge?CommandKind.AttackCreatureFeature:CommandKind.TacticalStep))) {
                            if(checkReturn) {
                                var hold=CampfireWardenTactics.Choose(s,observer,menu,out _);
                                Require(hold?.Kind==CommandKind.EndRegularTurn,"Unthreatened watch abandoned its post.");
                                Play(menu.Single(c=>c.Kind==CommandKind.TacticalStep&&c.X==11&&c.Y==7));
                                var away=sim.Capture();
                                var moves=policy.DiscoverCommands(away,grant,observer).Where(c=>sim.QueryCommand(grant,c).Admissible).ToArray();
                                var back=CampfireWardenTactics.Choose(away,observer,moves,out var why);
                                Require(back?.Kind==CommandKind.TacticalStep&&back.X==10&&back.Y==7&&why.Contains("return to post"),
                                    "Unthreatened watch failed to return to its post. "+why);
                            }
                            return s;
                        }
                    }
                    Play(Find(actor,CommandKind.EndRegularTurn));
                }
                throw new Exception("Warden failed to reach an active turn.");
            }
        }
    }
}
#endif
