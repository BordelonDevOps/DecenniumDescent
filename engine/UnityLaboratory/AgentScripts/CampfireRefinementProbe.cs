// External Editor Play Mode API probe. Root executes; no save-slot writes or mouse/standalone claim.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;

public static class CampfireRefinementProbe
{
    static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static FieldInfo VF(string name)=>typeof(CampfireAmbushView).GetField(name,F);
    static void Call(CampfireAmbushView view,string name,params object[] args)=>typeof(CampfireAmbushView).GetMethod(name,F).Invoke(view,args);
    static void Install(CampfireAmbushView view,CampfireSourceSession session,string actor)
    {
        view.CancelNavigation();VF("session").SetValue(view,session);VF("selected").SetValue(view,actor);Call(view,"Refresh",false);
        (VF("StateReplaced").GetValue(view) as Action<Snapshot>)?.Invoke(view.Snapshot);
    }
    static string Hash(byte[] bytes){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    static string Q(string value)
    {
        var b=new StringBuilder("\"");foreach(char c in value??"")switch(c){case '\\':b.Append("\\\\");break;case '"':b.Append("\\\"");break;case '\r':b.Append("\\r");break;case '\n':b.Append("\\n");break;case '\t':b.Append("\\t");break;default:if(c<32)b.Append("\\u"+((int)c).ToString("x4"));else b.Append(c);break;}return b.Append('"').ToString();
    }
    static async Task Frames(int count)
    {
        int start=Time.frameCount;DateTime deadline=DateTime.UtcNow.AddSeconds(8);
        while(Time.frameCount-start<count){if(DateTime.UtcNow>deadline)throw new TimeoutException("Frame pump stalled");await Task.Delay(25);}
    }
    static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
    static bool Inside(Rect inner,Rect outer)=>inner.width>0&&inner.height>0&&Finite(inner.x)&&Finite(inner.y)
        &&inner.xMin>=outer.xMin-1&&inner.yMin>=outer.yMin-1&&inner.xMax<=outer.xMax+1&&inner.yMax<=outer.yMax+1;
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
        var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        if(view==null||world?.Navigation==null||view.PreparationPlaybackActive||world.Navigation.Active)
            throw new InvalidOperationException("Idle actual View/World required; active player intent must be preserved");
        var navigation=world.Navigation;var root=view.GetComponent<UIDocument>().rootVisualElement;
        var panel=(VisualElement)VF("panel").GetValue(view);var auto=root.Q<Toggle>(className:"enemy-toggle");
        var original=(CampfireSourceSession)VF("session").GetValue(view);string originalActor=view.SelectedActor;
        bool originalAuto=auto.value,originalMenu=panel.ClassListContains("menu-open"),originalWorldEnabled=world.enabled;
        var codec=new SnapshotCodec();byte[] originalBytes=codec.Encode(view.Snapshot);
        var camera=(Camera)typeof(CampfireTacticalWorld).GetField("tacticalCamera",F).GetValue(world);
        Vector3 cameraPosition=camera.transform.position;Quaternion cameraRotation=camera.transform.rotation;float cameraSize=camera.orthographicSize;
        var cameraFields=new[]{"focus","displayedFocus","focusVelocity","yaw","displayedYaw","yawVelocity","zoom","displayedZoom","zoomVelocity","manualPan","wasManualPan"}
            .Select(name=>typeof(CampfireTacticalWorld).GetField(name,F)).ToDictionary(field=>field,field=>field.GetValue(world));
        string engine=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        string folder=Path.Combine(engine,"artifacts/campfire-approach/refinement-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));Directory.CreateDirectory(folder);
        var checks=new List<string>();var commands=new List<string>();var bounds=new List<string>();var resourceRows=new List<string>();
        string status="FAIL",error="",afterHash="";bool restored=false;
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);}
        byte[] Bytes()=>codec.Encode(view.Snapshot);
        Command[] Options()=>view.AvailableOptions.ToArray();
        try
        {
            auto.SetValueWithoutNotify(false);Call(view,"SetMenuVisible",false);
            Install(view,new CampfireSourceSession(approach:true),CampfireSourceRosterContent.Paladin);
            // Stop only the cosmetic World input/update loop while inspecting layout; no native clock is advanced.
            world.enabled=false;await Frames(3);
            var initial=Bytes();var path=new List<Vector2Int>();string hint;
            Check(!navigation.TryPreviewRoute(8,8,null,path,out hint)&&path.Count==0,"Secured-site preview refuses the distant hearth without native mutation");
            Check(initial.SequenceEqual(Bytes()),"Secured-site preview preserves exact native bytes and RNG");
            var begin=view.AvailableOptions.Single(c=>c.Kind==CommandKind.BeginCampfireApproach);
            long revision=view.Revision;view.Execute(begin);commands.Add(begin.Id+" | "+begin.Kind);
            Check(view.Revision==revision+1&&view.Snapshot.SourceApproach.Phase==CampfireApproachPhase.Approach,"Actual admitted BeginCampfireApproach commits once");
            var step=view.AvailableOptions.First(c=>c.Kind==CommandKind.BeginWorldStep&&c.Actor==view.SelectedActor);
            var actor=view.Snapshot.Actors.Single(a=>a.Id==view.SelectedActor);int x=actor.X+step.X,y=actor.Y+step.Y;
            var before=Bytes();var options=Options();uint random=view.Snapshot.RandomState;
            bool wasActive=navigation.Active;string priorStatus=navigation.Status;var priorCells=navigation.PlannedCells.ToArray();long steps=navigation.SubmittedSteps;
            Check(navigation.TryPreviewRoute(x,y,null,path,out hint)&&path.Count>0&&path.Last()==new Vector2Int(x,y),"Preview reaches an actual admitted first-step destination");
            Check(before.SequenceEqual(Bytes())&&view.Snapshot.RandomState==random&&Options().SequenceEqual(options),"Preview preserves exact snapshot, RNG and admitted options");
            Check(navigation.Active==wasActive&&navigation.Status==priorStatus&&navigation.PlannedCells.SequenceEqual(priorCells)&&navigation.SubmittedSteps==steps,"Preview preserves inactive route state");
            navigation.MoveToCell(x,y);Check(navigation.Active,"Actual route intent can be queued without a synchronous command");
            var queued=navigation.PlannedCells.ToArray();string queuedStatus=navigation.Status;
            Check(navigation.TryPreviewRoute(x,y,null,path,out hint),"Preview remains usable while another route intent is queued");
            Check(navigation.Active&&navigation.PlannedCells.SequenceEqual(queued)&&navigation.Status==queuedStatus&&navigation.SubmittedSteps==steps&&before.SequenceEqual(Bytes()),"Preview preserves active route, exact native bytes and submission count");
            view.CancelNavigation();Check(!navigation.Active&&before.SequenceEqual(Bytes()),"Cancelling unsubmitted preview route changes no native state");
            var hidden=view.Snapshot.Actors.First(a=>CampfireSourceScenario.Enemies.Contains(a.Id)&&!CampfireTacticalWorld.CanDisplayActor(view.Snapshot,a.Id));
            Check(!navigation.TryPreviewRoute(hidden.X,hidden.Y,hidden.Id,path,out hint)&&path.Count==0&&string.IsNullOrEmpty(hint),"Unknown enemy route preview returns no target path or identity hint");
            Check(before.SequenceEqual(Bytes()),"Hidden-enemy refusal changes no native state");
            await Frames(3);
            var cards=root.Query<Button>(className:"party-card").ToList();Check(cards.Count==4,"Four actual party HUD cards are present");
            for(int i=0;i<cards.Count;i++)
            {
                var card=cards[i];Check(card.resolvedStyle.display!=DisplayStyle.None&&card.resolvedStyle.visibility==Visibility.Visible&&Inside(card.worldBound,panel.worldBound),"Party card "+i+" is visible inside the current panel");
                bounds.Add("party "+i+" "+card.worldBound);
                for(int j=0;j<i;j++)Check(!card.worldBound.Overlaps(cards[j].worldBound),"Party cards "+j+" and "+i+" do not overlap");
            }
            foreach(string partyActor in CampfireSourceScenario.Party)
            {
                view.SelectActor(partyActor);await Frames(3);
                var currentResources=root.Q<VisualElement>("current-resources");var classResources=root.Q<VisualElement>("class-resources");
                Check(currentResources!=null&&classResources!=null,partyActor+" has separate current and class resource rows");
                Check(currentResources.Query<Label>(className:"resource").ToList().Count==3,partyActor+" exposes all three Action/Bonus/Reaction badges");
                foreach(var resources in new[]{currentResources,classResources})
                {
                    var children=resources.Children().Where(e=>e.resolvedStyle.display!=DisplayStyle.None&&e.resolvedStyle.visibility==Visibility.Visible&&e.worldBound.width>0&&e.worldBound.height>0).ToArray();
                    if(children.Length==0)continue; // An actor with no class resource has an intentionally empty second row.
                    Check(Inside(resources.worldBound,panel.worldBound),partyActor+" "+resources.name+" fits within the current panel");
                    bounds.Add(partyActor+" "+resources.name+" "+resources.worldBound);
                    for(int i=0;i<children.Length;i++)
                    {
                        Check(Inside(children[i].worldBound,resources.worldBound),partyActor+" "+resources.name+" child "+i+" fits its container");
                        for(int j=0;j<i;j++)Check(!children[i].worldBound.Overlaps(children[j].worldBound),partyActor+" "+resources.name+" children "+j+" and "+i+" do not overlap");
                    }
                    var labels=resources.Query<TextElement>().ToList().Where(e=>e.resolvedStyle.display!=DisplayStyle.None&&e.resolvedStyle.visibility==Visibility.Visible&&!string.IsNullOrWhiteSpace(e.text)).ToArray();
                    for(int i=0;i<labels.Length;i++)
                    {
                        var resource=labels[i];var measured=resource.MeasureTextSize(resource.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                        resourceRows.Add("{\"actor\":"+Q(partyActor)+",\"row\":"+Q(resources.name)+",\"name\":"+Q(resource.name)+",\"classes\":"+Q(string.Join(" ",resource.GetClasses()))+",\"text\":"+Q(resource.text)+",\"worldBounds\":"+Q(resource.worldBound.ToString())+",\"contentBounds\":"+Q(resource.contentRect.ToString())+",\"measuredText\":"+Q(measured.ToString())+",\"fontSize\":"+resource.resolvedStyle.fontSize.ToString("R",CultureInfo.InvariantCulture)+"}");
                        Check(Inside(resource.worldBound,resources.worldBound)&&resource.resolvedStyle.fontSize>=11,partyActor+" resource text is visible at readable size: "+resource.text);
                        Check(resource.contentRect.width+1>=measured.x&&resource.contentRect.height+1>=measured.y,partyActor+" resource text fits without clipping: "+resource.text);
                        for(int j=0;j<i;j++)Check(!resource.worldBound.Overlaps(labels[j].worldBound),partyActor+" "+resources.name+" text "+j+" and "+i+" do not overlap");
                    }
                }
                if(classResources.worldBound.width>0)Check(!currentResources.worldBound.Overlaps(classResources.worldBound),partyActor+" current/class resource rows do not overlap vertically");
                Check(before.SequenceEqual(Bytes()),partyActor+" resource inspection changes no native bytes");
            }
            var label=root.Q<Label>("world-pointer-hint");Check(label!=null&&label.pickingMode==PickingMode.Ignore,"Cursor hint does not intercept pointer picking");
            foreach(var point in new[]{Vector2.zero,new Vector2(Screen.width-1,0),new Vector2(0,Screen.height-1),new Vector2(Screen.width-1,Screen.height-1)})
            {
                view.SetWorldPointerHint("Move to position · 1 step\nClick to move · stops at movement limit",point);await Frames(2);
                // Reposition using the now-laid-out height, as the actual per-frame hover producer does.
                view.SetWorldPointerHint(label.text,point);await Frames(2);
                Check(label.resolvedStyle.display==DisplayStyle.Flex&&Inside(label.worldBound,panel.worldBound),"Cursor hint is clamped within current panel at "+point);
                if(panel.worldBound.width>=1000)Check(label.worldBound.width>=240,"Cursor hint actual width is at least 240 on a panel at least 1000 wide at "+point);
                bounds.Add("hint "+point+" "+label.worldBound);
            }
            view.CancelNavigation();Check(label.resolvedStyle.display==DisplayStyle.None,"Cancel clears the cursor hint");
            view.SetWorldPointerHint("Presentation only",new Vector2(Screen.width/2,Screen.height/2));view.SelectActor(CampfireSourceRosterContent.Cleric);
            Check(label.resolvedStyle.display==DisplayStyle.None,"Party selection clears the cursor hint");
            var focusBytes=Bytes();view.RequestActorFocus(view.SelectedActor);world.FocusSelectedActor();
            Check(focusBytes.SequenceEqual(Bytes()),"Explicit portrait and World focus do not mutate native state");
            Check(camera.orthographic&&camera.orthographicSize>0&&Finite(camera.orthographicSize),"Current camera has finite orthographic framing");
            Check(before.SequenceEqual(Bytes())&&view.Snapshot.RandomState==random,"All layout, hint, focus and preview checks preserve post-declaration native bytes/RNG");
            afterHash=Hash(Bytes());status="PASS";
        }
        catch(Exception ex){error=ex.ToString();}
        finally
        {
            try
            {
                view.CancelNavigation();Install(view,original,originalActor);Call(view,"SetMenuVisible",originalMenu);auto.SetValueWithoutNotify(originalAuto);world.enabled=originalWorldEnabled;
                foreach(var row in cameraFields)row.Key.SetValue(world,row.Value);
                camera.transform.SetPositionAndRotation(cameraPosition,cameraRotation);camera.orthographicSize=cameraSize;
                restored=ReferenceEquals(VF("session").GetValue(view),original)&&originalBytes.SequenceEqual(Bytes())&&view.SelectedActor==originalActor&&auto.value==originalAuto&&panel.ClassListContains("menu-open")==originalMenu;
                if(!restored)throw new InvalidOperationException("Original session/presentation controls not restored");
            }
            catch(Exception ex){status="FAIL";error+=" | Restore: "+ex;}
            var sources=new[]{"UnityLaboratory/AgentScripts/CampfireRefinementProbe.cs","com.decennium.foundation/Laboratory/Unity/CampfirePointAndClick.cs","com.decennium.foundation/Laboratory/Unity/CampfireAbilityTargeting.cs","com.decennium.foundation/Laboratory/Unity/CampfireHudLayout.cs","com.decennium.foundation/Laboratory/Unity/CampfireAmbushView.cs","com.decennium.foundation/Laboratory/Unity/CampfireAmbush.uss","com.decennium.foundation/Laboratory/Unity/CampfireTacticalWorld.cs","com.decennium.foundation/Laboratory/Unity/CampfireWaystationPresentation.cs"};
            string json="{\"status\":"+Q(status)+",\"scope\":"+Q("Editor Play Mode API probe only. One actual source133 approach declaration; previews do not execute movement. Reflected session installation and cosmetic World-update suspension isolate input/layout checks. No owner save-slot writes, mouse, standalone, full route or combat claim.")+",\"checkCount\":"+checks.Count+",\"commandCount\":"+commands.Count+",\"restored\":"+(restored?"true":"false")+",\"screen\":"+Q(Screen.width+"x"+Screen.height)+",\"panelBounds\":"+Q(panel.worldBound.ToString())+",\"originalSHA256\":"+Q(Hash(originalBytes))+",\"postDeclarationSHA256\":"+Q(afterHash)+",\"checks\":["+string.Join(",",checks.Select(Q))+"],\"commands\":["+string.Join(",",commands.Select(Q))+"],\"bounds\":["+string.Join(",",bounds.Select(Q))+"],\"sourceHashes\":["+string.Join(",",sources.Select(p=>"{\"path\":"+Q(p)+",\"sha256\":"+Q(Hash(File.ReadAllBytes(Path.Combine(engine,p))))+"}"))+"],\"error\":"+Q(error)+"}";
            json=json.Substring(0,json.Length-1)+",\"resourceRows\":["+string.Join(",",resourceRows)+"]}";
            File.WriteAllText(Path.Combine(folder,"report.json"),json);
        }
        if(status!="PASS")throw new InvalidOperationException(folder+" | "+error);
        return folder+" | PASS "+checks.Count+" checks / "+commands.Count+" actual View command";
    }
}
