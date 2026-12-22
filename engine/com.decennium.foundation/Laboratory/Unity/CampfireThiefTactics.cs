#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Linq;
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        internal CampfireCunningPreview CunningAim {get;private set;}

        private string CunningHint(Command option,bool pointed)
        {
            CunningAim=option==null?null:session.PreviewCunning(option);
            if(CunningAim==null){
                pointerCaption=pointed?"Choose a marked, vacant space":"";
                return "Choose a marked space";
            }
            feedback.text="";
            var route=CunningAim;
            string surface=route.Fire?" · <color=#ff9267>Fire</color>":route.Uneven?" · Rough ground":"";
            pointerCaption="<color=#a8f3df><b>"+route.Cost+" ft</b></color> of "+route.Budget+" ft"+surface
                +"\nNo opportunity attacks";
            return route.Fire?"<color=#ffac7c>Move into fire</color>":"Click to move";
        }
    }

    public sealed partial class CampfireTacticalWorld
    {
        // Read-only display of native endpoints. No estimates or independent
        // pathfinding. The preview is discarded with the targeting mode.
        private void DrawCunningGuides(float width)
        {
            var fireAt=Position(CampfireApproachProfile.FireX(view.Snapshot),CampfireApproachProfile.FireY(view.Snapshot));
            var dx=Vector3.right*(Cell*.43f);
            var dz=Vector3.forward*(Cell*.43f);
            foreach(var cell in eligiblePoints){
                var p=cell+Vector3.up*.071f;
                bool fireCell=CampfireHazardProfile.IsSelected(view.Snapshot)&&cell==fireAt;
                var tint=fireCell?GuideHostile:GuideTeal;
                GuideQuad(p-dx-dz,p-dx+dz,p+dx+dz,p+dx-dz,FadeGuide(tint,fireCell?.18f:.057f));
                GuideDiamond(p,width*3.3f,FadeGuide(tint,.82f));
                GuideDiamond(p+Vector3.up*.009f,width*1.5f,new Color(.06f,.13f,.13f,.88f));
            }
            var aim=view.CunningAim;
            if(aim==null||!view.HasAim||!view.HighlightAim||!bodies.TryGetValue(CampfireSourceRosterContent.Thief,out var body))return;
            var start=body.Destination+Vector3.up*.105f;
            var ink=aim.Fire?GuideHostile:GuideTeal;
            foreach(var step in aim.Route){
                var end=Position(step.X,step.Y)+Vector3.up*.105f;
                var forward=(end-start).normalized;
                var side=Vector3.Cross(Vector3.up,forward)*width*2.6f;
                GuideBar(start,end,width*3.4f,new Color(.025f,.065f,.08f,.87f));
                GuideBar(start,end,width*1.6f,ink);
                var middle=Vector3.Lerp(start,end,.59f);
                GuideBar(middle+side,middle+forward*width*3.4f,width*1.5f,GuidePearl);
                GuideBar(middle-side,middle+forward*width*3.4f,width*1.5f,GuidePearl);
                start=end;
            }
            DrawReticle(start,ink,true,width);
        }

        // The animator follows each committed step, including corners. It never
        // moves through an uncommitted endpoint or queues a second command.
        private static void BindCunningStride(Body body,Snapshot state,bool reset)
        {
            body.CunningPoints=null;
            if(reset||body.Id!=CampfireSourceRosterContent.Thief||!CampfireCoordinatedProfile.IsSelected(state))return;
            var steps=state.TacticalMoves.Where(m=>m.ActorId==body.Id&&m.Kind==TacticalMoveKind.CunningMovement
                &&m.ResolvedRevision==state.Revision&&m.Status==TacticalMoveStatus.Completed).ToArray();
            if(steps.Length==0)return;
            body.CunningPoints=new Vector3[steps.Length+1];
            body.CunningPoints[0]=body.WalkStart;
            body.CunningDistance=0;
            for(int i=0;i<steps.Length;i++){
                var p=Position(steps[i].ToX,steps[i].ToY);
                body.CunningPoints[i+1]=p;
                body.CunningDistance+=Vector3.Distance(body.CunningPoints[i],p);
            }
            body.JoiningStride=false;body.ContinuingStride=false;
            body.WalkDuration=Mathf.Clamp(body.CunningDistance/9.6f,.18f,.88f);
        }

        private static Vector3 TraverseCunning(Body body,float fraction)
        {
            float remaining=body.CunningDistance*fraction;
            var path=body.CunningPoints;
            for(int i=1;i<path.Length;i++){
                var origin=path[i-1];var edge=path[i]-origin;
                float length=edge.magnitude;
                if(length<.001f)continue;
                if(remaining<=length){
                    body.Bearing=Quaternion.LookRotation(edge);
                    return origin+edge*(remaining/length);
                }
                remaining-=length;
            }
            return body.Destination;
        }

        private Material shadowVeil,arcaneVeil;
        private int thiefVeil=-1;
        private LineRenderer veilRune;
        // Indigo and a drifting ring denote actual magical invisibility. The
        // muted teal crouch denotes only the public attempt to Hide. Never
        // consult individual observers, even to change the cue's duration.
        private void SyncThiefVeil(Snapshot state,Body body)
        {
            if(body.Id!=CampfireSourceRosterContent.Thief)return;
            bool coordinated=CampfireCoordinatedProfile.IsSelected(state);
            if(!coordinated&&thiefVeil<0)return;
            int mode=!coordinated||body.Hp<=0?0:SourceThiefRules.Vanished(state)?2:SourceThiefRules.AttemptedHide(state)?1:0;
            if(mode>0)body.Label.text+=" · "+(mode==2?"Invisible":"Hide attempted");
            if(mode==thiefVeil)return;
            thiefVeil=mode;
            if(figureMaterial!=null){
                if(shadowVeil==null){
                    shadowVeil=Material("Thief • stalking",new Color(.43f,.68f,.68f,.78f),true);
                    arcaneVeil=Material("Thief • invisible",new Color(.94f,.83f,1f,.29f),true);
                    shadowVeil.mainTexture=arcaneVeil.mainTexture=figureMaterial.mainTexture;
                }
                var chosen=mode==2?arcaneVeil:mode==1?shadowVeil:figureMaterial;
                foreach(var renderer in body.Renderers){
                    if(!renderer||!(renderer is SkinnedMeshRenderer))continue;
                    var prior=renderer.sharedMaterial;
                    if(prior==figureMaterial||prior==shadowVeil||prior==arcaneVeil)renderer.sharedMaterial=chosen;
                }
            }
            if(mode==2&&veilRune==null){
                veilRune=Ring("Thief • Vanish",body.Root,.58f,new Color(.68f,.59f,1f,.88f));
                veilRune.widthMultiplier=.028f;
                veilRune.startColor=Color.white;
                veilRune.endColor=new Color(.56f,.82f,1,.09f);
            }
            if(veilRune!=null)veilRune.enabled=mode==2;
        }

        private void DriftVanishRune()
        {
            if(veilRune==null||!veilRune.enabled)return;
            float t=Time.unscaledTime;
            var ring=veilRune.transform;
            ring.localPosition=Vector3.up*(.09f+.08f*Mathf.Sin(2.7f*t));
            ring.localRotation=Quaternion.Euler(7,88*t,0);
        }
    }
}
#endif
