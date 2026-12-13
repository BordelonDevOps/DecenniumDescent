// Coordinator-authorized live route through the EXISTING public navigation controller.
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
public static class CampfireFreshFightRoute
{
    static string Hash(byte[] bytes){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    public static async Task<string> Run(string actor,string target)
    {
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        if(!Application.isPlaying||view==null||world==null||world.Navigation.Active||view.Snapshot.Encounter?.CurrentActor!=actor
            ||!CampfireSourceScenario.Party.Contains(actor)||!CampfireSourceScenario.Enemies.Contains(target)
            ||!CampfireTacticalWorld.CanDisplayActor(view.Snapshot,target)||!view.Snapshot.Lives.Any(l=>l.ActorId==target&&!l.Dead&&l.Hp>0))
            throw new InvalidOperationException("Current living party turn and a currently disclosed living enemy required; no command executed");
        var codec=new SnapshotCodec();var before=view.Snapshot;var raw=codec.Encode(before);
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-fresh-fight/route-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")));
        Directory.CreateDirectory(dir);File.WriteAllBytes(Path.Combine(dir,"before.ddsave"),raw);
        string result="STOPPED",error=null;
        try {
            view.SelectActor(actor);
            var stance=view.AvailableOptions.FirstOrDefault(c=>c.Kind==CommandKind.SelectCombatStance&&c.Combat.Stance==(int)CombatStance.Aggressive);
            if(stance!=null)view.Execute(stance);
            world.Navigation.ApproachTarget(target);
            var due=DateTime.UtcNow.AddSeconds(110);int first=Time.frameCount;
            while(world.Navigation.Active||Time.frameCount-first<3){if(DateTime.UtcNow>due){result="ROUTE_STILL_ACTIVE_AT_BOUND";break;}await Task.Delay(25);}
            if(!world.Navigation.Active)result="ROUTE_SETTLED";
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,"after.png"));int frame=Time.frameCount;
            while(Time.frameCount-frame<2){if(DateTime.UtcNow>due)break;await Task.Delay(25);}
        }catch(Exception ex){result="FAIL";error=ex.ToString();}
        finally {
            var after=view.Snapshot;var bytes=codec.Encode(after);File.WriteAllBytes(Path.Combine(dir,"after.ddsave"),bytes);
            var receipts=after.Receipts.Where(r=>r.Revision>before.Revision).ToArray();
            File.WriteAllText(Path.Combine(dir,"report.json"),JsonConvert.SerializeObject(new{result,error,actor,target,
                scope="API-assisted existing public Navigation.ApproachTarget, optionally selecting an actual admitted Aggressive stance first. Existing controller alone submits paid native steps and ordinary automatic enemy responses. No new pathfinding, fabricated command, snapshot install, native field edit, attack submission, or owner save write.",
                navigationActive=world.Navigation.Active,navigationStatus=world.Navigation.Status,beforeRevision=before.Revision,afterRevision=after.Revision,
                beforeSHA256=Hash(raw),afterSHA256=Hash(bytes),receipts,commands=receipts.Select(CommandHistory.Read).Select(c=>new{c.Id,kind=c.Kind.ToString(),c.Actor,c.Target,c.X,c.Y,c.ExpectedRevision}),
                positionsBefore=before.Actors.Where(a=>a.Id==actor).Select(a=>new{a.X,a.Y}),positionsAfter=after.Actors.Where(a=>a.Id==actor).Select(a=>new{a.X,a.Y}),
                currentOptions=view.AvailableOptions.Select(c=>new{c.Id,kind=c.Kind.ToString(),c.Actor,c.Target,c.X,c.Y}),
                helperSHA256=Hash(File.ReadAllBytes(Path.Combine(Application.dataPath,"../AgentScripts/CampfireFreshFightRoute.cs")))},Formatting.Indented));
        }
        return dir+" | "+result+" | "+world.Navigation.Status;
    }
}
