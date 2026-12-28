#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static Command WardOption(Snapshot s,CommandKind kind,string target,int x=0)
            =>new Command("ward."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."+kind+"."+target+"."+x.ToString(CultureInfo.InvariantCulture),
                WardCaster,s.Revision,kind,target,x);

        private static Command ResumeWardStrike(Snapshot s)
        {
            var w=s.SourceWard;
            var source=CommandHistory.Read(s.Receipts.Single(r=>r.Revision==w.PendingRevision));
            return new Command("ward.resume."+s.Revision.ToString(CultureInfo.InvariantCulture),source.Actor,
                s.Revision,source.Kind,source.Target,combat:source.Combat);
        }

        private static IEnumerable<Command> DiscoverWard(Snapshot s,string actor)
        {
            var w=s.SourceWard;
            if(w.PendingRevision>0){
                if(w.ShieldPending&&actor==WardCaster){
                    yield return WardOption(s,CommandKind.CastShield,w.PendingTarget);
                    yield return WardOption(s,CommandKind.DeclineShield,w.PendingTarget);
                }else if(!w.ShieldPending&&actor==w.PendingAttacker)yield return ResumeWardStrike(s);
                yield break;
            }
            if(actor!=WardCaster||s.Encounter?.CurrentActor!=actor||PendingCalendarChoice(s))yield break;
            if(w.SanctuaryTarget!="")yield return WardOption(s,CommandKind.EndSanctuary,actor);
            foreach(string target in CampfireSourceScenario.Party){
                yield return WardOption(s,CommandKind.CastArcaneWard,target);
                yield return WardOption(s,CommandKind.CastSanctuary,target);
                if(TestOnlyClubAttackPolicy.ActiveStance(s,actor)?.Kind==CombatStance.Focused)
                    yield return WardOption(s,CommandKind.CastSanctuary,target,1);
                yield return WardOption(s,CommandKind.CastSpareTheDying,target);
            }
        }

        private static bool WardAttack(Command c)=>CampfireApproachProfile.Enemies.Contains(c.Actor)
            &&(c.Kind==CommandKind.AttackCreatureFeature||c.Kind==CommandKind.RespondOpportunityAttack&&c.Combat?.Choice==true);

        private static NativeCommandConstraintV1 WardWindowConstraint(Snapshot s,Command c)
        {
            var w=s.SourceWard;
            if(w.ShieldPending)
                return CampfireWardProfile.IsResponse(c.Kind)&&c.Actor==WardCaster&&c.Target==w.PendingTarget
                    ?null:WardFailure("ShieldResponsePending");
            if(CampfireWardProfile.IsResponse(c.Kind))return WardFailure("NoShieldTrigger");
            if(w.PendingRevision!=0){
                var expected=ResumeWardStrike(s);
                return expected.Id==c.Id&&expected.Fingerprint==c.Fingerprint?null:WardFailure("IncomingAttackPending");
            }
            if(w.SanctuaryTarget!=""&&WardAttack(c)&&SanctuaryAttackTarget(s,c)==w.SanctuaryTarget
                &&w.Blocked.Contains(c.Actor)&&w.Intervals[c.Actor]==Interval(s,c.Actor).LastStart)
                return WardFailure("SanctuaryTargetProhibitedThisInterval");
            return null;
        }

        private static void RecordWardRoll(Snapshot s,string actor,long damage,int dc,int modifier,int roll,bool passed)
        {
            var w=s.SourceWard;
            w.SaveRevision=s.Revision+1;w.SaveActor=actor;w.SaveDamage=damage;
            w.SaveDc=dc;w.SaveModifier=modifier;w.SaveRoll=roll;w.SavePassed=passed;
        }

        private NativeResolutionFailureV1 OpenWardWindow(Snapshot s,Command c,out bool held)
        {
            held=false;
            var w=s.SourceWard;
            if(w.PendingRevision!=0){
                // The outer admission required the exact original combat payload.
                w.ClearAttack();
                return null;
            }
            if(!WardAttack(c))return null;
            string target=SanctuaryAttackTarget(s,c);
            if(!CampfireApproachProfile.Party.Contains(target))return null;
            var shield=WardOption(s,CommandKind.CastShield,target);
            bool offer=WardConstraint(s,shield)==null;
            if(!offer&&w.SanctuaryTarget!=target)return null;
            var failure=c.Kind==CommandKind.AttackCreatureFeature?MeleeInitialConstraintV1(s,c):ReactionInitialConstraintV1(s,c);
            if(failure!=null)return failure;
            long interval=Interval(s,c.Actor).LastStart;
            if(w.SanctuaryTarget==target&&(!w.Intervals.TryGetValue(c.Actor,out long prior)||prior!=interval)){
                int modifier=ActorNumericFacts.ForActor(s,c.Actor).AbilityModifier(CharacterAbility.Wisdom)
                    +CharacterAdvancementRules.SaveProficiencyBonus(s,c.Actor,"WIS")+ExpeditionStrainRules.Current(s,c.Actor).SavingThrowModifier;
                var roll=PlaytestDice.RollD20(s.RandomState);
                bool passed=roll.Natural+modifier>=w.SanctuaryDc;
                s.RandomState=roll.NextRandomState;
                RecordWardRoll(s,c.Actor,0,w.SanctuaryDc,modifier,roll.Natural,passed);
                w.Intervals[c.Actor]=interval;
                w.Blocked.Remove(c.Actor);
                if(!passed){
                    // The failed target is excluded from fresh authoritative options.
                    // A regular action remains unspent. A provoker cannot be redirected.
                    w.Blocked.Add(c.Actor);held=true;
                    return null;
                }
            }
            if(offer){
                held=true;w.ShieldPending=true;w.PendingRevision=s.Revision+1;
                w.PendingTarget=target;w.PendingAttacker=c.Actor;
            }
            return null;
        }
    }
}
#endif
