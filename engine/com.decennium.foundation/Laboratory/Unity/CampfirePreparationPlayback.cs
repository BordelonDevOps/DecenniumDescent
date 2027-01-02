#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Globalization;
using System.Linq;
using BigInteger=System.Numerics.BigInteger;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        private CampfireSourceSession preparationSession;
        private string preparationId,preparationFingerprint,preparationActor;
        private long preparationRevision;
        private float preparationVisualElapsed;
        private bool preparationPaused;
        private VisualElement preparationPlaybackPanel;
        private Label preparationPlaybackTitle;
        private ProgressBar preparationPlaybackProgress;
        private Button preparationPlaybackPause,preparationPlaybackCancel;
        private const float PreparationVisualDuration=1.2f;
        public bool PreparationPlaybackActive=>preparationId!=null&&preparationSession==session;

        // Animation time is presentation only. The label reports the native action cost;
        // it never represents elapsed native time before the exact clock command commits.
        private static RuleTime PreparationRemaining(Snapshot s,SourceApproachActivityRecord pending)
            =>RuleTime.FromFraction((BigInteger)pending.DueAt.Numerator*s.RuleClock.Denominator
                -(BigInteger)s.RuleClock.Numerator*pending.DueAt.Denominator,
                (BigInteger)pending.DueAt.Denominator*s.RuleClock.Denominator);

        private void NotifyPreparationCommand(Command command,Snapshot before,Snapshot after)
        {
            var pending=after.SourceApproach?.PendingActivity;
            if(pending!=null&&before.SourceApproach?.PendingActivity==null
                &&pending.Command.Id==command.Id&&pending.Command.Kind==command.Kind&&pending.Command.Actor==command.Actor
                &&pending.Revision==after.Revision&&pending.Command.Actor==selected)
                ArmPreparationPlayback(after,pending);
            else if(PreparationPlaybackActive&&(pending==null||pending.Command.Id!=preparationId||after.Revision!=preparationRevision))
                ClearPreparationPlayback();
        }

        private void ArmPreparationPlayback(Snapshot s,SourceApproachActivityRecord pending)
        {
            if(s.Encounter!=null||!CampfireApproachProfile.IsSelected(s)||pending.Status!=SourceApproachActivityStatus.Pending)return;
            preparationSession=session;preparationId=pending.Command.Id;preparationFingerprint=pending.CommandFingerprint;
            preparationActor=pending.Command.Actor;preparationRevision=s.Revision;preparationVisualElapsed=0;preparationPaused=false;
        }

        public void ResumePreparationPlayback()
        {
            if(InputBusy)return;
            var pending=presentation?.SourceApproach?.PendingActivity;
            if(pending==null||presentation.Encounter!=null)return;
            if(selected!=pending.Command.Actor)SelectActor(pending.Command.Actor);
            ArmPreparationPlayback(presentation,pending);
            if(PreparationPlaybackActive)SetPresentationHint("Preparation resumed.");
            contextPanel.style.display=DisplayStyle.None;
            RefreshApproachControls();
        }

        private void ClearPreparationPlayback()
        {
            preparationSession=null;preparationId=null;preparationFingerprint=null;preparationActor=null;
            preparationVisualElapsed=0;preparationPaused=false;
        }

        // Both scene scripts update, and a focused UI control can also deliver
        // Escape. Claim the gesture once, before playback or any new order.
        private long intentGeneration;
        internal bool ConsumeCancelInput()
        {
            if(partyTakeoverFrame==Time.frameCount)return true;
            if(CombatLogOwnsInput||LoadingEncounter||BattleFinished||TurnLimitPaused)return false;
            if(UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame!=true
                &&UnityEngine.InputSystem.Mouse.current?.rightButton.wasPressedThisFrame!=true)return false;
            CancelPlayerIntent();
            return true;
        }

        public void CancelPlayerIntent()
        {
            if(partyTakeoverFrame==Time.frameCount||CombatLogOwnsInput||LoadingEncounter)return;
            partyTakeoverFrame=Time.frameCount;
            intentGeneration++;
            if(firePrompt!=null){CancelNavigation();SetPresentationHint("Movement cancelled.");return;}
            bool queued=partyStartQueued;
            if(queued)QueuePartyStart(false);
            bool takeover=ChoosingPartySetup||partyAuto;
            if(takeover)StopParty();
            if(InputBusy){
                // A submitted step belongs to the simulation. Only abandon its tail.
                var route=partyRoute!=null?partyRoute:UnityEngine.Object.FindFirstObjectByType<CampfirePointAndClick>();
                route?.StopAfterCurrentStep();
                ClearPreparationPlayback();
                SetPresentationHint(queued&&route!=null&&route.Active?"Auto cancelled. Stopping after this step."
                    :queued?"Auto cancelled. Current action continues."
                    :takeover?"Manual control after the current action."
                    :route!=null&&route.Active?"Stopping after this step.":"Action already submitted.");
                return;
            }
            if(takeover){
                CancelNavigation();RefreshApproachControls();
                SetPresentationHint("Manual control.");
                return;
            }
            if(panel!=null&&panel.ClassListContains("menu-open")){SetMenuVisible(false);return;}
            if(editingStance){editingStance=false;RefreshStanceControls(presentation);return;}
            if(ChoosingDoses&&poisonTray?.style.display==DisplayStyle.Flex){
                showDoses=false;RefreshPoisonTray();return;
            }
            if(IsTargeting){
                SetPresentationHint("Targeting cancelled.");
                CancelNavigation();HoverTarget(null);HideAbilityTooltip();
                RefreshOpeningHandoff();
                return;
            }
            // Dismissing a preview is never authority to cancel a paid activity.
            // Keep its explicit Cancel button, the response or the opening available.
            if(presentation?.SourceApproach?.PendingActivity!=null){
                preparationPaused=true;
                SetPresentationHint("Preparation paused. Resume or cancel the action.");
                return;
            }
            CancelNavigation();HoverTarget(null);HideContext();
            RefreshOpeningHandoff();
        }

        private void EnsurePreparationPlaybackPanel()
        {
            if(preparationPlaybackPanel?.panel!=null||panel?.panel==null)return;
            preparationPlaybackPanel=Box(panel,"campfire-preparation-playback","preparation-playback");
            preparationPlaybackPanel.AddToClassList("hud-surface");
            preparationPlaybackTitle=Text(preparationPlaybackPanel,"","preparation-playback-title");
            preparationPlaybackProgress=new ProgressBar{lowValue=0,highValue=100,title="",pickingMode=PickingMode.Ignore};
            preparationPlaybackProgress.AddToClassList("preparation-playback-progress");preparationPlaybackPanel.Add(preparationPlaybackProgress);
            var controls=Box(preparationPlaybackPanel,"preparation-playback-controls","preparation-playback-buttons");
            preparationPlaybackPause=AddButton(controls,"Pause",()=>{
                if(!PreparationPlaybackActive)ResumePreparationPlayback();
                else{
                    preparationPaused=!preparationPaused;
                    SetPresentationHint(preparationPaused?"Preparation paused.":"Preparation resumed.");
                }
            });
            preparationPlaybackCancel=AddButton(controls,"Cancel",()=>{
                var pending=presentation?.SourceApproach?.PendingActivity;if(pending==null)return;
                if(selected!=pending.Command.Actor)SelectActor(pending.Command.Actor);
                var cancel=options.FirstOrDefault(c=>c.Kind==CommandKind.CancelCampfireActivity&&c.Target==pending.Command.Id);
                ClearPreparationPlayback();if(cancel!=null)ExecuteFromHud(cancel);
            });
        }

        private void TickPreparationPlayback()
        {
            if(session==null||panel==null)return;
            EnsurePreparationPlaybackPanel();if(preparationPlaybackPanel==null)return;
            var s=presentation;var pending=s.SourceApproach?.PendingActivity;
            bool visible=pending!=null&&s.Encounter==null;
            preparationPlaybackPanel.style.display=visible?DisplayStyle.Flex:DisplayStyle.None;
            if(!visible){ClearPreparationPlayback();return;}
            if(PreparationPlaybackActive&&(pending.Command.Id!=preparationId||pending.CommandFingerprint!=preparationFingerprint
                ||pending.Command.Actor!=preparationActor||selected!=preparationActor||s.Revision!=preparationRevision))ClearPreparationPlayback();
            bool menu=panel.ClassListContains("menu-open");
            bool paused=preparationPaused||menu||!Application.isFocused;
            var remaining=PreparationRemaining(s,pending);
            string seconds=((double)remaining.Numerator/remaining.Denominator).ToString("0.#",CultureInfo.InvariantCulture);
            preparationPlaybackTitle.text=Name(pending.Command.Actor)+" · "+AbilityTitle(pending.Command.Kind)+" · "+seconds+" s world time";
            preparationPlaybackPause.text=!PreparationPlaybackActive?"Resume":paused?"Resume":"Pause";
            preparationPlaybackPause.SetEnabled(!menu);
            preparationPlaybackProgress.value=PreparationPlaybackActive?Mathf.Clamp01(preparationVisualElapsed/PreparationVisualDuration)*100:0;
            preparationPlaybackPanel.tooltip="Time and results settle when this action completes. Cancelling preserves the costs already paid.";
            if(!PreparationPlaybackActive||paused)return;
            preparationVisualElapsed+=Mathf.Min(Time.unscaledDeltaTime,.1f);
            if(preparationVisualElapsed<PreparationVisualDuration)return;
            // Reacquire the exact current admitted command. Never cache a command, choose
            // the next action, auto-handle equipment, or advance a preparation Watch.
            var advance=options.FirstOrDefault(c=>c.Kind==CommandKind.AdvanceClock&&c.Actor==preparationActor
                &&c.X>0&&c.Y>0&&new RuleTime(c.X,c.Y)==remaining);
            string completedId=preparationId;ClearPreparationPlayback();
            if(advance==null){SetPresentationHint("Preparation paused. Resume when the action is available.");return;}
            ExecuteFromHud(advance,()=>{
                var result=presentation.SourceApproach.Activities.SingleOrDefault(a=>a.Command.Id==completedId);
                SetPresentationHint(result?.Status==SourceApproachActivityStatus.Completed?
                    (result.Command.Kind==CommandKind.Hide&&result.Command.Actor==CampfireSourceRosterContent.Thief
                        &&CampfireScoutedProfile.Staging(presentation)&&presentation.SourceApproach.Phase==CampfireApproachPhase.Approach
                        ?"Hide attempted. Move within 5 ft and aim your blade."
                        :result.Command.Kind==CommandKind.Hide?"Hide attempt complete. Stay behind cover."
                        :result.Command.Kind==CommandKind.ApplyPreparedPoison?CoatLabel(result.Command,presentation)+" coated."
                        :AbilityTitle(result.Command.Kind)+" complete.")
                    :result?.Status==SourceApproachActivityStatus.Cancelled?"Preparation interrupted. Already paid costs remain spent."
                    :"Preparation is still pending.");
            });
        }
    }
}
#endif
