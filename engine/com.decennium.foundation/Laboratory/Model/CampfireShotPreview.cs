#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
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
        internal CampfireShotPreview PreviewCampfireShot(Snapshot s,Command c)
        {
            if(!sourceCampfire||!s.InventoryCombat||s.Encounter==null||c.ExpectedRevision!=s.Revision)return null;
            string target=c.Target;
            RangedAttackRequest request;
            if(c.Kind==CommandKind.RespondOverwatch) {
                var offer=PendingOverwatchOffer(s);
                if(!sourceCampfireOverwatch||!CampfireOverwatchProfile.IsSelected(s)||offer==null
                    ||offer.Id!=c.Target||offer.OwnerId!=c.Actor||!TryBuildOverwatchShot(s,offer,out var shot))return null;
                target=offer.TargetId;
                request=shot.Request;
            } else {
                if(AssessRepeatingCrossbowConstraintV1(s,c,out var shot)!=null||!shot.Attack)return null;
                request=shot.AttackFacts;
            }
            if(!request.TargetVisible||!TestOnlyClubAttackPolicy.CanSee(s,c.Actor,target))return null;
            var facts=new RangedAttackRules.RollFacts(request);
            bool visibleThreat=facts.Selection==D20Selection.Disadvantage&&request.CloseHostileEligible
                &&HasCloseHostile(s,s.Actors.Single(x=>x.Id==c.Actor),visibleOnly:true);
            return new CampfireShotPreview(target,facts,visibleThreat);
        }
    }
}
#endif
