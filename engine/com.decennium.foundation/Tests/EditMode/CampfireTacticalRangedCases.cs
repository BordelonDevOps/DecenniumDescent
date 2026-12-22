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
        private static void AddCampfireTacticalRangedCases(Dictionary<string,Action> cases,string directory)
        {
            const string soldier=CampfireSourceRosterContent.Soldier,cleric=CampfireSourceRosterContent.Cleric,
                paladin=CampfireSourceRosterContent.Paladin,thief=CampfireSourceRosterContent.Thief;
            uint seed=816;
            var enemies=CampfireSourceScenario.Enemies;
            string half=enemies[0],exposed=enemies[1],strong=enemies[2];
            TestOnlySharedWorldPolicy policy=null;
            Simulation sim=null;
            Command Find(string actor,CommandKind kind,Func<Command,bool> match=null)
            {
                var grant=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority()
                    :enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
                return policy.DiscoverCommands(sim.Capture(),grant,actor).FirstOrDefault(c=>c.Kind==kind
                    &&(match==null||match(c))&&sim.QueryCommand(grant,c).Admissible);
            }
            void Play(string actor,CommandKind kind,Func<Command,bool> match=null)
            {
                var c=Find(actor,kind,match);
                Require(c!=null,"Missing "+kind+" for "+actor+" at r"+sim.Capture().Revision);
                var result=sim.Execute(EntryGrant(c),c);
                Require(result.Outcome==Outcome.Committed,"Rejected "+kind+" with "+result.Code);
            }
            void ToTurn(string actor,long round,Action<string,long> beforeEnd=null)
            {
                for(int i=0;i<22;i++) {
                    var s=sim.Capture();string current=s.Encounter.CurrentActor;
                    if(s.MercyPending!=null)Play(paladin,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0);
                    Play(current,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Aggressive);
                    if(current==actor&&s.Encounter.Round==round)return;
                    beforeEnd?.Invoke(current,s.Encounter.Round);
                    Play(current,CommandKind.EndRegularTurn);
                }
                throw new Exception("No turn for "+actor+" round "+round);
            }
            void Start(string actor,CommandKind opening,string target="",uint variation=816)
            {
                seed=variation;
                policy=CampfireSourceScenario.CreateTacticalPolicy(seed);
                sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Play(thief,CommandKind.BeginCampfireApproach);
                Play(thief,CommandKind.AdvanceClock);Play(thief,CommandKind.Hide);Play(thief,CommandKind.AdvanceClock);
                void Walk(string id,string path) {
                    foreach(char d in path) {
                        Play(id,CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==(d=='E'?1:0)&&c.Y==(d=='N'?1:0));
                        while(sim.Capture().WorldTraversals.Length!=0)Play(id,CommandKind.AdvanceClock);
                    }
                }
                Walk(thief,"N");
                Walk(actor,actor==soldier?"EEEEEENN":"EEEEENNN");
                Play(actor,CommandKind.DeclareCampfireOpening,c=>c.Target==target&&c.CampfireOpening.Intent.Kind==opening);
                ToTurn(actor,1);
                var start=sim.Capture();
                Require(CampfireTacticalProfile.Cover(start,actor,half)==CombatCover.Half
                    &&CampfireTacticalProfile.Cover(start,actor,strong)==CombatCover.ThreeQuarters
                    &&CampfireTacticalProfile.Cover(start,actor,exposed)==CombatCover.None,"Unexpected committed lane.");
            }
            CampfireSourceSession Restore()=>new CampfireSourceSession(seed:seed,saved:Bytes(sim),fullReplay:true);
            void Strict(string name)
            {
                Require(Restore().Save().SequenceEqual(Bytes(sim)),name+" diverged in strict replay.");
                EntrySave(sim,Path.Combine(directory,"tactical-"+name+".ddsave"));
            }
            void Check(CampfireSourceSession session,Command c,string target,CombatCover cover,int ac,int modifier,bool prepared=false)
            {
                var before=session.Save();
                var p=session.PreviewAttack(c);bool weapon=c.Kind!=CommandKind.UseDivineSmite;
                Require(p!=null&&p.Exact&&p.TargetId==target&&p.Modifier==modifier&&p.ArmorClass==ac&&p.Cover==cover
                    &&p.SteadyAim==(weapon&&cover==CombatCover.Half)&&p.AbilityLabel==(weapon?"DEX":"WIS")
                    &&p.Ability==(weapon?3:4)&&p.Proficiency==2&&p.Position.Prepared==prepared&&!p.Position.Pincer
                    &&!p.Advantage&&!p.Disadvantage&&p.HitBasisPoints==500*(21+modifier-ac),
                    c.Kind+" forecast "+target+" was "+p?.Modifier+" vs "+p?.ArmorClass+" "+p?.Cover+" "+p?.PercentText+" "+p?.Reason);
                var old=session.PreviewShot(c);
                Require((weapon?old?.HitBasisPoints==p.HitBasisPoints:old==null)
                    &&ReferenceEquals(p,session.PreviewAttack(c))&&session.Save().SequenceEqual(before),
                    "Forecast changed state, bypassed redaction or altered legacy output.");
            }
            void Commit(CampfireSourceSession session,Command c)
            {
                var p=session.PreviewAttack(c);
                var result=sim.Execute(EntryGrant(c),c);
                Require(result.Outcome==Outcome.Committed&&session.SubmitPlayer(c).Outcome==Outcome.Committed
                    &&session.Save().SequenceEqual(Bytes(sim))&&session.PreviewAttack(c)==null&&session.PreviewShot(c)==null,
                    c.Kind+" command/replay/cache disagreement "+result.Code);
                var s=sim.Capture();
                var roll=c.Kind==CommandKind.UseDivineSmite?s.SourceDivineSmite.Uses.Single().Attack:s.RangedAttacks.Single().Attack;
                Require(roll.Modifier==p.Modifier&&roll.ArmorClass==p.ArmorClass&&roll.Second==0
                    &&roll.Hit==(roll.Selected==20||roll.Selected!=1&&roll.Selected+p.Modifier>=p.ArmorClass),
                    "Committed attack differed from preview.");
            }
            cases.Add("campfire_tactical_ranged_math",()=>{
                int? Chance(int position,CombatCover grade,bool threat=false)=>RangedAttackRules.HitBasisPoints(
                    new RangedAttackRequest(15,80,320,11,3,2,true,position,grade,true,true,true,false,threat,
                        new ConditionClauses(),new ConditionClauses()));
                Require(Chance(0,CombatCover.None)==7500&&Chance(2,CombatCover.None)==8500
                    &&Chance(0,CombatCover.None,true)==5625&&Chance(2,CombatCover.None,true)==7225
                    &&Chance(0,CombatCover.Half)==6500&&Chance(2,CombatCover.ThreeQuarters)==6000
                    &&Chance(2,CombatCover.Total)==null,"Soldier +5, Aggressive AC 11 or d20 selection mismatch.");
            });
            cases.Add("campfire_tactical_ranged_native",()=>{
                Start(soldier,CommandKind.SniperShot,half);
                var before=Bytes(sim);
                var session=Restore();
                var sniper=session.Options(soldier).First(c=>c.Kind==CommandKind.SniperShot&&c.Target==half);
                Check(session,sniper,half,CombatCover.Half,13,7,true);
                Commit(session,sniper);
                Require(!sim.Capture().RangedAttacks.Single().Damage.Amendment.Concealed,
                    "Cover or preparation granted Sniper concealment.");
                Strict("sniper");
                sim=new Simulation(policy,new SnapshotCodec().Decode(before),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Play(soldier,CommandKind.DiscardCampfireOpening);
                session=Restore();
                var options=session.Options(soldier);
                foreach(var kind in new[]{CommandKind.AttackRepeatingCrossbow,CommandKind.WarningShot,CommandKind.CoveringFire,CommandKind.SniperShot}) {
                    Command Shot(string id)=>options.First(c=>c.Kind==kind&&c.Target==id);
                    Check(session,Shot(exposed),exposed,CombatCover.None,13,5);
                    Check(session,Shot(half),half,CombatCover.Half,13,5);
                    Check(session,Shot(strong),strong,CombatCover.ThreeQuarters,18,5);
                }
                var ordinary=options.First(c=>c.Kind==CommandKind.AttackRepeatingCrossbow&&c.Target==half);
                // Detached controls never become command history, saves or game state.
                object Read(string name,Snapshot state)=>typeof(TestOnlySharedWorldPolicy)
                    .GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(policy,new object[]{state,ordinary});
                CampfireAttackPreview Forecast(Snapshot s)=>(CampfireAttackPreview)Read("PreviewTacticalRanged",s);
                void At(Snapshot state,string id,int x,int y) {
                    var a=state.Actors.Single(v=>v.Id==id);a.X=x;a.Y=y;
                }
                var pincer=sim.Capture();At(pincer,paladin,7,8);
                var flanked=Forecast(pincer);
                Require(flanked.Position.Pincer&&flanked.Modifier==7&&flanked.ArmorClass==13,"Actual ranged pincer missing.");
                var adjacent=sim.Capture();At(adjacent,exposed,9,5);
                var close=Forecast(adjacent);
                Require(close.SteadyAim&&close.Disadvantage&&close.Reason=="Enemy within 5 ft"&&close.HitBasisPoints==4225,
                    "Steady Aim erased the adjacent threat.");
                foreach(var control in new[]{sim.Capture(),adjacent}) {
                    var unseen=CampHealingMechanicalCondition(control,exposed,"Invisible","test.unseen");
                    var withheld=Forecast(unseen);
                    Require(withheld!=null&&!withheld.Exact&&withheld.HitBasisPoints==-1&&withheld.Modifier==0
                        &&withheld.ArmorClass==0&&!withheld.Disadvantage&&!withheld.Advantage&&withheld.Position.Bonus==0
                        &&Read("PreviewCampfireShot",unseen)==null,"Hidden observer location leaked from a ranged preview.");
                }
                Commit(session,options.First(c=>c.Kind==CommandKind.CoveringFire&&c.Target==strong));
                Strict("covering");
            });
            cases.Add("campfire_tactical_suppression",()=>{
                Start(soldier,CommandKind.AttackRepeatingCrossbow);
                Play(soldier,CommandKind.DiscardCampfireOpening);
                var session=Restore();
                var c=session.Options(soldier).First(x=>x.Kind==CommandKind.SuppressionFire
                    &&x.SuppressionFire.TargetIds.SequenceEqual(new[]{half,strong}));
                Require(session.PreviewAttack(c)==null&&session.PreviewShot(c)==null,"Saving throw borrowed an attack forecast.");
                EntryCommit(sim,c);
                var volley=sim.Capture().SuppressionFireVolleys.Single();
                Require(volley.DamageDice.Length==1&&volley.AmmunitionLotIds.Length==3&&volley.Targets.Length==2
                    &&volley.SaveDc==13,"Cover altered the volley cost, damage dice or DC.");
                foreach(var result in volley.Targets) {
                    int expected=2+(result.TargetActorId==half?2:5);
                    Require(result.SaveModifier==expected&&result.SaveNatural>0&&result.SaveTotal==result.SaveNatural+expected
                        &&result.SaveSucceeded==(result.SaveTotal>=volley.SaveDc)
                        &&result.Damage==(result.SaveSucceeded?volley.DamageTotal/2:volley.DamageTotal),
                        "Volley lost shooter-relative DEX cover, added weapon Steady Aim or changed damage.");
                }
                ApproachDuplicate(sim,c);Strict("suppression");
            });
            cases.Add("campfire_tactical_spell",()=>{
                Start(cleric,CommandKind.UseDivineSmite);
                var session=Restore();
                var options=session.Options(cleric);
                Command Spell(string target)=>options.First(c=>c.Kind==CommandKind.UseDivineSmite&&c.Target==target);
                int BaseAc(string id)=>TestOnlyClubAttackPolicy.ActiveStance(sim.Capture(),id)?.Kind==CombatStance.Aggressive?11:13;
                Check(session,Spell(half),half,CombatCover.Half,BaseAc(half)+2,6);
                Check(session,Spell(strong),strong,CombatCover.ThreeQuarters,BaseAc(strong)+5,6);
                Check(session,Spell(exposed),exposed,CombatCover.None,BaseAc(exposed),6);
                Commit(session,Spell(half));Strict("divine");
            });
            cases.Add("campfire_tactical_overwatch",()=>{
                string mover=enemies[4];
                foreach(uint variation in new uint[]{816,14}){
                    Start(soldier,CommandKind.AttackRepeatingCrossbow,variation:variation);
                    Play(soldier,CommandKind.DiscardCampfireOpening);
                    Play(soldier,CommandKind.EndRegularTurn);
                    ToTurn(mover,2,(actor,round)=>{
                        if(actor==soldier&&round==2)Play(actor,CommandKind.DesignateOverwatch,c=>c.X==8&&c.Y==7);
                    });
                    Play(mover,CommandKind.TacticalStep,c=>c.X==8&&c.Y==9);
                    var session=Restore();
                    var responses=session.Options(soldier).Where(c=>c.Kind==CommandKind.RespondOverwatch).ToArray();
                    Require(responses.Length==2&&session.PreviewAttack(responses.Single(c=>!c.Combat.Choice))==null,
                        "Expected an actual fire/hold decision after movement.");
                    var fire=responses.Single(c=>c.Combat.Choice);
                    Check(session,fire,mover,CombatCover.Half,11,5);
                    Commit(session,fire);
                    var roll=sim.Capture().RangedAttacks.Single().Attack;
                    Require(roll.Hit==(variation==14),"Expected a separate hit and miss control. Seed "+variation+" rolled "+roll.Selected);
                    if(roll.Hit) {
                        Play(soldier,CommandKind.ResolveOverwatchRider,c=>c.OverwatchRider==OverwatchRider.Push);
                        Require(sim.Capture().OverwatchRiderChoices.Single().SaveModifier==1,"Cover changed a STR save.");
                    }
                    Strict("overwatch-"+variation);
                }
            });
        }
    }
}
#endif
