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
            float width=popover==abilityTooltip?330:344;
            width=Mathf.Min(width,Mathf.Max(220,panel.layout.width-24));
            float center=anchor?.panel!=null?panel.WorldToLocal(anchor.worldBound.center).x
                :panel.layout.width*.6f;
            popover.style.left=popover==contextPanel&&popover.ClassListContains("preparation-window")?12
                :Mathf.Clamp(center-width*.5f,12,Mathf.Max(12,panel.layout.width-width-12));
            popover.style.right=StyleKeyword.Auto;
            popover.style.width=width;
            popover.style.bottom=dock!=null?Mathf.Max(140,panel.layout.height-dock.layout.y+8):160;
            if(popover==abilityTooltip)popover.style.maxHeight=Mathf.Max(160,panel.layout.height-popover.style.bottom.value.value-14);
        }

        private void LayoutActionPopover()
        {
            if(contextPanel==null||contextPanel.style.display==DisplayStyle.None)return;
            PositionHudPopover(contextPanel,hudChoiceAnchor);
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
            contextPanel.style.height=Mathf.Clamp(74+buttonCount*42+toggleCount*28+textLines*18,118,Mathf.Max(118,Mathf.Min(360,available)));
        }

        private void FitHudActionTray()
        {
            if(panel==null||abilityBar==null||party==null||endTurn==null)return;
            var shell=panel.Q<VisualElement>("campfire-abilities");
            float content=0;
            foreach(var child in abilityBar.contentContainer.Children())
                content+=child.layout.width+child.resolvedStyle.marginLeft+child.resolvedStyle.marginRight;
            float available=panel.layout.width-party.layout.width-endTurn.layout.width-58;
            if(content>0&&available>0)shell.style.width=Mathf.Min(content+4,available);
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
            string budget=label+" limit: "+HudFeet(maximum)+" ft; already spent: "+HudFeet(interval.MovementSpent)+" ft.";
            return maximum<=interval.MovementSpent?"No movement remaining — "+budget
                :HudFeet(maximum-interval.MovementSpent)+" ft remaining — "+budget;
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
            movementReadout.tooltip=MovementBudgetHint()+"\nEarlier movement in this interval still counts.";
            movementReadout.EnableInClassList("movement-empty",remaining==default(RuleQuantity));
        }
    }
}
#endif
