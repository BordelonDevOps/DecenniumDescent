#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Linq;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        private Button soldierReloadButton;
        private Label soldierReadinessHint;
        private Label soldierDefense;

        private void BuildSoldierDefense(VisualElement header)
        {
            soldierDefense=Text(header,"","soldier-defense");
            soldierDefense.name="soldier-defense";
            soldierDefense.pickingMode=PickingMode.Ignore;
            soldierDefense.style.display=DisplayStyle.None;
            soldierDefense.style.fontSize=12;
            soldierDefense.style.marginTop=3;
            soldierDefense.style.whiteSpace=WhiteSpace.Normal;
        }

        private void RefreshSoldierDefense(Snapshot s)
        {
            soldierDefense.style.display=DisplayStyle.None;
            const string soldier=CampfireSourceRosterContent.Soldier;
            if(!CampfireSentinelProfile.IsSelected(s)||selected!=soldier||!s.InventoryCombat||s.Encounter==null)return;
            s=VitalsFor(s,soldier);
            if(!s.Lives.Any(l=>l.ActorId==soldier&&!l.Dead&&l.Hp>0))return;
            var bow=s.RepeatingCrossbows.SingleOrDefault(w=>w.Id==CampfireSourceRosterContent.SoldierWeaponId&&w.HeldBy==soldier);
            // The journal retains prior turns. Match the native CurrentOverwatchInterval lookup.
            var interval=s.OverwatchIntervals.Where(i=>i.ActorId==soldier)
                .OrderByDescending(i=>i.LastRegularStart).FirstOrDefault();
            bool zone=interval!=null&&s.OverwatchDesignations.Any(z=>z.OwnerId==soldier
                &&z.Status==OverwatchDesignationStatus.Active&&z.LastRegularStart==interval.LastRegularStart);
            bool pending=s.OverwatchOffers.Any(o=>o.OwnerId==soldier&&o.Status==OverwatchOfferStatus.Pending);
            string watch=pending?"Overwatch trigger":interval?.ShotStatus==OverwatchShotStatus.Spent?"Overwatch fired"
                :interval?.ShotStatus==OverwatchShotStatus.Forfeited?"Overwatch forfeited":zone?"Overwatch set":"Overwatch off";
            bool unspent=s.TacticalActors.Any(t=>t.ActorId==soldier&&t.ReactionAvailable)
                &&s.WorldIntervals.Any(i=>i.ActorId==soldier&&i.ReactionAvailable);
            bool close=CampfirePartyGuide.SoldierHasVisibleNeighbor(s);
            bool focused=TestOnlyClubAttackPolicy.ActiveStance(s,soldier)?.Kind==CombatStance.Focused;
            string status=close?"Enemy within 5 ft":focused?"Reaction locked":!unspent?"Reaction spent"
                :bow?.LoadedBoltLots.Count==0?"Magazine empty":"Reaction unspent";
            string gear=bow==null?"Crossbow not held":bow.GripHands+"H crossbow";
            bool shield=s.PortableEquipment.Any(x=>x.CustodianId==soldier&&x.ParentId==""&&x.Placement==PortablePlacement.Worn
                &&x.ProfileId=="armor-and-shields.shield");
            soldierDefense.text="Soldier  ·  AC "+CampfirePartyGuide.SoldierArmorClass(s)+"  ·  "+gear+(shield?"  ·  Shield":"  ·  No shield")
                +"\n"+watch+"  ·  "+status;
            soldierDefense.style.color=close?new UnityEngine.Color(1f,.7f,.43f)
                :pending?new UnityEngine.Color(.59f,1f,.85f):new UnityEngine.Color(.85f,.86f,.83f);
            soldierDefense.style.display=DisplayStyle.Flex;
        }

        private void ShowSoldierTechnique(CommandKind kind)
        {
            switch(kind){
                case CommandKind.CoveringFire:
                    tooltipBody.text="Deal normal damage on hit. The target takes −2 on its next attack against another party member before your next turn.";
                    break;
                case CommandKind.WarningShot:
                    tooltipBody.text="On hit, put the target at disadvantage on its next attack through its next turn. No Dexterity bonus to damage.";
                    break;
                case CommandKind.TacticalAssessment:
                    tooltipBody.text="Read the enemy’s armor and cover. Give one ally +1 to their next attack against that enemy.";
                    break;
                case CommandKind.SuppressionFire:
                    tooltipBody.text="Catch up to three enemies in a 15 ft square. A failed Dexterity save slows them by 10 ft. A success halves damage and avoids the slow.";
                    break;
                case CommandKind.ActivateTacticalReposition:
                    tooltipBody.text="Move up to half Speed without provoking opportunity attacks. Use Reposition steps instead of ordinary movement.";
                    tooltipTarget.text="Bonus Action · Recharge 2";
                    break;
                case CommandKind.DesignateOverwatch:
                    tooltipBody.text="Watch a 15 ft square for movement, attacks against allies or an enemy revealing itself. Fire once or forfeit this watch.";
                    break;
            }
        }


        private void BuildSoldierReadiness(VisualElement summary,VisualElement resources)
        {
            soldierReadinessHint=Text(resources,"","soldier-readiness-hint");
            soldierReadinessHint.name="soldier-readiness-hint";
            soldierReloadButton=AddButton(summary,"Reload",()=>ActivateSoldierReload(CommandSource.Hud),"soldier-reload-button");
            soldierReloadButton.name="soldier-reload-button";
            soldierReloadButton.tooltip="Inspect the magazine and available reload preparation.";
            soldierReadinessHint.style.display=DisplayStyle.None;
            soldierReloadButton.style.display=DisplayStyle.None;
        }

        private RepeatingCrossbowRecord SelectedCrossbow()=>presentation?.RepeatingCrossbows.SingleOrDefault(x=>x.OwnerId==selected);
        private int SoldierCapacity(RepeatingCrossbowRecord weapon)=>CampfireTenShotProfile.Capacity(presentation,weapon);
        private string SoldierMagazine(RepeatingCrossbowRecord weapon)=>weapon.LoadedBoltLots.Count+"/"+SoldierCapacity(weapon);
        private bool SoldierFull(RepeatingCrossbowRecord weapon)=>weapon!=null&&weapon.LoadedBoltLots.Count==SoldierCapacity(weapon);
        private int SoldierReserveBolts()=>presentation.AmmunitionLots.Where(x=>x.OwnerId==selected&&x.CustodianId==selected&&x.Accessible).Sum(x=>x.AvailableQuantity);
        private CampfireActionCard SoldierReloadCard()=>session.ActionCards(selected).FirstOrDefault(x=>x.Kind==CommandKind.ReloadRepeatingCrossbow);
        private string SoldierReloadStatus(RepeatingCrossbowRecord weapon,CampfireActionCard card)
        {
            if(SoldierFull(weapon))return "Magazine full · no reload needed.";
            if(card?.Available==true)return "Ready to reload · "+SoldierSetupCost(card.AvailableCommands[0]);
            string reason=card?.BlockedReason??"No reload option is available.";
            if(IsPreparing&&presentation.SourceApproach.PendingActivity!=null)return PreparationPlaybackActive?"Preparation in progress · you can pause or cancel.":"Preparation paused · resume when ready.";
            if(IsPreparing&&card?.NativeReason=="ActivityMustBeginAtOwnStart")return "Ready the Soldier for the next preparation action.";
            if(card!=null&&string.IsNullOrEmpty(card.NativeReason)
                &&presentation.Encounter?.CurrentActor==selected&&!presentation.Lives.Single(x=>x.ActorId==selected).Dead) {
                if(SoldierReserveBolts()==0)return "No accessible reserve bolts.";
            }
            if(card?.NativeReason=="LoadingHandRequired") {
                bool worn=presentation.PortableEquipment.Any(x=>x.CustodianId==selected&&x.ProfileId=="armor-and-shields.shield"&&x.Placement==PortablePlacement.Worn);
                return worn?"Loading hand blocked · shield worn.":"Free the loading hand before reloading.";
            }
            return reason;
        }

        private string SoldierReloadGuidance()
        {
            bool worn=presentation.PortableEquipment.Any(x=>x.CustodianId==selected&&x.ProfileId=="armor-and-shields.shield"&&x.Placement==PortablePlacement.Worn);
            bool held=presentation.PortableEquipment.Any(x=>x.CustodianId==selected&&x.ProfileId=="armor-and-shields.shield"&&x.Placement==PortablePlacement.Carried&&x.HeldHands>0);
            if(CampfireTenShotProfile.IsSelected(presentation)&&SoldierReserveBolts()==0)return "No accessible reserve bolts.";
            if(SoldierFull(SelectedCrossbow()))return "Keep your reserve bolts for later reloads.";
            if(CampfireTenShotProfile.IsSelected(presentation))return "Two-handed crossbow · Reload up to 5 bolts for 1 Action.";
            return worn?"Remove the shield, then drop it to free your loading hand. Reload from your reserve bolts."
                :held?"Drop the held shield to free your loading hand, then reload from your reserve bolts."
                :"Reload requires a free loading hand and reserve bolts.";
        }

        private void RefreshSoldierReadiness()
        {
            if(soldierReloadButton==null)return;
            var weapon=SelectedCrossbow();bool visible=selected==CampfireSourceRosterContent.Soldier&&weapon!=null;
            panel.EnableInClassList("soldier-selected",visible);
            resourceDetails.style.display=string.IsNullOrEmpty(resourceDetails.text)?DisplayStyle.None:DisplayStyle.Flex;
            soldierReloadButton.style.display=visible?DisplayStyle.Flex:DisplayStyle.None;
            soldierReadinessHint.style.display=visible?DisplayStyle.Flex:DisplayStyle.None;
            if(!visible)return;
            string ammunition="Crossbow "+SoldierMagazine(weapon)+" · "+SoldierReserveBolts()+" reserve";
            bool full=SoldierFull(weapon);
            string state=full?"Loaded":weapon.LoadedBoltLots.Count>0?"Bolts":"Reload";
            soldierReloadButton.text=state+" · "+SoldierMagazine(weapon);
            soldierReloadButton.EnableInClassList("magazine-loaded",full);
            var card=SoldierReloadCard();string status=SoldierReloadStatus(weapon,card);
            soldierReadinessHint.text=SoldierReserveBolts()+" reserve";
            soldierReadinessHint.tooltip=ammunition+"\n"+status+"\n"+SoldierReloadGuidance();
            soldierReloadButton.EnableInClassList("reload-ready",card?.Available==true);
            soldierReloadButton.tooltip=ammunition+"\n"+status+"\n"+SoldierReloadGuidance();
        }

        private string SoldierSetupCost(Command command)
        {
            if(IsPreparing)return command.Kind==CommandKind.ReloadRepeatingCrossbow||command.Kind==CommandKind.DoffPortableShield?"1 Action · 6 seconds":"1 second";
            if(command.Kind==CommandKind.ReloadRepeatingCrossbow||command.Kind==CommandKind.DoffPortableShield)return "1 Action";
            var interval=presentation.WorldIntervals.SingleOrDefault(x=>x.ActorId==selected);
            return interval!=null&&interval.Interactions>0?"1 interaction + 1 Action":"1 interaction";
        }

        private void ActivateSoldierReload(CommandSource source)
        {
            RememberAbilityAnchor(CommandKind.ReloadRepeatingCrossbow);
            if(SoldierFull(SelectedCrossbow())){
                SetPresentationHint("Magazine full · no reload needed.");return;
            }
            var reloads=options.Where(c=>c.Kind==CommandKind.ReloadRepeatingCrossbow).ToArray();
            // A partially loaded counter is also an inspection affordance.
            // Confirm the price before it can consume the attacker's Action.
            if(reloads.Length==1&&(!CampfireTenShotProfile.IsSelected(presentation)||SelectedCrossbow()?.LoadedBoltLots.Count==0)){
                ExecuteCurrentOption(reloads[0],source);return;
            }
            ShowSoldierReloadSetup();
        }

        private void RefreshSoldierSetup()
        {
            if(IsPreparing&&responseActor==null&&presentation.SourceApproach.Phase!=CampfireApproachPhase.InitiativeChoice)
                ShowSoldierReloadSetup();
        }

        private void ShowSoldierReloadSetup()
        {
            if(panel==null||presentation==null||selected!=CampfireSourceRosterContent.Soldier)return;
            var weapon=SelectedCrossbow();if(weapon==null)return;
            CancelNavigation();SetMenuVisible(false);HideAbilityTooltip();
            RememberHudAnchor(soldierReloadButton);ShowContext("Crossbow · Reload & setup");actions.Clear();
            Text(actions,SoldierMagazine(weapon)+" loaded · "+SoldierReserveBolts()+" reserve bolts","soldier-setup-ammo");
            var card=SoldierReloadCard();Text(actions,SoldierReloadStatus(weapon,card),"soldier-setup-status");
            Text(actions,SoldierReloadGuidance(),"soldier-setup-guidance");
            string[] shields=presentation.PortableEquipment.Where(x=>x.CustodianId==selected&&x.ProfileId=="armor-and-shields.shield").Select(x=>x.Id).ToArray();
            var choices=options.Where(c=>c.Kind==CommandKind.ReloadRepeatingCrossbow
                ||c.Kind==CommandKind.DoffPortableShield&&shields.Contains(c.Target)
                ||c.Kind==CommandKind.HandlePortableEquipment&&shields.Contains(c.Target)&&c.Inventory?.Handling==HandlingKind.Drop).ToArray();
            foreach(var command in choices){
                var current=command;string label=command.Kind==CommandKind.ReloadRepeatingCrossbow?"Reload "+command.Ranged.Amount+" bolts"
                    :command.Kind==CommandKind.DoffPortableShield?"Remove shield":"Drop held shield";
                var button=AddButton(actions,label+" · "+SoldierSetupCost(command),()=>ExecuteFromHud(current,RefreshSoldierSetup),"command-action");
                button.name="soldier-setup-"+command.Kind;
            }
            var progress=options.FirstOrDefault(c=>c.Kind==CommandKind.AdvanceClock);
            if(IsPreparing&&progress!=null){
                if(presentation.SourceApproach.PendingActivity!=null){
                    if(!PreparationPlaybackActive)AddButton(actions,"Resume preparation",()=>{ResumePreparationPlayback();ShowSoldierReloadSetup();},"command-action").name="soldier-setup-progress";
                }else AddButton(actions,"Wait for next action",()=>ExecuteFromHud(progress,RefreshSoldierSetup),"command-action").name="soldier-setup-progress";
            }
            foreach(var button in abilityButtons)button.Value.EnableInClassList("ability-selected",button.Key==CommandKind.ReloadRepeatingCrossbow);
            actions.scrollOffset=UnityEngine.Vector2.zero;
        }
    }
}
#endif
