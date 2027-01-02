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

        // At zero the Thief may not yet have a lawful ordinary Start. Offer a
        // single explicit wait, then re-read the new options. Never queue a roll
        // through a cancellation, detection, another selection or session change.
        private Command OpeningHideWait()
        {
            var s=presentation;
            if(selected!=PoisonThief||!IsPreparing||!CampfireInfiltrationProfile.IsSelected(s)
                ||s.SourceApproach.Phase!=CampfireApproachPhase.Approach
                ||s.Revision!=s.SourceApproach.BeginRevision||s.RuleClock!=default(RuleTime)
                ||s.SourceApproach.PendingActivity!=null||s.WorldTraversals.Length!=0
                ||options.Any(c=>c.Kind==CommandKind.Hide))return null;
            var interval=s.WorldIntervals.SingleOrDefault(i=>i.ActorId==PoisonThief);
            if(interval==null||interval.LastStart>=0)return null;
            return options.FirstOrDefault(c=>c.Kind==CommandKind.AdvanceClock&&c.Actor==PoisonThief
                &&c.ExpectedRevision==s.Revision&&c.X>0&&c.Y>0&&new RuleTime(c.X,c.Y)<=new RuleTime(6));
        }

        private static string OpeningHideHelp(Command wait)
            =>"Wait "+((double)wait.X/wait.Y).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)
                +"s for the Thief, then attempt Hide · Action · 6s. Each dwarf checks separately.";

        private void WaitThenHide(Command wait)
        {
            var owner=session;
            showDoses=false;CancelNavigation();HideContext();HideAbilityTooltip();SetMenuVisible(false);
            ExecuteFromHud(wait,()=>{
                if(owner!=session||!isActiveAndEnabled||selected!=PoisonThief||partyStartQueued
                    ||!IsPreparing||presentation.SourceApproach.Phase!=CampfireApproachPhase.Approach
                    ||presentation.Revision!=wait.ExpectedRevision+1
                    ||!wait.MatchesReceipt(presentation.Receipts.LastOrDefault()))return;
                var hide=options.SingleOrDefault(c=>c.Kind==CommandKind.Hide&&c.Actor==PoisonThief
                    &&c.ExpectedRevision==presentation.Revision);
                if(hide!=null)ExecuteFromHud(hide);
                else SetPresentationHint("Hide is unavailable. Stay behind cover and check your next action.");
            });
        }

        // This describes the rule regardless of the result of Hide or surprise.
        private string BackstabHelp()=>CampfireCoordinatedProfile.IsSelected(presentation)
            ?"Hide, move within 5 ft and prepare Backstab. A companion can engage. Strike before you or the target move, or anyone disturbs it."
            :CampfirePincerProfile.IsSelected(presentation)
            ?"Backstab · While hidden, aim a finesse blade at a dwarf within 5 ft before initiative. Confirm on your first turn before moving or acting. The dwarf must still be surprised. Nobody can attack it first."
            :"For a backstab, Hide in camp and target a dwarf within 5 ft. If you evade that dwarf and act first, confirm the opening before moving or taking another action.";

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
            BuildCameraRail();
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
                approachTitle.text="QUEUED OPENING";
                var target=opening.Intent.Target;
                string subject=string.IsNullOrEmpty(target)?"Target pending":CampfireSourceScenario.Enemies.Contains(target)&&!PartyCanObserve(target)?"Target out of sight":Name(target);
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
                var execute=options.FirstOrDefault(c=>c.Id==opening.Intent.Id&&c.Kind==opening.Intent.Kind);
                approachStatus.text=!ownTurn?Name(opening.Intent.Actor)+" · awaiting turn"
                    :selected!=opening.Intent.Actor?"Select "+Name(opening.Intent.Actor)
                    :options.Any(c=>c.Kind==CommandKind.SelectCombatStance)?"Choose a stance first"
                    :CampfireSourceSession.HasPendingResponse(s)?"Resolve the response first"
                    :execute==null?"Opening unavailable":string.IsNullOrEmpty(target)?"Choose your target":"Confirm or discard";
                var openingForecast=ShotOdds(execute);
                if(openingForecast!=null)approachHint.text+=PositionTag(openingForecast);
                var warning=BackstabWarning(execute);
                if(warning!="")approachHint.text+=" · "+warning.Trim();
                approachPanel.tooltip=approachHint.text+". Initiative grants no free attack.";
                if(CampfirePincerProfile.IsSelected(s)&&opening.Intent.Actor==CampfireSourceRosterContent.Thief
                    &&opening.Intent.Kind==CommandKind.AttackMeleeWeapon&&target!=""){
                    approachHint.text+=ownTurn?" · Strike before moving or acting":" · Save the first strike for the Thief";
                    approachPanel.tooltip=BackstabHelp()+" You may resolve initiative ties and choose a stance first.";
                }
                if(!TurnControlsPinned&&selected!=opening.Intent.Actor)AddButton(approachButtons,"Select "+Name(opening.Intent.Actor),()=>SelectActor(opening.Intent.Actor),"approach-button");
                if(execute!=null&&string.IsNullOrEmpty(target)&&ownTurn&&selected==opening.Intent.Actor)AddButton(approachButtons,"Choose opening target",()=>ShowAbilityActions(opening.Intent.Kind),"approach-button");
                else if(execute!=null){
                    var executeButton=AddButton(approachButtons,"Execute opening",()=>Execute(execute),"approach-button");
                    if(openingForecast?.Exact==true&&openingForecast.AbilityLabel!="")
                        executeButton.tooltip=AttackTerms(openingForecast)+PositionTag(openingForecast)+"\n"+DefenseTerms(openingForecast);
                    else if(openingForecast!=null&&!openingForecast.Exact)
                        executeButton.tooltip="Odds unavailable. The defender’s response to Hide is private.";
                    if(warning!="")executeButton.tooltip+=warning;
                    if(openingForecast!=null)Text(approachButtons,OddsSummary(openingForecast),"opening-odds").pickingMode=PickingMode.Ignore;
                }
                var discard=options.FirstOrDefault(c=>c.Kind==CommandKind.DiscardCampfireOpening);
                if(discard!=null)AddButton(approachButtons,"Discard opening",()=>Execute(discard),"approach-button");
                return;
            }
            var phase=s.SourceApproach.Phase;
            bool choosing=phase==CampfireApproachPhase.InitiativeChoice;
            bool infiltration=CampfireInfiltrationProfile.IsSelected(s)&&phase==CampfireApproachPhase.Approach;
            var firstWait=OpeningHideWait();
            if(s.Encounter==null){
                turn.text=choosing?"INITIATIVE":secured?"SECURED PREPARATION":"APPROACH";
                selectionHint.text=choosing?"Resolve initiative":CanIssueWorldIntent?"Select 1–4 · click to position":"Preparation in progress";
                abilityTitle.text=choosing?"RESOLVE INITIATIVE":"PREPARATION & ABILITIES";
                approachTitle.text=choosing?"INITIATIVE ORDER":secured?"PREPARATION":infiltration?"INFILTRATION":scouted?"STAGING":"APPROACH";
                var pending=s.SourceApproach.PendingActivity;
                var depart=options.FirstOrDefault(c=>c.Kind==CommandKind.BeginCampfireApproach);
                bool thief=selected==CampfireSourceRosterContent.Thief;
                bool sneaking=phase==CampfireApproachPhase.Approach&&thief;
                bool attempted=sneaking&&s.SourceApproach.Activities.Any(a=>a.Revision>s.SourceApproach.BeginRevision
                    &&a.Command.Actor==selected&&a.Command.Kind==CommandKind.Hide&&a.Status==SourceApproachActivityStatus.Completed);
                bool canHide=sneaking&&options.Any(c=>c.Kind==CommandKind.Hide);
                approachHint.text=choosing?"Order tied companions. Initiative is already rolled."
                    :pending!=null?"Finish or cancel preparation before advancing."
                    :WatchDecision?"Prepare three doses or choose Skip before entering."
                    :s.SourcePoison.Active!=null?"Finish the Watch to prepare the Thief’s three doses."
                    :secured&&UnusedFirstBatch?"Apply a coating or choose Keep doses to enter."
                    :secured&&scouted&&thief&&depart!=null?"Enter the campsite, then use Hide before approaching."
                    :secured&&depart==null?"Finish the current step or preparation to unlock Enter campsite."
                    :secured&&scouted?"Enter to position your party. Amber rings mark scouted enemies."
                    :secured?"Enter the campsite, then click open ground to approach."
                    :firstWait!=null?"Wait + Hide to try stealth, or click the ground to move. Poison is optional."
                    :scouted&&attempted?"Hide attempted. Move within 5 ft and open with the Thief’s blade."
                    :scouted&&canHide?"Use Hide here, then move within 5 ft of your target."
                    :scouted&&sneaking&&s.WorldTraversals.Length>0?"Finish moving before you try Hide."
                    :scouted&&sneaking&&s.WorldIntervals.Any(i=>i.ActorId==selected&&i.ActionSpent)?"Wait for next action, then use Hide behind cover."
                    :scouted&&sneaking?"Stay behind cover and use Wait for next action to try Hide."
                    :scouted?"One opening for the party. Choose the Thief to try a backstab."
                    :attempted?"Hide attempted. Leaving cover can start combat before you see an enemy."
                    :canHide?"Hide behind cover, then move or declare your ambush."
                    :sneaking?"Stay behind cover. Wait for your next action to try Hide."
                    :visible==0?"Move companions with a click. Detection starts initiative."
                    :"Position your companions or choose an opening. Detection starts initiative.";
                approachStatus.text=pending!=null&&pending.Status.ToString()=="Pending"
                    ?Name(pending.Command.Actor)+" · Working"
                    :s.WorldTraversals.Length>0?"Step in progress"
                    :((infiltration||secured)&&CampfireWardProfile.IsSelected(s)?"Seed "+EncounterSeed+" · ":secured?"":"Elapsed: ")
                        +TimeSpan.FromSeconds((double)s.RuleClock.Numerator/s.RuleClock.Denominator).ToString(@"hh\:mm\:ss");
                if(!secured&&scouted&&CampfireCoordinatedProfile.IsSelected(s)&&pending==null&&s.WorldTraversals.Length==0){
                    var blade=CampfireCoordination.BackstabPlan(s);
                    if(blade!=null)approachHint.text="Backstab set · "+Name(blade.Target)+". Engage with another hero. Leave this dwarf undisturbed.";
                    else if(thief&&attempted)approachHint.text="Hide attempted · Get within 5 ft and choose Backstab to plan a strike.";
                    else if(!thief)approachHint.text="Set Overwatch and a hidden strike before choosing who engages.";
                }
                WatchStagingHint(s);
                approachPanel.tooltip=approachHint.text+"\n"+(s.WorldTraversals.Length>0?"Finish the current step before stationary preparation.":approachStatus.text);
                endTurn.Clear();
                if(depart!=null)AddButton(endTurn,WatchDecision?"Prepare\nor skip":UnusedFirstBatch?"Apply or\nkeep":"Enter\ncampsite",
                    ()=>ExecuteFromHud(depart),"primary-action").tooltip=WatchDecision||UnusedFirstBatch?approachHint.text:
                        "Leave secured preparation and begin approaching the campsite. This does not move the party.";
                else Text(endTurn,choosing?"INITIATIVE\nCHOICE":infiltration?"IN POSITION":"POSITION\n& PREPARE","turn-waiting");
            }
            approachButtons.Clear();
            AddButton(approachButtons,infiltration?"Gear":"Prepare",()=>ShowPreparationChoices(),"approach-button").tooltip="Equipment, poison and preparation choices";
            if(!choosing&&s.SourceApproach.PendingActivity==null&&s.WorldTraversals.Length==0)AddPoisonAccess();
            if(options.Any(c=>c.Kind==CommandKind.DeclareCampfireOpening&&c.CampfireOpening.Intent.Target==""))
                AddButton(approachButtons,"Begin ambush…",()=>ShowAmbushIntentChoices(),"approach-button");
            if(firstWait!=null){
                var hide=AddButton(approachButtons,"Wait + Hide",()=>OpenAbilityActions(CommandKind.Hide,CommandSource.Hud),"approach-button");
                hide.name="infiltrate-hide";
                hide.tooltip=OpeningHideHelp(firstWait);
            }else if(phase==CampfireApproachPhase.Approach&&selected==CampfireSourceRosterContent.Thief
                &&options.Any(c=>c.Kind==CommandKind.Hide))
                AddButton(approachButtons,"Hide",()=>OpenAbilityActions(CommandKind.Hide,CommandSource.Hud),"approach-button")
                    .tooltip=CampfirePincerProfile.IsSelected(s)?"Action · 6 seconds. "+BackstabHelp()
                        :scouted?"Action · 6 seconds. Try to hide, then approach and target a dwarf with the Thief’s weapon before rolling initiative."
                        :"Action · 6 seconds. Stay behind cover and move before combat.";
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
            Text(actions,CampfirePincerProfile.IsSelected(presentation)&&selected==CampfireSourceRosterContent.Thief
                ?"These openings roll initiative without a target. To try a backstab, close this window, use Hide and aim your finesse blade at a dwarf within 5 ft."
                :CampfireScoutedProfile.Staging(presentation)?"Choose an opening to roll initiative now. Pick a target on your turn, or close this window and aim with a weapon icon first."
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
