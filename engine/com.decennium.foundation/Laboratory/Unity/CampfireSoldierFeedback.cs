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

        internal Command PointerForecastOption {get;private set;}
        private Command heldPreview;
        internal Command ArmedShot
        {
            get{
                if(!IsTargeting||!IsShot(targetingKind.Value)||selected!=CampfireSourceRosterContent.Soldier
                    ||!CampfireCommanderProfile.IsSelected(Snapshot))return null;
                var current=AimCommand();
                // Declaring an opening reserves intent. Only an executable shot needs a forecast.
                return current!=null&&IsShot(current.Kind)?current:null;
            }
        }

        internal void MarkShotPreview(Command option)
        {
            heldPreview=option;
            RefreshAimHint();
        }

        private string ShotPointer(Command option,string caption)=>ShotPointer(option,caption,out _);
        private string ShotPointer(Command option,string caption,out CampfireShotPreview shot)
        {
            PointerForecastOption=null;
            shot=ShotOdds(option);
            if(option?.Kind==CommandKind.DeclareCampfireOpening)return caption+"\nOdds on your turn";
            if(shot==null){
                // A legal shot is not permission to reconstruct a withheld forecast.
                if(option==null||option.Actor!=CampfireSourceRosterContent.Soldier||!IsShot(option.Kind)
                    ||!CampfireCommanderProfile.IsSelected(Snapshot))return caption;
                PointerForecastOption=option;
                return "<b>Odds unavailable</b>\n"+caption;
            }
            PointerForecastOption=option;
            string color=shot.Disadvantage?"#ffb37c":shot.Advantage?"#8be9c4":"#ffe3a7";
            string summary="<color="+color+"><b><size=16>"+OddsSummary(shot)+"</size></b></color>";
            string context=string.IsNullOrEmpty(shot.Reason)?"":"\n"+shot.Reason;
            if(shot.Disadvantage||shot.Advantage)
                context+="\n2d20 · keep "+(shot.Disadvantage?"lower":"higher");
            return summary+"\n"+caption+context;
        }

        private long logRound;
        private VisualElement combatLedger,reviewShield;
        private ScrollView combatScroll;
        private readonly Queue<string> combatEntries=new Queue<string>();

        private void BuildCombatLog(VisualElement menu)
        {
            AddButton(menu,"Combat log    [L]",ToggleCombatLog,"menu-actions").name="menu-combat-log";
            var review=AddButton(panel,"Combat log   [L]",ToggleCombatLog,"review-shortcut");
            review.name="field-combat-log";
            review.tooltip="Review events and Soldier shots without ending your turn.";
            reviewShield=Box(panel,"review-shield","review-shield");
            reviewShield.pickingMode=PickingMode.Position;
            combatLedger=Box(panel,"campfire-journal","hud-surface");
            var header=Box(combatLedger,"log-header","context-header");
            Text(header,"COMBAT LOG","context-title");
            Text(header,"NEWEST FIRST","log-order");
            AddButton(header,"×",CloseCombatLog,"close-context").name="close-combat-log";
            BuildShotTabs();
            combatScroll=new ScrollView(ScrollViewMode.Vertical){name="combat-scroll",
                horizontalScrollerVisibility=ScrollerVisibility.Hidden};
            combatLedger.Add(combatScroll);
            journal=Text(combatScroll,"","journal-lines");
            journal.name="combat-history";
            CloseCombatLog();
        }
        private void CloseCombatLog()
        {
            if(combatLedger==null)return;
            if(CombatLogOpen)closedLogFrame=UnityEngine.Time.frameCount;
            combatLedger.style.display=reviewShield.style.display=DisplayStyle.None;
            panel?.RemoveFromClassList("log-open");
            if(resultPanel!=null&&combatLedger.parent==resultPanel){
                resultPanel.RemoveFromClassList("log-open");
                panel.Add(combatLedger);
            }
        }
        private void ToggleCombatLog()
        {
            if(CombatLogOpen){CloseCombatLog();return;}
            OpenCombatLog(resultPanel!=null&&shotHistory.Count!=0);
        }
        private void ClearCombatLog()
        {
            history.Clear();
            combatEntries.Clear();
            shotHistory.Clear();
            shotScroll?.Clear();
            UpdateShotShortcut();
            PointerForecastOption=null;
            CloseCombatLog();
            if(journal!=null)journal.text="";
        }
        private void RefreshCombatLog()
        {
            if(journal==null)return;
            // The compact feed stays cheap during movement and automatic turns.
            if(CombatLogOpen&&shotsOnly){RefreshShotCards();return;}
            journal.text=CombatLogOpen?string.Join("\n\n",combatEntries.Reverse()):string.Join("\n",history);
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

        private void LogRangedAttack(Snapshot before,Snapshot after,RangedAttackRecord shot,CampfireShotPreview forecast,Command submitted)
        {
            var d=shot.Damage;
            var m=d.Amendment;
            string label=ShotName(m?.AttackKind);
            string formula="";
            if(shot.Attack.Hit){
                formula=(m==null?"Dice":d.Dice.Count+"d"+m.BaseDieSides)+" ["+string.Join(", ",d.Dice)+"]";
                if(m!=null){
                    if(m.DexterityModifier!=0)formula+=" "+SignedRoll(m.DexterityModifier)+" DEX";
                    if(m.AmmunitionModifier!=0)formula+=" "+SignedRoll(m.AmmunitionModifier)+" bolt";
                    if(m.OtherModifier!=0)formula+=" "+SignedRoll(m.OtherModifier)+" stance";
                    if(m.ConcealmentBonus>0)formula+=" +"+m.ConcealmentBonus+" concealment";
                }else formula+=" "+SignedRoll(d.FlatModifier);
                formula+=" = "+d.Total+" piercing";
            }
            string detail="<b>"+Name(shot.AttackerId)+"   ·   "+label+"   →   "+Name(shot.TargetId)+"</b>\n";
            if(shot.AttackerId==CampfireSourceRosterContent.Soldier){
                var entry=RecordShot(before,after,shot,forecast,submitted,label,formula);
                detail+=entry.ChanceLine+"\n"+entry.Roll+(entry.Formula.Length>0?"\n"+entry.Formula:"")+"\n"+entry.Impact;
            }else{
                detail+=RollText(shot.Attack);
                if(shot.Attack.Hit)detail+="\n"+formula+" · "+d.AfterDefense+" dealt";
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
