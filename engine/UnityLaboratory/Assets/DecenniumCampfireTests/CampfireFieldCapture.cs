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
    static readonly bool Pincer=Environment.GetCommandLineArgs().Contains("-campfirePincer");
    static readonly bool GearStudy=Environment.GetCommandLineArgs().Contains("-campfireGearStudy");
    static string target;
    static double since;
    static bool busy;
    static readonly bool RecordMotion=Environment.GetCommandLineArgs().Contains("-campfireMotion");
    static MotionCapture movie;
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
        movie?.Dispose();movie=null;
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

    // Optional continuous visual proof. The game still owns real time, poses
    // and choices. Composite the current UI on the real camera, once per sample.
    private sealed class MotionCapture : IDisposable
    {
        readonly RenderTexture target;
        readonly Texture2D screen;
        readonly PanelSettings settings;
        readonly RenderTexture oldTarget;
        readonly PanelScaleMode oldMode;
        readonly float oldScale;
        readonly VisualElement root;
        readonly object panel;
        readonly MethodInfo apply,update,repaint,render;
        readonly object[] args={new Event{type=EventType.Repaint}};
        readonly string folder;
        readonly System.IO.StreamWriter log;
        double next;
        int count;
        Transform subject,hip,foot,hand,other;
        string actor;
        static MethodInfo Find(object instance,string method,params Type[] signature){
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly;
            for(var t=instance.GetType();t!=null;t=t.BaseType){
                var found=t.GetMethod(method,flags,null,signature,null);
                if(found!=null)return found;
            }
            throw new MissingMethodException(method);
        }
        public MotionCapture(UIDocument doc){
            folder=System.IO.Path.GetFullPath("../artifacts/campfire-motion-study/"+(Environment.GetCommandLineArgs().Contains("-campfireBaseline")?"baseline":"current"));
            System.IO.Directory.CreateDirectory(folder);
            log=new System.IO.StreamWriter(System.IO.Path.Combine(folder,"frames.tsv"));
            log.WriteLine("index\tseconds\tframe\trevision\tactor\tx\tz\tbearing\thipY\tfootL\tfootR\thandX\thandY\thandZ\tzoom\tcamX\tcamZ\timpact");
            settings=doc.panelSettings;
            if(EditorUtility.IsPersistent(settings))throw new InvalidOperationException("Expected a cloned panel.");
            root=doc.rootVisualElement;panel=root.panel;
            oldTarget=settings.targetTexture;oldMode=settings.scaleMode;oldScale=settings.scale;
            target=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            target.Create();
            screen=new Texture2D(1280,720,TextureFormat.RGB24,false);
            apply=Find(settings,"ApplyPanelSettings");update=Find(panel,"Update");
            repaint=Find(panel,"Repaint",typeof(Event));render=Find(panel,"Render");
            settings.targetTexture=target;settings.scaleMode=PanelScaleMode.ConstantPixelSize;settings.scale=1;
            apply.Invoke(settings,null);
        }
        public void Sample(CampfireAmbushView view,double now){
            if(now<next||count>=2000)return;
            next=now+1.0/35;
            var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
            if(!world)return;
            string id=view.Snapshot.Encounter?.CurrentActor??view.SelectedActor;
            if(id!=actor&&id!=null&&CampfireTacticalWorld.CanDisplayActor(view.Snapshot,id)){
                actor=id;
                subject=world.transform.Find(CampfireAmbushView.Name(id));
                var rig=subject.GetComponentsInChildren<Transform>();
                hip=rig.First(t=>t.name=="Hips");foot=rig.First(t=>t.name=="Foot.L");
                other=rig.First(t=>t.name=="Foot.R");hand=rig.First(t=>t.name=="Hand.R");
            }
            bool visible=id==actor&&subject&&subject.gameObject.activeInHierarchy&&CampfireTacticalWorld.CanDisplayActor(view.Snapshot,id);
            var p=visible?subject.position:Vector3.zero;
            var wrist=visible?subject.InverseTransformPoint(hand.position):Vector3.zero;
            var c=cam.transform.position;
            bool resolving=typeof(CampfireTacticalWorld).GetField("impactActor",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(world)!=null;
            log.WriteLine(FormattableString.Invariant($"{count}\t{now:F6}\t{Time.frameCount}\t{view.Revision}\t{(visible?actor:"")}\t{p.x:F4}\t{p.z:F4}\t{(visible?subject.eulerAngles.y:0):F2}\t{(visible?hip.position.y:0):F4}\t{(visible?foot.position.y:0):F4}\t{(visible?other.position.y:0):F4}\t{wrist.x:F4}\t{wrist.y:F4}\t{wrist.z:F4}\t{cam.orthographicSize:F3}\t{c.x:F3}\t{c.z:F3}\t{resolving}"));
            var active=RenderTexture.active;
            try{
                cam.Render();RenderTexture.active=target;
                GL.Clear(true,true,Color.black);Graphics.CopyTexture(scene,0,0,target,0,0);
                root.MarkDirtyRepaint();update.Invoke(panel,null);
                repaint.Invoke(panel,args);render.Invoke(panel,null);
                RenderTexture.active=target;
                screen.ReadPixels(new Rect(0,0,1280,720),0,0,false);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,count.ToString("D5")+".jpg"),screen.EncodeToJPG(94));
                count++;
            }finally{RenderTexture.active=active;}
        }
        public void Dispose(){
            log.Dispose();
            settings.targetTexture=oldTarget;settings.scaleMode=oldMode;settings.scale=oldScale;
            apply.Invoke(settings,null);
            target.Release();UnityEngine.Object.Destroy(target);UnityEngine.Object.Destroy(screen);
            Debug.Log("Motion frames "+count);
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
            if(view==null||view.Snapshot==null)return;
            if(cam==null){
                cam=Camera.main??UnityEngine.Object.FindFirstObjectByType<Camera>();
                if(!cam)return;
                scene=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                scene.Create();
                cam.targetTexture=scene;
            }
            int revision=(int)view.Revision;
            if(RecordMotion&&revision>=2){
                movie??=new MotionCapture(view.GetComponent<UIDocument>());
                movie.Sample(view,now);
                if(revision>=76){Finish(0);return;}
            }
            if(view.InputBusy)return;
            if(last!=revision){
                Debug.Log("Field r"+revision+" "+view.SelectedActor+" at frame "+Time.frameCount);
                last=revision;
                since=now;return;
            }
            if(now-since<(revision==0?2.0:revision==4||revision==7?2.5:revision>8?.125:1.1))return;
            var doc=view.GetComponent<UIDocument>();
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            void Shot(string name){
                if(RecordMotion)return;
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
            if(Pincer){
                // Fresh seed 1. Use the ordinary route, opening and targeting controls.
                // Enemy decisions and the Hide activity clock are still owned by the game.
                const string thief=CampfireSourceRosterContent.Thief,soldier=CampfireSourceRosterContent.Soldier;
                var s=view.Snapshot;
                if(revision==0){
                    Press("poison-skip");view.SelectActor(thief);Press("Enter\ncampsite");return;
                }
                if(revision==1){Order(CommandKind.AdvanceClock);return;}
                if(revision==2){Press("ability-Hide");return;}
                if(revision==3){if(now-since>8)Order(CommandKind.AdvanceClock);return;}
                if(revision<34){
                    if(s.Encounter!=null)throw new Exception("Early detection");
                    if(s.WorldTraversals.Length!=0){Order(CommandKind.AdvanceClock);return;}
                    if(walk>=14)throw new Exception("Unexpected route");
                    string next=walk<4?thief:walk<8?soldier:walk<11?CampfireSourceRosterContent.Cleric:CampfireSourceRosterContent.Paladin;
                    if(view.SelectedActor!=next)view.SelectActor(next);
                    int y=walk==0||walk==8||walk==11?1:0,x=y==1?0:walk<4?-1:1;
                    view.ExecuteRouteStep(view.AvailableOptions.Single(c=>c.Kind==CommandKind.BeginWorldStep&&c.X==x&&c.Y==y));
                    walk++;return;
                }
                if(revision==34){
                    if(view.SelectedActor!=soldier){view.SelectActor(soldier);world.FocusCampsite();since=now;return;}
                    if(now-since<1)return;
                    if(!framed){Shot("Flanks");Press("Begin ambush…");framed=true;since=now;return;}
                    Shot("Open");Press("Sniper Shot");return;
                }
                if(revision==35){
                    if(s.SourceApproach.SurprisedActors.Count()!=6||s.SourceApproach.Opening.Intent.Kind!=CommandKind.SniperShot)
                        throw new Exception("Unexpected opening");
                    Debug.Log("Pincer: six surprised before the first turn");
                    Press("stance-"+(int)CombatStance.Guarded);return;
                }
                if(revision==36||revision==41){
                    var step=view.AvailableOptions.Single(c=>c.Kind==CommandKind.TacticalStep&&c.X==(revision==36?1:8)&&c.Y==(revision==36?4:2));
                    view.ExecuteRouteStep(step);return;
                }
                if(revision==37){Order(CommandKind.EndRegularTurn);return;}
                if(revision<40)return;
                if(revision==40){Press("stance-"+(int)CombatStance.Focused);return;}
                if(revision==42){
                    if(!view.IsTargeting){Press("ability-SniperShot");world.FocusCampsite();since=now;return;}
                    var dwarf=s.Actors.Single(a=>a.Id=="camp.deep-dwarf.02");
                    view.PreviewAbilityTarget(dwarf.Id,dwarf.X,dwarf.Y);
                    view.HoverTarget(dwarf.Id);
                    if(now-since<1.4)return;
                    if(!view.AimIsValid)throw new Exception("No shot available");
                    Shot("Aim");if(!view.ConfirmAbilityTarget())throw new Exception("Shot not confirmed");
                    return;
                }
                if(revision==43){
                    if(s.RepeatingCrossbows.Single().LoadedBoltLots.Count!=9||
                        s.SourceApproach.Opening.Status!=SourceOpeningIntentStatus.Executed)throw new Exception("Opening was not fired");
                    Shot("Fired");
                    Press("soldier-reload-button");
                    if(view.InputBusy)throw new Exception("Inspecting partial magazine submitted an order");
                    Debug.Log("Pincer: confirmed Soldier Sniper Shot r43, nine remaining, inspection is free");
                    Finish(0);return;
                }
                throw new Exception("Unexpected pincer revision "+revision);
            }
            if(GearStudy){
                if(!gearStarted){
                    if(revision!=0)throw new InvalidOperationException("Expected fresh equipment study.");
                    if(CampfireTenShotProfile.IsSelected(view.Snapshot)){
                        var weapon=view.Snapshot.RepeatingCrossbows.Single();
                        if(weapon.GripHands!=2||weapon.LoadedBoltLots.Count!=10||
                            view.Snapshot.AmmunitionLots.Single(a=>a.Id==CampfireSourceRosterContent.SoldierAmmoLotId).AvailableQuantity!=20)
                            throw new InvalidOperationException("Missing fresh Soldier loadout.");
                        Press("poison-skip");
                        view.SelectActor(CampfireSourceRosterContent.Soldier);
                        world.FocusSelectedActor();
                        gearStarted=true;since=now;return;
                    }
                    Press("poison-skip");
                    typeof(CampfireAmbushView).GetMethod("ToggleParty",flags).Invoke(view,null);
                    var consent=(VisualElement)typeof(CampfireAmbushView).GetField("partySetup",flags).GetValue(view);
                    if(consent.style.display!=DisplayStyle.Flex)throw new InvalidOperationException("Missing equipment choice.");
                    typeof(CampfireAmbushView).GetMethod("BeginParty",flags).Invoke(view,new object[]{true,false});
                    gearStarted=true;
                }else if(revision==0&&CampfireTenShotProfile.IsSelected(view.Snapshot)){
                    CampfireCastFrame.Capture(prepared:true);
                    Shot("TenShot");
                    Debug.Log("Fresh two-handed Soldier r0 with 10 loaded and 20 reserve.");
                    Finish(0);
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
                    if(RecordMotion)return;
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
                case 0:if(!RecordMotion){CampfireCastFrame.Capture();Shot("First");MeasureFrame(revision);}Press("poison-begin");break;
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
