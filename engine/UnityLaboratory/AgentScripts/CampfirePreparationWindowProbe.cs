// External arranged-UI probe: no native commands, saved-state install or owner save writes.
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
public static class CampfirePreparationWindowProbe
{
    static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
    static async Task Frames(){int start=Time.frameCount;var until=DateTime.UtcNow.AddSeconds(10);while(Time.frameCount-start<5){if(DateTime.UtcNow>until)throw new TimeoutException("Frame pump stalled");await Task.Delay(20);}}
    static void Invoke(CampfireAmbushView v,string name)=>typeof(CampfireAmbushView).GetMethod(name,F).Invoke(v,null);
    static string Row(VisualElement root,string key)=>root.Q("preparation-equipment-"+key)?.Q<Label>(className:"preparation-equipment-value")?.text;
    static string ProfileName(string value)=>value.Split('.').Last().Replace('-',' ');
    static bool Has(string text,string fragment)=>text!=null&&text.IndexOf(fragment,StringComparison.OrdinalIgnoreCase)>=0;
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        if(v==null||world==null||!v.IsPreparing||v.PreparationPlaybackActive||v.IsTargeting||world.Navigation.Active||v.Snapshot.SourceApproach.PendingActivity!=null)
            throw new InvalidOperationException("Idle source133 preparation required; owner state was not changed");
        var root=v.GetComponent<UIDocument>().rootVisualElement;var hud=root.Q("campfire-hud");var context=root.Q("campfire-actions");
        if(context.resolvedStyle.display!=DisplayStyle.None)throw new InvalidOperationException("Close the existing context window before this presentation-only probe");
        string actor=v.SelectedActor;bool enabled=world.enabled;var oldWidth=hud.style.width;var oldRight=hud.style.right;var oldHeight=hud.style.height;var oldBottom=hud.style.bottom;
        var codec=new SnapshotCodec();byte[] before=codec.Encode(v.Snapshot);var checks=new List<string>();var rows=new List<object>();var images=new List<string>();
        string status="FAIL",error=null;bool restored=false;string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-close-camera/preparation-window-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")));Directory.CreateDirectory(dir);
        Action<bool,string> Check=(ok,label)=>{if(!ok)throw new InvalidOperationException(label);checks.Add(label);};
        try {
            world.enabled=false;
            v.SelectActor(CampfireSourceRosterContent.Paladin);
            v.ShowAbilityActions(CommandKind.AttackMeleeWeapon);
            Check(v.IsTargeting,"Existing melee readiness can arm a target without a native command");
            Invoke(v,"ShowPreparationChoices");
            Check(!v.IsTargeting&&!v.HasAim&&!world.Navigation.Active,"Opening preparation clears the armed ability and stale route");
            Invoke(v,"HideContext");
            var step=v.AvailableOptions.FirstOrDefault(c=>c.Kind==CommandKind.BeginWorldStep);
            Check(step!=null,"Existing preparation state offers an actual movement destination");
            var movingBody=v.Snapshot.Actors.Single(x=>x.Id==v.SelectedActor);
            int destinationX=movingBody.X+step.X,destinationY=movingBody.Y+step.Y;
            Check(destinationX>=0&&destinationY>=0&&CampfireApproachProfile.SupportsAnchor(v.Snapshot,destinationX,destinationY),"Native relative step resolves to a supported nonnegative destination");
            world.Navigation.MoveToCell(destinationX,destinationY);
            Check(world.Navigation.Active,"Existing admitted destination queues presentation route before a frame advances");
            Invoke(v,"ShowPreparationChoices");
            Check(!world.Navigation.Active&&!v.IsTargeting,"Opening preparation cancels the queued route before any command submits");
            Check(before.SequenceEqual(codec.Encode(v.Snapshot)),"Arming and cancelling targeting/navigation changes no native state");
            Invoke(v,"HideContext");
            foreach(int width in new[]{1024,1260}) {
                hud.style.right=StyleKeyword.Auto;hud.style.width=width;hud.style.bottom=StyleKeyword.Auto;hud.style.height=Mathf.Min(720,root.worldBound.height);await Frames();
                foreach(string id in CampfireSourceScenario.Party) {
                    v.SelectActor(id);Invoke(v,"ShowPreparationChoices");await Frames();
                    var s=v.Snapshot;var life=s.Lives.Single(x=>x.ActorId==id);string tag=width+" / "+CampfireAmbushView.Name(id);
                    Check(context.resolvedStyle.display==DisplayStyle.Flex,tag+": window displayed");
                    Check(root.Q<Label>(className:"preparation-character-name").text==CampfireAmbushView.Name(id),tag+": selected identity");
                    Check(root.Q<Image>("preparation-portrait").image!=null&&Equals(root.Q<Image>("preparation-portrait").userData,id),tag+": actual portrait asset");
                    Check(Has(root.Q<Label>(className:"preparation-character-detail").text,life.Hp+" / "+life.MaximumHp+" HP"),tag+": exact native HP");
                    var items=s.PortableEquipment.Where(x=>x.CustodianId==id&&x.ParentId=="").ToArray();
                    var armors=items.Where(x=>x.Placement==PortablePlacement.Worn&&x.ProfileId.StartsWith("armor-and-shields.")&&x.ProfileId!="armor-and-shields.shield").ToArray();
                    Check(armors.Length==0?Row(root,"armor")=="None worn":armors.All(x=>Has(Row(root,"armor"),ProfileName(x.ProfileId))),tag+": actual worn armor");
                    var shield=items.FirstOrDefault(x=>x.ProfileId=="armor-and-shields.shield");
                    Check(shield==null?Row(root,"shield")=="None carried":shield.Placement==PortablePlacement.Worn?Row(root,"shield")=="Worn":!string.IsNullOrWhiteSpace(Row(root,"shield")),tag+": actual shield presence and placement");
                    foreach(var item in items.Where(x=>s.MeleeWeaponReadiness.Any(w=>w.ItemId==x.Id))) {
                        var ready=s.MeleeWeaponReadiness.Single(x=>x.ItemId==item.Id);
                        Check(Has(Row(root,"weapon"),ProfileName(item.ProfileId)),tag+": carried weapon "+item.Id);
                        Check(ready.Kind==WeaponReadinessKind.Held?Has(Row(root,"weapon"),ready.GripHands+" hand")
                            :ready.Kind==WeaponReadinessKind.BodyStowed?Has(Row(root,"weapon"),"stowed"):Has(Row(root,"weapon"),"on ground"),tag+": weapon readiness "+item.Id);
                    }
                    var crossbow=s.RepeatingCrossbows.FirstOrDefault(x=>x.OwnerId==id);
                    if(crossbow!=null){
                        int reserve=s.AmmunitionLots.Where(x=>x.OwnerId==id&&x.CustodianId==id&&x.Accessible).Sum(x=>x.AvailableQuantity);
                        Check(Has(Row(root,"ammo"),crossbow.LoadedBoltLots.Count+" / 5 loaded")&&Has(Row(root,"ammo"),reserve+" reserve"),tag+": loaded and accessible reserve ammunition");
                        Check(root.Query<Label>(className:"preparation-readiness").ToList().Any(x=>!string.IsNullOrWhiteSpace(x.text)),tag+": immediate reload status present");
                    }
                    var admitted=v.AvailableOptions.ToArray();
                    var expected=admitted.Where(c=>(string)typeof(CampfireAmbushView).GetMethod("Group",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{c})=="Equipment"
                        ||c.Kind==CommandKind.BeginPoisonPreparation||c.Kind==CommandKind.ApplyPreparedPoison).ToArray();
                    var buttons=root.Query<Button>(className:"preparation-action").ToList();
                    Check(buttons.Count==expected.Length&&buttons.All(b=>b.userData is Command&&admitted.Contains((Command)b.userData))
                        &&expected.All(c=>buttons.Count(b=>ReferenceEquals(b.userData,c))==1),tag+": one exact button for every existing equipment/preparation option; no extra commands");
                    Check(buttons.All(b=>b.worldBound.height>=32),tag+": usable action hit heights");
                    if(crossbow!=null){
                        var scroll=(ScrollView)typeof(CampfireAmbushView).GetField("actions",F).GetValue(v);
                        var visible=scroll.contentViewport.worldBound;
                        var reloadStatus=root.Q<Label>("preparation-reload-status");
                        rows.Add(new {stage="soldier-visibility",width,actor=id,viewport=new[]{visible.x,visible.y,visible.width,visible.height},reloadStatus=reloadStatus==null?null:new[]{reloadStatus.worldBound.x,reloadStatus.worldBound.y,reloadStatus.worldBound.width,reloadStatus.worldBound.height},firstAction=buttons.Count==0?null:new[]{buttons[0].worldBound.x,buttons[0].worldBound.y,buttons[0].worldBound.width,buttons[0].worldBound.height}});

                        Check(reloadStatus!=null&&reloadStatus.worldBound.yMin>=visible.yMin-1&&reloadStatus.worldBound.yMax<=visible.yMax+1,tag+": immediate reload blocker/status visible without scrolling");
                        if(buttons.Count>0)Check(buttons[0].worldBound.yMin>=visible.yMin-1&&buttons[0].worldBound.yMax<=visible.yMax+1,tag+": first actual handling action visible without scrolling");
                    }

                    var dock=root.Q("campfire-bottom-dock");var footer=root.Q("preparation-window-footer");var close=root.Q<Button>(className:"close-context");
                    rows.Add(new {width,actor=id,weapons=Row(root,"weapon"),armor=Row(root,"armor"),shield=Row(root,"shield"),ammo=Row(root,"ammo"),nativeOptionIds=expected.Select(c=>c.Id).ToArray(),window=new[]{context.worldBound.x,context.worldBound.y,context.worldBound.width,context.worldBound.height},hud=new[]{hud.worldBound.x,hud.worldBound.y,hud.worldBound.width,hud.worldBound.height},localWindow=new[]{context.layout.x,context.layout.y,context.layout.width,context.layout.height},inlineLeft=context.style.left.value.value,preparationClass=context.ClassListContains("preparation-window")});
                    Check(context.worldBound.xMin>=hud.worldBound.xMin&&context.worldBound.xMax<=hud.worldBound.xMax+1
                        &&context.worldBound.yMin>=hud.worldBound.yMin&&context.worldBound.yMax<=dock.worldBound.yMin+1,tag+": window fits logical viewport above hotbar");
                    Check(context.worldBound.xMax<=hud.worldBound.xMin+360,tag+": window stays at left edge");
                    Check(footer.worldBound.yMax<=context.worldBound.yMax&&footer.worldBound.yMin>=context.worldBound.yMin,tag+": preparation footer remains visible outside scroll");
                    Check(close.worldBound.height>=24&&close.worldBound.xMax<=context.worldBound.xMax,tag+": close remains visible");
                    if(admitted.Any(c=>c.Kind==CommandKind.AdvanceClock))Check(root.Q<Button>("preparation-progress")!=null,tag+": existing clock-progress choice exposed");
                    Check(before.SequenceEqual(codec.Encode(s)),tag+": inspection changes no state, clock or RNG");

                    if(id==CampfireSourceRosterContent.Soldier||width==1260&&id==CampfireSourceRosterContent.Paladin){string image=width+"-"+CampfireAmbushView.Name(id)+".png";ScreenCapture.CaptureScreenshot(Path.Combine(dir,image));await Frames();images.Add(image);}
                    Invoke(v,"HideContext");await Frames();Check(context.resolvedStyle.display==DisplayStyle.None,tag+": close dismisses window");
                }
            }
            status="PASS";
        }catch(Exception e){error=e.ToString();ScreenCapture.CaptureScreenshot(Path.Combine(dir,"failure-layout.png"));await Frames();images.Add("failure-layout.png");}
        finally {
            Invoke(v,"ClearPreparationWindow");context.style.display=DisplayStyle.None;hud.style.width=oldWidth;hud.style.right=oldRight;hud.style.height=oldHeight;hud.style.bottom=oldBottom;
            v.SelectActor(actor);world.enabled=enabled;await Frames();restored=before.SequenceEqual(codec.Encode(v.Snapshot))&&v.SelectedActor==actor;if(!restored)status="FAIL";
            File.WriteAllText(Path.Combine(dir,"report.json"),JsonConvert.SerializeObject(new {status,error,scope="Actual source133 idle session, arranged 1024/1260 logical HUD widths, four character selections and window open/close calls. No physical mouse claim, native command, fabricated snapshot, session replacement or save-slot write. Action button bindings inspected against the existing admitted options; action callbacks were not invoked.",checks,checkCount=checks.Count,restored,selectionRestored=v.SelectedActor==actor,windowClosed=context.resolvedStyle.display==DisplayStyle.None,pointerPresenterRestored=world.enabled==enabled,hudDimensionsRestored=hud.style.width.Equals(oldWidth)&&hud.style.right.Equals(oldRight)&&hud.style.height.Equals(oldHeight)&&hud.style.bottom.Equals(oldBottom),nativeCommands=0,beforeSHA256=Hash(before),afterSHA256=Hash(codec.Encode(v.Snapshot)),rows,images},Formatting.Indented));
        }
        if(status!="PASS")throw new InvalidOperationException(dir+" | "+error);return dir+" | PASS "+checks.Count+" checks";
    }
}
