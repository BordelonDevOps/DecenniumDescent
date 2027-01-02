#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        // These flags are player intent, scoped to one HUD session. Inventory, cost,
        // time and coating effects always come from the published simulation.
        private const string PoisonThief=CampfireSourceRosterContent.Thief;
        private VisualElement poisonTray;
        private Label poisonStatus;
        private CampfireSourceSession poisonOwner;
        private bool skippedWatch,carryDoses,showDoses,watchOffered;
        private bool WatchDecision=>watchOffered&&!skippedWatch;
        private bool ChoosingDoses=>showDoses&&IsPreparing&&presentation.SourceApproach.PendingActivity==null;
        private bool UnusedFirstBatch=>IsPreparing&&!carryDoses&&!CampfireInfiltrationProfile.IsSelected(presentation)
            &&presentation.SourcePoison.Doses.Count>0
            &&presentation.SourcePoison.Coatings.Count==0;

        private Label thiefPlan;

        private void BuildThiefPlan(VisualElement header)
        {
            thiefPlan=Text(header,"","thief-plan");
            thiefPlan.name="thief-plan";
            thiefPlan.pickingMode=PickingMode.Ignore;
            thiefPlan.style.fontSize=12;
            thiefPlan.style.marginTop=3;
            thiefPlan.style.whiteSpace=WhiteSpace.Normal;
            thiefPlan.style.display=DisplayStyle.None;
        }

        // The player owns the intent, never a dwarf's individual awareness.
        private void RefreshThiefPlan(Snapshot s)
        {
            thiefPlan.style.display=DisplayStyle.None;
            if(!CampfireShadeProfile.IsSelected(s)||selected!=CampfireSourceRosterContent.Thief
                ||s.Encounter==null||!s.InventoryCombat||!s.Lives.Any(l=>l.ActorId==selected&&!l.Dead&&l.Hp>0))return;
            var planned=CampfireCoordination.BackstabPlan(s);
            bool vanished=SourceThiefRules.Vanished(s);
            bool attempted=SourceThiefRules.AttemptedHide(s);
            string state=vanished?"Invisible":"Thief";
            if(attempted)state+=" · Hide attempted";
            int wait=SourceThiefRules.CunningRecharge(s);
            string follow=wait>0?"Cunning Movement · "+wait+" to recharge":"Cunning Movement · Charged";
            if(planned!=null)follow="Backstab planned · Strike on your turn";
            else if(vanished){
                bool move=options.Any(c=>c.Kind==CommandKind.TacticalStep);
                bool hide=options.Any(c=>c.Kind==CommandKind.Hide);
                follow=move?(hide?"Move unseen or use Hide":"Move unseen · Attack ends Vanish")
                    :hide?"Hide to conceal your position":"Known squares can still be hit";
            }
            thiefPlan.text=state+"  ·  "+DosesLeft+(DosesLeft==1?" spare dose":" spare doses")+"\n"+follow;
            thiefPlan.style.color=vanished?new UnityEngine.Color(.61f,.88f,1f)
                :new UnityEngine.Color(.83f,.88f,.69f);
            thiefPlan.style.display=DisplayStyle.Flex;
        }

        private void BuildCoatingChoices(VisualElement list,Command[] choices)
        {
            foreach(var offer in choices){
                var dose=presentation.SourcePoison.Doses.Single(d=>d.Id==offer.PoisonApply.DoseId);
                var pick=AddButton(list,CoatLabel(offer,presentation)+"\n"+RecipeEffect(dose.RecipeId),
                    ()=>ExecuteFromHud(offer),"command-action");
                pick.name="combat-coat-"+dose.RecipeId+"-"+offer.Target;
                pick.tooltip="Bonus Action · One prepared dose · Effect requires a failed save";
            }
        }

        private void BuildPoisonTray()
        {
            poisonTray=Box(panel,"poison-tray","hud-surface");
            poisonTray.style.display=DisplayStyle.None;
            poisonStatus=Text(panel.Q("campfire-header"),"","poison-status");
            poisonStatus.name="poison-status";
            poisonStatus.pickingMode=PickingMode.Ignore;
        }

        private static string RecipeName(string recipe)
        {
            switch(recipe){
                case "poison.bloodleech":return "Bloodleech";
                case "poison.crippler":return "Crippler";
                case "poison.venombite":return "Venombite";
                default:return "Unknown dose";
            }
        }

        private static string PoisonName(Snapshot state,string id)
            =>RecipeName(state.SourcePoison.Doses.FirstOrDefault(d=>d.Id==id)?.RecipeId);

        private static string RecipeEffect(string recipe)
        {
            switch(recipe){
                case "poison.bloodleech":return "Bleed · 1d4 for 2 turns";
                case "poison.crippler":return "−1 to next attack";
                case "poison.venombite":return "Poisoned for 1 turn";
                default:return "Unavailable";
            }
        }

        private static string CoatLabel(Command command,Snapshot state)
            =>PoisonName(state,command.PoisonApply.DoseId)+"  ·  "+ItemName(state,command.Target);

        private int DosesLeft=>presentation.SourcePoison.Doses.Count(d=>
            !presentation.SourcePoison.Coatings.Any(c=>c.DoseId==d.Id)
            &&presentation.SourceApproach?.PendingActivity?.Command.PoisonApply?.DoseId!=d.Id);

        private string CoatingStatus()
        {
            var s=presentation;
            var applying=s.SourceApproach?.PendingActivity?.Command;
            if(applying?.Kind==CommandKind.ApplyPreparedPoison)
                return "Applying "+CoatLabel(applying,s);
            return string.Join("\n",s.SourcePoison.Coatings.Where(c=>c.Present).Select(c=>{
                double seconds=(double)c.ExpiresAt.Numerator/c.ExpiresAt.Denominator-(double)s.RuleClock.Numerator/s.RuleClock.Denominator;
                int attempts=2-s.SourcePoison.AttackAttempts.Count(a=>a.DoseId==c.DoseId);
                return PreparationItemName(c.WeaponId)+"  ·  "+PoisonName(s,c.DoseId)+"  ·  "
                    +Math.Max(0,seconds).ToString("0.#",CultureInfo.InvariantCulture)+"s  ·  "+attempts+(attempts==1?" attempt":" attempts");
            }));
        }

        private void RefreshPoisonState()
        {
            if(!ReferenceEquals(poisonOwner,session)){
                poisonOwner=session;
                skippedWatch=carryDoses=showDoses=false;
            }
            var s=presentation;
            watchOffered=false;
            if(!CampfireCompletionProfile.IsSelected(s)||!IsPreparing
                ||s.SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice){
                showDoses=false;return;
            }
            if(s.SourceApproach.PendingActivity!=null||s.WorldTraversals.Length!=0){
                showDoses=false;return;
            }
            if(s.RuleClock==default(RuleTime)&&s.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation
                &&s.SourcePoison.Active==null)
                watchOffered=session.Options(PoisonThief).Any(c=>c.Kind==CommandKind.BeginPoisonPreparation);
            if(selected!=PoisonThief||s.SourcePoison.Doses.Count==0)showDoses=false;
        }

        private void OpenPoisonTray()
        {
            if(InputBusy||!IsPreparing||!CampfireCompletionProfile.IsSelected(presentation))return;
            if(presentation.SourceApproach.PendingActivity!=null||presentation.WorldTraversals.Length!=0){
                SetPresentationHint("Finish the current action first.");return;
            }
            if(ChoosingPartySetup)StopParty();
            if(watchOffered)skippedWatch=false;
            if(selected!=PoisonThief)SelectActor(PoisonThief);
            CancelNavigation();HideContext();SetMenuVisible(false);
            showDoses=DosesLeft>0;
            if(!watchOffered&&presentation.SourcePoison.Active==null&&!showDoses){
                SetPresentationHint(presentation.SourcePoison.Doses.Count>0?"No unused doses remain."
                    :"No prepared doses. Poisoncraft requires the opening Watch before time advances.");return;
            }
            RefreshPoisonTray();
        }

        private void DismissPoisonChoice()
        {
            if(InputBusy)return;
            if(WatchDecision){
                skippedWatch=true;
                SetPresentationHint("Watch skipped. Enter the campsite when ready.");
            }
            if(ChoosingDoses)carryDoses=true;
            showDoses=false;
            Refresh(false);
        }

        // Never remember a blocked command for later submission. An explicit skip
        // unblocks the HUD without spending time, yielding items or changing a save.
        private bool ProtectPoisonChoice(Command command)
        {
            if(WatchDecision&&command.Kind!=CommandKind.BeginPoisonPreparation){
                OpenPoisonTray();return true;
            }
            if(command.Kind==CommandKind.BeginCampfireApproach&&UnusedFirstBatch){
                OpenPoisonTray();return true;
            }
            return false;
        }

        private void PoisonOrder(CommandKind kind)
        {
            if(InputBusy||!IsPreparing)return;
            if(selected!=PoisonThief)SelectActor(PoisonThief);
            var command=options.FirstOrDefault(c=>c.Actor==PoisonThief&&c.Kind==kind
                &&c.ExpectedRevision==presentation.Revision);
            if(command==null){Refresh(false);return;}
            ExecuteFromHud(command);
        }

        private void AddPoisonAccess()
        {
            if(!CampfireCompletionProfile.IsSelected(presentation))return;
            bool watch=presentation.SourcePoison.Active!=null;
            if(!watch&&!watchOffered&&DosesLeft==0)return;
            var button=AddButton(approachButtons,watch?"Poison Watch":watchOffered?"Poisoncraft":"Apply poison · "+DosesLeft,
                OpenPoisonTray,"approach-button");
            button.name="open-poisons";
            button.tooltip="Thief  ·  Review preparation, available doses and eligible weapons.";
        }

        private void RefreshPoisonTray()
        {
            if(poisonTray==null)return;
            poisonTray.Clear();
            poisonTray.style.display=DisplayStyle.None;
            poisonStatus.style.display=DisplayStyle.None;
            panel.RemoveFromClassList("has-poison-tray");
            if(!CampfireCompletionProfile.IsSelected(presentation)||BattleFinished)return;
            string status=CoatingStatus();
            if(status.Length>0){poisonStatus.text=status;poisonStatus.style.display=DisplayStyle.Flex;}
            if(!IsPreparing||ChoosingPartySetup||contextPanel.style.display==DisplayStyle.Flex||IsTargeting)return;
            bool active=presentation.SourcePoison.Active!=null;
            if(!WatchDecision&&!active&&!ChoosingDoses)return;
            HideAbilityTooltip();
            panel.AddToClassList("has-poison-tray");
            poisonTray.style.display=DisplayStyle.Flex;
            poisonTray.EnableInClassList("dose-picker",ChoosingDoses);
            poisonTray.Add(new CampfireHudArt.Engraving(CampfireHudArt.Finish.Panel));
            if(ChoosingDoses){BuildDosePicker();return;}
            var row=Box(poisonTray,"poison-intro","poison-row");
            Portrait(row,PoisonThief,"poison-portrait","poison-portrait");
            var copy=Box(row,"poison-intro-copy","poison-copy");
            Text(copy,active?"THIEF    /    POISON WATCH":"THIEF    /    POISONCRAFT","poison-kicker");
            Text(copy,active?"Finish the Watch for three doses.":"Prepare three doses before entering.","poison-line");
            Text(copy,active?"8 hours of game time · uses supplies":"8 hours in game · uses supplies","poison-sub");
            foreach(var id in new[]{"poison.bloodleech","poison.crippler","poison.venombite"}){
                var icon=new CampfirePoisonIcon(id);icon.AddToClassList("poison-mini");row.Add(icon);
            }
            var begin=AddButton(row,active?"Finish · 8h":"Prepare · 8h",
                ()=>PoisonOrder(active?CommandKind.AdvanceClock:CommandKind.BeginPoisonPreparation),"poison-confirm");
            begin.name=active?"poison-finish":"poison-begin";
            begin.tooltip="The initial Watch costs eight in-game hours and uses the Thief’s supplies. Prepare before moving or changing gear.";
            if(active){
                var interrupt=AddButton(row,"Interrupt",()=>PoisonOrder(CommandKind.InterruptPoisonPreparation),"poison-alternate");
                interrupt.name="poison-interrupt";
                interrupt.SetEnabled(session.Options(PoisonThief).Any(c=>c.Kind==CommandKind.InterruptPoisonPreparation));
            }else AddButton(row,"Skip",DismissPoisonChoice,"poison-alternate").name="poison-skip";
        }

        private void BuildDosePicker()
        {
            var heading=Box(poisonTray,"dose-heading","poison-row");
            Text(heading,CampfireInfiltrationProfile.IsSelected(presentation)?"THIEF    /    CARRIED POISONS":"THIEF    /    APPLY POISON","poison-kicker");
            Text(heading,"Bonus Action  ·  6s  ·  Effects require a failed save","poison-sub");
            AddButton(heading,"Keep doses",DismissPoisonChoice,"poison-alternate").name="poison-keep";
            var row=Box(poisonTray,"dose-options","poison-row");
            var offers=options.Where(c=>c.Actor==PoisonThief&&c.Kind==CommandKind.ApplyPreparedPoison
                &&c.ExpectedRevision==presentation.Revision).ToArray();
            foreach(var dose in presentation.SourcePoison.Doses.Where(d=>!presentation.SourcePoison.Coatings.Any(c=>c.DoseId==d.Id))){
                string recipe=dose.RecipeId;
                var cell=Box(row,dose.Id,"dose-cell");
                var title=Box(cell,"dose-name-"+recipe,"poison-row");
                var icon=new CampfirePoisonIcon(recipe);icon.AddToClassList("poison-vial");title.Add(icon);
                var copy=Box(title,"dose-copy-"+recipe,"poison-copy");
                var name=Text(copy,RecipeName(recipe),"dose-title");name.AddToClassList(recipe.Split('.').Last());
                Text(copy,RecipeEffect(recipe),"poison-line");
                foreach(var offer in offers.Where(c=>c.PoisonApply.DoseId==dose.Id)){
                    var choice=offer;
                    var apply=AddButton(cell,"Coat "+PreparationItemName(choice.Target),()=>ExecuteFromHud(choice),"poison-confirm");
                    apply.name="coat-"+recipe+"-"+choice.Target;
                    apply.tooltip=CoatLabel(choice,presentation)+"\nOne dose · 60 seconds or two attack attempts, including misses.";
                }
            }
            var footer=Box(poisonTray,"dose-footer","poison-row");
            var wait=options.FirstOrDefault(c=>c.Kind==CommandKind.AdvanceClock&&c.Actor==PoisonThief
                &&c.X>0&&c.Y>0&&new RuleTime(c.X,c.Y)<=new RuleTime(6));
            var turn=presentation.WorldIntervals.SingleOrDefault(i=>i.ActorId==PoisonThief);
            bool needsStart=turn!=null&&(turn.LastStart<0||presentation.WorldSchedule.Start(turn.LastStart)!=presentation.RuleClock
                ||presentation.BonusActions.Any(b=>b.ActorId==PoisonThief&&!b.Available));
            var held=presentation.Lives.Single(l=>l.ActorId==PoisonThief).HeldItems;
            bool coated=presentation.SourcePoison.Coatings.Any(c=>c.Present&&held.Contains(c.WeaponId));
            bool canWait=!coated&&offers.Length==0&&wait!=null&&needsStart;
            Text(footer,offers.Length>0?"Coat before striking. Lasts 60s or two attempts, including misses."
                :coated?"Already coated. Keep the remaining doses for later."
                :canWait?"Wait for the Thief’s next action to coat a held weapon."
                :"No coating available. Check the held weapon, free hand and current coating.","poison-sub");
            if(canWait){
                string time=((double)wait.X/wait.Y).ToString("0.#",CultureInfo.InvariantCulture);
                AddButton(footer,"Wait · "+time+"s",()=>ExecuteFromHud(wait),"poison-confirm").name="poison-wait";
            }
        }

        // A coating can be spent on a miss. Only a settled, visible attack with
        // a recorded save can report a result. Keep private save modifiers and
        // prevention reasons out of the journal, even on a failed save.
        private void LogBloodleech(Snapshot before,Snapshot after)
        {
            if(after.SourcePoison.Saves.Count==before.SourcePoison.Saves.Count)return;
            foreach(var save in after.SourcePoison.Saves){
                if(save.Revision!=after.Revision||save.RecipeId!="poison.bloodleech"||save.OwnerId!=PoisonThief
                    ||before.SourcePoison.Saves.Any(s=>s.Id==save.Id)
                    ||!after.MeleeAttacks.Any(a=>a.Id==save.AttackId&&a.ResolvedRevision==after.Revision
                        &&a.AttackerId==save.OwnerId&&a.TargetId==save.TargetId&&a.Attack.Hit)
                    ||!CampfireTacticalWorld.CanDisplayActor(after,save.OwnerId)
                    ||!CampfireTacticalWorld.CanDisplayActor(after,save.TargetId))continue;
                var application=after.SourcePoison.Applications.FirstOrDefault(a=>a.SaveId==save.Id
                    &&a.Revision==save.Revision&&a.OwnerId==save.OwnerId&&a.TargetId==save.TargetId&&a.RecipeId==save.RecipeId);
                string result=save.Success?"save passed":"save failed";
                bool bleed=!save.Success&&application!=null&&application.NormalComponentId!="";
                string effect=bleed?" · Bleed applied for later ticks":!save.Success&&application!=null?" · No Bleed applied":"";
                Log("Bloodleech · "+(bleed?"Bleed applied":result),
                    "<b>Bloodleech → "+Name(save.TargetId)+"</b>\nCON "+result+" · DC "+save.Dc+effect);
            }
        }

        private void NotePoisonCommit(Snapshot before,Snapshot after,Command command)
        {
            if(!CampfireCompletionProfile.IsSelected(after)||command==null)return;
            LogBloodleech(before,after);
            if(command.Kind==CommandKind.BeginPoisonPreparation){
                skippedWatch=false;showDoses=false;
                if(preparationWindowRequested)HideContext();
            }
            if(command.Kind==CommandKind.InterruptPoisonPreparation){
                showDoses=false;
                SetPresentationHint("Watch interrupted. No doses prepared.");
                Log("Watch stopped. Supplies kept.");
            }
            if(before.SourcePoison.Active!=null&&after.SourcePoison.Doses.Count>before.SourcePoison.Doses.Count){
                showDoses=true;carryDoses=false;
                SetPresentationHint("Three doses prepared. Ready your party before coating.");
                Log("Three doses prepared.");
            }
            if(command.Kind==CommandKind.CancelCampfireActivity&&before.SourceApproach.PendingActivity?.Command.Kind==CommandKind.ApplyPreparedPoison){
                showDoses=true;
                SetPresentationHint("Coating cancelled. Dose retained. The Bonus Action is spent.");
                Log("Dose kept. Bonus Action spent.");
            }
            if(command.Kind==CommandKind.ApplyPreparedPoison)showDoses=false;
        }

        private void PoisonTooltip(CampfireActionCard card)
        {
            tooltipTitle.text="Apply Poison";
            tooltipBody.text="Use a prepared dose on an eligible held melee weapon. The coating lasts 60 seconds or two attack attempts.";
            tooltipTarget.text="BONUS ACTION    /    "+DosesLeft+" doses available";
            var status=CoatingStatus();
            tooltipChoices.text=watchOffered?"Prepare three doses before leaving camp or advancing time."
                :presentation.SourcePoison.Active!=null?"Finish the poison Watch first."
                :status.Length>0?status
                :DosesLeft==0&&presentation.SourcePoison.Doses.Count>0?"No unused doses remain."
                :DosesLeft==0?"No prepared doses. Poisoncraft requires the initial Watch."
                :card?.Available==true?"Choose a dose and a held weapon."
                :IsPreparing?"Check the Thief’s next action and free hand.":"Requires a free hand, an eligible weapon and a Bonus Action.";
        }
    }
}
#endif
