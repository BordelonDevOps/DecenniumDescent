#if UNITY_EDITOR && DECENNIUM_TEST_ONLY
// Graphics-enabled Editor. Use fresh Check-CampfireCommander and Check-CampfireShotReview inputs only.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Roster = Decennium.Foundation.Laboratory.CampfireSourceRosterContent;

public static class CampfireSoldierHudProbe
{
    public static void Verify()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Use a batch Editor.");
        var folder = Path.GetFullPath("../artifacts/campfire-cinematic");
        Directory.CreateDirectory(folder);
        using var log = new StreamWriter(Path.Combine(folder, "HUD_SOLDIER.txt")) { AutoFlush = true };
        var failures=new System.Collections.Generic.List<Exception>();
        foreach (string test in new[] { "pending", "assessment", "suppression", "ready", "threat", "threatHit",
            "overwatch", "overwatchSnare", "overwatchPush", "overwatchDecline", "auto", "ordinary", "warning", "covering", "excess", "critical", "series", "limit", "mercy" })
            try{Run(test, folder, log);}
            catch(Exception error){log.WriteLine("FAIL "+test+" "+error.GetBaseException().Message);failures.Add(error);}
        if(failures.Count>0)throw new AggregateException(failures);
    }

    private static void Run(string test, string folder, TextWriter log)
    {
        string file = test == "assessment" || test == "suppression" || test=="series" ? "ready" : test.StartsWith("overwatch",StringComparison.Ordinal)||test=="auto"?"overwatch":
            test=="ordinary"||test=="warning"||test=="covering"?"shotReady":test;
        // The earlier source host exposes an immediate, mandatory Mercy choice.
        // Keep this supported HUD path separate from the c1 Soldier fixtures.
        var session = test == "mercy" ? new CampfireSourceSession(seed: 1) : new CampfireSourceSession(saved: File.ReadAllBytes(Path.Combine(folder, "inputs", file + ".bin")));
        var go = new GameObject("Opening test") { hideFlags = HideFlags.HideAndDontSave };
        var doc = go.AddComponent<UIDocument>();
        var settings = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/DecenniumTestOnly/Campfire3DPanel.asset"));
        doc.panelSettings = settings;
        var view = go.AddComponent<CampfireAmbushView>();
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        FieldInfo Field(string id) => typeof(CampfireAmbushView).GetField(id, flags);
        T Get<T>(string id) => (T)Field(id).GetValue(view);
        object Call(string id) => typeof(CampfireAmbushView).GetMethod(id, flags).Invoke(view, null);
        var invoke = typeof(Clickable).GetMethod("Invoke", flags | BindingFlags.Public, null, new[] {typeof(EventBase)}, null);
        void Check(bool ok, string message)
        {
            log.WriteLine((ok ? "PASS " : "FAIL ") + test + " r" + view.Revision + " " + message);
            if (!ok) throw new InvalidOperationException(message);
        }
        void Press(string id)
        {
            var root = doc.rootVisualElement;
            var b = root.Q<Button>(id) ?? root.Query<Button>().ToList().FirstOrDefault(x => x.text == id);
            if (b == null || !b.enabledInHierarchy || b.style.display == DisplayStyle.None)
                throw new InvalidOperationException("Unavailable " + id + " at r" + view.Revision);
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = b;
            invoke.Invoke(b.clickable, new object[] { evt });
        }
        void CheckBolt(Snapshot before)
        {
            var after=view.Snapshot;
            var attack=after.RangedAttacks.SingleOrDefault(a=>a.AttackerId==Roster.Soldier&&a.Revision==after.Revision);
            var host=new GameObject("Transient bolt probe"){hideFlags=HideFlags.HideAndDontSave};
            host.SetActive(false);
            var world=host.AddComponent<CampfireTacticalWorld>();
            var record=typeof(CampfireTacticalWorld).GetMethod("RecordBolts",flags);
            try{
                record.Invoke(world,new object[]{before,before});
                Check(world.BoltPresentationCount==0,"no tracer before settlement");
                record.Invoke(world,new object[]{before,after});
                record.Invoke(world,new object[]{before,after});
                var lines=host.GetComponentsInChildren<LineRenderer>(true);
                int expected=attack==null?0:1;
                Check(world.BoltPresentationCount==expected&&lines.Length==expected
                    &&(attack==null||world.LastBoltOutcome==(attack.Attack.Hit?"HIT":"MISS")),
                    "settled visible tracer count "+expected+" on repeated presentation");
            }finally{
                var material=(Material)typeof(CampfireTacticalWorld).GetField("boltMaterial",flags).GetValue(world);
                UnityEngine.Object.DestroyImmediate(host);
                if(material)UnityEngine.Object.DestroyImmediate(material);
            }
        }
        void Dispatch(Action submit)
        {
            var before=view.Snapshot;
            long revision = view.Revision;
            submit();
            var task = Get<Task>("pendingCommand");
            if (task != null)
            {
                if (!task.Wait(TimeSpan.FromSeconds(45))) throw new TimeoutException();
                Call("Update");
            }
            if (view.InputBusy || view.Revision != revision + 1)
                throw new InvalidOperationException("Expected one commit at " + revision + " " + Get<Label>("feedback").text);
            CheckBolt(before);
        }
        void Aim(string id)
        {
            var body = view.Snapshot.Actors.Single(x => x.Id == id);
            view.HoverTarget(id);
            view.PreviewAbilityTarget(id, body.X, body.Y);
        }
        void CheckSoldierBar(string tag, int width, int height)
        {
            var root = doc.rootVisualElement;
            var bar = root.Q<ScrollView>("ability-bar");
            var viewport = bar.contentViewport.worldBound;
            var buttons = bar.Query<Button>(className: "ability-button").ToList();
            string label = $"{tag} {width}x{height}";
            // Pin the r54 roster so dropping an offscreen ability cannot make a layout test pass.
            Check(buttons.Count == 19 && buttons.Select(b => b.name).Distinct().Count() == 19
                && bar.Q<Button>("ability-SniperShot") != null && bar.Q<Button>("ability-ReloadRepeatingCrossbow") != null
                && bar.Q<Button>("ability-TacticalAssessment") != null && bar.Q<Button>("ability-SuppressionFire") != null,
                $"{label} complete Soldier action bar ({buttons.Count} buttons)");
            bool Fits(VisualElement element)
            {
                if (element == null || !element.visible || element.resolvedStyle.display == DisplayStyle.None
                    || element.resolvedStyle.opacity <= 0) return false;
                var r = element.worldBound;
                return r.width > 0 && r.height > 0
                    && r.xMin >= Mathf.Max(0, viewport.xMin) - 1 && r.xMax <= Mathf.Min(width, viewport.xMax) + 1
                    && r.yMin >= Mathf.Max(0, viewport.yMin) - 1 && r.yMax <= Mathf.Min(height, viewport.yMax) + 1;
            }
            var clipped = buttons.Where(b => !Fits(b) || !Fits(b.Q<CampfireAbilityIcon>())
                || buttons.Any(other => other != b && other.worldBound.Overlaps(b.worldBound)))
                .Select(b => b.name + " " + b.worldBound).ToArray();
            Check(Mathf.Abs(root.worldBound.width - width) <= 1 && Mathf.Abs(root.worldBound.height - height) <= 1
                && bar.scrollOffset.sqrMagnitude <= 1 && clipped.Length == 0,
                $"{label} all buttons and icons visible without scrolling, panel {root.worldBound}, viewport {viewport}, "
                + $"offset {bar.scrollOffset}, clipped or overlapping [{string.Join(", ", clipped)}]");
        }
        void Capture(string tag, bool checkBar = false)
        {
            foreach (var width in checkBar ? new[] { 1024, 1440, 1600 } : new[] { 1024, 1600 })
            {
                int height = width == 1024 ? 640 : width == 1440 ? 810 : 900;
                CampfireOffscreen.Capture(doc, Path.Combine(folder, tag + width + ".png"), width, height);
                if (checkBar) CheckSoldierBar(tag, width, height);
            }
        }
        int Bolts() => view.Snapshot.RepeatingCrossbows.Single(b => b.OwnerId == Roster.Soldier).LoadedBoltLots.Count;
        long Hp(string id) => view.Snapshot.Lives.Single(x => x.ActorId == id).Hp;
        void InspectShot(RangedAttackRecord attack,string label,string odds,bool disadvantage)
        {
            var root=doc.rootVisualElement;
            var saved=session.Save();
            var roll=attack.Attack;
            string outcome=roll.Critical?"CRITICAL":roll.Hit?"HIT":"MISS";
            var shortcut=root.Q<Button>("latest-soldier-shot");
            Check(shortcut.style.display==DisplayStyle.Flex&&shortcut.text.StartsWith("Last shot  R")&&shortcut.text.Contains(odds)&&shortcut.text.Contains(outcome),
                "latest shot shortcut shows odds and result");
            Press("log-shots");
            var row=root.Q("shot-1");
            string Line(string style)=>row.Q<Label>(className:"shot-"+style)?.text??"";
            Check(view.CombatLogOpen&&root.Q("shot-scroll").style.display==DisplayStyle.Flex
                &&root.Q("combat-scroll").style.display==DisplayStyle.None&&root.Query<VisualElement>(className:"shot-row").ToList().Count==1
                &&Line("name").Contains(label)&&Line("name").Contains(CampfireAmbushView.Name(attack.TargetId))
                &&Line("result")==outcome&&Line("chance").Contains(odds+" hit · "+(disadvantage?"Disadvantage":"Normal"))
                &&(!disadvantage||Line("chance").Contains("5 ft")),"one visible shot, target and prior forecast");
            Check(Get<Label>("hitTotal").text==(roll.Hit?"1 / 1":"0 / 1")
                &&Get<Label>("damageTotal").text==attack.Damage.AfterDefense.ToString()
                &&Get<Label>("penaltyTotal").text==(disadvantage?"1":"0")
                &&Line("roll").Contains("d20")&&Line("roll").Contains(roll.Second==0?roll.First.ToString():roll.First+", "+roll.Second)
                &&Line("roll").Contains(roll.Selected+" +5 = "+(roll.Selected+5))
                &&Line("impact").Contains(attack.Damage.AfterDefense+" after defense")
                &&(roll.Hit?Line("formula").Contains(attack.Damage.Total+" piercing"):Line("formula")==""),
                "shot totals, selected die, modifier and damage");
            Check(Get<VisualElement>("targetPanel").style.display==DisplayStyle.None,"target card cleared while reviewing");
            Capture(test+"Shots");
            Press("log-all");
            Check(root.Q("shot-scroll").style.display==DisplayStyle.None&&Get<Label>("journal").text.Contains(label),"all events tab");
            Press("close-combat-log");
            Check(!view.CombatLogOpen,"close log");
            Press("latest-soldier-shot");
            Check(view.CombatLogOpen&&root.Q("shot-scroll").style.display==DisplayStyle.Flex
                &&root.Query<VisualElement>(className:"shot-row").ToList().Count==1,"shortcut reopens shots without duplication");
            Press("close-combat-log");
            Check(!view.CombatLogOpen&&saved.SequenceEqual(session.Save()),"review does not change encounter");
        }
        const string first = "camp.deep-dwarf.01", third = "camp.deep-dwarf.03";
        try
        {
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.decennium.foundation/Laboratory/Unity/CampfireAmbush.uss");
            if (!sheet) throw new InvalidOperationException("No Campfire stylesheet");
            view.Configure(sheet, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            Field("session").SetValue(view, session);
            Call("Initialize");
            var ui=doc.rootVisualElement;
            if(test=="mercy"){
                view.SelectActor(Roster.Paladin);
                Check(view.Snapshot.MercyPending!=null&&view.AvailableOptions.Any(c=>c.Kind==CommandKind.SelectMercyBeneficiaries),
                    "source host admits the Paladin's Mercy choice");
                view.ShowAbilityActions(CommandKind.SelectMercyBeneficiaries);
                CampfireOffscreen.Capture(doc,Path.Combine(folder,"mercy1024.png"),1024,640);
                var skip=ui.Query<Button>().ToList().FirstOrDefault(b=>b.text=="Continue without Mercy");
                Check(skip!=null&&skip.enabledInHierarchy&&skip.worldBound.width>0&&skip.worldBound.height>0&&
                    skip.worldBound.xMin>=0&&skip.worldBound.xMax<=1024&&skip.worldBound.yMin>=0&&skip.worldBound.yMax<=640,
                    "Mercy choice visible at 1024x640");
                Dispatch(()=>Press("Continue without Mercy"));
                Check(view.Snapshot.MercyPending==null,"Mercy resolved with one command");
                return;
            }
            if(test=="limit"){
                var original=File.ReadAllBytes(Path.Combine(folder,"inputs","limit.bin"));
                var title=ui.Q<Label>(className:"result-title");
                Check(view.Revision==640 && session.HistoryLimitReached && view.TurnLimitPaused && !view.BattleFinished
                    && title?.text=="Turn limit reached — Encounter unresolved." && !Get<Toggle>("automaticEnemies").value
                    && ui.Q<Button>("limit-save")?.enabledInHierarchy==true,"unresolved history limit with Save");
                Call("Update");
                Check(!view.InputBusy && original.SequenceEqual(session.Save()),"no dispatch or state change");
                Capture("historyLimit");
                Press("review-combat-log");
                Press("log-shots");
                Check(view.CombatLogOpen&&ui.Q("campfire-journal").parent.name=="campfire-result"
                    &&Get<Label>("hitTotal").text=="0 / 0","result review does not infer odds from stored attacks");
                Press("close-combat-log");
                Check(!view.CombatLogOpen&&ui.Q("campfire-journal").parent.name=="campfire-hud"
                    &&original.SequenceEqual(session.Save()),"result controls restored with identical state");
                Press("result-restart");
                Check(view.Revision==0 && !view.TurnLimitPaused && !view.AutoPartyEnabled && Get<Toggle>("automaticEnemies").value
                    && CampfireCommanderProfile.IsSelected(view.Snapshot),"fresh c1 restart without a player save");
                return;
            }
            view.SelectActor(Roster.Soldier);
            Check(CampfireCommanderProfile.IsSelected(view.Snapshot) && !view.AutoPartyEnabled, "manual Soldier");
            if(test=="ready") Capture("readyBar", true);
            if(test=="series"){
                // Play from the same fresh r54 to the r68 reaction. No restore
                // between shots, so the review must continue, not reset or double.
                void Choose(Func<Command,bool> filter)=>Dispatch(()=>view.Execute(view.AvailableOptions.First(filter)));
                Choose(c=>c.Kind==CommandKind.AttackRepeatingCrossbow&&c.Target==first);
                Press("latest-soldier-shot");
                Check(Get<Label>("damageTotal").text=="10","first shot counted before moving on");
                Press("close-combat-log");
                Choose(c=>c.Kind==CommandKind.DesignateOverwatch&&c.X==8&&c.Y==6);
                Choose(c=>c.Kind==CommandKind.EndRegularTurn);
                while(view.Revision<68){
                    var s=view.Snapshot;
                    if(CampfireSourceSession.HasAutomaticDecision(s)){
                        Dispatch(()=>typeof(CampfireAmbushView).GetMethod("RunCommand",flags)
                            .Invoke(view,new object[]{null,Type.Missing,null}));
                    }else{
                        string actor=CampfireSourceSession.HasPendingResponse(s)
                            ?CampfireSourceScenario.Party.First(a=>session.Options(a).Any(CampfirePartyGuide.Response))
                            :s.Encounter.CurrentActor;
                        if(view.SelectedActor!=actor)view.SelectActor(actor);
                        var action=CampfirePartyGuide.CombatAction(s,actor,view.AvailableOptions);
                        Dispatch(()=>view.Execute(action));
                    }
                }
                Check(session.Save().SequenceEqual(File.ReadAllBytes(Path.Combine(folder,"inputs","overwatch.bin"))),
                    "played to the same reaction snapshot with review enabled");
                if(view.SelectedActor!=Roster.Soldier)view.SelectActor(Roster.Soldier);
                Dispatch(()=>Press("overwatch-fire"));
                Dispatch(()=>Press("Apply Bleed"));
                var saved=session.Save();
                Call("ToggleParty");
                Check(view.AutoPartyEnabled,"enable Auto Party before reviewing");
                Press("latest-soldier-shot");
                Field("partyReady").SetValue(view,0f);
                Field("nextEnemy").SetValue(view,0f);
                Call("Update");
                var rows=Get<ScrollView>("shotScroll").contentContainer;
                Check(view.CombatLogOpen&&!view.InputBusy&&view.AutoPartyEnabled&&saved.SequenceEqual(session.Save())
                    &&Get<Label>("hitTotal").text=="2 / 2"&&Get<Label>("damageTotal").text=="25"
                    &&rows.childCount==2&&rows[0].name=="shot-2"&&rows[1].name=="shot-1",
                    "two shots newest first, excluding rider and no Auto Party dispatch during review");
                Capture("seriesShots");
                Press("close-combat-log");
                Check(!view.CombatLogOpen&&view.AutoPartyEnabled&&(bool)typeof(CampfireAmbushView)
                    .GetMethod("HandleCombatLogInput",flags).Invoke(view,null),"closing frame consumed without taking over party");
                return;
            }
            if(test=="critical"||test=="excess"){
                long oldHp=Hp(first);
                var option=view.AvailableOptions.First(c=>c.Kind==CommandKind.AttackRepeatingCrossbow&&c.Target==first);
                var expected=session.PreviewShot(option);
                Dispatch(()=>view.Execute(option));
                Press("open-combat-log");
                string detail=Get<Label>("journal").text;
                if(test=="critical")Check(detail.Contains("CRITICAL")&&detail.Contains("2d10 [4, 6]")&&detail.Contains("17 HP lost")
                    &&oldHp-Hp(first)==17,"critical with both retained damage dice");
                else Check(oldHp==1&&Hp(first)==0&&detail.Contains("11 after defense")&&detail.Contains("1 HP lost")
                    &&detail.Contains("10 excess"),"excess is not HP lost");
                InspectShot(view.Snapshot.RangedAttacks.Last(),"Crossbow",expected.PercentText,expected.Disadvantage);
                return;
            }
            if(test=="ordinary"||test=="warning"||test=="covering"){
                var kind=test=="ordinary"?CommandKind.AttackRepeatingCrossbow:test=="warning"?CommandKind.WarningShot:CommandKind.CoveringFire;
                var option=view.AvailableOptions.First(c=>c.Kind==kind&&c.Target==first);
                Check(CampfireTacticalWorld.NeedsShotPreview(option,null,-1,11)&&!CampfireTacticalWorld.NeedsShotPreview(option,option,10,11),
                    "preview guard covers "+kind);
                Dispatch(()=>view.Execute(option));
                var attack=view.Snapshot.RangedAttacks.Last();
                Check(attack.Damage.Amendment.AttackKind==test&&attack.Damage.AfterDefense==(test=="warning"?5:10),"damage for "+kind);
                Press("open-combat-log");
                InspectShot(attack,test=="ordinary"?"Crossbow":test=="warning"?"Warning Shot":"Covering Fire","75%",false);
                var save=session.Save();
                typeof(CampfireAmbushView).GetMethod("Restore",flags).Invoke(view,
                    new object[]{(Func<CampfireSourceSession>)(()=>new CampfireSourceSession(saved:save))});
                Press("open-combat-log");
                Press("log-shots");
                Check(Get<Label>("hitTotal").text=="0 / 0"&&ui.Q("shot-1")==null&&ui.Q("latest-soldier-shot").style.display==DisplayStyle.None
                    &&save.SequenceEqual(Get<CampfireSourceSession>("session").Save()),"same-revision restore clears review without rewriting encounter");
                return;
            }
            if(test.StartsWith("overwatch",StringComparison.Ordinal)||test=="auto"){
                const string sixth="camp.deep-dwarf.06";
                bool fire=test!="overwatchDecline";
                var before=view.Snapshot;
                var request=view.AvailableOptions.Single(c=>c.Kind==CommandKind.RespondOverwatch&&c.Combat.Choice==fire);
                var accept=ui.Query<Button>().ToList().Single(b=>b.text?.StartsWith("Fire at ",StringComparison.Ordinal)==true);
                Check(accept.text.Contains("Deep Dwarf 6")&&accept.text.Contains("75% hit · Normal")
                    &&ui.Query<Button>().ToList().Any(b=>b.text=="Hold fire")
                    &&!CampfireTacticalWorld.NeedsShotPreview(request,null,-1,1),"Overwatch reaction odds and explicit hold choice");
                if(fire){
                    Capture("overwatchOffer");
                    var viewport=Get<ScrollView>("actions").contentViewport.worldBound;
                    Check(accept.worldBound.yMin>=viewport.yMin-1&&ui.Q("overwatch-hold").worldBound.yMax<=viewport.yMax+1,
                        "Overwatch odds and hold action visible without scrolling");
                }
                var hp=Hp(sixth);
                if(test=="auto"){
                    Call("ToggleParty");
                    Check(view.AutoPartyEnabled,"party controls reaction");
                    Field("partyReady").SetValue(view,0f);
                    Field("nextEnemy").SetValue(view,0f);
                    Dispatch(()=>Call("TickParty"));
                    Call("ToggleParty");
                }else Dispatch(()=>Press(fire?accept.text:"Hold fire"));
                Check(view.Snapshot.Receipts.Last().Id==request.Id&&Bolts()==(fire?8:9)
                    &&view.Snapshot.RangedAttacks.Length==before.RangedAttacks.Length+(fire?1:0)
                    &&Hp(sixth)==hp-(fire?15:0),"one exact response with expected bolts, shot count and HP");
                if(!fire){
                    Check(ui.Q("latest-soldier-shot").style.display==DisplayStyle.None,"decline produces no shot shortcut");
                    return;
                }
                var reaction=view.Snapshot.RangedAttacks.Last();
                Check(reaction.TargetId==sixth&&reaction.Attack.First==13&&reaction.Damage.AfterDefense==15
                    &&reaction.Damage.Amendment.AttackKind=="overwatch","Overwatch hit on the actual target");
                Check(view.AvailableOptions.Any(c=>c.Kind==CommandKind.ResolveOverwatchRider&&c.OverwatchRider==OverwatchRider.Bleed),
                    "native Bleed rider offered");
                var effect=test=="overwatchSnare"?OverwatchRider.Snare:test=="overwatchPush"?OverwatchRider.Push:OverwatchRider.Bleed;
                var choices=view.AvailableOptions.Where(c=>c.Kind==CommandKind.ResolveOverwatchRider).ToArray();
                var current=choices.Single(c=>c.OverwatchRider==effect);
                var riderRow=ui.Q("overwatch-effects-row");
                Check(riderRow!=null&&riderRow.childCount==choices.Length&&choices.Length==3
                    &&choices.All(c=>riderRow.Q<Button>("rider-"+c.OverwatchRider)!=null)
                    &&riderRow.Q<Button>("rider-Push").text=="Attempt Push","exact admitted Overwatch effects without placeholder coordinates");
                if(test=="overwatch"){
                    var unpaid=session.Save();
                    foreach(int width in new[]{1024,1440}){
                        CampfireOffscreen.Capture(doc,Path.Combine(folder,"effects"+width+".png"),width,width==1024?640:810);
                        var viewport=Get<ScrollView>("actions").contentViewport.worldBound;
                        var cards=riderRow.Query<Button>().ToList().OrderBy(b=>b.worldBound.xMin).ToArray();
                        Check(cards.Length==3&&cards.All(b=>b.worldBound.width>80&&b.worldBound.height>28
                                &&b.worldBound.yMin>=viewport.yMin-1&&b.worldBound.yMax<=viewport.yMax+1
                                &&b.worldBound.xMin>=viewport.xMin-1&&b.worldBound.xMax<=viewport.xMax+1)
                            &&cards[0].worldBound.xMax<=cards[1].worldBound.xMin&&cards[1].worldBound.xMax<=cards[2].worldBound.xMin
                            &&(ui.Q("field-journal").resolvedStyle.display==DisplayStyle.None
                                ||!Get<VisualElement>("contextPanel").worldBound.Overlaps(ui.Q("field-journal").worldBound))
                            &&session.Save().SequenceEqual(unpaid),width+" three effects clear the journal and fit without overlap, scroll or payment");
                    }
                }
                Dispatch(()=>Press("rider-"+effect));
                var outcome=view.Snapshot.OverwatchRiderChoices.Single(r=>r.Id==current.Target);
                Check(view.Snapshot.Receipts.Last().Id==current.Id&&outcome.Choice==effect
                    &&outcome.Status==OverwatchRiderChoiceStatus.Resolved&&Bolts()==8
                    &&view.Snapshot.RangedAttacks.Length==before.RangedAttacks.Length+1
                    &&ui.Q("overwatch-effects-row")==null,
                    "one "+effect+" receipt, no extra bolt or shot, closes chooser");
                Press("open-combat-log");
                Check(Get<Label>("journal").text.Contains("1d8 [8]")&&Get<Label>("journal").text.Contains("15 piercing"),
                    "retained reaction damage after response");
                InspectShot(reaction,"Overwatch","75%",false);
                return;
            }
            if (test == "assessment" || test == "suppression"){
                var technique=view.AvailableOptions.First(c=>c.Kind==(test=="assessment"?CommandKind.TacticalAssessment:CommandKind.SuppressionFire));
                Check(!CampfireTacticalWorld.NeedsShotPreview(technique,null,-1,1),"non-shot bypasses preview guard");
                CampfireCommanderProbe.Check(view,ui,test=="assessment");
                Check(true,"Commander buttons, targeting, cancellation, commit and result");
                Press("open-combat-log");
                Check(Get<Label>("journal").text.Contains(test=="assessment"?"Tactical Assessment":"DEX DC 13"),"full log");
                Capture(test+"Log");
                Press("log-shots");
                Check(Get<Label>("emptyShots").style.display==DisplayStyle.Flex&&Get<Label>("hitTotal").text=="0 / 0"
                    &&ui.Q("latest-soldier-shot").style.display==DisplayStyle.None,"no direct shots counted");
                return;
            }
            bool threat = test=="threat"||test=="threatHit";
            var target=threat?third:first;
            long hpBefore=Hp(target);
            int startingBolts=Bolts();
            var bytes=session.Save();
            var forecast=threat?"56.25%":"75%";
            if(test=="pending"){
                Check(ui.Query<Label>(className:"opening-odds").ToList().Any(l=>l.text.Contains(forecast)), "before confirm opening");
                Dispatch(()=>Press("Confirm opening"));
            }else{
                var method=typeof(CampfireAmbushView).GetMethod("PreviewPrimaryWeapon",flags);
                object[] args={target,false,""};
                Check((bool)method.Invoke(view,args)&&((string)args[2]).Contains(forecast),"primary mouseover");
                var primary=view.AvailableOptions.First(c=>c.Kind==CommandKind.AttackRepeatingCrossbow&&c.Target==target);
                var sniper=view.AvailableOptions.First(c=>c.Kind==CommandKind.SniperShot&&c.Target==target);
                Command Pointer()=>(Command)typeof(CampfireAmbushView).GetProperty("PointerForecastOption",flags).GetValue(view);
                bool Guard(Command current,Command shown,int frame)=>CampfireTacticalWorld.NeedsShotPreview(current,shown,frame,11);
                Check(Pointer()==primary&&Guard(primary,null,-1)&&!Guard(primary,primary,10)&&Guard(sniper,primary,10)&&Guard(primary,sniper,10)
                    &&Guard(sniper,sniper,11)&&Guard(sniper,sniper,9)&&!Guard(sniper,sniper,10)&&!Guard(null,null,10),
                    "only a prior-frame forecast for the identical direct option permits immediate fire");
                if(test=="ready"){
                    var other=view.AvailableOptions.First(c=>c.Kind==CommandKind.SniperShot&&c.Target!=target);
                    Check(Guard(sniper,other,10),"wrong enemy cannot reuse forecast");
                    // A command from another session has no bound facts here. Exercise
                    // the missing-data fallback without proposing it to the engine.
                    var foreign=new CampfireSourceSession(saved:bytes).Options(Roster.Soldier)
                        .First(c=>c.Kind==CommandKind.SniperShot&&c.Target==target);
                    var unavailable=(string)typeof(CampfireAmbushView).GetMethod("ShotPointer",flags,null,
                        new[]{typeof(Command),typeof(string)},null).Invoke(view,new object[]{foreign,"Sniper Shot"});
                    Check(session.PreviewShot(foreign)==null&&unavailable.Contains("Odds unavailable")&&!unavailable.Contains("%")
                        &&Pointer()==foreign&&Guard(sniper,Pointer(),10)&&bytes.SequenceEqual(session.Save()),
                        "no prediction invented or confirmation inherited from unbound preview");
                }
                Press("ability-SniperShot");
                Aim(target);
                Check(view.AimIsValid && Pointer()==sniper && view.TargetingPointerHint.Contains(forecast)
                    && Get<Label>("targetingHint").text.Contains(threat?"Disadvantage":"Normal")
                    && bytes.SequenceEqual(session.Save()),"hover without payment");
                if(threat)Check(view.TargetingPointerHint.Contains("5 ft")&&view.TargetingPointerHint.Contains("2d20 · keep lower"),
                    "visible threat and disadvantage dice explained");
                var mark=typeof(CampfireAmbushView).GetMethod("MarkShotPreview",flags);
                mark.Invoke(view,new object[]{sniper});
                Check(view.TargetingPointerHint.Contains("Click again to fire")&&Get<Label>("targetingHint").text.Contains("Click again to fire")
                    &&bytes.SequenceEqual(session.Save()),"preview-only instruction on pointer and strip without payment");
                var pointer=Get<Label>("worldPointerHint");
                view.SetWorldPointerHint(view.TargetingPointerHint,new Vector2(Screen.width/2,Screen.height/2));
                // The batch panel has no physical cursor. Anchor only the screenshot.
                pointer.style.left=535;pointer.style.top=200;
                Capture(test+"Aim", test=="ready");
                Check(ui.Q<Button>("field-combat-log").resolvedStyle.display==DisplayStyle.Flex
                    &&ui.Q<Button>("field-combat-log").worldBound.width>0,"direct review shortcut available during targeting");
                if(test=="ready"){
                    var other=view.AvailableOptions.First(c=>c.Kind==CommandKind.SniperShot&&c.Target!=target);
                    Aim(other.Target);
                    Check(Pointer()==other&&!view.TargetingPointerHint.Contains("again"),"target change drops the held instruction");
                    Aim(target);
                    Check(Pointer()==sniper&&!view.TargetingPointerHint.Contains("again"),"returning does not restore the prior instruction");
                }
                Press("field-combat-log");
                Check(view.CombatLogOpen&&!view.HasAim&&Pointer()==null&&ui.Q("review-shield").style.display==DisplayStyle.Flex,
                    "review clears old preview and shields the action bar");
                Press("log-shots");
                Press("close-combat-log");
                Check(!view.CombatLogOpen&&view.IsTargeting&&ui.Q("review-shield").style.display==DisplayStyle.None
                    &&!view.AimIsValid&&bytes.SequenceEqual(session.Save()),"review leaves ability armed without confirming or spending");
                Aim(target);
                Check(Pointer()==sniper&&!view.TargetingPointerHint.Contains("again"),"new aim after dismissal requires a fresh preview");
                Dispatch(()=>{
                    Check(view.ConfirmAbilityTarget(),"first submit accepted");
                    var pending=Get<Task>("pendingCommand");
                    Check(pending!=null&&!view.ConfirmAbilityTarget()&&pending==Get<Task>("pendingCommand"),"double submit ignored");
                });
                Check(view.Snapshot.Receipts.Last().Id==sniper.Id,"exact selected shot receipt");
            }
            var shot=view.Snapshot.RangedAttacks.Last();
            var roll=shot.Attack;
            Press("open-combat-log");
            var text=Get<Label>("journal").text;
            Check(text.Contains("Sniper Shot")&&text.Contains("d20")&&text.Contains(roll.First.ToString())&&
                text.Contains("+5 = "+(roll.Selected+roll.Modifier))&&Bolts()==startingBolts-1,"actual dice, selected roll, modifier and one bolt");
            if(test=="threatHit")Check(text.Contains("16, 11")&&roll.Selected==11&&text.Contains("1d12 [6]")
                    &&text.Contains("+3 DEX")&&text.Contains("+2 bolt")&&text.Contains("+2 stance")
                    &&text.Contains("13 piercing")&&text.Contains("13 HP lost")&&Hp(third)==hpBefore-13,"disadvantaged hit and actual HP loss");
            else if(threat)Check(text.Contains("2, 3")&&text.Contains("MISS")&&Hp(third)==hpBefore,"both rolls and miss");
            else Check(text.Contains("1d12 [11]")&&text.Contains("+3 DEX")&&text.Contains("+2 bolt")&&
                    text.Contains("+2 stance")&&text.Contains("18 piercing")&&Hp(first)==hpBefore-18,"damage and target HP");
            Capture(test+"Log");
            InspectShot(shot,"Sniper Shot",forecast,threat);
            Check(ui.Q("campfire-journal").style.display==DisplayStyle.None,"close log");
            if(test=="ready"){
                view.RestartEncounter();
                Press("menu-combat-log");
                Press("log-shots");
                Check(view.Revision==0&&Get<Label>("hitTotal").text=="0 / 0"&&ui.Q("shot-1")==null
                    &&ui.Q("latest-soldier-shot").style.display==DisplayStyle.None,"restart clears all shot details");
            }
        }
        finally
        {
            var clone = Get<PanelSettings>("runtimePanelSettings");
            Field("runtimePanelSettings").SetValue(view, null);
            UnityEngine.Object.DestroyImmediate(go);
            if (clone) UnityEngine.Object.DestroyImmediate(clone);
            UnityEngine.Object.DestroyImmediate(settings);
        }
    }
}
#endif
