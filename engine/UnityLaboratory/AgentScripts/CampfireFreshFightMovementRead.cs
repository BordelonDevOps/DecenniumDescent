// Coordinator-authorized PURE assessment of one current movement candidate. NEVER execute.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
public static class CampfireFreshFightMovementRead
{
    static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
    public static string Run()
    {
        var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
        if(v==null||!Application.isPlaying)throw new InvalidOperationException("Live View required");
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var session=(CampfireSourceSession)typeof(CampfireAmbushView).GetField("session",flags).GetValue(v);
        var simulation=(Simulation)typeof(CampfireSourceSession).GetField("simulation",flags).GetValue(session);
        var s=simulation.Capture();var codec=new SnapshotCodec();byte[] before=codec.Encode(s);
        if(s.Encounter?.CurrentActor!=CampfireSourceRosterContent.Cleric)throw new InvalidOperationException("The retained Cleric turn changed");
        var command=new Command("fresh-fight.read-step."+s.Revision,CampfireSourceRosterContent.Cleric,s.Revision,CommandKind.TacticalStep,s.Encounter.CurrentTurnId,3,8);
        var grant=CampfireSourceScenario.PlayerAuthority();var query=simulation.QueryCommand(grant,command);var admission=simulation.AssessCommandAdmission(grant,command);
        byte[] after=codec.Encode(simulation.Capture());bool unchanged=before.SequenceEqual(after);
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-fresh-fight/movement-assessment-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")));
        Directory.CreateDirectory(dir);File.WriteAllBytes(Path.Combine(dir,"before.ddsave"),before);File.WriteAllBytes(Path.Combine(dir,"after.ddsave"),after);
        int n=s.Actors.Length,steps=n+1,offers=steps*(n-1),commands=1+3*offers;
        var report=new {scope="One explicit current Cleric(3,9)→(3,8) candidate assessed through the existing live Simulation QueryCommand/AssessCommandAdmission. Candidate NEVER submitted; zero gameplay commands or native mutations.",
            s.Revision,command,query,admission,unchanged,beforeSHA256=Hash(before),afterSHA256=Hash(after),
            counts=new{actors=n,starts=s.Encounter.StartRevisions.Count,moves=s.TacticalMoves.Length,pressOffers=s.PressOffers.Length,meleeAttacks=s.MeleeAttacks.Length,receipts=s.Receipts.Length},
            sourceReservation=new{steps,offers,commands,movementTotal=s.TacticalMoves.Length+steps,movementLimit=64,pressTotal=s.PressOffers.Length+offers,pressLimit=128,attackTotal=s.MeleeAttacks.Length+offers,attackLimit=128,receiptTotal=s.Receipts.Length+commands,receiptLimit=512},
            helperSHA256=Hash(File.ReadAllBytes(Path.Combine(Application.dataPath,"../AgentScripts/CampfireFreshFightMovementRead.cs")))};
        File.WriteAllText(Path.Combine(dir,"report.json"),JsonConvert.SerializeObject(report,Formatting.Indented));
        if(!unchanged)throw new InvalidOperationException("Read changed native bytes");
        return dir+" | "+query.Code+" | unchanged="+unchanged;
    }
}
