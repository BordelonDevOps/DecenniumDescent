using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using Decennium.Foundation.Tests;
public static class Int05UnarmedProbe {
 public static string Run(string dir) {
  var flags=BindingFlags.Static|BindingFlags.NonPublic;
  var test=typeof(FoundationCases);
  var route=(IEnumerable<Command>)test.GetMethod("QualityWalkthrough",flags).Invoke(null,null);
  var session=ConnectedExpeditionSession.Start();
  foreach(var input in route.Take(7))test.GetMethod("CommitVialRoute",flags).Invoke(null,new object[]{session,input});
  var sim=(Simulation)test.GetMethod("CastingSimulation",flags).Invoke(null,new object[]{session});
  var before=sim.Capture();int attempts=0;
  for(int i=0;i<80;i++) {
   var s=sim.Capture();string actor=s.Encounter.CurrentActor;
   var seat=actor==ConnectedExpeditionSession.Hero?ExpeditionSeat.Player:ExpeditionSeat.FirstOpponent;
   if(!s.Stances.Any(x=>x.TurnOrdinal==s.Encounter.TurnOrdinal)) {
    var choose=new Command("verify-stance-"+s.Revision,actor,s.Revision,CommandKind.SelectCombatStance,combat:new CombatRequest(s.Encounter.CurrentTurnId,stance:1));
    if(session.Submit(seat,choose).Response!=ExpeditionResponse.Committed)throw new Exception("Stance failed");s=sim.Capture();
   }
   if(actor==ConnectedExpeditionSession.FirstOpponent) {
    var step=new Command("verify-move-"+s.Revision,actor,s.Revision,CommandKind.TacticalStep,s.Encounter.CurrentTurnId,x:(i%4==0?4:3));
    var stepped=session.Submit(seat,step);s=sim.Capture();var move=s.TacticalMoves.SingleOrDefault(x=>x.Pending);
    if(move!=null) {
    var attack=new Command("verify-unarmed-"+s.Revision,ConnectedExpeditionSession.Hero,s.Revision,CommandKind.RespondOpportunityAttack,move.Id,
      combat:new CombatRequest(s.Encounter.CurrentTurnId,CombatProfileIds.OrdinaryUnarmed,knockout:AttackKnockoutMode.AskIfEligible,choice:true));
    var result=session.Submit(ExpeditionSeat.Player,attack);if(result.Response!=ExpeditionResponse.Committed)throw new Exception("Unarmed OA failed: "+result.Response);
    attempts++;s=sim.Capture();var pending=s.MeleeAttacks.SingleOrDefault(x=>x.Pending);
    if(pending!=null) {
     System.IO.Directory.CreateDirectory(dir);session.Save(System.IO.Path.Combine(dir,"genuine-unarmed-ko-pending.ddsave"));
     var ko=new Command("verify-unarmed-ko",ConnectedExpeditionSession.Hero,s.Revision,CommandKind.ResolveKnockout,pending.Id,combat:new CombatRequest(s.Encounter.CurrentTurnId,choice:false));
     var read=session.AssessCommandV1(ExpeditionSeat.Player,ko,s.Revision);
     var original=s.Receipts.Single(x=>x.Revision==pending.Revision);
     return "attempts="+attempts+"; initialTargetHP="+before.Lives.Single(x=>x.ActorId==pending.TargetId).Hp+"; source="+pending.WeaponId+"; pending="+pending.Pending+"; attackKind="+CommandHistory.Read(original).Kind+"; ownOriginal="+original.Principal+"; admissible="+read.Admissible+"; attack.id="+read.KnownFacts.Single(x=>x.Key=="attack.id").Availability+"; target="+pending.TargetId+"; revision="+s.Revision;
    }
   }
   }
   s=sim.Capture();var end=new Command("verify-end-"+s.Revision,actor,s.Revision,CommandKind.EndRegularTurn,s.Encounter.CurrentTurnId);
   if(session.Submit(seat,end).Response!=ExpeditionResponse.Committed)throw new Exception("End failed");
  }
  return "No pending KO in "+attempts+" attacks";
 }
}
