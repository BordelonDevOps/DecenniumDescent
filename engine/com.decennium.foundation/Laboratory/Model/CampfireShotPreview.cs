#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    // Keep the authored cover grade for the forecast, while feeding only
    // the effective grade to the native roll. Reactions cannot earn an opening.
    internal readonly struct CampfireWeaponPosition
    {
        internal readonly CombatCover Cover;
        internal readonly bool SteadyAim;
        internal readonly CampfirePosition Position;
        internal CombatCover EffectiveCover=>SteadyAim?CombatCover.None:Cover;

        private CampfireWeaponPosition(CombatCover cover,bool steadyAim,CampfirePosition position)
        { Cover=cover;SteadyAim=steadyAim;Position=position; }

        internal static bool HasSteadyAim(Snapshot s,string actor)
            =>s.CharacterFeatureGrants.Any(x=>x.ActorId==actor&&x.FeatureId=="soldier.base.steady-aim"
                &&CampfireGenesisProfile.ValidGrant(s,x));

        internal static CampfireWeaponPosition ForShot(Snapshot s,Command c,string actor,string target)
        {
            if(!CampfireTacticalProfile.IsSelected(s))return default;
            var cover=CampfireTacticalProfile.Cover(s,actor,target);
            bool aim=cover==CombatCover.Half&&HasSteadyAim(s,actor);
            return new CampfireWeaponPosition(cover,aim,CampfirePositionRules.ForAttack(s,c,actor,target,true));
        }
    }

    /// <summary>Aggregate chance for a visible target. Never carries armor, cover,
    /// hidden modifiers, raw dice, RNG state or a command that can be submitted.</summary>
    public sealed class CampfireShotPreview
    {
        public string TargetId { get; }
        public int HitBasisPoints { get; }
        public string PercentText { get; }
        public bool Advantage { get; }
        public bool Disadvantage { get; }
        public string Reason { get; }

        internal CampfireShotPreview(string target,RangedAttackRules.RollFacts facts,bool visibleThreat)
        {
            TargetId=target;
            HitBasisPoints=facts.HitBasisPoints();
            PercentText=(HitBasisPoints/100m).ToString("0.##",CultureInfo.InvariantCulture)+"%";
            Advantage=facts.Selection==D20Selection.Advantage;
            Disadvantage=facts.Selection==D20Selection.Disadvantage;
            Reason=Disadvantage&&visibleThreat?"Enemy within 5 ft":"";
        }

        internal static bool IsShot(Command c)=>c.Kind==CommandKind.AttackRepeatingCrossbow
            ||c.Kind==CommandKind.SniperShot||c.Kind==CommandKind.WarningShot||c.Kind==CommandKind.CoveringFire
            ||c.Kind==CommandKind.RespondOverwatch&&c.Combat?.Choice==true;
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        // The session admits only a current player option under its lock. Reuse the
        // execution paths' preflight facts without resolving a shot or predicting a roll.
        private (string Target,RangedAttackRequest Request,CampfireWeaponPosition Adjustment)? ReadRangedAttack(Snapshot s,Command c)
        {
            if(!sourceCampfire||!s.InventoryCombat||s.Encounter==null||c==null||c.ExpectedRevision!=s.Revision)return null;
            string target=c.Target;
            RangedAttackRequest request;
            CampfireWeaponPosition adjustment=default;
            if(c.Kind==CommandKind.UseDivineSmite){
                if(AssessSourceDivineSmite(s,c,out request)!=null)return null;
            } else if(!CampfireShotPreview.IsShot(c))return null;
            else if(c.Kind==CommandKind.RespondOverwatch) {
                var offer=PendingOverwatchOffer(s);
                if(!sourceCampfireOverwatch||!CampfireOverwatchProfile.IsSelected(s)||offer==null
                    ||offer.Id!=c.Target||offer.OwnerId!=c.Actor||!TryBuildOverwatchShot(s,offer,out var shot))return null;
                target=offer.TargetId;
                request=shot.Request;
                adjustment=shot.Adjustment;
            } else {
                if(AssessRepeatingCrossbowConstraintV1(s,c,out var shot)!=null||!shot.Attack)return null;
                request=shot.AttackFacts;
                adjustment=shot.Adjustment;
            }
            if(!request.TargetVisible||!TestOnlyClubAttackPolicy.CanSee(s,c.Actor,target))return null;
            return (target,request,adjustment);
        }

        private static bool PublicRangedFacts(Snapshot s,string actor,RangedAttackRequest request,out bool visibleThreat)
        {
            visibleThreat=request.CloseHostileEligible&&HasCloseHostile(s,s.Actors.Single(x=>x.Id==actor),visibleOnly:true);
            // In this encounter symmetric sight lines and full-map sight preclude
            // an unseen adjacent observer behind opaque terrain. With an invisible
            // opponent, withhold at every distance, including when no threat exists.
            if(request.CloseHostileEligible&&!visibleThreat||request.AttackerUnseen)return false;
            if(!visibleThreat&&CampfireSourceScenario.Enemies.Any(id=>
                TestOnlyClubAttackPolicy.ConditionsFor(s,id).View().Has(ConditionKind.Invisible)))return false;
            return !s.ObservationActions.Any(x=>x.ActorId==actor&&x.Kind==ObservationActionKind.Hide
                &&x.Revision>s.SourceApproach.BeginRevision);
        }

        internal CampfireAttackPreview PreviewTacticalRanged(Snapshot s,Command c)
        {
            if(!CampfireTacticalProfile.IsSelected(s)||c==null||!CampfireSourceScenario.Party.Contains(c.Actor))return null;
            var read=ReadRangedAttack(s,c);
            if(!read.HasValue)return null;
            var (target,request,adjustment)=read.Value;
            bool spell=c.Kind==CommandKind.UseDivineSmite;
            var cover=spell?request.TargetCover:adjustment.Cover;
            if(!PublicRangedFacts(s,c.Actor,request,out bool visibleThreat))
                return new CampfireAttackPreview(target,0,0,0,0,"",cover,false,default,false,false,exact:false);
            var facts=new RangedAttackRules.RollFacts(request);
            return new CampfireAttackPreview(target,facts.Modifier,facts.ArmorClass,request.DexterityModifier,
                request.Proficient?request.ProficiencyBonus:0,spell?"WIS":"DEX",cover,adjustment.SteadyAim,adjustment.Position,
                facts.Advantage,facts.Disadvantage,reason:visibleThreat?"Enemy within 5 ft":"",
                assessment:SoldierTacticalFeatures.ForAttack(s,c.Actor,target).TacticalAssessmentBonus);
        }

        internal CampfireShotPreview PreviewCampfireShot(Snapshot s,Command c)
        {
            if(c==null||!CampfireShotPreview.IsShot(c))return null;
            var read=ReadRangedAttack(s,c);
            if(!read.HasValue)return null;
            var (target,request,_)=read.Value;
            var facts=new RangedAttackRules.RollFacts(request);
            bool visibleThreat;
            if(CampfireTacticalProfile.IsSelected(s)) {
                if(!PublicRangedFacts(s,c.Actor,request,out visibleThreat))return null;
            } else visibleThreat=facts.Selection==D20Selection.Disadvantage&&request.CloseHostileEligible
                    &&HasCloseHostile(s,s.Actors.Single(x=>x.Id==c.Actor),visibleOnly:true);
            return new CampfireShotPreview(target,facts,visibleThreat);
        }
    }
}
#endif
