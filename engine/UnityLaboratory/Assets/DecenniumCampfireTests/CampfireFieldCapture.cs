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
    static readonly bool ProtectiveStudy=Environment.GetCommandLineArgs().Contains("-campfireProtective");
    static readonly bool GuardianStudy=ProtectiveStudy||Environment.GetCommandLineArgs().Contains("-campfireGuardian");
    static readonly bool FeintStudy=Environment.GetCommandLineArgs().Contains("-campfireFeint");
    static readonly bool ScoutStudy=GuardianStudy||FeintStudy||Environment.GetCommandLineArgs().Contains("-campfireScouted");
    static readonly bool Pincer=Environment.GetCommandLineArgs().Contains("-campfirePincer");
    static readonly bool GearStudy=Environment.GetCommandLineArgs().Contains("-campfireGearStudy");
    static string target;
    static double since;
    static bool busy;
    static readonly bool RecordMotion=Environment.GetCommandLineArgs().Contains("-campfireMotion");
    static MotionCapture movie;
    static RenderTexture scene;
    static Camera cam;
    static CampfireAmbushView guardianView;
    static int attacksAtPaladin;
    static long restoredByCleric,restoredToPaladin;
    static int through;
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
        if(guardianView)guardianView.StateCommitted-=ObserveGuardian;
        SessionState.EraseBool(Key);
        movie?.Dispose();movie=null;
        if(cam)cam.targetTexture=null;
        if(scene)scene.Release();
        EditorApplication.Exit(code);
    }

    // Read the receipts and actual life deltas without driving either side.
    // A missing heal in this window must remain visible in the final counts.
    static void ObserveGuardian(Snapshot before,Snapshot after)
    {
        if(before==null||after.Encounter==null||after.Revision<=before.Revision)return;
        const string paladin=CampfireSourceRosterContent.Paladin;
        const string cleric=CampfireSourceRosterContent.Cleric;
        var command=CommandHistory.Read(after.Receipts.Last(r=>r.Revision==after.Revision));
        string mark="Guardian: r"+after.Revision+" "+command.Kind+" ";
        if(ProtectiveStudy){
            if(command.Kind==CommandKind.UseProtectiveStance)
                Debug.Log(mark+"active="+SourceProtectiveRules.Active(after));
            var pending=after.SourceProtective?.Pending;
            var result=after.SourceProtective?.Last;
            if(pending?.Revision==after.Revision||result?.Revision==after.Revision){
                string Vitals(string id){
                    var old=before.Lives.Single(x=>x.ActorId==id);
                    var now=after.Lives.Single(x=>x.ActorId==id);
                    if(pending!=null&&(old.Hp!=now.Hp||old.TemporaryHp!=now.TemporaryHp))
                        throw new Exception("Premature life application on protective offer");
                    return id+" HP "+old.Hp+">"+now.Hp+" TEMP "+old.TemporaryHp+">"+now.TemporaryHp;
                }
                var offer=pending??result.Offer;
                Debug.Log(mark+"damage="+offer.Damage+" critical="+offer.Critical+" "
                    +(pending!=null?"awaiting response":"accepted="+result.Accepted+" transfer="+result.Transferred)
                    +" "+Vitals(offer.TargetId)+" "+Vitals(paladin));
            }
        }
        if(command.Kind==CommandKind.UseRighteousChallenge)
            Debug.Log(mark+command.Target+" saved="+after.SourceChallenge.Success);
        if(command.Kind==CommandKind.UseBolsteringPresence)
            Debug.Log(mark+string.Join(", ",CampfireGuardianProfile.Recipients(command.X)));
        if(command.Kind==CommandKind.AttackCreatureFeature&&command.Target==paladin
            &&CampfireTacticalWorld.CanDisplayActor(after,command.Actor)){
            attacksAtPaladin++;
            var a=before.Lives.Single(x=>x.ActorId==paladin);
            var b=after.Lives.Single(x=>x.ActorId==paladin);
            Debug.Log(mark+command.Actor+" vs Paladin HP "+a.Hp+">"+b.Hp+" TEMP "+a.TemporaryHp+">"+b.TemporaryHp);
        }
        if(command.Actor==cleric&&(command.Kind==CommandKind.UseHealingRite||command.Kind==CommandKind.UseDivineInvocation)){
            foreach(string id in CampfireSourceScenario.Party){
                long hp=after.Lives.Single(x=>x.ActorId==id).Hp-before.Lives.Single(x=>x.ActorId==id).Hp;
                if(hp<=0)continue;
                restoredByCleric+=hp;
                if(id==paladin)restoredToPaladin+=hp;
                Debug.Log(mark+id+" +"+hp+" HP");
            }
        }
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
            folder=System.IO.Path.GetFullPath("../artifacts/campfire-motion-study/"+(ProtectiveStudy?"protective":GuardianStudy?"guardian-final":FeintStudy?"feint":ScoutStudy?"scouted":Environment.GetCommandLineArgs().Contains("-campfireBaseline")?"baseline":"current"));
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
            if(now<next||count>=(GuardianStudy?12000:ScoutStudy?4500:2000))return;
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
            if(now-SessionState.GetFloat(Key+".start",0)>(GuardianStudy?780:ScoutStudy?300:160))throw new TimeoutException("capture timed out");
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
            if(GuardianStudy&&guardianView==null){
                if(revision!=0||!CampfireGuardianProfile.IsSelected(view.Snapshot))throw new Exception("Expected a fresh Guardian session");
                if(ProtectiveStudy&&!CampfireProtectiveProfile.IsSelected(view.Snapshot))throw new Exception("Expected a fresh Protective Stance session");
                guardianView=view;
                view.StateCommitted+=ObserveGuardian;
                // Optionally specify -campfireThrough N to render to a particular
                // revision, for example a later heal from the managed trace.
                var args=Environment.GetCommandLineArgs();
                int at=Array.IndexOf(args,"-campfireThrough");
                through=at<0?0:int.Parse(args[at+1],System.Globalization.CultureInfo.InvariantCulture);
            }
            if(RecordMotion&&(revision>=2||ScoutStudy)){
                movie??=new MotionCapture(view.GetComponent<UIDocument>());
                movie.Sample(view,now);
                if(!ScoutStudy&&revision>=76){Finish(0);return;}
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
            if(ScoutStudy){
                var state=view.Snapshot;
                var route=world.Navigation;
                const string thief=CampfireSourceRosterContent.Thief,soldier=CampfireSourceRosterContent.Soldier;
                const string cleric=CampfireSourceRosterContent.Cleric,paladin=CampfireSourceRosterContent.Paladin;
                if(route.Active)return;
                if(!CampfireScoutedProfile.IsSelected(state))throw new InvalidOperationException("Expected a fresh scouted session");
                if(revision==0){
                    if(world.ScoutedEnemyCount!=6||world.VisibleEnemyHealthFlagCount!=0)
                        throw new Exception("Expected six scouts and no exposed health");
                    Debug.Log("Scouting: six authored contacts, none in sight, no health disclosure");
                    Shot("Scout");Press("poison-begin");return;
                }
                if(revision==1){Press("poison-finish");return;}
                if(revision==2){
                    if(doc.rootVisualElement.Q<Button>("poison-keep") is Button b&&b.resolvedStyle.display!=DisplayStyle.None)Press("poison-keep");
                    view.SelectActor(thief);Press("Enter\ncampsite");return;
                }
                if(revision==3){Order(CommandKind.AdvanceClock);return;}
                if(revision==4){
                    if(view.AvailableOptions.Any(c=>c.Kind==CommandKind.DeclareCampfireOpening&&c.Target!=""))
                        throw new Exception("Blind opening target");
                    Press("ability-Hide");return;
                }
                if(state.SourceApproach.PendingActivity!=null){
                    if(now-since>8)Order(CommandKind.AdvanceClock);
                    return;
                }
                var goals=new (string id,int x,int y)[]{
                    (thief,4,3),(thief,1,3),(thief,1,5),(thief,5,5),(thief,5,9),
                    (soldier,12,2),(paladin,3,2),(paladin,1,2),(paladin,1,5),(paladin,6,5),(paladin,6,7),
                    (cleric,4,2),(cleric,9,2),(cleric,9,5),(cleric,8,5)
                };
                if(ProtectiveStudy){
                    // End the Thief's last paid leg beside the shield bearer.
                    goals[4]=(thief,5,8);
                }else if(GuardianStudy){
                    // Commit one more paid east step into the exposed front rank.
                    var path=goals.ToList();
                    path.Insert(11,(paladin,7,7));
                    goals=path.ToArray();
                }
                if(walk>0){
                    var previous=goals[walk-1];
                    var body=state.Actors.Single(a=>a.Id==previous.id);
                    if(state.Encounter==null&&(body.X!=previous.x||body.Y!=previous.y))
                        throw new Exception("Stopped at "+body.X+","+body.Y+" on leg "+walk+": "+route.Status);
                }
                if(walk<goals.Length){
                    if(!CampfireScoutedProfile.Staging(state)||state.SourceApproach.Awareness.Any(e=>CampfireSourceScenario.Enemies.Contains(e.ObserverId)))
                        throw new Exception("Premature contact");
                    var g=goals[walk++];
                    if(view.SelectedActor!=g.id)view.SelectActor(g.id);
                    route.MoveToCell(g.x,g.y);
                    if(!route.Active)throw new Exception("Blocked leg "+walk+": "+route.Status);
                    return;
                }
                if(state.Encounter==null){
                    if(!framed){
                        Debug.Log("Scouting: four staged, steps="+route.SubmittedSteps+" direct="+world.VisibleEnemyHealthFlagCount);
                        if(route.SubmittedSteps!=(ProtectiveStudy?45:GuardianStudy?47:46)||world.VisibleEnemyHealthFlagCount!=6)throw new Exception("Unexpected formation");
                        Shot("Formation");framed=true;
                    }
                    if(!state.SourceApproach.Activities.Any(a=>a.Command.Kind==CommandKind.ApplyPreparedPoison)){
                        if(view.SelectedActor!=thief)view.SelectActor(thief);
                        if(!view.AvailableOptions.Any(c=>c.Kind==CommandKind.ApplyPreparedPoison)){Order(CommandKind.AdvanceClock);return;}
                        typeof(CampfireAmbushView).GetMethod("OpenPoisonTray",flags).Invoke(view,null);
                        Press("coat-poison.bloodleech-"+thief+".shortsword.1");return;
                    }
                    if(!state.SourceApproach.Activities.Any(a=>a.Command.Kind==CommandKind.HandleMeleeWeapon&&a.Command.Actor==cleric)){
                        view.SelectActor(cleric);
                        var draw=view.AvailableOptions.Single(c=>c.Kind==CommandKind.HandleMeleeWeapon&&c.Target==cleric+".mace.1"&&c.Inventory.Handling==HandlingKind.Retrieve);
                        view.Execute(draw);return;
                    }
                    if(!view.IsTargeting){
                        view.SelectActor(thief);Press("ability-AttackMeleeWeapon");
                        if(!view.IsTargeting)throw new Exception("Failed to arm a direct melee opener");
                        world.FocusSelectedActor();since=now;return;
                    }
                    var foe=state.Actors.Single(a=>a.Id=="camp.deep-dwarf.03");
                    view.PreviewAbilityTarget(foe.Id,foe.X,foe.Y);
                    view.HoverTarget(foe.Id);
                    if(now-since<1.2)return;
                    if(!view.AimIsValid)throw new Exception("Adjacent Thief cannot target visible dwarf");
                    Shot("BackstabAim");
                    if(!view.ConfirmAbilityTarget())throw new Exception("Targeted declaration was refused");
                    return;
                }
                if(state.SourceApproach.SurprisedActors.Count()!=6)throw new Exception("Unexpected surprise");
                if(state.SourceApproach.Opening.Status==SourceOpeningIntentStatus.Pending){
                    if(view.AvailableOptions.Any(c=>c.Kind==CommandKind.SelectCombatStance)){Press("stance-"+(int)CombatStance.Aggressive);return;}
                    Press("Confirm opening");return;
                }
                if(!following){
                    if(now-since<.42)return;
                    Shot("Opener");Debug.Log("Scouting: manual targeted Thief opener executed r"+revision);
                    Press("party-switch");following=true;return;
                }
                if(GuardianStudy){
                    bool seen=state.SourceChallenge!=null&&state.SourceBolstering!=null&&attacksAtPaladin>0&&restoredToPaladin>0;
                    if(ProtectiveStudy)seen=state.SourceProtective?.Last?.Accepted==true&&restoredByCleric>0
                        &&revision>state.SourceProtective.Last.Revision+1;
                    bool end=view.BattleFinished||view.TurnLimitPaused||(through>0?revision>=through:seen||revision>=265);
                    if(!end||now-since<.36)return;
                    if(ProtectiveStudy)Debug.Log("Protection: captured through r"+revision+" stance r"+state.SourceProtective?.Revision
                        +" answer r"+state.SourceProtective?.Last?.Revision+" transferred="+state.SourceProtective?.Last?.Transferred);
                    Debug.Log("Guardian: captured through r"+revision+" Bolster r"+state.SourceBolstering?.Revision
                        +" Challenge r"+state.SourceChallenge?.Revision+" visible attacks at Paladin="+attacksAtPaladin
                        +" Cleric HP restored="+restoredByCleric+" of which to Paladin="+restoredToPaladin
                        +" finished="+view.BattleFinished+" limit="+view.TurnLimitPaused);
                    Shot(ProtectiveStudy?"Protective":"Guardian");Finish(0);return;
                }
                if(FeintStudy){
                    if(state.SourceFeints.Length==0){
                        if(revision>160)throw new Exception("No Feint observed in the second round");
                        return;
                    }
                    var use=state.SourceFeints[0];
                    var follow=state.MeleeAttacks.FirstOrDefault(x=>x.AttackerId==thief&&x.Revision>use.Revision);
                    if(follow==null){
                        if(revision>use.Revision+2)throw new Exception("Thief failed to follow through");
                        return;
                    }
                    if(!use.Success||follow.TargetId!=use.TargetId||follow.Attack.Second==0||
                        !state.RangedAttacks.Any(x=>x.AttackerId==soldier))throw new Exception("Missing coordinated Feint strike");
                    if(now-since<.36)return;
                    Debug.Log("Scouting: Feint r"+use.Revision+" followed by strike r"+follow.Revision+" on "+use.TargetId);
                    Shot("FeintStrike");Finish(0);return;
                }
                if(state.RangedAttacks.Any(x=>x.AttackerId==soldier)){
                    if(RecordMotion&&now-since<.48)return;
                    Debug.Log("Scouting: opposite Soldier flank fired, magazine="+state.RepeatingCrossbows.Single().LoadedBoltLots.Count);
                    Shot("Flank");Finish(0);return;
                }
                if(revision>148)throw new Exception("Missing Soldier shot");
                return;
            }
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
