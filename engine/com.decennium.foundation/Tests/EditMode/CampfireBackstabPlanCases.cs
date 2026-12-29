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
        private static void AddCampfireBackstabPlanCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_independent_backstab",()=>{
                const string thief=CampfireSourceRosterContent.Thief,soldier=CampfireSourceRosterContent.Soldier;
                string target=CampfireSourceScenario.Enemies[2];
                TestOnlySharedWorldPolicy policy=null;
                Simulation sim=null;
                void Start(uint seed,string actor,bool legacy=false,bool ward=false)
                {
                    policy=ward?CampfireSourceScenario.CreateWardPolicy(seed)
                        :legacy?CampfireSourceScenario.CreateEquippedTouchPolicy(seed):CampfireSourceScenario.CreateCoordinatedPolicy(seed);
                    sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    Play(Find(actor,CommandKind.BeginCampfireApproach));
                }
                Command Find(string actor,CommandKind kind,Func<Command,bool> matches=null)
                {
                    var grant=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority()
                        :CampfireSourceScenario.Enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
                    var c=policy.DiscoverCommands(sim.Capture(),grant,actor)
                        .FirstOrDefault(x=>x.Kind==kind&&(matches==null||matches(x))&&sim.QueryCommand(grant,x).Admissible);
                    Require(c!=null,"Missing "+kind+" for "+actor+" at r"+sim.Capture().Revision);
                    return c;
                }
                void Play(Command c)
                {
                    var result=sim.Execute(EntryGrant(c),c);
                    Require(result.Outcome==Outcome.Committed,c.Kind+" at r"+c.ExpectedRevision+" failed "+result.Code);
                }
                void Walk(string actor,string steps)
                {
                    foreach(var d in steps){
                        int dx=d=='W'?-1:d=='E'?1:0,dy=d=='N'?1:d=='S'?-1:0;
                        Play(Find(actor,CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==dx&&c.Y==dy));
                        while(sim.Capture().WorldTraversals.Length!=0)Play(Find(actor,CommandKind.AdvanceClock));
                    }
                }
                void Restore(byte[] checkpoint)=>sim=new Simulation(policy,new SnapshotCodec().Decode(checkpoint),
                    ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                void Guard(string actor)=>Play(Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded));
                void PassToThief(string actor){Play(Find(actor,CommandKind.EndRegularTurn));Guard(thief);}
                void Stage(uint seed,bool flank=false,bool legacy=false,bool ward=false)
                {
                    Start(seed,thief,legacy,ward);
                    Play(Find(thief,CommandKind.AdvanceClock));Play(Find(thief,CommandKind.Hide));
                    Play(Find(thief,CommandKind.AdvanceClock));
                    Walk(thief,"NWWWNNNNNNEEEES");
                    if(flank)Walk(soldier,"EEEEEENNN");
                }

                Command Prepare()
                {
                    var c=Find(thief,CommandKind.PrepareBackstab,x=>x.Target==target
                        &&x.CampfireOpening.Intent.Combat.WeaponAbility==CharacterAbility.Dexterity
                        &&x.CampfireOpening.Intent.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome
                        &&x.CampfireOpening.Intent.Combat.PressInstruction==PressHitInstruction.KeepExisting);
                    Play(c);
                    var bytes=Bytes(sim);
                    Require(sim.Execute(EntryGrant(c),c).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(sim)),"Duplicate plan mutated state.");
                    return c;
                }
                void Engage(string foe)
                {
                    Play(Find(soldier,CommandKind.DeclareCampfireOpening,c=>c.Target==foe
                        &&c.CampfireOpening.Intent.Kind==CommandKind.AttackRepeatingCrossbow));
                }
                void Strike(uint seed,bool earned)
                {
                    var source=Bytes(sim);
                    var session=new CampfireSourceSession(seed:seed,saved:source,fullReplay:true);
                    var before=session.Capture();
                    var choice=session.Options(thief).First(c=>CampfireCoordination.IsPlannedStrike(before,c));
                    Require(session.PreviewAttack(choice)?.Exact==false&&source.SequenceEqual(session.Save()),"Private opening forecast leaked.");
                    Require(session.SubmitPlayer(choice).Outcome==Outcome.Committed,"Independent opening rejected.");
                    var after=session.Capture();
                    var attack=after.MeleeAttacks.Single(x=>x.AttackerId==thief);
                    Require((attack.Attack.Second!=0)==earned,"Hide did not govern earned advantage.");
                    // Pair the same admitted attack with a discarded plan. This
                    // retains legitimate +2 geometry on either branch.
                    var control=new CampfireSourceSession(seed:seed,saved:source,fullReplay:true);
                    var discard=control.Options(thief).Single(c=>c.Kind==CommandKind.CancelPreparedBackstab);
                    Require(control.SubmitPlayer(discard).Outcome==Outcome.Committed,"Unable to discard.");
                    var plain=control.Options(thief).First(c=>c.Kind==choice.Kind&&c.Target==choice.Target
                        &&c.Combat.WeaponId==choice.Combat.WeaponId&&c.Combat.WeaponAbility==choice.Combat.WeaponAbility
                        &&c.Combat.PressInstruction==choice.Combat.PressInstruction&&c.Combat.Knockout==choice.Combat.Knockout);
                    Require(control.SubmitPlayer(plain).Outcome==Outcome.Committed&&control.Capture().MeleeAttacks
                        .Single(x=>x.AttackerId==thief).Attack.Modifier==attack.Attack.Modifier,
                        "Independent strike changed the positional bonus.");
                    Require(CampfireCoordination.BackstabPlan(after)==null,"Reused independent plan.");
                    Require(SourceMeleeClassRules.ResolvedBackstab(before,after)==(earned&&attack.Attack.Hit),"Incorrect earned attack record.");
                    Restore(session.Save());
                    Require(Bytes(sim).SequenceEqual(session.Save()),"Restored strike mismatch.");
                }

                Stage(14,true);Prepare();
                var plan=Bytes(sim);Restore(plan);
                Play(Find(thief,CommandKind.CancelPreparedBackstab));Require(CampfireCoordination.BackstabPlan(sim.Capture())==null,"Discard ignored.");
                Restore(plan);Walk(thief,"S");Require(CampfireCoordination.BackstabPlan(sim.Capture())==null,"Retained plan after leaving.");
                Restore(plan);Engage(CampfireSourceScenario.Enemies[0]);Guard(soldier);
                Require(CampfirePartyGuide.SoldierBackstabMark(sim.Capture())==null,
                    "Earlier profiles inherited the d1 reservation.");
                Play(Find(soldier,CommandKind.AttackRepeatingCrossbow));PassToThief(soldier);
                Require(sim.Capture().Encounter.TurnOrdinal>0,"Thief must follow the opening actor.");
                EntrySave(sim,Path.Combine(directory,"independent-before.ddsave"));
                var ready=Bytes(sim);Play(Find(thief,CommandKind.CancelPreparedBackstab));
                Require(CampfireCoordination.BackstabPlan(sim.Capture())==null,"Combat discard ignored.");
                Restore(ready);Strike(14,true);
                EntrySave(sim,Path.Combine(directory,"independent-after.ddsave"));
                Restore(plan);Engage(target);Guard(soldier);
                Play(Find(soldier,CommandKind.AttackRepeatingCrossbow));PassToThief(soldier);
                Require(CampfireCoordination.BackstabPlan(sim.Capture())==null,"Intervening attack left plan active.");
                Stage(9,true);Prepare();Engage(CampfireSourceScenario.Enemies[0]);Guard(thief);Strike(9,false);

                // The d1 guide protects a visible plan, independent of the private Hide roll.
                Stage(14,true,ward:true);Prepare();Engage(CampfireSourceScenario.Enemies[0]);Guard(soldier);
                Play(Find(soldier,CommandKind.DiscardCampfireOpening));
                var state=sim.Capture();
                var marked=Find(soldier,CommandKind.AttackRepeatingCrossbow,c=>c.Target==target);
                var other=Find(soldier,CommandKind.AttackRepeatingCrossbow,c=>c.Target==CampfireSourceScenario.Enemies[0]);
                var volley=Find(soldier,CommandKind.SuppressionFire,c=>c.SuppressionFire.TargetIds.Contains(target));
                var clearVolley=Find(soldier,CommandKind.SuppressionFire,c=>c.SuppressionFire.TargetIds.Length==1
                    &&c.SuppressionFire.TargetIds[0]==CampfireSourceScenario.Enemies[0]);
                Require(CampfirePartyGuide.CombatAction(state,soldier,new[]{volley,clearVolley})==clearVolley
                    &&CampfirePartyGuide.CombatAction(state,soldier,new[]{clearVolley,volley})==clearVolley
                    &&CampfirePartyGuide.CombatAction(state,soldier,new[]{marked,clearVolley})==clearVolley,
                    "A legal mark-free volley was ignored when no other direct shot was available.");
                Require(CampfirePartyGuide.SoldierBackstabMark(state)==target
                    &&CampfirePartyGuide.CombatAction(state,soldier,new[]{marked,volley,other})==other
                    &&CampfirePartyGuide.CombatAction(state,soldier,new[]{marked})==marked,
                    "Fire support spoiled a plan with an alternative or withheld the only shot.");
                Play(other);PassToThief(soldier);
                var turn=sim.Capture();
                var menu=EntryOptions(policy,sim,thief);
                Require(CampfireCoordination.IsPlannedStrike(turn,CampfirePartyGuide.CombatAction(turn,thief,menu)),
                    "The Thief did not retain the planned strike after a coordinated shot.");
                Play(Find(thief,CommandKind.EndRegularTurn));
                Require(CampfirePartyGuide.SoldierBackstabMark(sim.Capture())==null,
                    "A passed first turn still reserved a target.");

                // A second, independent mark may exist when the Paladin leads.
                const string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                string lead=CampfireSourceScenario.Enemies[0],spare=CampfireSourceScenario.Enemies[1];
                void DualPlan(uint seed,bool ward=true,bool clericFirst=false){
                    Stage(seed,true,ward:ward);
                    Walk(paladin,"WWNNNNEEEEEENN");
                    if(clericFirst)Walk(cleric,"WWWNNNNEEEEEEE");
                    Prepare();
                    Play(Find(paladin,CommandKind.DeclareCampfireOpening,c=>c.Target==lead
                        &&c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon));
                    Guard(clericFirst?cleric:soldier);
                }
                DualPlan(22,false);
                Require(CampfirePartyGuide.SoldierOpeningMark(sim.Capture())==null,"Legacy guide acquired an opening reservation.");
                DualPlan(14);
                Require(CampfirePartyGuide.SoldierOpeningMark(sim.Capture())==null,
                    "Reserved a defender scheduled to act before the opener.");
                DualPlan(22);
                var dual=sim.Capture();
                var saved=Bytes(sim);
                var leadShot=Find(soldier,CommandKind.AttackRepeatingCrossbow,c=>c.Target==lead);
                var backShot=Find(soldier,CommandKind.AttackRepeatingCrossbow,c=>c.Target==target);
                var spareShot=Find(soldier,CommandKind.AttackRepeatingCrossbow,c=>c.Target==spare);
                Command VolleyAt(string id)=>Find(soldier,CommandKind.SuppressionFire,c=>c.SuppressionFire.TargetIds.SequenceEqual(new[]{id}));
                var leadVolley=VolleyAt(lead);var backVolley=VolleyAt(target);var spareVolley=VolleyAt(spare);
                Command Pick(params Command[] actions)=>CampfirePartyGuide.CombatAction(dual,soldier,actions);
                Require(CampfirePartyGuide.SoldierBackstabMark(dual)==target&&CampfirePartyGuide.SoldierOpeningMark(dual)==lead
                    &&Pick(backShot,leadShot,spareShot)==spareShot&&Pick(leadShot,backShot)==leadShot&&Pick(leadShot)==leadShot
                    &&Pick(leadVolley,backVolley,spareVolley)==spareVolley&&Pick(backVolley,leadVolley)==leadVolley
                    &&Pick(leadShot,backVolley,spareVolley)==spareVolley,"Opening protection, priority or only-shot fallback failed.");
                // Detached menu probes only. A surprised, undisturbed defender
                // cannot ordinarily trigger an offer until its window expires.
                foreach(string id in new[]{lead,target,spare}){
                    var probe=sim.Capture();
                    var offer=new OverwatchOfferRecord("test.watch","test.move",soldier,id,"test.zone",probe.Revision,1);
                    probe.OverwatchOffers=new[]{offer};
                    Command Reply(bool fire)=>new Command(fire?"test.fire":"test.wait",soldier,probe.Revision,
                        CommandKind.RespondOverwatch,offer.Id,combat:new CombatRequest(probe.Encounter.CurrentTurnId,choice:fire));
                    var shoot=Reply(true);var wait=Reply(false);
                    Require(CampfirePartyGuide.CombatAction(probe,soldier,new[]{shoot,wait})==(id==spare?shoot:wait),
                        "Reaction did not honor the two visible marks.");
                }
                Require(Bytes(sim).SequenceEqual(saved),"Selecting a shot affected the game.");
                Play(leadVolley);
                Require(CampfirePartyGuide.SoldierOpeningMark(sim.Capture())==null
                    &&CampfirePartyGuide.SoldierBackstabMark(sim.Capture())==target,"Manual volley did not release just its own target.");
                DualPlan(158,clericFirst:true);
                var caster=sim.Capture();
                var onLead=Find(cleric,CommandKind.UseDivineSmite,c=>c.Target==lead);
                var onSpare=Find(cleric,CommandKind.UseDivineSmite,c=>c.Target==spare);
                Require(CampfirePartyGuide.CombatAction(caster,cleric,new[]{onLead,onSpare})==onSpare
                    &&CampfirePartyGuide.CombatAction(caster,cleric,new[]{onLead})==onLead,
                    "Cleric spoiled the opening despite a legal alternative or lost the only Smite.");
            });
        }
    }
}
#endif
