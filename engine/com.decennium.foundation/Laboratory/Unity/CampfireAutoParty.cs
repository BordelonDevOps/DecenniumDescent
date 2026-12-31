#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        private Button partySwitch;
        private VisualElement partySetup;
        private Label partyNote;
        private CampfirePointAndClick partyRoute;
        private bool partyAuto,partySetupAllowed,partySkipGear;
        private int partyTakeoverFrame=-1;
        internal bool CancelledThisFrame=>partyTakeoverFrame==Time.frameCount;
        private bool partyStartQueued;
        internal bool OpeningHandoff {get;private set;}

        // An opening belongs to the player even if they normally reuse a stance.
        // The intent survives intermediate turns and mandatory responses.
        private bool OpeningNeedsPlayer
        {
            get{
                var s=presentation;
                var opening=s?.SourceApproach?.Opening;
                return s?.Encounter!=null&&opening?.Status==SourceOpeningIntentStatus.Pending
                    &&(CampfireSourceSession.NeedsOpeningDiscard(s)
                        ||responseActor==null&&s.Encounter.CurrentActor==opening.Intent.Actor
                        &&CampfireSourceScenario.Party.Contains(opening.Intent.Actor)
                        &&!CampfireSourceSession.HasPendingResponse(s));
            }
        }

        private void PauseForOpening()
        {
            OpeningHandoff=true;
            StopParty();
            var actor=presentation.SourceApproach.Opening.Intent.Actor;
            if(selected!=actor)SelectActor(actor);
            RefreshOpeningHandoff();
        }

        private void RefreshOpeningHandoff()
        {
            if(!OpeningHandoff||partyAuto||partyStartQueued||partySwitch==null)return;
            bool pending=OpeningNeedsPlayer;
            partySwitch.text=pending?"Your opening":"Resume Auto";
            partySwitch.tooltip=pending?"Finish the opening decision before resuming Auto Party."
                :"Resume Auto Party, or keep playing manually.";
            partySwitch.EnableInClassList("party-queued",true);
            if(!pending)return;
            string who=Name(presentation.SourceApproach.Opening.Intent.Actor);
            SetPresentationHint(CampfireSourceSession.NeedsOpeningDiscard(presentation)
                ?"Discard the unused opening to finish."
                :who+" \u00b7 "+approachStatus.text+". Auto Party paused.");
        }

        private void ExplainWatch()
        {
            OpenPoisonTray();
            // The poison tray covers the normal feedback toast.
            approachHint.text="Auto Party is off. Choose Prepare or Skip first.";
            SetPresentationHint(approachHint.text);
        }
        private readonly System.Collections.Generic.List<VisualElement> commandLocks=new System.Collections.Generic.List<VisualElement>();
        private string partyPreparationId;
        private long partyLastDispatch=-1;
        private int partyActions,partyQuietTurns;
        private float partyReady;
        public bool AutoPartyEnabled=>partyAuto;

        private const string PartyHelp="Auto Party handles combat and attempts Hide. You choose positioning and openings. Esc returns control.";
        private void BuildPartySwitch()
        {
            partySwitch=AddButton(cameraControls,"Auto Party · Off",ToggleParty,"camera-button");
            partySwitch.name="party-switch";
            var track=Box(partySwitch,"party-track","party-track");
            track.pickingMode=PickingMode.Ignore;
            Box(track,"party-knob","party-knob").pickingMode=PickingMode.Ignore;
            partySwitch.tooltip=PartyHelp;
            partyNote=Text(panel,"","party-note");
            partyNote.pickingMode=PickingMode.Ignore;
            partyNote.style.display=DisplayStyle.None;
            partySetup=Box(panel,"party-setup","hud-surface");
            Text(partySetup,"READY THE PARTY","party-setup-title");
            Text(partySetup,"The Soldier needs a free hand to reload. Setting the shield down leaves it here. Prepare equipment before coating the Thief’s weapon.","party-setup-copy");
            AddButton(partySetup,"Set down shield & load",()=>BeginParty(true),"command-action");
            AddButton(partySetup,"Keep gear · Skip equipment prep",()=>BeginParty(false,true),"command-action");
            AddButton(partySetup,"Cancel",()=>StopParty(),"back-actions");
            partySetup.style.display=DisplayStyle.None;
        }

        private bool ChoosingPartySetup=>partySetup!=null&&partySetup.style.display==DisplayStyle.Flex;

        // Keep the actual button and its pointer capture alive across a worker
        // dispatch. Loading still locks the entire HUD. Never enable a control
        // that was already disabled by its owner.
        private void LockCommandControls()
        {
            void Lock(VisualElement child){
                if(child==partySwitch||!child.enabledSelf)return;
                commandLocks.Add(child);
                child.SetEnabled(false);
            }
            foreach(var branch in panel.Children()){
                if(branch==cameraControls){foreach(var cameraButton in branch.Children())Lock(cameraButton);}
                else Lock(branch);
            }
        }

        private void UnlockCommandControls()
        {
            foreach(var control in commandLocks)control.SetEnabled(true);
            commandLocks.Clear();
        }

        private void QueuePartyStart(bool requested)
        {
            partyStartQueued=requested;
            if(partySwitch==null)return;
            partySwitch.tooltip=PartyHelp;
            partySwitch.EnableInClassList("party-queued",requested);
            partySwitch.text=requested?"Auto · Queued":"Auto Party · Off";
        }

        private void ToggleParty()
        {
            if(!isActiveAndEnabled||LoadingEncounter||BattleFinished||TurnLimitPaused||CombatLogOwnsInput)return;
            if(partyStartQueued){
                // The switch only withdraws the automation request. Escape and
                // secondary click also abandon the remaining manual route.
                QueuePartyStart(false);
                SetPresentationHint("Auto Party request cancelled.");
                RefreshOpeningHandoff();
                return;
            }
            if(partyAuto||ChoosingPartySetup){CancelPlayerIntent();return;}
            if(pendingCommand!=null){QueuePartyStart(true);return;}
            if(!CampfireCompletionProfile.IsSelected(presentation))return;
            if(OpeningNeedsPlayer){PauseForOpening();return;}
            if(AwaitingInterpose){
                SetMenuVisible(false);
                BeginParty(false);
                return;
            }
            if(IsTargeting||PreparationPlaybackActive||presentation.SourceApproach.PendingActivity!=null
                ||presentation.SourcePoison.Active!=null||presentation.WorldTraversals.Any(t=>t.Status==WorldTraversalStatus.Moving)){
                SetPresentationHint("Finish your current action before enabling Auto Party.");return;
            }
            SetMenuVisible(false);
            HideContext();
            if(WatchDecision){ExplainWatch();return;}
            showDoses=false;
            RefreshPoisonTray();
            if(CampfirePartyGuide.NeedsShieldSetDown(presentation)){
                partySetup.style.display=DisplayStyle.Flex;partySetup.BringToFront();return;
            }
            BeginParty(false);
        }

        private void BeginParty(bool allowShield,bool skipGear=false)
        {
            if(InputBusy||BattleFinished)return;
            if(WatchDecision){ExplainWatch();return;}
            OpeningHandoff=false;
            partySwitch.RemoveFromClassList("party-queued");
            partySwitch.tooltip=PartyHelp;
            SetPresentationHint("");
            partySetup.style.display=DisplayStyle.None;
            HoverTarget(null); // Release the manual preview when handing control to the party.
            partyAuto=true;partySetupAllowed=allowShield;partySkipGear=skipGear;partyLastDispatch=-1;
            partyActions=partyQuietTurns=0;partyReady=Time.realtimeSinceStartup+.45f;
            partyRoute=UnityEngine.Object.FindFirstObjectByType<CampfirePointAndClick>();
            panel.AddToClassList("automating");
            partySwitch.text="Auto Party · On";partySwitch.AddToClassList("party-on");
            UpdateInterposeControl();
            ShowPartyNote("Party ready  ·  Esc to take over");
        }

        private void ShowPartyNote(string text)
        {
            if(partyNote==null||!partyAuto)return;
            if(partyNote.text!=text)partyNote.text=text;
            partyNote.style.display=DisplayStyle.Flex;
        }

        private void StopParty(string message=null)
        {
            if(partyPreparationId!=null&&preparationId==partyPreparationId)ClearPreparationPlayback();
            partyPreparationId=null;
            partySkipGear=partyAuto=partySetupAllowed=false;
            partyLastDispatch=-1;
            QueuePartyStart(false);
            panel?.RemoveFromClassList("automating");
            partySwitch?.RemoveFromClassList("party-on");
            UpdateInterposeControl();
            if(partySetup!=null)partySetup.style.display=DisplayStyle.None;
            if(partyNote!=null)partyNote.style.display=DisplayStyle.None;
            if(message!=null)SetPresentationHint(message);
            RefreshOpeningHandoff();
        }

        private void TickParty()
        {
            if(!partyAuto||InputBusy||BattleFinished||panel==null||session==null)return;
            if(panel.ClassListContains("menu-open")||IsTargeting||PreparationPlaybackActive
                ||partyRoute!=null&&partyRoute.Active||Time.realtimeSinceStartup<partyReady
                ||Time.realtimeSinceStartup<nextEnemy||FrontlineImpactTarget!=null)return;
            var s=presentation;
            if(s==null||!CampfireCompletionProfile.IsSelected(s)){StopParty();return;}
            if(s.Revision==partyLastDispatch){StopParty("Auto Party paused. Choose your next action.");return;}
            bool prep=s.Encounter==null;
            string actor;
            if(prep){
                if(s.SourceApproach.PendingActivity!=null||s.SourcePoison.Active!=null||s.WorldTraversals.Length!=0)return;
                if(s.SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice){
                    ShowPartyNote("Choose initiative order");return;
                }
                if(contextPanel.style.display==DisplayStyle.Flex||WatchDecision||ChoosingDoses)return;
                actor=partySkipGear&&s.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation
                    ?null:CampfirePartyGuide.PreparationActor(s,partySetupAllowed);
                if(actor==null){
                    if(UnusedFirstBatch){ShowPartyNote("Your move  ·  Choose a coating");OpenPoisonTray();return;}
                    ShowPartyNote(s.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation
                        ?"Your move  ·  Enter campsite":"Your move  ·  Position the party");
                    return;
                }
            }else{
                partySetupAllowed=false;
                if(CampfireSourceSession.HasAutomaticDecision(s)){
                    ShowPartyNote(automaticEnemies.value?"Enemy turn":"Enemy turn paused  ·  Enable Auto enemies in the menu");return;
                }
                if(OpeningNeedsPlayer){PauseForOpening();return;}
                actor=responseActor??s.Encounter.CurrentActor;
                if(!CampfireSourceScenario.Party.Contains(actor)){StopParty("Resolve the pending choice.");return;}
            }
            if(selected!=actor){
                CancelNavigation();selected=actor;Refresh(false);
                if(!partyAuto||selected!=actor||presentation.Revision!=s.Revision)return;
            }
            var command=prep?CampfirePartyGuide.PreparationAction(s,actor,options.ToArray(),partySetupAllowed)
                :CampfirePartyGuide.CombatAction(s,actor,options);
            if(command==null||!options.Contains(command)){
                StopParty("Manual control · "+Name(actor)+" needs your input.");return;
            }
            if(command.Kind==CommandKind.EndRegularTurn){
                if(++partyQuietTurns>4){StopParty("Auto Party paused. Choose a new position.");return;}
                partyActions=0;
            }else{
                if(command.Kind!=CommandKind.SelectCombatStance)partyQuietTurns=0;
                if(++partyActions>24){StopParty("Auto Party paused. Review the next action.");return;}
            }
            partyLastDispatch=s.Revision;
            partyPreparationId=prep?command.Id:null;
            string action=command.Kind==CommandKind.AdvanceClock?"Wait for action":AbilityTitle(command.Kind);
            ShowPartyNote(Name(actor)+"  ·  "+action);
            ExecuteCurrentOption(command,CommandSource.Party);
        }
    }
}
#endif
