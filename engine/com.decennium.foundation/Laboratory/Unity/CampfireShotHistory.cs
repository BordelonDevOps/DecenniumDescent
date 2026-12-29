#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        private sealed class ShotEntry
        {
            public long Round,Damage;
            public bool Hit,Critical;
            public string Name,Target,Chance,Mode,Reason,Roll,Formula,Impact,Terms;
            public string ChanceLine=>Chance+(Mode.Length==0?"":" hit · "+Mode)+(Reason.Length==0?"":" · "+Reason);
            public string Result=>Critical?"CRITICAL":Hit?"HIT":"MISS";
        }

        private readonly List<ShotEntry> shotHistory=new List<ShotEntry>();
        private ScrollView shotScroll;
        private Button allTab,shotTab,openingTab,latestShotButton;
        private Label logOrder;
        private bool reviewingOpening;
        private readonly List<string> openingReports=new List<string>();

        // Keep the publicly reported attacks apart from the rolling event feed.
        // They belong to this live session and are never inferred from a save.
        private void RecordOpening(string detail)
        {
            if(logRound==1)openingReports.Add(detail);
        }
        private VisualElement shotStats;
        private Label hitTotal,damageTotal,penaltyTotal,emptyShots;
        private bool shotsOnly;
        private int closedLogFrame=-1;
        public bool CombatLogOpen=>combatLedger!=null&&combatLedger.style.display==DisplayStyle.Flex;

        // Input System and UIDocument may close the sheet before the world or the
        // party controller updates. Consume that frame in either script order.
        internal bool CombatLogOwnsInput=>CombatLogOpen||closedLogFrame==Time.frameCount;
        internal bool HandleCombatLogInput()
        {
            if(closedLogFrame==Time.frameCount)return true;
            var keyboard=Keyboard.current;
            if(CombatLogOpen){
                if(keyboard?.escapeKey.wasPressedThisFrame==true||keyboard?.lKey.wasPressedThisFrame==true
                    ||Mouse.current?.rightButton.wasPressedThisFrame==true)CloseCombatLog();
                return true;
            }
            if(!InputBusy&&keyboard?.lKey.wasPressedThisFrame==true){
                ToggleCombatLog();
                return true;
            }
            return false;
        }

        private void BuildShotTabs()
        {
            var tabs=Box(combatLedger,"log-tabs","log-tabs");
            allTab=AddButton(tabs,"All events",()=>SelectLogPage(false),"log-tab");
            allTab.name="log-all";
            openingTab=AddButton(tabs,"Opening",()=>SelectLogPage(false,true),"log-tab");
            openingTab.name="log-opening";
            openingTab.tooltip="Round one attacks and volleys observed since starting or loading.";
            shotTab=AddButton(tabs,"Soldier shots",()=>SelectLogPage(true),"log-tab");
            shotTab.name="log-shots";
            shotTab.tooltip="Direct shots since starting or loading. Excludes saves and ongoing damage.";
            shotStats=Box(combatLedger,"shot-totals","shot-totals");
            Label Stat(string id,string caption)
            {
                var slot=Box(shotStats,id,"shot-stat");
                var number=Text(slot,"","shot-number");
                Text(slot,caption,"shot-caption");
                return number;
            }
            hitTotal=Stat("hits","HITS / SHOTS");
            damageTotal=Stat("damage","AFTER DEFENSE");
            penaltyTotal=Stat("penalties","DISADVANTAGE");
            shotStats.tooltip="Visible Soldier shots in this session. Damage after defense excludes Bleed and Suppression Fire.";
            emptyShots=Text(combatLedger,"No direct shots since starting or loading this encounter.\nSuppression Fire uses saving throws. See All events.","no-shots");
            shotScroll=new ScrollView(ScrollViewMode.Vertical){name="shot-scroll",horizontalScrollerVisibility=ScrollerVisibility.Hidden};
            combatLedger.Add(shotScroll);
        }

        private void OpenCombatLog(bool shots)
        {
            if(InputBusy||responseActor!=null||AwaitingInterpose||combatLedger==null)return;
            SetMenuVisible(false);
            HideAbilityTooltip();
            ClearWorldPointerHint();
            ClearAbilityAim();
            HoverTarget(null);
            if(resultPanel!=null)resultPanel.Add(combatLedger);
            else{
                // Block the action dock as well as the world while reviewing.
                reviewShield.BringToFront();
                reviewShield.style.display=DisplayStyle.Flex;
            }
            combatLedger.parent.AddToClassList("log-open");
            combatLedger.BringToFront();
            combatLedger.style.display=DisplayStyle.Flex;
            SelectLogPage(shots);
        }

        private void SelectLogPage(bool shots,bool opening=false)
        {
            shotsOnly=shots;
            reviewingOpening=opening;
            logOrder.text=opening?"ROUND 1  ·  IN ORDER":"NEWEST FIRST";
            allTab.EnableInClassList("current-log-tab",!shots&&!opening);
            openingTab.EnableInClassList("current-log-tab",opening);
            shotTab.EnableInClassList("current-log-tab",shots);
            combatScroll.style.display=shots?DisplayStyle.None:DisplayStyle.Flex;
            shotScroll.style.display=shotStats.style.display=shots?DisplayStyle.Flex:DisplayStyle.None;
            emptyShots.style.display=shots&&shotHistory.Count==0?DisplayStyle.Flex:DisplayStyle.None;
            (shots?shotScroll:combatScroll).scrollOffset=Vector2.zero;
            RefreshCombatLog();
        }

        private static string NativeShotKind(Command command)
        {
            switch(command.Kind){
                case CommandKind.AttackRepeatingCrossbow:return "ordinary";
                case CommandKind.SniperShot:return "sniper";
                case CommandKind.WarningShot:return "warning";
                case CommandKind.CoveringFire:return "covering";
                case CommandKind.RespondOverwatch:return command.Combat?.Choice==true?"overwatch":null;
                default:return null;
            }
        }

        private ShotEntry RecordShot(Snapshot before,Snapshot after,RangedAttackRecord attack,CampfireAttackPreview forecast,
            Command submitted,string label,string formula)
        {
            var damage=attack.Damage;
            var roll=attack.Attack;
            bool matched=forecast?.Exact==true&&submitted!=null&&submitted.Actor==attack.AttackerId
                &&forecast.TargetId==attack.TargetId&&submitted.ExpectedRevision==before.Revision
                &&attack.Revision==after.Revision&&damage.Amendment!=null
                &&NativeShotKind(submitted)==damage.Amendment.AttackKind;
            string defense=matched?MatchedDefense(forecast,attack.TargetId,roll):"";
            var prior=before.Lives.Single(x=>x.ActorId==attack.TargetId);
            var current=after.Lives.Single(x=>x.ActorId==attack.TargetId);
            long hpLost=Math.Max(0L,prior.Hp-current.Hp),tempLost=Math.Max(0L,prior.TemporaryHp-current.TemporaryHp);
            long excess=damage.AfterDefense-hpLost-tempLost;
            string impact=damage.AfterDefense+" after defense";
            if(roll.Hit){
                impact+="  ·  "+hpLost+" HP lost";
                if(tempLost>0)impact+="  ·  "+tempLost+" temp HP";
                if(excess>0&&current.Hp==0)impact+="  ·  "+excess+" excess";
            }
            var entry=new ShotEntry{
                Round=logRound,Name=label,Target=Name(attack.TargetId),Hit=roll.Hit,Critical=roll.Critical,
                Chance=matched?forecast.PercentText:"Not captured",
                Mode=!matched?"":forecast.Disadvantage?"Disadvantage":forecast.Advantage?"Advantage":"Normal",
                Reason=matched?forecast.Reason:"",Roll=RollText(roll),Formula=formula,Impact=impact,Damage=damage.AfterDefense,
                Terms=defense==""?"":AttackTerms(forecast)+PositionTag(forecast)+" · "+defense
            };
            shotHistory.Add(entry);
            UpdateShotShortcut();
            return entry;
        }

        private void UpdateShotShortcut()
        {
            if(latestShotButton==null)return;
            var last=shotHistory.LastOrDefault();
            latestShotButton.style.display=last==null?DisplayStyle.None:DisplayStyle.Flex;
            if(last==null)return;
            latestShotButton.text="Shot · "+last.Chance+"   "+last.Result
                +(last.Hit?"  "+last.Damage:"")+"  ›";
            latestShotButton.EnableInClassList("shot-miss",!last.Hit);
            latestShotButton.EnableInClassList("shot-crit",last.Critical);
        }

        private void RefreshShotCards()
        {
            if(shotScroll.contentContainer.childCount==shotHistory.Count&&shotHistory.Count!=0)return;
            emptyShots.style.display=shotHistory.Count==0?DisplayStyle.Flex:DisplayStyle.None;
            hitTotal.text=shotHistory.Count(x=>x.Hit)+" / "+shotHistory.Count;
            damageTotal.text=shotHistory.Sum(x=>x.Damage).ToString();
            penaltyTotal.text=shotHistory.Count(x=>x.Mode=="Disadvantage").ToString();
            for(int i=shotScroll.contentContainer.childCount;i<shotHistory.Count;i++){
                var entry=shotHistory[i];
                var row=new VisualElement{name="shot-"+(i+1)};
                row.AddToClassList("shot-row");
                row.EnableInClassList("shot-miss",!entry.Hit);
                row.EnableInClassList("shot-crit",entry.Critical);
                var header=Box(row,"","shot-heading");
                Text(header,"R"+entry.Round,"shot-round");
                Text(header,entry.Name+"  →  "+entry.Target,"shot-name");
                Text(header,entry.Result,"shot-result");
                var chance=Text(row,entry.ChanceLine,"shot-chance");
                if(entry.Terms!="")Text(row,entry.Terms,"shot-formula");
                chance.EnableInClassList("shot-threat",entry.Mode=="Disadvantage");
                Text(row,entry.Roll,"shot-roll");
                if(entry.Formula.Length>0)Text(row,entry.Formula,"shot-formula");
                Text(row,entry.Impact,"shot-impact");
                shotScroll.contentContainer.Insert(0,row);
            }
        }
    }
}
#endif
