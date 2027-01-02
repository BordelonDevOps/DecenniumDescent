#if DECENNIUM_TEST_ONLY && UNITY_EDITOR
using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory.Tests
{
    /// <summary>A focused Unity host integration check, not the native qualification suite.</summary>
    public sealed class CampfireSourceHostTests
    {
        [TestCase(1024,640)]
        [TestCase(1600,900)]
        public void ManualPanOrbitZoomAndExplicitFollowKeepTheRenderedPose(int width,int height)
        {
            var session=new CampfireSourceSession(seed:1,infiltration:true);
            var before=session.Save();
            var go=new UnityEngine.GameObject("Planning camera");
            go.SetActive(false);
            try{
                var view=go.AddComponent<CampfireAmbushView>();
                var camera=go.AddComponent<UnityEngine.Camera>();
                camera.pixelRect=new UnityEngine.Rect(0,0,width,height);
                camera.aspect=(float)width/height;
                var world=go.AddComponent<CampfireTacticalWorld>();
                world.Configure(view,camera,Array.Empty<UnityEngine.GameObject>(),null);
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                var follow=new Toggle{value=true};
                typeof(CampfireAmbushView).GetField("presentation",flags).SetValue(view,session.Capture());
                typeof(CampfireAmbushView).GetField("followAction",flags).SetValue(view,follow);
                void Set(string key,object value)=>world.GetType().GetField(key,flags).SetValue(world,value);
                object Read(string key)=>world.GetType().GetField(key,flags).GetValue(world);
                void Call(string key,params object[] args)=>world.GetType().GetMethod(key,flags).Invoke(world,args);
                bool Auto()=>(bool)world.GetType().GetProperty("AutoCamera",flags).GetValue(world);
                var focus=new UnityEngine.Vector3(9,.3f,9);
                Set("focus",focus);Set("yaw",0f);Set("zoom",6f);Call("CameraPose",true);
                Assert.IsTrue(Auto());
                Set("focus",UnityEngine.Vector3.zero);Set("yaw",170f);Set("zoom",12f);
                Set("focusVelocity",UnityEngine.Vector3.one);
                Call("PanCamera",new UnityEngine.Vector3(1,0,0));
                Assert.IsFalse(Auto());Assert.IsFalse(view.FollowAction);
                Assert.AreEqual(focus+UnityEngine.Vector3.right,Read("focus"));
                Assert.AreEqual(0f,Read("yaw"));Assert.AreEqual(6f,Read("zoom"));
                Assert.AreEqual(UnityEngine.Vector3.zero,Read("focusVelocity"));
                Call("CameraPose",true);
                var request=view.GetType().GetNestedType("CameraRequest",System.Reflection.BindingFlags.NonPublic);
                Call("CameraControl",Enum.Parse(request,"Right"));
                Assert.AreEqual(30f,Read("yaw"));Call("CameraPose",true);
                var anchor=new UnityEngine.Vector2(width*.63f,height*.54f);
                var plane=new UnityEngine.Plane(UnityEngine.Vector3.up,focus);
                UnityEngine.Vector3 Pointer(){
                    var ray=camera.ScreenPointToRay(anchor);
                    Assert.IsTrue(plane.Raycast(ray,out float t));return ray.GetPoint(t);
                }
                var point=Pointer();
                Call("ZoomAtPointer",anchor,1f);Call("CameraPose",true);
                Assert.Less(camera.orthographicSize,6f);
                Assert.Less((Pointer()-point).magnitude,.001f);
                Assert.IsFalse(Auto());
                Set("focus",UnityEngine.Vector3.zero);Set("yaw",94f);Set("zoom",8f);
                Call("StopCameraEase");
                Assert.AreEqual(Read("displayedFocus"),Read("focus"));
                Assert.AreEqual(Read("displayedYaw"),Read("yaw"));Assert.AreEqual(Read("displayedZoom"),Read("zoom"));
                follow.value=true;Assert.IsTrue(Auto());
                CollectionAssert.AreEqual(before,session.Save());
            }finally{UnityEngine.Object.DestroyImmediate(go);}
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PlanningAimBindsVisibleUnitOrExactCellAndOriginalOwners(bool ground)
        {
            var session=new CampfireSourceSession(seed:1,fireHazard:true);
            var before=session.Save();
            var state=session.Capture();
            var actor=CampfireSourceRosterContent.Paladin;
            var target=CampfireSourceScenario.Enemies[0];
            var other=CampfireSourceScenario.Enemies[1];
            var go=new UnityEngine.GameObject("Camera intent");
            try{
                // Detached HUD only. Model an already highlighted choice, then
                // change each identity independently, including an equal-revision load.
                var view=go.AddComponent<CampfireAmbushView>();
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                void Set(string name,object value)=>typeof(CampfireAmbushView).GetField(name,flags).SetValue(view,value);
                var choices=new Command[0];
                Set("session",session);Set("presentation",state);Set("options",choices);Set("selected",actor);
                Set("worldIntentEnabled",true);Set("hasAim",true);Set("aimRevision",state.Revision);
                Set("targetingKind",ground?CommandKind.UseConsecrate:CommandKind.AttackMeleeWeapon);
                Set("aimX",3);Set("aimY",4);Set("aimActor",target);
                typeof(CampfireAmbushView).GetProperty("HighlightAim",flags).SetValue(view,true);
                var type=typeof(CampfireAmbushView).GetNestedType("AimBookmark",System.Reflection.BindingFlags.NonPublic);
                var held=Activator.CreateInstance(type,flags,null,new object[]{view},null);
                bool Current()=>(bool)type.GetMethod("Current",flags).Invoke(held,new object[]{view});
                Assert.IsTrue(Current());
                Set("aimActor",other);Assert.AreEqual(ground,Current(),"An incidental body cannot move a ground aim.");
                Set("aimActor",target);Set("aimY",5);Assert.AreEqual(!ground,Current(),"Unit identity survives a pixel crossing.");
                Set("aimY",4);Set("aimX",2);Assert.AreEqual(!ground,Current());Set("aimX",3);
                Set("options",new Command[0]);Assert.IsFalse(Current());Set("options",choices);
                Set("presentation",session.Capture());Assert.IsFalse(Current());Set("presentation",state);
                Set("targetVariant","changed");Assert.IsFalse(Current());Set("targetVariant","");
                Set("selected",CampfireSourceRosterContent.Thief);Assert.IsFalse(Current());Set("selected",actor);
                Set("worldIntentEnabled",false);Assert.IsFalse(Current());Set("worldIntentEnabled",true);
                Assert.IsTrue(Current());view.ClearAbilityAim();Assert.IsFalse(Current());
                CollectionAssert.AreEqual(before,session.Save());
            }finally{UnityEngine.Object.DestroyImmediate(go);}
        }

        [Test]
        public void HoverAloneCannotFireAndStaleForecastCannotConfirm()
        {
            var method=typeof(CampfireTacticalWorld).GetMethod("CanCommitAimedAttack",
                System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            Command Shot()=>new Command("hud-test",CampfireSourceRosterContent.Soldier,1,CommandKind.SniperShot,
                CampfireSourceScenario.Enemies[0]);
            var shot=Shot();
            bool Commit(Command displayed,int shownFrame,bool selected)=>(bool)method.Invoke(null,
                new object[]{shot,displayed,shownFrame,21,selected});
            Assert.IsFalse(Commit(shot,20,false),"A passive hover cannot commit.");
            Assert.IsTrue(Commit(shot,20,true));
            Assert.IsFalse(Commit(shot,19,true));
            Assert.IsFalse(Commit(Shot(),20,true),"Same content from another option list.");
            Assert.IsFalse(Commit(null,20,true));
        }

        [Test]
        public void ArrivalPreviewRequiresExactMeleeChoiceAndAnotherRenderedFrame()
        {
            const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
            var preview=typeof(CampfireAmbushView).GetMethod("CanPreviewArrival",flags);
            var commit=typeof(CampfireTacticalWorld).GetMethod("CanCommitAimedAttack",flags);
            var actor=CampfireSourceRosterContent.Paladin;
            var first=CampfireSourceScenario.Enemies[0];
            var second=CampfireSourceScenario.Enemies[1];
            Command Strike(string foe)=>new Command("arrival",actor,6,CommandKind.AttackMeleeWeapon,foe);
            var strike=Strike(first);
            bool CanPreview(Command current,Command shown,string mover,string target,long revision)
                =>(bool)preview.Invoke(null,new object[]{current,shown,mover,target,revision});
            Assert.IsTrue(CanPreview(strike,strike,actor,first,6));
            Assert.IsFalse(CanPreview(null,null,actor,first,6));
            Assert.IsFalse(CanPreview(strike,Strike(first),actor,first,6),"Same fields from a replaced option list.");
            Assert.IsFalse(CanPreview(strike,strike,actor,second,6));
            Assert.IsFalse(CanPreview(strike,strike,CampfireSourceRosterContent.Thief,first,6));
            Assert.IsFalse(CanPreview(strike,strike,actor,first,7));
            var spell=new Command("other",actor,6,CommandKind.UseDivineSmite,first);
            Assert.IsFalse(CanPreview(spell,spell,actor,first,6));
            bool CanCommit(Command now,int shownFrame,bool selected)
                =>(bool)commit.Invoke(null,new object[]{now,strike,shownFrame,21,selected});
            Assert.IsFalse(CanCommit(strike,21,true),"Arrival and confirmation cannot share a frame.");
            Assert.IsFalse(CanCommit(Strike(second),20,true),"A rapid retarget cannot consume another foe’s preview.");
            Assert.IsFalse(CanCommit(strike,20,false),"Cancellation removes selection.");
            Assert.IsTrue(CanCommit(strike,20,true));
        }

        [Test]
        public void ApproachArrivalLeavesMeleeAimedWithoutSubmitting()
        {
            // Detached HUD input. This legacy encounter has no forecast, and
            // these geometry and attack choices are never submitted to native.
            var session=new CampfireSourceSession(seed:1,fireHazard:true);
            var before=session.Save();
            var state=session.Capture();
            string actor=CampfireSourceRosterContent.Paladin;
            string first=CampfireSourceScenario.Enemies[0],second=CampfireSourceScenario.Enemies[1];
            state.Actors=new[]{new ActorState{Id=actor,X=2,Y=3},new ActorState{Id=first,X=3,Y=2},
                new ActorState{Id=second,X=3,Y=4}};
            Command Strike(string target)=>new Command("preview",actor,state.Revision,CommandKind.AttackMeleeWeapon,target);
            var go=new UnityEngine.GameObject("Arrival HUD controls");
            try{
                var view=go.AddComponent<CampfireAmbushView>();
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                void Set(string field,object value)=>typeof(CampfireAmbushView).GetField(field,flags).SetValue(view,value);
                Set("session",session);Set("panel",new VisualElement());Set("feedback",new Label());
                Set("presentation",state);Set("selected",actor);Set("worldIntentEnabled",true);
                Set("options",new[]{Strike(first),Strike(second)});
                void Approach(){
                    Set("targetingKind",CommandKind.AttackMeleeWeapon);Set("approachTarget",first);
                    Set("approaching",true);
                }
                Approach();
                view.ShowTargetActions(first);
                Assert.AreEqual(CommandKind.AttackMeleeWeapon,view.TargetingKind);
                Assert.AreEqual(first,view.AimedActor);
                Assert.IsTrue(view.AimIsValid);
                Assert.IsFalse(view.InputBusy,"Arrival must never submit the strike.");
                view.PreviewAbilityTarget(second,3,4);
                Assert.AreEqual(second,view.AimedActor);
                Assert.IsTrue(view.AimIsValid);
                view.CancelNavigation();
                Assert.IsFalse(view.IsTargeting||view.HasAim||view.ConfirmAbilityTarget());
                Approach();
                Set("worldIntentEnabled",false); // Pending response owns the input.
                view.ShowTargetActions(first);
                Assert.IsFalse(view.IsTargeting||view.HasAim);
                Set("worldIntentEnabled",true);
                Assert.IsFalse(view.ConfirmAbilityTarget(),"Restoring control cannot revive an interrupted approach.");
                Approach();
                Set("options",Array.Empty<Command>());
                view.ShowTargetActions(first);
                Assert.IsFalse(view.AimIsValid,"An unavailable weapon must not select a replacement.");
                Assert.IsFalse(view.InputBusy);
                CollectionAssert.AreEqual(before,session.Save());
            }finally{UnityEngine.Object.DestroyImmediate(go);}
        }

        private sealed class HealingTestWindow : UnityEditor.EditorWindow { }

        [TestCase(1024,640)]
        [TestCase(1600,900)]
        public void StatusChildrenPassThroughButControlsRetainClicks(int width,int height)
        {
            var window=UnityEngine.ScriptableObject.CreateInstance<HealingTestWindow>();
            try{
                window.position=new UnityEngine.Rect(0,0,width,height);
                window.Show();
                var root=window.rootVisualElement;
                var stage=new VisualElement {pickingMode=PickingMode.Ignore};
                stage.style.width=width;stage.style.height=height;
                root.Add(stage);
                var field=new Button();
                field.StretchToParentSize();stage.Add(field);
                var header=new VisualElement();
                header.style.width=width*.3f;header.style.height=height*.22f;
                stage.Add(header);
                var status=new Label("Hidden");
                status.style.height=22;
                header.Add(status);
                var hp=new ProgressBar {value=40};
                hp.style.height=20;header.Add(hp);
                var gear=new Button {text="Gear"};
                gear.style.width=100;gear.style.height=25;header.Add(gear);
                var method=typeof(CampfireAmbushView).GetMethod("MakeStatusTransparent",
                    System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
                method.Invoke(null,new object[]{header});
                void CheckTree(VisualElement item){
                    if(item==gear)return;
                    Assert.AreEqual(PickingMode.Ignore,item.pickingMode,item.name);
                    for(int i=0;i<item.hierarchy.childCount;i++)CheckTree(item.hierarchy[i]);
                }
                CheckTree(header);
                Assert.AreEqual(PickingMode.Position,gear.pickingMode);
                Assert.AreEqual(PickingMode.Position,field.pickingMode);
                Assert.IsNotNull(root.panel);
                // Pick forces a panel layout before reading world bounds.
                root.panel.Pick(new UnityEngine.Vector2(8,8));
                Assert.AreEqual(width,stage.layout.width,1f);
                Assert.AreSame(field,root.panel.Pick(status.worldBound.center));
                Assert.AreSame(field,root.panel.Pick(hp.worldBound.center));
                Assert.AreSame(gear,root.panel.Pick(gear.worldBound.center));
                gear.SetEnabled(false);
                Assert.AreSame(gear,root.panel.Pick(gear.worldBound.center),"Disabled controls still shield the map.");
            }finally{window.Close();}
        }

        [Test]
        public void BusyPressIsAcknowledgedOnceAndCannotCrossPublication()
        {
            var go=new UnityEngine.GameObject("Busy input checks");
            try{
                var view=go.AddComponent<CampfireAmbushView>();
                var root=new VisualElement();
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                void Set(string key,object value)=>typeof(CampfireAmbushView).GetField(key,flags).SetValue(view,value);
                object Invoke(string key)=>typeof(CampfireAmbushView).GetMethod(key,flags).Invoke(view,null);
                Set("panel",root);Invoke("InstallInputNotice");
                var notice=root.Q<Label>("campfire-input-notice");
                Assert.AreEqual(PickingMode.Ignore,notice.pickingMode);
                Assert.IsFalse((bool)Invoke("ConsumeBusyPress"));
                var worker=new System.Threading.Tasks.TaskCompletionSource<CommandResult>();
                Set("pendingCommand",worker.Task);
                Assert.IsTrue((bool)Invoke("ConsumeBusyPress"));
                StringAssert.Contains("click again",notice.text);
                Assert.AreEqual(DisplayStyle.Flex,notice.style.display.value);
                Set("pendingCommand",null);
                Assert.IsTrue((bool)Invoke("ConsumeBusyPress"),"Same-frame release cannot apply that press to a new state.");
                Set("busyPressFrame",UnityEngine.Time.frameCount-1);
                Assert.IsFalse((bool)Invoke("ConsumeBusyPress"),"A fresh click must work, even at the same pixel.");
                Assert.AreEqual(1,root.childCount);
            }finally{UnityEngine.Object.DestroyImmediate(go);}
        }

        [Test]
        public void HealingPickersKeepChoicesAndDoNotCommitWhenEdited()
        {
            var session=new CampfireSourceSession(seed:1);
            var before=session.Save();
            var state=session.Capture();
            var go=new UnityEngine.GameObject("Healing panel checks");
            go.SetActive(false);
            // UI Toolkit dispatches Toggle change events only on a live panel.
            var window=UnityEngine.ScriptableObject.CreateInstance<HealingTestWindow>();
            try{
                window.Show();
                var view=go.AddComponent<CampfireAmbushView>();
                var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                void Set(string field,object value)=>typeof(CampfireAmbushView).GetField(field,flags).SetValue(view,value);
                void Build(string method,params object[] args)=>typeof(CampfireAmbushView).GetMethod(method,flags).Invoke(view,args);
                Set("presentation",state);
                var paladin=CampfireSourceRosterContent.Paladin;
                var cleric=CampfireSourceRosterContent.Cleric;
                var banner=new VisualElement();
                Set("responseBanner",banner);
                var options=session.Options(paladin).Where(c=>c.Kind==CommandKind.SelectMercyBeneficiaries).ToArray();
                Build("BuildMercyPicker",(object)options);
                Assert.IsTrue(banner.Query<Button>().ToList().Any(b=>b.name=="mercy-grant"
                    ||b.name=="mercy-confirm"&&b.enabledSelf));
                Assert.IsNotNull(banner.Q<Button>("mercy-skip"));

                // Presentation-only data to exercise every alternative without
                // creating combat facts, healing targets or issuing any command.
                var root=window.rootVisualElement;
                Assert.IsNotNull(root.panel);
                Command Allocate(string id)=>new Command("allocate-"+id,paladin,1,CommandKind.AllocateMercifulSmiteHealing,
                    smiteHealing:new SmiteHealingRequest(new[]{new SmiteHealingAllocation(id,3)}));
                Build("BuildSmitePicker",root,new[]{Allocate(paladin),Allocate(cleric)});
                Assert.IsNotNull(root.Q<Button>("smite-suggest"));
                Assert.IsFalse(root.Q<Foldout>().value);
                Assert.AreEqual(2,root.Query<Button>().ToList().Count);
                root.Clear();
                Command Invoke(string id,bool cure)=>new Command("invoke-"+id+(cure?"-cure":""),cleric,1,CommandKind.UseDivineInvocation,
                    divineInvocation:new DivineInvocationRequest(new[]{id},cure?id:"",
                        cure?RadianceCurePreference.Poisoned:RadianceCurePreference.None));
                Build("BuildInvocationPicker",root,new[]{Invoke(paladin,false),Invoke(paladin,true),Invoke(cleric,false)});
                Assert.IsNotNull(root.Q<Button>("invoke-heal"));
                Assert.IsFalse(root.Q<Foldout>().value);
                Assert.AreEqual(2,root.Query<Button>().ToList().Count);
                root.Q<Toggle>("invoke-"+paladin).value=false;
                Assert.IsNull(root.Q<Button>("invoke-heal"));
                root.Q<Toggle>("invoke-"+cleric).value=true;
                Assert.IsNotNull(root.Q<Button>("invoke-heal"));
                Assert.IsNull(root.Q<Foldout>());
                Assert.That(session.Save(),Is.EqualTo(before));
            }finally{window.Close();UnityEngine.Object.DestroyImmediate(go);}
        }

        [Test]
        public void FireRoutesPreferSafetyAndRequireFreshConsent()
        {
            // Detached legacy 5x5 HUD fixture. Synthetic geometry and options
            // exercise the planner and controls only. Never submit them.
            var session=new CampfireSourceSession(seed:1,fireHazard:true);
            var before=session.Save();
            var state=session.Capture();
            var id=CampfireSourceRosterContent.Paladin;
            var foe=CampfireSourceScenario.Enemies[0];
            var mover=new ActorState{Id=id,X=2,Y=3};
            state.Actors=new[]{mover};
            var fire=new UnityEngine.Vector2Int(3,3);
            var safe=new UnityEngine.Vector2Int(3,2);
            var go=new UnityEngine.GameObject("Fire route controls");
            try{
                var view=go.AddComponent<CampfireAmbushView>();
                var nav=go.AddComponent<CampfirePointAndClick>();
                var panel=new VisualElement();
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                void Set(string key,object value)=>typeof(CampfireAmbushView).GetField(key,flags).SetValue(view,value);
                void Press(Button b){
                    Assert.IsNotNull(b);
                    using var evt=NavigationSubmitEvent.GetPooled();
                    evt.target=b;
                    typeof(Clickable).GetMethod("Invoke",flags|System.Reflection.BindingFlags.Public,
                        null,new[]{typeof(EventBase)},null).Invoke(b.clickable,new object[]{evt});
                }
                Set("session",session);Set("panel",panel);Set("presentation",state);Set("selected",id);Set("worldIntentEnabled",true);
                nav.Configure(view,_=>false);
                Command Step(CommandKind kind,int y)=>new Command("route",id,state.Revision,kind,x:3,y:y,
                    combat:new CombatRequest(state.Encounter.CurrentTurnId,choice:true));
                var available=new[]{Step(CommandKind.TacticalStep,3),Step(CommandKind.TacticalStep,2)};
                Set("options",available);
                var path=new System.Collections.Generic.List<UnityEngine.Vector2Int>();
                Assert.IsTrue(nav.TryPreviewRoute(4,3,null,path,out _));
                Assert.AreEqual(safe,path.First(),"Avoid an equally short fire route.");
                Assert.IsFalse(path.Contains(fire));
                nav.MoveToCell(4,3);
                Assert.IsTrue(nav.Active);
                Set("options",new[]{available[0]}); // The safe first step disappears before submission.
                bool RouteCheck(string method)=>(bool)typeof(CampfirePointAndClick).GetMethod(method,flags).Invoke(nav,new object[]{state});
                Assert.IsTrue(RouteCheck("Plan"));
                Assert.IsTrue(RouteCheck("NeedsFireDecision"));
                Assert.IsFalse(nav.Active,"A new hazard during replanning must pause the route.");
                Press(panel.Q<Button>("fire-cancel"));
                Set("options",available);
                state.Actors=new[]{mover,new ActorState{Id=foe,X=4,Y=3}};
                Assert.IsTrue(nav.TryPreviewRoute(4,3,foe,path,out _));
                CollectionAssert.AreEqual(new[]{safe},path,"Attack approaches follow the same safe planner.");
                Set("options",new[]{available[0]});
                Assert.IsTrue(nav.TryPreviewRoute(4,3,foe,path,out var hint));
                CollectionAssert.AreEqual(new[]{fire},path);
                StringAssert.Contains("1d4",hint);
                nav.MoveToCell(3,3);
                var stale=panel.Q<Button>("fire-confirm");
                Assert.IsFalse(nav.Active);
                Press(panel.Q<Button>("fire-cancel"));
                Assert.IsNull(panel.Q<Button>("fire-confirm"));
                nav.MoveToCell(3,3);
                Press(stale);
                Assert.IsFalse(nav.Active,"Detached confirmation cannot approve even an identical new decision.");
                Press(panel.Q<Button>("fire-confirm"));
                Assert.IsTrue(nav.Active);
                CollectionAssert.AreEqual(path,nav.PlannedCells);
                view.CancelNavigation();
                nav.MoveToCell(3,3);
                Set("presentation",session.Capture());
                Press(panel.Q<Button>("fire-confirm"));
                Assert.IsFalse(nav.Active,"Replacing a snapshot at the same revision invalidates approval.");
                foreach(var kind in new[]{CommandKind.UseCunningMovement,CommandKind.TacticalRepositionStep,
                    CommandKind.RespondCommandStep,CommandKind.TacticalStep}){
                    var offered=Step(kind,3);
                    Set("options",new[]{offered});
                    view.Execute(offered);
                    Assert.IsNotNull(panel.Q<Button>("fire-confirm"),kind.ToString());
                    view.CancelNavigation();
                }
                Assert.AreEqual(0,nav.SubmittedSteps);
                CollectionAssert.AreEqual(before,session.Save(),"Previews and confirmation controls cannot roll damage or pay movement.");
            }finally{UnityEngine.Object.DestroyImmediate(go);}
        }

        [Test]
        public void SourceHostRunsAndRestoresUnderUnity()
        {
            var session = new CampfireSourceSession(seed: 1);
            var initial = session.Capture();
            Assert.That(initial.WireSchemaVersion, Is.EqualTo(128), "The visible host uses accepted source128.");
            Assert.That(initial.Characters.Length, Is.EqualTo(4));
            Assert.That(initial.Creatures.Length, Is.EqualTo(6));
            Assert.That(initial.Actors.Select(actor => actor.Id),
                Is.EquivalentTo(CampfireSourceScenario.Party.Concat(CampfireSourceScenario.Enemies)));
            Assert.That(initial.MercyPending, Is.Not.Null, "Native entry creates the actual Paladin start choice.");

            byte[] beforeReads = session.Save();
            foreach (string actor in CampfireSourceScenario.Party)
                session.Options(actor);
            var options = session.Options(CampfireSourceScenario.Party[0]);
            var mercy = options.FirstOrDefault(command => command.Kind == CommandKind.SelectMercyBeneficiaries);
            Assert.That(mercy, Is.Not.Null, "The public host exposes an admitted actual choice.");
            Assert.That(session.Save(), Is.EqualTo(beforeReads), "Reading options preserves all state, history and RNG bytes.");

            var committed = session.SubmitPlayer(mercy);
            Assert.That(committed.Outcome, Is.EqualTo(Outcome.Committed), committed.Code);
            var after = session.Capture();
            Assert.That(after.Revision, Is.EqualTo(initial.Revision + 1));
            Assert.That(after.MercyPending, Is.Null);
            Assert.That(after.RandomState, Is.EqualTo(initial.RandomState), "A beneficiary choice consumes no random draw.");

            byte[] saved = session.Save();
            var restored = new CampfireSourceSession(saved: saved);
            Assert.That(restored.Save(), Is.EqualTo(saved), "The public host restores the exact supported snapshot bytes.");
            Assert.That(restored.Capture().Revision, Is.EqualTo(after.Revision));
            Assert.That(restored.Options(CampfireSourceScenario.Party[0])
                .Any(command => command.Kind == CommandKind.SelectCombatStance), Is.True,
                "The restored host offers the next real native action.");
            Assert.That(restored.Save(), Is.EqualTo(saved), "The restored owning query remains pure.");
        }

        [Test]
        public void DownedDisplayClassifierDoesNotInventTerminalLifeState()
        {
            // Deliberately detached presentation inputs, not a native snapshot, saved
            // campaign, admissible damage event or claim of a genuine all-down fight.
            ActorLifeRecord Life(string actor, long hp, bool dead = false, bool stable = false)
                => new ActorLifeRecord(actor, 10, hp, 0, Array.Empty<int>(), stable, dead,
                    true, 0, dead ? 3 : 0, null, 0, hp == 0, Array.Empty<string>());
            var standingParty = new[] { Life("display.party", 10) };
            var standingEnemies = new[] { Life("display.enemy", 10) };
            var dyingParty = new[] { Life("display.party", 0) };
            var stableEnemies = new[] { Life("display.enemy", 0, stable: true) };
            Assert.That(CampfireSourceSession.DescribeBattleState(dyingParty, standingEnemies),
                Is.EqualTo("Party downed · encounter active"));
            Assert.That(CampfireSourceSession.DescribeBattleState(standingParty, stableEnemies),
                Is.EqualTo("Enemies downed · encounter active"));
            Assert.That(CampfireSourceSession.DescribeBattleState(dyingParty, stableEnemies),
                Is.EqualTo("Both sides downed · encounter active"));
            Assert.That(CampfireSourceSession.DescribeBattleState(
                new[] { Life("display.party.one", 0, dead: true), Life("display.party.two", 0) }, standingEnemies),
                Is.EqualTo("Party downed · encounter active"), "A dead ally does not turn a living downed ally into a terminal result.");
            Assert.That(CampfireSourceSession.DescribeBattleState(standingParty,
                new[] { Life("display.enemy", 0, dead: true) }), Is.EqualTo("All enemies dead · encounter active"));
            Assert.That(CampfireSourceSession.DescribeBattleState(
                new[] { Life("display.party", 0, dead: true) }, standingEnemies), Is.EqualTo("Party dead · encounter active"));
            Assert.That(CampfireSourceSession.DescribeBattleState(
                new[] { Life("display.party", 0, dead: true) },
                new[] { Life("display.enemy", 0, dead: true) }), Is.EqualTo("Both sides dead · encounter active"));
            Assert.That(CampfireSourceSession.DescribeBattleState(standingParty, standingEnemies),
                Is.EqualTo("In progress"));
        }

        [Test]
        public void LivingZeroHpActorContinuesNativeTurnsAndRestores()
        {
            var session = new CampfireSourceSession(seed: 1);
            Snapshot checkpoint = null;
            // Genuine fixed-seed encounter: party chooses to wait, enemies use their
            // actual admitted attacks. No HP, death flags, clock or history is arranged.
            for (int transition = 0; transition < 60; transition++) {
                var current = session.Capture();
                var party = current.Lives.Where(x => CampfireSourceScenario.Party.Contains(x.ActorId)).ToArray();
                if (party.Any(x => x.Hp == 0 && !x.Dead)) {
                    checkpoint = current;
                    break;
                }

                var enemy = session.StepEnemy();
                if (enemy != null) {
                    Assert.That(enemy.Outcome, Is.EqualTo(Outcome.Committed), enemy.Code
                        + " at revision " + current.Revision + ", current actor " + current.Encounter.CurrentActor);
                    continue;
                }

                Command choice = null;
                foreach (string actor in CampfireSourceScenario.Party) {
                    var options = session.Options(actor);
                    choice = options.FirstOrDefault(x => x.Kind == CommandKind.SelectMercyBeneficiaries
                            && x.MercySelection.BeneficiaryIds.Count == 0)
                        ?? options.FirstOrDefault(x => (x.Kind == CommandKind.RespondOpportunityAttack
                            || x.Kind == CommandKind.RespondPress) && !x.Combat.Choice)
                        ?? options.FirstOrDefault(x => x.Kind == CommandKind.EndRegularTurn)
                        ?? options.FirstOrDefault(x => x.Kind == CommandKind.SelectCombatStance
                            && x.Combat.Stance == (int)CombatStance.Aggressive);
                    if (choice != null) break;
                }
                Assert.That(choice, Is.Not.Null, "The genuine waiting route must retain a native choice; current actor: "
                    + current.Encounter.CurrentActor + ", revision: " + current.Revision);
                var result = session.SubmitPlayer(choice);
                Assert.That(result.Outcome, Is.EqualTo(Outcome.Committed), result.Code);
            }

            Assert.That(checkpoint, Is.Not.Null, "The bounded fixed route must reach an actual living zero-HP actor.");
            Assert.That(CampfireSourceScenario.Enemies.Contains(checkpoint.Encounter.CurrentActor), Is.True,
                "The last native enemy attack supplies this continuation checkpoint.");
            Assert.That(session.BattleOutcome, Is.EqualTo("In progress"), "One living downed actor is not terminal defeat.");
            byte[] before = session.Save();
            var restored = new CampfireSourceSession(saved: before);
            Assert.That(restored.Save(), Is.EqualTo(before), "The genuine first-downed checkpoint restores exactly.");
            Assert.That(restored.BattleOutcome, Is.EqualTo("In progress"));

            var continued = session.StepEnemy();
            var replayed = restored.StepEnemy();
            Assert.That(continued, Is.Not.Null, "The host must preserve native continuation with a living downed actor.");
            Assert.That(replayed, Is.Not.Null);
            Assert.That(continued.Outcome, Is.EqualTo(Outcome.Committed), continued.Code);
            Assert.That(replayed.Outcome, Is.EqualTo(Outcome.Committed), replayed.Code);
            Assert.That(session.Capture().Revision, Is.GreaterThan(checkpoint.Revision));
            Assert.That(session.Capture().RuleClock > checkpoint.RuleClock, Is.True,
                "The actual end/start path advances the calendar needed by living dying/stable actors.");
            Assert.That(restored.Save(), Is.EqualTo(session.Save()), "Restored continuation retains exact native history and RNG.");
        }
    }
}
#endif
