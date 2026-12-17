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
        private Label approachTitle,approachHint,approachStatus,partySight;
        public bool IsPreparing=>CampfireApproachProfile.IsSelected(presentation)&&presentation.Encounter==null;

        private void BuildApproachControls()
        {
            var header=panel.Q<VisualElement>("campfire-header");
            partySight=Text(header,"","party-sight");partySight.name="campfire-party-sight";
            approachPanel=Box(header,"campfire-approach","approach-panel");
            var phase=Box(approachPanel,"approach-phase","approach-phase");
            approachTitle=Text(phase,"PREPARATION","approach-title");
            approachHint=Text(header,"","approach-hint");
            approachStatus=Text(phase,"","approach-status");
            approachButtons=Box(approachPanel,"approach-controls","approach-controls");
            cameraControls=Box(panel,"campfire-camera-controls","camera-controls");
            AddButton(cameraControls,"Focus",()=>RequestActorFocus(selected),"camera-button").tooltip="Focus selected companion · F or double-click a portrait";
            AddButton(cameraControls,"Camp",()=>CampsiteFocusRequested?.Invoke(),"camera-button").tooltip="Frame the party and visible hostiles. With no hostiles in sight, center the camera on the fire.";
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
            partySight.style.display=selectedProfile?DisplayStyle.Flex:DisplayStyle.None;
            if(!selectedProfile)return;
            // Camera focus never grants sight. Count only observable, living opponents.
            int visible=CampfireSourceScenario.Enemies.Count(id=>PartyCanObserve(id)&&!s.Lives.Single(x=>x.ActorId==id).Dead);
            bool secured=s.Encounter==null&&s.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation;
            bool scouted=CampfireScoutedProfile.Staging(s);
            partySight.text=scouted?"6 SCOUTED  ·  "+visible+" IN SIGHT":secured?"CAMP BEYOND PARTY SIGHT":visible==0?"NO HOSTILES IN SIGHT"
                :visible==1?"1 HOSTILE IN SIGHT":visible+" HOSTILES IN SIGHT";
            partySight.EnableInClassList("has-hostiles",visible>0);
            if(s.Encounter!=null){
                if(!pendingOpening)return;
                var opening=s.SourceApproach.Opening;
                approachTitle.text="OPENING";
                var target=opening.Intent.Target;
                string subject=target==""?"Target pending":CampfireSourceScenario.Enemies.Contains(target)&&!PartyCanObserve(target)?"Target out of sight":Name(target);
                approachHint.text=Name(opening.Intent.Actor)+" · "+AbilityTitle(opening.Intent.Kind)+" · "+subject;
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
                approachStatus.text=ownTurn?(target==""?"Choose your target":"Target selected"):Name(opening.Intent.Actor)+" · awaiting turn";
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
            bool choosing=phase==CampfireApproachPhase.InitiativeChoice;
            if(s.Encounter==null){
                turn.text=choosing?"INITIATIVE":secured?"SECURED PREPARATION":"APPROACH";
                selectionHint.text=choosing?"Resolve initiative":CanIssueWorldIntent?"Select 1–4 · click to position":"Preparation in progress";
                abilityTitle.text=choosing?"RESOLVE INITIATIVE":"PREPARATION & ABILITIES";
                approachTitle.text=choosing?"INITIATIVE ORDER":secured?"PREPARATION":scouted?"STAGING":"APPROACH";
                var pending=s.SourceApproach.PendingActivity;
                var depart=options.FirstOrDefault(c=>c.Kind==CommandKind.BeginCampfireApproach);
                bool sneaking=phase==CampfireApproachPhase.Approach&&selected==CampfireSourceRosterContent.Thief;
                bool attempted=sneaking&&s.SourceApproach.Activities.Any(a=>a.Revision>s.SourceApproach.BeginRevision
                    &&a.Command.Actor==selected&&a.Command.Kind==CommandKind.Hide&&a.Status==SourceApproachActivityStatus.Completed);
                approachHint.text=choosing?"Order tied companions. Initiative is already rolled."
                    :pending!=null?"Finish or cancel preparation before advancing."
                    :WatchDecision?"Prepare poisons before changing gear or advancing time."
                    :s.SourcePoison.Active!=null?"Finish the Watch to prepare the Thief’s three doses."
                    :secured&&UnusedFirstBatch?"Choose a coating or keep the doses before entering."
                    :secured&&depart==null?"Finish the current step or preparation to unlock Enter campsite."
                    :secured&&scouted?"Enter to position your party. Amber rings mark scouted enemies."
                    :secured?"Enter the campsite, then click open ground to approach."
                    :scouted&&attempted?"Hide attempted. Move into reach, then choose your opening attack."
                    :scouted&&sneaking?"Hide for a stealth check, then move into striking distance."
                    :scouted?"Position all four freely. Choose an opening to roll initiative."
                    :attempted?"Hide attempted. Leaving cover can start combat before you see an enemy."
                    :sneaking&&options.Any(c=>c.Kind==CommandKind.Hide)?"Hide behind cover, then move or declare your ambush."
                    :sneaking?"Stay behind cover. Wait for your next action to try Hide."
                    :visible==0?"Move companions with a click. Detection starts initiative."
                    :"Position your companions or choose an opening. Detection starts initiative.";
                approachStatus.text=pending!=null&&pending.Status.ToString()=="Pending"
                    ?Name(pending.Command.Actor)+" · "+AbilityTitle(pending.Command.Kind)+" in progress"
                    :s.WorldTraversals.Length>0?"Current step unfinished"
                    :(secured?"":"Elapsed: ")+TimeSpan.FromSeconds((double)s.RuleClock.Numerator/s.RuleClock.Denominator).ToString(@"hh\:mm\:ss");
                approachPanel.tooltip=approachHint.text+"\n"+(s.WorldTraversals.Length>0?"Finish the current step before stationary preparation.":approachStatus.text);
                endTurn.Clear();
                if(depart!=null)AddButton(endTurn,"Enter\ncampsite",()=>ExecuteFromHud(depart),"primary-action").tooltip="Leave secured preparation and begin approaching the campsite. This does not move the party.";
                else Text(endTurn,choosing?"INITIATIVE\nCHOICE":"POSITION\n& PREPARE","turn-waiting");
            }
            approachButtons.Clear();
            AddButton(approachButtons,"Prepare",()=>ShowPreparationChoices(),"approach-button").tooltip="Equipment, poison and preparation choices";
            if(!choosing&&s.SourceApproach.PendingActivity==null&&s.WorldTraversals.Length==0)AddPoisonAccess();
            if(options.Any(c=>c.Kind==CommandKind.DeclareCampfireOpening&&c.CampfireOpening.Intent.Target==""))
                AddButton(approachButtons,"Begin ambush…",()=>ShowAmbushIntentChoices(),"approach-button");
            if(phase==CampfireApproachPhase.Approach&&selected==CampfireSourceRosterContent.Thief
                &&options.Any(c=>c.Kind==CommandKind.Hide))
                AddButton(approachButtons,"Hide",()=>OpenAbilityActions(CommandKind.Hide,CommandSource.Hud),"approach-button")
                    .tooltip="Action · 6 seconds. Stay behind cover and move before combat.";
            var progress=options.FirstOrDefault(c=>c.Kind==CommandKind.AdvanceClock);
            if(progress!=null&&s.SourcePoison.Active==null){
                if(s.SourceApproach.PendingActivity!=null){
                    if(!PreparationPlaybackActive)AddButton(approachButtons,"Resume preparation",ResumePreparationPlayback,"approach-button");
                }else AddButton(approachButtons,s.SourcePoison.Active!=null?"Finish preparation Watch":s.WorldTraversals.Any(e=>e.Status==WorldTraversalStatus.Moving)?"Finish current step":"Wait for next action",()=>ExecuteFromHud(progress),"approach-button");
            }
            foreach(var command in options.Where(c=>c.Kind.ToString().StartsWith("Cancel",StringComparison.Ordinal)
                ||c.Kind==CommandKind.ResumeWorldStep||c.Kind==CommandKind.SuspendWorldStep)){
                var captured=command;AddButton(approachButtons,command.Kind==CommandKind.SuspendWorldStep?"Pause movement":command.Kind==CommandKind.ResumeWorldStep?"Resume current step":AbilityTitle(command.Kind),()=>ExecuteFromHud(captured),"approach-button");
            }
            if(choosing){
                ShowContext("Choose initiative order");actions.Clear();
                foreach(var command in options.Where(c=>c.Kind==CommandKind.ResolveCampfireInitiativeTie)){
                    var captured=command;AddButton(actions,CommandLabel(command,s),()=>ExecuteFromHud(captured),"response-action");
                }
            }
        }

        private void ShowAmbushIntentChoices(CommandKind? kind=null)
        {
            CancelNavigation();RememberHudAnchor(approachPanel);ShowContext("Begin ambush");actions.Clear();
            Text(actions,CampfireScoutedProfile.Staging(presentation)?"Choose an opening to roll initiative now. Pick a target on your turn, or close this window and aim with a weapon icon first."
                :"Choose your opening action. Initiative rolls now. Movement and target selection happen on your turn.","empty-state");
            foreach(var c in options.Where(x=>x.Kind==CommandKind.DeclareCampfireOpening&&x.CampfireOpening.Intent.Target==""&&(!kind.HasValue||x.CampfireOpening.Intent.Kind==kind.Value))){
                var captured=c;var intent=c.CampfireOpening.Intent;
                string label=AbilityTitle(intent.Kind)+(intent.Kind==CommandKind.AttackMeleeWeapon?" · "+MeleeChoices(intent,presentation).Replace('\n',' '):"");
                AddButton(actions,label,()=>ExecuteFromHud(captured),"command-action");
            }
        }

        private void ShowPreparationChoices()
        {
            CancelNavigation();RememberHudAnchor(approachPanel);ShowContext("Equipment & preparation");
            actions.scrollOffset=UnityEngine.Vector2.zero;preparationWindowRequested=true;BuildPreparationWindow();
        }

        private bool PartyCanObserve(string actor)=>CampfireSourceScenario.Party.Contains(actor)
            ||CampfireTacticalWorld.CanDisplayActor(presentation,actor);
    }
}
#endif
