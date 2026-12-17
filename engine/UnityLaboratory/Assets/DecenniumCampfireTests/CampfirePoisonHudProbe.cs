// -batchmode -quit -executeMethod CampfirePoisonHudProbe.Verify
// Edit Mode only. Exercise actual UI Toolkit callbacks in fresh, isolated documents.
// Physical pointer input, rendering and wall-clock animation timing are outside this check.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;

public static class CampfirePoisonHudProbe
{
    const string Thief=CampfireSourceRosterContent.Thief;
    const string Weapon=Thief+".shortsword.1";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly MethodInfo InvokeClick=typeof(Clickable).GetMethod("Invoke",Private|BindingFlags.Public,
        null,new[]{typeof(EventBase)},null);

    public static void Verify()
    {
        if(Application.isPlaying)throw new InvalidOperationException("Edit Mode only.");
        string path=Path.GetFullPath("../artifacts/campfire-poison-ui/HUD_POISON.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using(var report=new StreamWriter(path,false){AutoFlush=true}){
            try {
                Check(report,"Bloodleech");
                Check(report,"Crippler",cancel:true);
                Check(report,"Venombite");
                Check(report,"Bloodleech",gear:true);
                Check(report,"Skip");
                Check(report,"Keep");
            } catch(Exception ex){report.WriteLine("FAIL "+ex);throw;}
        }
        Debug.Log(path);
    }

