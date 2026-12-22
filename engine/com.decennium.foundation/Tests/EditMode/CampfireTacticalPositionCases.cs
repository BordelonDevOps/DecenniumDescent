#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireTacticalPositionCases(Dictionary<string,Action> cases,string directory)
        {
            // Exercise internal predicates without extending the player-facing API.
            const BindingFlags hidden=BindingFlags.Static|BindingFlags.NonPublic;
            MethodInfo Predicate(string name)=>typeof(CampfireSourceSession).Assembly
                .GetType("Decennium.Foundation.Laboratory.CampfirePositionRules",true).GetMethod(name,hidden);
            cases.Add("campfire_tactical_angles",()=>{
                var opposed=Predicate("Opposed");
                RuleQuantity Q(long n,long d=1)=>new RuleQuantity(n,d);
                bool Angle(RuleQuantity x,RuleQuantity y,RuleQuantity u,RuleQuantity v)
                    =>(bool)opposed.Invoke(null,new object[]{x,y,Q(6),Q(6),u,v});
                Require(Angle(Q(9),Q(6),Q(5),Q(7))&&Angle(Q(5),Q(7),Q(9),Q(6)),"Inclusive 135-degree boundary or symmetry lost.");
                Require(Angle(Q(9),Q(6),Q(5),Q(6999999999999999999L,1000000000000000000L))
                    &&!Angle(Q(9),Q(6),Q(5),Q(7000000000000000001L,1000000000000000000L)),
                    "Fractional endpoints on opposite sides of 135 degrees collapsed.");
                Require(Angle(Q(13,2),Q(13,2),Q(9,2),Q(9,2))&&!Angle(Q(7),Q(6),Q(6),Q(5))
                    &&!Angle(Q(7),Q(6),Q(10),Q(6))&&!Angle(Q(6),Q(6),Q(7),Q(6))
                    &&!Angle(Q(7),Q(6),Q(6),Q(6)),"Opposite, perpendicular, collinear or zero-vector control failed.");
            });
            cases.Add("campfire_tactical_pincer",()=>{
                const string soldier=CampfireSourceRosterContent.Soldier,paladin=CampfireSourceRosterContent.Paladin;
                const string thief=CampfireSourceRosterContent.Thief;
                string enemy=CampfireSourceScenario.Enemies[0],partner=CampfireSourceScenario.Enemies[1];
                var test=Predicate("Pincer");
                bool Pincer(Snapshot s,string from,string target,bool ranged)
                    =>(bool)test.Invoke(null,new object[]{s,from,target,ranged});
                bool Shot(Snapshot s)=>Pincer(s,soldier,enemy,true);
                void At(Snapshot s,string id,int x,int y) {
                    var a=s.Actors.Single(b=>b.Id==id);a.X=x;a.Y=y;
                    s.RepeatingCrossbows=s.RepeatingCrossbows.Select(w=>w.HeldBy==id?
                        new RepeatingCrossbowRecord(w.Id,w.ProfileId,w.OwnerId,w.CustodianId,w.HeldBy,w.GripHands,x,y,w.LoadedBoltLots.ToArray()):w).ToArray();
                }
                // Only detached component snapshots move here. No arranged input
                // enters a simulation, a save, or a replay.
                Snapshot Lane(Snapshot original) {
                    var copy=original.Copy();
                    At(copy,paladin,7,7);At(copy,enemy,8,7);At(copy,soldier,11,7);At(copy,partner,13,7);
                    At(copy,CampfireSourceScenario.Enemies[2],6,10);
                    return copy;
                }
                void LoseContact(Snapshot s,string actor,bool prone) {
                    s.Lives=s.Lives.Select(l=>l.ActorId!=actor?l:new ActorLifeRecord(actor,l.MaximumHp,prone?l.Hp:0,
                        l.TemporaryHp,l.LinkedInjuries,false,false,l.UsesDeathSaves,0,0,null,l.LastDeathTurn,prone,l.HeldItems)).ToArray();
                }
                var policy=CampfireSourceScenario.CreateTacticalPolicy(210);
                var sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Command Find(string id,CommandKind kind,Func<Command,bool> filter=null) {
                    var grant=CampfireSourceScenario.Party.Contains(id)?CampfireSourceScenario.PlayerAuthority():CampfireSourceScenario.EnemyAuthority();
                    return policy.DiscoverCommands(sim.Capture(),grant,id).FirstOrDefault(c=>c.Kind==kind
                        &&(filter==null||filter(c))&&sim.QueryCommand(grant,c).Admissible);
                }
                void Play(Command c) {
                    Require(c!=null,"Missing tactical position command at r"+sim.Capture().Revision);
                    var result=sim.Execute(EntryGrant(c),c);
                    Require(result.Outcome==Outcome.Committed,c.Kind+" failed: "+result.Code);
                }
                Play(Find(paladin,CommandKind.BeginCampfireApproach));
                Play(Find(paladin,CommandKind.DeclareCampfireOpening,c=>c.Target==""&&c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon));
                var entry=sim.Capture();
                Require(entry.SourceApproach.SurprisedActors.Contains(enemy)&&entry.SourceApproach.SurprisedActors.Contains(partner),
                    "Expected both wardens to start surprised.");
                var surprised=Lane(entry);
                At(surprised,partner,6,7);
                Require(!Pincer(surprised,enemy,paladin,false),"Surprise did not block coordinated attacks.");
                // Reach the Thief's own second-round turn to independently query Sneak Attack.
                for(int n=0;n<21;n++) {
                    var current=sim.Capture();
                    string id=current.Encounter.CurrentActor;
                    if(current.MercyPending!=null)Play(Find(paladin,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0));
                    var discard=Find(id,CommandKind.DiscardCampfireOpening);
                    if(discard!=null)Play(discard);
                    var stance=Find(id,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded);
                    if(stance!=null)Play(stance);
                    if(id==thief&&current.Encounter.Round==2)break;
                    Play(Find(id,CommandKind.EndRegularTurn));
                }
                var turn=sim.Capture();
                Require(turn.Encounter.Round==2&&turn.Encounter.CurrentActor==thief,"No second-round Thief control.");
                var ready=Lane(turn);
                Require(Shot(ready)&&Pincer(ready,paladin,enemy,false),"Melee/ranged coordination must work in either direction.");
                Require(!Pincer(ready,soldier,paladin,true),"An ally is not an enemy target.");
                var s=ready.Copy();
                At(s,paladin,7,6);Require(Shot(s),"Actual 135-degree melee support lost.");
                At(s,paladin,8,6);Require(!Shot(s),"Right-angle support counted.");
                var preview=Predicate("Potential");
                Require((bool)preview.Invoke(null,new object[]{s,soldier,enemy,true,8,10})&&!Shot(s),
                    "Preview failed to recognize a possible move or applied it before commit.");
                At(s,paladin,6,7);Require(!Shot(s),"Out-of-reach weapon counted.");
                At(s,partner,7,7);Require(!Shot(s),"Enemy supplied the party's melee threat.");
                s=ready.Copy();At(s,partner,6,7);
                Require(Pincer(s,enemy,paladin,false)&&Pincer(s,partner,paladin,false),"Deep Dwarf Heavy Blow lacked equal coordination.");
                s=ready.Copy();
                s.MeleeWeaponReadiness=s.MeleeWeaponReadiness.Select(w=>w.ItemId==paladin+".longsword.1"
                    ?new SourceWeaponReadinessRecord(w.ItemId,WeaponReadinessKind.BodyStowed,0):w).ToArray();
                Require(!Shot(s),"Stowed sword supplied a threat.");
                foreach(string id in new[]{soldier,paladin}) {
                    s=ready.Copy();LoseContact(s,id,true);Require(!Shot(s),"Prone participant qualified: "+id);
                    s=ready.Copy();LoseContact(s,id,false);Require(!Shot(s),"Unconscious participant qualified: "+id);
                    s=CampHealingMechanicalCondition(ready,id,"Incapacitated","test.position.incapacitated");
                    Require(!Shot(s),"Incapacitated participant qualified: "+id);
                    s=ready.Copy();GuardianLimitSight(s,id);Require(!Shot(s),"Unseeing participant qualified: "+id);
                }
                s=ready.Copy();
                s.ObservationProfiles=s.ObservationProfiles.Select(x=>x.ActorId==soldier
                    ?new ObservationProfileRecord(soldier,15,x.SearchRangeFeet):x).ToArray();
                Require(ObservationRules.CanSee(s,soldier,enemy)&&!ObservationRules.CanSee(s,soldier,paladin)&&!Shot(s),
                    "Unseen ally supplied a bonus.");
                var bow=ready.RepeatingCrossbows.Single(w=>w.HeldBy==soldier);
                foreach(var unavailable in new[]{bow.WithMagazine(Array.Empty<string>()),bow.DropAt(11,7)}) {
                    s=ready.Copy();
                    s.RepeatingCrossbows=s.RepeatingCrossbows.Select(w=>w.Id==bow.Id?unavailable:w).ToArray();
                    Require(!Shot(s)&&!Pincer(s,paladin,enemy,false),"An unready crossbow qualified as attacker or support.");
                }
                s=ready.Copy();At(s,paladin,5,5);At(s,thief,7,7);At(s,soldier,9,7);
                var sneak=typeof(SourceMeleeClassRules).GetMethod("QualifiesSneakAttack",hidden);
                bool Sneak()=> (bool)sneak.Invoke(null,new object[]{s,thief,enemy,false,false,false});
                Require(Pincer(s,thief,enemy,false)&&!Sneak(),"Ranged crossbow support incorrectly supplied a melee ally for Sneak Attack.");
                At(s,paladin,9,6);
                var combo=(CampfirePosition)Predicate("ForAttack").Invoke(null,new object[]{s,null,thief,enemy,false});
                Require(Sneak()&&combo.Pincer&&!combo.Prepared&&combo.Bonus==2,"Multiple supports must give one bonus. Only melee enables Sneak Attack.");
                var both=(CampfirePosition)Activator.CreateInstance(typeof(CampfirePosition),BindingFlags.NonPublic|BindingFlags.Instance,
                    null,new object[]{true,true},null);
                Require(both.Bonus==2&&default(CampfirePosition).Bonus==0,"Positional contributions stacked or appeared without eligibility.");
            });
        }
    }
}
#endif
