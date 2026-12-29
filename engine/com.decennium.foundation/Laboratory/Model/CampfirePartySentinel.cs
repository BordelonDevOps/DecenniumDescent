#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public static partial class CampfirePartyGuide
    {
        // Choose at most one step, then rediscover every option. A paid escape
        // and its destination are separate commands, never a queued movement.
        private static Command SentinelPosition(Snapshot s,string actor,Command[] choices)
        {
            if(actor!=CampfireSourceRosterContent.Soldier||s.Encounter?.CurrentActor!=actor
                ||!TestOnlySharedWorldPolicy.HasTacticalCrossbow(s,actor))return null;
            var interval=s.WorldIntervals.Single(i=>i.ActorId==actor);
            if(s.OverwatchDesignations.Any(z=>z.OwnerId==actor&&z.Status==OverwatchDesignationStatus.Active)
                &&s.OverwatchIntervals.Any(i=>i.ActorId==actor&&i.LastRegularStart==interval.LastStart
                    &&i.ShotStatus==OverwatchShotStatus.Available))return null;
            var last=s.TacticalMoves.LastOrDefault(m=>m.ActorId==actor);
            if(last?.TurnOrdinal==s.Encounter.TurnOrdinal)return null;
            var self=s.Actors.Single(a=>a.Id==actor);
            var origin=ObservationGeometry.Position(s,actor);
            if(origin.X!=new RuleQuantity(self.X)||origin.Y!=new RuleQuantity(self.Y)
                ||s.WorldTraversals.Any(e=>e.ActorId==actor&&SourceApproachSpatial.RetainedEntryPose(s,e)))return null;
            var enemies=s.Actors.Where(a=>CampfireSourceScenario.Enemies.Contains(a.Id)
                &&CampfireApproachProfile.IsLocal(s,a.Id)&&ObservationRules.CanSee(s,actor,a.Id)
                &&ActorLifeRules.CanAct(s,a.Id)).ToArray();
            if(enemies.Length==0)return null;
            bool Near(ActorState a,int x,int y,long feet)=>a!=null&&SourceApproachSpatial.WithinCell(s,a,x,y,feet);
            bool Pinned(int x,int y)=>enemies.Any(a=>Near(a,x,y,5));
            bool pinned=Pinned(self.X,self.Y);
            bool disengaged=s.TacticalActors.Single(a=>a.ActorId==actor).DisengageTurn==s.Encounter.TurnOrdinal;
            bool Available(Command c)=>c.Actor==actor&&c.ExpectedRevision==s.Revision;
            Command Find(CommandKind kind)=>choices.FirstOrDefault(c=>c.Kind==kind&&Available(c));
            Command pay=null;
            var move=CommandKind.TacticalStep;
            if(pinned&&!disengaged){
                // A free departure from reach is never assumed. Reposition
                // avoids ordinary opportunity attacks and preserves the shot.
                if(Find(CommandKind.TacticalRepositionStep)!=null)move=CommandKind.TacticalRepositionStep;
                else if(Find(CommandKind.ActivateTacticalReposition) is Command activate
                    &&TestOnlyClubAttackPolicy.WalkingSpeed(s,actor)/2>=5)pay=activate;
                else{
                    // Only sacrifice the Action when wounded, with a viable
                    // watch left to set and no immediate finish or group volley.
                    var life=s.Lives.Single(l=>l.ActorId==actor);
                    if(interval.ActionSpent||life.Hp*2>life.MaximumHp||!interval.ReactionAvailable
                        ||Find(CommandKind.DesignateOverwatch)==null||Find(CommandKind.Disengage)==null
                        ||choices.Any(c=>c.Kind==CommandKind.SuppressionFire&&c.SuppressionFire.TargetIds.Length>=2
                            &&c.SuppressionFire.TargetIds.All(id=>enemies.Any(a=>a.Id==id)))
                        ||enemies.Any(a=>s.Lives.Any(l=>l.ActorId==a.Id&&l.Hp<=10)))return null;
                    var previous=s.Encounter.StartRevisions.Where((_,i)=>s.Encounter.ObservedOrdinals[i]<s.Encounter.TurnOrdinal
                        &&s.Encounter.ActorAt(s.Encounter.ObservedOrdinals[i])==actor).DefaultIfEmpty(-1).Last();
                    if(previous>=0&&s.Receipts.Any(r=>r.Revision>previous
                        &&CampfireCoordinatedProfile.ReceiptKind(r)==CommandKind.Disengage&&CommandHistory.Read(r).Actor==actor))return null;
                    pay=Find(CommandKind.Disengage);
                }
            }

            var cleric=s.Actors.FirstOrDefault(a=>a.Id==CampfireSourceRosterContent.Cleric&&s.Lives.Any(l=>l.ActorId==a.Id&&!l.Dead));
            var paladin=s.Actors.FirstOrDefault(a=>a.Id==CampfireSourceRosterContent.Paladin&&ActorLifeRules.CanAct(s,a.Id));
            var points=enemies.ToDictionary(a=>a.Id,a=>ObservationGeometry.Position(s,a.Id));
            bool steady=CampfireWeaponPosition.HasSteadyAim(s,actor);
            // Compare known lines only. A half-cover shot retains Steady Aim.
            int Lane(ActorState foe,int x,int y)
            {
                var from=new ObservationPoint(new RuleQuantity(x),new RuleQuantity(y));
                var to=points[foe.Id];
                if(!Near(foe,x,y,RepeatingCrossbowShotRules.NormalRangeFeet)
                    ||!ObservationRules.DirectSightAt(s,actor,foe.Id,from,to)
                    ||!ObservationGeometry.LineOfEffectClearFromCell(s,x,y,foe.Id))return int.MinValue;
                var grade=CampfireTacticalProfile.Cover(s,from.X,from.Y,to.X,to.Y);
                if(grade==CombatCover.Total)return int.MinValue;
                if(steady&&grade==CombatCover.Half)grade=CombatCover.None;
                return (CampfirePositionRules.Potential(s,actor,foe.Id,true,x,y)?2:0)-new CoverResult(grade).DefenseBonus.Value;
            }
            // Hold a visible approach just outside melee, between an opponent
            // and the Cleric or on the shoulder of the Paladin's line.
            int Screen(int x,int y)
            {
                bool line=Near(paladin,x,y,10)&&ObservationGeometry.LineOfEffectClearFromCell(s,x,y,paladin.Id);
                if(!enemies.Any(a=>Near(a,x,y,15)))return 0;
                if(!Near(cleric,x,y,10)||!ObservationGeometry.LineOfEffectClearFromCell(s,x,y,cleric.Id))return line?1:0;
                var rear=ObservationGeometry.Position(s,cleric.Id);
                if(enemies.Any(a=>Near(a,x,y,15)&&CampfirePositionRules.Opposed(points[a.Id].X,points[a.Id].Y,
                    new RuleQuantity(x),new RuleQuantity(y),rear.X,rear.Y)))return 3;
                return line?2:1;
            }
            int here=Screen(self.X,self.Y);
            var current=enemies.Select(a=>Lane(a,self.X,self.Y)).ToArray();
            var best=(screen:here,clear:current.Count(n=>n>=0),flanks:current.Count(n=>n==2));
            Command selected=null;
            foreach(var step in choices.Where(c=>Available(c)&&c.Kind==move&&!CampfireHazardProfile.IsCell(s,c.X,c.Y))
                .OrderBy(c=>c.X).ThenBy(c=>c.Y)){
                int x=step.X,y=step.Y;
                if(Pinned(x,y)||!pinned&&last!=null&&last.FromX==x&&last.FromY==y)continue;
                int screen=Screen(x,y);
                if(!pinned&&(screen<here||interval.ActionSpent&&screen==here))continue;
                var next=enemies.Select(a=>Lane(a,x,y)).ToArray();
                if(next.All(n=>n<0))continue;
                // Before firing, preserve the quality of every available lane.
                // Afterward, hold the new line for the next reaction.
                if(!pinned&&!interval.ActionSpent&&next.Where((n,i)=>n<current[i]).Any())continue;
                var rank=(screen,clear:next.Count(n=>n>=0),flanks:next.Count(n=>n==2));
                if((pinned&&selected==null)||rank.CompareTo(best)>0){
                    best=rank;
                    selected=step;
                }
            }
            return selected==null?null:pay??selected;
        }
    }
}
#endif
