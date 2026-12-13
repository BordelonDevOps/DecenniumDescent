// One coordinator-authorized equipment choice from the EXISTING live View options.
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;
public static class CampfireFreshFightMace
{
    static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
    public static async Task<string> Run()
    {
        var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
        if(!Application.isPlaying||v==null)throw new InvalidOperationException("Actual live View required");
        var toggle=v.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle");
        bool auto=toggle.value;string selected=v.SelectedActor;toggle.SetValueWithoutNotify(false);
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-fresh-fight/mace-choice-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")));
        Directory.CreateDirectory(dir);var codec=new SnapshotCodec();var before=v.Snapshot;var beforeBytes=codec.Encode(before);
        File.WriteAllBytes(Path.Combine(dir,"before.ddsave"),beforeBytes);
        string status="NOT_AVAILABLE",error=null;Command command=null;
        try {
            v.SelectActor(CampfireSourceRosterContent.Cleric);
            var available=v.AvailableOptions.ToArray();
            Write("options.json",available.Select(c=>new{c.Id,kind=c.Kind.ToString(),c.Actor,c.Target,c.ExpectedRevision,c.Inventory}));
            if(before.Encounter?.CurrentActor==CampfireSourceRosterContent.Cleric){
                command=available.FirstOrDefault(c=>c.Kind==CommandKind.HandleMeleeWeapon&&c.Target=="camp.party.cleric.mace.1"&&c.Inventory?.Handling==HandlingKind.Retrieve);
                if(command!=null){v.Execute(command);status=v.Snapshot.Revision==before.Revision+1&&v.Snapshot.Receipts.Any(r=>r.Id==command.Id)?"COMMITTED":"NO_COMMIT";}
            }
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,"after.png"));int frame=Time.frameCount;var due=DateTime.UtcNow.AddSeconds(8);
            while(Time.frameCount-frame<2){if(DateTime.UtcNow>due)throw new TimeoutException("Frame pump stopped");await Task.Delay(20);}
        }catch(Exception ex){status="FAIL";error=ex.ToString();}
        finally {
            var after=v.Snapshot;var bytes=codec.Encode(after);File.WriteAllBytes(Path.Combine(dir,"after.ddsave"),bytes);
            Write("report.json",new{status,error,scope="One explicitly authorized API-assisted retrieval of the actual carried Cleric mace, selected from current admitted View options. No command constructed, snapshot installed, native field edited, or owner save slot written.",
                beforeRevision=before.Revision,afterRevision=after.Revision,beforeSHA256=Hash(beforeBytes),afterSHA256=Hash(bytes),command,
                receipt=command==null?null:after.Receipts.SingleOrDefault(r=>r.Id==command.Id),
                readinessBefore=before.MeleeWeaponReadiness.Where(x=>x.ItemId=="camp.party.cleric.mace.1"),readinessAfter=after.MeleeWeaponReadiness.Where(x=>x.ItemId=="camp.party.cleric.mace.1"),
                intervalBefore=before.WorldIntervals.Where(x=>x.ActorId==CampfireSourceRosterContent.Cleric),intervalAfter=after.WorldIntervals.Where(x=>x.ActorId==CampfireSourceRosterContent.Cleric),
                helperSHA256=Hash(File.ReadAllBytes(Path.Combine(Application.dataPath,"../AgentScripts/CampfireFreshFightMace.cs")))});
            v.SelectActor(selected);toggle.SetValueWithoutNotify(auto);
        }
        return dir+" | "+status;
        void Write(string name,object value)=>File.WriteAllText(Path.Combine(dir,name),JsonConvert.SerializeObject(value,Formatting.Indented));
    }
}
