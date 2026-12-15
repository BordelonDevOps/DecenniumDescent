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
        internal void RevealImpact(string actor)
        {
            if(panel==null||BattleFinished)return;
            if(hoveredTarget==actor)HoverTarget(actor);
            if(initiativePending!=null){UpdateTurnControls(presentation);initiativePending=null;}
        }
        private string initiativePending;
        internal Snapshot PendingVitals {get;set;}
        private long failedAutoEnd = -1;

        private void BuildTurnControls(VisualElement menu)
        {
            followAction=new Toggle("Follow combat") {value=FollowAction};
            followAction.AddToClassList("enemy-toggle");menu.Add(followAction);
            timeline=Box(panel,"turn-order","initiative");
            timeline.pickingMode=PickingMode.Ignore;
            stanceTray=Box(panel,"stance-tray","stance-tray");
        }

        private void UpdateTurnControls(Snapshot s)
        {
            stanceTray.Clear();
            bool modern=CampfireCompletionProfile.IsSelected(s);
            bool choose=modern&&responseActor==null&&options.Any(x=>x.Kind==CommandKind.SelectCombatStance);
            stanceTray.style.display=choose?DisplayStyle.Flex:DisplayStyle.None;
            panel.EnableInClassList("has-stance",choose);
            if(choose){
                Text(stanceTray,"STANCE","stance-caption");
                foreach(var option in options.Where(x=>x.Kind==CommandKind.SelectCombatStance)){
                    var button=AddButton(stanceTray,CommandLabel(option,s),()=>Execute(option),"stance-option");
                    button.name="stance-"+option.Combat.Stance;
                }
            }
            var encounter=s.Encounter;
            if(FrontlineImpactTarget!=null){
                initiativePending=FrontlineImpactTarget;
            }
            else initiativePending=null;
            timeline.Clear();
            timeline.style.display=modern&&encounter!=null?DisplayStyle.Flex:DisplayStyle.None;
            if(!modern||encounter==null)return;
            // Rotate only the current authoritative order. Omit unknown identities and
            // slots altogether. Each new decision rebuilds this projection.
            var order=encounter.Order;
            int start=0;
            while(start<order.Count&&order[start]!=encounter.CurrentActor)start++;
            for(int i=0;i<order.Count;i++){
                var actor=order[(start+i)%order.Count];
                if(!CampfireTacticalWorld.CanDisplayActor(s,actor))continue;
                var life=(actor==FrontlineImpactTarget?PendingVitals??s:s).Lives.Single(x=>x.ActorId==actor);
                bool enemy=CampfireSourceScenario.Enemies.Contains(actor);
                var slot=AddButton(timeline,"",()=>{
                    if(InputBusy||presentation!=s||!CampfireTacticalWorld.CanDisplayActor(s,actor))return;
                    ActorFocusRequested?.Invoke(actor);
                },"initiative-slot");
                slot.name="initiative-"+actor;
                slot.EnableInClassList("hostile",enemy);
                slot.EnableInClassList("current",actor==encounter.CurrentActor);
                slot.EnableInClassList("responding",actor==responseActor);
                slot.EnableInClassList("fallen",life.Dead||life.Hp<=0);
                if(enemy){
                    var crest=new VisualElement {pickingMode=PickingMode.Ignore};
                    crest.AddToClassList("initiative-helm");crest.generateVisualContent+=DrawHelm;slot.Add(crest);
                    Text(slot,Name(actor).Split(' ').Last(),"initiative-id").pickingMode=PickingMode.Ignore;
                }else Portrait(slot,actor,"order-"+actor,"initiative-face").pickingMode=PickingMode.Ignore;
                var bar=Box(slot,"vitality","initiative-life");
                bar.pickingMode=PickingMode.Ignore;
                bar.style.width=Length.Percent(Mathf.Clamp01((float)life.Hp/Mathf.Max(1,life.MaximumHp))*100f);
                if(life.Hp<=0||life.Dead)Text(slot,"×","initiative-out").pickingMode=PickingMode.Ignore;
                slot.tooltip=Name(actor)+"   "+life.Hp+" / "+life.MaximumHp+" HP"+
                    (actor==responseActor?"   Response":life.Dead?"   Fallen":life.Hp==0?"   Down":actor==encounter.CurrentActor?"   Acting":"")+"\nClick to focus";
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
                if(!CampfireTacticalWorld.CanDisplayActor(presentation,actor))return .34f;
                if(life.Dead||life.Hp==0)return CampfireSourceScenario.Party.Contains(actor)?.48f:.065f;
                return .28f;
            }
            if(command.Kind==CommandKind.BeginWorldStep||command.Kind==CommandKind.TacticalStep||command.Kind==CommandKind.SelectCombatStance)return .23f;
            return .84f;
        }
    }
}
#endif
