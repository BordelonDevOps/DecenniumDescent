// Read-only observation of the actual live demo. No gameplay commands or save-slot writes.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UIElements;
public static class CampfireFreshFightObservation
{
    public static string Run()
    {
        var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
        if(v==null||!Application.isPlaying)throw new InvalidOperationException("Live Campfire Play Mode required");
        var s=v.Snapshot;var root=v.GetComponent<UIDocument>().rootVisualElement;
        var session=(CampfireSourceSession)typeof(CampfireAmbushView).GetField("session",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(v);
        var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-fresh-fight/run-20261213/state-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")+"-r"+s.Revision));
        Directory.CreateDirectory(dir);var bytes=new SnapshotCodec().Encode(s);
        File.WriteAllBytes(Path.Combine(dir,"snapshot.ddsave"),bytes);
        string hash;using(var h=SHA256.Create())hash=BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
        var report=new {at=DateTime.UtcNow.ToString("O"),revision=s.Revision,schema=s.WireSchemaVersion,clock=s.RuleClock,phase=s.SourceApproach?.Phase.ToString(),
            current=s.Encounter?.CurrentActor,selected=v.SelectedActor,outcome=session.BattleOutcome,automaticEnemies=root.Q<Toggle>(className:"enemy-toggle")?.value,
            pending=s.SourceApproach?.PendingActivity==null?null:s.SourceApproach.PendingActivity.Command.Kind.ToString(),opening=s.SourceApproach?.Opening,
            party=s.Lives.Where(l=>CampfireSourceScenario.Party.Contains(l.ActorId)).Select(l=>new{l.ActorId,l.Hp,l.MaximumHp,l.Dead,l.Prone,l.Stable,body=s.Actors.Where(a=>a.Id==l.ActorId).Select(a=>new{a.X,a.Y})}),
            visibleEnemies=s.Lives.Where(l=>CampfireSourceScenario.Enemies.Contains(l.ActorId)&&CampfireTacticalWorld.CanDisplayActor(s,l.ActorId)).Select(l=>new{l.ActorId,l.Hp,l.Dead,l.Prone,body=s.Actors.Where(a=>a.Id==l.ActorId).Select(a=>new{a.X,a.Y})}),
            optionKinds=v.AvailableOptions.GroupBy(c=>c.Kind).Select(g=>new{kind=g.Key.ToString(),count=g.Count()}),
            options=v.AvailableOptions.Select(c=>new{c.Id,kind=c.Kind.ToString(),c.Actor,c.Target,c.X,c.Y,c.Combat,c.Ranged}),
            cards=session.ActionCards(v.SelectedActor).Select(c=>new{kind=c.Kind.ToString(),c.Available,c.BlockedReason,c.NativeReason}),
            latestCommands=s.Receipts.TakeLast(12).Select(r=>CommandHistory.Read(r)).Select(c=>new{c.Id,kind=c.Kind.ToString(),c.Actor,c.Target,c.X,c.Y}),
            feedback=root.Q<Label>(className:"feedback")?.text,saveSHA256=hash,scope="Actual live session readback; zero commands or save-slot writes from observer"};
        File.WriteAllText(Path.Combine(dir,"state.json"),JsonConvert.SerializeObject(report,Formatting.Indented));
        ScreenCapture.CaptureScreenshot(Path.Combine(dir,"screen.png"));
        return dir+" | "+JsonConvert.SerializeObject(new{report.revision,report.phase,report.current,report.selected,report.outcome,report.party,report.visibleEnemies,report.optionKinds,report.feedback});
    }
}
