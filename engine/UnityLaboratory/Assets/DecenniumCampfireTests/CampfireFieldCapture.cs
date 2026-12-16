#if UNITY_EDITOR && DECENNIUM_TEST_ONLY
// Batch Editor only. Run with -executeMethod CampfireFieldCapture.Start (omit -quit and -nographics).
// Only a brand new scene/session. No save or load, no external player input.
using System;
using System.Linq;
using System.Reflection;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class CampfireFieldCapture
{
    const string Key="Decennium.Campfire.FieldCapture";
    static int last=-1,walk;
    static bool inBattle,framed,following,gearStarted;
    static readonly bool GearStudy=Environment.GetCommandLineArgs().Contains("-campfireGearStudy");
    static string target;
    static double since;
    static bool busy;
    static RenderTexture scene;
    static Camera cam;
    public static void Start()
    {
        if(!Application.isBatchMode||EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/DecenniumTestOnly/CampfireAmbush3D.unity");
        SessionState.SetBool(Key,true);
        SessionState.SetFloat(Key+".start",(float)EditorApplication.timeSinceStartup);
        Bind();
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Bind()
    {
        if(Application.isBatchMode&&SessionState.GetBool(Key,false)){
            EditorApplication.update-=Capture;
            EditorApplication.update+=Capture;
        }
    }

    static void Finish(int code)
    {
        EditorApplication.update-=Capture;
        SessionState.EraseBool(Key);
        if(cam)cam.targetTexture=null;
        if(scene)scene.Release();
        EditorApplication.Exit(code);
    }

    // Same camera and target on each run. A blocking pixel read waits for the
    // graphics queue. This measures Editor render + readback, not player FPS.
    static void MeasureFrame(int revision)
    {
        var active=RenderTexture.active;
        var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);
        try{
            var elapsed=new double[21];
            var watch=new System.Diagnostics.Stopwatch();
            for(int i=-4;i<elapsed.Length;i++){
                watch.Restart();
                cam.Render();
                RenderTexture.active=scene;
                pixel.ReadPixels(new Rect(640,360,1,1),0,0,false);
                watch.Stop();
                if(i>=0)elapsed[i]=watch.Elapsed.TotalMilliseconds;
            }
            Array.Sort(elapsed);
            Debug.Log(FormattableString.Invariant($"Field render r{revision} 1280x720 n={elapsed.Length} medianMs={elapsed[10]:F3} p95Ms={elapsed[19]:F3}"));
        }finally{
            RenderTexture.active=active;
            UnityEngine.Object.Destroy(pixel);
        }
    }

    static void Capture()
    {
        if(busy)return;
        busy=true;
        try{
            double now=EditorApplication.timeSinceStartup;
            if(now-SessionState.GetFloat(Key+".start",0)>160)throw new TimeoutException("capture timed out");
            if(!EditorApplication.isPlaying||!Application.isPlaying)return;
            AudioListener.pause=true;
            var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
            if(view==null||view.Snapshot==null||view.InputBusy)return;
            if(cam==null){
                cam=Camera.main??UnityEngine.Object.FindFirstObjectByType<Camera>();
                if(!cam)return;
                scene=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                scene.Create();
                cam.targetTexture=scene;
            }
            int revision=(int)view.Revision;
            if(last!=revision){
                Debug.Log("Field r"+revision+" "+view.SelectedActor+" at frame "+Time.frameCount);
                last=revision;
                since=now;return;
            }
            if(now-since<(revision==0?2.0:revision==4||revision==7?2.5:revision>8?.125:1.1))return;
            var doc=view.GetComponent<UIDocument>();
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            void Shot(string name){
                cam.Render();
                CampfireOffscreen.Capture(doc,"../artifacts/campfire-polish/Field"+name+".png",1280,720,scene);
            }
            void Press(string id){
                var button=doc.rootVisualElement.Q<Button>(id)??doc.rootVisualElement.Query<Button>().ToList().First(b=>b.text==id);
                if(!button.enabledInHierarchy||button.resolvedStyle.display==DisplayStyle.None)throw new Exception("unavailable "+id);
                using(var evt=NavigationSubmitEvent.GetPooled()){
                    evt.target=button;
                    typeof(Clickable).GetMethod("Invoke",flags|BindingFlags.Public,null,new[]{typeof(EventBase)},null)
                        .Invoke(button.clickable,new object[]{evt});
                }
            }
            void Order(CommandKind kind){
                var command=view.AvailableOptions.First(c=>c.Kind==kind);
                typeof(CampfireAmbushView).GetMethod("ExecuteFromHud",flags).Invoke(view,new object[]{command,null});
            }
            var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
            if(GearStudy){
                if(!gearStarted){
                    if(revision!=0)throw new InvalidOperationException("Expected fresh equipment study.");
                    Press("poison-skip");
                    typeof(CampfireAmbushView).GetMethod("ToggleParty",flags).Invoke(view,null);
                    var consent=(VisualElement)typeof(CampfireAmbushView).GetField("partySetup",flags).GetValue(view);
                    if(consent.style.display!=DisplayStyle.Flex)throw new InvalidOperationException("Missing equipment choice.");
                    typeof(CampfireAmbushView).GetMethod("BeginParty",flags).Invoke(view,new object[]{true,false});
                    gearStarted=true;
                }else if(revision==10){
                    if(now-since<1.1)return;
                    if(!view.Snapshot.RepeatingCrossbows.Any(b=>b.LoadedBoltLots.Count==5))throw new InvalidOperationException("Gear not prepared.");
                    CampfireCastFrame.Capture(prepared:true);
                    Shot("Prepared");
                    Finish(0);
                }else if(revision>10)throw new InvalidOperationException("Unexpected automatic entry.");
                else if(view.Snapshot.SourceApproach?.PendingActivity!=null)Order(CommandKind.AdvanceClock);
                return;
            }
            if(revision>8&&view.Snapshot.Encounter!=null){
                if(following){
                    // Allow the same party guide to continue after the preview. Capture
                    // a real, observer-visible exchange only after its wind-up.
                    if(view.Snapshot.MeleeAttacks.Any(a=>!a.Pending&&a.ResolvedRevision==revision)
                        &&typeof(CampfireTacticalWorld).GetField("impactActor",flags).GetValue(world)!=null){
                        if(now-since<.145)return;
                        Shot("Strike");MeasureFrame(revision);CampfireCastFrame.Capture(true);Debug.Log("Visible exchange r"+revision);Finish(0);return;
                    }
                    if(revision>110||view.BattleFinished)throw new Exception("No visible melee exchange");
                    return;
                }
                if(revision>135||view.BattleFinished)throw new InvalidOperationException("No observed attack preview.");
                if(!inBattle){
                    inBattle=true;
                    typeof(CampfireAmbushView).GetMethod("ToggleParty",flags).Invoke(view,null);
                    return;
                }
                if(target!=null){
                    if(now-since<1.15)return;
                    var enemy=view.Snapshot.Actors.Single(a=>a.Id==target);
                    view.PreviewAbilityTarget(target,enemy.X,enemy.Y);
                    view.HoverTarget(target);
                    typeof(CampfireTacticalWorld).GetMethod("LateUpdate",flags).Invoke(world,null);
                    if(!view.AimIsValid&&!view.AimCanAttemptApproach)throw new Exception("Aim lost");
                    Shot("Target");
                    Debug.Log("Fresh target r"+revision+" "+view.TargetingKind+" valid="+view.AimIsValid+" approach="+view.AimCanAttemptApproach);
                    following=true;view.CancelNavigation();return;
                }
                if(!view.CanIssueWorldIntent)return;
                foreach(var id in CampfireSourceScenario.Enemies){
                    if(!view.BeginPrimaryAttackTarget(id))continue;
                    if(view.AimIsValid||view.AimCanAttemptApproach){
                        target=id;since=now;
                        world.FocusCampsite();
                        return;
                    }
                    view.CancelNavigation();
                }
                return;
            }
            void Walk(){
                if(view.Snapshot.WorldTraversals.Length!=0){Order(CommandKind.AdvanceClock);return;}
                if(walk>=24)throw new InvalidOperationException("No encounter");
                view.SelectActor(new[]{CampfireSourceRosterContent.Thief,CampfireSourceRosterContent.Cleric,
                    CampfireSourceRosterContent.Soldier,CampfireSourceRosterContent.Paladin}[walk++%4]);
                var step=view.AvailableOptions.Single(c=>c.Kind==CommandKind.BeginWorldStep&&c.X==1&&c.Y==0);
                view.ExecuteRouteStep(step,()=>{});
            }
            since=now;
            switch(revision){
                case 0:CampfireCastFrame.Capture();Shot("First");MeasureFrame(revision);Press("poison-begin");break;
                case 1:Press("poison-finish");break;
                case 2:Shot("Wait");Press("poison-wait");break;
                case 3:Shot("Picker");Press("coat-poison.bloodleech-"+CampfireSourceRosterContent.Thief+".shortsword.1");break;
                case 4:case 7:Order(CommandKind.AdvanceClock);break;
                case 5:Shot("Coated");Press("Enter\ncampsite");break;
                case 6:Press("Hide");break;
                case 8:
                    if(framed){
                        Shot("Focus");Walk();break;
                    }
                    Shot("Sneak");
                    // Ask the existing preview for a visible route to a ground cell, without committing movement.
                    typeof(CampfireTacticalWorld).GetMethod("ShowPointerRoute",flags)
                        .Invoke(world,new object[]{8,2,null,Vector2.zero,false});
                    typeof(CampfireTacticalWorld).GetMethod("LateUpdate",flags).Invoke(world,null);
                    Shot("Route");framed=true;world.FocusSelectedActor();break;
                case 10:Shot("Step");Walk();break;
                default:Walk();break;
            }
        }catch(Exception ex){Debug.LogException(ex);Finish(1);}
        finally{busy=false;}
    }
}
#endif
