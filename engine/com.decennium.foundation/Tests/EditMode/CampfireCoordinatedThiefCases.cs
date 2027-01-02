#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireCoordinatedThiefCases(Dictionary<string,Action> cases)
        {
            const string thief=CampfireSourceRosterContent.Thief,paladin=CampfireSourceRosterContent.Paladin;
            string mark=CampfireSourceScenario.Enemies[0];
            TestOnlySharedWorldPolicy policy=null;
            Simulation sim=null;
            uint seed=0;
            Command Find(string actor,CommandKind kind,Func<Command,bool> filter=null)
            {
                var grant=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority()
                    :CampfireSourceScenario.Enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
                return policy.DiscoverCommands(sim.Capture(),grant,actor).FirstOrDefault(c=>c.Kind==kind
                    &&(filter==null||filter(c))&&sim.QueryCommand(grant,c).Admissible);
            }
            void Play(Command c)
            {
                Require(c!=null,"Missing Thief fixture input at "+sim.Capture().Revision+" seed "+seed);
                var result=sim.Execute(EntryGrant(c),c);
                Require(result.Outcome==Outcome.Committed,c.Kind+" failed at "+c.ExpectedRevision+" / "+result.Code);
            }
            void Use(CommandKind kind)
            {
                var c=Find(thief,kind);
                Require(c!=null,"Missing "+kind+" at "+sim.Capture().Revision+" seed "+seed);
                Play(c);ApproachDuplicate(sim,c);
            }
            void Guard(string actor)
            {
                var c=Find(actor,CommandKind.SelectCombatStance,x=>x.Combat.Stance==(int)CombatStance.Guarded);
                if(c!=null)Play(c);
            }
            void Checkpoint()
            {
                var save=Bytes(sim);
                var restored=new CampfireSourceSession(seed:seed,saved:save,fullReplay:true);
                Require(save.SequenceEqual(restored.Save()),"Strict Thief replay diverged at "+sim.Capture().Revision);
            }
            void Walk(int x,int y)
            {
                for(int i=0;i<30;i++){
                    var s=sim.Capture();var body=s.Actors.Single(a=>a.Id==thief);
                    if(s.WorldTraversals.Length>0){Play(Find(thief,CommandKind.AdvanceClock));continue;}
                    if(body.X==x&&body.Y==y)return;
                    Play(Find(thief,CommandKind.BeginWorldStep,c=>c.X==Math.Sign(x-body.X)&&c.Y==Math.Sign(y-body.Y)));
                }
                throw new Exception("Unfinished Thief staging");
            }
            void Stage(uint fixture,bool west=false,bool legacy=false,bool infiltration=false)
            {
                // The established Feint seeds give both high and low native task
                // rolls. No state, actor pose, dice or initiative is substituted.
                seed=fixture;
                policy=infiltration?CampfireSourceScenario.CreateInfiltrationPolicy(seed)
                    :legacy?CampfireSourceScenario.CreateTacticalPolicy(seed):CampfireSourceScenario.CreateCoordinatedPolicy(seed);
                sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Play(Find(thief,CommandKind.BeginCampfireApproach));
                if(west){Walk(4,3);Walk(1,3);Walk(1,8);Walk(3,8);}
                else{Walk(9,2);Walk(9,7);}
                if(infiltration)ShadeWalk(policy,sim,paladin,"SEEEEEENNNNN");
                Play(Find(thief,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon
                    &&c.CampfireOpening.Intent.Target==""));
                Play(Find(thief,CommandKind.DiscardCampfireOpening));
                Guard(thief);
                Require(sim.Capture().Encounter.CurrentActor==thief,"Expected the real Thief start.");
            }
            void NextThief(string moveObserver=null,Action<string> onTurn=null,bool? mercyForThief=null)
            {
                Play(Find(thief,CommandKind.EndRegularTurn));
                for(int n=0;n<10;n++){
                    var s=sim.Capture();string actor=s.Encounter.CurrentActor;
                    if(s.MercyPending!=null){
                        if(mercyForThief.HasValue){
                            var offer=Find(paladin,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Contains(thief));
                            Require((offer!=null)==mercyForThief.Value,"Mercy requires sight of the nearby Thief.");
                            mercyForThief=null;
                        }
                        Play(Find(paladin,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0));
                    }
                    Guard(actor);
                    if(actor==thief){Require(!mercyForThief.HasValue,"Missing Mercy choice.");return;}
                    onTurn?.Invoke(actor);
                    if(actor==moveObserver)Play(Find(actor,CommandKind.TacticalStep,c=>c.X==10&&c.Y==6));
                    Play(Find(actor,CommandKind.EndRegularTurn));
                }
                throw new Exception("Missing Thief start");
            }
            Command Request(CommandKind kind,int x=0,int y=0)
            {
                var s=sim.Capture();
                return new Command("test.thief."+s.Revision,thief,s.Revision,kind,s.Encounter.CurrentTurnId,x,y);
            }
            void Strike(bool advantage)
            {
                bool Slash(Command c)=>c.Kind==CommandKind.AttackMeleeWeapon&&c.Target==mark
                    &&c.Combat.WeaponAbility==CharacterAbility.Dexterity&&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome
                    &&c.Combat.PressInstruction==PressHitInstruction.KeepExisting;
                var live=new CampfireSourceSession(seed:seed,saved:Bytes(sim),fullReplay:true);
                var preview=live.PreviewAttack(live.Options(thief).First(Slash));
                Require(preview!=null&&!preview.Exact&&preview.HitBasisPoints<0&&!preview.Advantage,
                    "Private observer result escaped through forecast.");
                var before=sim.Capture();var die=RuleDice.RollD20(before.RandomState,advantageSources:advantage?1:0);
                Play(Find(thief,CommandKind.AttackMeleeWeapon,Slash));
                var after=sim.Capture();var row=after.MeleeAttacks.Last();
                Require(row.Attack.First==die.First&&row.Attack.Second==(die.Second??0)&&row.Attack.Selected==die.Natural,
                    "Known Invisible or independent Hidden changed the wrong attack.");
                Require(!SourceThiefRules.Vanished(after)&&ObservationRules.CanSee(after,mark,thief)
                    &&!ObservationRules.HiddenTo(after,mark,thief),"Attack failed to reveal the Thief.");
                var sneak=row.Damage.Provenance.Groups.SingleOrDefault(g=>g.SourceId=="thief.engine.sneak-attack");
                Require((sneak!=null)==(row.Attack.Hit&&advantage)&&(sneak==null||sneak.BaseDiceCount==2&&sneak.DieSides==6),
                    "Incorrect Sneak Attack after combat Hide.");
                Checkpoint();
            }

            cases.Add("campfire_coordinated_cunning",()=>{
                Stage(1,legacy:true);
                ApproachReject(sim,Request(CommandKind.UseCunningMovement,7,7));
                ApproachReject(sim,Request(CommandKind.UseVanish));
                Stage(1);
                ApproachReject(sim,Request(CommandKind.UseCunningMovement,8,7)); // occupied
                ApproachReject(sim,Request(CommandKind.UseCunningMovement,5,7)); // too far
                ApproachReject(sim,Request(CommandKind.UseCunningMovement,9,7)); // no movement
                var cmd=Find(thief,CommandKind.UseCunningMovement,c=>c.X==7&&c.Y==7);
                var prior=sim.Capture();
                ApproachReject(sim,cmd,CampfireSourceScenario.EnemyAuthority());
                Play(cmd);ApproachDuplicate(sim,cmd);
                var after=sim.Capture();
                var moves=after.TacticalMoves.Where(x=>x.Revision==after.Revision).ToArray();
                Require(moves.Length==2&&moves[0].ToX==8&&moves[0].ToY==7&&moves.Last().ToX==7&&moves.Last().ToY==7
                    &&moves.All(x=>x.Kind==TacticalMoveKind.CunningMovement&&x.Reactors.Count==0&&x.Status==TacticalMoveStatus.Completed)
                    &&moves.Sum(x=>x.CostPaid)==10&&SourceThiefRules.CunningBudget(prior)>=10,
                    "Failed to cross a hostile square without stopping or provoking.");
                Require(!after.BonusActions.Single(x=>x.ActorId==thief).Available
                    &&after.WorldIntervals.Single(x=>x.ActorId==thief).MovementSpent==prior.WorldIntervals.Single(x=>x.ActorId==thief).MovementSpent
                    &&!after.WorldIntervals.Single(x=>x.ActorId==thief).ActionSpent&&SourceThiefRules.CunningRecharge(after)==2,
                    "Cunning Movement changed ordinary movement or payment.");
                Checkpoint();NextThief();
                Require(SourceThiefRules.CunningRecharge(sim.Capture())==1&&Find(thief,CommandKind.UseCunningMovement)==null,
                    "Cunning Movement recharged early.");
                NextThief();
                Require(SourceThiefRules.CunningRecharge(sim.Capture())==0&&Find(thief,CommandKind.UseCunningMovement)!=null,
                    "Second subsequent Thief start failed to recharge.");
                Checkpoint();
                Stage(1,west:true);
                ApproachReject(sim,Request(CommandKind.UseCunningMovement,4,8)); // opaque wall
                ApproachReject(sim,Request(CommandKind.UseCunningMovement,5,7)); // cannot cross it
            });

            cases.Add("campfire_coordinated_vanish",()=>{
                Stage(1);
                ApproachReject(sim,Request(CommandKind.Hide));
                var before=sim.Capture();
                var vanish=Find(thief,CommandKind.UseVanish);
                Require(vanish!=null,"Missing Vanish.");
                var query=sim.QueryCommand(CampfireSourceScenario.PlayerAuthority(),vanish);
                Require(query.Admissible&&query.Costs.Count==2
                    &&query.Costs.Any(x=>x.Kind=="bonus-action"&&x.ResourceId==""&&x.Amount==1)
                    &&query.Costs.Any(x=>x.Kind=="short-rest-use"&&x.ResourceId==CampfireThiefValidation.Vanish&&x.Amount==1),
                    "Vanish must quote one Bonus Action and one short-rest use of its own resource.");
                Play(vanish);ApproachDuplicate(sim,vanish);var invisible=sim.Capture();
                Require(ObservationRules.CanSee(before,mark,thief)&&!ObservationRules.CanSee(invisible,mark,thief)
                    &&ObservationRules.LocationKnown(invisible,mark,thief)&&ObservationRules.InvisibleRevealed(invisible,mark,thief)
                    &&!ObservationRules.HiddenTo(invisible,mark,thief)&&before.RandomState==invisible.RandomState
                    &&SourceThiefRules.Vanished(invisible)&&!SourceThiefRules.VanishAvailable(invisible)
                    &&!invisible.BonusActions.Single(x=>x.ActorId==thief).Available
                    &&!invisible.WorldIntervals.Single(x=>x.ActorId==thief).ActionSpent,
                    "Vanish granted Hide, removed known location, drew a roll or changed payment.");
                Checkpoint();var ready=Bytes(sim);
                Strike(false);
                sim=new Simulation(policy,new SnapshotCodec().Decode(ready),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Play(Find(thief,CommandKind.TacticalStep,c=>c.X==9&&c.Y==6));
                Require(ObservationRules.InvisibleRevealed(sim.Capture(),mark,thief)
                    &&!ObservationRules.LocationKnown(sim.Capture(),mark,thief),"Movement erased the revealed-episode latch.");
                NextThief();
                Require(SourceThiefRules.Vanished(sim.Capture()),"Vanish ended before next own turn.");
                ApproachReject(sim,Request(CommandKind.UseVanish));
                Play(Find(thief,CommandKind.EndRegularTurn));
                Require(!SourceThiefRules.Vanished(sim.Capture())&&!SourceThiefRules.VanishAvailable(sim.Capture()),
                    "Vanish duration or use count leaked past next own End.");
                Checkpoint();
            });

            cases.Add("campfire_vanish_witness",()=>{
                // Same adjacent warden and same current-build history. A step out
                // of sight changes location knowledge, not the episode latch.
                Stage(1,infiltration:true);
                NextThief(mercyForThief:true);
                Use(CommandKind.UseVanish);
                Checkpoint();
                var saved=Bytes(sim);
                foreach(bool move in new[]{false,true}){
                    sim=new Simulation(policy,new SnapshotCodec().Decode(saved),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    if(move)Play(Find(thief,CommandKind.TacticalStep,c=>c.X==9&&c.Y==6));
                    bool checkedWarden=false;
                    NextThief(mercyForThief:false,onTurn:actor=>{
                        var now=sim.Capture();
                        if(actor!=mark)return;
                        checkedWarden=true;
                        Require(SourceThiefRules.Vanished(now)&&!ObservationRules.CanSee(now,mark,thief)
                            &&ObservationRules.InvisibleRevealed(now,mark,thief)&&ObservationRules.LocationKnown(now,mark,thief)!=move,
                            "Vanish changed actual sight, episode or current location incorrectly.");
                        var menu=policy.DiscoverCommands(now,CampfireSourceScenario.EnemyAuthority(),actor)
                            .Where(c=>sim.QueryCommand(CampfireSourceScenario.EnemyAuthority(),c).Admissible).ToArray();
                        var choice=CampfireWardenTactics.Choose(now,actor,menu,out _);
                        bool Blow(Command c)=>c?.Kind==CommandKind.AttackCreatureFeature&&c.Target==thief;
                        Require(menu.Any(Blow)!=move&&Blow(choice)!=move,
                            "Warden ignored a known square or tracked the invisible Thief after an unseen step.");
                        if(move)return;
                        var die=RuleDice.RollD20(now.RandomState);
                        Play(choice);
                        var after=sim.Capture();var roll=after.MeleeAttacks.Last().Attack;
                        Require(roll.First==die.First&&roll.Selected==die.Natural&&roll.Second==0&&SourceThiefRules.Vanished(after),
                            "Known square changed the dwarf's roll or an incoming blow broke Vanish.");
                    });
                    Require(checkedWarden,"Missing witness turn.");
                    Checkpoint();
                    Strike(false);
                }
            });

            cases.Add("campfire_hide_changed_sight",()=>{
                string second=CampfireSourceScenario.Enemies[1];
                foreach(uint fixture in new uint[]{1,224}){
                    Stage(fixture,west:true);
                    Play(Find(thief,CommandKind.TacticalStep,c=>c.X==3&&c.Y==9));
                    var before=sim.Capture();
                    var screened=CampfireSourceScenario.Enemies.Where(id=>!ObservationRules.CanSee(before,id,thief))
                        .OrderBy(id=>id,StringComparer.Ordinal).ToArray();
                    Require(screened.Length==2&&ObservationRules.CanSee(before,second,thief),"Expected mixed sight over slate.");
                    Use(CommandKind.Hide);
                    var first=sim.Capture();
                    var rows=first.ObservationHideResults.Where(x=>x.AttemptId==first.ObservationActions.Last().Id).ToArray();
                    Require(rows.Select(x=>x.ObserverId).SequenceEqual(screened)&&rows.All(x=>x.HiddenEstablished==(fixture==1))
                        &&ObservationRules.CanSee(first,second,thief)&&SourceThiefRules.AttemptedHide(first)
                        &&first.WorldIntervals.Single(x=>x.ActorId==thief).ActionSpent,"Mixed sight must roll only against screened observers.");
                    Checkpoint();NextThief();
                    ApproachReject(sim,Request(CommandKind.Hide));
                    NextThief(second);
                    var change=sim.Capture();
                    Require(!ObservationRules.CanSee(change,second,thief)&&change.Actors.Any(x=>x.Id==thief&&x.X==3&&x.Y==9),
                        "A single dwarf should have lost sight of the stationary Thief.");
                    Use(CommandKind.Hide);
                    var next=sim.Capture();
                    Require(next.ObservationHideResults.Single(x=>x.AttemptId==next.ObservationActions.Last().Id).ObserverId==second
                        &&next.ObservationActions.Length==first.ObservationActions.Length+1,"Only newly screened observer should face another roll.");
                    Checkpoint();NextThief();ApproachReject(sim,Request(CommandKind.Hide));
                }
            });

            cases.Add("campfire_coordinated_hide",()=>{
                foreach(uint fixture in new uint[]{1,224}){
                    Stage(fixture);Use(CommandKind.UseVanish);
                    var prior=sim.Capture();Use(CommandKind.Hide);
                    var s=sim.Capture();var action=s.ObservationActions.Last();
                    bool success=fixture==1;
                    Require(action.Kind==ObservationActionKind.Hide&&action.RandomBefore==prior.RandomState
                        &&action.RandomAfter==s.RandomState&&s.WorldIntervals.Single(x=>x.ActorId==thief).ActionSpent
                        &&s.ObservationHideResults.Single(x=>x.AttemptId==action.Id&&x.ObserverId==mark).HiddenEstablished==success
                        &&ObservationRules.HiddenTo(s,mark,thief)==success&&SourceThiefRules.AttemptedHide(s),
                        "Combat Hide lost its observer, payment or real roll.");
                    Checkpoint();NextThief();
                    ApproachReject(sim,Request(CommandKind.Hide));
                    Strike(success);
                }
                Stage(1,west:true);
                Use(CommandKind.Hide);
                string westObserver=CampfireSourceScenario.Enemies[2];
                Require(ObservationRules.HiddenTo(sim.Capture(),westObserver,thief),"No ordinary Hide behind slate.");
                NextThief();ApproachReject(sim,Request(CommandKind.Hide));
                foreach(var p in new[]{(3,9),(4,9),(4,10)})
                    Play(Find(thief,CommandKind.TacticalStep,c=>c.X==p.Item1&&c.Y==p.Item2));
                Require(ObservationRules.CanSee(sim.Capture(),westObserver,thief)
                    &&!ObservationRules.HiddenTo(sim.Capture(),westObserver,thief),"Direct sight failed to clear Hidden.");
                Checkpoint();
            });
        }
    }
}
#endif
