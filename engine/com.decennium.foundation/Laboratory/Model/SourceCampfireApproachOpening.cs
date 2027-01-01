#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private IEnumerable<Command> DiscoverSourceApproachIntentChoices(Snapshot s,string actor)
        {
            if(!CampfireSourceScenario.Party.Contains(actor)||!ActorLifeRules.CanAct(s,actor))yield break;
            int index=0;string turn=SourceApproachTurnId(s,actor);
            Command Make(CommandKind kind,CombatRequest combat=null,RangedRequest ranged=null)
                =>new Command("approach.intent."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."+actor+"."+(index++),
                    actor,s.Revision,kind,combat:combat,ranged:ranged);
            foreach(var ready in s.MeleeWeaponReadiness.Where(x=>x.Kind==WeaponReadinessKind.Held).OrderBy(x=>x.ItemId,StringComparer.Ordinal)) {
                var item=s.PortableEquipment.Single(x=>x.Id==ready.ItemId);
                if(item.CustodianId!=actor)continue;
                var profile=SourceMeleeWeaponRules.Profile(item.ProfileId);if(profile==null)continue;
                foreach(var ability in profile.Finesse?new[]{CharacterAbility.Strength,CharacterAbility.Dexterity}:new[]{CharacterAbility.Strength})
                    foreach(int hands in profile.VersatileDieSides>0?new[]{1,2}:new[]{1}) {
                        if(SourceMeleeWeaponRules.Resolve(s,actor,item.Id,"",ability,hands,out _)!=null)continue;
                        foreach(AttackKnockoutMode knockout in Enum.GetValues(typeof(AttackKnockoutMode)))
                            foreach(PressHitInstruction press in Enum.GetValues(typeof(PressHitInstruction)))
                                yield return Make(CommandKind.AttackMeleeWeapon,new CombatRequest(turn,item.Id,
                                    knockout:knockout,pressInstruction:press,weaponAbility:ability,weaponGripHands:hands));
                    }
            }
            foreach(var weapon in s.RepeatingCrossbows.Where(x=>x.OwnerId==actor&&x.CustodianId==actor&&x.HeldBy==actor&&x.LoadedBoltLots.Count>0)) {
                yield return Make(CommandKind.AttackRepeatingCrossbow,ranged:new RangedRequest(turn,weapon.Id,"",0));
                if(SoldierSniperShotRules.Owns(s,actor)&&(!CampfireCoordinatedProfile.IsSelected(s)
                    ||CampfireCoordination.OverwatchPlan(s)==null))yield return Make(CommandKind.SniperShot,ranged:new RangedRequest(turn,weapon.Id,"",0));
            }
            if(CampfireDivineSmiteProfile.Owns(s,actor))yield return Make(CommandKind.UseDivineSmite);
        }
        private static bool IsScoutedOpeningTarget(Snapshot s,Command attack,string target)
        {
            if(!CampfireScoutedProfile.Scouted(s,target)||!ObservationRules.CanSee(s,attack.Actor,target)
                ||CampfireTacticalProfile.Cover(s,attack.Actor,target)==CombatCover.Total)return false;
            // The map is smaller than the crossbow's normal range. Melee must
            // already be in reach. All attacks are rechecked on the actual turn.
            return attack.Kind!=CommandKind.AttackMeleeWeapon||
                SourceApproachSpatial.Within(s,s.Actors.Single(x=>x.Id==attack.Actor),s.Actors.Single(x=>x.Id==target),5);
        }
        private IEnumerable<Command> DiscoverSourceApproachDeclarations(Snapshot s,string actor)
        {
            if(s.SourceApproach.Opening!=null||s.WorldTraversals.Length!=0)yield break;
            var attacks=DiscoverSourceApproachIntentChoices(s,actor).ToArray();
            bool staging=CampfireScoutedProfile.Staging(s);
            foreach(var intent in attacks)
                yield return new Command(intent.Id+".declare",actor,
                    s.Revision,CommandKind.DeclareCampfireOpening,campfireOpening:new CampfireOpeningRequest(intent));
            if(!staging)yield break;
            // This enumeration has one actor and one snapshot. Sight and cover
            // are shared across weapon variants. Only melee also checks reach.
            // Fill in discovery order and retain no answers across enumerations.
            var targets=new Dictionary<(bool Melee,string Target),bool>();
            foreach(var attack in attacks) {
                bool melee=attack.Kind==CommandKind.AttackMeleeWeapon;
                if(!melee&&attack.Kind!=CommandKind.SniperShot&&attack.Kind!=CommandKind.AttackRepeatingCrossbow)continue;
                foreach(var target in CampfireSourceScenario.Enemies) {
                    if(!targets.TryGetValue((melee,target),out bool eligible))
                        targets.Add((melee,target),eligible=IsScoutedOpeningTarget(s,attack,target));
                    if(!eligible)continue;
                    var intent=new CampfireOpeningRequest(attack).Rebind(s.Revision,SourceApproachTurnId(s,actor),target);
                    yield return new Command(intent.Id+".at."+target,actor,s.Revision,CommandKind.DeclareCampfireOpening,
                        target,campfireOpening:new CampfireOpeningRequest(intent));
                }
            }
        }
        private static NativeCommandConstraintV1 SourceApproachOpeningConstraint(Snapshot s,Command c)
        {
            var opening=s.SourceApproach?.Opening;
            if(opening?.Status!=SourceOpeningIntentStatus.Pending||opening.Intent.Actor!=c.Actor
                ||!CampfireApproachProfile.IsOpeningAttack(c.Kind))return null;
            if(c.Id!=opening.Intent.Id)return ApproachConstraint("OpeningIntentMustExecuteOrBeDiscarded");
            if(c.Target=="")return ApproachConstraint("OpeningRequiresExplicitLegalTarget");
            if(opening.Intent.Target!=""&&opening.Intent.Target!=c.Target)return ApproachConstraint("OpeningTargetChanged");
            var expected=new CampfireOpeningRequest(opening.Intent).Rebind(c.ExpectedRevision,
                s.Encounter.CurrentTurnId,c.Target);
            return expected.Fingerprint==c.Fingerprint?null:ApproachConstraint("OpeningChoicesChanged");
        }
        private IEnumerable<Command> DiscoverSourceApproachOpeningExecution(Snapshot s,string actor)
        {
            var opening=s.SourceApproach?.Opening;
            if(opening?.Status!=SourceOpeningIntentStatus.Pending||opening.Intent.Actor!=actor)yield break;
            yield return new Command("approach.discard."+s.Revision,actor,s.Revision,CommandKind.DiscardCampfireOpening,opening.CommandId);
            if(s.Encounter==null||s.Encounter.CurrentActor!=actor)yield break;
            foreach(string target in opening.Intent.Target==""?CampfireSourceScenario.Enemies:new[]{opening.Intent.Target})
                yield return new CampfireOpeningRequest(opening.Intent).Rebind(s.Revision,s.Encounter.CurrentTurnId,target);
        }
        private static void CompleteSourceApproachOpening(Snapshot s,Command c)
        {
            var opening=s.SourceApproach?.Opening;
            if(CampfireApproachProfile.IsSelected(s)&&opening?.Status==SourceOpeningIntentStatus.Pending
                &&c.Id==opening.Intent.Id&&CampfireApproachProfile.IsOpeningAttack(c.Kind))
                s.SourceApproach=s.SourceApproach.WithOpening(opening.WithResolution(SourceOpeningIntentStatus.Executed,c.Id,s.Revision+1));
        }
        private static void CompleteSourceApproachFirstEnd(Snapshot s,Command c,int ordinal)
        {
            var entry=s.SourceApproach?.Entry;
            if(!CampfireApproachProfile.IsSelected(s)||entry==null)return;
            var carry=entry.Actors.Single(x=>x.ActorId==c.Actor);
            if(carry.FirstEndRevision!=0||carry.FirstTurnOrdinal!=ordinal)return;
            s.SourceApproach=s.SourceApproach.WithEntry(entry.WithActors(entry.Actors.Select(x=>x.ActorId==c.Actor
                ?x.WithFirstEnd(c.Id,s.Revision+1):x)));
            if(carry.Surprised) {
                SetInterval(s,Interval(s,c.Actor).WithReaction(carry.Interval.ReactionAvailable));
                s.TacticalActors=s.TacticalActors.Select(x=>x.ActorId==c.Actor?new ActorTacticalRecord(x.ActorId,x.LastRegularStart,
                    carry.Interval.ReactionAvailable,x.MobileFeet,x.PressConsumed,x.DisengageTurn):x).ToArray();
            }
        }
    }
}
#endif
