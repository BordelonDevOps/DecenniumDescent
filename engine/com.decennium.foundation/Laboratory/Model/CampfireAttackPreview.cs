#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Pre-roll projection for an admitted player attack. A withheld
    /// forecast carries neither the hidden reason nor a reconstructible total.</summary>
    public sealed class CampfireAttackPreview
    {
        public readonly string TargetId,AbilityLabel,PercentText,Reason;
        public readonly int Modifier,ArmorClass,Ability,Proficiency,Assessment,HitBasisPoints;
        public readonly bool SteadyAim,Advantage,Disadvantage,Exact;
        public readonly CombatCover Cover;
        public readonly CampfirePosition Position;
        public int Other=>Modifier-Ability-Proficiency-Assessment-Position.Bonus;
        public int CoverBonus=>Exact&&!SteadyAim?new CoverResult(Cover).DefenseBonus.GetValueOrDefault():0;

        internal CampfireAttackPreview(CampfireShotPreview legacy)
        {
            TargetId=legacy.TargetId;Exact=true;PercentText=legacy.PercentText;
            HitBasisPoints=legacy.HitBasisPoints;Advantage=legacy.Advantage;
            Disadvantage=legacy.Disadvantage;Reason=legacy.Reason;AbilityLabel="";
        }

        internal CampfireAttackPreview(string target,int modifier,int armorClass,int ability,int proficiency,
            string abilityLabel,CombatCover cover,bool steadyAim,CampfirePosition position,bool advantage,
            bool disadvantage,bool exact=true,string reason="",int assessment=0)
        {
            TargetId=target;Cover=cover;Exact=exact;
            if(!exact){
                HitBasisPoints=-1;PercentText="Odds unavailable";AbilityLabel="";
                Reason="Private combat information";
                return;
            }
            Modifier=modifier;ArmorClass=armorClass;Ability=ability;Proficiency=proficiency;
            AbilityLabel=abilityLabel;SteadyAim=steadyAim;Position=position;Assessment=assessment;
            var mode=PlaytestDice.Selection(advantage?1:0,disadvantage?1:0);
            Advantage=mode==D20Selection.Advantage;Disadvantage=mode==D20Selection.Disadvantage;
            Reason=reason;
            HitBasisPoints=RangedAttackRules.RollFacts.HitBasisPoints(modifier,armorClass,mode);
            PercentText=(HitBasisPoints/100m).ToString("0.##",CultureInfo.InvariantCulture)+"%";
        }
    }

    public sealed partial class CampfireSourceSession
    {
        private readonly Dictionary<Command,CampfireAttackPreview> cachedAttacks=new Dictionary<Command,CampfireAttackPreview>();

        public CampfireAttackPreview PreviewAttack(Command command)
        {
            lock(gate){
                if(command==null||!player.Controls(command.Actor))return null;
                if(cachedAttacks.TryGetValue(command,out var known))return known;
                bool ranged=CampfireShotPreview.IsShot(command)||command.Kind==CommandKind.UseDivineSmite;
                if(!ranged&&command.Kind!=CommandKind.AttackMeleeWeapon
                    &&!(command.Kind==CommandKind.RespondOpportunityAttack&&command.Combat?.Choice==true))return null;
                if(!cachedOptions.TryGetValue(command.Actor,out var options)
                    ||!options.Any(option=>ReferenceEquals(option,command)))return null;
                bool read=simulation.TryReadCurrentV1((Snapshot s,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=>{
                    if(s.Revision!=command.ExpectedRevision)return null;
                    using var scope=ConditionResolutionScope.EnterRead(context,s);
                    if(!CampfireTacticalProfile.IsSelected(s)){
                        if(command.Actor!=CampfireSourceRosterContent.Soldier||!CampfireShotPreview.IsShot(command))return null;
                        var old=policy.PreviewCampfireShot(s,command);
                        return old==null?null:new CampfireAttackPreview(old);
                    }
                    return ranged?policy.PreviewTacticalRanged(s,command)
                        :TestOnlyClubAttackPolicy.PreviewTacticalMelee(s,command);
                },out CampfireAttackPreview preview);
                if(!read)return null;
                cachedAttacks.Add(command,preview);
                return preview;
            }
        }
    }
}
#endif
