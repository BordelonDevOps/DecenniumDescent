#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Linq;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    // Player intent and observed state only. All work, detection and entry are native commands.
    public sealed partial class CampfireAmbushView
    {
        private VisualElement approachPanel,approachButtons,cameraControls;
        public event Action CampsiteFocusRequested;
        private Label approachTitle,approachHint,approachStatus;
        public bool IsPreparing=>CampfireApproachProfile.IsSelected(presentation)&&presentation.Encounter==null;

        private void BuildApproachControls()
        {
            approachPanel=Box(panel.Q<VisualElement>("campfire-header"),"campfire-approach","approach-panel");
            var phase=Box(approachPanel,"approach-phase","approach-phase");
            approachTitle=Text(phase,"PREPARATION","approach-title");
            approachHint=Text(panel.Q<VisualElement>("campfire-header"),"","approach-hint");
            approachStatus=Text(phase,"","approach-status");
            approachButtons=Box(approachPanel,"approach-controls","approach-controls");
            cameraControls=Box(panel,"campfire-camera-controls","camera-controls");
            AddButton(cameraControls,"Focus",()=>RequestActorFocus(selected),"camera-button").tooltip="Focus selected companion · F or double-click a portrait";
            AddButton(cameraControls,"Camp",()=>CampsiteFocusRequested?.Invoke(),"camera-button").tooltip="Focus the campsite terrain. Occupants appear only when a companion can see them.";
        }

        private void RefreshApproachControls()
        {
            if(approachPanel==null)return;
            var s=presentation;bool selectedProfile=CampfireApproachProfile.IsSelected(s);
            bool pendingOpening=s.SourceApproach?.Opening?.Status==SourceOpeningIntentStatus.Pending;
            bool phaseVisible=selectedProfile&&(s.Encounter==null||pendingOpening);
            approachPanel.style.display=phaseVisible?DisplayStyle.Flex:DisplayStyle.None;
            approachHint.style.display=phaseVisible?DisplayStyle.Flex:DisplayStyle.None;
            cameraControls.style.display=selectedProfile?DisplayStyle.Flex:DisplayStyle.None;
            panel.EnableInClassList("has-phase-strip",phaseVisible);
            panel.EnableInClassList("has-combat-opening",phaseVisible&&s.Encounter!=null);
            if(!selectedProfile)return;
            if(s.Encounter!=null){
                if(!pendingOpening)return;
                var opening=s.SourceApproach.Opening;
                approachTitle.text="OPENING";
                approachHint.text=Name(opening.Intent.Actor)+" · "+AbilityTitle(opening.Intent.Kind)+" · "+(opening.Intent.Target==""?"Target pending":Name(opening.Intent.Target));
                approachButtons.Clear();
                if(CampfireSourceSession.NeedsOpeningDiscard(s)){
                    approachHint.text="Discard the unused opening to finish the fight.";
                    approachPanel.tooltip=approachHint.text;
                    approachStatus.text=Name(opening.Intent.Actor);
                    var unused=options.FirstOrDefault(c=>c.Kind==CommandKind.DiscardCampfireOpening);
                    if(unused!=null)AddButton(approachButtons,"Discard opening",()=>Execute(unused),"approach-button");
                    return;
                }
                bool ownTurn=s.Encounter.CurrentActor==opening.Intent.Actor;
                approachStatus.text=ownTurn?"Choose your target":Name(opening.Intent.Actor)+" · awaiting turn";
                approachPanel.tooltip=approachHint.text+". Initiative grants no free attack.";
                if(selected!=opening.Intent.Actor)AddButton(approachButtons,"Select "+Name(opening.Intent.Actor),()=>SelectActor(opening.Intent.Actor),"approach-button");
                var execute=options.FirstOrDefault(c=>c.Id==opening.Intent.Id&&c.Kind==opening.Intent.Kind);
                if(opening.Intent.Target==""&&ownTurn&&selected==opening.Intent.Actor)AddButton(approachButtons,"Choose opening target",()=>ShowAbilityActions(opening.Intent.Kind),"approach-button");
                else if(execute!=null)AddButton(approachButtons,"Confirm opening",()=>Execute(execute),"approach-button");
                var discard=options.FirstOrDefault(c=>c.Kind==CommandKind.DiscardCampfireOpening);
                if(discard!=null)AddButton(approachButtons,"Discard opening",()=>Execute(discard),"approach-button");
                return;
            }
            var phase=s.SourceApproach.Phase;
            bool secured=phase==CampfireApproachPhase.SecuredPreparation;
            bool choosing=phase==CampfireApproachPhase.InitiativeChoice;
            if(s.Encounter==null){
                turn.text=choosing?"INITIATIVE":secured?"SECURED PREPARATION":"APPROACH";
                selectionHint.text="Select 1–4 · click to position";
                abilityTitle.text=choosing?"RESOLVE INITIATIVE":"PREPARATION & ABILITIES";
                approachTitle.text=choosing?"INITIATIVE ORDER":secured?"PREPARATION":"APPROACH";
                approachHint.text=choosing?"Order tied companions. Initiative is already rolled."
                    :secured?"Equip and reload, then enter the campsite. Party sight reveals occupants."
                    :"Position around outcrops. Detection starts initiative; party sight reveals enemies.";
                var pending=s.SourceApproach.PendingActivity;
                approachStatus.text=pending!=null&&pending.Status.ToString()=="Pending"
                    ?Name(pending.Command.Actor)+" · "+AbilityTitle(pending.Command.Kind)+" in progress"
                    :s.WorldTraversals.Length>0?"Current step unfinished"
                    :(secured?"Outside the camp · ":"Elapsed: ")+TimeSpan.FromSeconds((double)s.RuleClock.Numerator/s.RuleClock.Denominator).ToString(@"hh\:mm\:ss");
                approachPanel.tooltip=approachHint.text+"\n"+(s.WorldTraversals.Length>0?"Finish the current step before stationary preparation.":approachStatus.text);
                endTurn.Clear();
                var depart=options.FirstOrDefault(c=>c.Kind==CommandKind.BeginCampfireApproach);
                if(depart!=null)AddButton(endTurn,"Enter\ncampsite",()=>Execute(depart),"primary-action").tooltip="Leave secured preparation and begin approaching the campsite. This does not move the party.";
                else Text(endTurn,choosing?"INITIATIVE\nCHOICE":"POSITION\n& PREPARE","turn-waiting");
            }
            approachButtons.Clear();
            AddButton(approachButtons,"Prepare",()=>ShowPreparationChoices(),"approach-button").tooltip="Equipment, poison and preparation choices";
            if(options.Any(c=>c.Kind==CommandKind.DeclareCampfireOpening&&c.CampfireOpening.Intent.Target==""))
                AddButton(approachButtons,"Begin ambush…",()=>ShowAmbushIntentChoices(),"approach-button");
            var progress=options.FirstOrDefault(c=>c.Kind==CommandKind.AdvanceClock);
            if(progress!=null){
                if(s.SourceApproach.PendingActivity!=null){
                    if(!PreparationPlaybackActive)AddButton(approachButtons,"Resume preparation",ResumePreparationPlayback,"approach-button");
                }else AddButton(approachButtons,s.SourcePoison.Active!=null?"Finish preparation Watch":s.WorldTraversals.Any(e=>e.Status==WorldTraversalStatus.Moving)?"Finish current step":"Wait for next action",()=>Execute(progress),"approach-button");
            }
            foreach(var command in options.Where(c=>c.Kind.ToString().StartsWith("Cancel",StringComparison.Ordinal)
                ||c.Kind==CommandKind.ResumeWorldStep||c.Kind==CommandKind.SuspendWorldStep)){
                var captured=command;AddButton(approachButtons,command.Kind==CommandKind.SuspendWorldStep?"Pause movement":command.Kind==CommandKind.ResumeWorldStep?"Resume current step":AbilityTitle(command.Kind),()=>Execute(captured),"approach-button");
            }
            if(choosing){
                ShowContext("Choose initiative order");actions.Clear();
                foreach(var command in options.Where(c=>c.Kind==CommandKind.ResolveCampfireInitiativeTie)){
                    var captured=command;AddButton(actions,CommandLabel(command,s),()=>Execute(captured),"response-action");
                }
            }
        }

        private void ShowAmbushIntentChoices(CommandKind? kind=null)
        {
            CancelNavigation();RememberHudAnchor(approachPanel);ShowContext("Begin ambush");actions.Clear();
            Text(actions,"Choose your opening action. Initiative rolls now; movement and target selection happen on your turn. No attack is granted before initiative.","empty-state");
            foreach(var c in options.Where(x=>x.Kind==CommandKind.DeclareCampfireOpening&&x.CampfireOpening.Intent.Target==""&&(!kind.HasValue||x.CampfireOpening.Intent.Kind==kind.Value))){
                var captured=c;var intent=c.CampfireOpening.Intent;
                string label=AbilityTitle(intent.Kind)+(intent.Kind==CommandKind.AttackMeleeWeapon?" · "+MeleeChoices(intent,presentation).Replace('\n',' '):"");
                AddButton(actions,label,()=>Execute(captured),"command-action");
            }
        }

        private void ShowPreparationChoices()
        {
            CancelNavigation();RememberHudAnchor(approachPanel);ShowContext("Equipment & preparation");
            actions.scrollOffset=UnityEngine.Vector2.zero;preparationWindowRequested=true;BuildPreparationWindow();
        }

        private bool PartyCanObserve(string actor)=>!CampfireApproachProfile.IsSelected(presentation)
            ||CampfireSourceScenario.Party.Contains(actor)
            ||CampfireSourceScenario.Party.Any(observer=>ObservationRules.CanSee(presentation,observer,actor));
    }
}
#endif