    static void Check(TextWriter report,string route,bool cancel=false,bool gear=false)
    {
        string name=route+(cancel?" with interruption and retry":gear?" with gear":"");
        var host=new GameObject("Transient poison check"){hideFlags=HideFlags.HideAndDontSave};
        var settings=ScriptableObject.CreateInstance<PanelSettings>();
        var doc=host.AddComponent<UIDocument>();
        doc.panelSettings=settings;
        var view=host.AddComponent<CampfireAmbushView>();
        FieldInfo Field(string id)=>typeof(CampfireAmbushView).GetField(id,Private);
        T Value<T>(string id)=>(T)Field(id).GetValue(view);
        void Call(string id,params object[] args)=>typeof(CampfireAmbushView).GetMethod(id,Private).Invoke(view,args);
        void Require(bool ok,string label){
            if(!ok)throw new InvalidOperationException(name+" r"+view.Revision+" "+label+" / "+Value<Label>("feedback")?.text);
        }
        void Pass(string label)=>report.WriteLine("PASS "+name+" r"+view.Revision+" "+label);
        void Settle(long prior,bool commit=true){
            var job=Value<Task>("pendingCommand");
            if(job!=null){
                Require(job.Wait(TimeSpan.FromSeconds(60)),"worker timeout");
                Call("Update");
            }
            Require(!view.InputBusy&&view.Revision==prior+(commit?1:0),"unexpected submission count at r"+prior);
        }
        void Press(string id,bool commit=true,string area=null){
            var root=area==null?doc.rootVisualElement:Value<VisualElement>(area);
            var button=area==null?root.Q<Button>(id):root.Query<Button>().ToList().SingleOrDefault(b=>b.text==id);
            Require(button!=null&&button.panel!=null&&button.enabledInHierarchy,"missing or disabled "+id);
            for(VisualElement e=button;e!=null;e=e.parent)
                Require(e.style.display!=DisplayStyle.None,"hidden "+id);
            long prior=view.Revision;
            // Invoke the registered callback once without dependence on an Editor focus/event pump.
            using(var evt=NavigationSubmitEvent.GetPooled()){
                evt.target=button;
                InvokeClick.Invoke(button.clickable,new object[]{evt});
            }
            Settle(prior,commit);
        }
        void Enter(bool commit=true)=>Press("Enter\ncampsite",commit,"endTurn");
        void Tick(bool commit=true){
            long prior=view.Revision;
            Field("partyReady").SetValue(view,0f);
            Field("nextEnemy").SetValue(view,0f);
            Call("TickParty");
            Settle(prior,commit);
        }
        void FinishActivity(){
            var pending=view.Snapshot.SourceApproach.PendingActivity;
            Require(pending!=null&&view.PreparationPlaybackActive,"missing actual pending activity");
            var advance=view.AvailableOptions.Single(c=>c.Kind==CommandKind.AdvanceClock&&c.Actor==pending.Command.Actor);
            long prior=view.Revision;
            Call("ExecuteFromHud",advance,null);
            Settle(prior);
            var result=view.Snapshot.SourceApproach.Activities.Single(a=>a.Command.Id==pending.Command.Id);
            Require(result.Status==SourceApproachActivityStatus.Completed&&view.Snapshot.RuleClock==pending.DueAt,
                "activity failed to settle on the native boundary");
        }
        try {
            // This retained regression explicitly exercises the five-shot shield loadout.
            Field("session").SetValue(view,new CampfireSourceSession(approach:true,finish:true));
            Call("Initialize");
            var tray=Value<VisualElement>("poisonTray");
            Require(view.Revision==0&&tray.Q<Button>("poison-begin")!=null&&!view.CanIssueWorldIntent,"initial Watch choice");
            if(route=="Skip"){
                Press("poison-skip",false);
                Require(tray.style.display==DisplayStyle.None&&view.Snapshot.RuleClock==default(RuleTime),"skip spent time");
                Enter();
                Require(view.Snapshot.SourceApproach.Phase==CampfireApproachPhase.Approach&&view.Snapshot.SourcePoison.Doses.Count==0
                    &&view.Snapshot.SourcePoison.Attempts.Count==0,"skip must enter without doses or preparation");
                Pass("skip left the initial clock unchanged and allowed manual entry without doses");
                return;
            }
            bool direct=route=="Venombite";
            if(direct)Require(view.SelectedActor!=Thief,"fresh selection");
            else {
                Enter(false);
                Press("Wait for next action",false,"approachButtons");
                Require(view.Snapshot.RuleClock==default(RuleTime)&&view.Snapshot.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation
                    &&tray.Q<Button>("poison-skip")!=null,"opening choice bypass");
                Pass("blocked premature entry and clock advance");
            }
            Press("poison-begin");
            Require(view.SelectedActor==Thief&&view.Snapshot.SourcePoison.Active!=null&&!view.CanIssueWorldIntent,"Watch did not start");
            if(direct)Pass("started directly from the default party selection");
            if(cancel){
                Press("poison-interrupt");
                Require(view.Snapshot.SourcePoison.Attempts.Single().Status==RestIntervalStatus.Interrupted
                    &&view.Snapshot.SourcePoison.Doses.Count==0&&!view.Snapshot.SourcePoison.SuppliesConsumed,"interrupted Watch");
                Pass("interruption kept supplies and created no doses");
                Press("poison-begin");
            }
            Press("poison-finish");
            Require(view.Snapshot.RuleClock==new RuleTime(28800)&&view.Snapshot.SourcePoison.Doses.Count==3
                &&view.Snapshot.SourcePoison.SuppliesConsumed&&tray.Q<Button>("poison-wait")!=null,"Watch completion or wait");
            Enter(false);
            Pass("completed Watch and protected the unchosen doses");
            if(route=="Keep"){
                Press("poison-keep",false);
                Enter();
                Require(view.Snapshot.SourceApproach.Phase==CampfireApproachPhase.Approach&&view.Snapshot.SourcePoison.Doses.Count==3
                    &&view.Snapshot.SourcePoison.Coatings.Count==0,"kept doses changed during entry");
                Press("open-poisons",false);
                Require(tray.Q<Button>("poison-wait")!=null,"kept doses unavailable on approach");
                Pass("kept all three doses and reopened the picker after entry");
                return;
            }
            if(gear){
                Press("party-switch",false);
                Press("Set down shield & load",false,"partySetup");
                for(int i=0;i<16&&tray.Q<Button>("poison-wait")==null;i++){
                    if(view.Snapshot.SourceApproach.PendingActivity!=null)FinishActivity();
                    else Tick(CampfirePartyGuide.PreparationActor(view.Snapshot,true)!=null);
                }
                Require(view.AutoPartyEnabled&&view.Snapshot.RepeatingCrossbows.Any(w=>w.LoadedBoltLots.Count==5)
                    &&view.SelectedActor==Thief&&view.Snapshot.SourcePoison.Coatings.Count==0,"gear did not return the dose choice");
                Tick(false);
                Pass("opted-in gear loaded five bolts and left the dose choice to the player");
            }
            Press("poison-wait");
            var doses=view.Snapshot.SourcePoison.Doses;
            string Key(string recipe)=>"coat-"+recipe+"-"+Weapon;
            Require(doses.All(d=>tray.Q<Button>(Key(d.RecipeId))!=null),"missing distinct coating buttons");
            var dose=doses.Single(d=>d.RecipeId=="poison."+route.ToLowerInvariant());
            Press(Key(dose.RecipeId));
            if(cancel){
                Press("Cancel preparation",true,"approachButtons");
                Require(view.Snapshot.SourceApproach.Activities.Last().Status==SourceApproachActivityStatus.Cancelled
                    &&!view.Snapshot.BonusActions.Single(a=>a.ActorId==Thief).Available&&view.Snapshot.SourcePoison.Coatings.Count==0,
                    "coating cancellation or Bonus Action refund");
                Press("poison-wait");
                Press(Key(dose.RecipeId));
                Pass("cancelled without refunding the Bonus Action and retried the same retained dose");
            }
            var work=view.Snapshot.SourceApproach.PendingActivity;
            Require(work?.Command.PoisonApply?.DoseId==dose.Id&&work.BonusActionPaid&&!work.ActionPaid
                &&work.DueAt==work.StartedAt.AddSeconds(6)&&!view.Snapshot.BonusActions.Single(a=>a.ActorId==Thief).Available,
                "wrong six-second paid coating request");
            FinishActivity();
            var coat=view.Snapshot.SourcePoison.Coatings.Single();
            var status=Value<Label>("poisonStatus");
            Require(coat.Present&&coat.DoseId==dose.Id&&coat.WeaponId==Weapon&&status.text.Contains(route)
                &&status.text.Contains("60s")&&status.text.Contains("2 attempts"),"wrong coating or HUD status");
            Pass("selected dose applied to the shortsword after six seconds");
            if(direct){
                Press("open-poisons",false);
                Require(tray.Q<Button>("poison-wait")==null,"wasting time on an already coated weapon");
                Press("poison-keep",false);
                Pass("reviewed the remaining doses without proposing a redundant wait");
            }
            Enter();
            if(gear)Tick();else Press("Hide",true,"approachButtons");
            Require(view.Snapshot.SourceApproach.PendingActivity?.Command.Kind==CommandKind.Hide,"Hide was not started");
            FinishActivity();
            Require(view.CanIssueWorldIntent&&status.text.Contains("54s"),"movement or countdown after Hide");
            var step=view.AvailableOptions.Single(c=>c.Kind==CommandKind.BeginWorldStep&&c.X==1&&c.Y==0);
            long old=view.Revision;
            view.ExecuteRouteStep(step,()=>{});
            Settle(old);
            Press("Finish current step",true,"approachButtons");
            var s=view.Snapshot;
            var thief=s.Actors.Single(a=>a.Id==Thief);
            Require(s.Encounter==null&&s.SourceApproach.Phase==CampfireApproachPhase.Approach&&thief.X==5&&thief.Y==2
                &&s.SourcePoison.Coatings.Single().Present&&s.SourcePoison.AttackAttempts.Count==0&&status.text.Contains("53s"),
                "step should complete before combat with the coating intact");
            Pass("entered, attempted Hide and walked east before combat with 53s and two attempts left");
        }finally{
            var runtime=Value<PanelSettings>("runtimePanelSettings");
            Field("runtimePanelSettings").SetValue(view,null);
            UnityEngine.Object.DestroyImmediate(host);
            if(runtime!=null)UnityEngine.Object.DestroyImmediate(runtime);
            UnityEngine.Object.DestroyImmediate(settings);
        }
    }
}
