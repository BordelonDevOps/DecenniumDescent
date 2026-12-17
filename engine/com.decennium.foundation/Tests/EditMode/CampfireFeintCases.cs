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
        private static void AddCampfireFeintCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_feint_native",()=>{
                const string thief=CampfireSourceRosterContent.Thief,paladin=CampfireSourceRosterContent.Paladin;
                const CharacterAbility dex=CharacterAbility.Dexterity,cha=CharacterAbility.Charisma;
                var player=CampfireSourceScenario.PlayerAuthority();
                var enemies=CampfireSourceScenario.EnemyAuthority();
                var clock=CampfireSourceScenario.ApproachClockAuthority();
                var foes=CampfireSourceScenario.Enemies;
                string mark=foes[0],other=foes[1],far=foes[2],boundary=foes[4];
                uint seed=0;
                TestOnlySharedWorldPolicy policy=null;
                Simulation sim=null;
                Command Find(string actor,CommandKind kind,Func<Command,bool> select=null) {
                    var grant=kind==CommandKind.AdvanceClock?clock:foes.Contains(actor)?enemies:player;
                    return policy.DiscoverCommands(sim.Capture(),grant,actor)
                        .FirstOrDefault(c=>c.Kind==kind&&(select==null||select(c))&&sim.QueryCommand(grant,c).Admissible);
                }
                void Play(Command c) {
                    Require(c!=null,"Missing admitted command for seed "+seed+" at revision "+sim.Capture().Revision);
                    var result=sim.Execute(EntryGrant(c),c);
                    Require(result.Outcome==Outcome.Committed,c.Kind+" failed at revision "+c.ExpectedRevision+" / "+result.Code);
                }
                Command Request(string target,CharacterAbility ability=dex)
                    =>new Command("test.feint."+sim.Capture().Revision,thief,sim.Capture().Revision,CommandKind.UseFeint,target,(int)ability);
                Command Option(string target,CharacterAbility ability)
                    =>Find(thief,CommandKind.UseFeint,c=>c.Target==target&&c.X==(int)ability&&c.Y==0);
                void Walk(int x,int y) {
                    for(int i=0;i<30;i++){
                        var s=sim.Capture();var a=s.Actors.Single(b=>b.Id==thief);
                        if(s.WorldTraversals.Length>0){Play(Find(thief,CommandKind.AdvanceClock));continue;}
                        if(a.X==x&&a.Y==y)return;
                        Require(a.X==x||a.Y==y,"Expected a cardinal staging leg.");
                        Play(Find(thief,CommandKind.BeginWorldStep,c=>c.X==Math.Sign(x-a.X)&&c.Y==Math.Sign(y-a.Y)));
                    }
                    throw new Exception("Thief did not finish staging.");
                }
                void Stance(string actor) {
                    var c=Find(actor,CommandKind.SelectCombatStance,x=>x.Combat.Stance==(int)CombatStance.Guarded);
                    if(c!=null)Play(c);
                }
                void Stage(uint initialSeed,bool legacy=false,bool west=false) {
                    seed=initialSeed;
                    policy=legacy?CampfireSourceScenario.CreateScoutedPolicy(seed):CampfireSourceScenario.CreateFeintPolicy(seed);
                    sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    var fresh=sim.Capture();
                    Require(fresh.TestOnly&&CampfireFeintProfile.IsSelected(fresh)==!legacy&&fresh.SourceFeints.Length==0
                        &&CampfireScoutedProfile.Staging(fresh),"Wrong fresh Feint or scouted profile.");
                    if(!legacy&&seed==1&&!west)Require(Bytes(sim).SequenceEqual(new CampfireSourceSession(feint:true).Save()),
                        "Fresh session did not select the registered Feint policy.");
                    if(!legacy)ApproachReject(sim,Request(mark));
                    Play(Find(thief,CommandKind.BeginCampfireApproach));
                    // No Hide, nearby ally, poison or synthetic turn. Discard the unspecific
                    // opener so no ambush rider can supply the advantage under test.
                    if(west){Walk(4,3);Walk(1,3);Walk(1,8);Walk(3,8);}
                    else{Walk(9,2);Walk(9,7);}
                    Require(Find(thief,CommandKind.UseFeint)==null&&sim.Capture().RandomState==seed,
                        "Feint became available before combat or staging consumed a die.");
                    if(!legacy)ApproachReject(sim,Request(mark));
                    Play(Find(thief,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon
                        &&c.CampfireOpening.Intent.Target==""));
                    var start=sim.Capture();
                    Require(start.Encounter?.CurrentActor==thief&&start.Encounter.TurnOrdinal==0
                        &&start.SourceApproach.Draws.Count==10&&(west||ObservationRules.CanSee(start,thief,mark)
                        &&ObservationRules.CanSee(start,mark,thief)),"Unexpected Thief entry, seed "+seed);
                    if(!legacy&&!west){
                        Require(start.SourceApproach.Opening.Status==SourceOpeningIntentStatus.Pending
                            &&Option(mark,dex)==null,"Feint offered before the opening and stance choices.");
                        ApproachReject(sim,Request(mark));
                    }
                    Play(Find(thief,CommandKind.DiscardCampfireOpening));
                    if(!legacy&&!west)RejectUnchanged(sim,player,Request(mark),"StanceRequired");
                    Stance(thief);
                }
                void Resume(byte[] saved) {
                    policy=CampfireSourceScenario.CreateFeintPolicy(seed);
                    sim=new Simulation(policy,new SnapshotCodec().Decode(saved),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    Require(saved.SequenceEqual(Bytes(sim)),"Feint checkpoint changed during restore.");
                }
                void Checkpoint(string name) {
                    EntrySave(sim,Path.Combine(directory,"feint-"+name+".ddsave"));
                    var strict=new CampfireSourceSession(seed:seed,saved:Bytes(sim),fullReplay:true);
                    Require(CampfireFeintProfile.IsSelected(strict.Capture())&&Bytes(sim).SequenceEqual(strict.Save()),
                        "Strict Feint restore changed "+name);
                }
                void Feint(CharacterAbility ability,int expected,bool success,string target) {
                    var before=sim.Capture();var bytes=Bytes(sim);
                    var option=Option(target,ability);
                    Require(option!=null,"No "+ability+" Feint on "+target+" at "+before.Revision);
                    var query=sim.QueryCommand(player,option);
                    Require(query.Admissible&&query.Costs.Count==1&&query.Costs.Single().Kind=="bonus-action"
                        &&query.Costs.Single().Amount==1&&bytes.SequenceEqual(Bytes(sim)),
                        "Feint preview omitted the Bonus Action or altered state.");
                    int modifier=ability==dex?6:2;
                    var die=RuleDice.RollD20(before.RandomState);
                    Play(option);
                    var after=sim.Capture();var use=after.SourceFeints.Last();
                    Require(use.Revision==before.Revision+1&&use.Revision==after.Revision&&use.TurnOrdinal==before.Encounter.TurnOrdinal
                        &&use.TargetId==target&&use.Ability==ability&&use.Modifier==modifier&&use.Dc==11
                        &&use.First==expected&&use.First==die.First&&use.Second==0&&use.Natural==die.Natural
                        &&use.RandomBefore==before.RandomState&&use.RandomAfter==die.NextRandomState&&after.RandomState==use.RandomAfter
                        &&use.Success==success&&use.Success==RuleResolution.TaskCheck(expected,modifier,11).Success,
                        "Feint die, modifier, passive Insight or outcome mismatch at seed "+seed);
                    Require(after.SourceFeints.Length==before.SourceFeints.Length+1&&SourceFeintRules.Recharge(after)==2
                        &&before.BonusActions.Single(x=>x.ActorId==thief).Available&&!after.BonusActions.Single(x=>x.ActorId==thief).Available
                        &&!after.WorldIntervals.Single(x=>x.ActorId==thief).ActionSpent&&before.RuleClock==after.RuleClock
                        &&before.ResonancePools.Single(x=>x.ActorId==thief).Current==after.ResonancePools.Single(x=>x.ActorId==thief).Current
                        &&after.MeleeAttacks.Length==before.MeleeAttacks.Length&&after.Lives.Select(x=>x.Hp).SequenceEqual(before.Lives.Select(x=>x.Hp))
                        &&SourceFeintRules.Advantage(after,thief,target)==success&&!SourceFeintRules.Advantage(after,thief,other)
                        &&!SourceFeintRules.Advantage(after,paladin,target)&&Find(thief,CommandKind.UseFeint)==null,
                        "Feint lost its real cost, changed combat balances or leaked advantage.");
                    ApproachDuplicate(sim,option);
                    RejectUnchanged(sim,player,new Command(option.Id,thief,option.ExpectedRevision,option.Kind,target,
                        ability==dex?(int)cha:(int)dex),"CommandIdConflict");
                    ApproachReject(sim,option,enemies);
                    ApproachReject(sim,Request(target,ability));
                }
                void Strike(string target,bool advantage,bool expectSneak,bool expectHit,bool preserve=false) {
                    var before=sim.Capture();
                    var attack=Find(thief,CommandKind.AttackMeleeWeapon,c=>c.Target==target&&c.Combat.WeaponAbility==dex
                        &&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome&&c.Combat.PressInstruction==PressHitInstruction.KeepExisting);
                    Require(attack!=null,"Missing ordinary finesse strike at seed "+seed);
                    var expected=RuleDice.RollD20(before.RandomState,advantageSources:advantage?1:0);
                    Play(attack);
                    var after=sim.Capture();var row=after.MeleeAttacks.Last();var roll=row.Attack;
                    var sneak=row.Damage.Provenance?.Groups.SingleOrDefault(g=>g.SourceId=="thief.engine.sneak-attack");
                    Require(row.Revision==after.Revision&&row.TargetId==target&&roll.First==expected.First
                        &&roll.Second==(expected.Second??0)&&roll.Selected==expected.Natural&&roll.RandomAfter==expected.NextRandomState
                        &&roll.Hit==expectHit&&(sneak!=null)==expectSneak&&(!expectSneak||sneak.DieSides==6&&sneak.BaseDiceCount==2)
                        &&after.WorldIntervals.Single(x=>x.ActorId==thief).ActionSpent&&SourceFeintRules.Advantage(after,thief,mark)==preserve
                        &&!SourceMeleeClassRules.ResolvedBackstab(before,after),"Attack benefit, consumption or Sneak Attack mismatch at seed "+seed);
                    ApproachDuplicate(sim,attack);
                }
                void NextThiefTurn(int remaining,bool west=false,bool moveDwarf=false) {
                    // All actors hold unless testing the wall. Every End and Start is real.
                    Play(Find(thief,CommandKind.EndRegularTurn));
                    Require(!SourceFeintRules.Advantage(sim.Capture(),thief,mark),"Advantage survived the acting turn.");
                    ApproachReject(sim,Request(mark));
                    for(int i=0;i<10;i++){
                        var s=sim.Capture();string actor=s.Encounter.CurrentActor;
                        if(s.MercyPending!=null)Play(Find(paladin,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0));
                        Stance(actor);
                        if(actor==thief){
                            Require(SourceFeintRules.Recharge(sim.Capture())==remaining
                                &&sim.Capture().BonusActions.Single(x=>x.ActorId==thief).Available
                                &&!SourceFeintRules.Advantage(sim.Capture(),thief,mark)
                                &&(west||(Option(mark,dex)!=null)==(remaining==0)),"Wrong Feint recharge at own Start, expected "+remaining);
                            if(remaining>0)RejectUnchanged(sim,player,Request(mark),"FeintRecharging");
                            return;
                        }
                        Require(SourceFeintRules.Recharge(s)==(west?0:remaining+1),"Another actor advanced Feint recharge.");
                        if(moveDwarf&&actor==far)Play(Find(actor,CommandKind.TacticalStep,c=>c.X==5&&c.Y==8));
                        Play(Find(actor,CommandKind.EndRegularTurn));
                    }
                    throw new Exception("Thief regular Start unavailable.");
                }

                Stage(1);Checkpoint("ready-seed1");
                Feint(dex,19,true,mark);
                Stage(1,west:true);
                NextThiefTurn(0,west:true); // First dwarf turn is surprised.
                NextThiefTurn(0,west:true,moveDwarf:true);
                var wall=sim.Capture();
                Require(wall.Actors.Any(x=>x.Id==thief&&x.X==3&&x.Y==8)&&wall.Actors.Any(x=>x.Id==far&&x.X==5&&x.Y==8)
                    &&CampfireApproachProfile.Opaque(4,8)&&!ObservationGeometry.LineOfEffectClear(wall,thief,far)
                    &&!ObservationRules.CanSee(wall,thief,far)&&!ObservationRules.CanSee(wall,far,thief)
                    &&Option(far,dex)==null&&Option(far,cha)==null,"Feint bypassed an opaque wall at 10 ft.");
                RejectUnchanged(sim,player,Request(far),"FeintTargetUnavailable");
                RejectUnchanged(sim,player,Request(far,cha),"FeintTargetUnavailable");
                Checkpoint("blocked-ten-feet");
                // Walk around the wall. Same turn, same dwarf, same distance.
                foreach(var point in new[]{(3,9),(4,9),(4,10)})
                    Play(Find(thief,CommandKind.TacticalStep,c=>c.X==point.Item1&&c.Y==point.Item2));
                var clear=sim.Capture();
                Require(ObservationGeometry.LineOfEffectClear(clear,thief,far)&&ObservationRules.CanSee(clear,thief,far)
                    &&ObservationRules.CanSee(clear,far,thief)&&Option(far,dex)!=null&&Option(far,cha)!=null,
                    "Both Feint choices should return at 10 ft around the wall.");
                Stage(576,legacy:true);
                var old=Bytes(sim);
                var legacySession=new CampfireSourceSession(seed:seed,saved:old,feint:true);
                Require(!CampfireFeintProfile.IsSelected(legacySession.Capture())&&old.SequenceEqual(legacySession.Save())
                    &&Find(thief,CommandKind.UseFeint)==null,"An s1 save gained Feint.");
                RejectUnchanged(sim,player,Request(mark),"FeintUnsupported");

                Stage(576);Checkpoint("ready-seed576");
                var ready=sim.Capture();
                Require(Option(mark,dex)!=null&&Option(mark,cha)!=null&&Option(boundary,dex)!=null&&Option(far,dex)==null,
                    "Discovery did not distinguish adjacent, 10 ft and 15 ft enemies.");
                RejectUnchanged(sim,player,Request(far),"FeintTargetUnavailable");
                ApproachReject(sim,Request(mark),enemies);
                ApproachReject(sim,Request(paladin));
                ApproachReject(sim,Request(mark,CharacterAbility.Wisdom));
                ApproachReject(sim,new Command("test.feint.y",thief,ready.Revision,CommandKind.UseFeint,mark,(int)dex,1));
                ApproachReject(sim,new Command("test.feint.payload",thief,ready.Revision,CommandKind.UseFeint,mark,(int)dex,
                    combat:new CombatRequest(ready.Encounter.CurrentTurnId)));
                ApproachReject(sim,new Command("test.feint.actor",paladin,ready.Revision,CommandKind.UseFeint,mark,(int)dex));
                RejectUnchanged(sim,player,new Command("test.feint.stale",thief,ready.Revision-1,CommandKind.UseFeint,mark,(int)dex),"StaleRevision");
                var beforeFeint=Bytes(sim);
                Feint(dex,5,true,mark); // 5 + 6 exactly equals passive Insight.
                var paid=Bytes(sim);Checkpoint("dex-equality-paid");
                var altered=sim.Capture();var use=altered.SourceFeints.Single();
                altered.SourceFeints[0]=new SourceFeintUse(use.Revision,use.TurnOrdinal,use.TargetId,use.Ability,
                    use.Modifier+1,use.Dc,use.First,use.Second,use.Natural,use.RandomBefore,use.RandomAfter,use.Success);
                Throws<ArgumentException>(()=>new Simulation(CampfireSourceScenario.CreateFeintPolicy(seed),altered,ExecutionProfile.Laboratory));
                Require(paid.SequenceEqual(Bytes(sim)),"Detached Feint history edit changed the running simulation.");
                Strike(mark,true,true,true); // A first die of 1 loses to 13.
                var hit=Bytes(sim);Checkpoint("dex-hit");
                Resume(paid);Strike(mark,true,true,true);
                Require(hit.SequenceEqual(Bytes(sim)),"Reloading a paid Feint changed the next attack.");
                Resume(paid);Strike(other,false,false,false,preserve:true);
                Resume(paid);NextThiefTurn(1);NextThiefTurn(0);
                var nextRoll=RuleDice.RollD20(sim.Capture().RandomState).Natural;
                Feint(cha,nextRoll,RuleResolution.TaskCheck(nextRoll,2,11).Success,boundary);
                Checkpoint("second-use");
                var independent=CampfireSourceScenario.CreateFeintPolicy(seed);
                var replay=new Simulation(independent,independent.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                foreach(var receipt in sim.Capture().Receipts){
                    var c=CommandHistory.Read(receipt);
                    Require(replay.Execute(EntryGrant(c),c).Outcome==Outcome.Committed,"Replay refused "+c.Id);
                }
                Require(Bytes(sim).SequenceEqual(Bytes(replay)),"Independent Feint replay changed canonical state.");
                Resume(beforeFeint);
                Feint(cha,5,false,mark); // Same die as the DEX success, lower modifier.
                Strike(mark,false,false,false);

                Stage(502);Feint(cha,9,true,mark); // 9 + 2 is also a success.
                Strike(mark,true,false,false); // Two fives still miss and consume the benefit.
                Checkpoint("cha-miss");
                Stage(224);Feint(cha,1,false,mark);
                Strike(mark,false,false,true); // A failed Feint did not supply Sneak Attack.
                NextThiefTurn(1);Checkpoint("failed-recharge");
                Stage(144);Feint(dex,20,true,mark);
                Play(Find(thief,CommandKind.DropProne));
                Require(sim.Capture().Lives.Single(x=>x.ActorId==thief).Prone,"Expected an actual prone attacker.");
                Strike(mark,false,false,true); // Raw disadvantage cancels advantage and blocks Sneak.
                Checkpoint("prone-cancellation");
            });
        }
    }
}
#endif
