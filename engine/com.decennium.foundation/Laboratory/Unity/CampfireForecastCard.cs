#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        private readonly Dictionary<string,CampfireAttackPreview> meleeForecasts=new Dictionary<string,CampfireAttackPreview>();

        private static string PositionTag(CampfireAttackPreview f)
            =>f.Position.Prepared?" · Prepared +2":f.Position.Pincer?" · Pincer +2":"";

        private static string Protection(CombatCover cover)
        {
            switch(cover){
                case CombatCover.Half:return "Half cover";
                case CombatCover.ThreeQuarters:return "Three-quarter cover";
                case CombatCover.Total:return "Total cover";
                default:return "Exposed";
            }
        }

        private static string AttackTerms(CampfireAttackPreview f)
        {
            string terms=f.AbilityLabel+" "+SignedRoll(f.Ability);
            if(f.Proficiency!=0)terms+="   Prof "+SignedRoll(f.Proficiency);
            if(f.Other!=0)terms+="   Other "+SignedRoll(f.Other);
            if(f.Assessment!=0)terms+="   Assessment "+SignedRoll(f.Assessment);
            return terms;
        }

        private static string DefenseTerms(CampfireAttackPreview f)
            =>Protection(f.Cover)+(f.SteadyAim?" · Steady Aim":f.CoverBonus>0?" "+SignedRoll(f.CoverBonus):"")+"   AC "+f.ArmorClass;

        private static string ForecastCard(CampfireAttackPreview f,string caption)
        {
            string color=f.Disadvantage?"#ffac79":f.Advantage?"#97eed1":"#ffe1a0";
            string mode=f.Advantage?"Advantage":f.Disadvantage?"Disadvantage":"Hit chance";
            string roll="<color="+color+"><size=21><b>"+f.PercentText+"</b></size>   "+mode+"</color>";
            string flag=f.Position.Prepared&&f.Position.Pincer?"Prepared + Pincer   +2 cap"
                :f.Position.Prepared?"Prepared opening   +2":f.Position.Pincer?"Coordinated pincer   +2":"";
            string tag=flag==""?"":"\n<color=#94f0ca><b>"+flag+"</b></color>";
            return caption+"\n"+roll+tag+"\n"+AttackTerms(f)+"   <b>Roll "+SignedRoll(f.Modifier)
                +"</b>\n"+DefenseTerms(f)+(string.IsNullOrEmpty(f.Reason)?"":"\n<color=#ffbf96>"+f.Reason+"</color>");
        }

        // A settled roll alone is not permission to reconstruct a hidden defense.
        // Only a matching public preview can supply AC and a numeric miss margin.
        private static string MatchedDefense(CampfireAttackPreview f,string target,CombatAttackRoll roll)
        {
            if(f?.Exact!=true||f.TargetId!=target||string.IsNullOrEmpty(f.AbilityLabel)||roll.Modifier!=f.Modifier
                ||roll.ArmorClass!=f.ArmorClass)return "";
            var gap=f.ArmorClass-(roll.Selected+roll.Modifier);
            return DefenseTerms(f)+(!roll.Hit&&roll.Selected!=1&&gap>0?" · short by "+gap:"");
        }

        private static string ForecastRecord(CampfireAttackPreview f,string target,CombatAttackRoll roll)
        {
            string defense=MatchedDefense(f,target,roll);
            return defense==""?"":"\n"+OddsSummary(f)+PositionTag(f)+"\n"+AttackTerms(f)+"  ·  "+defense;
        }

        // Keep the pre-commit projection only for the corresponding attack.
        // Merciful Smite may not produce a melee record until a later decision.
        private void RememberAttackForecast(Snapshot after,CampfireAttackPreview f,Command submitted)
        {
            if(f?.Exact!=true||submitted==null||(submitted.Kind!=CommandKind.AttackMeleeWeapon
                &&submitted.Kind!=CommandKind.RespondOpportunityAttack))return;
            var offer=after.SourceSmite?.PendingHit;
            if(offer!=null&&offer.Revision==after.Revision&&offer.CommandId==submitted.Id
                &&offer.ActorId==submitted.Actor&&offer.TargetId==f.TargetId)meleeForecasts[offer.AttackId]=f;
            else {
                var hit=after.MeleeAttacks.LastOrDefault(x=>x.Revision==after.Revision
                    &&x.AttackerId==submitted.Actor&&x.TargetId==f.TargetId);
                if(hit!=null)meleeForecasts[hit.Id]=f;
            }
        }

        private void RecordSpellAttack(Snapshot after,CampfireAttackPreview f,Command c)
        {
            if(!CampfireTacticalProfile.IsSelected(after)||c?.Kind!=CommandKind.UseDivineSmite)return;
            var use=after.SourceDivineSmite.Uses.LastOrDefault(x=>x.Revision==after.Revision
                &&x.CommandId==c.Id&&x.ActorId==c.Actor&&x.TargetId==c.Target);
            if(use==null||!CampfireTacticalWorld.CanDisplayActor(after,use.TargetId))return;
            var d=use.Damage;
            string detail="<b>Cleric · Divine Smite → "+Name(use.TargetId)+"</b>\n"+RollText(use.Attack)
                +ForecastRecord(f,use.TargetId,use.Attack);
            if(d!=null)detail+="\nRadiant ["+string.Join(", ",d.Dice)+"] "+SignedRoll(d.Modifier)+" = "+d.Raw+" · "+d.Total+" dealt";
            RecordOpening(detail);
            Log(RollFeed("Divine Smite",use.Attack,d?.Total??0),detail);
        }
    }
}
#endif
