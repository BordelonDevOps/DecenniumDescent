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
        private VisualElement hudChoiceAnchor;
        private CampfireHudArt.Engraving actionTrim;
        private Label movementReadout,selectedTurnStatus;
        private string lastPortraitActor;
        private float lastPortraitClick=-10f;

        public void RequestActorFocus(string actor)
        {
            if(CampfireSourceScenario.Party.Contains(actor))ActorFocusRequested?.Invoke(actor);
        }

        private void SelectPortraitActor(string actor)
        {
            bool doubleClick=lastPortraitActor==actor&&Time.unscaledTime-lastPortraitClick<=.35f;
            lastPortraitActor=actor;lastPortraitClick=doubleClick?-10f:Time.unscaledTime;
            SelectActor(actor);if(doubleClick)RequestActorFocus(actor);
        }

        private void BuildPortraitFocus(VisualElement portrait)
        {
            portrait.tooltip="Click to focus the camera on the selected companion.";
            portrait.RegisterCallback<ClickEvent>(e=>{if(e.button==0)RequestActorFocus(selected);});
            selectedTurnStatus=Text(portrait,"SELECTED","selected-turn-status");
            selectedTurnStatus.name="selected-turn-status";selectedTurnStatus.pickingMode=PickingMode.Ignore;
        }

        private void RefreshPortraitFocus(string active,long hp,long maximum,bool dead)
        {
            bool acting=active==selected;bool responding=responseActor==selected;
            selectedPortraitFrame.EnableInClassList("is-active-turn",acting);
            selectedPortraitFrame.EnableInClassList("is-required-responder",responding);
            selectedPortraitFrame.EnableInClassList("portrait-wounded",hp>0&&hp*4<=maximum);
            selectedTurnStatus.text=dead?"FALLEN":hp==0?"DOWNED":responding?"RESPOND":acting?"ACTING":"SELECTED";
            selectedPortraitFrame.tooltip=Name(selected)+" · Level 4 · "+hp+" / "+maximum+" HP\n"
                +(responding?"Response required. ":acting?"Currently acting. ":"Selected for inspection. ")+"Click to focus camera.";
        }

        private static bool AbilityWasSpent(CampfireActionCard card)
            =>!card.Available&&(card.NativeReason=="ActionAlreadySpent"||card.NativeReason=="BonusActionAlreadySpent"
                ||card.NativeReason=="InteractionBudgetUnavailable"||card.BlockedReason=="Action already spent this turn.");

        private void RememberHudAnchor(VisualElement anchor) { hudChoiceAnchor=anchor; }
        private void RememberAbilityAnchor(CommandKind kind)
        { if(abilityButtons.TryGetValue(kind,out var button))RememberHudAnchor(button); }

        private void PositionHudPopover(VisualElement popover,VisualElement anchor)
        {
            if(panel==null||popover==null)return;
            var dock=panel.Q<VisualElement>("campfire-bottom-dock");
            bool effects=popover==contextPanel&&panel.ClassListContains("overwatch-effects");
            bool mercy=popover==contextPanel&&panel.ClassListContains("mercy-choice");
            bool shield=popover==contextPanel&&panel.ClassListContains("shield-choice")&&panel.ClassListContains("field-dock");
            float width=effects?388:mercy?372:shield?296:popover==abilityTooltip?330:344;
            width=Mathf.Min(width,Mathf.Max(220,panel.layout.width-24));
            // Keep reactions above the portraits, across from the journal. Their
            // position must not depend on the last ability or the current camera.
            bool reaction=popover==contextPanel&&(responseActor!=null||mercy||effects);
            float center=reaction?(panel.ClassListContains("field-dock")?16+width*.5f:panel.layout.width*.5f)
                :anchor?.panel!=null?panel.WorldToLocal(anchor.worldBound.center).x
                :panel.layout.width*.6f;
            popover.style.left=popover==contextPanel&&popover.ClassListContains("preparation-window")?12
                :Mathf.Clamp(center-width*.5f,12,Mathf.Max(12,panel.layout.width-width-12));
            popover.style.right=StyleKeyword.Auto;
            popover.style.width=width;
            float bottom=dock!=null?Mathf.Max(140,panel.layout.height-dock.layout.y+8):160;
            // The poison decision and dose picker share the space above the dock.
            if(popover==abilityTooltip&&poisonTray?.style.display==DisplayStyle.Flex&&poisonTray.layout.height>0)
                bottom=Mathf.Max(bottom,panel.layout.height-panel.WorldToLocal(poisonTray.worldBound.min).y+8);
            // Shield is a fixed, two-choice interrupt. Tuck it below the
            // header, leaving the caster at the lower left clear of the prompt.
            if(shield){
                float headerBottom=panel.Q("campfire-header").layout.yMax;
                float top=Mathf.Max(headerBottom+8,Mathf.Round(panel.layout.height*.26f));
                bottom=Mathf.Max(bottom,panel.layout.height-top-206);
            }
            popover.style.bottom=bottom;
            if(popover==abilityTooltip)popover.style.maxHeight=Mathf.Max(160,panel.layout.height-popover.style.bottom.value.value-14);
        }

        private void LayoutActionPopover()
        {
            if(contextPanel==null||contextPanel.style.display==DisplayStyle.None)return;
            PositionHudPopover(contextPanel,hudChoiceAnchor);
            if(panel.ClassListContains("mercy-choice")){
                // Size to the fixed recipient rows and footer, not the empty scroller.
                contextPanel.style.height=StyleKeyword.Auto;
                return;
            }
            if(panel.ClassListContains("overwatch-effects")){
                contextPanel.style.height=panel.layout.width<354?124:104;
                return;
            }
            if(contextPanel.ClassListContains("preparation-window")){
                contextPanel.style.left=12;
                float usable=panel.layout.height-contextPanel.style.bottom.value.value-16;
                contextPanel.style.height=Mathf.Min(382,Mathf.Max(180,usable));
                return;
            }
            int buttonCount=actions.Query<Button>().ToList().Count;
            int toggleCount=actions.Query<Toggle>().ToList().Count;
            int textLines=actions.Query<Label>().ToList().Where(x=>!(x.parent is Button))
                .Sum(x=>Math.Max(1,(x.text??"").Length/45+1));
            float available=panel.layout.height-contextPanel.style.bottom.value.value-70;
            float desired=74+buttonCount*42+toggleCount*28+textLines*18;
            if(panel.ClassListContains("overwatch-choice"))desired+=32;
            if(panel.ClassListContains("shield-choice")&&panel.layout.width>=480)desired=206;
            contextPanel.style.height=Mathf.Clamp(desired,118,Mathf.Max(118,Mathf.Min(360,available)));
        }

        private void InstallCampfireTrim()
        {
            void Decorate(VisualElement element, CampfireHudArt.Finish finish)
                => element.Insert(0, new CampfireHudArt.Engraving(finish));
            panel.Insert(0,new CampfireHudArt.Veil(true));
            panel.Insert(0,new CampfireHudArt.Veil(false));
            Decorate(panel.Q("campfire-header"), CampfireHudArt.Finish.Ledger);
            Decorate(panel.Q("campfire-menu"), CampfireHudArt.Finish.Panel);
            Decorate(contextPanel, CampfireHudArt.Finish.Panel);
            Decorate(abilityTooltip, CampfireHudArt.Finish.Panel);
            Decorate(targetPanel, CampfireHudArt.Finish.Banner);
            // Keep title, cost and target guidance together. Leave the cancel
            // control at the same edge when a choice of modes is present.
            var cancel = targetingPanel.Q<Button>(className: "targeting-cancel");
            cancel.RemoveFromHierarchy();
            targetingPanel.Add(cancel);
            var shell = panel.Q("campfire-abilities");
            actionTrim=new CampfireHudArt.Engraving(CampfireHudArt.Finish.Tray);
            shell.Insert(0,actionTrim);
            shell.RegisterCallback<GeometryChangedEvent>(_ => FitHudActionTray());
            selectedPortraitFrame.Add(new CampfireHudArt.Engraving(CampfireHudArt.Finish.Focus, true));

            // Dismiss only routine confirmations. Errors and pending prompts
            // stay visible until the controller replaces them.
            var message = feedback;
            string prior = null;
            bool completion = false;
            float dismissAt = float.PositiveInfinity;
            void UpdateMessage()
            {
                string current = message.text ?? "";
                if (current != prior)
                {
                    prior = current;
                    completion = current.EndsWith(" finished.", StringComparison.Ordinal);
                    bool temporary = completion || current.EndsWith(" completed.", StringComparison.Ordinal)
                        || current == "Destination reached." || current.StartsWith("Contact!", StringComparison.Ordinal)
                        || current.EndsWith("Turn ended automatically.", StringComparison.Ordinal)
                        || current == "Prepare your party, then leave safety."
                        || current == "Encounter saved." || current == "Saved encounter restored.";
                    dismissAt = temporary ? Time.unscaledTime + 3f : float.PositiveInfinity;
                }
                bool atPointer = worldPointerHint != null && worldPointerHint.style.display.value == DisplayStyle.Flex
                    && current == worldPointerHint.text;
                // The visible journal already carries completion messages. Keep
                // the endpoint and ground target clear of duplicate confirmations.
                // Log runs after the label's change event, so check the live
                // journal here, even when the text has not changed.
                bool recorded = completion && history.Count > 1 && panel.ClassListContains("field-dock")
                    && fieldEntries != null && fieldEntries[Math.Min(history.Count, fieldEntries.Length) - 1].text == current;
                float opacity = current.Length == 0 || atPointer || recorded ? 0 : Mathf.Clamp01((dismissAt - Time.unscaledTime) * 3);
                if (message.style.opacity.keyword != StyleKeyword.Undefined || message.style.opacity.value != opacity)
                    message.style.opacity = opacity;
            }
            message.RegisterCallback<ChangeEvent<string>>(_ => UpdateMessage());
            message.schedule.Execute(UpdateMessage).Every(16);
        }

        // Animate only a changed selection or a newly disclosed turn.
        private string lastTrimSelection, lastVisibleSlot;
        private static void MarkArrival(VisualElement element)
        {
            element.AddToClassList("focus-arrival");
            element.schedule.Execute(() => element.RemoveFromClassList("focus-arrival")).StartingIn(32);
        }

        private void RefreshCampfireTrim()
        {
            foreach (var portrait in party.Children()){
                var chosen=portrait.ClassListContains("selected");
                bool acting=portrait.ClassListContains("active-turn");
                var frame=portrait.Q<CampfireHudArt.Engraving>();
                if(frame==null||frame.Highlighted!=chosen||frame.Acting!=acting){
                    frame?.RemoveFromHierarchy();
                    frame=new CampfireHudArt.Engraving(CampfireHudArt.Finish.Portrait,chosen){Acting=acting};
                    portrait.Insert(portrait.IndexOf(portrait.Q<Image>(className:"party-portrait"))+1,frame);
                }
                if(chosen&&lastTrimSelection!=null&&lastTrimSelection!=selected)MarkArrival(portrait);
            }
            lastTrimSelection=selected;
            var current=timeline?.Q<Button>(className:"current");
            if(current!=null&&lastVisibleSlot!=current.name)MarkArrival(current);
            lastVisibleSlot=current?.name;
            outcome.EnableInClassList("empty-outcome", string.IsNullOrEmpty(outcome.text));
            var primary = endTurn.Q<Button>();
            endTurn.Insert(0, new CampfireHudArt.Engraving(CampfireHudArt.Finish.Command, primary != null));
            if (primary != null && primary.text == "End turn\nSPACE")
            {
                primary.text = "End Turn";
                primary.AddToClassList("turn-ending");
                var shortcut = Text(primary, "SPACE", "turn-shortcut");
                shortcut.pickingMode = PickingMode.Ignore;
            }
        }

        private Label[] fieldEntries;
        private Label fieldJournalTitle;

        private void BuildFieldJournal(VisualElement dock)
        {
            var sheet=Box(dock,"field-journal","field-journal");
            sheet.Add(new CampfireHudArt.Engraving(CampfireHudArt.Finish.Journal));
            sheet.pickingMode=PickingMode.Ignore;
            fieldJournalTitle=Text(sheet,"","field-journal-title");
            fieldJournalTitle.pickingMode=PickingMode.Ignore;
            var expand=AddButton(sheet,"LOG  +",ToggleCombatLog,"log-expand");
            expand.name="open-combat-log";
            expand.tooltip="Combat log [L] · Rolls, bonuses and damage";
            latestShotButton=AddButton(sheet,"",()=>OpenCombatLog(true),"last-shot");
            latestShotButton.name="latest-soldier-shot";
            latestShotButton.tooltip="Review the Soldier's shots";
            UpdateShotShortcut();
            fieldEntries=new Label[4];
            for(int i=0;i<fieldEntries.Length;i++){
                var entry=Text(sheet,"","field-entry");
                entry.pickingMode=PickingMode.Ignore;
                fieldEntries[i]=entry;
            }
        }

        private void RefreshFieldJournal()
        {
            if(fieldEntries==null)return;
            fieldJournalTitle.text=presentation?.Encounter==null?"FIELD JOURNAL":"ROUND "+presentation.Encounter.Round;
            fieldJournalTitle.parent.EnableInClassList("quiet",history.Count<=1);
            fieldJournalTitle.parent.EnableInClassList("battle",presentation?.Encounter!=null);
            int skip=Math.Max(0,history.Count-fieldEntries.Length);
            int i=0;
            foreach(string item in history){
                if(skip-->0)continue;
                var entry=fieldEntries[i++];
                entry.text=item;
                entry.RemoveFromClassList("blank");
                entry.EnableInClassList("recent",i==Math.Min(history.Count,fieldEntries.Length));
            }
            while(i<fieldEntries.Length){
                fieldEntries[i].text="";
                fieldEntries[i++].AddToClassList("blank");
            }
        }

        private void LayoutFieldDock(float width,float height)
        {
            bool wide=width>=1000&&height>=610;
            panel.EnableInClassList("medium",width<1210);
            panel.EnableInClassList("compact-hud",!wide);
            panel.EnableInClassList("tight",width<750);
            LayoutActionRows(width,wide);
            if(panel.ClassListContains("field-dock")==wide)return;
            panel.EnableInClassList("field-dock",wide);
            if(selectedPortraitFrame==null||abilityBar==null)return;
            selectedPortraitFrame.RemoveFromHierarchy();
            if(wide)party.parent.Add(selectedPortraitFrame);
            else abilityBar.contentContainer.Insert(Math.Min(1,abilityBar.contentContainer.childCount),selectedPortraitFrame);
        }

        // The actor's full roster stays in reach. Preserve the four groups and
        // fixed End Turn position as the window or the selected actor changes.
        private void LayoutActionRows(float width,bool wide)
        {
            if(abilityBar==null||float.IsNaN(width))return;
            float usable=Mathf.Min(1480,width*.98f)-(width<1210?408:470)-20;
            int count=abilityButtons.Count+(panel.ClassListContains("quick-actions")?0:2);
            bool longBar=panel.ClassListContains("quick-actions")&&(
                selected==CampfireSourceRosterContent.Cleric&&CampfireWardProfile.IsSelected(presentation)
                ||selected==CampfireSourceRosterContent.Soldier&&CampfireSentinelProfile.IsSelected(presentation));
            panel.EnableInClassList("narrow-actions",usable<760||longBar&&count*90+88>usable);
            // Preserve room for captions and More on the longer combat trays.
            panel.EnableInClassList("split-quick",wide&&longBar&&count*69+76>usable);
            bool snug=wide&&46*count+68>usable;
            panel.EnableInClassList("snug-groups",snug);
            bool small=wide&&(width<1210||46*count+36>usable);
            bool paired=small&&40*count+36>usable;
            panel.EnableInClassList("small-icons",small);
            panel.EnableInClassList("paired-actions",paired);
            if(wide)abilityBar.scrollOffset=Vector2.zero;
            abilityBar.schedule.Execute(FitHudActionTray);
        }

        private void FitHudActionTray()
        {
            if (panel == null || abilityBar == null) return;
            float content = 0;
            foreach (var child in abilityBar.contentContainer.Children())
                content += child.layout.width + child.resolvedStyle.marginLeft + child.resolvedStyle.marginRight;
            // A fixed command position prevents a different hotbar from moving
            // the button under the cursor. Only the icons scroll on narrow panels.
            float available = abilityBar.parent?.contentRect.width ?? 0;
            // At fractional display scales a width change can shift the snapped
            // position of every child. Sum only stable widths on the single-row bar.
            if (content > 0 && available > 0){
                float target=Mathf.Min(Mathf.Ceil(content/8)*8+6,available);
                // Fit the ornament to the commands without moving the ScrollView,
                // portrait hit areas, or the fixed End Turn control.
                if(actionTrim!=null){
                    float rail=selected==CampfireSourceRosterContent.Cleric||selected==CampfireSourceRosterContent.Soldier?680:545;
                    float inset=panel.ClassListContains("field-dock")
                        ?Mathf.Max(0,Mathf.Floor((available-Mathf.Max(rail,target+54))*.5f)):0;
                    if(actionTrim.style.left.keyword!=StyleKeyword.Undefined
                        ||Mathf.Abs(actionTrim.style.left.value.value-inset)>.5f){
                        actionTrim.style.left=inset;
                        actionTrim.style.right=inset;
                    }
                }
                if (abilityBar.style.width.keyword!=StyleKeyword.Undefined
                    ||Mathf.Abs(abilityBar.style.width.value.value-target)>8
                    ||abilityBar.style.width.value.value>available+.5f)
                    abilityBar.style.width=target;
            }
        }

        private void PositionPreparationBelowHeader()
        {
            if(preparationPlaybackPanel==null||panel==null)return;
            var header=panel.Q<VisualElement>("campfire-header");
            if(header==null||header.layout.height<=0)return;
            float top=Mathf.Max(86,header.layout.yMax+10);
            if(Mathf.Abs(preparationPlaybackPanel.style.top.value.value-top)>.5f)preparationPlaybackPanel.style.top=top;
        }

        private void BuildMovementReadout(VisualElement parent)
        {
            movementReadout=Text(parent,"","movement-readout");movementReadout.name="movement-readout";
        }

        private static string HudFeet(RuleQuantity value)
            =>((double)value.Numerator/value.Denominator).ToString("0.#",CultureInfo.InvariantCulture);

        // A display of the owning interval and native current walking speed only.
        // Admission, exact arithmetic and movement costs remain in the simulation.
        public string MovementBudgetHint()
        {
            var interval=presentation?.WorldIntervals.SingleOrDefault(x=>x.ActorId==selected);
            if(interval==null)return "No ordinary movement is available in the current state.";
            var maximum=new RuleQuantity(TestOnlyClubAttackPolicy.WalkingSpeed(presentation,selected)).Scale(interval.DashPaid?2:1);
            var stance=TestOnlyClubAttackPolicy.ActiveStance(presentation,selected);
            string label=stance==null?"Movement":stance.Kind.ToString();
            return FormatMovementBudget(label,maximum,interval.MovementSpent);
        }

        private static string FormatMovementBudget(string label,RuleQuantity maximum,RuleQuantity spent)
        {
            string budget=label+" limit: "+HudFeet(maximum)+" ft; already spent: "+HudFeet(spent)+" ft.";
            return maximum<=spent?"No movement remaining — "+budget
                :HudFeet(maximum-spent)+" ft remaining — "+budget;
        }

        private void RefreshMovementReadout()
        {
            if(movementReadout==null)return;
            var interval=presentation.WorldIntervals.SingleOrDefault(x=>x.ActorId==selected);
            if(interval==null){movementReadout.text="";return;}
            var maximum=new RuleQuantity(TestOnlyClubAttackPolicy.WalkingSpeed(presentation,selected)).Scale(interval.DashPaid?2:1);
            var remaining=maximum>interval.MovementSpent?maximum-interval.MovementSpent:default;
            var stance=TestOnlyClubAttackPolicy.ActiveStance(presentation,selected);
            movementReadout.text=HudFeet(remaining)+" ft"+(stance==null?"":" · "+stance.Kind);
            // The label and tooltip describe the very same interval.
            // Avoid a second equipment and condition projection per refresh.
            movementReadout.tooltip=FormatMovementBudget(stance==null?"Movement":stance.Kind.ToString(),
                maximum,interval.MovementSpent)+"\nEarlier movement in this interval still counts.";
            movementReadout.EnableInClassList("movement-empty",remaining==default(RuleQuantity));
        }
    }
}
#endif
