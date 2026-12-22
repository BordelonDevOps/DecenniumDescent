#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public static partial class CampfirePartyGuide
    {
        // Callers supply only the acting character's visible opponents.
        // The party knows its own positions. Never import another ally's targets.
        private static bool ThreatensCompanion(Snapshot s,string actor,string enemy)
            =>CampfireSourceScenario.Party.Any(id=>id!=actor&&ActorLifeRules.CanAct(s,id)
                &&SourceApproachSpatial.DistanceFeet(s,id,enemy)<=new RuleQuantity(5));

        private static bool ReturningToCell(Snapshot s,string actor,Command step)
            =>s.TacticalMoves.Any(m=>m.ActorId==actor&&m.TurnOrdinal==s.Encounter.TurnOrdinal
                &&m.FromX==step.X&&m.FromY==step.Y);

        // Choose only currently admitted commands. Every step is paid separately,
        // after which sight, available attacks and pending responses are read anew.
        private static Command CoordinatedAction(Snapshot s,string actor,Command[] choices,HashSet<string> seen)
        {
            const string thief=CampfireSourceRosterContent.Thief,soldier=CampfireSourceRosterContent.Soldier;
            if(actor!=thief&&actor!=soldier)return null;
            var visible=s.Actors.Where(a=>seen.Contains(a.Id)&&s.Lives.Any(l=>l.ActorId==a.Id&&!l.Dead&&l.Hp>0)).ToArray();
            var body=s.Actors.Single(a=>a.Id==actor);
            bool support=CampfireContinuationProfile.IsSelected(s);
            bool spent=s.WorldIntervals.Single(i=>i.ActorId==actor).ActionSpent;
            Command Find(CommandKind kind)=>choices.FirstOrDefault(c=>c.Kind==kind);
            long Distance(int x,int y)=>visible.Min(a=>WorldSpatialQueries.DistanceInCells(x,y,a.X,a.Y));
            bool engaged=visible.Any(a=>SourceApproachSpatial.Within(s,body,a,5));

            if(actor==thief){
                // Preserve the player's exact variant. Neither a Hide success nor a
                // failure is consulted when choosing whether to attempt the strike.
                var planned=choices.FirstOrDefault(c=>CampfireCoordination.IsPlannedStrike(s,c));
                if(planned!=null)return planned;
                if(!spent){
                    if(choices.Any(c=>c.Kind==CommandKind.AttackMeleeWeapon))return null;
                    // Once concealed, resume the approach on the next decision.
                    // Close to help an ally against a visible nearby enemy
                    // instead of spending the Action on another Hide.
                    if(support&&visible.Any(a=>SourceApproachSpatial.Within(s,body,a,15)
                        &&ThreatensCompanion(s,actor,a.Id)))return null;
                    return SourceThiefRules.AttemptedHide(s)?null:Find(CommandKind.Hide);
                }
                if(engaged){
                    // Hold an assisted flank against a single opponent if healthy.
                    // It keeps next turn's Action available for a strike.
                    if(support&&visible.Count(a=>SourceApproachSpatial.Within(s,body,a,5))==1
                        &&s.Lives.Any(l=>l.ActorId==actor&&l.Hp*2>l.MaximumHp)
                        &&visible.Any(a=>SourceApproachSpatial.Within(s,body,a,5)&&ThreatensCompanion(s,actor,a.Id)))
                        return Find(CommandKind.EndRegularTurn);
                    var escape=choices.Where(c=>c.Kind==CommandKind.UseCunningMovement
                            &&!CampfireHazardProfile.IsCell(s,c.X,c.Y)&&Distance(c.X,c.Y)>1)
                        .OrderByDescending(c=>visible.Count(a=>CampfireTacticalProfile.Cover(s,c.X,c.Y,a.X,a.Y)==CombatCover.Total))
                        .ThenByDescending(c=>Distance(c.X,c.Y)).ThenBy(c=>c.X).ThenBy(c=>c.Y).FirstOrDefault();
                    if(escape!=null)return escape;
                    if(Find(CommandKind.UseVanish) is Command vanish)return vanish;
                }
                // A post-strike escape must not be immediately undone by the
                // ordinary pursuit policy. Re-engage on a turn with an Action.
                return Find(CommandKind.EndRegularTurn);
            }

            if(visible.Length==0||!TestOnlySharedWorldPolicy.HasTacticalCrossbow(s,soldier))return null;
            var interval=s.WorldIntervals.Single(i=>i.ActorId==actor);
            int escapeTurn=s.TacticalActors.Single(t=>t.ActorId==actor).DisengageTurn;
            bool withdrew=escapeTurn==s.Encounter.TurnOrdinal;
            if(engaged&&!withdrew){
                // Pay Disengage only if we can retreat and still defend a lane.
                // Otherwise take a real attack even at disadvantage.
                // TacticalActor resets on Start. Consult the previous regular
                // slot's paid commands so a persistent chase cannot stall fire.
                var previous=s.Encounter.StartRevisions.Where((_,i)=>s.Encounter.ObservedOrdinals[i]<s.Encounter.TurnOrdinal
                    &&s.Encounter.ActorAt(s.Encounter.ObservedOrdinals[i])==actor).DefaultIfEmpty(-1).Last();
                if(previous>=0&&s.Receipts.Any(r=>r.Revision>previous
                    &&CampfireCoordinatedProfile.ReceiptKind(r)==CommandKind.Disengage&&CommandHistory.Read(r).Actor==actor))return null;
                if(spent||!interval.ReactionAvailable||Find(CommandKind.Disengage)==null
                    ||!choices.Any(c=>c.Kind==CommandKind.DesignateOverwatch)
                    ||!choices.Any(CampfireShotPreview.IsShot))return null;
            }else if(!spent)return null;
            long here=Distance(body.X,body.Y);
            if(here>=6)return null;
            var pressure=support?visible.Where(a=>ThreatensCompanion(s,actor,a.Id)).ToArray():Array.Empty<ActorState>();
            // Once clear of a pursuer, keep the firing lane onto the melee.
            if(pressure.Length>0&&here>=3)return null;
            int Lane(Command cell)
            {
                var point=new ObservationPoint(new RuleQuantity(cell.X),new RuleQuantity(cell.Y));
                int lane=0;
                foreach(var foe in visible){
                    var enemy=ObservationGeometry.Position(s,foe.Id);
                    if(!ObservationRules.DirectSightAt(s,actor,foe.Id,point,enemy)
                        ||!ObservationGeometry.LineOfEffectClearFromCell(s,cell.X,cell.Y,foe.Id)
                        ||!SourceApproachSpatial.WithinCell(s,foe,cell.X,cell.Y,RepeatingCrossbowShotRules.NormalRangeFeet))continue;
                    var cover=CampfireTacticalProfile.Cover(s,point.X,point.Y,enemy.X,enemy.Y);
                    if(cover==CombatCover.Total)continue;
                    if(support&&pressure.Length>0&&!pressure.Contains(foe))continue;
                    lane=Math.Max(lane,cover==CombatCover.ThreeQuarters?1:cover==CombatCover.Half?3:2);
                }
                return lane;
            }
            var retreat=choices.Where(c=>c.Kind==CommandKind.TacticalStep&&!CampfireHazardProfile.IsCell(s,c.X,c.Y)
                    &&Distance(c.X,c.Y)>here&&visible.All(a=>!SourceApproachSpatial.WithinCell(s,a,c.X,c.Y,5)))
                .Select(c=>new {Step=c,Line=Lane(c)})
                .Where(x=>x.Line>0).OrderByDescending(x=>x.Line).ThenBy(x=>x.Step.X).ThenBy(x=>x.Step.Y)
                .Select(x=>x.Step).FirstOrDefault();
            if(retreat==null)return null;
            return engaged&&!withdrew?Find(CommandKind.Disengage):retreat;
        }

        // Prefer a zone covering multiple visible opponents.
        // No enemy route, hidden contact or future trigger is predicted.
        private static Command GuardLane(Snapshot s,Command[] choices,ActorLifeRecord[] visible)
        {
            var upright=s.Actors.Where(a=>visible.Any(l=>l.ActorId==a.Id&&l.Hp>0)).ToArray();
            if(upright.Length==0)return null;
            return choices.Where(c=>c.Kind==CommandKind.DesignateOverwatch)
                .Select(c=>new {Zone=c,Count=upright.Count(a=>WorldSpatialQueries.DistanceInCells(c.X+1,c.Y+1,a.X,a.Y)<=1),
                    Centre=upright.Any(a=>a.X==c.X+1&&a.Y==c.Y+1)})
                .Where(z=>z.Count>0).OrderByDescending(z=>z.Count).ThenByDescending(z=>z.Centre)
                .ThenBy(z=>z.Zone.X).ThenBy(z=>z.Zone.Y).Select(z=>z.Zone).FirstOrDefault();
        }
    }
}
#endif
