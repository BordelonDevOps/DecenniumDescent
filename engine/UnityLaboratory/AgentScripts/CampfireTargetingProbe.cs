// Run in a fresh source134 Campfire Play Mode scene. Arranged controller calls,
// not physical mouse input. Uses retained native saves without touching player files.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using Newtonsoft.Json;

public static class CampfireTargetingProbe
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static FieldInfo Field(string name)=>typeof(CampfireAmbushView).GetField(name,F);
    static readonly string Artifacts=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts"));
    static byte[] Save(string name)=>File.ReadAllBytes(Path.Combine(Artifacts,"campfire-finish","run-20261214T232712084Z",name+".ddsave"));
    static void Check(bool ok,string error){if(!ok)throw new InvalidOperationException(error);}
    static void Refresh(CampfireAmbushView v)=>typeof(CampfireAmbushView).GetMethod("Refresh",F).Invoke(v,new object[]{true});
    static CampfireSourceSession Install(CampfireAmbushView v,string name)
    {
        var bytes=Save(name);
        var session=new CampfireSourceSession(saved:bytes);
        Check(session.Save().SequenceEqual(bytes),"Input failed native round-trip "+name);
        v.CancelNavigation();
        Field("session").SetValue(v,session);
        Field("previousTurn").SetValue(v,null);
        Field("selected").SetValue(v,CampfireSourceScenario.Party[0]);
        Refresh(v);
        (Field("StateReplaced").GetValue(v) as Action<Snapshot>)?.Invoke(v.Snapshot);
        return session;
    }
    static void Locked(CampfireAmbushView v,CampfirePointAndClick nav,CampfireSourceSession session,string stage)
    {
        var before=session.Save();
        var route=new List<Vector2Int>();
        Check(!v.CanIssueWorldIntent&&!nav.TryPreviewRoute(3,8,null,route,out var hint)&&hint==""&&route.Count==0,stage+" misleading move preview");
        nav.MoveToCell(3,8);
        Check(!nav.Active&&!v.BeginPrimaryAttackTarget(CampfireSourceScenario.Enemies[0])&&!v.ConfirmAbilityTarget()
            &&before.SequenceEqual(session.Save()),stage+" allowed input");
    }
    static async System.Threading.Tasks.Task Settled(CampfireAmbushView v)
    {
        var end=DateTime.UtcNow.AddSeconds(20);
        while(v.InputBusy){
            Check(DateTime.UtcNow<end,"Command never settled");
            await System.Threading.Tasks.Task.Delay(15);
        }
    }
    public static async System.Threading.Tasks.Task<string> Run()
    {
        var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
        var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        Check(Application.isPlaying&&v!=null&&world!=null&&v.IsPreparing&&v.Revision==0&&v.Snapshot.WireSchemaVersion==134,"Fresh idle source134 required");
        var nav=world.Navigation;
        var route=new List<Vector2Int>();
        var auto=(Toggle)Field("automaticEnemies").GetValue(v);
        auto.SetValueWithoutNotify(false);
        try {
            var fresh=(CampfireSourceSession)Field("session").GetValue(v);
            var before=fresh.Save();
            string hidden=CampfireSourceScenario.Enemies.First(id=>!CampfireTacticalWorld.CanDisplayActor(v.Snapshot,id));
            Check(v.CanIssueWorldIntent&&!v.BeginPrimaryAttackTarget(hidden)&&!nav.TryPreviewRoute(0,0,hidden,route,out var text)&&text=="","Concealed target exposed");
            nav.ApproachTarget(hidden);
            Check(!nav.Active&&before.SequenceEqual(fresh.Save()),"Concealed target queued movement");
            var cleric=CampfireSourceRosterContent.Cleric;
            var session=Install(v,"r249");
            before=session.Save();
            Check(v.SelectedActor==cleric&&v.CanIssueWorldIntent,"Cleric intent unavailable");
            var visible=CampfireSourceScenario.Enemies.First(id=>CampfireTacticalWorld.CanDisplayActor(v.Snapshot,id)&&!v.Snapshot.Lives.Single(x=>x.ActorId==id).Dead);
            v.ShowAbilityActions(CommandKind.UseHealingRite);
            v.PreviewAbilityTarget(cleric,3,9);
            Check(v.AimIsValid,"Cleric cannot self-target with admitted Healing Rite");
            v.PreviewAbilityTarget(visible,3,9);
            Check(!v.AimIsValid&&!v.ConfirmAbilityTarget(),"Wrong-side heal accepted");
            var centers=v.AvailableOptions.Where(c=>c.Kind==CommandKind.UseConsecrate).Select(c=>c.GetConsecrateRequest()).ToArray();
            var expanded=centers.First(c=>c.Y>=5||c.X>=5);
            v.ShowAbilityActions(CommandKind.UseConsecrate);
            foreach(var center in centers){
                v.PreviewAbilityTarget(null,center.X,center.Y);
                Check(v.AimIsValid,"Admitted ground target blocked");
            }
            v.PreviewAbilityTarget(null,-1,-1);
            Check(!v.AimIsValid&&!v.ConfirmAbilityTarget(),"Unavailable ground accepted");
            v.PreviewAbilityTarget(null,centers[0].X,centers[0].Y);
            v.SelectActor(CampfireSourceRosterContent.Paladin);
            Locked(v,nav,session,"Off-turn selection");
            v.SelectActor(cleric);
            Check(!v.IsTargeting&&!v.ConfirmAbilityTarget(),"Old actor retained aim");
            Check(nav.TryPreviewRoute(3,8,null,route,out _)&&route.Count==1&&before.SequenceEqual(session.Save()),"Preview changed state or lost admitted step");
            v.ShowAbilityActions(CommandKind.TacticalStep);v.PreviewAbilityTarget(null,3,8);
            Check(v.AimIsValid&&v.ConfirmAbilityTarget()&&v.InputBusy&&!v.ConfirmAbilityTarget(),"Move not dispatched once");
            v.SelectActor(CampfireSourceRosterContent.Paladin);
            Check(v.SelectedActor==cleric,"Switched actor during commit");
            var pending=Field("pendingCommand").GetValue(v);
            var duplicate=v.AvailableOptions.First(c=>c.Kind==CommandKind.TacticalStep);
            int published=0;
            Action<Snapshot,Snapshot> observed=(from,to)=>{if(from.Revision==249&&to.Revision==250)published++;};
            v.StateCommitted+=observed;
            v.enabled=false;v.enabled=true;
            v.Execute(duplicate);v.RestartEncounter();
            Check(v.InputBusy&&ReferenceEquals(pending,Field("pendingCommand").GetValue(v))
                &&ReferenceEquals(session,Field("session").GetValue(v)),"Re-enabled HUD lost ownership");
            await Settled(v);
            v.StateCommitted-=observed;
            auto=(Toggle)Field("automaticEnemies").GetValue(v);
            Check(!auto.value&&published==1&&v.Revision==250&&!v.IsTargeting,"Detached publication or duplicate");
            Check(session.Save().SequenceEqual(Save("r250")),"Movement diverged from retained native r250");
            var cast=Install(v,"r249");
            var pool=v.Snapshot.ResonancePools.Single(x=>x.ActorId==cleric).Current;
            v.ShowAbilityActions(CommandKind.UseConsecrate);
            v.PreviewAbilityTarget(null,expanded.X,expanded.Y);
            Check(v.ConfirmAbilityTarget(),"Cast rejected");
            await Settled(v);
            Check(v.Revision==250&&v.Snapshot.SourceConsecration.Zones.Any(z=>z.X==expanded.X&&z.Y==expanded.Y&&z.OwnerId==cleric)
                &&v.Snapshot.ResonancePools.Single(x=>x.ActorId==cleric).Current==pool-2,"Campsite ground cast failed");
            var castBytes=cast.Save();
            Check(new CampfireSourceSession(saved:castBytes).Save().SequenceEqual(castBytes),"Ground cast save failed strict restore");
            var late=Install(v,"r562");
            Check(CampfireSourceScenario.Enemies.Contains(v.Snapshot.Encounter.CurrentActor),"Expected enemy turn at r562");
            int corpses=0;
            var bodies=(System.Collections.IDictionary)typeof(CampfireTacticalWorld).GetField("bodies",F).GetValue(world);
            foreach(var life in v.Snapshot.Lives){
                var body=bodies[life.ActorId];
                var pick=(CapsuleCollider)body.GetType().GetField("PickCollider").GetValue(body);
                if(!pick.gameObject.activeInHierarchy)continue;
                Check(pick.enabled!=life.Dead,"Presented body has wrong picking state");
                if(life.Dead)corpses++;
            }
            Check(corpses>0,"Expected visible dead bodies");
            Locked(v,nav,late,"Enemy turn");
            Check(late.StepEnemy()?.Outcome==Outcome.Committed&&late.Save().SequenceEqual(Save("r563")),"Enemy transition mismatch");
            Refresh(v);
            Locked(v,nav,late,"Downed party at closure");
            Check(late.StepEnemy()?.Outcome==Outcome.Committed,"Enemy closure failed");Refresh(v);
            Check(v.BattleFinished&&late.Save().SequenceEqual(Save("terminal")),"Fight closure mismatch");
            Locked(v,nav,late,"Terminal");
            var result=new {utc=DateTime.UtcNow.ToString("o"),unity=Application.unityVersion,
                mode="Arranged Play Mode controller calls using retained source134 saves. No physical mouse input.",
                disableReenableSameOwner=true,duplicateAndRestartBlocked=true,movePublications=1,disabledCorpseColliders=corpses,concealedTargetRejected=true,selfHealAim=true,wrongSideRejected=true,consecrateCenters=centers.Length,
                castAt=new[]{expanded.X,expanded.Y},castPaidAndRestored=true,invalidGroundRejected=true,staleAimRejected=true,previewBytesUnchanged=true,
                locked=new[]{"off-turn","enemy","downed closure","terminal"},exactBytes=new[]{"r250","r563","terminal"}};
            string folder=Path.Combine(Artifacts,"campfire-win");Directory.CreateDirectory(folder);
            string output=Path.Combine(folder,"targeting-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")+".json");
            File.WriteAllText(output,JsonConvert.SerializeObject(result,Formatting.Indented));
            return output;
        } finally {v.RestartEncounter();auto.SetValueWithoutNotify(true);}
    }
}
