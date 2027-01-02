#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        internal enum CameraRequest { Left,Right,Target,Free }
        internal event Action<CameraRequest> CameraRequested;
        private Button cameraMode;
        private bool cameraTarget;

        private void BuildCameraRail()
        {
            var rail=Box(cameraControls,"camera-rail","camera-rail");
            AddButton(rail,"‹",()=>CameraRequested?.Invoke(CameraRequest.Left),"orbit-step").tooltip="Rotate left · Q";
            cameraMode=AddButton(rail,"Follow",()=>{
                if(cameraTarget)CameraRequested?.Invoke(CameraRequest.Target);
                else followAction.value=!FollowAction;
            },"orbit-mode");
            AddButton(rail,"›",()=>CameraRequested?.Invoke(CameraRequest.Right),"orbit-step").tooltip="Rotate right · E";
        }
        internal void SetCameraFollow(bool enabled)
        {
            followAction?.SetValueWithoutNotify(enabled);
            RefreshCameraRail();
        }
        internal void ShowCameraTarget(bool active)
        {
            if(cameraTarget==active)return;
            cameraTarget=active;
            RefreshCameraRail();
        }
        private void RefreshCameraRail()
        {
            if(cameraMode==null)return;
            cameraMode.text=cameraTarget?"Target":FollowAction?"Following":"Free cam";
            cameraMode.tooltip=cameraTarget?"Center on your aim · T":FollowAction?"Switch to free camera":"Resume following combat";
            cameraMode.EnableInClassList("aim-held",cameraTarget);
        }
        internal bool HasSelectedShot=>heldPreview!=null;

        // A bookmark of a visible aim, never an action to submit. A load can
        // replace the entire history at the same revision. Bind both owners.
        internal readonly struct AimBookmark
        {
            private readonly Snapshot state;
            private readonly IReadOnlyList<Command> choices;
            private readonly string actor,mode;
            private readonly CommandKind? kind;
            internal readonly string Target;
            internal readonly int X,Y;
            internal readonly bool Ground;
            internal bool Held=>state!=null;
            internal AimBookmark(CampfireAmbushView hud)
            {
                state=hud.Snapshot;choices=hud.AvailableOptions;
                actor=hud.SelectedActor;kind=hud.TargetingKind;mode=hud.TargetMode;
                Ground=hud.IsGroundTargeting;Target=Ground?null:hud.AimedActor;
                X=hud.AimedX;Y=hud.AimedY;
            }
            internal bool Matches(string target,int x,int y)=>Ground?X==x&&Y==y:Target!=null&&Target==target;
            internal bool Current(CampfireAmbushView hud)=>Held&&hud.CanIssueWorldIntent&&hud.HasAim
                &&hud.IsTargeting&&hud.HighlightAim&&hud.aimRevision==hud.Revision
                &&state==hud.Snapshot&&ReferenceEquals(choices,hud.AvailableOptions)
                &&actor==hud.SelectedActor&&kind==hud.TargetingKind&&mode==hud.TargetMode
                &&Ground==hud.IsGroundTargeting&&Matches(hud.AimedActor,hud.AimedX,hud.AimedY);
        }
    }

    public sealed partial class CampfireTacticalWorld
    {
        private CampfireAmbushView.AimBookmark cameraAim;
        private int cameraInputFrame=-1,aimUnderPointerFrame=-1;
        private bool CameraTravelling=>IsWaystation&&(cameraInputFrame==Time.frameCount||
            (displayedFocus-focus).sqrMagnitude>.0001f||Mathf.Abs(displayedZoom-zoom)>.005f||
            Mathf.Abs(Mathf.DeltaAngle(displayedYaw,yaw))>.05f);

        private void StopCameraEase()
        {
            focus=displayedFocus;yaw=displayedYaw;zoom=displayedZoom;
            focusVelocity=Vector3.zero;yawVelocity=zoomVelocity=0;
            manualPan=wasManualPan=false;
        }
        private void CameraControl(CampfireAmbushView.CameraRequest request)
        {
            if(!IsWaystation||view.FireOwnsInput||view.CombatLogOpen||view.BattleFinished||view.TurnLimitPaused)return;
            if(request==CampfireAmbushView.CameraRequest.Free){
                StopCameraEase();ManualCamera();return;
            }
            if(request==CampfireAmbushView.CameraRequest.Target){
                if(!CurrentCameraAim(out var body))return;
                if(body!=null){FocusActor(body.Id);return;}
                ManualCamera();
                focus=AimCenter(view.TargetingKind,cameraAim.X,cameraAim.Y)+Vector3.up*.3f;
                focusVelocity=Vector3.zero;ClampFocus();return;
            }
            ManualCamera();
            yaw+=request==CampfireAmbushView.CameraRequest.Left?-30f:30f;
        }

        private void DropCameraAim()
        {
            cameraAim=default;aimUnderPointerFrame=-1;
            view.ShowCameraTarget(false);
        }
        private bool CurrentCameraAim(out Body body)
        {
            body=null;
            // The bookmark belongs to the same immutable presentation and
            // the same live options. No lookup of a remembered enemy position.
            if(!cameraAim.Current(view)||navigation.Active||view.AutoPartyEnabled)return false;
            return cameraAim.Ground||bodies.TryGetValue(cameraAim.Target,out body)&&!body.Dead&&!body.Scouted
                &&body.Root.gameObject.activeInHierarchy&&body.PickCollider.enabled;
        }
        private void HoldCameraAim(bool underPointer=false)
        {
            if(!view.HasAim||!view.HighlightAim||!IsWaystation||cameraAim.Held)return;
            cameraAim=new CampfireAmbushView.AimBookmark(view);
            if(!CurrentCameraAim(out var body)||body!=null&&!CanDisplayActor(view.Snapshot,body.Id)){
                DropCameraAim();return;
            }
            view.ShowCameraTarget(true);
            if(underPointer&&UnityEngine.Rendering.OnDemandRendering.willCurrentFrameRender)
                aimUnderPointerFrame=Time.frameCount;
        }
        private void DrawCameraAim(Body body)
        {
            // Leaving the hit area invalidates the rendered pointer forecast,
            // but neither the intent nor the outline belongs to a screen pixel.
            pointerShot=shownShot=default;aimUnderPointerFrame=-1;
            ClearPointerPreview();
            view.ShowFireWarning(false);
            ShowAimPreview(body,cameraAim.X,cameraAim.Y);
            UpdateHoverTarget(body?.Id);
        }
        private void SuspendPointer()
        {
            if(CurrentCameraAim(out var body))DrawCameraAim(body);
            else {ClearWorldAim();UpdateHoverTarget(null);}
        }
        private bool KeepCameraAim(Body pointed,Vector2 point,int x,int y,bool onGround,bool click)
        {
            if(!CurrentCameraAim(out var held))return false;
            if(WatchAim(view.TargetingKind)){x--;y--;}
            bool same=(!cameraAim.Ground||onGround)&&cameraAim.Matches(pointed?.Id,x,y);
            if(same){
                // For one-click spells and opening declarations, also require a
                // live frame back on this same subject after leaving the cursor.
                if(!click||aimUnderPointerFrame==Time.frameCount-1){
                    if(UnityEngine.Rendering.OnDemandRendering.willCurrentFrameRender)
                        aimUnderPointerFrame=Time.frameCount;
                    if(click)DropCameraAim();
                    return false;
                }
            }
            if(!click||(!onGround&&cameraAim.Ground)||(pointed==null&&!cameraAim.Ground)){
                DrawCameraAim(held);
                if(!same&&(cameraAim.Ground?onGround:pointed!=null))
                    view.SetWorldPointerHint("Aim held · click to change target",point);
                return true;
            }
            // A click on a different dwarf or cell after an orbit only retargets.
            // Even if the old pixel now has a legal command it cannot execute it.
            if(!same){
                view.PreviewAbilityTarget(pointed?.Id,x,y);
                DropCameraAim();HoldCameraAim();
                if(!view.HighlightAim){
                    // An out-of-reach foe may admit an approach. Show that choice
                    // or its blocked reason, never start moving on this click.
                    UpdateHoverTarget(pointed?.Id);ShowAimPreview(pointed,x,y);
                    view.ShowTargetHint(view.TargetingPointerHint,point,this);
                    return true;
                }
            }
            var shot=view.ArmedShot;
            if(shot!=null)view.MarkShotPreview(shot);
            ShowAimPreview(pointed,x,y);UpdateHoverTarget(pointed?.Id);
            view.ShowTargetHint(view.TargetingPointerHint,point,this);
            ObserveShotPointer(view.PointerForecastOption,pointed);
            if(UnityEngine.Rendering.OnDemandRendering.willCurrentFrameRender)aimUnderPointerFrame=Time.frameCount;
            return true;
        }
    }
}
#endif
