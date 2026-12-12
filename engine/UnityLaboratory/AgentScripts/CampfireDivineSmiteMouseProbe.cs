// External setup/readback for a separately observed physical mouse-input witness.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;
public static class CampfireDivineSmiteMouseProbe
{
    private static readonly SnapshotCodec Codec=new SnapshotCodec();
    private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static string DirectoryPath=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-divine-smite"));
    private static string Pointer=>Path.Combine(DirectoryPath,"current-mouse-witness.txt");
    private static CampfireAmbushView View=>UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>()??throw new InvalidOperationException("Actual View missing.");
    private static void Install(CampfireAmbushView view,byte[] bytes,string actor)
    {
        view.CancelNavigation();typeof(CampfireAmbushView).GetField("session",Private).SetValue(view,new CampfireSourceSession(saved:bytes));
        typeof(CampfireAmbushView).GetField("selected",Private).SetValue(view,actor);
        typeof(CampfireAmbushView).GetMethod("Refresh",Private).Invoke(view,new object[]{false});
        (typeof(CampfireAmbushView).GetField("StateReplaced",Private).GetValue(view) as Action<Snapshot>)?.Invoke(view.Snapshot);
    }
    private static void Commit(Simulation sim,Func<Command,bool> predicate)
    {
        var s=sim.Capture();string actor=s.Encounter.CurrentActor;
        var command=new CampfireSourceSession(saved:Codec.Encode(s)).Options(actor).First(predicate);
        var result=sim.Execute(CampfireSourceScenario.Party.Contains(actor)?CampfireSourceScenario.PlayerAuthority():CampfireSourceScenario.EnemyAuthority(),command);
        if(result.Outcome!=Outcome.Committed)throw new InvalidOperationException("Setup failed: "+result.Code);
    }
    private static void Ready(Simulation sim)
    {
        if(sim.Capture().MercyPending!=null)Commit(sim,c=>c.Kind==CommandKind.SelectMercyBeneficiaries&&c.MercySelection.BeneficiaryIds.Count==0);
        var s=sim.Capture();if(!s.Stances.Any(x=>x.ActorId==s.Encounter.CurrentActor&&x.TurnOrdinal==s.Encounter.TurnOrdinal))Commit(sim,c=>c.Kind==CommandKind.SelectCombatStance&&c.Combat.Stance==(int)CombatStance.Guarded);
    }
    public static string Stage()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Actual Play Mode required.");
        var view=View;var automatic=view.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle");
        string dir=Path.Combine(DirectoryPath,"mouse-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir,"original.ddsave"),Codec.Encode(view.Snapshot));File.WriteAllLines(Path.Combine(dir,"original.txt"),new[]{view.SelectedActor,automatic.value.ToString()});
        automatic.SetValueWithoutNotify(false);var session=new CampfireSourceSession(divineSmite:true);
        var sim=new Simulation(CampfireSourceScenario.CreateDivineSmitePolicy(),Codec.Decode(session.Save()),ExecutionProfile.Laboratory);
        for(int i=0;sim.Capture().Encounter.CurrentActor!=CampfireSourceRosterContent.Cleric;i++){if(i>=10)throw new InvalidOperationException("Setup cycle exceeded.");Ready(sim);Commit(sim,c=>c.Kind==CommandKind.EndRegularTurn);}
        Ready(sim);byte[] bytes=Codec.Encode(sim.Capture());File.WriteAllBytes(Path.Combine(dir,"before.ddsave"),bytes);File.WriteAllText(Pointer,dir);Install(view,bytes,CampfireSourceRosterContent.Cleric);
        return dir+" | Ready for actual mouse selection of Smite then one enemy. No ability submitted by this setup.";
    }
    public static string Observe()
    {
        string dir=File.ReadAllText(Pointer);var before=Codec.Decode(File.ReadAllBytes(Path.Combine(dir,"before.ddsave")));var after=View.Snapshot;
        var added=after.SourceDivineSmite.Uses.Where(x=>!before.SourceDivineSmite.Uses.Any(y=>y.CommandId==x.CommandId)).ToArray();
        if(added.Length!=1||after.Revision!=before.Revision+1)throw new InvalidOperationException("Expected exactly one new aimed Smite commit; actual uses="+added.Length+", revision delta="+(after.Revision-before.Revision));
        var use=added[0];var command=CommandHistory.Read(after.Receipts.Single(x=>x.Id==use.CommandId));
        var expected=new CampfireSourceSession(saved:Codec.Encode(before));if(expected.SubmitPlayer(command).Outcome!=Outcome.Committed||!expected.Save().SequenceEqual(Codec.Encode(after)))throw new InvalidOperationException("Actual mouse result differs from same-command native execution.");
        File.WriteAllBytes(Path.Combine(dir,"after.ddsave"),Codec.Encode(after));
        string result="PASS | actual single-command native equality | "+command.Kind+" | "+command.Target+" | hit="+use.Attack.Hit+" | critical="+use.Attack.Critical+" | hpLost="+use.ActualHpLost+" | Conviction "+use.ConvictionBefore+" -> "+use.ConvictionAfter;
        File.WriteAllText(Path.Combine(dir,"readback.txt"),result);return dir+" | "+result;
    }
    public static string Restore()
    {
        string dir=File.ReadAllText(Pointer);var values=File.ReadAllLines(Path.Combine(dir,"original.txt"));var bytes=File.ReadAllBytes(Path.Combine(dir,"original.ddsave"));
        var view=View;Install(view,bytes,values[0]);view.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle").SetValueWithoutNotify(bool.Parse(values[1]));
        if(!Codec.Encode(view.Snapshot).SequenceEqual(bytes))throw new InvalidOperationException("Original scene restore differs.");return "Original scene restored; owner saves were never written.";
    }
}
