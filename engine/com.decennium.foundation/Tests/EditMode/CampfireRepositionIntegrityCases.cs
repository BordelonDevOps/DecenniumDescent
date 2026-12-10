#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;
namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireRepositionIntegrityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_reposition_authority_pure_reads_route_and_body_refusals",()=>{
                var s=CampRepoReady();string soldier=CampfireSourceRosterContent.Soldier;var player=CampfireSourceScenario.PlayerAuthority();
                var revoked=new Authority("camp.player",Array.Empty<string>());
                var noInventory=new Authority("camp.player",CampfireSourceScenario.Party,false,true,Array.Empty<string>(),CampfireSourceScenario.Party);
                var initial=Bytes(s);var options=s.DiscoverCommands(player,soldier).Where(x=>x.Command.Kind==CommandKind.ActivateTacticalReposition).ToArray();
                Require(options.Length==1&&options.Single().Query.Admissible&&s.QueryCommand(player,options.Single().Command).Admissible
                    &&s.AssessCommandFactsV1(player,options.Single().Command,s.Capture().Revision).Admissible&&initial.SequenceEqual(Bytes(s)),
                    "Actual selected activation discovery/query/assessment was absent or mutated state/RNG.");
                var activate=Tac(s,CommandKind.ActivateTacticalReposition);CampHealingReject(s,revoked,activate);
                CampHealingReject(s,player,new Command("camp.repo.wrong-turn-owner",CampfireSourceRosterContent.Cleric,s.Capture().Revision,
                    CommandKind.ActivateTacticalReposition,s.Capture().Encounter.CurrentTurnId));
                CampRepoCommit(s,activate,authority:noInventory);var active=Bytes(s);
                Require(s.Execute(noInventory,activate).Outcome==Outcome.Duplicate&&active.SequenceEqual(Bytes(s)),"Movement demanded invented inventory authority or repeated activation.");
                CampHealingReject(s,revoked,activate);
                CampHealingReject(s,player,new Command(activate.Id,activate.Actor,activate.ExpectedRevision,activate.Kind,activate.Target,x:1));
                CampHealingReject(s,player,new Command("camp.repo.stale-step",soldier,activate.ExpectedRevision,CommandKind.TacticalRepositionStep,activate.Target,x:1,y:0));
                foreach(var cell in new[]{new[]{2,1},new[]{3,0},new[]{2,-1},new[]{0,2}})
                    CampHealingReject(s,player,Tac(s,CommandKind.TacticalRepositionStep,x:cell[0],y:cell[1]));
                var untouched=Bytes(s);var routes=s.DiscoverCommands(player,soldier).Where(x=>x.Command.Kind==CommandKind.TacticalRepositionStep).ToArray();
                Require(routes.Any(x=>x.Command.X==1&&x.Command.Y==0&&x.Query.Admissible)
                    &&routes.Any(x=>!x.Query.Admissible&&x.Query.Code=="BlockedTacticalStep")
                    &&routes.Any(x=>!x.Query.Admissible&&x.Query.Code=="OccupiedTacticalStep")
                    &&routes.All(x=>{var query=s.QueryCommand(player,x.Command);var assessment=s.AssessCommandFactsV1(player,x.Command,s.Capture().Revision);
                        return x.Query.Supported&&query.Supported&&x.Query.Admissible==query.Admissible&&query.Admissible==assessment.Admissible
                            &&x.Query.Code==query.Code&&(query.Admissible?query.Costs.Count==1&&query.Costs.Single().Kind=="reposition-feet"
                                &&query.Costs.Single().Amount==5:query.Costs.Count==0&&assessment.Constraint?.NativeCode==query.Code);})
                    &&untouched.SequenceEqual(Bytes(s))&&CampRepoRuntime(s.Capture()).RepositionBudgetRemaining==7,
                    "Annotated special-route discovery disagreed with actual query/assessment geometry/allowance or mutated the budget.");
                var step=Tac(s,CommandKind.TacticalRepositionStep,x:1,y:0);CampHealingReject(s,revoked,step);CampRepoCommit(s,step,authority:noInventory);
                var moved=Bytes(s);Require(s.Execute(noInventory,step).Outcome==Outcome.Duplicate&&moved.SequenceEqual(Bytes(s)),"Special-step retry moved/debited twice.");
                CampHealingReject(s,revoked,step);var exhausted=Bytes(s);
                var remaining=s.DiscoverCommands(player,soldier).Where(x=>x.Command.Kind==CommandKind.TacticalRepositionStep).ToArray();
                Require(!remaining.Any(x=>x.Query.Admissible)&&remaining.Any(x=>x.Query.Code=="InsufficientRepositionMovement")
                    &&remaining.All(x=>{var query=s.QueryCommand(player,x.Command);var assessment=s.AssessCommandFactsV1(player,x.Command,s.Capture().Revision);
                        return !query.Admissible&&!assessment.Admissible&&query.Code==x.Query.Code&&query.Code==assessment.Constraint?.NativeCode;})
                    &&exhausted.SequenceEqual(Bytes(s))&&CampRepoRuntime(s.Capture()).RepositionBudgetRemaining==2,
                    "Annotated discovery admitted an unaffordable second step, disagreed with refusal reads or refilled the remaining two feet.");
                CampRepoCommit(s,Tac(s,CommandKind.EndRegularTurn));var afterTurn=Bytes(s);
                Require(s.Execute(noInventory,activate).Outcome==Outcome.Duplicate&&s.Execute(noInventory,step).Outcome==Outcome.Duplicate
                    &&afterTurn.SequenceEqual(Bytes(s)),"Matching historical movement retry reran current-turn gameplay.");
                CampHealingReject(s,revoked,activate);CampHealingReject(s,revoked,step);
                new FileSaveStore().Save(Path.Combine(directory,"campfire-reposition-current-authority.ddsave"),s.Capture());
                var prone=CampRepoReady();CampRepoCommit(prone,Tac(prone,CommandKind.ActivateTacticalReposition));CampRepoCommit(prone,Tac(prone,CommandKind.DropProne));
                Require(TestOnlyClubAttackPolicy.ConditionsFor(prone.Capture(),soldier).View().Has(ConditionKind.Prone),"Actual posture command did not establish Prone.");
                CampHealingReject(prone,player,Tac(prone,CommandKind.TacticalRepositionStep,x:1,y:0));
                Require(CampRepoRuntime(prone.Capture()).RepositionBudgetRemaining==7,"Unaffordable real crawling paid special movement.");
                // No source128 restraint producer is added: this is a detached recognized condition guard only.
                var body=CampRepoReady();var original=Bytes(body);var blocked=CampHealingMechanicalCondition(body.Capture(),soldier,"Restrained","repo.component.restrained");
                var policy=CampfireSourceScenario.CreateRepositionPolicy();var c=Tac(body,CommandKind.ActivateTacticalReposition);uint random=blocked.RandomState;
                Require(!policy.QueryCommand(blocked,player,c).Admissible&&policy.Resolve(blocked,c)!=null&&blocked.RandomState==random
                    &&CampRepoRuntime(blocked).RepositionRechargeRemaining==0&&blocked.BonusActions.Single(x=>x.ActorId==soldier).Available
                    &&original.SequenceEqual(Bytes(body)),"Detached recognized restrained-body guard allowed escape/activation or changed real state.");
                Require(!PlanarCombatGeometry.NeighborPassesCornerRule(new CombatCell(0,0),new CombatCell(1,1),true,true)&&PlanarCombatGeometry.NeighborPassesCornerRule(new CombatCell(0,0),new CombatCell(1,1),true,false),"Existing corner component lost its two-blocked-sides rule.");
                File.WriteAllLines(Path.Combine(directory,"campfire-reposition-refusal-limits.txt"),new[]{
                    "GENUINE: actual occupied/blocked/outside/nonneighbor routes, paid Prone and unaffordable crawling, revoked actor control before fresh/retry, stale/conflicting commands. Moving the actual carried body requires no new inventory access claim.",
                    "MECHANICAL ONLY: recognized restrained condition on a detached snapshot; no new restraint producer/campaign. Existing pure corner predicate is component evidence, not a fabricated two-wall source arena.",
                    "Source observation remains the exposed calibration; actual body/crossbow position and movement-dependent shield state are asserted. No hidden-world observation or enemy ranged/Overwatch grant is invented."});
            });
            cases.Add("campfire_reposition_strict_activation_movement_recharge_and_old_profile",()=>{
                var s=CampRepoReady();var policy=CampfireSourceScenario.CreateRepositionPolicy();var codec=new SnapshotCodec();
                CampRepoCommit(s,Tac(s,CommandKind.ActivateTacticalReposition));var active=s.Capture();CampRepoCommit(s,Tac(s,CommandKind.TacticalRepositionStep,x:1,y:0));var moved=s.Capture();
                var denied=new List<string>();
                void Reject(Snapshot baseline,Func<Snapshot,Snapshot> forge,string label){
                    var original=codec.Encode(baseline);var live=Bytes(s);byte[] malformed=null;bool rejected=false;
                    try{malformed=codec.Encode(forge(baseline.Copy()));}catch(ArgumentException){rejected=true;}catch(InvalidDataException){rejected=true;}
                    if(malformed!=null){Require(!original.SequenceEqual(malformed),"No-op forged Reposition input: "+label);
                        try{_=new Simulation(policy,codec.Decode(malformed),ExecutionProfile.Laboratory);}catch(ArgumentException){rejected=true;}catch(InvalidDataException){rejected=true;}}
                    Require(rejected&&live.SequenceEqual(Bytes(s)),"Strict restored history accepted "+label+" or changed genuine gameplay.");denied.Add(label);
                }
                CharacterFeatureRuntimeRecord Changed(CharacterFeatureRuntimeRecord x,int recharge,int turn,long budget)=>
                    new CharacterFeatureRuntimeRecord(x.ActorId,x.LastRegularStart,x.BonusActionAvailable,recharge,turn,budget,x.WarningShotRechargeRemaining,
                        x.CoveringFireRechargeRemaining,x.TacticalAssessmentRechargeRemaining,x.SuppressionFireRechargeRemaining);
                Snapshot Runtime(Snapshot b,int recharge,int turn,long budget){b.CharacterFeatureRuntime=b.CharacterFeatureRuntime.Select(x=>x.ActorId==CampfireSourceRosterContent.Soldier?Changed(x,recharge,turn,budget):x).ToArray();return b;}
                Reject(active,b=>Runtime(b,2,CampRepoRuntime(b).RepositionTurnOrdinal,8),"rounded-up historical half-Speed allowance");
                Reject(moved,b=>Runtime(b,2,CampRepoRuntime(b).RepositionTurnOrdinal,7),"refunded completed special step");
                Reject(moved,b=>Runtime(b,0,CampRepoRuntime(b).RepositionTurnOrdinal,2),"refunded independent recharge");
                Reject(moved,b=>Runtime(b,2,-1,0),"erased still-active own-turn route");
                Reject(moved,b=>{b.TacticalMoves=b.TacticalMoves.Where(x=>x.Kind!=TacticalMoveKind.TacticalReposition).ToArray();return b;},"erased paid movement history");
                Reject(moved,b=>{var x=b.TacticalMoves.Last();b.TacticalMoves=b.TacticalMoves.Take(b.TacticalMoves.Length-1).Concat(new[]{new TacticalMoveRecord(
                    x.Id,x.Revision,x.ResolvedRevision,x.TurnOrdinal,x.ActorId,x.FromX,x.FromY,x.ToX,x.ToY,TacticalMoveKind.Ordinary,x.Status,x.Reactors,x.ResponseIndex,x.CostPaid)}).ToArray();return b;},"reclassified special move as ordinary");
                Reject(active,b=>{b.CharacterFeatureGrants=b.CharacterFeatureGrants.Where(x=>x.FeatureId!=CharacterFeatureIds.TacticalReposition).ToArray();return b;},"erased actual level2 selected grant");
                var bytes=Bytes(s);Require(bytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory))),"Actual active remaining-budget save did not restore.");
                var old=World(CampfireSourceScenario.CreateTechniquesPolicy());var oldBytes=Bytes(old);
                Require(old.Capture().WireSchemaVersion==127&&oldBytes.SequenceEqual(Bytes(new Simulation(CampfireSourceScenario.CreateTechniquesPolicy(),codec.Decode(oldBytes),ExecutionProfile.Laboratory)))
                    &&!old.DiscoverCommands(CampfireSourceScenario.PlayerAuthority(),CampfireSourceRosterContent.Soldier).Any(x=>x.Command.Kind==CommandKind.ActivateTacticalReposition||x.Command.Kind==CommandKind.TacticalRepositionStep),
                    "Source128 changed the preceding127 version/factory/admitted boundary.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-reposition-integrity-active.ddsave"),s.Capture());File.WriteAllLines(Path.Combine(directory,"campfire-reposition-forgery-controls.txt"),denied);
            });
        }
    }
}
#endif
