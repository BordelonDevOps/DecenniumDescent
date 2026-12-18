#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        // Do not reconstruct the attack in Unity. The session binds an admitted
        // command to this revision and shares its calculation with resolution.
        private CampfireShotPreview ShotOdds(Command option)
        {
            if(option==null||option.Actor!=CampfireSourceRosterContent.Soldier)return null;
            if(!IsShot(option.Kind)&&!(option.Kind==CommandKind.RespondOverwatch&&option.Combat.Choice))return null;
            return session.PreviewShot(option);
        }

        private static string OddsSummary(CampfireShotPreview shot)
            =>shot.PercentText+" hit · "+(shot.Disadvantage?"Disadvantage":shot.Advantage?"Advantage":"Normal");

        private string ShotChoiceLabel(Command option)
        {
            var label=CommandLabel(option,presentation);
            var shot=ShotOdds(option);
            if(shot==null)return label;
            if(option.Kind==CommandKind.RespondOverwatch)label="Fire at "+Name(shot.TargetId);
            return label+"\n"+OddsSummary(shot);
        }

        private string ShotPointer(Command option,string caption)
        {
            if(option?.Kind==CommandKind.DeclareCampfireOpening)return caption+"\nOdds on your turn";
            var shot=ShotOdds(option);
            if(shot==null)return caption;
            string color=shot.Disadvantage?"#ffb37c":shot.Advantage?"#8be9c4":"#ffe3a7";
            string summary="<color="+color+"><b>"+OddsSummary(shot)+"</b></color>";
            string context=string.IsNullOrEmpty(shot.Reason)?"":"\n"+shot.Reason;
            if(shot.Disadvantage&&!string.IsNullOrEmpty(shot.Reason)){
                if(options.Any(c=>c.Kind==CommandKind.TacticalStep))context+=" · Move clear";
                else if(options.Any(c=>c.Kind==CommandKind.TacticalRepositionStep))context+=" · Reposition";
                else if(option.Kind==CommandKind.AttackRepeatingCrossbow&&options.Any(c=>c.Kind==CommandKind.ActivateTacticalReposition))
                    context+=" · Check Reposition";
            }
            return summary+"\n"+caption+context;
        }

        private long logRound;
        private VisualElement combatLedger;
        private ScrollView combatScroll;
        private readonly Queue<string> combatEntries=new Queue<string>();

        private void BuildCombatLog(VisualElement menu)
        {
            AddButton(menu,"Combat log",ToggleCombatLog,"menu-actions").name="menu-combat-log";
            combatLedger=Box(panel,"campfire-journal","hud-surface");
            var header=Box(combatLedger,"log-header","context-header");
            Text(header,"COMBAT LOG   /   NEWEST FIRST","context-title");
            AddButton(header,"×",CloseCombatLog,"close-context").name="close-combat-log";
            combatScroll=new ScrollView(ScrollViewMode.Vertical){name="combat-scroll",
                horizontalScrollerVisibility=ScrollerVisibility.Hidden};
            combatLedger.Add(combatScroll);
            journal=Text(combatScroll,"","journal-lines");
            journal.name="combat-history";
            CloseCombatLog();
        }
        private void CloseCombatLog()
        {
            if(combatLedger!=null)combatLedger.style.display=DisplayStyle.None;
        }
        private void ToggleCombatLog()
        {
            if(combatLedger.style.display==DisplayStyle.Flex){CloseCombatLog();return;}
            SetMenuVisible(false);
            HideAbilityTooltip();
            combatLedger.BringToFront();
            combatLedger.style.display=DisplayStyle.Flex;
            combatScroll.scrollOffset=UnityEngine.Vector2.zero;
            RefreshCombatLog();
        }
        private void ClearCombatLog()
        {
            history.Clear();
            combatEntries.Clear();
            CloseCombatLog();
            if(journal!=null)journal.text="";
        }
        private void RefreshCombatLog()
        {
            if(journal==null)return;
            // The compact feed stays cheap during movement and automatic turns.
            bool open=combatLedger.style.display==DisplayStyle.Flex;
            journal.text=open?string.Join("\n\n",combatEntries.Reverse()):string.Join("\n",history);
        }
        private void Log(string text)=>Log(text,text);
        private void Log(string compact,string detail)
        {
            if(string.IsNullOrWhiteSpace(compact))return;
            history.Enqueue(compact);
            while(history.Count>5)history.Dequeue();
            long round=logRound;
            combatEntries.Enqueue((round>0?"<color=#d6b677>R"+round+"</color>    ":"")+detail);
            while(combatEntries.Count>320)combatEntries.Dequeue();
            RefreshCombatLog();
            RefreshFieldJournal();
        }

        private static string SignedRoll(int value)=>value.ToString("+0;-0;+0");
        private static string RollText(CombatAttackRoll roll)
        {
            string dice=roll.Second==0?roll.First.ToString():roll.First+", "+roll.Second+"   →   "+roll.Selected;
            string outcome=roll.Critical?"CRITICAL":roll.Hit?"HIT":"MISS";
            return "d20   "+dice+" "+SignedRoll(roll.Modifier)+" = "+(roll.Selected+roll.Modifier)
                +"   <color="+(roll.Critical?"#ff9d54":roll.Hit?"#8fe3c1":"#ffaf92")+">"+outcome+"</color>";
        }
        private static string ShotName(string kind)
        {
            switch(kind){
                case "ordinary":return "Crossbow";
                case "sniper":return "Sniper Shot";
                case "covering":return "Covering Fire";
                case "warning":return "Warning Shot";
                case "overwatch":return "Overwatch";
                default:return "Ranged attack";
            }
        }
        private static string RollFeed(string label,CombatAttackRoll roll,long damage)
        {
            string dice=roll.Second>0?roll.First+"/"+roll.Second+"→"+roll.Selected:roll.Selected.ToString();
            return label+" · "+dice+SignedRoll(roll.Modifier)+" · "+(roll.Critical?"Crit ":roll.Hit?"Hit ":"Miss")+(roll.Hit?damage.ToString():"");
        }

        private void LogRangedAttack(RangedAttackRecord shot)
        {
            var d=shot.Damage;
            var m=d.Amendment;
            string label=ShotName(m?.AttackKind);
            string detail="<b>"+Name(shot.AttackerId)+"   ·   "+label+"   →   "+Name(shot.TargetId)+"</b>\n"+RollText(shot.Attack);
            if(shot.Attack.Hit){
                detail+="\n"+(m==null?"Dice":d.Dice.Count+"d"+m.BaseDieSides)+" ["+string.Join(", ",d.Dice)+"]";
                if(m!=null){
                    if(m.DexterityModifier!=0)detail+=" "+SignedRoll(m.DexterityModifier)+" DEX";
                    if(m.AmmunitionModifier!=0)detail+=" "+SignedRoll(m.AmmunitionModifier)+" bolt";
                    if(m.OtherModifier!=0)detail+=" "+SignedRoll(m.OtherModifier)+" stance";
                    if(m.ConcealmentBonus>0)detail+=" +"+m.ConcealmentBonus+" concealment";
                }else detail+=" "+SignedRoll(d.FlatModifier);
                detail+=" = "+d.Total+" piercing";
                if(d.AfterDefense!=d.Total)detail+=" · "+d.AfterDefense+" dealt";
            }
            Log(RollFeed(label,shot.Attack,d.AfterDefense),detail);
        }
        private void LogMeleeAttack(MeleeAttackRecord hit,bool backstab)
        {
            string text=backstab?"Backstab · Sneak Attack on "+Name(hit.TargetId)
                :Name(hit.AttackerId)+" strikes "+Name(hit.TargetId)+(hit.Attack.Hit?" · hit":" · miss");
            string detail="<b>"+text+"</b>\n"+RollText(hit.Attack);
            if(hit.Attack.Hit){
                var damage=hit.Damage;
                detail+="\nDamage dice ["+string.Join(", ",damage.Dice)+"]";
                if(damage.Provenance!=null)detail+=" "+SignedRoll(damage.Provenance.Source.DamageModifier);
                if(damage.Smite!=null)detail+=" + Smite ["+string.Join(", ",damage.Smite.Dice)+"]";
                detail+=" · "+damage.Total+" damage";
            }
            Log(text,detail);
        }
    }
}
#endif
