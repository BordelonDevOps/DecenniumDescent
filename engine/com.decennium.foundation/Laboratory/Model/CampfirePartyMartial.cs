#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public static partial class CampfirePartyGuide
    {
        // Only rank options for this turn. Never infer a target from a known
        // location, an ally's sight, a previous attack or an occupied cell.
        private static Command MartialAction(Snapshot s,string actor,Command[] choices)
        {
            bool thief=actor==CampfireSourceRosterContent.Thief;
            if(!thief&&actor!=CampfireSourceRosterContent.Soldier)return null;
            if(s.Encounter?.CurrentActor!=actor||choices.Any(c=>c.Kind==CommandKind.SelectCombatStance
                ||c.Kind==CommandKind.EndFixedEncounter||c.Kind==CommandKind.StandFromProne))return null;
            if(thief&&!choices.Any(c=>c.Kind==CommandKind.AttackMeleeWeapon))return null;
            var visible=CampfireSourceScenario.Enemies.Where(id=>CampfireApproachProfile.IsLocal(s,id)&&ObservationRules.CanSee(s,actor,id))
                .Select(id=>s.Lives.Single(l=>l.ActorId==id)).Where(l=>!l.Dead)
                .OrderBy(l=>l.Hp==0).ThenBy(l=>l.Hp).ThenBy(l=>l.ActorId,StringComparer.Ordinal).ToArray();
            if(CampfireTacticalProfile.IsSelected(s)){
                // Rank only currently seen contacts. A coordinated angle and
                // the actual firing lane can outweigh a small HP difference.
                visible=visible.OrderBy(l=>l.Hp==0).ThenBy(l=>{
                    var grade=CampfireTacticalProfile.Cover(s,actor,l.ActorId);
                    if(!thief&&grade==CombatCover.Half&&CampfireWeaponPosition.HasSteadyAim(s,actor))grade=CombatCover.None;
                    int protection=new CoverResult(grade).DefenseBonus??20;
                    return protection-(CampfirePositionRules.Pincer(s,actor,l.ActorId,!thief)?2:0);
                }).ThenBy(l=>l.Hp).ThenBy(l=>l.ActorId,StringComparer.Ordinal).ToArray();
            }

            if(CampfireContinuationProfile.IsSelected(s)){
                // Focus a possible finish (10 HP or less), then opponents
                // in melee with allies. Cover and pincers break equal-HP ties.
                // These are player preferences and make no damage guarantees.
                visible=visible.OrderBy(l=>l.Hp==0)
                    .ThenByDescending(l=>l.Hp<=10)
                    .ThenByDescending(l=>ThreatensCompanion(s,actor,l.ActorId))
                    .ThenBy(l=>l.Hp).ToArray();
            }

            if(thief) {
                // Feint only when a legal, matching strike is already in hand.
                // Pick the same visible foe after the check, regardless of its roll.
                if(CampfireFeintProfile.IsSelected(s)){
                    var latest=s.SourceFeints.LastOrDefault(x=>x.TurnOrdinal==s.Encounter.TurnOrdinal);
                    foreach(var foe in visible.Where(l=>l.Hp>0)){
                        var ready=choices.FirstOrDefault(c=>c.Kind==CommandKind.AttackMeleeWeapon&&c.Actor==actor
                            &&c.Target==foe.ActorId&&c.Combat?.WeaponAbility==CharacterAbility.Dexterity
                            &&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome);
                        if(ready==null)continue;
                        if(latest?.TargetId==foe.ActorId)return ready;
                        var feint=choices.FirstOrDefault(c=>c.Actor==actor&&c.Kind==CommandKind.UseFeint
                            &&c.Target==foe.ActorId&&c.X==(int)CharacterAbility.Dexterity);
                        if(feint!=null)return feint;
                    }
                }
                // A nearby ally is a preference, not a prediction of Sneak Attack.
                // Only the native hit resolver evaluates the actual trigger.
                foreach(var foe in visible.Where(l=>l.Hp>0)) {
                    var strike=choices.FirstOrDefault(c=>c.Actor==actor&&c.Kind==CommandKind.AttackMeleeWeapon
                        &&c.Target==foe.ActorId&&c.Combat?.WeaponAbility==CharacterAbility.Dexterity
                        &&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome);
                    if(strike==null)continue;
                    var target=s.Actors.Single(a=>a.Id==foe.ActorId);
                    if(CampfireSourceScenario.Party.Any(id=>id!=actor&&s.Lives.Any(l=>l.ActorId==id&&!l.Dead&&l.Hp>0)
                        &&SourceApproachSpatial.Within(s,s.Actors.Single(a=>a.Id==id),target,5)))return strike;
                }
                return null;
            }

            var bow=s.RepeatingCrossbows.SingleOrDefault(w=>w.Id==CampfireSourceRosterContent.SoldierWeaponId
                &&w.CustodianId==actor&&w.HeldBy==actor);
            if(bow==null)return null;
            var interval=s.WorldIntervals.Single(i=>i.ActorId==actor);
            bool coordinated=CampfireCoordinatedProfile.IsSelected(s);
            if(!interval.ActionSpent) {
                if(bow.LoadedBoltLots.Count==0)
                    return choices.FirstOrDefault(c=>c.Actor==actor&&c.Kind==CommandKind.ReloadRepeatingCrossbow);
                if(CampfireContinuationProfile.IsSelected(s)){
                    // A saving throw volley can break up a visible group when
                    // a nearby opponent is spoiling individual shots.
                    bool pinned=visible.Any(l=>l.Hp>0&&SourceApproachSpatial.DistanceFeet(s,actor,l.ActorId)<=new RuleQuantity(5));
                    var volley=choices.Where(c=>c.Kind==CommandKind.SuppressionFire
                            &&c.SuppressionFire.TargetIds.Count()>=(pinned?2:3)
                            &&c.SuppressionFire.TargetIds.All(id=>visible.Any(l=>l.ActorId==id&&l.Hp>0)))
                        .OrderByDescending(c=>c.SuppressionFire.TargetIds.Count())
                        .ThenByDescending(c=>c.SuppressionFire.TargetIds.Count(id=>ThreatensCompanion(s,actor,id)))
                        .FirstOrDefault();
                    if(volley!=null&&(pinned||volley.SuppressionFire.TargetIds.Count(id=>ThreatensCompanion(s,actor,id))>=2
                            &&!visible.Any(l=>l.Hp>0&&l.Hp<=10)))return volley;
                }
                // A large group warrants suppression. Once the field thins, favour a
                // direct shot unless this foe threatens a wounded companion in melee.
                bool grouped=!CampfireScoutedProfile.IsSelected(s)&&visible.Count(l=>l.Hp>0)>2;
                // A threatened firing position can benefit more from an ordinary
                // shot plus paid Overwatch than from spending both on Sniper Shot.
                bool defend=coordinated&&interval.ReactionAvailable&&bow.LoadedBoltLots.Count>1
                    &&visible.Any(l=>l.Hp>0&&SourceApproachSpatial.DistanceFeet(s,actor,l.ActorId)<=new RuleQuantity(25))
                    &&GuardLane(s,choices,visible)!=null;
                var wounded=CampfireSourceScenario.Party.Where(id=>id!=actor&&s.Lives.Any(l=>
                    l.ActorId==id&&!l.Dead&&l.Hp>0&&l.Hp*2<=l.MaximumHp)).Select(id=>s.Actors.Single(a=>a.Id==id)).ToArray();
                foreach(var foe in visible) {
                    Command Shot(CommandKind kind)=>choices.FirstOrDefault(c=>c.Actor==actor&&c.Kind==kind&&c.Target==foe.ActorId);
                    var target=s.Actors.Single(a=>a.Id==foe.ActorId);
                    bool protect=foe.Hp>0&&(grouped||wounded.Any(ally=>SourceApproachSpatial.Within(s,ally,target,5)))
                        &&!s.SoldierTacticalEffects.Any(e=>e.SourceActorId==actor&&e.TargetActorId==foe.ActorId
                            &&e.Status==SoldierTacticalEffectStatus.Active);
                    var control=Shot(CommandKind.CoveringFire)??Shot(CommandKind.WarningShot);
                    var sniper=Shot(CommandKind.SniperShot);
                    var ordinary=Shot(CommandKind.AttackRepeatingCrossbow);
                    var action=(protect?control: null)??(defend?ordinary:null)??sniper??control??ordinary;
                    if(action!=null)return action;
                }
                return null;
            }

            // After the Action, use only an admitted, visible footprint centred on
            // an upright enemy. Keep the ranged position instead of closing to melee.
            if(bow.LoadedBoltLots.Count>0&&interval.ReactionAvailable
                &&TestOnlyClubAttackPolicy.ActiveStance(s,actor)?.Kind!=CombatStance.Focused
                &&s.OverwatchIntervals.Any(i=>i.ActorId==actor&&i.LastRegularStart==interval.LastStart
                    &&i.ShotStatus==OverwatchShotStatus.Available)) {
                if(coordinated){
                    var zone=GuardLane(s,choices,visible);
                    if(zone!=null)return zone;
                }
                foreach(var foe in visible.Where(l=>l.Hp>0)) {
                    var target=s.Actors.Single(a=>a.Id==foe.ActorId);
                    var zone=choices.FirstOrDefault(c=>c.Actor==actor&&c.Kind==CommandKind.DesignateOverwatch
                        &&c.X+1==target.X&&c.Y+1==target.Y);
                    if(zone!=null)return zone;
                }
            }
            if(CampfireContinuationProfile.IsSelected(s)){
                // Spend the remaining Bonus Action when there is no
                // watch to set. Support an ally already holding the target.
                foreach(var foe in visible.Where(l=>l.Hp>0)){
                    var mark=choices.FirstOrDefault(c=>c.Kind==CommandKind.TacticalAssessment&&c.Target==foe.ActorId
                        &&ActorLifeRules.CanAct(s,c.Combat.WeaponId)
                        &&SourceApproachSpatial.DistanceFeet(s,c.Combat.WeaponId,foe.ActorId)<=new RuleQuantity(5));
                    if(mark!=null)return mark;
                }
            }
            return choices.FirstOrDefault(c=>c.Actor==actor&&c.Kind==CommandKind.EndRegularTurn);
        }
    }
}
#endif
