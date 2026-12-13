// Narrow external Play Mode check using actual source133 commands in a temporary session.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UIElements;
public static class CampfireCancellationWordingProbe
{
    static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static FieldInfo Field(string name)=>typeof(CampfireAmbushView).GetField(name,F);
    static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
    static void Install(CampfireAmbushView v,CampfireSourceSession session,string actor){v.CancelNavigation();Field("session").SetValue(v,session);Field("selected").SetValue(v,actor);typeof(CampfireAmbushView).GetMethod("Refresh",F).Invoke(v,new object[]{false});(Field("StateReplaced").GetValue(v) as Action<Snapshot>)?.Invoke(v.Snapshot);}
    static async Task Frames(){int start=Time.frameCount;var end=DateTime.UtcNow.AddSeconds(8);while(Time.frameCount-start<3){if(DateTime.UtcNow>end)throw new TimeoutException("Frame pump stalled");await Task.Delay(20);}}
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();var navigation=world.Navigation;
        if(view.PreparationPlaybackActive||navigation.Active||view.IsTargeting)throw new InvalidOperationException("Idle presentation required; owner session was not changed");
        var original=(CampfireSourceSession)Field("session").GetValue(view);string selected=view.SelectedActor;var codec=new SnapshotCodec();byte[] owner=codec.Encode(view.Snapshot);
        bool inputEnabled=world.enabled,routeEnabled=navigation.enabled;var root=view.GetComponent<UIDocument>().rootVisualElement;var automatic=root.Q<Toggle>(className:"enemy-toggle");bool auto=automatic.value;
        var previous=Field("previousTurn").GetValue(view);var next=Field("nextEnemy").GetValue(view);string oldFeedback=((Label)Field("feedback").GetValue(view)).text;
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-fresh-fight/cancellation-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")));Directory.CreateDirectory(dir);
        var checks=new List<string>();var rows=new List<object>();string status="FAIL",error=null;bool restored=false;int nativeCommands=0;
        Action<bool,string> Check=(ok,label)=>{if(!ok)throw new InvalidOperationException(label);checks.Add(label);};
        try {
            automatic.SetValueWithoutNotify(false);world.enabled=false;navigation.enabled=false;
            Install(view,new CampfireSourceSession(approach:true),CampfireSourceRosterContent.Paladin);await Frames();
            var step=view.AvailableOptions.First(c=>c.Kind==CommandKind.BeginWorldStep);var actor=view.Snapshot.Actors.Single(a=>a.Id==view.SelectedActor);
            int x=actor.X+step.X,y=actor.Y+step.Y;Check(x>=0&&y>=0&&CampfireApproachProfile.SupportsAnchor(view.Snapshot,x,y),"Native relative step resolves to a supported destination");
            byte[] queued=codec.Encode(view.Snapshot);navigation.MoveToCell(x,y);
            Check(navigation.Active&&!view.Snapshot.WorldTraversals.Any(t=>t.ActorId==view.SelectedActor),"Route is queued without a native traversal");
            view.CancelNavigation();
            Check(!navigation.Active&&navigation.Status=="Route canceled.","Queued cancellation reports only the canceled route");
            Check(queued.SequenceEqual(codec.Encode(view.Snapshot)),"Queued cancellation leaves native bytes unchanged");
            rows.Add(new {caseName="queued",text=navigation.Status,beforeSHA256=Hash(queued),afterSHA256=Hash(codec.Encode(view.Snapshot))});

            long revision=view.Revision;step=view.AvailableOptions.First(c=>c.Kind==CommandKind.BeginWorldStep);view.ExecuteRouteStep(step);nativeCommands++;
            Check(view.Revision==revision+1,"One real BeginWorldStep commits in the temporary session");
            var edge=view.Snapshot.WorldTraversals.Single(t=>t.ActorId==view.SelectedActor);byte[] underway=codec.Encode(view.Snapshot);
            navigation.MoveToCell(edge.ToX,edge.ToY);Check(navigation.Active,"Existing native traversal can have a remaining presentation route");
            view.CancelNavigation();
            Check(!navigation.Active&&navigation.Status=="Route stopped. The current step remains unfinished.","Started native step receives unfinished-step wording");
            Check(underway.SequenceEqual(codec.Encode(view.Snapshot)),"Canceling presentation does not finish, suspend or refund the real native step");
            rows.Add(new {caseName="native-step",text=navigation.Status,edgeStatus=edge.Status.ToString(),distanceFeet=edge.DistanceFeet.ToString(),beforeSHA256=Hash(underway),afterSHA256=Hash(codec.Encode(view.Snapshot))});
            var suspend=view.AvailableOptions.FirstOrDefault(c=>c.Kind==CommandKind.SuspendWorldStep);
            if(suspend!=null){
                revision=view.Revision;view.Execute(suspend);nativeCommands++;Check(view.Revision==revision+1,"Real SuspendWorldStep commits when actually admitted");
                edge=view.Snapshot.WorldTraversals.Single(t=>t.ActorId==view.SelectedActor);Check(edge.Status==WorldTraversalStatus.Suspended,"Native step is actually suspended");
                byte[] paused=codec.Encode(view.Snapshot);navigation.MoveToCell(edge.ToX,edge.ToY);Check(navigation.Active,"Suspended native step can be inspected with a remaining route");view.CancelNavigation();
                Check(navigation.Status=="Route stopped. The current step remains unfinished.","Suspended step remains truthfully unfinished");Check(paused.SequenceEqual(codec.Encode(view.Snapshot)),"Suspended cancellation preserves exact native state");
                rows.Add(new {caseName="suspended-step",text=navigation.Status,beforeSHA256=Hash(paused),afterSHA256=Hash(codec.Encode(view.Snapshot))});
            }
            status="PASS";
        }catch(Exception e){error=e.ToString();}
        finally {
            navigation.Cancel();Install(view,original,selected);Field("previousTurn").SetValue(view,previous);Field("nextEnemy").SetValue(view,next);world.enabled=inputEnabled;navigation.enabled=routeEnabled;view.SetPresentationHint(oldFeedback);await Frames();
            restored=owner.SequenceEqual(codec.Encode(view.Snapshot))&&ReferenceEquals(Field("session").GetValue(view),original)&&view.SelectedActor==selected;if(!restored)status="FAIL";
            string source=Path.GetFullPath(Path.Combine(Application.dataPath,"../../com.decennium.foundation/Laboratory/Unity/CampfirePointAndClick.cs"));
            File.WriteAllText(Path.Combine(dir,"report.json"),JsonConvert.SerializeObject(new {status,error,scope="View API validation of queued route versus actual native moving/suspended step. Temporary source133 session uses genuine admitted commands; no fabricated snapshot or owner save write. Owner session reference, native bytes, selection and input settings restored. Pending tactical-response wording is source-inspected, not claimed exercised by this probe.",nativeCommands,restored,ownerBeforeSHA256=Hash(owner),ownerAfterSHA256=Hash(codec.Encode(view.Snapshot)),sourceSHA256=Hash(File.ReadAllBytes(source)),checkCount=checks.Count,checks,rows},Formatting.Indented));
            automatic.SetValueWithoutNotify(auto);
        }
        if(status!="PASS")throw new InvalidOperationException(dir+" | "+error);return dir+" | PASS "+checks.Count+" checks";
    }
}
