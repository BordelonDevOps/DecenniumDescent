#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        private VisualElement timeline, stanceTray;
        private Toggle followAction;
        public bool FollowAction => followAction?.value ?? true;
        internal string FrontlineImpactTarget {get;set;}
        internal void RevealImpact(string actor,Snapshot resolved)
        {
            if(panel==null||BattleFinished)return;
            // A strike hides the result until contact. Never replace a newer action's prompt.
            if(presentation?.Revision==resolved.Revision){
                var answer=SettledInterpose(resolved);
                if(answer?.Accepted==true&&string.IsNullOrEmpty(feedback.text))feedback.text=InterposeSplit(answer);
                if(string.IsNullOrEmpty(feedback.text))feedback.text=WardSaveText(resolved);
                var chant=resolved.SourceChant;
                if(chant!=null&&chant.SaveRevision==resolved.Revision&&!chant.SavePassed
                    &&chant.SaveRevision>0&&string.IsNullOrEmpty(feedback.text))
                    feedback.text=ChantInterruption(chant);
            }
            if(interposeVitalsHeld&&!InputBusy){
                interposeVitalsHeld=false;
                Refresh(false);
                return;
            }
            if(hoveredTarget==actor)HoverTarget(actor);
            if(initiativePending!=null){UpdateTurnControls(presentation);initiativePending=null;}
        }
        private string initiativePending;
        private Snapshot initiativeSnapshot;
        internal Snapshot PendingVitals {get;set;}
        private long failedAutoEnd = -1;

        private void BuildTurnControls(VisualElement menu)
        {
            followAction=new Toggle("Follow combat") {value=FollowAction};
            followAction.RegisterValueChangedCallback(change=>{
                if(!change.newValue)CameraRequested?.Invoke(CameraRequest.Free);
                RefreshCameraRail();
            });
            RefreshCameraRail();
            followAction.AddToClassList("enemy-toggle");menu.Add(followAction);
            timeline=Box(panel,"turn-order","initiative");
            timeline.pickingMode=PickingMode.Ignore;
            stanceTray=Box(panel,"stance-tray","stance-tray");
        }

        // A preference is a player instruction. Every actual stance still goes
        // through the newly offered command and its ordinary receipt.
        private readonly System.Collections.Generic.Dictionary<string,CombatStance?> stanceDefaults =
            new System.Collections.Generic.Dictionary<string,CombatStance?>();
        private Button stanceDefault;
        private string stanceAttemptTurn;
        private bool editingStance;
        private static bool PersistStances=>!Application.isEditor&&!Application.isBatchMode&&!measure;
        private static string StanceKey(string actor)=>"Decennium.TestOnly.Campfire.Stance.v1."+actor;

        private CombatStance? PreferredStance(string actor)
        {
            if(!CampfireSourceScenario.Party.Contains(actor))return null;
            if(stanceDefaults.TryGetValue(actor,out var preferred))return preferred;
            int raw=PersistStances?PlayerPrefs.GetInt(StanceKey(actor),0):0;
            if(raw==(int)CombatStance.Aggressive||raw==(int)CombatStance.Guarded||raw==(int)CombatStance.Focused)
                preferred=(CombatStance)raw;
            stanceDefaults[actor]=preferred;
            return preferred;
        }

        private void SetPreferredStance(string actor,CombatStance? value)
        {
            if(!CampfireSourceScenario.Party.Contains(actor)||PreferredStance(actor)==value)return;
            stanceDefaults[actor]=value;
            if(!PersistStances)return;
            try{
                if(value.HasValue)PlayerPrefs.SetInt(StanceKey(actor),(int)value.Value);
                else PlayerPrefs.DeleteKey(StanceKey(actor));
                PlayerPrefs.Save();
            }catch(PlayerPrefsException){
                Log("Could not save the stance preference. It still applies this session.");
            }
        }

        private Command RememberedOption()
        {
            var encounter=presentation?.Encounter;
            if(encounter==null||OpeningNeedsPlayer||selected!=encounter.CurrentActor||stanceAttemptTurn==encounter.CurrentTurnId
                ||responseActor!=null||!CampfireCompletionProfile.IsSelected(presentation))return null;
            var preferred=PreferredStance(selected);
            if(!preferred.HasValue)return null;
            foreach(var c in options)
                if(c.Kind==CommandKind.SelectCombatStance&&c.Actor==selected&&c.ExpectedRevision==presentation.Revision
                    &&c.Combat?.TurnId==encounter.CurrentTurnId&&c.Combat.Stance==(int)preferred.Value)return c;
            return null;
        }

        private bool awaitingStance;
        private bool TickRememberedStance()
        {
            if(!awaitingStance||InputBusy||partyAuto||ChoosingPartySetup||panel==null||session==null
                ||FrontlineImpactTarget!=null||editingStance||IsTargeting||panel.ClassListContains("menu-open")
                ||presentation?.Encounter==null||presentation.Encounter.CurrentActor!=selected||responseActor!=null
                ||stanceAttemptTurn==presentation.Encounter.CurrentTurnId||!CampfireCompletionProfile.IsSelected(presentation)
                ||CampfireSourceSession.HasPendingResponse(presentation)||CampfireSourceSession.NeedsOpeningDiscard(presentation))return false;
            var command=RememberedOption();
            if(command==null){
                if(PreferredStance(selected).HasValue)stanceAttemptTurn=presentation.Encounter.CurrentTurnId;
                return false;
            }
            // Set before dispatch, including synchronous failures. Only a new
            // regular turn may try again, and restore never resumes an intent.
            stanceAttemptTurn=presentation.Encounter.CurrentTurnId;
            ExecuteCurrentOption(command,CommandSource.RememberedStance);
            return true;
        }

        private void TogglePreferredStance()
        {
            if(InputBusy||partyAuto||BattleFinished||presentation?.Encounter==null||awaitingStance
                ||responseActor!=null||!CampfireSourceScenario.Party.Contains(selected))return;
            if(!editingStance){CancelNavigation();SetMenuVisible(false);HideContext();}
            editingStance=!editingStance;
            RefreshStanceControls(presentation);
        }

        private void RefreshStanceControls(Snapshot s)
        {
            stanceTray.Clear();
            bool supported=CampfireCompletionProfile.IsSelected(s);
            awaitingStance=supported&&responseActor==null&&options.Any(x=>x.Kind==CommandKind.SelectCombatStance);
            bool canEdit=supported&&s.Encounter!=null&&!awaitingStance&&responseActor==null
                &&CampfireSourceScenario.Party.Contains(selected)&&!CampfireSourceSession.HasPendingResponse(s);
            editingStance&=canEdit&&!partyAuto;
            stanceDefault.style.display=canEdit?DisplayStyle.Flex:DisplayStyle.None;
            if(canEdit){
                string choice=PreferredStance(selected)?.ToString()??"Ask";
                stanceDefault.text="Next · "+choice+" ▾";
                stanceDefault.tooltip="Change "+Name(selected)+"’s default for future manual turns. The current stance stays in effect.";
            }
            bool prompt=awaitingStance&&(partyAuto||RememberedOption()==null);
            bool show=prompt||editingStance;
            stanceTray.style.display=show?DisplayStyle.Flex:DisplayStyle.None;
            panel.EnableInClassList("has-stance",show);
            if(!show)return;
            if(prompt){
                Text(stanceTray,"STANCE · REMEMBER","stance-caption");
                foreach(var option in options.Where(x=>x.Kind==CommandKind.SelectCombatStance)){
                    var button=AddButton(stanceTray,CommandLabel(option,s),()=>Execute(option),"stance-option");
                    button.name="stance-"+option.Combat.Stance;
                    button.tooltip="Use for "+Name(selected)+" now and on future manual turns.";
                }
                return;
            }
            string actor=selected;
            Text(stanceTray,Name(actor).ToUpperInvariant()+" · NEXT TURN","stance-caption");
            void Preference(CombatStance? choice)
            {
                var button=AddButton(stanceTray,choice?.ToString()??"Ask next",()=>{
                    if(!editingStance||InputBusy||partyAuto||actor!=selected||presentation!=s)return;
                    SetPreferredStance(actor,choice);
                    editingStance=false;
                    RefreshStanceControls(s);
                },"stance-option");
                button.name="prefer-"+(choice?.ToString()??"Ask");
                button.EnableInClassList("preferred",PreferredStance(actor)==choice);
            }
            Preference(CombatStance.Aggressive);
            Preference(CombatStance.Guarded);
            Preference(CombatStance.Focused);
            Preference(null);
        }

        private Button InitiativeSlot(string actor,bool enemy)
        {
            var slot=new Button {name="initiative-"+actor};
            slot.AddToClassList("initiative-slot");
            slot.clicked+=()=>{
                if(InputBusy||slot.parent!=timeline||initiativeSnapshot!=presentation
                    ||!CampfireTacticalWorld.CanDisplayActor(presentation,actor))return;
                ActorFocusRequested?.Invoke(actor);
            };
            slot.EnableInClassList("hostile",enemy);
            if(enemy){
                var face=CampfireHudArt.EnemyFace(actor);
                if(face!=null){
                    face.AddToClassList("initiative-face");slot.Add(face);
                }else{
                    var crest=new VisualElement {pickingMode=PickingMode.Ignore};
                    crest.AddToClassList("initiative-helm");crest.generateVisualContent+=DrawHelm;slot.Add(crest);
                }
                var number=Text(slot,Name(actor).Split(' ').Last(),"initiative-id");
                number.pickingMode=PickingMode.Ignore;
                number.EnableInClassList("numbered-portrait",face!=null);
            }else Portrait(slot,actor,"order-"+actor,"initiative-face").pickingMode=PickingMode.Ignore;
            var bar=Box(slot,"vitality","initiative-life");
            bar.pickingMode=PickingMode.Ignore;
            timeline.Add(slot);
            return slot;
        }

        private void UpdateTurnControls(Snapshot s)
        {
            RefreshStanceControls(s);
            bool modern=CampfireCompletionProfile.IsSelected(s);
            var encounter=s.Encounter;
            if(FrontlineImpactTarget!=null){
                initiativePending=FrontlineImpactTarget;
            }
            else initiativePending=null;
            initiativeSnapshot=modern&&encounter!=null?s:null;
            timeline.style.display=modern&&encounter!=null?DisplayStyle.Flex:DisplayStyle.None;
            if(!modern||encounter==null){timeline.Clear();return;}
            // Recheck disclosure on this snapshot. Keep visible actor buttons
            // attached through a rotation, including any current pointer state.
            // The click handler still requires a live slot and current sight.
            int visible=0;
            var order=encounter.Order;
            int start=0;
            while(start<order.Count&&order[start]!=encounter.CurrentActor)start++;
            for(int i=0;i<order.Count;i++){
                var actor=order[(start+i)%order.Count];
                if(!CampfireTacticalWorld.CanDisplayActor(s,actor))continue;
                var life=(actor==FrontlineImpactTarget||actor==InterposingActor?PendingVitals??s:s).Lives.Single(x=>x.ActorId==actor);
                bool enemy=CampfireSourceScenario.Enemies.Contains(actor);
                string key="initiative-"+actor;
                // An ordinary turn advance moves the former leader to the end.
                if(visible==0&&timeline.childCount>1&&timeline[1].name==key)timeline[0].BringToFront();
                int index=visible;
                while(index<timeline.childCount&&timeline[index].name!=key)index++;
                var slot=index<timeline.childCount?(Button)timeline[index]:InitiativeSlot(actor,enemy);
                if(index>visible)slot.PlaceBehind(timeline[visible]);
                visible++;
                slot.EnableInClassList("current",actor==encounter.CurrentActor);
                slot.EnableInClassList("responding",actor==responseActor);
                slot.EnableInClassList("fallen",life.Dead||life.Hp<=0);
                var bar=slot.Q<VisualElement>("vitality");
                bar.style.width=Length.Percent(Mathf.Clamp01((float)life.Hp/Mathf.Max(1,life.MaximumHp))*100f);
                var fallen=slot.Q<Label>(className:"initiative-out");
                if(life.Hp<=0||life.Dead){
                    if(fallen==null)Text(slot,"×","initiative-out").pickingMode=PickingMode.Ignore;
                }else fallen?.RemoveFromHierarchy();
                slot.tooltip=Name(actor)+"   "+life.Hp+" / "+life.MaximumHp+" HP"+
                    (actor==responseActor?"   Response":life.Dead?"   Fallen":life.Hp==0?"   Down":actor==encounter.CurrentActor?"   Acting":"")+"\nClick to focus";
            }
            while(timeline.childCount>visible)timeline.RemoveAt(timeline.childCount-1);
            MarkTimelineTarget();
        }

        private void MarkTimelineTarget()
        {
            if(timeline==null)return;
            string wanted=hoveredTarget==null?null:"initiative-"+hoveredTarget;
            for(int i=0;i<timeline.childCount;i++){
                var slot=timeline[i];
                slot.EnableInClassList("sighted",slot.name==wanted);
            }
        }

        // Original engraved helm crest. Number identifies the observed dwarf.
        private static void DrawHelm(MeshGenerationContext context)
        {
            var p=context.painter2D;
            void Facet(Color color, params float[] xy){
                p.fillColor=color;p.BeginPath();p.MoveTo(new Vector2(xy[0],xy[1]));
                for(int i=2;i<xy.Length;i+=2)p.LineTo(new Vector2(xy[i],xy[i+1]));
                p.ClosePath();p.Fill();
            }
            var light=new Color32(251,207,147,255);
            var deep=new Color32(162,80,48,255);
            var mid=new Color32(217,135,83,255);
            Facet(deep,2,14,4,6,13,1,22,6,24,14,13,11);
            Facet(mid,3,12,5,6,13,2,13,10);
            Facet(light,1,11,13,8,25,11,24,14,13,11,2,14);
            Facet(mid,2,14,6,15,10,20,10,25,3,20);
            Facet(deep,24,14,20,15,16,20,16,25,23,20);
            Facet(light,11,2,13,0,15,2,14,17,13,20,12,17);
            Facet(light,6,13,11,14,11,16,8,16);
            Facet(light,20,13,15,14,15,16,18,16);
        }

        private bool SoleIncapacitatedEnd(out Command ending)
        {
            ending=null;
            if(!CampfireCompletionProfile.IsSelected(presentation)||presentation.Encounter==null||
                presentation.Encounter.CurrentActor!=selected||!CampfireSourceScenario.Party.Contains(selected)||
                InputBusy||BattleFinished||!automaticEnemies.value||IsTargeting||responseActor!=null||
                CampfireSourceSession.HasPendingResponse(presentation)||CampfireSourceSession.NeedsOpeningDiscard(presentation)||
                panel.ClassListContains("menu-open")||failedAutoEnd==Revision||options.Count!=1||
                options[0].Actor!=selected||options[0].Kind!=CommandKind.EndRegularTurn)return false;
            var life=presentation.Lives.Single(x=>x.ActorId==selected);
            if(!life.Dead&&life.Hp>0)return false;
            ending=options[0];
            return true;
        }
        private float DelayForNextActor(Command command)
        {
            if(!CampfireCompletionProfile.IsSelected(presentation)||presentation.Encounter==null)return .9f;
            var actor=presentation.Encounter.CurrentActor;
            var life=presentation.Lives.Single(x=>x.ActorId==actor);
            if(command==null)return .9f;
            if(command.Kind==CommandKind.EndRegularTurn){
                // Empty initiative slots still pay the full native command, but
                // add no presentation hold. Keep hidden and live slots alike.
                if(CampfireTacticalWorld.CanDisplayActor(presentation,actor)&&(life.Dead||life.Hp==0))
                    return CampfireSourceScenario.Party.Contains(actor)?.48f:0;
                return .055f;
            }
            var ward=presentation.SourceWard;
            if(ward!=null&&ward.PendingRevision>0&&ward.PendingAttacker==actor){
                // Decline leaves the original strike to resolve on a later
                // command. Never add a second attack beat for the decision.
                if(!ward.ShieldPending&&command.Kind==CommandKind.DeclineShield)return .05f;
                if(partyAuto&&ward.ShieldPending&&command.Kind==CommandKind.AttackCreatureFeature
                    &&command.Actor==actor&&ward.PendingRevision==presentation.Revision)return .24f;
            }
            if(partyAuto&&(command.Kind==CommandKind.SelectMercyBeneficiaries
                ||command.Kind==CommandKind.DesignateOverwatch))return .32f;
            if(command.Kind==CommandKind.SelectCombatStance)return .025f;
            if(command.Kind==CommandKind.TacticalStep&&CampfireSourceScenario.Enemies.Contains(command.Actor)
                &&!CampfireSourceSession.HasPendingResponse(presentation)&&FrontlineImpactTarget==null)
                return .105f;
            if(command.Kind==CommandKind.BeginWorldStep||command.Kind==CommandKind.TacticalStep)return .23f;
            return .84f;
        }
    }
}
#endif
