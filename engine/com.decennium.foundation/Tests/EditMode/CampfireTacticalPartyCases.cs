#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireTacticalPartyCases(Dictionary<string,Action> cases)
        {
            const string soldier=CampfireSourceRosterContent.Soldier,thief=CampfireSourceRosterContent.Thief,
                paladin=CampfireSourceRosterContent.Paladin;
            const uint seed=816;
            var foes=CampfireSourceScenario.Enemies;
            string half=foes[0],clear=foes[1],strong=foes[2];
            void Play(CampfireSourceSession game,string actor,CommandKind kind,Func<Command,bool> match=null)
            {
                var c=game.Options(actor).FirstOrDefault(x=>x.Kind==kind&&(match==null||match(x)));
                Require(c!=null,"Missing "+kind+" for "+actor+" at r"+game.Capture().Revision);
                var result=game.SubmitPlayer(c);
                Require(result.Outcome==Outcome.Committed,kind+" rejected with "+result.Code);
            }
            void Walk(CampfireSourceSession game,string actor,string route)
            {
                foreach(char d in route){
                    int dx=d=='W'?-1:d=='E'?1:0,dy=d=='N'?1:d=='S'?-1:0;
                    Play(game,actor,CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==dx&&c.Y==dy);
                    while(game.Capture().WorldTraversals.Length!=0)Play(game,actor,CommandKind.AdvanceClock);
                }
            }
            CampfireSourceSession Approach()
            {
                var game=new CampfireSourceSession(seed:seed,tactical:true);
                Play(game,thief,CommandKind.BeginCampfireApproach);
                Play(game,thief,CommandKind.AdvanceClock);
                Play(game,thief,CommandKind.Hide);
                Play(game,thief,CommandKind.AdvanceClock);
                Walk(game,thief,"N");
                return game;
            }
            void Engage(CampfireSourceSession game)
            {
                Play(game,soldier,CommandKind.AdvanceClock);
                Play(game,soldier,CommandKind.DeclareCampfireOpening,c=>c.Target==""
                    &&c.CampfireOpening.Intent.Kind==CommandKind.AttackRepeatingCrossbow);
                Play(game,soldier,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Aggressive);
                Require(CampfirePartyGuide.CombatAction(game.Capture(),soldier,game.Options(soldier))==null,
                    "Auto Party took over an unresolved opening.");
                Play(game,soldier,CommandKind.DiscardCampfireOpening);
            }
            Command Shot(CampfireSourceSession game,string enemy)=>game.Options(soldier)
                .First(c=>c.Kind==CommandKind.AttackRepeatingCrossbow&&c.Target==enemy);
            // Isolate movement from target selection using only the offered shot and steps.
            Command Rank(Snapshot state,Command attack,IEnumerable<Command> offered)
                =>CampfirePartyGuide.CombatAction(state,soldier,offered
                    .Where(c=>ReferenceEquals(c,attack)||c.Kind==CommandKind.TacticalStep).ToArray());

            cases.Add("campfire_tactical_lanes",()=>{
                var legacy=new CampfireSourceSession(seed:seed,equippedTouch:true).Capture();
                Require(CampfireTacticalLanes.Current(legacy,soldier)==null
                    &&CampfireTacticalLanes.AtCell(legacy,soldier,9,4)==null,"Legacy policy projected new lanes.");
                var game=Approach();
                var staged=game.Capture();
                Require(CampfireScoutedProfile.Scouted(staged,strong)
                    &&CampfireSourceScenario.Party.All(id=>!ObservationRules.CanSee(staged,id,strong))
                    &&CampfireTacticalLanes.Current(staged,soldier).Find(strong)==null
                    &&CampfireTacticalLanes.AtCell(staged,soldier,9,4).Find(strong)==null
                    &&CampfireTacticalLanes.AtCell(staged,soldier,8,4)==null
                    &&CampfireTacticalLanes.Current(staged,strong)==null,
                    "A briefing silhouette, future sight line, blocked cell or enemy observer supplied a lane.");
                Walk(game,soldier,"EEEEEENN");
                var visible=game.Capture();
                var lanes=CampfireTacticalLanes.Current(visible,soldier);
                Require(lanes.Find(half)?.Cover==CombatCover.Half&&lanes.Find(clear)?.Cover==CombatCover.None
                    &&lanes.Find(strong)?.Cover==CombatCover.ThreeQuarters&&lanes.Find(strong).Number==3
                    &&lanes.Visible.All(l=>CampfireSourceScenario.Party.Any(id=>ObservationRules.CanSee(visible,id,l.Enemy)))
                    &&CampfireTacticalLanes.AtCell(visible,soldier,9,5).Find(strong)?.Cover==CombatCover.None,
                    "Visible grades or enemy numbering diverged from the committed and proposed cells.");
                Require(!ObservationRules.CanSee(visible,thief,strong)
                    &&CampfireTacticalLanes.Current(visible,thief).Find(strong)?.Cover==CombatCover.Total
                    &&CampfireTacticalLanes.AtCell(visible,thief,5,8).Find(strong)?.PossiblePincer==false,
                    "Party awareness gave the Thief personal sight or a pincer.");
                Walk(game,soldier,"SSWWWWWW");
                var returned=game.Capture();
                Require(ObservationRules.LocationKnown(returned,soldier,strong)
                    &&CampfireSourceScenario.Party.All(id=>!ObservationRules.CanSee(returned,id,strong))
                    &&CampfireTacticalLanes.Current(returned,soldier).Find(strong)==null
                    &&CampfireTacticalLanes.AtCell(returned,soldier,9,4).Find(strong)==null,
                    "A remembered location exposed a current lane after the last observer withdrew.");
            });

            cases.Add("campfire_tactical_party",()=>{
                var game=Approach();
                Walk(game,soldier,"EEEEEENN");
                var checkpoint=game.Save();
                Engage(game);
                var choices=game.Options(soldier);
                var now=game.Capture();var before=game.Save();
                var weak=Shot(game,half);var protectedShot=Shot(game,strong);
                var best=CampfirePartyGuide.CombatAction(now,soldier,choices);
                Require(choices.Contains(best)&&best.Target==half&&game.PreviewAttack(best)?.SteadyAim==true
                    &&Rank(now,weak,choices)==weak&&Rank(now,protectedShot,new[]{protectedShot})==protectedShot,
                    "Auto Party wasted movement for ignored cover, invented a step or overlooked the easier shot.");
                var step=Rank(now,protectedShot,choices);
                Require(choices.Contains(step)&&step.Kind==CommandKind.TacticalStep,
                    "Expected a paid step. Got "+step?.Kind+" from "+choices.Count(c=>c.Kind==CommandKind.TacticalStep)+" offered steps.");
                Require(Rank(now,protectedShot,choices.Reverse())==step&&!CampfireHazardProfile.IsCell(now,step.X,step.Y),
                    "Firing lane selection was unsafe or order-dependent.");
                var projected=CampfireTacticalLanes.AtCell(now,soldier,step.X,step.Y).Find(strong);
                Require(projected?.Cover==CombatCover.None,
                    "Expected an exposed angle at "+step.X+","+step.Y+". Saw "+projected?.Cover);
                Require(game.PreviewAttack(protectedShot).ArmorClass==18,
                    "Speculative movement altered current AC "+game.PreviewAttack(protectedShot).ArmorClass);
                Require(new SnapshotCodec().Encode(now).SequenceEqual(before)&&game.Save().SequenceEqual(before),
                    "Firing lane selection mutated combat state.");
                // Detached control only. Never submit a command against this pose.
                var threatened=game.Capture();
                var adjacent=threatened.Actors.Single(a=>a.Id==clear);adjacent.X=9;adjacent.Y=5;
                Require(Rank(threatened,protectedShot,choices)==protectedShot,
                    "An existing melee threat was ignored to obtain a cleaner shot.");
                Require(game.SubmitPlayer(step).Outcome==Outcome.Committed
                    &&game.Capture().TacticalMoves.Single(m=>m.ActorId==soldier).CostPaid>0
                    &&game.PreviewAttack(protectedShot)==null&&game.PreviewAttack(Shot(game,strong)).ArmorClass==13,
                    "The ranked step did not pay movement, invalidate the old shot or expose the target.");

                // A real ally at (7,7) enables an opposed angle on Dwarf 1 only
                // after the Soldier commits to (10,5). No cover gain is involved.
                game=new CampfireSourceSession(seed:seed,saved:checkpoint,fullReplay:true);
                Walk(game,paladin,"WWNNNNEEEEEENN");
                Engage(game);
                now=game.Capture();weak=Shot(game,half);
                var flank=Rank(now,weak,game.Options(soldier));
                Require(flank?.Kind==CommandKind.TacticalStep&&flank.X==10&&flank.Y==5
                    &&CampfireTacticalLanes.AtCell(now,soldier,10,5).Find(half)?.PossiblePincer==true
                    &&game.PreviewAttack(weak).Position.Bonus==0&&game.PreviewAttack(weak).Modifier==5,
                    "A potential pincer was missed or granted before movement committed.");
                Require(game.SubmitPlayer(flank).Outcome==Outcome.Committed
                    &&game.PreviewAttack(Shot(game,half)).Position.Pincer&&game.PreviewAttack(Shot(game,half)).Modifier==7
                    &&new CampfireSourceSession(seed:seed,saved:game.Save(),fullReplay:true).Save().SequenceEqual(game.Save()),
                    "The committed pincer did not match the movement preview and strict replay.");
            });
        }
    }
}
#endif
