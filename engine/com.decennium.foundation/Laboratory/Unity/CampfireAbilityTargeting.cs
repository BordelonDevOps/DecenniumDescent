#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    // UI intent only. Hover never assesses by mutation, spends resources or rolls dice.
    // Confirmation uses the current admitted command object, never a reconstructed command.
    public sealed partial class CampfireAmbushView
    {
        private VisualElement targetingPanel;
        private Label targetingTitle,targetingHint,targetingCost,worldPointerHint;
        private DropdownField targetingVariant;
        private VisualElement feintModes,handsPool;
        private Button bolsterConfirm;
        private readonly Dictionary<string,string> portraitInfo=new Dictionary<string,string>();
        private int bolsterMask;
        private long bolsterRevision=-1;
        private bool ChoosingBolster=>targetingKind==CommandKind.UseBolsteringPresence;
        private Button feintDex,feintCha;
        private bool FeintNeedsChoice=>targetingKind==CommandKind.UseFeint&&string.IsNullOrEmpty(targetVariant);
        private CommandKind? targetingKind;
        private string targetVariant="",aimActor,approachTarget,approachVariant;
        private int aimX,aimY;
        private bool hasAim,approaching;
        private long aimRevision=-1;
        public CommandKind? TargetingKind=>targetingKind;
        public bool IsTargeting=>targetingKind.HasValue;
        public bool IsGroundTargeting=>targetingKind.HasValue&&GroundTargeted(targetingKind.Value)&&!EditingVolley;
        public bool AimIsValid=>AimCommand()!=null;
        public string AimedActor=>aimActor;
        public int AimedX=>aimX;
        public int AimedY=>aimY;
        public bool HasAim=>hasAim;
        // Only the presentation is cached. Confirmation always looks up the authoritative option again.
        private string pointerCaption;
        internal string TargetMode=>targetVariant;
        internal bool HighlightAim {get;private set;}
        internal bool HighlightApproach {get;private set;}
        public string TargetingPointerHint=>IsTargeting&&hasAim&&CanIssueWorldIntent&&aimRevision==Revision?pointerCaption:"";
        internal string HoveredActor=>hoveredTarget;
        public bool AimCanAttemptApproach
        {
            get {
                if(!CanIssueWorldIntent||aimRevision!=Revision||targetingKind!=CommandKind.AttackMeleeWeapon
                    ||!hasAim||!CampfireSourceScenario.Enemies.Contains(aimActor)
                    ||!HasMeleeApproachReadiness()||presentation.Lives.Single(x=>x.ActorId==aimActor).Dead)return false;
                return !CampfirePointAndClick.WithinMeleeHint(presentation,selected,aimActor);
            }
        }

        private void BuildTargetingPanel()
        {
            targetingPanel=Box(panel,"campfire-targeting","targeting-panel");targetingPanel.AddToClassList("hud-surface");
            var header=Box(targetingPanel,"targeting-header","targeting-header");
            targetingTitle=Text(header,"","targeting-title");
            AddButton(header,"Cancel · Esc",CancelPlayerIntent,"targeting-cancel");
            targetingCost=Text(targetingPanel,"","targeting-cost");
            targetingHint=Text(targetingPanel,"","targeting-hint");
            targetingVariant=new DropdownField("Mode");targetingVariant.AddToClassList("targeting-variant");
            targetingVariant.RegisterValueChangedCallback(e=>{
                if(string.IsNullOrEmpty(e.newValue)||!targetingVariant.choices.Contains(e.newValue))return;
                targetVariant=e.newValue;
                if(ChoosingHeal)MarkTargetPortraits();
                RefreshAimHint();
            });
            targetingPanel.Add(targetingVariant);
            handsPool=Box(targetingPanel,"hands-pool","hands-pool");
            handsPool.style.display=DisplayStyle.None;
            feintModes=Box(targetingPanel,"feint-modes","feint-modes");
            feintDex=AddButton(feintModes,"DEX",()=>ChooseFeintMode(CharacterAbility.Dexterity),"feint-mode");
            feintCha=AddButton(feintModes,"CHA",()=>ChooseFeintMode(CharacterAbility.Charisma),"feint-mode");
            feintDex.name="feint-dex";feintDex.tooltip="Dexterity · sell a false strike.";
            feintCha.name="feint-cha";feintCha.tooltip="Charisma · distract your opponent.";
            feintModes.style.display=DisplayStyle.None;
            bolsterConfirm=AddButton(targetingPanel,"Bolster",ConfirmBolster,"bolster-confirm");
            bolsterConfirm.name="bolster-confirm";
            bolsterConfirm.style.display=DisplayStyle.None;
            BuildVolleyControls();
            targetingPanel.RegisterCallback<GeometryChangedEvent>(_=>{
                if(IsTargeting&&feedback!=null)feedback.style.bottom=panel.layout.height-targetingPanel.layout.y+6;
            });
            targetingPanel.style.display=DisplayStyle.None;
            worldPointerHint=Text(panel,"","world-pointer-hint");worldPointerHint.name="world-pointer-hint";
            worldPointerHint.pickingMode=PickingMode.Ignore;worldPointerHint.style.display=DisplayStyle.None;
        }
        private readonly Rect[] visibleFigures=new Rect[10];
        private Rect bannerArea;
        internal void PlaceTargetBanner(CampfireTacticalWorld world)
        {
            if(targetPanel==null||targetPanel.style.display==DisplayStyle.None||panel?.panel==null)return;
            float w=panel.layout.width,h=panel.layout.height;
            if(!(w>0&&h>0))return;
            float width=w<1200?254:308;
            float height=targetPanel.layout.height;
            if(!(height>40))height=66;
            int n=world.VisibleFigureRects(visibleFigures,w,h);
            float top=66;
            if(panel.ClassListContains("is-preparing")&&approachHint!=null&&approachHint.layout.height>0)
                top=Mathf.Max(top,approachHint.worldBound.yMax-panel.worldBound.yMin+5);
            Rect best=default;
            int least=int.MaxValue;
            // A fixed set of berths avoids chasing characters with the banner.
            // Only reserve space for figures already drawn on the battlefield.
            for(int k=0;k<9;k++){
                float offset=((k+1)/2)*56*((k%2)==1?-1:1);
                var area=new Rect((w-width)*.5f+offset,top,width,height);
                if(k!=0&&(area.x<232||area.xMax>w-294))continue;
                int hits=0;
                for(int i=0;i<n;i++)if(area.Overlaps(visibleFigures[i]))hits++;
                if(hits>=least)continue;
                best=area;least=hits;
                if(hits==0)break;
            }
            if(best==bannerArea)return;
            bannerArea=best;
            targetPanel.style.top=best.y;
            targetPanel.style.left=best.center.x;
            targetPanel.style.width=width;
        }
        public void SetWorldPointerHint(string message,Vector2 screenPosition)=>ShowTargetHint(message,screenPosition,null);
        internal void ShowTargetHint(string message,Vector2 screenPosition,CampfireTacticalWorld world,bool primaryShot=false)
        {
            if(worldPointerHint==null||panel?.panel==null||string.IsNullOrEmpty(message)){ClearWorldPointerHint();return;}
            var point=panel.WorldToLocal(RuntimePanelUtils.ScreenToPanel(panel.panel,new Vector2(screenPosition.x,Screen.height-screenPosition.y)));
            // A shot caption includes rich text. Its markup should not consume
            // a second dwarf's worth of screen space. Favor the center of the
            // field, with clearance for the rings and the actor under the cursor.
            bool shot=primaryShot||IsTargeting&&hasAim&&PointerForecastOption!=null;
            float width=Mathf.Min(shot?CampfireTacticalProfile.IsSelected(Snapshot)?260:214:message.Length>42?260:182,Mathf.Max(120,panel.layout.width-24));
            float gap=shot?48:22;
            bool left=shot&&point.x>panel.layout.width*.5f||point.x+gap+width>panel.layout.width-12;
            float x=left?point.x-width-gap:point.x+gap;
            float height=worldPointerHint.layout.height;
            if(worldPointerHint.text!=message||float.IsNaN(height)||height<1){
                // Layout still has the prior target's height on the first frame.
                int lines=1;
                foreach(char ch in message)if(ch=='\n')lines++;
                height=Mathf.Max(48,20+18*lines);
                if(worldPointerHint.text!=message)worldPointerHint.text=message;
            }
            worldPointerHint.style.width=width;
            x=Mathf.Clamp(x,12,Mathf.Max(12,panel.layout.width-width-12));
            // Keep the reticle legible at the lower screen edge without covering the action tray.
            float trayTop=panel.layout.height-(IsTargeting?230:168);
            // Keep ground and approach captions clear of the journal as well
            // as the hotbar. Its height changes with the latest entries.
            var journal=fieldJournalTitle?.parent;
            if(!shot&&journal!=null&&journal.resolvedStyle.display==DisplayStyle.Flex){
                var corner=panel.WorldToLocal(journal.worldBound.min);
                if(x+width>corner.x-8&&corner.y>70)trayTop=Mathf.Min(trayTop,corner.y-8);
            }
            float top=point.y+height+24>trayTop?point.y-height-22:point.y+24;
            if(!shot)top=Mathf.Min(top,trayTop-height);
            if(shot&&world!=null){
                int count=world.VisibleFigureRects(visibleFigures,panel.layout.width,panel.layout.height);
                var card=PlaceForecast(point,width,height,trayTop,count,left);
                x=card.x;top=card.y;
            }
            worldPointerHint.style.left=x;
            worldPointerHint.style.top=Mathf.Clamp(top,12,Mathf.Max(12,panel.layout.height-height-12));
            worldPointerHint.style.display=DisplayStyle.Flex;
            worldPointerHint.EnableInClassList("pointer-invalid",IsTargeting&&hasAim&&!HighlightAim&&!HighlightApproach);
        }
        private Rect PlaceForecast(Vector2 point,float width,float height,float bottom,int count,bool preferLeft)
        {
            // A fixed candidate order keeps the card steady while hovering. Prefer
            // space beside the reticle, then step out past a cluster of figures.
            float best=float.MaxValue;
            Rect choice=default;
            for(int step=0;step<3;step++){
                for(int side=0;side<2;side++){
                    bool left=side==0?preferLeft:!preferLeft;
                    float offset=54+step*76;
                    float x=left?point.x-width-offset:point.x+offset;
                    if(x<10||x+width>panel.layout.width-10)continue;
                    for(int band=0;band<3;band++){
                        float y=point.y+(band==0?24:band==1?-height-28:-height*.5f);
                        y=Mathf.Clamp(y,70,Mathf.Max(70,bottom-height));
                        var card=new Rect(x,y,width,height);
                        float cost=step*3+side+(band==2?9:band);
                        if(card.Overlaps(bannerArea))cost+=12;
                        for(int i=0;i<count;i++)if(card.Overlaps(visibleFigures[i]))cost+=20;
                        if(cost>=best)continue;
                        best=cost;choice=card;
                        if(cost==0)return choice;
                    }
                }
            }
            if(best<float.MaxValue)return choice;
            // Very narrow window with neither side wide enough.
            return new Rect(Mathf.Clamp(point.x-width*.5f,10,Mathf.Max(10,panel.layout.width-width-10)),
                Mathf.Max(10,point.y-height-74),width,height);
        }

        public void ClearWorldPointerHint(){if(worldPointerHint!=null)worldPointerHint.style.display=DisplayStyle.None;}
        // Retain a deliberate choice only while it is still offered. Otherwise
        // suggest wounded companions, never manufacture or submit a selection.
        private static Command SuggestMercy(Snapshot state,Command[] offered)
        {
            var last=state.MercySelections.LastOrDefault(x=>x.Offer.SourceActorId==offered[0].Actor
                &&x.Offer.CalendarId==state.WorldSchedule.Id);
            if(last!=null&&last.BeneficiaryIds.Count>0){
                var same=offered.FirstOrDefault(c=>c.MercySelection.BeneficiaryIds.SequenceEqual(last.BeneficiaryIds));
                if(same!=null)return same;
            }
            return offered.OrderByDescending(c=>c.MercySelection.BeneficiaryIds.Sum(id=>MissingHealth(state,id)))
                .ThenByDescending(c=>c.MercySelection.BeneficiaryIds.Count).First();
        }

        private static long MissingHealth(Snapshot state,string id)
        {
            var life=state.Lives.Single(x=>x.ActorId==id);
            return Math.Max(0,life.MaximumHp-life.Hp);
        }

        private void BuildMercyPicker(Command[] commands)
        {
            // This mandatory response owns the fixed banner, outside the action
            // scroller. Every button submits an actual option at this revision.
            responseBanner.Clear();
            var recipients=commands.SelectMany(c=>c.MercySelection.BeneficiaryIds).Distinct().ToArray();
            var skip=commands.FirstOrDefault(c=>c.MercySelection.BeneficiaryIds.Count==0);
            Text(responseBanner,recipients.Length==0?"No eligible companions this round."
                :"The first eligible heal this round can restore 1 extra HP.","mercy-help");
            var controls=Box(responseBanner,"mercy-buttons","mercy-row");
            if(recipients.Length==1){
                var grant=commands.First(c=>c.MercySelection.BeneficiaryIds.Count==1);
                AddButton(controls,"Give Mercy to "+Name(recipients[0]),()=>ExecuteFromHud(grant),"response-action").name="mercy-grant";
            }else if(recipients.Length>1){
                int limit=commands.Max(c=>c.MercySelection.BeneficiaryIds.Count);
                var selectedIds=new HashSet<string>(SuggestMercy(presentation,commands).MercySelection.BeneficiaryIds);
                var toggles=new Dictionary<string,Toggle>();
                Command Match()=>commands.FirstOrDefault(c=>selectedIds.SetEquals(c.MercySelection.BeneficiaryIds));
                var confirm=AddButton(controls,"",()=>{
                    var exact=Match();
                    if(exact!=null&&selectedIds.Count>0)ExecuteFromHud(exact);
                },"response-action");
                confirm.name="mercy-confirm";
                void UpdateChoice(){
                    confirm.text="Confirm · "+selectedIds.Count+" / "+limit;
                    confirm.SetEnabled(selectedIds.Count>0&&Match()!=null);
                    foreach(var pair in toggles){
                        bool chosen=selectedIds.Contains(pair.Key);
                        pair.Value.EnableInClassList("chosen",chosen);
                        pair.Value.SetEnabled(chosen||commands.Any(c=>c.MercySelection.BeneficiaryIds.Contains(pair.Key)
                            &&selectedIds.IsSubsetOf(c.MercySelection.BeneficiaryIds)));
                    }
                }
                VisualElement row=null;
                foreach(var id in recipients){
                    if(toggles.Count%2==0)row=Box(responseBanner,"mercy-row-"+toggles.Count/2,"mercy-row");
                    var toggle=new Toggle {text=Name(id),name="mercy-pick-"+id};
                    toggle.AddToClassList("mercy-recipient");
                    toggle.SetValueWithoutNotify(selectedIds.Contains(id));
                    toggle.RegisterValueChangedCallback(e=>{
                        if(e.newValue)selectedIds.Add(id);else selectedIds.Remove(id);
                        UpdateChoice();
                    });
                    toggles.Add(id,toggle);row.Add(toggle);
                }
                controls.BringToFront();
                UpdateChoice();
            }
            if(skip!=null){
                string caption=CampfireCompletionProfile.IsSelected(presentation)?"Skip":"Continue without Mercy";
                AddButton(controls,caption,()=>ExecuteFromHud(skip),"mercy-skip").name="mercy-skip";
            }
        }
        // These are display preferences over the current offer. An actual command
        // remains necessary even at full HP. No healing, cure or roll is simulated.
        private static Command[] RankSmiteChoices(Snapshot state,Command[] choices)
        {
            var health=state.Lives.Where(x=>CampfireSourceScenario.Party.Contains(x.ActorId))
                .ToDictionary(x=>x.ActorId);
            return choices.OrderByDescending(c=>c.SmiteHealing.Allocations.Count(p=>health[p.TargetId].Hp==0))
                .ThenByDescending(c=>c.SmiteHealing.Allocations.Sum(p=>Math.Min(p.Points,
                    health[p.TargetId].MaximumHp-health[p.TargetId].Hp)))
                .ThenBy(c=>c.SmiteHealing.Allocations.Count).ToArray();
        }

        private void BuildSmitePicker(VisualElement parent,Command[] choices)
        {
            var ordered=RankSmiteChoices(presentation,choices);
            string Caption(Command c)=>string.Join("    ",c.SmiteHealing.Allocations.Select(p=>Name(p.TargetId)+" "+p.Points));
            var first=ordered[0];
            bool full=first.SmiteHealing.Allocations.All(p=>MissingHealth(presentation,p.TargetId)==0);
            Text(parent,full?"Full health · assign remaining points":"Suggested split · healing points","mercy-help");
            AddButton(parent,full?"Assign · "+Caption(first):"Heal · "+Caption(first),()=>ExecuteFromHud(first),"response-action").name="smite-suggest";
            if(ordered.Length==1)return;
            var other=new Foldout{text="Other allocations  ("+(ordered.Length-1)+")",value=false};
            other.AddToClassList("action-group");parent.Add(other);
            foreach(var command in ordered.Skip(1))
                AddButton(other,Caption(command),()=>ExecuteFromHud(command),"command-action");
        }

        private void BuildInvocationPicker(VisualElement parent,Command[] choices)
        {
            var ids=choices.SelectMany(c=>c.DivineInvocation.TargetIds).Distinct().ToArray();
            int limit=choices.Max(c=>c.DivineInvocation.TargetIds.Count);
            var suggested=choices.OrderByDescending(c=>c.DivineInvocation.TargetIds.Sum(id=>MissingHealth(presentation,id)))
                .ThenBy(c=>c.DivineInvocation.TargetIds.Count).First();
            var picked=new HashSet<string>(suggested.DivineInvocation.TargetIds);
            var toggles=new Dictionary<string,Toggle>();
            var help=Text(parent,"","mercy-help");
            var buttons=Box(parent,"invoke-choices","invoke-choices");
            VisualElement row=null;
            foreach(var id in ids){
                if(toggles.Count%2==0)row=Box(parent,"invoke-row-"+toggles.Count/2,"mercy-row");
                var life=presentation.Lives.Single(x=>x.ActorId==id);
                var toggle=new Toggle {text=Name(id)+"  "+life.Hp+"/"+life.MaximumHp,name="invoke-"+id};
                toggle.AddToClassList("mercy-recipient");
                toggle.SetValueWithoutNotify(picked.Contains(id));
                toggles.Add(id,toggle);row.Add(toggle);
                toggle.RegisterValueChangedCallback(e=>{
                    if(e.newValue)picked.Add(id);else picked.Remove(id);
                    RefreshChoices();
                });
            }
            buttons.BringToFront();
            void RefreshChoices(){
                help.text="Allies  "+picked.Count+" / "+limit+"    ·    3 RP    ·    2 Conviction";
                foreach(var item in toggles){
                    bool on=picked.Contains(item.Key);
                    item.Value.EnableInClassList("chosen",on);
                    item.Value.SetEnabled(on||choices.Any(c=>c.DivineInvocation.TargetIds.Contains(item.Key)
                        &&picked.IsSubsetOf(c.DivineInvocation.TargetIds)));
                }
                buttons.Clear();
                var exact=choices.Where(c=>picked.SetEquals(c.DivineInvocation.TargetIds)).ToArray();
                if(exact.Length==0){Text(buttons,"Choose recipients to continue.","mercy-help");return;}
                Foldout cures=null;
                foreach(var c in exact.OrderBy(c=>c.DivineInvocation.CurePreference!=RadianceCurePreference.None)){
                    var request=c.DivineInvocation;
                    if(request.CurePreference==RadianceCurePreference.None){
                        AddButton(buttons,"Heal selected",()=>ExecuteFromHud(c),"response-action").name="invoke-heal";
                    }else{
                        if(cures==null){
                            cures=new Foldout{text="Heal and attempt a cure",value=exact.All(x=>x.DivineInvocation.CurePreference!=RadianceCurePreference.None)};
                            cures.AddToClassList("action-group");buttons.Add(cures);
                        }
                        AddButton(cures,Name(request.CureTargetId)+" · "+Readable(request.CurePreference.ToString()),
                            ()=>ExecuteFromHud(c),"command-action");
                    }
                }
            }
            RefreshChoices();
        }

        private static string CardSection(CommandKind kind)
        {
            if(kind==CommandKind.AttackMeleeWeapon||kind==CommandKind.AttackRepeatingCrossbow||kind==CommandKind.ReloadRepeatingCrossbow||kind==CommandKind.ReleaseMeleeGrip)return "WEAPONS";
            if(kind==CommandKind.HandleMeleeWeapon||kind==CommandKind.HandlePortableEquipment||kind==CommandKind.EquipPortableItem||kind==CommandKind.DoffPortableShield)return "EQUIPMENT";
            if(kind==CommandKind.TakeGuard||kind==CommandKind.Hide||kind==CommandKind.Search||kind==CommandKind.TacticalStep||kind==CommandKind.TacticalRepositionStep||kind==CommandKind.SelectCombatStance||kind==CommandKind.StandFromProne||kind==CommandKind.Disengage||kind==CommandKind.DropProne)return "COMMON";
            return "CLASS";
        }
        private static bool GroundTargeted(CommandKind kind)=>kind==CommandKind.UseConsecrate||kind==CommandKind.DesignateOverwatch||kind==CommandKind.PrepareOverwatch||kind==CommandKind.SuppressionFire
            ||kind==CommandKind.TacticalStep||kind==CommandKind.TacticalRepositionStep||kind==CommandKind.UseCunningMovement||kind==CommandKind.Search;
        internal static bool WardTargeted(CommandKind? kind)=>kind==CommandKind.CastArcaneWard
            ||kind==CommandKind.CastSanctuary||kind==CommandKind.CastSpareTheDying;
        private static bool IsWorldTargeted(CommandKind kind)=>kind==CommandKind.UseTraumaResponse||WardTargeted(kind)||GroundTargeted(kind)||kind==CommandKind.AttackMeleeWeapon
            ||kind==CommandKind.AttackRepeatingCrossbow||kind==CommandKind.SniperShot||kind==CommandKind.WarningShot
            ||kind==CommandKind.CoveringFire||kind==CommandKind.UseHealingRite||kind==CommandKind.UseLayOnHands
            ||kind==CommandKind.CastKnownSpell||kind==CommandKind.OfferCommandStep||kind==CommandKind.UseDivineSmite
            ||kind==CommandKind.PrepareBackstab||kind==CommandKind.UseFeint||kind==CommandKind.UseRighteousChallenge||kind==CommandKind.UseBolsteringPresence||kind==CommandKind.TacticalAssessment;
        private bool BeginAbilityTargeting(CommandKind kind)
        {
            if(!IsWorldTargeted(kind))return false;
            if(CampfireGuardianProfile.IsCommand(kind)
                &&(IsPreparing||selected!=CampfireSourceRosterContent.Paladin||!CampfireGuardianProfile.IsSelected(presentation))){
                feedback.text="Available to the Paladin in combat.";return true;
            }
            if(kind==CommandKind.UseFeint&&(IsPreparing||selected!=CampfireSourceRosterContent.Thief
                ||!CampfireFeintProfile.IsSelected(presentation))){
                feedback.text="Feint is available to the Thief in combat.";return true;
            }
            if(responseActor!=null){feedback.text=Name(responseActor)+" must finish the pending response first.";return true;}
            var card=session.ActionCards(selected).FirstOrDefault(x=>x.Kind==kind);
            if(!CanIssueWorldIntent){
                feedback.text=card?.BlockedReason??"Finish the current choice before targeting.";return true;
            }
            if(card==null)return false;
            // Melee can be aimed before range is reached; no attack is promised or submitted yet.
            bool canApproach=kind==CommandKind.AttackMeleeWeapon&&HasMeleeApproachReadiness();
            if(!card.Available&&!canApproach){ShowUnavailableAbility(kind);return true;}
            NavigationCancelled?.Invoke();CancelAbilityTargeting();
            panel.AddToClassList("is-targeting");
            targetingKind=kind;targetingTitle.text=AbilityTitle(kind);
            if(CampfireCommanderProfile.IsCommand(kind))commanderRevision=Revision;
            if(ChoosingBolster)bolsterRevision=Revision;
            targetingPanel.style.display=DisplayStyle.Flex;contextPanel.style.display=DisplayStyle.None;
            HideAbilityTooltip();RefreshTargeting();
            foreach(var button in abilityButtons)button.Value.EnableInClassList("ability-selected",button.Key==kind);
            feedback.text="";
            return true;
        }
        public bool BeginPrimaryAttackTarget(string target)
        {
            if(!CanIssueWorldIntent||!CampfireSourceScenario.Enemies.Contains(target)||!PartyCanObserve(target)
                ||presentation.Lives.Single(x=>x.ActorId==target).Dead)return false;
            var body=presentation.Actors.Single(x=>x.Id==target);
            var kind=PrimaryWeaponAction();
            if(!BeginAbilityTargeting(kind)||targetingKind!=kind)return false;
            PreviewAbilityTarget(target,body.X,body.Y);
            return true;
        }
        private CommandKind PrimaryWeaponAction()
            =>presentation.RepeatingCrossbows.Any(w=>w.HeldBy==selected&&w.CustodianId==selected
                &&presentation.Lives.Single(x=>x.ActorId==selected).HeldItems.Contains(w.Id))
                ?CommandKind.AttackRepeatingCrossbow:CommandKind.AttackMeleeWeapon;

        // Mirror the default mode used by BeginPrimaryAttackTarget, without arming it,
        // generating commands, or retaining a command for the eventual click.
        internal bool PreviewPrimaryWeapon(string target,out bool approach,out string caption)
        {
            approach=false;caption="";
            if(!CanIssueWorldIntent||IsTargeting||!CampfireSourceScenario.Enemies.Contains(target)||!PartyCanObserve(target)
                ||presentation.Lives.Single(x=>x.ActorId==target).Dead)return false;
            var kind=PrimaryWeaponAction();
            var first=options.Where(c=>CampfireActionPresentationCatalog.Intent(c).Kind==kind).OrderBy(VariantOrder).FirstOrDefault();
            if(first!=null){
                string mode=Variant(first);
                foreach(var command in options){
                    var intent=CampfireActionPresentationCatalog.Intent(command);
                    if(intent.Kind!=kind||intent.Actor!=selected||intent.Target!=target||Variant(command)!=mode)continue;
                    caption=(command.Kind==CommandKind.DeclareCampfireOpening?"Declare opening":CampfireCommanderProfile.IsSelected(presentation)?"Click to aim":"Click to "+(kind==CommandKind.AttackMeleeWeapon?"strike":"shoot"))+" · "+Name(target);
                    if(AttackRollAction(kind,presentation))caption=ShotPointer(command,caption);
                    return true;
                }
            }
            approach=kind==CommandKind.AttackMeleeWeapon&&HasMeleeApproachReadiness()
                &&!CampfirePointAndClick.WithinMeleeHint(presentation,selected,target);
            return approach;
        }
        internal bool HasSelectedTargetAttack(string target)
            =>ChoosingBolster?BolsterToggle(target)!=null
                :ChoosingAssessment?AssessmentAim(target)!=null
                :EditingVolley?VolleyTarget(target)
                :CanIssueWorldIntent&&targetingKind.HasValue&&!FeintNeedsChoice&&PartyCanObserve(target)&&options.Any(command=>{
                var c=CampfireActionPresentationCatalog.Intent(command);
                return c.Actor==selected&&c.Target==target&&c.Kind==targetingKind.Value
                    &&(string.IsNullOrEmpty(targetVariant)||Variant(c)==targetVariant);
            });
        private bool HasMeleeApproachReadiness()=>(presentation?.Encounter?.CurrentActor==selected||IsPreparing)
            &&options.Any(c=>c.Kind==CommandKind.TacticalStep||c.Kind==CommandKind.BeginWorldStep)
            &&presentation.WorldIntervals.Any(x=>x.ActorId==selected&&!x.ActionSpent)
            &&presentation.MeleeWeaponReadiness.Any(x=>x.Kind==WeaponReadinessKind.Held
                &&presentation.PortableEquipment.Any(item=>item.Id==x.ItemId&&item.CustodianId==selected
                    &&item.ParentId==""&&item.Placement==PortablePlacement.Carried)
                &&presentation.Lives.Single(x=>x.ActorId==selected).HeldItems.Contains(x.ItemId));
        private static bool IsShot(CommandKind kind)=>kind==CommandKind.AttackRepeatingCrossbow
            ||kind==CommandKind.SniperShot||kind==CommandKind.WarningShot||kind==CommandKind.CoveringFire;

        // A declared shot reserves the Soldier's ordinary attack until the player
        // explicitly fires or releases it. Only offer commands at the current revision.
        private Command ReservedShot(CommandKind requested)
        {
            if(requested!=CommandKind.AttackRepeatingCrossbow&&requested!=CommandKind.SniperShot)return null;
            if(!CanIssueWorldIntent||selected!=CampfireSourceRosterContent.Soldier
                ||presentation.Encounter?.CurrentActor!=selected
                ||presentation.WorldIntervals.Any(x=>x.ActorId==selected&&x.ActionSpent))return null;
            var opening=presentation.SourceApproach?.Opening;
            if(opening?.Status!=SourceOpeningIntentStatus.Pending||opening.Intent.Actor!=selected
                ||!IsShot(opening.Intent.Kind))return null;
            return options.FirstOrDefault(c=>c.Kind==CommandKind.DiscardCampfireOpening&&c.Actor==selected);
        }
        private string ReservedShotLabel()
        {
            var shot=presentation.SourceApproach.Opening.Intent;
            return AbilityTitle(shot.Kind)+(string.IsNullOrEmpty(shot.Target)?"":PartyCanObserve(shot.Target)?" · "+Name(shot.Target):" · out of sight");
        }
        private bool ShowShotChoice(CommandKind requested)
        {
            var discard=ReservedShot(requested);
            if(discard==null)return false;
            var shot=presentation.SourceApproach.Opening.Intent;
            var fire=options.FirstOrDefault(c=>c.Id==shot.Id&&c.Kind==shot.Kind&&c.Target==shot.Target);
            CancelNavigation();
            ShowContext("Queued opening");
            actions.Clear();
            Text(actions,ShotPointer(fire,ReservedShotLabel())+"\nClearing costs no action or bolt.","empty-state");
            if(fire!=null)AddButton(actions,"Fire "+ReservedShotLabel(),()=>ExecuteFromHud(fire),"command-action").name="opening-fire";
            AddButton(actions,"Clear & aim "+AbilityTitle(requested),()=>ExecuteFromHud(discard,()=>{
                if(CanIssueWorldIntent&&selected==discard.Actor)OpenAbilityActions(requested,CommandSource.Hud);
            }),"command-action").name="opening-replace";
            actions.scrollOffset=Vector2.zero;
            feedback.text="";
            return true;
        }

        private string UnavailableReason(CommandKind kind,CampfireActionCard card)
        {
            if(ReservedShot(kind)!=null)return "Queued · "+ReservedShotLabel()+". Click to change the shot.";
            if(kind==CommandKind.SelectCombatStance)return presentation.Encounter?.CurrentActor==selected
                ?"Stance set for this turn. Change it at the start of your next turn."
                :"Choose a stance at the start of this character’s turn.";
            if(kind==CommandKind.SniperShot&&IsPreparing&&CampfireCoordination.OverwatchPlan(presentation)!=null)
                return "Clear Overwatch to use your first Bonus Action for Sniper Shot.";
            if(kind==CommandKind.DesignateOverwatch){
                if(IsPreparing)return "Place Overwatch on the Soldier’s combat turn. It uses the same Bonus Action as Sniper Shot.";
                if(presentation.Encounter?.CurrentActor==selected&&presentation.BonusActions.Any(x=>x.ActorId==selected&&!x.Available))
                    return "Bonus Action spent. Choose Overwatch or Sniper Shot on your next turn.";
            }
            if(kind==CommandKind.UseFeint&&CampfireFeintProfile.IsSelected(presentation)){
                int ticks=SourceFeintRules.Recharge(presentation);
                if(ticks>0)return "Recharging · "+ticks+" Thief turn"+(ticks==1?"":"s")+" remaining.";
            }
            if(kind==CommandKind.Hide&&presentation.Encounter!=null&&!CampfireCoordinatedProfile.IsSelected(presentation))
                return "Hide is available before initiative, during preparation and approach.";
            if(kind==CommandKind.Hide&&selected==CampfireSourceRosterContent.Thief&&SourceThiefRules.AttemptedHide(presentation))
                return IsPreparing?"Hide attempted. Move within 5 ft and choose Backstab.":"Hide attempted. Each enemy checks separately.";
            string reason=card?.BlockedReason;
            if(string.IsNullOrEmpty(reason)||reason.StartsWith("No legal option",StringComparison.Ordinal))
                reason=kind==CommandKind.UseFeint?"Needs a Bonus Action and an enemy within 10 ft. Both must see each other."
                    :kind==CommandKind.Hide?"Cannot hide here. Try cover when your Action is ready."
                    :IsWorldTargeted(kind)?"No valid target for this ability right now.":"This ability is unavailable right now.";
            if(IsShot(kind)&&SelectedCrossbow()?.LoadedBoltLots.Count>0
                &&presentation.Encounter?.CurrentActor==selected&&presentation.WorldIntervals.Any(x=>x.ActorId==selected&&x.ActionSpent))
                return "Crossbow loaded. Your Action is spent. Shoot on a later turn.";
            return reason;
        }

        private bool NeedsWeaponHelp(CommandKind kind,CampfireActionCard card)
        {
            if(kind==CommandKind.AttackMeleeWeapon)
                return card?.NativeReason=="SourceWeaponNotHeld"||!presentation.MeleeWeaponReadiness.Any(x=>
                    x.Kind==WeaponReadinessKind.Held&&presentation.PortableEquipment.Any(p=>p.Id==x.ItemId&&p.CustodianId==selected));
            return IsShot(kind)&&SelectedCrossbow()?.LoadedBoltLots.Count==0;
        }

        private void ShowUnavailableAbility(CommandKind kind)
        {
            if(ShowShotChoice(kind))return;
            var card=session.ActionCards(selected).FirstOrDefault(x=>x.Kind==kind);
            CancelNavigation();ShowContext(AbilityTitle(kind));actions.Clear();
            string reason=UnavailableReason(kind,card);
            Text(actions,reason,"empty-state");
            feedback.text="";
            // A blocked ability must never turn into an unrelated paid item action.
            if((WardTargeted(kind)||kind==CommandKind.CastShield)&&selected==CampfireSourceRosterContent.Cleric
                &&presentation.SourceWard!=null&&!TestOnlySharedWorldPolicy.WardHandsAvailable(presentation)
                &&presentation.Encounter?.CurrentActor==selected){
                var stow=options.Where(c=>c.Kind==CommandKind.HandleMeleeWeapon&&c.Actor==selected
                    &&c.Inventory?.Handling==HandlingKind.Stow).ToArray();
                if(stow.Length>0){
                    Text(actions,"A free hand is needed. Stowing the weapon is a separate choice.","empty-state");
                    BuildWeaponChoices(actions,stow);
                }
                return;
            }
            if(!NeedsWeaponHelp(kind,card))return;
            if(!string.IsNullOrEmpty(card?.EquipmentGuidance))Text(actions,card.EquipmentGuidance,"empty-state");
            if(kind==CommandKind.AttackMeleeWeapon)
                BuildWeaponChoices(actions,options.Where(c=>c.Kind==CommandKind.HandleMeleeWeapon
                    &&(c.Inventory?.Handling==HandlingKind.Retrieve||c.Inventory?.Handling==HandlingKind.Pickup)));
            else if(IsShot(kind))foreach(var c in options.Where(c=>c.Kind==CommandKind.ReloadRepeatingCrossbow))
                AddButton(actions,CommandLabel(c,presentation),()=>Execute(c),"command-action");
        }
        // Only intent lives in the HUD. Every change, including confirmation, must
        // map to a current offered set. An empty set can be edited but never submitted.
        private Command BolsterOption(int mask)
            =>mask==0||!ChoosingBolster||!CanIssueWorldIntent||Revision!=bolsterRevision?null:
                options.FirstOrDefault(c=>c.Kind==CommandKind.UseBolsteringPresence&&c.Actor==selected
                    &&c.ExpectedRevision==Revision&&c.X==mask);
        internal bool BolsterChosen(string actor)=>ChoosingBolster&&CampfireSourceScenario.Party.Contains(actor)
            &&(bolsterMask&CampfireGuardianProfile.Mask(actor))!=0;
        private Command BolsterToggle(string actor)
        {
            if(!CampfireSourceScenario.Party.Contains(actor))return null;
            int next=bolsterMask^CampfireGuardianProfile.Mask(actor);
            // Deselecting the last recipient is an edit to the existing legal choice.
            return BolsterOption(next==0?bolsterMask:next);
        }
        private void ToggleBolster(string actor)
        {
            if(BolsterToggle(actor)==null){feedback.text=TargetBlockedHint();return;}
            bolsterMask^=CampfireGuardianProfile.Mask(actor);
            feedback.text="";
            RefreshTargeting();
        }
        private void ConfirmBolster()
        {
            var command=BolsterOption(bolsterMask);
            if(command!=null)ExecuteFromHud(command);
        }
        private bool ChoosingHeal=>targetingKind==CommandKind.UseHealingRite||targetingKind==CommandKind.UseLayOnHands
            ||targetingKind==CommandKind.UseTraumaResponse||WardTargeted(targetingKind);
        private void ClickPartyPortrait(string actor)
        {
            if(ChoosingBolster){ToggleBolster(actor);return;}
            if(ChoosingAssessment){SelectAssessmentAlly(actor);return;}
            if(!ChoosingHeal){SelectPortraitActor(actor);return;}
            if(!CanIssueWorldIntent)return;
            var ally=presentation.Actors.Single(a=>a.Id==actor);
            PreviewAbilityTarget(actor,ally.X,ally.Y);
            ConfirmAbilityTarget();
        }
        private void MarkTargetPortraits()
        {
            foreach(var card in party.Children()){
                string id=card.userData as string;
                if(id==null)continue;
                if(ChoosingAssessment){
                    bool available=AssessmentAim(id)!=null;
                    card.tooltip=Name(id)+(available?" · Choose for +1 to hit":" · Choose another ally");
                    card.EnableInClassList("bolster-picked",assessmentAlly==id);
                    card.EnableInClassList("bolster-offered",available&&assessmentAlly!=id);
                    card.EnableInClassList("bolster-blocked",!available);
                    continue;
                }
                if(ChoosingHeal){
                    bool offered=HasSelectedTargetAttack(id);
                    card.tooltip=Name(id)+" · "+AbilityTitle(targetingKind.Value)+"\n"+(offered?"Click to apply · "+targetVariant:TargetBlockedHint());
                    card.EnableInClassList("bolster-picked",false);
                    card.EnableInClassList("bolster-offered",offered);
                    card.EnableInClassList("bolster-blocked",!offered);
                    continue;
                }
                bool picked=BolsterChosen(id);
                bool eligible=ChoosingBolster&&BolsterToggle(id)!=null;
                card.tooltip=ChoosingBolster?Name(id)+" · Bolster\n"
                    +(picked?"Click to remove":eligible?"Click to add":"Unavailable for this selection"):portraitInfo[id];
                card.EnableInClassList("bolster-offered",eligible&&!picked);
                card.EnableInClassList("bolster-picked",picked);
                card.EnableInClassList("bolster-blocked",ChoosingBolster&&!eligible);
            }
        }
        private static string FeintMode(int ability)=>ability==(int)CharacterAbility.Dexterity?"DEX":
            ability==(int)CharacterAbility.Charisma?"CHA":"";
        private bool FeintOffered(CharacterAbility ability)=>options.Any(c=>c.Actor==selected
            &&c.Kind==CommandKind.UseFeint&&c.X==(int)ability&&c.ExpectedRevision==Revision);
        private void ChooseFeintMode(CharacterAbility ability)
        {
            if(targetingKind!=CommandKind.UseFeint||!CanIssueWorldIntent||!FeintOffered(ability))return;
            targetVariant=FeintMode((int)ability);
            feedback.text="";
            RefreshTargeting();
        }
        private string Variant(Command c)
        {
            c=c.CampfireOpening?.Intent??c;
            if(c.Kind==CommandKind.CastSanctuary)return c.X==1?"Focused":"Standard";
            if(c.Kind==CommandKind.UseFeint)return FeintMode(c.X);
            if(c.Kind==CommandKind.AttackMeleeWeapon&&CampfireScoutedProfile.IsSelected(presentation)){
                var request=c.Combat;
                string ability=request.WeaponAbility==CharacterAbility.Dexterity?"DEX":"STR";
                return ItemName(presentation,request.WeaponId)+" · "+ability+" "+request.WeaponGripHands+"H"
                    +(request.Knockout==AttackKnockoutMode.KnockOutIfEligible?" · KO":request.Knockout==AttackKnockoutMode.AskIfEligible?" · Ask":"")
                    +(request.PressInstruction==PressHitInstruction.ArmOrReplace?" · Press":"");
            }
            if(c.Kind==CommandKind.AttackMeleeWeapon)return MeleeChoices(c,presentation).Replace('\n',' ');
            if(c.Kind==CommandKind.UseLayOnHands)return c.LayOnHands.Mode==LayOnHandsMode.Heal?HealingPoints(c.LayOnHands.Points):"Cure Poisoned · 5 points";
            if(c.Kind==CommandKind.UseTraumaResponse)return "Stabilize + 1 HP if allowed";
            if(c.Kind==CommandKind.UseHealingRite){var cure=c.HealingRite?.CurePreference??RadianceCurePreference.None;return cure==RadianceCurePreference.None?"Heal":"Heal + cure "+cure;}
            return AbilityTitle(c.Kind);
        }
        private int VariantOrder(Command c)
        {
            if(c.Kind==CommandKind.AttackMeleeWeapon&&CampfireCoordination.IsPlannedStrike(presentation,c))return -1;
            c=c.CampfireOpening?.Intent??c;
            if(c.Kind==CommandKind.CastSanctuary)return c.X;
            if(c.Kind!=CommandKind.AttackMeleeWeapon)return 0;
            var request=c.Combat;
            return (request.Knockout==AttackKnockoutMode.OrdinaryOutcome?0:100)
                +(request.PressInstruction==PressHitInstruction.KeepExisting?0:20)
                +(request.WeaponGripHands==1?0:10)
                +(request.WeaponAbility==(selected==CampfireSourceRosterContent.Thief?CharacterAbility.Dexterity:CharacterAbility.Strength)?0:1);
        }
        private bool CurrentHandsOffer(Command c)=>c.ExpectedRevision==Revision&&c.Actor==selected
            &&CampfireActionPresentationCatalog.Intent(c).Kind==CommandKind.UseLayOnHands;
        private void RefreshHandsPool()
        {
            targetingVariant.style.display=DisplayStyle.None;
            var offers=options.Where(CurrentHandsOffer).Select(CampfireActionPresentationCatalog.Intent).GroupBy(Variant).Select(g=>g.First()).ToList();
            if(offers.Count==0){CancelAbilityTargeting();return;}
            if(string.IsNullOrEmpty(targetVariant))targetVariant=Variant(offers[0]);
            if(!offers.Any(c=>Variant(c)==targetVariant)){CancelAbilityTargeting();return;}
            handsPool.Clear();
            handsPool.style.display=DisplayStyle.Flex;
            foreach(var offer in offers){
                var mode=Variant(offer);
                var points=offer.LayOnHands.Points.ToString();
                bool cure=offer.LayOnHands.Mode==LayOnHandsMode.CurePoisoned;
                var button=AddButton(handsPool,cure?"Cure · "+points:points,()=>ChooseHandsMode(mode),"hands-choice");
                button.name=cure?"hands-cure":"hands-heal-"+points;
                button.userData=mode;
                button.tooltip=cure?mode:"Heal · "+mode;
                button.EnableInClassList("chosen",mode==targetVariant);
            }
            MarkTargetPortraits();
            RefreshAimHint();
        }
        private void ChooseHandsMode(string mode)
        {
            if(targetingKind!=CommandKind.UseLayOnHands||!CanIssueWorldIntent
                ||!options.Any(c=>CurrentHandsOffer(c)&&Variant(c)==mode))return;
            targetVariant=mode;
            foreach(var button in handsPool.Children())button.EnableInClassList("chosen",button.userData as string==mode);
            feedback.text="";
            MarkTargetPortraits();
            RefreshAimHint();
        }
        private void RefreshTargeting()
        {
            if(!targetingKind.HasValue||targetingPanel==null)return;
            if(approaching&&!PartyCanObserve(approachTarget)){CancelAbilityTargeting();return;}
            if(aimRevision!=Revision){hasAim=false;aimActor=null;aimRevision=-1;}
            if(ChoosingBolster&&bolsterRevision!=Revision){CancelAbilityTargeting();return;}
            bolsterConfirm.style.display=ChoosingBolster?DisplayStyle.Flex:DisplayStyle.None;
            bool feint=targetingKind==CommandKind.UseFeint;
            feintModes.style.display=feint?DisplayStyle.Flex:DisplayStyle.None;
            if(targetingKind==CommandKind.UseLayOnHands){RefreshHandsPool();return;}
            if(CampfireCommanderProfile.IsCommand(targetingKind.Value)){
                if(commanderRevision!=Revision){CancelAbilityTargeting();return;}
                targetingVariant.style.display=DisplayStyle.None;
                RefreshCommanderSelection();
                RefreshAimHint();
                return;
            }
            if(ChoosingBolster){
                targetingVariant.style.display=DisplayStyle.None;
                targetVariant=bolsterMask.ToString(); // invalidate the tactical guide cache on an edit
                bolsterConfirm.SetEnabled(BolsterOption(bolsterMask)!=null);
                bolsterConfirm.text="Bolster  "+(bolsterMask==0?0:CampfireGuardianProfile.Recipients(bolsterMask).Length)+" / 3";
                MarkTargetPortraits();
                RefreshAimHint();
                return;
            }
            if(feint){
                targetingVariant.style.display=DisplayStyle.None;
                targetingTitle.text=AbilityTitle(CommandKind.UseFeint);
                feintDex.text="DEX "+SourceFeintRules.Modifier(presentation,CharacterAbility.Dexterity).ToString("+0;-0;0");
                feintCha.text="CHA "+SourceFeintRules.Modifier(presentation,CharacterAbility.Charisma).ToString("+0;-0;0");
                feintDex.SetEnabled(FeintOffered(CharacterAbility.Dexterity));
                feintCha.SetEnabled(FeintOffered(CharacterAbility.Charisma));
                feintDex.EnableInClassList("chosen",targetVariant=="DEX");
                feintCha.EnableInClassList("chosen",targetVariant=="CHA");
                RefreshAimHint();
                return;
            }
            var choices=options.Where(c=>CampfireActionPresentationCatalog.Intent(c).Kind==targetingKind.Value).OrderBy(VariantOrder).Select(Variant).Distinct().ToList();
            if(choices.Count>0&&string.IsNullOrEmpty(targetVariant))targetVariant=choices[0];
            if(!string.IsNullOrEmpty(targetVariant)&&!choices.Contains(targetVariant))choices.Insert(0,targetVariant);
            bool melee=CampfireScoutedProfile.IsSelected(presentation)
                &&(targetingKind==CommandKind.AttackMeleeWeapon||targetingKind==CommandKind.PrepareBackstab);
            targetingVariant.style.width=melee?new StyleLength(216):new StyleLength(StyleKeyword.Null);
            targetingVariant.label=melee?"":"Mode";
            targetingVariant.tooltip=melee?"Choose weapon, ability and grip. KO attempts a knockout. Ask prompts on a qualifying hit. Press sets or replaces Press.":"";
            // UI Toolkit may reset the dropdown value while its choices are replaced.
            // Keep the intended weapon mode so a blank change cannot select the first native offer.
            string chosen=targetVariant;
            targetingVariant.choices=choices;
            targetingVariant.SetValueWithoutNotify(chosen);
            targetVariant=chosen;
            if(ChoosingHeal)MarkTargetPortraits();
            targetingVariant.style.display=choices.Count>1?DisplayStyle.Flex:DisplayStyle.None;
            targetingTitle.text=AbilityTitle(targetingKind.Value);
            if(choices.Count==1&&targetVariant!=targetingTitle.text)targetingTitle.text+=" · "+targetVariant;
            if(targetingKind==CommandKind.PrepareBackstab)targetingTitle.text="Backstab";
            else if(melee)targetingTitle.text=IsPreparing&&selected==CampfireSourceRosterContent.Thief?"Ambush":"Strike";
            RefreshAimHint();
        }
        // One positive sight check for the same unit on this published copy.
        // Refresh, restore and actor changes replace the snapshot or the options.
        // Never retain a command, attack forecast, or negative/hidden result here.
        private Snapshot sightSnapshot;
        private IReadOnlyList<Command> sightOptions;
        private long sightRevision;
        private string sightTarget,sightObserver;
        private bool VisibleForPreview(string actor)
        {
            if(ReferenceEquals(sightSnapshot,presentation)&&sightRevision==Revision&&ReferenceEquals(sightOptions,options)
                &&sightTarget==actor&&sightObserver==selected)return true;
            if(!PartyCanObserve(actor))return false;
            sightSnapshot=presentation;sightRevision=Revision;sightOptions=options;
            sightTarget=actor;sightObserver=selected;
            return true;
        }

        public void PreviewAbilityTarget(string actor,int x,int y)
        {
            if(!CanIssueWorldIntent||!IsTargeting)return;
            // Crossing a tile boundary on the same visible character does not
            // change a unit target. Ground and zone abilities still use exact cells.
            if(hasAim&&aimActor==actor&&aimRevision==Revision){
                if(aimX==x&&aimY==y)return;
                if(actor!=null&&!IsGroundTargeting){aimX=x;aimY=y;return;}
            }
            if(actor!=null&&!CampfireSourceScenario.Party.Contains(actor)
                &&(!CampfireSourceScenario.Enemies.Contains(actor)||!VisibleForPreview(actor)))actor=null;
            if(actor!=null&&presentation.Lives.Single(x=>x.ActorId==actor).Dead)actor=null;
            aimActor=actor;aimX=x;aimY=y;hasAim=true;aimRevision=Revision;RefreshAimHint();
        }
        public void ClearAbilityAim(){if(!hasAim&&aimActor==null)return;hasAim=false;aimActor=null;aimRevision=-1;if(IsTargeting)RefreshAimHint();}
        private Command AimCommand()
        {
            if(!CanIssueWorldIntent||!targetingKind.HasValue||FeintNeedsChoice||!hasAim||aimRevision!=Revision)return null;
            if(!IsGroundTargeting&&string.IsNullOrEmpty(aimActor))return null;
            if(ChoosingBolster)return BolsterToggle(aimActor);
            if(ChoosingAssessment)return AssessmentAim(aimActor);
            if(ChoosingSuppression)return EditingVolley?VolleyToggle(aimActor):PreviewVolley(aimX,aimY);
            var kind=targetingKind.Value;
            return options.FirstOrDefault(command=>{
                var c=CampfireActionPresentationCatalog.Intent(command);
                return c.Actor==selected&&c.Kind==kind
                    &&(kind==CommandKind.UseConsecrate?c.GetConsecrateRequest().X==aimX&&c.GetConsecrateRequest().Y==aimY
                       :GroundTargeted(kind)?c.X==aimX&&c.Y==aimY:c.Target==aimActor)
                    &&(string.IsNullOrEmpty(targetVariant)||Variant(c)==targetVariant);
            });
        }
        private void RefreshAimHint()
        {
            if(targetingHint==null||!targetingKind.HasValue)return;
            targetingCost.text=TargetingDetails();
            var option=AimCommand();
            PointerForecastOption=null;
            if(!ReferenceEquals(heldPreview,option))heldPreview=null;
            bool valid=option!=null,canApproach=!valid&&AimCanAttemptApproach;
            HighlightAim=valid;HighlightApproach=canApproach;
            // A blocked click describes that target only. Never leave it over a new valid aim.
            if(valid&&(ChoosingHeal||CampfireGuardianProfile.IsCommand(targetingKind.Value)||CampfireCommanderProfile.IsCommand(targetingKind.Value)))feedback.text="";
            bool ground=IsGroundTargeting,pointed=hasAim&&(ground||!string.IsNullOrEmpty(aimActor));
            bool opening=IsPreparing&&option?.Kind==CommandKind.DeclareCampfireOpening;
            string subject=ground?AbilityTitle(targetingKind.Value):Name(aimActor);
            pointerCaption=!pointed?"":valid?(opening?"Declare opening · "+subject:ground?targetingKind==CommandKind.PrepareOverwatch?"Set Overwatch · 15 ft":"Place "+subject:
                ChoosingBolster?(BolsterChosen(aimActor)?"Remove ":"Add ")+subject:
                targetingKind==CommandKind.UseFeint?"Feint · "+targetVariant+" → "+subject:AbilityTitle(targetingKind.Value)+" · "+subject)
                :canApproach?"Approach "+subject:TargetBlockedHint();
            string hint=approaching?"Approaching "+Name(approachTarget)+" · Esc stops the route"
                :ChoosingBolster?bolsterMask==0?"Pick allies or portraits\nYou can include yourself"
                    :string.Join(" · ",CampfireGuardianProfile.Recipients(bolsterMask).Select(Name))+"\nClick again to remove"
                :targetingKind==CommandKind.UseRighteousChallenge?valid?"Challenge "+subject+" · WIS save":"Pick a visible enemy"
                :targetingKind==CommandKind.PrepareOverwatch?valid?"Click to set the zone":"Pick a marked center"
                :targetingKind==CommandKind.PrepareBackstab?valid?"Click to plan · stay in position":"Pick a dwarf within 5 ft"
                :FeintNeedsChoice?"Choose DEX or CHA"
                :targetingKind==CommandKind.UseFeint?valid?"Click to feint":"Choose a marked enemy"
                :ChoosingHeal&&!pointed?"Click a marked ally or portrait"
                :!pointed?ground?"Choose a marked point":targetingKind==CommandKind.AttackMeleeWeapon
                    ?"Choose a target · approach if out of reach":"Choose a marked character"
                :valid?opening?"Click to declare · initiative comes first":"Click to confirm"
                :canApproach?"Click to approach · attack checked in reach"
                :ground?"Choose a marked point":"Choose a marked character";
            if(CampfireCommanderProfile.IsCommand(targetingKind.Value))hint=CommanderHint(option);
            if(targetingKind==CommandKind.UseCunningMovement)hint=CunningHint(option,pointed);
            if(!valid&&ReservedShot(targetingKind.Value)!=null)hint="Queued · "+ReservedShotLabel()+"\nClick another foe to change";
            if(!valid&&pointed&&!ground&&AttackRollAction(targetingKind.Value,presentation)
                &&CampfireTacticalLanes.Current(presentation,selected)?.Find(aimActor)?.Cover==CombatCover.Total)
                pointerCaption="Total cover · line blocked\nMove to an exposed angle";
            if(valid&&AttackRollAction(targetingKind.Value,presentation)){
                pointerCaption=ShotPointer(option,pointerCaption,out var forecast);
                string verb=targetingKind==CommandKind.AttackMeleeWeapon?"strike":targetingKind==CommandKind.UseDivineSmite?"cast":"fire";
                bool confirm=ArmedShot!=null;
                string instruction=heldPreview!=null?"Click again to "+verb:confirm?"Click to aim":"Click to "+verb;
                if(confirm)pointerCaption+="\n<color=#9ee7cc><b>"+instruction+"</b></color>";
                if(forecast?.Exact==true){
                    string color=forecast.Disadvantage?"#ffb37c":forecast.Advantage?"#8be9c4":"#ffe3a7";
                    hint="<color="+color+"><b><size=15>"+OddsSummary(forecast)+"</size></b></color>\n"
                        +(string.IsNullOrEmpty(forecast.Reason)?"":forecast.Reason+" · ")+instruction;
                }
                else if(CampfireCoordination.IsPlannedStrike(presentation,option))hint="Planned strike · Odds private\n"+instruction;
                else if(opening)hint="Declare now · odds on your turn";
                else if(PointerForecastOption!=null)hint="Odds unavailable\n"+instruction;
            }
            if(targetingHint.text!=hint)targetingHint.text=hint;
            targetingPanel.EnableInClassList("target-valid",valid);
            targetingPanel.EnableInClassList("target-approach",canApproach||approaching);
            targetingPanel.EnableInClassList("target-invalid",hasAim&&!valid&&!canApproach&&!approaching);
        }
        private string TargetingDetails()
        {
            // Descriptive costs from the existing native query/handlers. Current admitted
            // commands alone authorize payment; an opening declaration is not an attack.
            string details;
            switch(targetingKind.Value){
                case CommandKind.PrepareBackstab:return "First turn · Uses your Action then";
                case CommandKind.AttackMeleeWeapon:details="Action · 5 ft reach · held weapon";break;
                case CommandKind.AttackRepeatingCrossbow:details="Action · 1 loaded bolt · range 80 / 320 ft";break;
                case CommandKind.SniperShot:details="Action + Bonus Action · 1 loaded bolt";break;
                case CommandKind.PrepareOverwatch:details="Reserve first Bonus Action · 15 ft square";break;
                case CommandKind.DesignateOverwatch:details="Bonus Action · 3 × 3 zone · Reaction to fire";break;
                case CommandKind.TacticalAssessment:details="Bonus Action · 60 ft\n+1 to hit · Recharge 3";break;
                case CommandKind.SuppressionFire:details="Action · 3 bolts · 1d6\nDEX DC 13 · Recharge 3";break;
                case CommandKind.UseCunningMovement:details="Bonus Action · "+SourceThiefRules.CunningBudget(presentation)+" ft\nRecharge 2 · No opportunity attacks";break;
                case CommandKind.UseConsecrate:details="Action · 2 RP · point within 30 ft · Recharge 3";break;
                case CommandKind.CastArcaneWard:
                case CommandKind.CastSanctuary:
                case CommandKind.CastSpareTheDying:details=WardCost(targetingKind.Value);break;
                case CommandKind.UseTraumaResponse:details="Action · 1 kit charge · 5 ft";break;
                case CommandKind.UseHealingRite:details="Action · 2 RP · living ally within 30 ft";break;
                case CommandKind.UseLayOnHands:
                    var hands=CampfireActionPresentationCatalog.Intent(options.FirstOrDefault(c=>CurrentHandsOffer(c)&&Variant(c)==targetVariant))?.LayOnHands;
                    details="Action · Touch 5 ft\n"+(hands==null?"Choose pool points":hands.Mode==LayOnHandsMode.Heal?"Heal · "+HealingPoints(hands.Points):targetVariant);break;
                case CommandKind.UseDivineSmite:details="Action · 1 Conviction · perceived enemy within 60 ft";break;
                case CommandKind.UseRighteousChallenge:details="Bonus Action · 30 ft · WIS save\nOnce per encounter";break;
                case CommandKind.UseBolsteringPresence:details="Bonus Action · 15 ft\nOnce per short rest";break;
                case CommandKind.UseFeint:details="Bonus Action · 0 RP · Recharge 2\n10 ft · mutual sight";break;
                default:details=session.ActionCards(selected).FirstOrDefault(x=>x.Kind==targetingKind.Value)?.Description??AbilityDescription(targetingKind.Value);break;
            }
            if(CampfireScoutedProfile.Staging(presentation)&&targetingKind==CommandKind.AttackMeleeWeapon)
                return "Action · 5 ft reach";
            return IsPreparing&&options.Any(c=>c.Kind==CommandKind.DeclareCampfireOpening&&CampfireActionPresentationCatalog.Intent(c).Kind==targetingKind.Value)
                ?"Declare now · pay on your turn\n"+details:details;
        }
        private string TargetBlockedHint()
        {
            if(targetingKind==CommandKind.UseCunningMovement)return "Choose a marked, vacant space.";
            if(targetingKind==CommandKind.CastArcaneWard)return "Choose yourself or a visible ally within 30 ft.";
            if(targetingKind==CommandKind.CastSanctuary)return "Choose yourself or a marked ally within 30 ft.";
            if(targetingKind==CommandKind.UseTraumaResponse)return "Choose a dying ally within 5 ft. Stable allies need healing.";
            if(targetingKind==CommandKind.CastSpareTheDying)return "Choose a dying target at 0 HP within 30 ft.";
            if(targetingKind==CommandKind.UseHealingRite)return "Choose a marked ally within 30 ft with a clear line of sight.";
            if(targetingKind==CommandKind.UseLayOnHands)return "Choose yourself or a marked ally within 5 ft for this effect.";
            if(ChoosingAssessment)return assessmentAlly==null?"Choose an ally or portrait first.":"Choose a marked enemy within 60 ft.";
            if(ChoosingSuppression)return EditingVolley
                ?volleyTargets.Count==3?"Remove a target before adding another.":"Choose an enemy in the marked square."
                :"Choose a marked center with a visible enemy.";
            if(ChoosingBolster)return bolsterMask!=0&&CampfireGuardianProfile.Recipients(bolsterMask).Length==3
                ?"Remove an ally before adding another.":"Choose a marked ally within 15 ft who can see the Paladin.";
            if(targetingKind==CommandKind.UseRighteousChallenge)return "Choose an enemy the Paladin can see within 30 ft.";
            if(targetingKind.HasValue&&ReservedShot(targetingKind.Value)!=null)return "Queued · "+ReservedShotLabel();
            if(targetingKind==CommandKind.PrepareOverwatch)return "Choose a marked center for a fully visible 15 ft square.";
            if(FeintNeedsChoice)return "Choose DEX or CHA first";
            if(targetingKind==CommandKind.UseFeint)return "Choose a marked enemy within 10 ft · mutual sight";
            var card=targetingKind.HasValue?session.ActionCards(selected).FirstOrDefault(x=>x.Kind==targetingKind.Value):null;
            return card!=null&&!card.Available?card.BlockedReason:"Unavailable for this target";
        }
        public bool ConfirmAbilityTarget()
        {
            if(!IsTargeting||!CanIssueWorldIntent)return false;
            if(!IsGroundTargeting&&aimActor!=null&&!PartyCanObserve(aimActor)){
                ClearAbilityAim();HoverTarget(null);ClearWorldPointerHint();
                SetPresentationHint("Target no longer visible.");
                return false;
            }
            var command=AimCommand();
            if(command==null){
                if(!string.IsNullOrEmpty(aimActor)&&CampfireSourceScenario.Enemies.Contains(aimActor)
                    &&ShowShotChoice(targetingKind.Value))return false;
                feedback.text=AbilityTitle(targetingKind.Value)+" · "+TargetBlockedHint();return false;
            }
            if(ChoosingBolster){ToggleBolster(aimActor);return true;}
            if(ChoosingAssessment&&CampfireSourceScenario.Party.Contains(aimActor)){SelectAssessmentAlly(aimActor);return true;}
            if(ChoosingSuppression){EditVolley(command);return true;}
            Execute(command);return true;
        }
        public bool PrepareTargetedApproach(string target)
        {
            if(target!=aimActor||!AimCanAttemptApproach)return false;
            approachTarget=target;approachVariant=targetVariant;approaching=true;RefreshAimHint();return true;
        }
        private bool TryFinishTargetedApproach(string target)
        {
            if(!approaching||approachTarget!=target||targetingKind!=CommandKind.AttackMeleeWeapon)return false;
            approaching=false;approachTarget=null;RefreshTargeting();
            var body=presentation.Actors.Single(x=>x.Id==target);PreviewAbilityTarget(target,body.X,body.Y);
            if(AimIsValid&&CampfireScoutedProfile.Staging(presentation))feedback.text="In position. Click your target to start the ambush.";
            else if(AimIsValid&&(string.IsNullOrEmpty(approachVariant)||approachVariant==targetVariant))ConfirmAbilityTarget();
            else feedback.text=AimIsValid?"Check the weapon mode, then click the target to attack.":"Movement stopped. The selected attack is unavailable from here.";
            approachVariant=null;return true;
        }
        internal void StopTargetedApproach()
        {
            if(approaching)CancelAbilityTargeting();
        }
        private void CancelAbilityTargeting()
        {
            sightSnapshot=null;sightOptions=null;sightTarget=sightObserver=null;
            heldPreview=PointerForecastOption=null;
            HighlightAim=HighlightApproach=false;
            pointerCaption="";
            CunningAim=null;
            ClearWorldPointerHint();
            if(ChoosingAssessment||ChoosingSuppression)ClearCommanderSelection();
            if(feintModes!=null)feintModes.style.display=DisplayStyle.None;
            if(handsPool!=null)handsPool.style.display=DisplayStyle.None;
            if(targetingKind.HasValue&&CampfireGuardianProfile.IsCommand(targetingKind.Value)&&feedback!=null)feedback.text="";
            if(ChoosingHeal){
                targetingKind=null;
                feedback.text="";
                MarkTargetPortraits();
            }
            if(ChoosingBolster){
                bolsterMask=0;bolsterRevision=-1;targetingKind=null;
                bolsterConfirm.style.display=DisplayStyle.None;
                MarkTargetPortraits();
            }
            targetingKind=null;targetVariant="";hasAim=false;aimActor=null;aimRevision=-1;approachTarget=null;approachVariant=null;approaching=false;
            panel?.RemoveFromClassList("is-targeting");
            if(feedback!=null)feedback.style.bottom=StyleKeyword.Null;
            if(targetingPanel!=null)targetingPanel.style.display=DisplayStyle.None;
            foreach(var button in abilityButtons)button.Value.RemoveFromClassList("ability-selected");
        }
    }
}
#endif
