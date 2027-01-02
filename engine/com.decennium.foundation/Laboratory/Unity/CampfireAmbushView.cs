#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class CampfireAmbushView : MonoBehaviour
    {
        [SerializeField] private StyleSheet style;
        [SerializeField] private Font font;
        private PanelSettings originalPanelSettings,runtimePanelSettings;
        private CampfireSourceSession session;
        private Snapshot presentation;
        private Command committed;
        private string selected, previousTurn, responseActor;
        private VisualElement panel, party, resourceRow, endTurn, responseBanner, abilityTooltip, contextPanel, targetPanel;
        private Label contextTitle, targetTitle, targetState;
        private ProgressBar selectedHealth, targetHealth;
        private Image selectedPortrait;
        private VisualElement selectedPortraitFrame;
        private Label selectedPortraitName, selectedPortraitHp;
        private string hoveredTarget;
        private ScrollView abilityBar;
        private Label abilityTitle, tooltipTitle, tooltipBody, tooltipTarget, tooltipChoices, resourceDetails;
        private readonly Dictionary<CommandKind,Button> abilityButtons = new Dictionary<CommandKind,Button>();
        private Label turn, selectedTitle, selectionHint, feedback, outcome, journal;
        private Label hazardHint;
        private VisualElement resultPanel;
        private Label resultMessage;
        private bool worldIntentEnabled;
        public bool CanIssueWorldIntent=>worldIntentEnabled&&!InputBusy&&!WatchDecision&&!ChoosingDoses&&!ChoosingPartySetup
            &&presentation?.SourcePoison?.Active==null;
        public bool BattleFinished => presentation!=null&&CampfireSourceSession.IsBattleFinished(presentation);
        private ScrollView actions;
        public bool TurnLimitPaused { get; private set; }
        private Toggle automaticEnemies;
        private readonly Queue<string> history = new Queue<string>();
        private IReadOnlyList<Command> options = Array.Empty<Command>();
        private float nextEnemy;
        private bool started;
        private Task<CampfireSourceSession> pendingLoad;
        private VisualElement loadShade;
        public bool LoadingEncounter=>pendingLoad!=null;
        // Development timing runs use a separate save slot. Never overwrite the player's save.
        private static readonly bool measure=Array.IndexOf(Environment.GetCommandLineArgs(),"-campfireTiming")>=0;
        public uint EncounterSeed=>session?.SourceSeed??0;
        // A requested fixture is for initial construction only. Restores use their
        // own identity and New ambush retains the normal interactive draw.
        private static uint? InitialSeed(string[] args)
        {
            const string flag="-campfireSeed";
            int index=Array.IndexOf(args,flag);
            if(index<0)return null;
            if(index!=Array.LastIndexOf(args,flag)||index+1>=args.Length||
                !uint.TryParse(args[index+1],System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture,out uint seed)||
                !CampfireSourceSession.PlayerSeeds.Contains(seed))
                throw new ArgumentException("Specify -campfireSeed once with one of "+string.Join(", ",CampfireSourceSession.PlayerSeeds)+".");
            return seed;
        }
        private uint FreshSeed()
        {
            // Keep scripted runs reproducible. Only a fresh interactive game
            // samples entropy. Never inspect a roll, or advance the simulation.
            if(Application.isEditor||Application.isBatchMode||measure)return 1;
            var pool=CampfireSourceSession.PlayerSeeds.Where(seed=>seed!=EncounterSeed).ToArray();
            var draw=new byte[1];
            int limit=256-256%pool.Length;
            using(var entropy=System.Security.Cryptography.RandomNumberGenerator.Create()){
                do {entropy.GetBytes(draw);} while(draw[0]>=limit);
            }
            return pool[draw[0]%pool.Length];
        }
        private double loadStart,frameStart;
        private int loadFrame;
        private string SaveDirectory=>Path.Combine(Application.persistentDataPath,"DecenniumTestOnly",measure?"timing":"");
        public event Action Changed;
        public event Action<Command> CommandCommitted;
        public event Action<Snapshot,Snapshot> StateCommitted;
        public event Action<Snapshot> StateReplaced;
        public event Action NavigationCancelled;
        public event Action<string> ActorFocusRequested;
        public Snapshot Snapshot => presentation;
        public IReadOnlyList<Command> AvailableOptions => options;
        public string SelectedActor => selected;
        private string LegacySavePath=>Path.Combine(SaveDirectory,"campfire-source-v1.ddsave");
        private string FireSavePath=>Path.Combine(SaveDirectory,"campfire-fire-v1.ddsave");
        private string ApproachSavePath=>Path.Combine(SaveDirectory,"campfire-approach-v1.ddsave");
        private string PriorPath=>Path.Combine(SaveDirectory,"campfire-finish-v1.ddsave");
        private string ContinuationPath=>Path.Combine(SaveDirectory,"campfire-continuation-v1.ddsave");
        private string HealingChantPath=>Path.Combine(SaveDirectory,"campfire-chant-v1.ddsave");
        private string WardSavePath=>Path.Combine(SaveDirectory,"campfire-ward-v1.ddsave");
        private string MedicSavePath=>Path.Combine(SaveDirectory,"campfire-medic-v1.ddsave");
        private string BulwarkSavePath=>Path.Combine(SaveDirectory,"campfire-bulwark-v1.ddsave");
        private string SentinelSavePath=>Path.Combine(SaveDirectory,"campfire-sentinel-v1.ddsave");
        private string ShadeSavePath=>Path.Combine(SaveDirectory,"campfire-shade-v1.ddsave");
        private string TeamSavePath=>Path.Combine(SaveDirectory,"campfire-team-v1.ddsave");
        private string FlankSavePath=>Path.Combine(SaveDirectory,"campfire-flank-v1.ddsave");
        private string ShelterSavePath=>Path.Combine(SaveDirectory,"campfire-shelter-v1.ddsave");
        private string RampartSavePath=>Path.Combine(SaveDirectory,"campfire-rampart-v1.ddsave");
        private string PreviousSavePath=>CampfireBastionProfile.IsSelected(presentation)&&File.Exists(RampartSavePath)?RampartSavePath
            :CampfireRampartProfile.IsSelected(presentation)&&File.Exists(ShelterSavePath)?ShelterSavePath
            :CampfireShelterProfile.IsSelected(presentation)&&File.Exists(FlankSavePath)?FlankSavePath
            :CampfireFlankProfile.IsSelected(presentation)&&File.Exists(TeamSavePath)?TeamSavePath
            :CampfireTeamProfile.IsSelected(presentation)&&File.Exists(ShadeSavePath)?ShadeSavePath
            :CampfireShadeProfile.IsSelected(presentation)&&File.Exists(SentinelSavePath)?SentinelSavePath
            :CampfireSentinelProfile.IsSelected(presentation)&&File.Exists(BulwarkSavePath)?BulwarkSavePath
            :CampfireBulwarkProfile.IsSelected(presentation)&&File.Exists(MedicSavePath)?MedicSavePath
            :CampfireMedicProfile.IsSelected(presentation)&&File.Exists(WardSavePath)?WardSavePath:PriorPath;
        public string SavePath => CampfireBastionProfile.IsSelected(presentation)?Path.Combine(SaveDirectory,"campfire-bastion-v1.ddsave")
            :CampfireRampartProfile.IsSelected(presentation)?RampartSavePath
            :CampfireShelterProfile.IsSelected(presentation)?ShelterSavePath
            :CampfireFlankProfile.IsSelected(presentation)?FlankSavePath
            :CampfireTeamProfile.IsSelected(presentation)?TeamSavePath
            :CampfireShadeProfile.IsSelected(presentation)?ShadeSavePath
            :CampfireSentinelProfile.IsSelected(presentation)?SentinelSavePath
            :CampfireBulwarkProfile.IsSelected(presentation)?BulwarkSavePath
            :CampfireMedicProfile.IsSelected(presentation)
            ?MedicSavePath
            :CampfireWardProfile.IsSelected(presentation)?WardSavePath
            :CampfireChantProfile.IsSelected(presentation)
            ?CampfireChantProfile.Healing(presentation)?HealingChantPath:Path.Combine(SaveDirectory,"campfire-chant-control-v1.ddsave")
            :CampfireContinuationProfile.IsSelected(presentation)?ContinuationPath
            :CampfireCompletionProfile.IsSelected(presentation)?PriorPath
            :CampfireApproachProfile.IsSelected(presentation)?ApproachSavePath
            :CampfireDivineSmiteProfile.IsSelected(presentation)
            ?Path.Combine(SaveDirectory,"campfire-divine-smite-v1.ddsave")
            :CampfireHazardProfile.IsSelected(presentation)?FireSavePath:LegacySavePath;
        private string LoadPath => File.Exists(SavePath)?SavePath
            :CampfireBastionProfile.IsSelected(presentation)&&File.Exists(RampartSavePath)?RampartSavePath
            :CampfireRampartProfile.IsSelected(presentation)&&File.Exists(ShelterSavePath)?ShelterSavePath
            :CampfireShelterProfile.IsSelected(presentation)&&File.Exists(FlankSavePath)?FlankSavePath
            :CampfireFlankProfile.IsSelected(presentation)&&File.Exists(TeamSavePath)?TeamSavePath
            :CampfireTeamProfile.IsSelected(presentation)&&File.Exists(ShadeSavePath)?ShadeSavePath
            :CampfireShadeProfile.IsSelected(presentation)&&File.Exists(SentinelSavePath)?SentinelSavePath
            :CampfireSentinelProfile.IsSelected(presentation)&&File.Exists(BulwarkSavePath)?BulwarkSavePath
            :CampfireBulwarkProfile.IsSelected(presentation)&&File.Exists(MedicSavePath)?MedicSavePath
            :CampfireMedicProfile.IsSelected(presentation)&&File.Exists(WardSavePath)?WardSavePath
            :CampfireWardProfile.IsSelected(presentation)&&File.Exists(HealingChantPath)?HealingChantPath
            :CampfireChantProfile.IsSelected(presentation)&&File.Exists(ContinuationPath)?ContinuationPath
            :CampfireContinuationProfile.IsSelected(presentation)&&File.Exists(PriorPath)?PriorPath
            :CampfireCompletionProfile.IsSelected(presentation)&&File.Exists(ApproachSavePath)?ApproachSavePath
            :CampfireDivineSmiteProfile.IsSelected(presentation)&&File.Exists(FireSavePath)?FireSavePath:LegacySavePath;
        public long Revision => presentation?.Revision ?? -1;
        public int ActorCount => presentation?.Actors.Length ?? 0;
        public void Configure(StyleSheet stylesheet, Font textFont) { style=stylesheet; font=textFont; }
        // A hidden HUD still owns its in-flight submission. Rebuild the controls
        // only after it settles, then publish once from Update before accepting input.
        private void OnEnable() { if(started&&pendingCommand==null) Initialize(); }
        private void Start() { started=true; Initialize(); }
        // Only new infiltrations run this transition. A restored session already
        // owns its receipt history, including any unfinished legacy preparation.
        private static CampfireSourceSession StartInfiltration(uint seed)
        {
            var fresh=new CampfireSourceSession(seed:seed,infiltration:true);
            var begin=fresh.Options(PoisonThief).Single(c=>c.Kind==CommandKind.BeginCampfireApproach);
            var result=fresh.SubmitPlayer(begin);
            if(result.Outcome!=Outcome.Committed)
                throw new InvalidOperationException("Cannot begin the approach. "+result.Code);
            if(measure){
                var s=fresh.Capture();
                Debug.Log($"CampfireInfiltration seed={seed} revision={s.Revision} time={s.RuleClock.Numerator} doses={s.SourcePoison.Doses.Count} actor={PoisonThief} phase={s.SourceApproach.Phase}");
            }
            return fresh;
        }
        private void Initialize()
        {
            if(panel!=null)return;
            if(session==null){
                uint? requested;
                try {requested=InitialSeed(Environment.GetCommandLineArgs());}
                catch(ArgumentException error){
                    Debug.LogError(error.Message);enabled=false;
                    if(!Application.isEditor)Application.Quit(2);
                    return;
                }
                session=StartInfiltration(requested??FreshSeed());
                selected=PoisonThief;
            }
            selected=selected??CampfireSourceScenario.Party[0];
            var document=GetComponent<UIDocument>();
            originalPanelSettings=document.panelSettings;
            runtimePanelSettings=Instantiate(originalPanelSettings);
            runtimePanelSettings.scaleMode=PanelScaleMode.ConstantPixelSize;
            runtimePanelSettings.scale=Mathf.Max(1f,Screen.height/900f);
            document.panelSettings=runtimePanelSettings;
            var root=document.rootVisualElement;
            root.pickingMode=PickingMode.Ignore;
            panel=new VisualElement {name="campfire-hud",pickingMode=PickingMode.Ignore};
            if(style!=null)panel.styleSheets.Add(style);
            if(font!=null)panel.style.unityFont=font;
            root.Add(panel);
            panel.RegisterCallback<KeyDownEvent>(evt=>{
                if(evt.keyCode!=KeyCode.Escape||CombatLogOwnsInput||BattleFinished||TurnLimitPaused)return;
                evt.StopImmediatePropagation();
                CancelPlayerIntent();
            },TrickleDown.TrickleDown);
            panel.RegisterCallback<GeometryChangedEvent>(e=>{LayoutFieldDock(e.newRect.width,e.newRect.height);if(contextPanel!=null)contextPanel.schedule.Execute(LayoutActionPopover);});
            var header=Box(panel,"campfire-header","hud-surface");
            var heading=Box(header,"campfire-heading","campfire-heading");
            Text(heading,"CAMPFIRE AMBUSH","scene-title");turn=Text(heading,"","turn-label");outcome=Text(heading,"","outcome");
            hazardHint=Text(panel,"Campfire · 1d4 fire on contact or turn start","hazard-hint");hazardHint.pickingMode=PickingMode.Ignore;hazardHint.style.display=DisplayStyle.None;
            var utility=Box(panel,"campfire-utility","utility-panel");
            var menuButton=AddButton(utility,"☰",()=>ToggleMenu());menuButton.name="campfire-menu-button";menuButton.tooltip="Menu · saves and controls";
            var menu=Box(utility,"campfire-menu","hud-surface");menu.style.display=DisplayStyle.None;
            var files=Box(menu,"save-controls","save-controls");AddButton(files,"Save",SaveEncounter);AddButton(files,"Load",BeginLoadEncounter);
            AddButton(files,"New ambush",RestartEncounter).name="new-ambush";
            var repeat=AddButton(menu,"Repeat seed",RepeatEncounter,"menu-actions");
            repeat.name="repeat-seed";repeat.tooltip="Return to preparation with this seed. Your save stays intact.";
            var prior=AddButton(menu,"Load previous version",()=>BeginRestore(PreviousSavePath,false),"menu-actions");
            prior.name="previous-version";prior.style.display=DisplayStyle.None;
            var fork=AddButton(menu,"Continue in new slot",ContinueEncounter,"menu-actions");
            fork.name="continue-version";fork.style.display=DisplayStyle.None;
            AddButton(menu,"All actions",()=>{SetMenuVisible(false);ShowAllActions();},"menu-actions");
            automaticEnemies=new Toggle("Auto enemies & downed turns") {value=automaticEnemies?.value??true};automaticEnemies.AddToClassList("enemy-toggle");menu.Add(automaticEnemies);
            Text(menu,"Click to move / target\nEsc or right-click · cancel\n1–4 · select companion\nWASD / middle drag · pan\nQ/E · rotate   Wheel · zoom\nF · focus   T · target", "control-hint");
            targetPanel=Box(panel,"campfire-target","target-panel");targetPanel.pickingMode=PickingMode.Ignore;
            targetTitle=Text(targetPanel,"","target-title");targetTitle.pickingMode=PickingMode.Ignore;
            targetHealth=new ProgressBar {lowValue=0,highValue=100};targetHealth.AddToClassList("target-health");targetHealth.pickingMode=PickingMode.Ignore;
            targetHealth.generateVisualContent+=CampfireHudArt.Engraving.DrawVitality;
            targetHealth.RegisterValueChangedCallback(_=>targetHealth.MarkDirtyRepaint());
            targetPanel.Add(targetHealth);
            targetState=Text(targetPanel,"","target-state");targetState.pickingMode=PickingMode.Ignore;
            targetPanel.style.display=DisplayStyle.None;
            var dock=Box(panel,"campfire-bottom-dock","bottom-dock");dock.pickingMode=PickingMode.Ignore;
            party=Box(dock,"campfire-party","party-row");
            var portraitFrame=Box(dock,"campfire-selected-portrait","selected-portrait-frame");selectedPortraitFrame=portraitFrame;
            selectedPortrait=Portrait(portraitFrame,selected,"selected-portrait","selected-portrait");
            selectedPortraitName=Text(portraitFrame,"","selected-portrait-name");selectedPortraitName.pickingMode=PickingMode.Ignore;
            selectedPortraitHp=Text(portraitFrame,"","selected-portrait-hp");selectedPortraitHp.pickingMode=PickingMode.Ignore;
            BuildPortraitFocus(portraitFrame);
            var abilityShell=Box(dock,"campfire-abilities","hud-surface");
            var selectedSummary=Box(abilityShell,"selected-summary","selected-summary");
            var identity=Box(selectedSummary,"selected-identity","selected-identity");selectedTitle=Text(identity,"","selected-title");
            selectedHealth=new ProgressBar {lowValue=0,highValue=100};selectedHealth.AddToClassList("selected-health");portraitFrame.Add(selectedHealth);selectedHealth.pickingMode=PickingMode.Ignore;
            var currentResources=Box(selectedSummary,"current-resources","current-resources");resourceRow=Box(currentResources,"resources","resource-row");
            var classResources=Box(selectedSummary,"class-resources","class-resources");resourceDetails=Text(classResources,"","resource-details");
            selectionHint=Text(selectedSummary,"","selection-hint");
            BuildSoldierReadiness(classResources,classResources);
            BuildMovementReadout(currentResources);
            stanceDefault=AddButton(currentResources,"",TogglePreferredStance,"stance-default");
            stanceDefault.name="stance-default";
            abilityTitle=Text(abilityShell,"AVAILABLE ACTIONS","ability-bar-title");
            abilityBar=new ScrollView(ScrollViewMode.Horizontal) {name="ability-bar",horizontalScrollerVisibility=ScrollerVisibility.Auto,verticalScrollerVisibility=ScrollerVisibility.Hidden};abilityBar.AddToClassList("ability-strip");abilityShell.Add(abilityBar);
            abilityBar.contentContainer.RegisterCallback<GeometryChangedEvent>(_=>FitHudActionTray());
            endTurn=Box(dock,"turn-controls","turn-controls");
            BuildFieldJournal(dock);
            BuildCombatLog(menu);
            feedback=Text(panel,"Prepare your party, then leave safety.","feedback");feedback.pickingMode=PickingMode.Ignore;
            contextPanel=Box(panel,"campfire-actions","hud-surface");
            var contextHeader=Box(contextPanel,"context-header","context-header");contextTitle=Text(contextHeader,"Choose an action","context-title");AddButton(contextHeader,"×",HideContext,"close-context");
            responseBanner=Box(contextPanel,"response-banner","response-banner");
            actions=new ScrollView(ScrollViewMode.Vertical) {name="available-actions",horizontalScrollerVisibility=ScrollerVisibility.Hidden};actions.AddToClassList("actions");contextPanel.Add(actions);
            contextPanel.style.display=DisplayStyle.None;
            contextPanel.RegisterCallback<GeometryChangedEvent>(_=>{if(contextPanel.style.display!=DisplayStyle.None)PositionHudPopover(contextPanel,hudChoiceAnchor);});
            abilityTooltip=Box(panel,"ability-tooltip","hud-surface");abilityTooltip.pickingMode=PickingMode.Ignore;
            tooltipTitle=Text(abilityTooltip,"","tooltip-title");tooltipBody=Text(abilityTooltip,"","tooltip-body");tooltipTarget=Text(abilityTooltip,"","tooltip-target");tooltipTarget.pickingMode=PickingMode.Ignore;tooltipChoices=Text(abilityTooltip,"","tooltip-choices");tooltipTitle.pickingMode=PickingMode.Ignore;tooltipBody.pickingMode=PickingMode.Ignore;tooltipChoices.pickingMode=PickingMode.Ignore;HideAbilityTooltip();
            BuildTargetingPanel();
            BuildApproachControls();
            paladinDefense=Text(header,"","paladin-defense");
            paladinDefense.name="paladin-defense";paladinDefense.pickingMode=PickingMode.Ignore;
            paladinDefense.style.fontSize=12;paladinDefense.style.marginTop=3;
            paladinDefense.style.whiteSpace=WhiteSpace.Normal;
            BuildSoldierDefense(header);
            BuildThiefPlan(header);
            BuildPartySwitch();
            BuildPoisonTray();
            BuildTurnControls(menu);
            InstallCampfireTrim();
            // Ignore the entire decoration, including UI Toolkit's own progress
            // children. The header also contains actual preparation controls.
            MakeStatusTransparent(header);
            MakeStatusTransparent(targetPanel);
            InstallInputNotice();
            if(pendingCommand==null){
                if(presentation==null)Log("Party ready at the camp perimeter.");
                Refresh();
            }
        }
        internal static void MakeStatusTransparent(VisualElement element)
        {
            if(element is Button||element is Toggle||element is DropdownField||element is ScrollView)return;
            element.pickingMode=PickingMode.Ignore;
            for(int i=0;i<element.hierarchy.childCount;i++)MakeStatusTransparent(element.hierarchy[i]);
        }

        private Label inputNotice;
        private float inputNoticeUntil;
        private int busyPressFrame=-1,hudPressFrame=-1,noticeFrame=-1;
        internal bool HudOwnsPress=>hudPressFrame==Time.frameCount;
        private void InstallInputNotice()
        {
            inputNotice=new Label {name="campfire-input-notice",pickingMode=PickingMode.Ignore};
            var style=inputNotice.style;
            style.position=Position.Absolute;style.top=Length.Percent(22);
            style.alignSelf=Align.Center;style.unityTextAlign=TextAnchor.MiddleCenter;
            style.fontSize=14;style.color=new Color(1,.86f,.59f);
            style.backgroundColor=new Color(.052f,.075f,.086f,.95f);
            style.paddingLeft=style.paddingRight=14;style.paddingTop=style.paddingBottom=5;
            style.borderBottomLeftRadius=style.borderBottomRightRadius=10;
            style.borderTopLeftRadius=style.borderTopRightRadius=10;
            style.display=DisplayStyle.None;
            panel.Add(inputNotice);
            panel.RegisterCallback<PointerDownEvent>(e=>{
                if(e.button!=0)return;
                hudPressFrame=Time.frameCount;
                // The Auto Party handoff has its own cancellation protocol.
                var hit=e.target as VisualElement;
                if(partySwitch!=null&&(hit==partySwitch||hit!=null&&partySwitch.Contains(hit)))return;
                if(ConsumeBusyPress())e.StopImmediatePropagation();
            },TrickleDown.TrickleDown);
        }

        private void Notice(string text)
        {
            if(inputNotice==null)return;
            noticeFrame=Time.frameCount;
            inputNotice.text=text;
            inputNotice.style.display=DisplayStyle.Flex;
            inputNotice.BringToFront();
            inputNoticeUntil=Time.unscaledTime+1.05f;
        }

        // A click during a worker submission belongs to the old state, even
        // when Update publishes the result before the world processes input.
        internal bool ConsumeBusyPress()
        {
            if(busyPressFrame==Time.frameCount)return true;
            if(pendingCommand==null)return false;
            busyPressFrame=Time.frameCount;
            Notice("Resolving action · click again when ready");
            return true;
        }

        internal void ExplainWorldLock()
        {
            Notice(presentation?.SourceApproach?.PendingActivity!=null?"Finish or cancel preparation first"
                :responseActor!=null?"Resolve the pending response first"
                :awaitingStance?"Choose a stance first"
                :ChoosingDoses?"Finish choosing poison first"
                :presentation?.Encounter!=null?"Wait for your turn or resolve the current choice"
                :"Finish the current choice first");
        }

        internal void ObservePrimaryPress(bool overHud)
        {
            if(!measure)return;
            int frame=Time.frameCount;
            double start=Stamp();
            Debug.Log($"CampfireInput frame={frame} busy={(InputBusy||busyPressFrame==frame?1:0)} overHud={(overHud?1:0)}");
            StartCoroutine(MeasureInputFrame(frame,start));
        }
        private System.Collections.IEnumerator MeasureInputFrame(int frame,double start)
        {
            yield return new WaitForEndOfFrame();
            Debug.Log($"CampfireAck frame={frame} ms={Stamp()-start:F1}");
        }

        private static VisualElement Box(VisualElement parent,string name,string css)
        {var value=new VisualElement {name=name};value.AddToClassList(css);parent.Add(value);return value;}
        private static Image Portrait(VisualElement parent,string actor,string name,string css)
        {
            var value=new Image {name=name,image=CampfireHudArt.Portrait(actor),scaleMode=ScaleMode.ScaleAndCrop,pickingMode=PickingMode.Ignore,userData=actor};
            value.AddToClassList(css);parent.Add(value);return value;
        }
        private static Label Text(VisualElement parent,string text,string css)
        {
            var value=new Label(text);value.AddToClassList(css);
            if(css=="party-name"||css=="scene-title"||css=="dose-title"||css=="target-title"){
                if(!lookedForTitleFace){
                    lookedForTitleFace=true;
                    if(Font.GetOSInstalledFontNames().Contains("Georgia"))
                        titleFace=Font.CreateDynamicFontFromOSFont("Georgia",18);
                }
                if(titleFace)value.style.unityFontDefinition=FontDefinition.FromFont(titleFace);
            }
            parent.Add(value);return value;
        }
        private static bool lookedForTitleFace;
        private static Font titleFace;
        private static Button AddButton(VisualElement parent,string text,Action action,string css=null)
        {var value=new Button(action){text=text};if(css!=null)value.AddToClassList(css);parent.Add(value);return value;}
        public void SaveEncounter(){ClearPreparationPlayback();CancelNavigation();Attempt(()=>{
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
            new FileSaveStore().Save(SavePath,new SnapshotCodec().Decode(session.Save()));
        },"Encounter saved.");}
        private static CampfireSourceSession ReadEncounter(string path)
            =>CampfireSourceSession.LoadPlayerSnapshot(new FileSaveStore().Load(path));

        // Scripted probes can still restore synchronously. Interactive loads reconstruct a
        // completely separate owner on a worker and publish only after strict replay succeeds.
        public void LoadEncounter(){ClearPreparationPlayback();CancelNavigation();Restore(()=>ReadEncounter(LoadPath));}
        private void BeginLoadEncounter()=>BeginRestore(LoadPath,false);
        private void ContinueEncounter()=>BeginRestore(null,true);
        private void BeginRestore(string path,bool fork)
        {
            if(InputBusy)return;
            OpeningHandoff=false;StopParty();ClearPreparationPlayback();CancelNavigation();CancelAbilityTargeting();
            var current=session;
            loadFrame=Time.frameCount;loadStart=Time.realtimeSinceStartupAsDouble;
            panel.SetEnabled(false);resultPanel?.SetEnabled(false);
            loadShade=Box(panel.parent,"campfire-loading","battle-result");
            if(style!=null)loadShade.styleSheets.Add(style);
            if(font!=null)loadShade.style.unityFont=font;
            var card=Box(loadShade,"loading-card","result-card");
            Text(card,"CAMPFIRE AMBUSH","result-kicker");
            Text(card,"Restoring encounter","result-title");
            Text(card,"Checking saved actions and combat history…","loading-progress");
            string selection=selected;
            pendingLoad=Task.Run(()=>{
                var restored=fork?current.ContinueCombat():ReadEncounter(path);
                WarmChoices(restored,selection,restored.Capture());
                return restored;
            });
        }
        private void PollLoad()
        {
            if(!pendingLoad.IsCompleted)return;
            var task=pendingLoad;pendingLoad=null;
            loadShade.RemoveFromHierarchy();loadShade=null;
            panel.SetEnabled(true);resultPanel?.SetEnabled(true);
            Restore(()=>task.GetAwaiter().GetResult());
            if(measure)Debug.Log($"CampfireLoad ms={(Time.realtimeSinceStartupAsDouble-loadStart)*1000:F1} frames={Time.frameCount-loadFrame} revision={presentation.Revision}");
        }
        private void Restore(Func<CampfireSourceSession> read){OpeningHandoff=false;StopParty();Attempt(()=>{
            session=read();
            var restored=session.Capture();
            if(TurnLimitPaused&&CampfireContinuationProfile.IsSelected(restored))automaticEnemies.SetValueWithoutNotify(true);
            logRound=restored.Encounter?.Round??0;
            stanceAttemptTurn=restored.Encounter?.CurrentTurnId;
            FrontlineImpactTarget=null;InterposingActor=null;PendingVitals=null;interposeVitalsHeld=false;failedAutoEnd=-1;previousTurn=null;ClearCombatLog();SetMenuVisible(false);nextEnemy=Time.realtimeSinceStartup+.9f;
            feedback.text=CampfireCompletionProfile.IsSelected(restored)?"Saved encounter restored.":
                "Earlier rules restored. Restart for the new fight ending.";
            Log(feedback.text);
        },null,()=>StateReplaced?.Invoke(presentation));}
        public void RestartEncounter()=>StartAmbush(false);
        private void RepeatEncounter(){if(CampfireWardProfile.IsSelected(presentation))StartAmbush(true);}
        private void StartAmbush(bool repeat){if(InputBusy)return;ClearPreparationPlayback();CancelNavigation();Attempt(()=>{
            bool infiltrate=!repeat||CampfireInfiltrationProfile.IsSelected(presentation);
            var next=infiltrate?StartInfiltration(repeat?EncounterSeed:FreshSeed())
                :new CampfireSourceSession(seed:EncounterSeed,ward:true,
                    medic:CampfireMedicProfile.IsSelected(presentation),
                    bulwark:CampfireBulwarkProfile.IsSelected(presentation),
                    sentinel:CampfireSentinelProfile.IsSelected(presentation),
                    shade:CampfireShadeProfile.IsSelected(presentation),
                    team:CampfireTeamProfile.IsSelected(presentation),
                    flank:CampfireFlankProfile.IsSelected(presentation),
                    shelter:CampfireShelterProfile.IsSelected(presentation),
                    rampart:CampfireRampartProfile.IsSelected(presentation),
                    bastion:CampfireBastionProfile.IsSelected(presentation));
            OpeningHandoff=false;StopParty();session=next;stanceAttemptTurn=null;
            selected=infiltrate?PoisonThief:CampfireSourceScenario.Party[0];
            failedAutoEnd=-1;previousTurn=null;ClearCombatLog();SetMenuVisible(false);automaticEnemies.SetValueWithoutNotify(true);
        },"A new encounter begins.",()=>StateReplaced?.Invoke(presentation));}
        public void SelectParty(int index)
        {if(index<0||index>=CampfireSourceScenario.Party.Count)throw new ArgumentOutOfRangeException(nameof(index));SelectActor(CampfireSourceScenario.Party[index]);}
        public void SelectActor(string actor)
        {
            if(InputBusy||BattleFinished||TurnLimitPaused||AwaitingInterpose||!CampfireSourceScenario.Party.Contains(actor))return;
            // Inspecting a companion must not dismiss a response, a queued opening,
            // the acting character's abilities, or their End Turn command.
            if(TurnControlsPinned&&actor!=selected&&actor!=responseActor){
                if(responseActor==null&&!IsTargeting)HoverTarget(actor);
                return;
            }
            if(partyAuto&&!IsPreparing||ChoosingPartySetup)StopParty("Manual control.");
            CloseCombatLog();ClearPreparationPlayback();CancelNavigation();SetMenuVisible(false);selected=actor;Refresh(false);
        }
        public void ShowTargetActions(string target)
        {
            if(!CanIssueWorldIntent||!CampfireSourceScenario.Enemies.Contains(target)||!PartyCanObserve(target)
                ||presentation.Lives.Single(x=>x.ActorId==target).Dead){
                StopTargetedApproach();return;
            }
            if(TryFinishTargetedApproach(target))return;
            var attacks=options.Where(c=>CampfireActionPresentationCatalog.Intent(c).Target==target&&Group(c)=="Attacks").ToArray();
            feedback.text=attacks.Length>0?"Choose an attack against "+Name(target)+".":"No attack is currently available against "+Name(target)+".";
            ShowContext("Attack · "+Name(target));HoverTarget(target);
            actions.Clear();
            AddButton(actions,"All actions",ShowAllActions,"back-actions");
            var fold=new Foldout {text="Attacks · "+Name(target),value=true};
            fold.AddToClassList("action-group");actions.Add(fold);
            foreach(var command in attacks){var captured=command;AddButton(fold,ShotChoiceLabel(command),()=>ExecuteFromHud(captured),"command-action");}
            if(attacks.Length==0)Text(fold,"Select another target or return to all actions.","empty-state");
            actions.scrollOffset=Vector2.zero;
        }
        public void ShowAbilityActions(CommandKind kind)=>OpenAbilityActions(kind,CommandSource.Direct);
        private void OpenAbilityActions(CommandKind kind,CommandSource source)
        {
            if(InputBusy||BattleFinished||panel==null||presentation==null||AwaitingInterpose||presentation.SourceWard?.ShieldPending==true)return;
            if(TurnControlsPinned&&CampfireSourceScenario.Party.Contains(hoveredTarget))HoverTarget(null);
            CloseCombatLog();
            if(partyAuto&&!IsPreparing||ChoosingPartySetup)StopParty("Manual control.");
            RememberAbilityAnchor(kind);
            if(IsPreparing&&CampfireCompletionProfile.IsSelected(presentation)&&(kind==CommandKind.ApplyPreparedPoison
                ||kind==CommandKind.BeginPoisonPreparation||kind==CommandKind.InterruptPoisonPreparation)){OpenPoisonTray();return;}
            if(kind==CommandKind.CancelPreparedOverwatch&&responseActor==null){
                var clear=options.FirstOrDefault(c=>c.Kind==kind);
                if(clear!=null){CancelNavigation();HideContext();HideAbilityTooltip();ExecuteCurrentOption(clear,source);return;}
            }
            if(kind==CommandKind.ReloadRepeatingCrossbow){ActivateSoldierReload(source);return;}
            if(kind==CommandKind.Hide&&presentation.SourceApproach?.PendingActivity!=null){
                ExplainWorldLock();return;
            }
            if(kind==CommandKind.Hide&&source==CommandSource.Hud&&OpeningHideWait() is Command wait){
                WaitThenHide(wait);return;
            }
            if(IsPreparing&&(!CampfireScoutedProfile.Staging(presentation)||!options.Any(c=>c.Kind==CommandKind.DeclareCampfireOpening
                &&c.CampfireOpening.Intent.Kind==kind&&c.Target!=""))&&options.Any(c=>c.Kind==CommandKind.DeclareCampfireOpening&&c.CampfireOpening.Intent.Kind==kind&&c.CampfireOpening.Intent.Target=="")){ShowAmbushIntentChoices(kind);return;}
            // Every new action intent replaces the prior aim and route, including
            // menu-based actions and temporarily unavailable cards.
            CancelNavigation();
            SetMenuVisible(false);
            if(kind==CommandKind.Hide||kind==CommandKind.StandFromProne||kind==CommandKind.UseVanish
                ||(kind==CommandKind.TakeGuard&&responseActor==null)
                ||CampfireChantCommands.Own(kind)||kind==CommandKind.EndSanctuary
                ||kind==CommandKind.CancelPreparedBackstab){
                var single=options.Where(c=>c.Kind==kind).ToArray();
                if(single.Length==1){HideAbilityTooltip();HideContext();ExecuteCurrentOption(single[0],source);return;}
            }
            if(kind==CommandKind.UseProtectiveStance&&responseActor==null){OpenProtection();return;}
            if(BeginAbilityTargeting(kind))return;
            if(responseActor!=null){feedback.text=Name(responseActor)+" must finish the pending response first.";return;}
            var choices=options.Where(c=>c.Kind==kind).ToArray();
            if(choices.Length==0){ShowUnavailableAbility(kind);return;}
            ShowContext(AbilityTitle(kind));
            actions.Clear();AddButton(actions,"All actions",ShowAllActions,"back-actions");
            var fold=new Foldout {text=AbilityTitle(kind),value=true};fold.AddToClassList("action-group");actions.Add(fold);
            if(kind==CommandKind.HandleMeleeWeapon)BuildWeaponChoices(fold,choices);
            else if(kind==CommandKind.ApplyPreparedPoison&&CampfireShadeProfile.IsSelected(presentation))BuildCoatingChoices(fold,choices);
            else if(kind==CommandKind.UseDivineInvocation)BuildInvocationPicker(fold,choices);
            else foreach(var command in choices){var captured=command;AddButton(fold,ShotChoiceLabel(command),()=>ExecuteFromHud(captured),"command-action");}
            foreach(var button in abilityButtons)button.Value.EnableInClassList("ability-selected",button.Key==kind);
            actions.scrollOffset=Vector2.zero;feedback.text="Choose a "+AbilityTitle(kind).ToLowerInvariant()+" option.";
            HideAbilityTooltip();
        }
        private void BuildWeaponChoices(VisualElement fold,IEnumerable<Command> choices)
        {
            // Put recovery ahead of stowing. Keep separate native item identities
            // and coatings, even when the pack contains two otherwise matching blades.
            string Caption(Command c){
                var coat=presentation.SourcePoison?.Coatings.FirstOrDefault(x=>x.Present&&x.WeaponId==c.Target);
                return ShotChoiceLabel(c)+(coat==null?"":" · "+PoisonName(presentation,coat.DoseId));
            }
            foreach(var group in choices.OrderBy(c=>c.Inventory.Handling==HandlingKind.Pickup?0:
                c.Inventory.Handling==HandlingKind.Retrieve?1:2).GroupBy(Caption)){
                if(group.Count()==1){
                    var option=group.First();
                    AddButton(fold,group.Key,()=>ExecuteFromHud(option),"command-action");
                    continue;
                }
                var copies=new Foldout{text=group.Key+" ×"+group.Count(),value=false};
                copies.AddToClassList("action-group");fold.Add(copies);
                int index=0;
                foreach(var option in group.OrderBy(c=>c.Target,StringComparer.Ordinal))
                    AddButton(copies,PreparationItemName(option.Target)+" "+(++index),()=>ExecuteFromHud(option),"command-action");
            }
        }
        private void ShowContext(string title)
        {ClearPreparationWindow();if(poisonTray!=null)poisonTray.style.display=DisplayStyle.None;panel.RemoveFromClassList("has-poison-tray");contextTitle.text=title;contextPanel.style.display=DisplayStyle.Flex;HideAbilityTooltip();contextPanel.schedule.Execute(LayoutActionPopover);}
        private void HideContext()
        {
            if(responseActor!=null||options.Any(c=>c.Kind==CommandKind.SelectCombatStance))return;
            ClearPreparationWindow();contextPanel.style.display=DisplayStyle.None;HideAbilityTooltip();RefreshPoisonTray();
        }
        private bool requestingActionMenu;
        private void ShowAllActions()
        {
            if(AwaitingInterpose)return;
            requestingActionMenu=true;
            try{Refresh(false);}
            finally{requestingActionMenu=false;}
            ShowContext(responseActor!=null?"Response required":"Available actions");
        }
        public void HoverTarget(string actor)
        {
            if(presentation!=null&&actor!=null&&!PartyCanObserve(actor))actor=null;
            hoveredTarget=actor;if(targetPanel==null||presentation==null)return;
            MarkTimelineTarget();
            var life=presentation.Lives.SingleOrDefault(x=>x.ActorId==actor);
            if(life==null||actor==FrontlineImpactTarget||actor==InterposingActor){targetPanel.style.display=DisplayStyle.None;return;}
            targetPanel.style.display=DisplayStyle.Flex;targetTitle.text=Name(actor);
            targetHealth.value=(float)life.Hp/life.MaximumHp*100;targetHealth.title=life.Hp+" / "+life.MaximumHp+" HP";
            targetState.text=life.Dead?"Fallen":life.Hp==0?(life.Stable?"Unconscious · stable":"Unconscious · dying"):life.Prone?"Prone":"";
            if(selected==CampfireSourceRosterContent.Thief&&CampfireSourceScenario.Enemies.Contains(actor)
                &&CampfireFeintProfile.IsSelected(presentation)&&SourceFeintRules.Advantage(presentation,selected,actor))
                targetState.text+=(targetState.text.Length==0?"":" · ")+"Feint · weapon advantage this turn";
            if(CampfireGuardianProfile.IsSelected(presentation)){
                if(CampfireSourceScenario.Enemies.Contains(actor)&&SourceGuardianRules.Challenged(presentation,actor))
                    targetState.text+=(targetState.text.Length==0?"":" · ")+"Challenged";
                if(actor==CampfireSourceRosterContent.Paladin&&SourceProtectiveRules.Active(presentation))
                    targetState.text+=(targetState.text.Length==0?"":" · ")+"Protective Stance · AC "+SourceProtectiveRules.ArmorClass(presentation);
                if(CampfireSourceScenario.Party.Contains(actor)&&SourceGuardianRules.Bolstered(presentation,actor))
                    targetState.text+=(targetState.text.Length==0?"":" · ")+"Bolstered";
                if(life.TemporaryHp>0)targetHealth.title+="  +"+life.TemporaryHp+" temp";
            }
            string wards=WardStatus(presentation,actor);
            if(wards.Length>0)targetState.text+=(targetState.text.Length==0?"":" · ")+wards;
            if(!life.Dead&&CampfireCommanderProfile.IsSelected(presentation)&&CampfireSourceScenario.Enemies.Contains(actor)){
                // HoverTarget has already excluded unobserved actors. Show only active
                // player effects here; armor and cover stay in the paid result.
                var assessment=presentation.TacticalAssessments.LastOrDefault(x=>x.EnemyActorId==actor
                    &&x.Status==TacticalAssessmentStatus.Active);
                bool slowed=presentation.SuppressionSlows.Any(x=>x.TargetActorId==actor&&x.Status==SuppressionSlowStatus.Active);
                if(CampfireSentinelProfile.IsSelected(presentation)){
                    foreach(var effect in presentation.SoldierTacticalEffects.Where(e=>e.TargetActorId==actor
                        &&e.SourceActorId==CampfireSourceRosterContent.Soldier&&e.Status==SoldierTacticalEffectStatus.Active))
                        targetState.text+=(targetState.text.Length>0?"\n":"")+(effect.Kind==SoldierTacticalEffectKind.CoveringFire
                            ?"Covering Fire · −2 vs Soldier’s allies":"Warning Shot · Next attack at disadvantage");
                }
                if(assessment!=null||slowed){
                    string modifier=assessment==null?"":Name(assessment.AllyActorId)+" +1 to hit";
                    if(slowed)modifier+=(modifier.Length>0?" · ":"")+"Speed −10 ft";
                    targetState.text+=(targetState.text.Length>0?"\n":"")+modifier;
                }
            }
        }
        private void ToggleMenu()
        {
            if(ChoosingPartySetup)StopParty();
            CancelNavigation();HideAbilityTooltip();
            var menu=panel.Q<VisualElement>("campfire-menu");
            bool opening=menu.resolvedStyle.display==DisplayStyle.None;
            SetMenuVisible(opening);if(opening)feedback.text="";
        }
        private void SetMenuVisible(bool visible)
        {
            if(panel==null)return;
            if(visible){
                CloseCombatLog();
                var repeat=panel.Q<Button>("repeat-seed");
                repeat.text="Repeat seed "+EncounterSeed;
                repeat.style.display=CampfireWardProfile.IsSelected(presentation)?DisplayStyle.Flex:DisplayStyle.None;
                panel.Q<Button>("previous-version").style.display=File.Exists(PreviousSavePath)&&SavePath!=PreviousSavePath?DisplayStyle.Flex:DisplayStyle.None;
                panel.Q<Button>("continue-version").style.display=CanContinue?DisplayStyle.Flex:DisplayStyle.None;
            }
            panel.Q<VisualElement>("campfire-menu").style.display=visible?DisplayStyle.Flex:DisplayStyle.None;
            panel.EnableInClassList("menu-open",visible);
        }
        private bool CanContinue=>CampfireCoordinatedProfile.IsSelected(presentation)&&!CampfireContinuationProfile.IsSelected(presentation);
        private bool TurnControlsPinned=>presentation?.Encounter!=null&&CampfireCompletionProfile.IsSelected(presentation)
            &&(responseActor!=null||CampfireSourceScenario.Party.Contains(presentation.Encounter.CurrentActor));
        private bool expandedActions;
        private string barActor;

        // These are shortcuts into the same catalog as More. Never manufacture an
        // action (e.g. a free stand or weapon draw) because a shortcut is visible.
        private IEnumerable<CommandKind> MainActions()
        {
            var life=presentation.Lives.Single(l=>l.ActorId==selected);
            if(life.Prone)yield return CommandKind.StandFromProne;
            var attack=PrimaryWeaponAction();
            bool unarmed=attack==CommandKind.AttackMeleeWeapon&&!presentation.MeleeWeaponReadiness.Any(
                w=>w.Kind==WeaponReadinessKind.Held&&life.HeldItems.Contains(w.ItemId));
            if(unarmed&&options.Any(c=>c.Kind==CommandKind.HandleMeleeWeapon
                &&(c.Inventory.Handling==HandlingKind.Retrieve||c.Inventory.Handling==HandlingKind.Pickup)))
                yield return CommandKind.HandleMeleeWeapon;
            yield return attack;
            if(selected==CampfireSourceRosterContent.Soldier){
                yield return CommandKind.SniperShot;
                bool staging=IsPreparing&&CampfireCoordinatedProfile.IsSelected(presentation);
                yield return staging?CommandKind.PrepareOverwatch:CommandKind.DesignateOverwatch;
                yield return staging&&CampfireCoordination.OverwatchPlan(presentation)!=null
                    ?CommandKind.CancelPreparedOverwatch:CommandKind.SuppressionFire;
                if(CampfireSentinelProfile.IsSelected(presentation)&&!staging){
                    yield return CommandKind.CoveringFire;
                    yield return CommandKind.WarningShot;
                    yield return CommandKind.TacticalAssessment;
                    yield return options.Any(c=>c.Kind==CommandKind.TacticalRepositionStep)
                        ?CommandKind.TacticalRepositionStep:CommandKind.ActivateTacticalReposition;
                }
                yield return CommandKind.ReloadRepeatingCrossbow;
            }else if(selected==CampfireSourceRosterContent.Thief){
                if(CampfireCoordinatedProfile.IsSelected(presentation)){
                    yield return CommandKind.Hide;
                    if(IsPreparing){
                        yield return CommandKind.PrepareBackstab;
                        yield return CommandKind.ApplyPreparedPoison;
                        yield return CommandKind.CancelPreparedBackstab;
                    }else{
                        if(CampfireShadeProfile.IsSelected(presentation))yield return CommandKind.ApplyPreparedPoison;
                        yield return CommandKind.UseCunningMovement;
                        yield return CommandKind.UseVanish;
                        yield return CommandKind.UseFeint;
                    }
                    yield break;
                }
                if(IsPreparing||options.Any(c=>c.Kind==CommandKind.Hide))yield return CommandKind.Hide;
                yield return CommandKind.ApplyPreparedPoison;
                yield return CommandKind.UseFeint;
                yield return CommandKind.Disengage;
            }else if(selected==CampfireSourceRosterContent.Paladin){
                yield return CommandKind.UseLayOnHands;
                yield return CommandKind.UseRighteousChallenge;
                if(!IsPreparing&&CampfireBulwarkProfile.IsSelected(presentation))yield return CommandKind.TakeGuard;
                yield return CommandKind.UseProtectiveStance;
                yield return CommandKind.UseBolsteringPresence;
            }else if(selected==CampfireSourceRosterContent.Cleric){
                yield return CommandKind.UseHealingRite;
                yield return CommandKind.UseDivineSmite;
                yield return CommandKind.UseConsecrate;
                yield return CommandKind.UseDivineInvocation;
                // Only one button is shown. Stay in the same slot on subsequent pulses.
                if(!IsPreparing&&CampfireChantProfile.IsSelected(presentation))
                    yield return presentation.SourceChant?.Active==true?CommandKind.MaintainSacredChant:CommandKind.StartSacredChant;
                if(!IsPreparing&&presentation.SourceChant?.Active==true)yield return CommandKind.EndSacredChant;
                if(!IsPreparing&&CampfireWardProfile.IsSelected(presentation)){
                    yield return CommandKind.CastArcaneWard;
                    yield return CommandKind.CastSanctuary;
                    if(CampfireMedicProfile.IsSelected(presentation))yield return CommandKind.UseTraumaResponse;
                    yield return CommandKind.CastSpareTheDying;
                    yield return CommandKind.EndSanctuary;
                }
                yield return CommandKind.CastKnownSpell;
            }
        }
        private string QuickCaption(CommandKind kind)
        {
            switch(kind){
                case CommandKind.AttackMeleeWeapon:return selected==CampfireSourceRosterContent.Thief
                    &&options.Any(c=>CampfireCoordination.IsPlannedStrike(presentation,c))?"Backstab":"Attack";
                case CommandKind.AttackRepeatingCrossbow:return "Shoot";
                case CommandKind.HandleMeleeWeapon:return "Rearm";
                case CommandKind.StandFromProne:return "Stand "+(TestOnlyClubAttackPolicy.WalkingSpeed(presentation,selected)/2)+" ft";
                case CommandKind.UseHealingRite:case CommandKind.UseLayOnHands:return "Heal";
                case CommandKind.UseConsecrate:return "Consecrate";
                default:return ShortAbilityTitle(kind);
            }
        }
        private void ToggleActionBar()
        {
            if(InputBusy||responseActor!=null||AwaitingInterpose)return;
            expandedActions=!expandedActions;
            RebuildAbilityBar();
            abilityBar.scrollOffset=Vector2.zero;
        }
        // Only the visual structure survives publication. The shell never holds
        // a command, a projected card or a previous snapshot.
        // A retained quick tile belongs to the same actor and ability.
        // Recompute every badge from current state. Only keep a label if its
        // slot and role still match, so transient styles cannot leak across roles.
        private static Label BadgeAt(Button button,ref int slot,string text,string css,string role=null)
        {
            int index=slot++;
            string key=role??css;
            if(index<button.childCount&&button[index] is Label label&&label.userData as string==key){
                if(label.text!=text)label.text=text;
                return label;
            }
            while(button.childCount>index)button.RemoveAt(button.childCount-1);
            var created=Text(button,text,css);
            created.userData=key;
            return created;
        }
        private sealed class ActionTile
        {
            internal int Count;
            internal bool Previewed;
            internal Label Caption;
        }
        private readonly Dictionary<CommandKind,ActionTile> actionTiles=new Dictionary<CommandKind,ActionTile>();
        private CommandKind[] quickOrder;
        private VisualElement quickRow;
        private void RebuildAbilityBar()
        {
            HideAbilityTooltip();abilityTitle.text="AVAILABLE ACTIONS";
            var controls=new[]{CommandKind.EndRegularTurn,CommandKind.EndFixedEncounter,CommandKind.AdvanceClock,CommandKind.BeginWorldStep,CommandKind.SuspendWorldStep,CommandKind.ResumeWorldStep,CommandKind.BeginCampfireApproach,CommandKind.ResolveCampfireInitiativeTie,CommandKind.CancelCampfireActivity,CommandKind.DiscardCampfireOpening};
            var cards=session.ActionCards(selected).Where(c=>!controls.Contains(c.Kind)
                &&c.Kind!=CommandKind.RespondInterpose&&c.Kind!=CommandKind.DeclineShield
                &&(c.Kind!=CommandKind.CastShield||presentation.SourceWard?.ShieldPending!=true)
                &&(c.Kind!=CommandKind.UseProtectiveStance||!IsPreparing&&CampfireProtectiveProfile.IsSelected(presentation))
                &&(!CampfireGuardianProfile.IsCommand(c.Kind)||!IsPreparing&&CampfireGuardianProfile.IsSelected(presentation))
                &&(c.Kind!=CommandKind.UseFeint||!IsPreparing&&CampfireFeintProfile.IsSelected(presentation))).ToArray();
            if(selected!=barActor){barActor=selected;expandedActions=false;quickOrder=null;}
            bool simplify=CampfireCompletionProfile.IsSelected(presentation);
            bool quick=simplify&&!expandedActions;
            var primary=quick?MainActions().Join(cards,k=>k,c=>c.Kind,(k,c)=>c).ToArray():null;
            bool reuse=quick&&quickRow!=null&&quickOrder!=null&&abilityBar.Contains(quickRow)
                &&quickOrder.SequenceEqual(primary.Select(c=>c.Kind));
            bool docked=panel.ClassListContains("field-dock");
            panel.EnableInClassList("quick-actions",quick);
            if(!reuse){
                if(!docked)selectedPortraitFrame.RemoveFromHierarchy();
                abilityBar.Clear();abilityButtons.Clear();actionTiles.Clear();
                quickRow=null;
                quickOrder=quick?primary.Select(c=>c.Kind).ToArray():null;
            }
            if(simplify&&!quick)AddButton(abilityBar,"‹  Back",ToggleActionBar,"tray-toggle").name="collapse-actions";
            foreach(var section in quick?new[]{"PRIMARY"}:new[]{"WEAPONS","CLASS","COMMON","EQUIPMENT"}){
                var sectionKinds=quick?primary
                    :cards.Where(c=>CardSection(c.Kind)==section).ToArray();
                if(!reuse&&(section=="CLASS"||quick)){
                    if(!docked)abilityBar.Add(selectedPortraitFrame);
                    else if(selectedPortraitFrame.parent!=party.parent)party.parent.Add(selectedPortraitFrame);
                }
                if(sectionKinds.Length==0&&!quick)continue;
                var row=quickRow;
                if(!reuse){
                    var column=Box(abilityBar,"ability-section-"+section.ToLowerInvariant(),"ability-section");
                    string heading=section=="WEAPONS"?"ARMS":section=="EQUIPMENT"?"GEAR":section=="CLASS"?Name(selected).ToUpperInvariant():section;
                    if(!quick)Text(column,heading,"ability-section-title");
                    row=Box(column,"ability-row-"+section.ToLowerInvariant(),"ability-row");
                    row.AddToClassList("slots-"+Mathf.Clamp(Mathf.CeilToInt(sectionKinds.Length/2f),1,8));
                    if(quick)quickRow=row;
                }
                foreach(var card in sectionKinds){
                    var kind=card.Kind;
                    Button button;
                    ActionTile tile;
                    if(reuse){
                        tile=actionTiles[kind];
                        button=abilityButtons[kind];
                    }else{
                        tile=actionTiles[kind]=new ActionTile();
                        button=new Button(()=>OpenAbilityActions(kind,CommandSource.Hud)){name="ability-"+kind,userData=kind};
                        button.AddToClassList("ability-button");
                        button.Add(new CampfireAbilityIcon(kind,selected));
                        tile.Caption=Text(button,"","ability-caption");
                        button.RegisterCallback<PointerDownEvent>(_=>RememberHudAnchor(button));
                        button.RegisterCallback<PointerMoveEvent>(evt=>{
                            if(tile.Previewed||evt.pressedButtons!=0||evt.deltaPosition.sqrMagnitude==0||InputBusy||AwaitingInterpose)return;
                            tile.Previewed=true;
                            ShowAbilityTooltip(kind,tile.Count);
                        });
                        button.RegisterCallback<PointerLeaveEvent>(_=>{tile.Previewed=false;HideAbilityTooltip();});
                        button.RegisterCallback<FocusInEvent>(_=>ShowAbilityTooltip(kind,tile.Count));
                        button.RegisterCallback<FocusOutEvent>(_=>HideAbilityTooltip());
                        row.Add(button);abilityButtons.Add(kind,button);
                    }
                    tile.Previewed=false;
                    tile.Count=card.AvailableCommands.Count;
                    tile.Caption.text=quick?QuickCaption(kind):ShortAbilityTitle(kind);
                    button.tooltip=AbilityTitle(kind);
                    bool waitForHide=kind==CommandKind.Hide&&OpeningHideWait()!=null;
                    if(waitForHide)tile.Caption.text="Wait + Hide";
                    bool ready=card.Available||waitForHide||kind==CommandKind.AttackMeleeWeapon&&CanIssueWorldIntent&&HasMeleeApproachReadiness();
                    button.EnableInClassList("ability-unavailable",!ready);
                    button.EnableInClassList("ability-ready",ready);
                    int recharge=kind==CommandKind.UseCunningMovement?SourceThiefRules.CunningRecharge(presentation)
                        :kind==CommandKind.UseFeint?SourceFeintRules.Recharge(presentation)
                        :CampfireActionPresentationCatalog.CommanderRecharge(presentation,selected,kind);
                    bool protecting=kind==CommandKind.UseProtectiveStance&&SourceProtectiveRules.Active(presentation);
                    bool guardReady=kind==CommandKind.TakeGuard&&SourceGuardRules.Ready(presentation);
                    button.EnableInClassList("protection-active",protecting||guardReady);
                    bool spent=kind==CommandKind.TakeGuard&&SourceGuardRules.Active(presentation)
                        ||kind==CommandKind.UseVanish&&!SourceThiefRules.VanishAvailable(presentation)||AbilityWasSpent(card)||kind==CommandKind.UseProtectiveStance&&presentation.SourceProtective!=null
                        ||kind==CommandKind.UseRighteousChallenge&&presentation.SourceChallenge!=null
                        ||kind==CommandKind.UseBolsteringPresence&&presentation.SourceBolstering!=null;
                    bool cooling=!card.Available&&(recharge>0||card.NativeReason.EndsWith("Recharging",StringComparison.Ordinal));
                    button.EnableInClassList("ability-spent",spent);button.EnableInClassList("ability-cooling",cooling);
                    button.EnableInClassList("ability-selected",TargetingKind==kind);
                    int nextBadge=2;
                    if(spent||cooling){
                        string badge=guardReady?"READY":protecting?"AC "+SourceProtectiveRules.ArmorClass(presentation)
                            :recharge>0?"WAIT "+recharge:spent?"USED":"WAIT";
                        BadgeAt(button,ref nextBadge,badge,"ability-state").pickingMode=PickingMode.Ignore;
                    }
                    if(kind==CommandKind.UseTraumaResponse){
                        var kit=BadgeAt(button,ref nextBadge,CampfireMedicProfile.Remaining(presentation).ToString(),"ability-ammo");
                        kit.name="kit-charges";kit.pickingMode=PickingMode.Ignore;
                    }
                    if(kind==CommandKind.MaintainSacredChant&&presentation.SourceChant?.Active==true){
                        var pulse=BadgeAt(button,ref nextBadge,presentation.SourceChant.Pulse+"/3","ability-ammo");
                        pulse.name="chant-pulse";pulse.pickingMode=PickingMode.Ignore;
                        pulse.style.top=1;pulse.style.bottom=StyleKeyword.Auto;
                        pulse.style.color=new Color(.65f,1f,.84f);
                    }
                    if(kind==CommandKind.UseVanish&&SourceThiefRules.VanishAvailable(presentation))BadgeAt(button,ref nextBadge,"1","ability-ammo");
                    if(kind==CommandKind.PrepareBackstab&&CampfireCoordination.BackstabPlan(presentation)!=null)
                        BadgeAt(button,ref nextBadge,"SET","ability-ammo").pickingMode=PickingMode.Ignore;
                    if(kind==CommandKind.ApplyPreparedPoison&&CampfireCompletionProfile.IsSelected(presentation)){
                        BadgeAt(button,ref nextBadge,DosesLeft.ToString(),"ability-ammo");
                        button.EnableInClassList("ability-unavailable",!card.Available&&!watchOffered&&DosesLeft==0);
                    }
                    if(kind==CommandKind.PrepareOverwatch&&CampfireCoordination.OverwatchPlan(presentation)!=null){
                        var set=BadgeAt(button,ref nextBadge,"SET","ability-state","overwatch-plan");set.pickingMode=PickingMode.Ignore;
                        set.style.color=new Color(1,.85f,.4f);
                    }
                    if(kind==CommandKind.ReloadRepeatingCrossbow&&SelectedCrossbow()!=null)BadgeAt(button,ref nextBadge,SoldierMagazine(SelectedCrossbow()),"ability-ammo");
                    while(button.childCount>nextBadge)button.RemoveAt(button.childCount-1);
                    button.EnableInClassList("reload-action",kind==CommandKind.ReloadRepeatingCrossbow);
                }
                if(quick&&!reuse)AddButton(row,"More",ToggleActionBar,"tray-toggle").name="expand-actions";
            }
            LayoutActionRows(panel.layout.width,panel.ClassListContains("field-dock"));
        }
        internal bool PreviewChantReach {get;private set;}
        // Describe the underlying turn cost even when an icon has no legal target.
        // The hover never submits, simulates or infers a choice from hidden targets.
        private string AbilityTerms(CommandKind kind)
        {
            switch(kind){
                case CommandKind.AttackMeleeWeapon:return "Action · 5 ft reach";
                case CommandKind.AttackRepeatingCrossbow:return "Action · 1 loaded bolt · 80 / 320 ft";
                case CommandKind.SniperShot:return "Action + Bonus Action · 1 loaded bolt";
                case CommandKind.WarningShot:case CommandKind.CoveringFire:return "Action · 1 loaded bolt · Recharge 2";
                case CommandKind.UseConsecrate:return "Action · 2 RP · 30 ft · Recharge 3";
                case CommandKind.UseDivineInvocation:return "Action · 3 RP · 2 Conviction";
                case CommandKind.UseDivineSmite:return "Action · 1 Conviction · 60 ft";
                case CommandKind.ResolveMercifulSmite:return "After a hit · 1 or 2 RP · Decline for free";
                case CommandKind.SelectMercyBeneficiaries:return "Choose recipients · No Action";
                case CommandKind.CastKnownSpell when presentation.SourceBlessing!=null:
                    var facts=CharacterRuleFacts.ForActor(presentation,selected);
                    var strain=presentation.SourceBlessing.Strain;
                    int modifier=facts.AbilityModifier(CharacterAbility.Charisma);
                    if(strain.RankedBlocked(facts.ProficiencyBonus,modifier))return "Ranked spell blocked · Dissonance "+strain.Dissonance;
                    return "Action · "+(2+strain.RankedSurcharge(facts.ProficiencyBonus,modifier))+" RP";
                case CommandKind.TacticalStep:return "Movement · Cost depends on path";
                case CommandKind.DropProne:return "Free · No movement spent";
                case CommandKind.TakeGuard:return "Action · Self · No Reaction cost";
                case CommandKind.SelectCombatStance:return "Start of turn · No Action spent";
                case CommandKind.Disengage:return "Action";
                case CommandKind.ActivateTacticalReposition:return "Bonus Action · Up to half Speed";
                case CommandKind.TacticalRepositionStep:return "Uses remaining Reposition movement";
                case CommandKind.OfferCommandStep:return "After your Action · Adjacent ally";
                case CommandKind.HandleMeleeWeapon:case CommandKind.HandlePortableEquipment:
                    if(IsPreparing)return "1 second";
                    return presentation.WorldIntervals.Any(x=>x.ActorId==selected&&x.Interactions==1)
                        ?"Interaction + Action":"Interaction";
                case CommandKind.DoffPortableShield:case CommandKind.EquipPortableItem:
                case CommandKind.Hide:case CommandKind.Search:return IsPreparing?"Action · 6 seconds":"Action";
                case CommandKind.CancelPreparedBackstab:return "Free during staging";
                default:return GroundTargeted(kind)?"TARGET  Ground position":IsWorldTargeted(kind)?"TARGET  Choose a visible character":"USE  Choose an available option";
            }
        }
        private void ShowAbilityTooltip(CommandKind kind,int count)
        {
            if(InputBusy||AwaitingInterpose)return;
            var card=session.ActionCards(selected).FirstOrDefault(x=>x.Kind==kind);
            tooltipTitle.text=AbilityTitle(kind);
            string description=card?.Description;
            tooltipBody.text=string.IsNullOrEmpty(description)||description.StartsWith("Choose an available native option.",StringComparison.Ordinal)
                ?AbilityDescription(kind):description;
            switch(kind){
                case CommandKind.SniperShot:tooltipBody.text="Fire a precise bolt. The damage die rises from d10 to d12. Shooting unseen adds damage on a hit.";break;
                case CommandKind.WarningShot:tooltipBody.text="Shoot to put the enemy at Disadvantage on its next attack.";break;
                case CommandKind.CoveringFire:tooltipBody.text="Shoot to hinder the enemy’s attacks against your companions.";break;
                case CommandKind.DesignateOverwatch:tooltipBody.text="Watch a square. If a moving enemy triggers Overwatch, choose whether to fire.";break;
                case CommandKind.DropProne:tooltipBody.text="Lie down in place. Standing up costs half your walking speed.";break;
                case CommandKind.ActivateTacticalReposition:tooltipBody.text="Choose a destination within half your speed.";break;
                case CommandKind.AttackMeleeWeapon:tooltipBody.text=selected==CampfireSourceRosterContent.Thief
                    ?"Strike with your weapon. Sneak Attack applies automatically on an eligible finesse hit."
                    :"Choose an enemy within reach and strike with your weapon.";break;
            }
            tooltipTarget.text=AbilityTerms(kind);
            tooltipChoices.text=card!=null&&!card.Available?UnavailableReason(kind,card)
                +(!NeedsWeaponHelp(kind,card)||string.IsNullOrWhiteSpace(card.EquipmentGuidance)?"":"\n"+card.EquipmentGuidance)
                :IsWorldTargeted(kind)?"Select an ability, aim, then click to confirm.":"Available now";
            abilityTooltip.EnableInClassList("tooltip-blocked",card!=null&&!card.Available);
            if(selected==CampfireSourceRosterContent.Thief&&CampfireScoutedProfile.IsSelected(presentation)){
                if(kind==CommandKind.Hide){
                    tooltipBody.text=IsPreparing?"Hide out of sight, then approach a dwarf to prepare a strike."
                        :"Roll Stealth once against dwarves without clear sight. Other dwarves can still see you.";
                    if(!IsPreparing)tooltipTarget.text="Action · No repeat from unchanged cover";
                    if(OpeningHideWait() is Command wait){
                        abilityTooltip.EnableInClassList("tooltip-blocked",false);
                        tooltipChoices.text=OpeningHideHelp(wait);
                    }
                    if(card?.Available==true&&presentation.SourceApproach.Phase==CampfireApproachPhase.Approach)
                        tooltipChoices.text=CampfireCoordinatedProfile.IsSelected(presentation)?"Move within 5 ft and choose Prepare Backstab."
                            :"Then move within 5 ft and aim your blade at a dwarf to open.";
                }
                if(kind==CommandKind.AttackMeleeWeapon){
                    tooltipBody.text=CampfireScoutedProfile.Staging(presentation)
                        ?BackstabHelp()
                        :"Once on your turn, a finesse hit adds 2d6 with advantage, an ally threatening within 5 ft, or your Bleed, Poisoned or Crippled on the foe. Disadvantage blocks it.";
                    if(card?.Available==true&&CampfireScoutedProfile.Staging(presentation))
                        tooltipChoices.text=options.Any(c=>c.Kind==CommandKind.DeclareCampfireOpening&&c.CampfireOpening.Intent.Kind==kind&&c.Target!="")
                            ?"Click a marked dwarf to declare the party’s one opening."
                            :"For a backstab, get close enough to pick your target first.";
                }
            }
            if(kind==CommandKind.UseVanish){
                tooltipTarget.text="Bonus Action · "+(SourceThiefRules.VanishAvailable(presentation)?"1 use":"Spent")+" · Short rest";
                if(card?.Available==true)tooltipChoices.text="Allies lose sight of you too. Mercy requires sight.";
            }
            if(kind==CommandKind.UseCunningMovement)tooltipTarget.text="Bonus Action · Up to "+SourceThiefRules.CunningBudget(presentation)+" ft · Recharge 2";
            if(kind==CommandKind.PrepareBackstab)tooltipTarget.text="Plan only · Strike costs an Action on your first turn";
            if(kind==CommandKind.TakeGuard&&card?.Available==true)
                tooltipChoices.text="AC "+SourceProtectiveRules.ArmorClass(presentation)+" now · Click to guard yourself.";
            if(kind==CommandKind.UseProtectiveStance){
                tooltipBody.text="+1 AC until your next turn starts or you lose consciousness. Does not stack with Blessing.\n"+InterposeHelp;
                tooltipTarget.text="Bonus Action · Self · Once per short rest";
                if(card?.Available==true)tooltipChoices.text="Choose Enter stance to confirm.";
                else if(SourceProtectiveRules.Available(presentation))tooltipChoices.text="Active · Interpose ready for a qualifying hit.";
            }
            if(kind==CommandKind.StandFromProne){
                tooltipBody.text="Stand up using half your current walking speed.";
                tooltipTarget.text=(TestOnlyClubAttackPolicy.WalkingSpeed(presentation,selected)/2)+" ft movement";
            }
            if(kind==CommandKind.PrepareOverwatch){
                tooltipBody.text="Watch a visible 15 ft square from combat entry until your second turn.";
                tooltipTarget.text="Reserve first Bonus Action · Reaction + 1 bolt to fire";
                if(card?.Available==true)tooltipChoices.text="Click the center to set or move the zone. Moving the Soldier clears it.";
            }
            if(kind==CommandKind.CancelPreparedOverwatch){
                tooltipBody.text="Remove the planned zone and release your first Bonus Action.";
                tooltipTarget.text="Free during staging";
                if(card?.Available==true)tooltipChoices.text="Click to clear the plan.";
            }
            if(kind==CommandKind.DesignateOverwatch){
                tooltipBody.text="Watch a 3 × 3 area. If an enemy triggers Overwatch, choose whether to shoot.";
                tooltipTarget.text="Bonus Action · Reaction and one bolt to fire";
                if(card?.Available==true)tooltipChoices.text="Click the center of the area. Sniper Shot uses the same Bonus Action.";
            }
            if(kind==CommandKind.UseTraumaResponse){
                tooltipTarget.text="Dying ally · 5 ft · Free hand · "+CampfireMedicProfile.Remaining(presentation)+" charges";
                if(card?.Available==true)tooltipChoices.text="Select a dying ally or their portrait. Costs one charge.";
            }
            if(WardTargeted(kind)||kind==CommandKind.CastShield||kind==CommandKind.EndSanctuary)
                ShowWardTooltip(kind,card);
            PreviewChantReach=kind==CommandKind.StartSacredChant||kind==CommandKind.MaintainSacredChant;
            if(kind==CommandKind.EndSacredChant){
                tooltipTarget.text="Free · No Action or RP";
                if(card?.Available==true)tooltipChoices.text="Click to stop chanting.";
            }
            if(PreviewChantReach){
                bool sustain=kind==CommandKind.MaintainSacredChant;
                tooltipTarget.text=(sustain?"Bonus Action · 0 RP":"Action · 1 RP")+" · Concentration";
                if(card?.Available==true)tooltipChoices.text=sustain
                    ?"Sustain before ending this turn or the chant stops."
                    :!string.IsNullOrEmpty(presentation.SourceWard?.SanctuaryTarget)
                        ?"Starting ends Sanctuary. Sustain each turn with a Bonus Action."
                        :"Click to begin. Sustain with a Bonus Action on each of your next two turns.";
                if(card?.Available==true&&presentation.InventoryCombat&&presentation.Encounter!=null
                    &&CampfireChantProfile.Healing(presentation)){
                    string allies=string.Join(", ",CampfireSourceScenario.Party
                        .Where(id=>SourceChantRules.Recipient(presentation,id)).Select(Name));
                    tooltipChoices.text+="\n"+(allies.Length==0?"No one is eligible for healing now.":"Eligible now · "+allies);
                }
            }
            if(kind==CommandKind.UseLayOnHands||kind==CommandKind.UseHealingRite){
                tooltipTarget.text=kind==CommandKind.UseLayOnHands?"Action · Pool points · Self or touch":"Action · 2 RP · 30 ft";
                if(card?.Available==true)tooltipChoices.text="Choose an effect, then click a marked ally or portrait.";
            }
            if(kind==CommandKind.UseRighteousChallenge){
                tooltipTarget.text="Bonus Action · 30 ft · Once per encounter";
                if(card?.Available==true)tooltipChoices.text="Click one visible enemy. A successful save still spends the use.";
            }
            if(kind==CommandKind.UseBolsteringPresence){
                tooltipTarget.text="Bonus Action · 15 ft · Once per short rest";
                if(card?.Available==true)tooltipChoices.text="Pick allies or portraits, including yourself. Confirm with Bolster.";
            }
            if(kind==CommandKind.TacticalAssessment){
                tooltipTarget.text="Bonus Action · 60 ft · Recharge 3";
                if(card?.Available==true)tooltipChoices.text="Choose another ally or portrait, then click a visible foe.";
            }
            if(kind==CommandKind.SuppressionFire){
                tooltipTarget.text="Action · 3 loaded bolts · Recharge 3";
                if(card?.Available==true)tooltipChoices.text="Place the square, adjust the marked enemies, then fire.";
            }
            if(kind==CommandKind.UseFeint){
                tooltipBody.text="Try DEX or CHA against Insight. Success grants advantage on your next weapon attack against that enemy this turn.";
                tooltipTarget.text="Bonus Action · 0 RP · Recharge 2";
                if(card?.Available==true)tooltipChoices.text="Within 10 ft · You must see each other.";
            }
            if(kind==CommandKind.ReloadRepeatingCrossbow&&SelectedCrossbow()!=null){
                tooltipBody.text=SoldierReloadGuidance();tooltipTarget.text="MAGAZINE  "+SoldierMagazine(SelectedCrossbow())+" loaded \u00b7 "+SoldierReserveBolts()+" reserve";tooltipChoices.text=SoldierReloadStatus(SelectedCrossbow(),card);
            }
            if(selected==CampfireSourceRosterContent.Soldier&&CampfireSentinelProfile.IsSelected(presentation))
                ShowSoldierTechnique(kind);
            if(kind==CommandKind.ApplyPreparedPoison&&CampfireCompletionProfile.IsSelected(presentation))PoisonTooltip(card);
            if(IsPreparing&&card?.AvailableCommands.Any(c=>c.Kind==CommandKind.DeclareCampfireOpening)==true)
                tooltipTarget.text="Declare now · Pay on your turn\n"+tooltipTarget.text;
            abilityTooltip.style.display=DisplayStyle.Flex;
            if(abilityButtons.TryGetValue(kind,out var anchor))PositionHudPopover(abilityTooltip,anchor);
        }
        private void HideAbilityTooltip(){PreviewChantReach=false;if(abilityTooltip!=null)abilityTooltip.style.display=DisplayStyle.None;}
        private static string AbilityTitle(CommandKind kind)
        {
            switch(kind){
                case CommandKind.AttackMeleeWeapon:return "Weapon attack";
                case CommandKind.AttackRepeatingCrossbow:return "Crossbow attack";
                case CommandKind.ReloadRepeatingCrossbow:return "Reload";
                case CommandKind.PrepareOverwatch:return "Prepare Overwatch";
                case CommandKind.CancelPreparedOverwatch:return "Cancel Overwatch";
                case CommandKind.CancelCampfireActivity:return "Cancel preparation";
                case CommandKind.BeginCampfireApproach:return "Entering campsite";
                case CommandKind.BeginPoisonPreparation:return "Prepare poisons";
                case CommandKind.InterruptPoisonPreparation:return "Interrupt poison Watch";
                case CommandKind.ApplyPreparedPoison:return "Apply Poison";
                case CommandKind.AdvanceClock:return "Advancing time";
                case CommandKind.SelectCombatStance:return "Combat stance";
                case CommandKind.SelectMercyBeneficiaries:return "Mercy";
                case CommandKind.StartSacredChant:return "Sacred Chant";
                case CommandKind.MaintainSacredChant:return "Maintain Sacred Chant";
                case CommandKind.EndSacredChant:return "End Sacred Chant";
                case CommandKind.CastArcaneWard:return "Arcane Ward";
                case CommandKind.CastSanctuary:return "Sanctuary";
                case CommandKind.EndSanctuary:return "End Sanctuary";
                case CommandKind.UseTraumaResponse:return "Trauma Response";
                case CommandKind.CastSpareTheDying:return "Spare the Dying";
                case CommandKind.CastShield:return "Shield";
                case CommandKind.DeclineShield:return "Decline Cleric’s Shield spell";
                case CommandKind.UseHealingRite:return "Healing Rite";
                case CommandKind.UseLayOnHands:return "Lay on Hands";
                case CommandKind.UseDivineInvocation:return "Divine Invocation";
                case CommandKind.UseDivineSmite:return "Divine Smite";
                case CommandKind.TakeGuard:return "Guard";
                case CommandKind.UseProtectiveStance:return "Protective Stance";
                case CommandKind.RespondInterpose:return "Interpose";
                case CommandKind.UseRighteousChallenge:return "Righteous Challenge";
                case CommandKind.UseBolsteringPresence:return "Bolstering Presence";
                case CommandKind.TacticalAssessment:return "Tactical Assessment";
                case CommandKind.SuppressionFire:return "Suppression Fire";
                case CommandKind.PrepareBackstab:return "Prepare Backstab";
                case CommandKind.CancelPreparedBackstab:return "Clear strike";
                case CommandKind.UseVanish:return "Vanish";
                case CommandKind.UseCunningMovement:return "Cunning Movement";
                case CommandKind.UseFeint:return "Feint";
                case CommandKind.ResolveMercifulSmite:return "Merciful Smite";
                case CommandKind.AllocateMercifulSmiteHealing:return "Smite healing";
                case CommandKind.CastKnownSpell:return "Blessing of the Meek";
                case CommandKind.UseConsecrate:return "Consecrate";
                case CommandKind.HandleMeleeWeapon:return "Weapon handling";
                case CommandKind.HandlePortableEquipment:return "Equipment handling";
                case CommandKind.EquipPortableItem:return "Equip shield";
                case CommandKind.DoffPortableShield:return "Remove shield";
                case CommandKind.TacticalStep:return "Move";
                case CommandKind.StandFromProne:return "Stand Up";
                case CommandKind.TacticalRepositionStep:return "Reposition step";
                case CommandKind.ActivateTacticalReposition:return "Tactical Reposition";
                default:return Readable(kind.ToString());
            }
        }
        private static string ShortAbilityTitle(CommandKind kind)
        {
            switch(kind){
                case CommandKind.PrepareBackstab:return "Backstab";
                case CommandKind.CancelPreparedBackstab:return "Clear";
                case CommandKind.UseCunningMovement:return "Cunning";
                case CommandKind.AttackMeleeWeapon:return "Weapon";
                case CommandKind.AttackRepeatingCrossbow:return "Crossbow";
                case CommandKind.SelectCombatStance:return "Stance";
                case CommandKind.UseProtectiveStance:return "Protect";
                case CommandKind.UseRighteousChallenge:return "Challenge";
                case CommandKind.UseBolsteringPresence:return "Bolster";
                case CommandKind.StartSacredChant:return "Chant";
                case CommandKind.MaintainSacredChant:return "Sustain";
                case CommandKind.EndSacredChant:return "Stop chant";
                case CommandKind.CastArcaneWard:return "Ward";
                case CommandKind.CastSanctuary:return "Sanctuary";
                case CommandKind.EndSanctuary:return "End aura";
                case CommandKind.UseTraumaResponse:return "Aid";
                case CommandKind.CastSpareTheDying:return "Stabilize";
                case CommandKind.CastShield:return "Shield";
                case CommandKind.UseHealingRite:return "Rite";
                case CommandKind.UseLayOnHands:return "Hands";
                case CommandKind.UseDivineInvocation:return "Invoke";
                case CommandKind.UseDivineSmite:return "Smite";
                case CommandKind.ResolveMercifulSmite:return "Smite";
                case CommandKind.AllocateMercifulSmiteHealing:return "Restore";
                case CommandKind.SelectMercyBeneficiaries:return "Mercy";
                case CommandKind.CastKnownSpell:return "Blessing";
                case CommandKind.HandleMeleeWeapon:return "Weaponry";
                case CommandKind.HandlePortableEquipment:return "Gear";
                case CommandKind.EquipPortableItem:case CommandKind.DoffPortableShield:return "Shield";
                case CommandKind.ActivateTacticalReposition:case CommandKind.TacticalRepositionStep:return "Reposition";
                case CommandKind.ReloadRepeatingCrossbow:return "Reload";
                case CommandKind.CancelPreparedOverwatch:return "Clear";
                case CommandKind.PrepareOverwatch:
                case CommandKind.DesignateOverwatch:return "Overwatch";
                case CommandKind.TacticalAssessment:return "Assess";
                case CommandKind.SuppressionFire:return "Suppress";
                case CommandKind.CoveringFire:return "Covering";
                case CommandKind.WarningShot:return "Warning";
                case CommandKind.SniperShot:return "Sniper";
                case CommandKind.ApplyPreparedPoison:return "Poison";
                case CommandKind.ReleaseMeleeGrip:return "Grip";
                default:return AbilityTitle(kind);
            }
        }
        private static string AbilityDescription(CommandKind kind)
        {
            if(kind==CommandKind.AttackMeleeWeapon||kind==CommandKind.RespondOpportunityAttack)return "Choose a target, held weapon, ability, grip, knockout preference and Press instruction from the available options.";
            if(kind==CommandKind.UseHealingRite||kind==CommandKind.UseDivineInvocation)return "Choose the recipients and any available cure. Each option shows its actual recipient choices.";
            if(kind==CommandKind.UseLayOnHands)return "Choose a recipient and healing points, or an available Poisoned cure.";
            if(kind==CommandKind.UseDivineSmite)return "Action · 1 Conviction · 60 ft. Aim at an enemy to make a radiant technique attack.";
            if(kind==CommandKind.ResolveMercifulSmite)return "Choose ordinary damage or an offered radiant Smite. Any subsequent healing is a separate choice.";
            if(kind==CommandKind.SelectMercyBeneficiaries)return "Choose the available companions who will receive Mercy this round. Resolve this response before other actions.";
            if(kind==CommandKind.SelectCombatStance)return "Choose an available combat stance for this turn.";
            if(kind==CommandKind.Hide)return "Attempt Hide behind cover on your next action. Takes 6 seconds. Move while concealed. Crossing into sight can start combat.";
            if(kind==CommandKind.Search)return "Begin an available Search. Results follow the selected command and what the companion can discover.";
            if(kind==CommandKind.TacticalStep)return "Choose a listed destination or click reachable ground. Ground clicks use ordinary movement.";
            if(kind==CommandKind.TacticalRepositionStep)return "Choose an available Reposition destination here. Ground clicks use ordinary movement.";
            if(kind==CommandKind.HandleMeleeWeapon||kind==CommandKind.HandlePortableEquipment||kind==CommandKind.DoffPortableShield||kind==CommandKind.EquipPortableItem)return "Choose an available handling option for the actual carried or nearby item.";
            return "Inspect the currently available options and their requirements.";
        }
        public void SubmitOption(int index)
        {if(index<0||index>=options.Count)throw new ArgumentOutOfRangeException(nameof(index));Execute(options[index]);}
        public void SetPresentationHint(string message){if(feedback!=null)feedback.text=message??"";}
        public void ShowFireWarning(bool visible){if(hazardHint!=null)hazardHint.style.display=visible&&CampfireHazardProfile.IsSelected(presentation)?DisplayStyle.Flex:DisplayStyle.None;}
        public void CancelNavigation(){DismissFirePrompt();CancelAbilityTargeting();NavigationCancelled?.Invoke();}
        // Script callers may read the new preparation state immediately. HUD actions
        // instead wait for Update to publish the worker's result before continuing.
        private enum CommandSource { Direct, Hud, Route, AutoEnd, Party, RememberedStance }
        public void Execute(Command command)=>ExecuteCurrentOption(command,CommandSource.Direct);
        private void ExecuteFromHud(Command command,Action completed=null)
            =>ExecuteCurrentOption(command,CommandSource.Hud,completed);
        public void ExecuteRouteStep(Command command,Action completed=null)
        {
            if(command==null||(command.Kind!=CommandKind.TacticalStep&&command.Kind!=CommandKind.BeginWorldStep&&command.Kind!=CommandKind.AdvanceClock&&command.Kind!=CommandKind.ResumeWorldStep))return;
            ExecuteCurrentOption(command,CommandSource.Route,completed);
        }
        private void ExecuteCurrentOption(Command command,CommandSource source,Action completed=null)
        {
            if(InputBusy||firePrompt!=null||session==null||command==null||BattleFinished||TurnLimitPaused)return;
            CloseCombatLog();
            if(ProtectPoisonChoice(command)){if(source==CommandSource.Route)completed?.Invoke();return;}
            if(ChoosingPartySetup||partyAuto&&source!=CommandSource.Party&&(!IsPreparing||command.Kind==CommandKind.CancelCampfireActivity))
                StopParty();
            if((source==CommandSource.Direct||source==CommandSource.Hud)&&!IsResponse(command))CancelNavigation();
            if(!options.Contains(command)){feedback.text="That choice is no longer available.";Refresh();return;}
            if((source==CommandSource.Direct||source==CommandSource.Hud)&&EntersFire(command)){
                ConfirmFireEntry(command.Actor,AbilityTitle(command.Kind),()=>{
                    if(!options.Contains(command)||command.ExpectedRevision!=Revision||BattleFinished||TurnLimitPaused){
                        SetPresentationHint("Movement changed. Choose again.");return;
                    }
                    RunCommand(command,source,completed);
                });
                return;
            }
            RunCommand(command,source,completed);
        }

        // Exactly one submission may own the session. World and UI input remain gated
        // until we have published its result. No Unity object is touched on the worker.
        private static void WarmChoices(CampfireSourceSession owner,string selection,Snapshot state)
        {
            if(!CampfireCompletionProfile.IsSelected(state)||CampfireSourceSession.IsBattleFinished(state))return;
            if(state.Encounter==null){owner.Options(selection);return;}
            // Prime the same revision-bound, read-only projection Refresh requests. All
            // command decisions, target filtering and submission checks remain unchanged.
            string active=state.Encounter.CurrentActor;
            if(CampfireSourceSession.HasPendingResponse(state)){
                foreach(var ally in CampfireSourceScenario.Party)owner.Options(ally);
                return;
            }
            if(CampfireSourceScenario.Party.Contains(active))owner.Options(active);
            if(selection!=active)owner.Options(selection);
        }

        // Never lead a response, interrupted move, injury or turn change.
        // Only a fully resolved ordinary step on the current actor's turn
        // can use the same visual handoff as a completed staging traversal.
        private static bool CompletedGroundStep(Snapshot before,Snapshot after,Command command)
        {
            if(after.Encounter==null||after.Encounter.CurrentTurnId!=before.Encounter.CurrentTurnId
                ||after.Encounter.CurrentActor!=command.Actor||!after.InventoryCombat
                ||CampfireSourceSession.NeedsOpeningDiscard(after)
                ||CampfireSourceSession.IsBattleFinished(after)
                ||(command.X==CampfireApproachProfile.FireX(after)&&command.Y==CampfireApproachProfile.FireY(after)))return false;
            var move=after.TacticalMoves.LastOrDefault(x=>x.Revision==after.Revision&&x.ActorId==command.Actor);
            if(move==null||move.Status!=TacticalMoveStatus.Completed||move.Kind!=TacticalMoveKind.Ordinary
                ||move.Reactors.Count!=0||move.ResolvedRevision!=after.Revision||move.CostPaid<=0
                ||move.ToX!=command.X||move.ToY!=command.Y)return false;
            var life=before.Lives.Single(x=>x.ActorId==command.Actor);
            return after.Lives.Any(x=>x.ActorId==command.Actor&&x.Hp==life.Hp&&x.TemporaryHp==life.TemporaryHp);
        }

        // One slot per committed step. Publish only the moving
        // companion to the world while the worker prepares the buttons.
        // No input, choice, route submission or HUD state can use this slot.
        private Func<string,Snapshot> pendingStep;
        internal Snapshot TakeCommittedStep(string actor)=>pendingStep?.Invoke(actor);

        private Task<CommandResult> pendingCommand;
        private Action publishCommand;
        public bool InputBusy=>!isActiveAndEnabled||LoadingEncounter||pendingCommand!=null;
        private void RunCommand(Command command,CommandSource source=CommandSource.Direct,Action completed=null)
        {
            bool enemy=command==null,route=source==CommandSource.Route;
            var submittedPanel=panel;
            long submittedIntent=intentGeneration;
            bool ContinueIntent()=>panel==submittedPanel&&submittedIntent==intentGeneration;
            var owner=session;
            double start=Stamp();
            int requestFrame=Time.frameCount;
            var before=owner.Capture();
            double copied=Stamp();
            CampfireAttackPreview forecast=null;
            CommandResult Resolve()
            {
                if(enemy)return owner.StepEnemy();
                if(command.ExpectedRevision==before.Revision&&Forecastable(command,before)){
                    try{forecast=owner.PreviewAttack(command);}
                    catch(InvalidOperationException){forecast=null;}
                }
                return owner.SubmitPlayer(command);
            }
            string selection=selected;
            double commandMs=0,optionsMs=0;
            Exception projectionError=null;
            Snapshot publishedState=null,notificationState=null,paidStep=null;
            bool firstClock=route&&command.Kind==CommandKind.AdvanceClock&&command.Actor==selection
                &&command.ExpectedRevision==before.Revision&&CampfireScoutedProfile.Staging(before)
                &&before.Encounter==null&&!CampfireSourceSession.HasPendingResponse(before)
                &&before.WorldTraversals.Length==1&&before.WorldTraversals[0].ActorId==selection
                &&before.WorldTraversals[0].StartedRevision==before.Revision
                &&before.WorldTraversals[0].Status==WorldTraversalStatus.Moving;
            // Automatic ordinary steps wait for the very same committed
            // receipt as manual steps. Preparing the next ability choices
            // need not keep the mover at the old cell after payment.
            bool automaticStep=source==CommandSource.Party&&partyAuto;
            bool tacticalStep=(route||automaticStep)&&command.Kind==CommandKind.TacticalStep&&command.Actor==selection
                &&command.ExpectedRevision==before.Revision&&CampfireScoutedProfile.IsSelected(before)
                &&before.InventoryCombat&&before.Encounter?.CurrentActor==selection
                &&!CampfireSourceSession.HasPendingResponse(before);
            CommandResult ResolveAndPrepare()
            {
                var watch=measure?System.Diagnostics.Stopwatch.StartNew():null;
                var result=Resolve();
                if(measure){commandMs=watch.Elapsed.TotalMilliseconds;watch.Restart();}
                if(result?.Outcome==Outcome.Committed){
                    // A read failure cannot undo or hide an already committed result.
                    // Publish normally and let Refresh retry the same read on the main thread.
                    try{
                        // One immutable-by-convention copy for choice warming and this
                        // HUD refresh. StateCommitted still receives a separate copy.
                        publishedState=owner.Capture();
                        // The live owner has already committed and verified this
                        // exact receipt. No speculative state crosses the thread.
                        if((firstClock||tacticalStep)&&publishedState.Revision==before.Revision+1
                            &&publishedState.WorldTraversals.Length==0
                            &&!CampfireSourceSession.HasPendingResponse(publishedState)
                            &&command.MatchesReceipt(publishedState.Receipts.LastOrDefault())){
                            bool eligible=firstClock
                                ?publishedState.Encounter==null&&CampfireScoutedProfile.Staging(publishedState)
                                :CompletedGroundStep(before,publishedState,command);
                            int xGoal=firstClock?before.WorldTraversals[0].ToX:command.X;
                            int yGoal=firstClock?before.WorldTraversals[0].ToY:command.Y;
                            if(eligible&&publishedState.Actors.Any(x=>x.Id==selection&&x.X==xGoal&&x.Y==yGoal)
                                &&publishedState.Lives.Any(x=>x.ActorId==selection&&!x.Dead&&x.Hp>0))
                                System.Threading.Volatile.Write(ref paidStep,publishedState.Copy());
                        }
                        WarmChoices(owner,selection,publishedState);
                        notificationState=owner.Capture();
                    }
                    catch(Exception error){projectionError=error;}
                }
                if(measure)optionsMs=watch.Elapsed.TotalMilliseconds;
                return result;
            }
            void Publish(Func<CommandResult> read)
            {
                double resolved=Stamp();
                Command committedForPacing=null;
                try {
                    var result=read();
                    if(requestFrame==Time.frameCount)resolved=Stamp();
                    if(projectionError!=null)Debug.LogWarning(projectionError.ToString());
                    if(result==null){
                        if(enemy)automaticEnemies.value=false;
                        StopParty("Automation paused. No action was available.");
                        return;
                    }
                    if(result.Outcome==Outcome.Committed){
                        var after=notificationState??owner.Capture();
                        logRound=after.Encounter?.Round??0;
                        if(enemy){
                            var receipt=after.Receipts.LastOrDefault(x=>x.Revision>before.Revision);
                            if(receipt!=null)committed=CommandHistory.Read(receipt);
                        }else{
                            // Disabling the HUD drops presentation intent, never a submitted action.
                            if(ContinueIntent()&&(source!=CommandSource.Party||partyAuto))NotifyPreparationCommand(command,before,after);
                            if(panel==submittedPanel&&command.Kind==CommandKind.SelectCombatStance
                                &&(source==CommandSource.Direct||source==CommandSource.Hud)&&CampfireCompletionProfile.IsSelected(before))
                                SetPreferredStance(command.Actor,(CombatStance)command.Combat.Stance);
                            feedback.text=after.SourceApproach?.PendingActivity?.Command.Id==command.Id
                                ?AbilityTitle(command.Kind)+(ContinueIntent()?" in progress. You can pause or cancel."
                                :" committed. Playback paused. Resume or cancel the action.")
                                :command.Kind==CommandKind.DeclareCampfireOpening?"Opening declared. Act in the rolled initiative order."
                                :before.SourceApproach?.Phase==CampfireApproachPhase.Approach&&after.SourceApproach?.Initiative!=null?"Detected! Combat begins in the rolled initiative order."
                                :route||command.Kind==CommandKind.SelectCombatStance||command.Kind==CommandKind.EndRegularTurn?""
                                :CommandLabel(command,before)+" completed.";
                            if(command.Kind==CommandKind.BeginCampfireApproach)Log("The party enters the campsite.");
                            else if(command.Kind!=CommandKind.AdvanceClock&&command.Kind!=CommandKind.BeginWorldStep
                                &&command.Kind!=CommandKind.TacticalStep&&command.Kind!=CommandKind.SelectCombatStance
                                &&command.Kind!=CommandKind.EndRegularTurn&&command.Kind!=CommandKind.ApplyPreparedPoison
                                &&command.Kind!=CommandKind.RespondInterpose&&command.Kind!=CommandKind.UseProtectiveStance
                                &&command.Kind!=CommandKind.UseTraumaResponse&&command.Kind!=CommandKind.TakeGuard
                                &&!CampfireChantCommands.Own(command.Kind)&&!WardTargeted(command.Kind)
                                &&command.Kind!=CommandKind.CastShield&&command.Kind!=CommandKind.DeclineShield&&command.Kind!=CommandKind.EndSanctuary
                                &&!CampfireGuardianProfile.IsCommand(command.Kind)
                                &&!IsShot(command.Kind)&&!(command.Kind==CommandKind.RespondOverwatch&&command.Combat.Choice)
                                &&!CampfireCommanderProfile.IsCommand(command.Kind)&&command.Kind!=CommandKind.UseFeint)
                                Log(Name(command.Actor)+" · "+CommandLabel(command,before));
                            committed=command;
                        }
                        committedForPacing=committed;
                        if(source==CommandSource.AutoEnd){
                            feedback.text=Name(command.Actor)+" is down. Turn ended automatically.";
                            Log(feedback.text);
                        }
                        bool matched=forecast!=null&&owner==session&&after.Revision==before.Revision+1
                            &&command.MatchesReceipt(after.Receipts.LastOrDefault());
                        RecordChanges(before,after,matched?forecast:null,matched?command:null);
                        NotePoisonCommit(before,after,committedForPacing);
                        if(PendingVitals==before)feedback.text="";
                    }else{
                        if(enemy)automaticEnemies.value=false;
                        if(enemy||source==CommandSource.Party)StopParty();
                        feedback.text=(enemy?"Enemy action: ":"Cannot act: ")+Readable(result.Code);
                        Log(feedback.text);
                    }
                    RefreshPublished(true,owner==session?publishedState:null);
                    if(source==CommandSource.Hud&&ContinueIntent()&&result.Outcome==Outcome.Committed)
                        completed?.Invoke();
                    if(measure&&result.Outcome==Outcome.Committed){
                        double end=Stamp();
                        Debug.Log($"CampfireCommit side={(enemy?"enemy":"player")} frame={Time.frameCount} from={before.Revision} to={presentation.Revision} workerFrames={Time.frameCount-requestFrame} captureMs={copied-start:F1} commandMs={commandMs:F1} optionsMs={optionsMs:F1} hostWaitMs={resolved-copied:F1} uiMs={end-resolved:F1} totalMs={end-start:F1}");
                    }
                }catch(Exception error){
                    if(enemy)automaticEnemies.value=false;
                    StopParty();feedback.text=error.Message;Log(error.Message);Debug.LogException(error);
                    if(source==CommandSource.RememberedStance&&panel!=null)Refresh();
                }finally{
                    // A settled action needs time to read. Empty initiative slots do not.
                    nextEnemy=Time.realtimeSinceStartup+DelayForNextActor(committedForPacing);
                    // Route bookkeeping acknowledges the submitted step even on
                    // cancellation. StopAfterCurrentStep suppresses its continuation.
                    if(route)completed?.Invoke();
                }
            }
            bool deferredPreparation=source==CommandSource.Hud||source==CommandSource.Party||(route&&completed!=null);
            if(!CampfireCompletionProfile.IsSelected(before)||(before.Encounter==null&&!deferredPreparation)){
                Publish(Resolve);return;
            }
            HideAbilityTooltip();
            if(!enemy)feedback.text=route?"":AbilityTitle(command.Kind)+"…";
            LockCommandControls();
            var job=Task.Run(ResolveAndPrepare);
            pendingCommand=job;
            if(firstClock||tacticalStep)pendingStep=actor=>{
                if(pendingStep==null||pendingCommand!=job||session!=owner||!ContinueIntent()||!isActiveAndEnabled
                    ||panel==null||presentation?.Revision!=before.Revision||partyStartQueued
                    ||partyAuto!=automaticStep||actor!=selection||selected!=actor)return null;
                var committed=System.Threading.Interlocked.Exchange(ref paidStep,null);
                if(committed==null)return null;
                pendingStep=null;
                return committed;
            };
            publishCommand=()=>Publish(()=>job.GetAwaiter().GetResult());
            if(measure){
                Debug.Log($"CampfireDispatch frame={requestFrame} revision={before.Revision} ackQueuedMs={Stamp()-start:F1}");
                StartCoroutine(MeasureRenderedFrame(requestFrame,start));
            }
        }
        private System.Collections.IEnumerator MeasureRenderedFrame(int frame,double start)
        {
            yield return new WaitForEndOfFrame();
            Debug.Log($"CampfireRendered request={frame} frame={Time.frameCount} ms={Stamp()-start:F1}");
        }
        private static double Stamp()=>measure?Time.realtimeSinceStartupAsDouble*1000:0;
        private static void ObserveDetached(Task task)
        {
            task?.ContinueWith(t=>{_ = t.Exception;},TaskContinuationOptions.OnlyOnFaulted);
        }
        private void Attempt(Action action,string success,Action afterRefresh=null)
        {
            if(InputBusy)return;
            try {action();if(success!=null){feedback.text=success;Log(success);}Refresh();afterRefresh?.Invoke();}
            catch(Exception error){
                feedback.text=error.Message;Log(error.Message);
                if((BattleFinished||TurnLimitPaused)&&resultMessage!=null)resultMessage.text=error.Message;
                Debug.LogWarning(error.ToString());
            }
        }
        private void Update()
        {
            if(measure){
                double now=Time.realtimeSinceStartupAsDouble;
                if(frameStart>0&&(now-frameStart)>.1)Debug.Log($"CampfireFrame frame={Time.frameCount} gapMs={(now-frameStart)*1000:F1}");
                frameStart=now;
            }
            bool press=UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame==true;
            if(inputNotice!=null&&inputNotice.style.display!=DisplayStyle.None
                &&(Time.unscaledTime>=inputNoticeUntil||press&&noticeFrame!=Time.frameCount))
                inputNotice.style.display=DisplayStyle.None;
            bool cancelled=ConsumeCancelInput();
            if(pendingCommand!=null){
                if(!pendingCommand.IsCompleted)return;
                if(press&&!cancelled)ConsumeBusyPress();
                if(panel==null)Initialize();
                var publish=publishCommand;publishCommand=null;pendingCommand=null;pendingStep=null;
                UnlockCommandControls();
                publish();
                if(partyStartQueued&&!InputBusy){
                    QueuePartyStart(false);
                    ToggleParty();
                }
                return;
            }
            if(LoadingEncounter){PollLoad();return;}
            if(cancelled)return;
            if(runtimePanelSettings!=null)runtimePanelSettings.scale=Mathf.Max(1f,Screen.height/900f);
            if(BattleFinished||TurnLimitPaused||CombatLogOwnsInput||FireOwnsInput)return;
            TickPreparationPlayback();PositionPreparationBelowHeader();
            if(InputBusy)return;
            if(partyAuto){
                try {TickParty();}
                catch(Exception error){StopParty("Auto Party paused. Choose your next action.");Debug.LogException(error);}
                if(InputBusy)return;
            }
            if(TickRememberedStance())return;
            if(session==null||panel==null||!automaticEnemies.value||Time.realtimeSinceStartup<nextEnemy)return;
            if(CampfireSourceSession.HasAutomaticDecision(presentation)){RunCommand(null);return;}
            if(!partyAuto&&SoleIncapacitatedEnd(out var end)){
                failedAutoEnd=Revision;
                CancelNavigation();
                ExecuteCurrentOption(end,CommandSource.AutoEnd);
            }
        }
        private static bool FallenTurn(Snapshot state,string actor)=>actor!=null
            &&(CampfireSourceScenario.Party.Contains(actor)||CampfireTacticalWorld.CanDisplayActor(state,actor))
            &&state.Lives.Any(l=>l.ActorId==actor&&l.Dead);

        private static string DisplayTurnActor(Snapshot snapshot,string actor)
        {
            // Turn order is not permission to disclose a concealed creature's identity.
            // Journal entries use the event's after-state, not a stale presentation view.
            return CampfireSourceScenario.Enemies.Contains(actor)&&!CampfireTacticalWorld.CanDisplayActor(snapshot,actor)
                ?"Unseen enemy":Name(actor);
        }
        private sealed class PartyTile
        {
            internal Button Card;
            internal Image Portrait;
            internal Label Health,State,Temporary;
            internal ProgressBar Bar;
        }
        private readonly PartyTile[] tiles=new PartyTile[CampfireSourceScenario.Party.Count];

        private PartyTile BuildPartyTile(int index,string id)
        {
            var card=new Button(()=>ClickPartyPortrait(id)){userData=id};
            card.AddToClassList("party-card");
            var portrait=Portrait(card,id,"party-portrait-"+index,"party-portrait");
            Text(card,(index+1).ToString(),"party-key").pickingMode=PickingMode.Ignore;
            Text(card,"Target","aim-offer").pickingMode=PickingMode.Ignore;
            Text(card,"Chosen","aim-picked").pickingMode=PickingMode.Ignore;
            var crestKind=id==CampfireSourceRosterContent.Paladin?CommandKind.CastKnownSpell:id==CampfireSourceRosterContent.Cleric?CommandKind.UseDivineInvocation:id==CampfireSourceRosterContent.Soldier?CommandKind.AttackRepeatingCrossbow:CommandKind.AttackMeleeWeapon;
            var crest=new CampfireAbilityIcon(crestKind,id);crest.AddToClassList("party-crest");card.Add(crest);
            Text(card,Name(id),"party-name");
            var hp=Text(card,"","party-hp");
            var health=new ProgressBar {lowValue=0,highValue=100,title=""};
            health.AddToClassList("health");card.Add(health);
            var label=Text(card,"","party-state");
            party.Add(card);
            return new PartyTile{Card=card,Portrait=portrait,Health=hp,Bar=health,State=label};
        }

        private void Refresh(bool autoSelect=true)=>RefreshPublished(autoSelect,null);
        private void RefreshPublished(bool autoSelect,Snapshot publishedState)
        {
            if(panel==null||session==null)return;
            editingStance=false;
            if(firePrompt!=null)CancelNavigation();
            var s=publishedState??session.Capture();presentation=s;logRound=s.Encounter?.Round??0;string active=s.Encounter?.CurrentActor;
            RefreshPoisonState();
            worldIntentEnabled=false;ClearWorldPointerHint();
            TurnLimitPaused=CampfireSourceSession.RequiresHistoryLimitCheck(s)&&session.HistoryLimitReached;
            if(BattleFinished||TurnLimitPaused){
                if(TurnLimitPaused)automaticEnemies.SetValueWithoutNotify(false);
                OpeningHandoff=false;StopParty();ShowBattleResult(s);
                NotifyViewChanged();
                return;
            }
            if(resultPanel!=null){resultPanel.RemoveFromHierarchy();resultPanel=null;resultMessage=null;}
            panel.style.display=DisplayStyle.Flex;
            panel.EnableInClassList("is-preparing",s.Encounter==null);
            panel.EnableInClassList("enemy-turn",CampfireSourceScenario.Enemies.Contains(active));
            bool pending=CampfireSourceSession.HasPendingResponse(s);
            bool returningFromResponse=responseActor!=null&&!pending;
            if(active!=previousTurn&&CampfireSourceScenario.Party.Contains(hoveredTarget))HoverTarget(null);
            if(autoSelect&&(active!=previousTurn||returningFromResponse)&&CampfireSourceScenario.Party.Contains(active)){CancelAbilityTargeting();selected=active;}
            previousTurn=active;
            bool discard=CampfireSourceSession.NeedsOpeningDiscard(s);
            if(discard)selected=s.SourceApproach.Opening.Intent.Actor;
            else if(autoSelect&&CampfireSourceScenario.Party.Contains(active)&&selected!=active
                &&session.Options(active).Any(c=>c.Kind==CommandKind.EndFixedEncounter))selected=active;
            if(AwaitingInterpose)selected=CampfireSourceRosterContent.Paladin;
            if(s.SourceWard?.ShieldPending==true)selected=CampfireSourceRosterContent.Cleric;
            interposeVitalsHeld=PendingVitals!=null&&FrontlineImpactTarget!=null&&SettledInterpose(s)!=null;
            options=session.Options(selected);responseActor=options.Any(IsResponse)?selected:null;
            if(pending&&responseActor==null)foreach(var id in CampfireSourceScenario.Party){if(session.Options(id).Any(IsResponse)){responseActor=id;break;}}
            if(autoSelect&&responseActor!=null&&selected!=responseActor&&(options.Count==0||TurnControlsPinned)){selected=responseActor;options=session.Options(selected);}
            panel.EnableInClassList("response-pending",responseActor!=null);
            responseBanner.Clear();responseBanner.style.display=responseActor==null?DisplayStyle.None:DisplayStyle.Flex;
            if(responseActor!=null){
                CloseCombatLog();
                Text(responseBanner,"Response required · "+Name(responseActor),"response-title");
                if(responseActor!=selected){string responder=responseActor;AddButton(responseBanner,"Show "+Name(responder)+" response",()=>SelectActor(responder),"response-action");}
            }
            turn.text="ROUND "+(s.Encounter?.Round??0)+(FallenTurn(s,active)?"  /  Resolving turns":"  /  "+DisplayTurnActor(s,active)+"'s turn");
            var result=CampfireSourceSession.OutcomeFor(s);
            outcome.text=result=="In progress"?"":"Encounter: "+result;
            selectedTitle.text=Name(selected)+" \u00b7 Lv4";
            var life=VitalsFor(s,selected).Lives.Single(x=>x.ActorId==selected);
            // Selecting a portrait for inspection never transfers the turn. Mandatory choices
            // remain available in their own controls, including responses by other companions.
            worldIntentEnabled=!pending&&responseActor==null&&!discard&&!life.Dead&&life.Hp>0
                &&(IsPreparing?s.SourceApproach.Phase!=CampfireApproachPhase.InitiativeChoice&&s.SourceApproach.PendingActivity==null
                    :s.InventoryCombat&&active==selected)
                &&!options.Any(c=>c.Kind==CommandKind.SelectCombatStance||c.Kind==CommandKind.EndFixedEncounter);
            if(!worldIntentEnabled&&!approaching)CancelAbilityTargeting();
            selectedPortrait.image=CampfireHudArt.Portrait(selected);selectedPortrait.userData=selected;
            selectedPortrait.tintColor=life.Dead?new Color(.45f,.45f,.45f,1):Color.white;
            selectedPortraitName.text=Name(selected);selectedPortraitHp.text=life.Hp+" / "+life.MaximumHp+" HP";
            RefreshPortraitFocus(active,life.Hp,life.MaximumHp,life.Dead);
            selectedHealth.value=(float)life.Hp/life.MaximumHp*100;selectedHealth.title=life.Hp+" / "+life.MaximumHp+" HP";HoverTarget(hoveredTarget);
            var interval=s.WorldIntervals.SingleOrDefault(x=>x.ActorId==selected);
            var bonus=s.BonusActions.SingleOrDefault(x=>x.ActorId==selected);
            bool reserved=selected==CampfireOverwatchProfile.OwnerId&&s.Encounter==null&&CampfireCoordination.OverwatchPlan(s)!=null;
            if(resourceRow.childCount!=3||reserved!=(resourceRow[1].name=="watch-reserved"))resourceRow.Clear();
            Badge(0,"Action",interval!=null&&!interval.ActionSpent);
            if(reserved){
                var mark=resourceRow.childCount>1?(Label)resourceRow[1]:Text(resourceRow,"◆ Held","resource");
                mark.name="watch-reserved";mark.style.color=new Color(1,.82f,.4f);
                mark.tooltip="First Bonus Action reserved for Overwatch.";
            }else Badge(1,"Bonus",bonus!=null&&bonus.Available);
            Badge(2,"Reaction",interval!=null&&interval.ReactionAvailable);
            var resonance=s.ResonancePools.SingleOrDefault(x=>x.ActorId==selected);resourceDetails.text=resonance==null?"":resonance.Current+" RP";
            resourceDetails.tooltip="Resonance points";
            var conviction=s.CampfireResources.SingleOrDefault(x=>x.ActorId==selected&&x.ResourceId=="cleric.conviction");
            if(conviction!=null)resourceDetails.text+=(resourceDetails.text.Length==0?"":"   ·   ")+"Conviction "+conviction.Current+"/"+conviction.Maximum;
            if(selected==CampfireSourceRosterContent.Cleric&&s.SourceWard?.Strain!=null){
                resourceDetails.text+="  ·  D "+s.SourceWard.Strain.Dissonance+"  R "+s.SourceWard.Strain.Refrain;
                resourceDetails.tooltip=StrainText(s.SourceWard.Strain);
            }
            var hands=s.CampfireResources.SingleOrDefault(x=>x.ActorId==selected&&x.ResourceId==CampfireLayOnHandsProfile.PoolId);
            if(hands!=null){
                resourceDetails.text+=(resourceDetails.text.Length==0?"":"   ·   ")+"Hands "+hands.Current+"/"+hands.Maximum;
                resourceDetails.tooltip="Lay on Hands has its own healing pool, separate from RP.";
            }
            selectionHint.text=life.Dead?"Fallen":life.Hp==0?(life.Stable?"Unconscious · stable":"Unconscious · dying"):
                pending?"Response required":CanIssueWorldIntent?"Click to move or target":
                active==selected?"Choose an action":"Inspecting · not their turn";
            RefreshMovementReadout();
            RefreshPaladinDefense(s);
            RefreshSoldierDefense(s);
            RefreshThiefPlan(s);
            for(int i=0;i<CampfireSourceScenario.Party.Count;i++){
                string id=CampfireSourceScenario.Party[i];var member=VitalsFor(s,id).Lives.Single(x=>x.ActorId==id);
                var tile=tiles[i];
                if(tile==null||tile.Card.parent!=party)tiles[i]=tile=BuildPartyTile(i,id);
                var card=tile.Card;
                card.EnableInClassList("selected",id==selected);card.EnableInClassList("active-turn",id==active);
                card.EnableInClassList("required-responder",id==responseActor);
                card.EnableInClassList("party-wounded",member.Hp>0&&member.Hp*4<=member.MaximumHp);
                card.EnableInClassList("party-down",member.Hp==0);
                tile.Portrait.tintColor=member.Dead?new Color(.45f,.45f,.45f,1):Color.white;
                if(CampfireGuardianProfile.IsSelected(s)&&member.TemporaryHp>0){
                    if(tile.Temporary==null){
                        tile.Temporary=Text(card,"","party-temp");
                        tile.Temporary.pickingMode=PickingMode.Ignore;
                    }
                    tile.Temporary.text="+"+member.TemporaryHp;
                }else if(tile.Temporary!=null){
                    tile.Temporary.RemoveFromHierarchy();
                    tile.Temporary=null;
                }
                tile.Health.text=member.Hp+"/"+member.MaximumHp;
                tile.Bar.value=(float)member.Hp/member.MaximumHp*100;
                string condition=member.Dead?"Fallen":member.Hp==0?(member.Stable?"Stable":"Dying"):member.Prone?"Prone":id==active?"Turn":"Ready";
                var build=CampfireGenesisProfile.Character(s,id);
                var culture=System.Globalization.CultureInfo.InvariantCulture.TextInfo;
                string identity=build==null?"":" · Level "+build.Levels.Count+"\n"
                    +culture.ToTitleCase(build.AncestryId.Replace('-',' '))+" · "+culture.ToTitleCase(build.SubclassId.Replace('-',' '))+"\n";
                card.tooltip=portraitInfo[id]=Name(id)+(identity.Length==0?" · ":identity)+member.Hp+"/"+member.MaximumHp+" HP · "+condition+(member.LinkedInjuries.Count>0?" · "+member.LinkedInjuries.Count+" wound"+(member.LinkedInjuries.Count==1?"":"s"):"")+"\nClick to select · double-click to focus";
                if(id==CampfireSourceRosterContent.Paladin&&paladinDefense.style.display==DisplayStyle.Flex)
                    card.tooltip=portraitInfo[id]+="\n"+paladinDefense.text;
                if(id==CampfireSourceRosterContent.Soldier&&soldierDefense.style.display==DisplayStyle.Flex)
                    card.tooltip=portraitInfo[id]+="\n"+soldierDefense.text;
                MarkWardPortrait(card,s,id);
                if(TurnControlsPinned)card.tooltip=portraitInfo[id]=card.tooltip.Replace("Click to select","Click to inspect");
                string role=id==responseActor?"RESPOND":id==active?"ACTING":id==selected?"SELECTED":condition;
                var stateLabel=tile.State;
                stateLabel.text=member.Dead||member.Hp==0||member.Prone?condition:role;
                stateLabel.EnableInClassList("inspection",role=="SELECTED"&&!member.Dead&&member.Hp>0&&!member.Prone);
                stateLabel.EnableInClassList("condition-visible",member.Dead||member.Hp==0||member.Prone||id==active||id==selected||id==responseActor);
            }
            if(thiefPlan.style.display==DisplayStyle.Flex||soldierDefense.style.display==DisplayStyle.Flex)paladinDefense.style.display=DisplayStyle.None;
            var scroll=actions.scrollOffset;actions.Clear();
            var shown=AwaitingInterpose?Enumerable.Empty<Command>():responseActor!=null?(responseActor==selected?options.Where(IsResponse):Enumerable.Empty<Command>()):options.Where(c=>c.Kind!=CommandKind.EndRegularTurn&&c.Kind!=CommandKind.EndFixedEncounter);
            if(responseActor==null&&options.Any(c=>c.Kind==CommandKind.SelectCombatStance))shown=options.Where(c=>c.Kind==CommandKind.SelectCombatStance);
            // All actions explicitly rebuilds its list from current options. Avoid
            // constructing hidden command buttons and attack previews on each
            // step. Required responses and the dedicated Mercy picker stay eager.
            if(responseActor==null&&!requestingActionMenu&&CampfireCompletionProfile.IsSelected(s)
                &&!options.Any(c=>c.Kind==CommandKind.SelectMercyBeneficiaries))
                shown=Enumerable.Empty<Command>();
            bool shieldChoice=s.SourceWard?.ShieldPending==true&&responseActor==CampfireSourceRosterContent.Cleric&&selected==responseActor;
            panel.EnableInClassList("shield-choice",shieldChoice);
            if(shieldChoice){
                responseBanner.style.display=DisplayStyle.None;
                scroll=Vector2.zero;
                ShieldChoices(s);
                shown=Enumerable.Empty<Command>();
            }
            bool overwatchChoice=responseActor==CampfireSourceRosterContent.Soldier&&responseActor==selected
                &&shown.Any(c=>c.Kind==CommandKind.RespondOverwatch)&&shown.All(c=>c.Kind==CommandKind.RespondOverwatch);
            bool riderChoice=responseActor==CampfireSourceRosterContent.Soldier&&responseActor==selected
                &&CampfireOverwatchProfile.IsSelected(s)&&shown.Any()
                &&shown.All(c=>c.Kind==CommandKind.ResolveOverwatchRider&&c.OverwatchRider!=OverwatchRider.None);
            panel.EnableInClassList("overwatch-choice",overwatchChoice);
            panel.EnableInClassList("overwatch-effects",riderChoice);
            if(riderChoice){
                // Current native options own the contents and order. Push resolves
                // direction and the save on execution. X/Y are not a destination.
                responseBanner.style.display=DisplayStyle.None;
                scroll=Vector2.zero;
                var row=Box(actions,"overwatch-effects-row","effect-row");
                foreach(var command in shown){
                    var captured=command;
                    var choice=AddButton(row,ShotChoiceLabel(command),()=>ExecuteFromHud(captured),"response-action");
                    choice.name="rider-"+captured.OverwatchRider;
                }
                shown=Enumerable.Empty<Command>();
            }
            if(overwatchChoice){
                // Both decisions and the pre-shot forecast must fit without scrolling.
                responseBanner.style.display=DisplayStyle.None;
                scroll=Vector2.zero;
                foreach(var command in shown.OrderByDescending(c=>c.Combat.Choice)){
                    var captured=command;
                    var choice=AddButton(actions,ShotChoiceLabel(command),()=>ExecuteFromHud(captured),"response-action");
                    choice.name=command.Combat.Choice?"overwatch-fire":"overwatch-hold";
                }
                shown=Enumerable.Empty<Command>();
            }
            bool allocating=shown.Any(c=>c.Kind==CommandKind.AllocateMercifulSmiteHealing);
            if(allocating){
                scroll=Vector2.zero;
                BuildSmitePicker(actions,shown.Where(c=>c.Kind==CommandKind.AllocateMercifulSmiteHealing).ToArray());
                shown=shown.Where(c=>c.Kind!=CommandKind.AllocateMercifulSmiteHealing);
            }
            bool mercyPicker=shown.Any(c=>c.Kind==CommandKind.SelectMercyBeneficiaries)&&shown.All(c=>c.Kind==CommandKind.SelectMercyBeneficiaries);
            panel.EnableInClassList("mercy-choice",mercyPicker);
            if(mercyPicker){
                scroll=Vector2.zero;
                BuildMercyPicker(shown.ToArray());
            }
            // Open the targeting flow once per technique rather than constructing a button
            // for each combination of square and enemies in an offscreen action list.
            if(selected==CampfireSourceRosterContent.Soldier&&CampfireCommanderProfile.IsSelected(s)){
                foreach(var technique in shown.Where(c=>CampfireCommanderProfile.IsCommand(c.Kind)).Select(c=>c.Kind).Distinct())
                    AddButton(actions,AbilityTitle(technique),()=>OpenAbilityActions(technique,CommandSource.Hud),"command-action");
                shown=shown.Where(c=>!CampfireCommanderProfile.IsCommand(c.Kind));
            }
            foreach(var group in (mercyPicker?Enumerable.Empty<Command>():shown).GroupBy(Group).OrderBy(g=>GroupOrder(g.Key))){
                var fold=new Foldout {text=group.Key+"  "+group.Count(),value=group.Key!="Movement"&&group.Key!="Equipment"};
                fold.AddToClassList("action-group");actions.Add(fold);
                bool invocationAdded=false;
                foreach(var command in group){
                    if(command.Kind==CommandKind.UseDivineInvocation){
                        if(!invocationAdded)AddButton(fold,"Divine Invocation  ›",()=>OpenAbilityActions(CommandKind.UseDivineInvocation,CommandSource.Hud),"command-action");
                        invocationAdded=true;
                    }else AddButton(fold,ShotChoiceLabel(command),()=>ExecuteFromHud(command),IsResponse(command)?"response-action":"command-action");
                }
            }
            if(options.Count==0&&responseActor==null)Text(actions,life.Hp==0?"This companion cannot act right now.":"No available actions. Select another companion or wait for the enemy turn.","empty-state");
            var ending=options.FirstOrDefault(c=>c.Kind==CommandKind.EndRegularTurn);
            var finish=options.FirstOrDefault(c=>c.Kind==CommandKind.EndFixedEncounter);
            // Only the passive status label can survive a publication. A button
            // always captures the exact option for this revision.
            var waiting=endTurn.childCount==1?endTurn[0] as Label:null;
            if(finish!=null||ending!=null||waiting==null)endTurn.Clear();
            if(finish!=null)AddButton(endTurn,"Finish fight",()=>Execute(finish),"primary-action").name="finish-fight";
            else if(ending!=null){
                var end=AddButton(endTurn,"End turn\nSPACE",()=>Execute(ending),"primary-action");
                if(ending.Actor==CampfireSourceRosterContent.Cleric&&s.SourceChant?.Active==true&&SourceChantRules.ReadyToMaintain(s))
                    end.tooltip="Ending the turn without sustaining will stop Sacred Chant.";
            }
            else{
                var caption=responseActor!=null?"RESPONSE\nREQUIRED":CampfireSourceScenario.Enemies.Contains(active)?"ENEMY\nTURN"
                    :options.Any(c=>c.Kind==CommandKind.SelectCombatStance)?(!partyAuto&&RememberedOption()!=null?"READYING":"CHOOSE\nSTANCE"):"WAITING";
                if(waiting==null)Text(endTurn,caption,"turn-waiting");
                else waiting.text=caption;
            }
            if(AwaitingInterpose)contextPanel.style.display=DisplayStyle.None;
            else if(shieldChoice)ShowContext("Cleric’s Shield   /   "+Name(s.SourceWard.PendingTarget));
            else if(riderChoice)ShowContext("Overwatch   /   Choose an effect");
            else if(allocating)ShowContext("Merciful Smite   /   Healing");
            else if(mercyPicker)ShowContext("Mercy   /   "+Name(responseActor));
            else if(responseActor!=null)ShowContext(overwatchChoice?WatchPrompt(s):"Response · "+Name(responseActor));
            else if(!CampfireCompletionProfile.IsSelected(s)&&options.Any(c=>c.Kind==CommandKind.SelectCombatStance)){RememberAbilityAnchor(CommandKind.SelectCombatStance);ShowContext("Choose a stance");}
            else contextPanel.style.display=DisplayStyle.None;
            actions.scrollOffset=scroll;
            RebuildAbilityBar();
            RefreshSoldierReadiness();
            RefreshApproachControls();
            RefreshOpeningHandoff();
            RefreshPreparationWindow();
            RefreshTargeting();
            UpdateTurnControls(s);
            RefreshCampfireTrim();
            RefreshPoisonTray();
            RefreshFieldJournal();
            RefreshInterpose();
            NotifyViewChanged();
        }
        private void NotifyViewChanged()
        {
            Changed?.Invoke();
            var notification=committed;committed=null;if(notification!=null)CommandCommitted?.Invoke(notification);
        }
        // A history pause preserves the active encounter. Only a settled exit has an outcome.
        private void ShowBattleResult(Snapshot s)
        {
            CloseCombatLog();
            options=Array.Empty<Command>();responseActor=null;
            ClearPreparationPlayback();CancelNavigation();HoverTarget(null);HideAbilityTooltip();
            SetMenuVisible(false);contextPanel.style.display=DisplayStyle.None;
            panel.style.display=DisplayStyle.None;
            resultPanel?.RemoveFromHierarchy();
            resultPanel=Box(panel.parent,"campfire-result","battle-result");
            if(style!=null)resultPanel.styleSheets.Add(style);
            if(font!=null)resultPanel.style.unityFont=font;
            var card=Box(resultPanel,"result-card","result-card");
            card.Add(new CampfireHudArt.Engraving(CampfireHudArt.Finish.Verdict));
            bool canRepeat=CampfireWardProfile.IsSelected(s);
            Text(card,"CAMPFIRE AMBUSH    /    ROUND "+s.Encounter.Round+(canRepeat?"    /    SEED "+EncounterSeed:""),"result-kicker");
            var heading=Text(card,TurnLimitPaused?"Turn limit reached — Encounter unresolved.":session.BattleOutcome,"result-title");
            if(TurnLimitPaused){heading.style.fontSize=20;heading.style.whiteSpace=WhiteSpace.Normal;}
            var roster=Box(card,"result-roster","result-roster");
            foreach(var id in CampfireSourceScenario.Party){
                var life=s.Lives.Single(x=>x.ActorId==id);
                var member=Box(roster,"result-"+id,"result-member");
                var portrait=Portrait(member,id,"result-portrait-"+id,"result-portrait");
                if(life.Dead)portrait.tintColor=new Color(.45f,.45f,.45f,1);
                Text(member,Name(id),"result-name");
                Text(member,life.Dead?"Fallen":life.Hp>0?life.Hp+" / "+life.MaximumHp+" HP":
                    life.Stable?"Stable":"Dying",life.Hp>0?"result-health":"result-fallen");
            }
            resultMessage=Text(card,"Starting a new ambush leaves your last save intact.","result-note");
            if(combatEntries.Count>0){
                var review=AddButton(card,"Review combat log    [L]",ToggleCombatLog,"review-result");
                review.name="review-combat-log";
            }
            var buttons=Box(card,"result-buttons","result-buttons");
            if(TurnLimitPaused&&CanContinue){
                resultMessage.text="Continue from this turn in a new save slot. Your previous save stays intact.";
                AddButton(buttons,"Continue fight",ContinueEncounter).name="continue-fight";
            }else if(TurnLimitPaused){
                resultMessage.text="Combat history is full. Saving replaces your last save. A new ambush leaves it intact.";
                AddButton(buttons,"Save encounter",()=>{
                    SaveEncounter();
                    if(resultMessage!=null&&feedback.text=="Encounter saved.")resultMessage.text="Saved. Restoring this encounter will return to this limit.";
                }).name="limit-save";
            }else{
                var load=AddButton(buttons,"Load save",BeginLoadEncounter);
                load.name="result-load";load.SetEnabled(File.Exists(LoadPath));
            }
            if(canRepeat)AddButton(buttons,"Repeat seed",RepeatEncounter).name="result-repeat";
            AddButton(buttons,"New ambush",RestartEncounter,"result-restart").name="result-restart";
        }
        private void Badge(int index,string text,bool available)
        {
            string caption=(available?"◆ ":"◇ ")+text;
            var badge=index<resourceRow.childCount?(Label)resourceRow[index]:Text(resourceRow,caption,"resource");
            badge.text=caption;
            badge.EnableInClassList("spent",!available);
            badge.tooltip=text+(available?" available":" spent or unavailable");
        }
        private static string ChantSaveRoll(SourceChantState chant)
            =>"d20 "+chant.SaveRoll+" "+SignedRoll(chant.SaveModifier)+" vs DC "+chant.SaveDc;
        private static string ChantInterruption(SourceChantState chant)
            =>"Sacred Chant interrupted\n"+ChantSaveRoll(chant);

        private void RecordChantChanges(Snapshot before,Snapshot after,CommandKind kind)
        {
            var chant=after.SourceChant;
            if(kind==CommandKind.EndSacredChant){
                feedback.text="Sacred Chant ended · Concentration released.";
                Log(feedback.text);
                return;
            }
            if(CampfireChantCommands.Own(kind)){
                int pulse=kind==CommandKind.StartSacredChant?1:before.SourceChant.Pulse+1;
                string caption="Sacred Chant · "+pulse+"/3";
                string cost=pulse==1?"Action · 1 RP":"Bonus Action · 0 RP";
                string result=pulse==1?"Sustain next turn for Sermon of Purpose.":"Chant complete.";
                if(pulse==2){
                    int Conviction(Snapshot s)=>s.CampfireResources.Single(x=>x.ActorId==CampfireSourceRosterContent.Cleric
                        &&x.ResourceId=="cleric.conviction").Current;
                    int gain=Conviction(after)-Conviction(before);
                    result="Sermon of Purpose · "+(gain>0?"+"+gain+" Conviction":"Conviction full");
                }
                if(CampfireChantProfile.Healing(after)){
                    long restored=0;
                    foreach(var life in after.Lives.Where(l=>CampfireSourceScenario.Party.Contains(l.ActorId)))
                        restored+=Math.Max(0,life.Hp-before.Lives.Single(x=>x.ActorId==life.ActorId).Hp);
                    caption+=restored>0?" · +"+restored+" HP total":" · No HP restored";
                }
                feedback.text=caption+"\n"+result;
                Log(pulse==2?result:caption,caption+" · "+cost+"\n"+result);
                return;
            }
            if(before.SourceChant?.Active!=true)return;
            if(chant!=null&&chant.SaveRevision==after.Revision){
                string save=chant.SavePassed?"Concentration held":"Concentration lost";
                string roll=ChantSaveRoll(chant);
                Log(save,save+" · Sacred Chant · "+chant.SaveDamage+" damage\n"+roll);
                if(!chant.SavePassed){feedback.text=ChantInterruption(chant);return;}
            }
            if(chant?.Active==true)return;
            string why=kind==CommandKind.CastSanctuary?"Replaced by Sanctuary":kind==CommandKind.EndFixedEncounter?"Combat ended"
                :after.Lives.Any(x=>x.ActorId==CampfireSourceRosterContent.Cleric&&x.Hp==0)?"Cleric down"
                :kind==CommandKind.EndRegularTurn?"Not sustained":"Concentration broken";
            feedback.text="Sacred Chant ended · "+why;
            Log(feedback.text);
        }

        private void RecordChanges(Snapshot before,Snapshot after,CampfireAttackPreview forecast,Command submittedShot)
        {
            // Results live permanently in the journal. Only the just-resolved shot
            // belongs above the current action, even if the next action is a miss.
            if(latestShotButton!=null)latestShotButton.style.display=DisplayStyle.None;
            WatchJournal(before,after);
            if(CampfireCoordinatedProfile.IsSelected(after)&&after.Receipts.Length>0){
                var action=CommandHistory.Read(after.Receipts[after.Receipts.Length-1]);
                if(CampfireChantProfile.IsSelected(after))RecordChantChanges(before,after,action.Kind);
                if(action.Kind==CommandKind.TakeGuard){
                    int bonus=SourceGuardRules.Bonus(after);
                    feedback.text="Paladin · Guard · AC "+SourceProtectiveRules.ArmorClass(after)
                        +(bonus>0?" (+"+bonus+")":" · No extra AC");
                    Log(feedback.text,"Action spent · First attack consumes Guard, hit or miss. Expires at the start of your next turn.");
                }
                if(action.Kind==CommandKind.UseTraumaResponse){
                    var use=after.SourceTrauma.Last();
                    string result=use.ActualGain==1?"Recovered 1 HP":"Stable at 0 HP";
                    feedback.text="Trauma Response · "+Name(use.TargetId)+" · "+result;
                    Log(feedback.text,"Healer’s kit · 1 charge spent · "+CampfireMedicProfile.Remaining(after)+" left");
                }
                if(after.SourceWard!=null)RecordWardChanges(before,after,action);
                string message=action.Kind==CommandKind.PrepareBackstab?"Backstab planned · "+Name(action.Target)+". Let a companion engage."
                    :action.Kind==CommandKind.CancelPreparedBackstab?"Backstab plan cleared."
                    :action.Kind==CommandKind.UseVanish?"Vanish · Move unseen or use Hide. Enemies can still strike a known square."
                    :action.Kind==CommandKind.UseCunningMovement?"Cunning Movement · No opportunity attacks."
                    :action.Kind==CommandKind.Hide&&before.InventoryCombat?"Thief · Hide attempted. Each dwarf checks separately.":null;
                if(message!=null){
                    feedback.text=message;
                    if(action.Kind==CommandKind.UseVanish)
                        Log("Thief · Vanish",message+"\nA foe who learns your location negates Vanish’s roll bonuses against them for this use. Allies need sight for Mercy.");
                    else Log(message);
                }
                if(SourceThiefRules.Vanished(before)&&!SourceThiefRules.Vanished(after))Log("Thief · Vanish ended.");
            }
            var pending=before.SourceApproach?.PendingActivity;
            if(pending!=null){
                var ended=after.SourceApproach?.Activities.SingleOrDefault(x=>x.Command.Id==pending.Command.Id);
                if(ended!=null&&ended.Status!=SourceApproachActivityStatus.Pending){
                    string result=ended.Status==SourceApproachActivityStatus.Completed?" finished.":" cancelled.";
                    feedback.text=ended.Status==SourceApproachActivityStatus.Completed&&pending.Command.Kind==CommandKind.ApplyPreparedPoison
                        ?CoatLabel(pending.Command,after)+" coated."
                        :Name(pending.Command.Actor)+" · "+AbilityTitle(pending.Command.Kind)+result;
                    Log(feedback.text);
                }
            }
            if(before.Encounter==null&&after.Encounter!=null){
                feedback.text=after.SourceApproach?.Opening!=null?"Ambush declared. Choose your attack on your turn."
                    :"Contact · Initiative begins. Enemies may still be out of sight.";
                Log(feedback.text);
            }

            if(after.SourceProtective?.Revision==after.Revision){
                string stance="Protective Stance · AC "+SourceProtectiveRules.ArmorClass(after);
                feedback.text=stance+" until your next turn starts or you lose consciousness.";
                Log("Paladin · "+stance);
            }
            if(after.SourceProtective?.Pending?.Revision==after.Revision)
                Log("Reaction · Protect the "+Name(after.SourceProtective.Pending.TargetId)+"?");
            var interpose=after.SourceProtective?.Last;
            var settled=SettledInterpose(after);
            if(settled?.Accepted==true){
                feedback.text=InterposeSplit(settled);
                Log(feedback.text);
            }else if(interpose?.Revision==after.Revision){
                feedback.text=interpose.Accepted?"Interpose · Awaiting knockout decision":"Interpose declined · Reaction kept.";
                Log(feedback.text);
            }
            if(CampfireGuardianProfile.IsSelected(after)){
                var challenge=after.SourceChallenge;
                if(challenge?.Revision==after.Revision&&CampfireTacticalWorld.CanDisplayActor(after,challenge.TargetId)){
                    string who=Name(challenge.TargetId);
                    Log(who+(challenge.Success?" resists Challenge.":" is challenged."));
                    feedback.text=who+(challenge.Success?" resists Righteous Challenge."
                        :" fails its Wisdom save.\nDisadvantage against others while it sees the Paladin.");
                }
                var presence=after.SourceBolstering;
                if(presence?.Revision==after.Revision){
                    string allies=string.Join(" · ",CampfireGuardianProfile.Recipients(presence.Mask).Select(Name));
                    Log("Bolstered · "+allies);
                    feedback.text="Bolstering Presence · "+allies+"\n+2 on the next save against Charmed or Frightened until the Paladin’s next turn.";
                }
            }
            if(CampfireFeintProfile.IsSelected(after)){
                foreach(var use in after.SourceFeints){
                    if(use.Revision!=after.Revision||!CampfireTacticalWorld.CanDisplayActor(after,use.TargetId))continue;
                    string result=use.Success?"succeeds":"fails";
                    string roll=FeintMode((int)use.Ability)+" "+use.Natural+" "+use.Modifier.ToString("+0;-0;0");
                    Log("Feint "+result+" · "+Name(use.TargetId)+" · "+roll);
                    feedback.text="Feint "+result+" · "+roll+" · "+Name(use.TargetId)
                        +(use.Success?"\nAdvantage on your next weapon attack against this enemy this turn.":"");
                }
            }
            RememberAttackForecast(after,forecast,submittedShot);
            foreach(var attack in after.MeleeAttacks.Where(x=>!x.Pending&&x.ResolvedRevision==after.Revision
                &&!before.MeleeAttacks.Any(y=>y.Id==x.Id&&!y.Pending)
                &&CampfireTacticalWorld.CanDisplayActor(after,x.AttackerId)&&CampfireTacticalWorld.CanDisplayActor(after,x.TargetId)))
                LogMeleeAttack(before,after,attack,SourceMeleeClassRules.ResolvedBackstab(before,after));
            foreach(var attack in after.RangedAttacks.Where(x=>x.Revision==after.Revision&&!before.RangedAttacks.Any(y=>y.Id==x.Id)
                &&CampfireTacticalWorld.CanDisplayActor(after,x.AttackerId)&&CampfireTacticalWorld.CanDisplayActor(after,x.TargetId)))
                LogRangedAttack(before,after,attack,forecast,submittedShot);
            RecordSpellAttack(after,forecast,submittedShot);
            RecordCommanderChanges(before,after);
            foreach(var life in after.Lives){
                var old=before.Lives.SingleOrDefault(x=>x.ActorId==life.ActorId);
                bool hasFire=after.SourceHazard?.Occurrences.Count>before.SourceHazard?.Occurrences.Count;
                if(old==null||!hasFire&&old.Hp==life.Hp&&(settled==null||old.TemporaryHp<=life.TemporaryHp)
                    &&(old.Dead||!life.Dead))continue;
                if(!CampfireTacticalWorld.CanDisplayActor(after,life.ActorId)
                    ||!CampfireTacticalWorld.CanDisplayActor(before,life.ActorId))continue;
                // A turn start can settle other effects alongside the fire. Attribute
                // only native occurrence deltas and leave the rest to the normal log.
                long hpBefore=old.Hp,tempBefore=old.TemporaryHp;
                if(hasFire)foreach(var fire in after.SourceHazard.Occurrences){
                    if(fire.Revision!=after.Revision||fire.ActorId!=life.ActorId)continue;
                    long lost=fire.Before.Hp-fire.After.Hp,absorbed=fire.Before.TemporaryHp-fire.After.TemporaryHp;
                    string cause=fire.Trigger==SourceCampfireHazardTrigger.RegularStart?"turn start":
                        fire.Trigger==SourceCampfireHazardTrigger.ForcedMovement?"forced entry":"entry";
                    string compact=Name(life.ActorId)+" · Fire · "+lost+" HP lost"+(absorbed>0?" · "+absorbed+" temp absorbed":"");
                    Log(compact,compact+" ("+cause+") · 1d4 ["+fire.Damage.Dice[0]+"] · "+fire.Damage.Total+" after defense");
                    hpBefore-=lost;tempBefore-=absorbed;
                }
                if(hpBefore!=life.Hp){
                    var mercy=after.MercyHealing?.FirstOrDefault(x=>x.Revision==after.Revision&&x.ProducerTargetId==life.ActorId
                        &&x.ActualGain>0&&x.BaseGain+x.ActualGain==life.Hp-hpBefore);
                    string change=Name(life.ActorId)+(life.Hp<hpBefore?" loses ":" recovers ")+Math.Abs(life.Hp-hpBefore)+" HP.";
                    if(mercy==null)Log(change);
                    else Log(Name(life.ActorId)+" · +"+(life.Hp-hpBefore)+" HP with Mercy",
                        change+"  "+mercy.BaseGain+" base + "+mercy.ActualGain+" Mercy.");
                }
                if(settled!=null&&tempBefore>life.TemporaryHp)
                    Log(Name(life.ActorId)+" loses "+(tempBefore-life.TemporaryHp)+" temp HP.");
                if(!old.Dead&&life.Dead)Log(Name(life.ActorId)+" falls.");
            }
            foreach(var body in after.Actors){var old=before.Actors.SingleOrDefault(x=>x.Id==body.Id);
                if(old!=null&&(old.X!=body.X||old.Y!=body.Y)&&CampfireSourceScenario.Enemies.Contains(body.Id)&&CampfireTacticalWorld.CanDisplayActor(after,body.Id))Log(Name(body.Id)+" moves to "+body.X+", "+body.Y+".");}
            if(after.Encounter?.CurrentActor is string next&&before.Encounter?.CurrentActor!=next&&!FallenTurn(after,next))
                Log(DisplayTurnActor(after,next)+" begins their turn.");
            StateCommitted?.Invoke(before,after);
        }
        private static string HealingPoints(int points)=>points+(points==1?" point":" points");
        private static bool IsResponse(Command c)
            =>c.Kind.ToString().StartsWith("Respond",StringComparison.Ordinal)||c.Kind==CommandKind.ResolveKnockout
                ||c.Kind==CommandKind.ResolveMercifulSmite||c.Kind==CommandKind.AllocateMercifulSmiteHealing
                ||c.Kind==CommandKind.SelectMercyBeneficiaries||c.Kind==CommandKind.ResolveOverwatchRider
                ||c.Kind==CommandKind.CastShield||c.Kind==CommandKind.DeclineShield;
        private static string Group(Command c)
        {
            if(c.Kind==CommandKind.DeclareCampfireOpening)return Group(c.CampfireOpening.Intent);
            if(IsResponse(c))return "Response required";
            if(c.Kind==CommandKind.SelectCombatStance)return "Choose a stance";
            if(c.Kind==CommandKind.TacticalStep||c.Kind==CommandKind.TacticalRepositionStep)return "Movement";
            if(c.Kind.ToString().StartsWith("Attack",StringComparison.Ordinal)||c.Kind==CommandKind.UseDivineSmite||c.Kind==CommandKind.SniperShot||c.Kind==CommandKind.WarningShot||c.Kind==CommandKind.CoveringFire)return "Attacks";
            if(c.Kind==CommandKind.HandleMeleeWeapon||c.Kind==CommandKind.HandlePortableEquipment||c.Kind==CommandKind.DoffPortableShield||c.Kind==CommandKind.EquipPortableItem||c.Kind==CommandKind.ReloadRepeatingCrossbow||c.Kind==CommandKind.ReleaseMeleeGrip)return "Equipment";
            return "Abilities";
        }
        private static int GroupOrder(string group)
            =>group=="Response required"?0:group=="Choose a stance"?1:group=="Attacks"?2:group=="Abilities"?3:group=="Movement"?4:5;
        private static string CommandLabel(Command c,Snapshot s)
        {
            if(c.Kind==CommandKind.BeginPoisonPreparation)return "Prepare three doses · 8h Watch";
            if(c.Kind==CommandKind.InterruptPoisonPreparation)return "Interrupt poison Watch";
            if(c.Kind==CommandKind.ApplyPreparedPoison)return "Apply "+CoatLabel(c,s)+" · Bonus Action";
            if(c.Kind==CommandKind.EndSanctuary)return "End Sanctuary · Free";
            if(c.Kind==CommandKind.CastSanctuary)return "Sanctuary · "+Name(c.Target)+(c.X==1?" · Focused":"");
            if(c.Kind==CommandKind.UseTraumaResponse)return "Trauma Response · "+Name(c.Target)+" · 1 charge";
            if(c.Kind==CommandKind.CastArcaneWard||c.Kind==CommandKind.CastSpareTheDying||c.Kind==CommandKind.CastShield)
                return AbilityTitle(c.Kind)+" · "+Name(c.Target);
            if(c.Kind==CommandKind.DeclineShield)return "Decline Cleric’s Shield spell";
            if(c.Kind==CommandKind.EndSacredChant)return "End Sacred Chant · Free";
            if(c.Kind==CommandKind.StartSacredChant)return "Sacred Chant · Action · 1 RP";
            if(c.Kind==CommandKind.MaintainSacredChant)return "Maintain Sacred Chant · Bonus Action";
            if(c.Kind==CommandKind.TakeGuard)return "Guard · Action";
            if(c.Kind==CommandKind.UseProtectiveStance)return "Protective Stance · Bonus Action";
            if(c.Kind==CommandKind.RespondInterpose)return c.X==1?"Interpose · Reaction":"Decline";
            if(c.Kind==CommandKind.UseRighteousChallenge)return "Challenge → "+Name(c.Target)+" · Bonus Action";
            if(c.Kind==CommandKind.TacticalAssessment)return "Assess "+Name(c.Target)+" for "+Name(c.Combat.WeaponId);
            if(c.Kind==CommandKind.SuppressionFire)return "Suppression Fire · "+string.Join(", ",c.SuppressionFire.TargetIds.Select(Name));
            if(c.Kind==CommandKind.UseBolsteringPresence)
                return "Bolster → "+string.Join(", ",CampfireGuardianProfile.Recipients(c.X).Select(Name))+" · Bonus Action";
            if(c.Kind==CommandKind.PrepareBackstab)return "Plan · "+CommandLabel(c.CampfireOpening.Intent,s);
            if(c.Kind==CommandKind.UseFeint)return "Feint · "+FeintMode(c.X)+" → "+Name(c.Target)+" · Bonus Action";
            if(c.Kind==CommandKind.DeclareCampfireOpening)return "Opening: "+CommandLabel(c.CampfireOpening.Intent,s)+" · roll initiative first";
            if(c.Kind==CommandKind.ResolveCampfireInitiativeTie)return string.Join(" → ",c.CampfireInitiativeTie.ActorOrder.Select(Name));
            if(c.Kind==CommandKind.DiscardCampfireOpening)return "Discard opening intent · choose another action";
            if(c.Kind==CommandKind.BeginCampfireApproach)return "Leave safety and approach the camp";
            if(c.Kind==CommandKind.CancelCampfireActivity)return "Cancel preparation";
            if(c.Kind==CommandKind.AdvanceClock)return "Continue time";
            if(c.Kind==CommandKind.BeginWorldStep)return "Walk "+c.X+", "+c.Y;
            if(c.Kind==CommandKind.SelectCombatStance)return ((CombatStance)c.Combat.Stance).ToString();
            if(c.Kind==CommandKind.TacticalStep||c.Kind==CommandKind.TacticalRepositionStep)return (c.Kind==CommandKind.TacticalRepositionStep?"Reposition":"Move")+" → "+c.X+", "+c.Y;
            if(c.Kind==CommandKind.EndRegularTurn)return "End turn";
            if(c.Kind==CommandKind.HandleMeleeWeapon||c.Kind==CommandKind.HandlePortableEquipment){
                var interval=s.WorldIntervals.FirstOrDefault(x=>x.ActorId==c.Actor);
                string cost=s.Encounter==null?"":interval?.Interactions==1?" · Costs Action":" · Interaction";
                return c.Inventory.Handling+" "+ItemName(s,c.Target)+cost;
            }
            if(c.Kind==CommandKind.DoffPortableShield)return "Remove shield"+(s.Encounter==null?"":" · Costs Action");
            if(c.Kind==CommandKind.EquipPortableItem)return "Equip "+ItemName(s,c.Target)+(s.Encounter==null?"":" · Costs Action");
            if(c.Kind==CommandKind.ReleaseMeleeGrip)return "Release one hand · "+ItemName(s,c.Target);
            if(c.Kind==CommandKind.ReloadRepeatingCrossbow)return "Reload crossbow";
            if(c.Kind==CommandKind.PrepareOverwatch)return "Overwatch set · first Bonus Action reserved";
            if(c.Kind==CommandKind.CancelPreparedOverwatch)return "Overwatch cleared · Bonus Action released";
            if(c.Kind==CommandKind.DesignateOverwatch)return "Watch area · "+c.X+", "+c.Y;
            if(c.Kind==CommandKind.ResolveOverwatchRider){
                if(c.OverwatchRider==OverwatchRider.None)return "No shot rider";
                if(c.OverwatchRider==OverwatchRider.Push&&CampfireOverwatchProfile.IsSelected(s))return "Attempt Push";
                return "Apply "+c.OverwatchRider+(c.OverwatchRider==OverwatchRider.Push?" · "+c.X+", "+c.Y:"");
            }
            if(c.Kind==CommandKind.ResolveKnockout)return c.Combat.Choice?"Knock out target":"Resolve ordinary damage";
            if(c.Kind==CommandKind.RespondOpportunityAttack)return c.Combat.Choice?"Opportunity attack · "+MeleeChoices(c,s):"Let them pass";
            if(c.Kind==CommandKind.RespondPress)return c.Combat.Choice?"Follow the retreat":"Hold position";
            if(c.Kind==CommandKind.RespondCommandStep)return c.Combat.Choice?"Accept Command Step · "+Name(c.Actor)+" → "+c.X+", "+c.Y:"Decline Command Step · "+Name(c.Actor)+" holds position";
            if(c.Kind==CommandKind.RespondOverwatch)return c.Combat.Choice?"Fire Overwatch shot":CampfireCoordinatedProfile.IsSelected(s)?"Hold · forfeit this shot":"Hold fire";
            if(c.Kind==CommandKind.AttackMeleeWeapon)return "Strike "+Name(c.Target)+" · "+MeleeChoices(c,s);
            if(c.Kind==CommandKind.AttackRepeatingCrossbow)return "Shoot "+Name(c.Target);
            if(c.Kind==CommandKind.SelectMercyBeneficiaries)return c.MercySelection.BeneficiaryIds.Count==0?"Skip Mercy selection":"Mercy · "+string.Join(", ",c.MercySelection.BeneficiaryIds.Select(Name));
            if(c.Kind==CommandKind.ResolveMercifulSmite)return c.MercifulSmite.Declined?"Ordinary weapon damage":"Merciful Smite · "+c.MercifulSmite.RpPaid+" RP";
            if(c.Kind==CommandKind.AllocateMercifulSmiteHealing)return "Allocate · "+string.Join(", ",c.SmiteHealing.Allocations.Select(x=>Name(x.TargetId)+" "+HealingPoints(x.Points)));
            if(c.Kind==CommandKind.UseLayOnHands)return (c.LayOnHands.Mode==LayOnHandsMode.Heal?"Lay on Hands · "+HealingPoints(c.LayOnHands.Points):"Cure Poisoned (5 points)")+" · "+Name(c.Target);
            if(c.Kind==CommandKind.UseHealingRite)return "Healing Rite · "+Name(c.Target)+(c.HealingRite!=null&&c.HealingRite.CurePreference!=RadianceCurePreference.None?" · cure "+c.HealingRite.CurePreference:"");
            if(c.Kind==CommandKind.UseDivineSmite)return "Divine Smite → "+Name(c.Target)+" · 1 Conviction";
            if(c.Kind==CommandKind.UseDivineInvocation)return "Invocation · "+string.Join(", ",c.DivineInvocation.TargetIds.Select(Name))+(c.DivineInvocation.CurePreference!=RadianceCurePreference.None?" · cure "+c.DivineInvocation.CurePreference+" on "+Name(c.DivineInvocation.CureTargetId):"");
            if(c.Kind==CommandKind.CastKnownSpell)return "Blessing of the Meek · "+Name(c.Target);
            if(c.Kind==CommandKind.UseConsecrate)return "Consecrate ground · "+c.GetConsecrateRequest().X+", "+c.GetConsecrateRequest().Y;
            string target=(CampfireSourceScenario.Party.Contains(c.Target)||CampfireSourceScenario.Enemies.Contains(c.Target))?" · "+Name(c.Target):"";
            return Readable(c.Kind.ToString())+target;
        }
        private static string MeleeChoices(Command command,Snapshot s)
        {
            var request=command.Combat;
            string weapon=request.WeaponId!=""?ItemName(s,request.WeaponId):Readable(request.FeatureId.Split('.').Last());
            string grip=request.WeaponGripHands>0?" ("+request.WeaponGripHands+"h"+(request.WeaponAbility.HasValue?", "+(request.WeaponAbility==CharacterAbility.Dexterity?"DEX":"STR"):"")+")":"";
            string knockout=request.Knockout==AttackKnockoutMode.KnockOutIfEligible?"Knock out if eligible"
                :request.Knockout==AttackKnockoutMode.AskIfEligible?"Ask if knockout eligible":"Ordinary outcome";
            string press=request.PressInstruction==PressHitInstruction.ArmOrReplace?"Set Press if eligible":"Keep current Press";
            return weapon+grip+"\n"+knockout+" · "+press;
        }
        private static string ItemName(Snapshot s,string id)
        {var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==id);return item==null?"equipment":Readable(item.ProfileId.Split('.').Last().Replace('-',' '));}
        private static string Readable(string value)
        {
            if(string.IsNullOrEmpty(value))return "Unavailable";
            return System.Text.RegularExpressions.Regex.Replace(value,"([a-z])([A-Z])","$1 $2");
        }
        public static string Name(string id)
        {
            if(id==CampfireSourceRosterContent.Paladin)return "Paladin";
            if(id==CampfireSourceRosterContent.Cleric)return "Cleric";
            if(id==CampfireSourceRosterContent.Soldier)return "Soldier";
            if(id==CampfireSourceRosterContent.Thief)return "Thief";
            for(int i=0;i<CampfireSourceScenario.Enemies.Count;i++)if(CampfireSourceScenario.Enemies[i]==id)return "Deep Dwarf "+(i+1);
            return "—";
        }
        private void OnDestroy()
        {
            ObserveDetached(pendingCommand);pendingCommand=null;publishCommand=null;pendingStep=null;
        }
        private void OnDisable()
        {
            DismissFirePrompt();pendingStep=null;
            commandLocks.Clear();
            OpeningHandoff=false;StopParty();poisonOwner=null;poisonTray=null;
            // Loads build a separate owner that is safe to abandon. Commands instead
            // keep the session busy across disable/enable, including completed jobs.
            ObserveDetached(pendingLoad);pendingLoad=null;loadShade?.RemoveFromHierarchy();loadShade=null;
            ClearPreparationPlayback();resultPanel?.RemoveFromHierarchy();resultPanel=null;resultMessage=null;panel?.RemoveFromHierarchy();panel=null;options=Array.Empty<Command>();CancelAbilityTargeting();
            if(runtimePanelSettings!=null){GetComponent<UIDocument>().panelSettings=originalPanelSettings;Destroy(runtimePanelSettings);runtimePanelSettings=null;}}
    }
}
#endif
