#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Linq;
using System.Numerics;

namespace Decennium.Foundation.Laboratory
{
    public readonly struct CampfirePosition
    {
        public readonly bool Prepared,Pincer;
        public int Bonus=>Prepared||Pincer?2:0;
        internal CampfirePosition(bool prepared,bool pincer){Prepared=prepared;Pincer=pincer;}
    }

    // This qualifies a single modifier on an otherwise admitted weapon attack.
    // It does not confer a target, a Sneak Attack, advantage or another action.
    internal static class CampfirePositionRules
    {
        internal static CampfirePosition ForAttack(Snapshot s,Command c,string actor,string target,bool ranged)
            =>!CampfireTacticalProfile.IsSelected(s)?default:new CampfirePosition(
                c!=null&&CampfirePreparedOpening.Qualifies(s,c),Pincer(s,actor,target,ranged));

        // Scale each vector independently by a positive denominator. Opposed iff
        // cos(theta) <= -sqrt(1/2). No roots, rounding or machine-width products.
        internal static bool Opposed(RuleQuantity ax,RuleQuantity ay,RuleQuantity tx,RuleQuantity ty,
            RuleQuantity bx,RuleQuantity by)
        {
            (BigInteger X,BigInteger Y) Vector(RuleQuantity x,RuleQuantity y)
                =>(((BigInteger)x.Numerator*tx.Denominator-(BigInteger)tx.Numerator*x.Denominator)
                        *y.Denominator*ty.Denominator,
                   ((BigInteger)y.Numerator*ty.Denominator-(BigInteger)ty.Numerator*y.Denominator)
                        *x.Denominator*tx.Denominator);
            var a=Vector(ax,ay);var b=Vector(bx,by);
            var dot=a.X*b.X+a.Y*b.Y;
            return dot.Sign<0&&2*dot*dot>=(a.X*a.X+a.Y*a.Y)*(b.X*b.X+b.Y*b.Y);
        }

        private static bool Capable(Snapshot s,string actor)
        {
            var life=s.Lives.Single(x=>x.ActorId==actor);
            if(life.Dead||life.Hp<=0||life.Prone||s.SourceApproach?.Entry?.Actors.Any(x=>
                x.ActorId==actor&&x.Surprised&&x.FirstEndRevision==0)==true)return false;
            var view=TestOnlyClubAttackPolicy.ConditionsFor(s,actor).View();
            return !view.Clauses.Incapacitated&&!view.Has(ConditionKind.Prone)
                &&TestOnlyClubAttackPolicy.PhysicalAttackFailure(s,actor)==null;
        }

        internal static bool Pincer(Snapshot s,string actor,string target,bool ranged)
            =>Qualifies(s,actor,target,ranged,null);

        // A preview can only use contacts and companions visible now. In
        // addition, check both sight lines at the proposed destination without
        // moving a body, rewriting perception, or spending an action.
        internal static bool Potential(Snapshot s,string actor,string target,bool ranged,int x,int y)
            =>CampfireApproachProfile.SupportsAnchor(s,x,y)&&Qualifies(s,actor,target,ranged,
                new ObservationPoint(new RuleQuantity(x),new RuleQuantity(y)));

        private static bool Qualifies(Snapshot s,string actor,string target,bool ranged,ObservationPoint? proposed)
        {
            if(!CampfireTacticalProfile.IsSelected(s)||SoldierTacticalFeatures.IsAlly(s,actor,target)
                ||!ObservationRules.CanSee(s,actor,target))return false;
            var a=proposed??ObservationGeometry.Position(s,actor);
            var t=ObservationGeometry.Position(s,target);
            if(proposed.HasValue&&!ObservationRules.DirectSightAt(s,actor,target,a,t))return false;
            if(CampfireTacticalProfile.Cover(s,a.X,a.Y,t.X,t.Y)==CombatCover.Total)return false;
            if(!proposed.HasValue&&!ObservationGeometry.LineOfEffectClear(s,actor,target))return false;
            bool Reach(ObservationPoint point,long feet)
                =>point.X.Scale(5)<=t.X.Scale(5)+new RuleQuantity(feet)
                    &&t.X.Scale(5)<=point.X.Scale(5)+new RuleQuantity(feet)
                    &&point.Y.Scale(5)<=t.Y.Scale(5)+new RuleQuantity(feet)
                    &&t.Y.Scale(5)<=point.Y.Scale(5)+new RuleQuantity(feet);
            if(!Reach(a,ranged?RepeatingCrossbowShotRules.NormalRangeFeet:5))return false;
            foreach(var ally in s.TacticalAllies.Where(x=>x.Includes(actor)).Select(x=>x.Other(actor))){
                if(ally==target||!ObservationRules.CanSee(s,actor,ally))continue;
                var b=ObservationGeometry.Position(s,ally);
                if(!Opposed(a.X,a.Y,t.X,t.Y,b.X,b.Y))continue;
                if(proposed.HasValue&&!ObservationRules.DirectSightAt(s,actor,ally,a,b))continue;
                if(!Capable(s,ally)||!ObservationRules.CanSee(s,ally,target)
                    ||!ObservationGeometry.LineOfEffectClear(s,ally,target)
                    ||CampfireTacticalProfile.Cover(s,ally,target)==CombatCover.Total)continue;
                if(!(Reach(b,5)&&SourceMeleeWeaponRules.HasReadySource(s,ally))
                    &&(ranged||!Reach(b,RepeatingCrossbowShotRules.NormalRangeFeet)
                        ||!TestOnlySharedWorldPolicy.HasTacticalCrossbow(s,ally)))continue;
                return Capable(s,actor)&&(ranged?TestOnlySharedWorldPolicy.HasTacticalCrossbow(s,actor)
                    :SourceMeleeWeaponRules.HasReadySource(s,actor));
            }
            return false;
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal static bool HasTacticalCrossbow(Snapshot s,string actor)
        {
            var weapon=SourceOverwatchWeapon(s,actor);
            return weapon!=null&&weapon.LoadedBoltLots.Count>0&&RepeatingCrossbowAttackHands(s,actor,weapon)>=2
                &&s.RangedCombatants.Any(x=>x.ActorId==actor)
                &&s.AmmunitionLots.Any(x=>x.Id==weapon.LoadedBoltLots[0]&&x.OwnerId==actor&&x.CustodianId==actor
                    &&x.ProfileId==SoldierSniperShotRules.Standard);
        }
    }
}
#endif
