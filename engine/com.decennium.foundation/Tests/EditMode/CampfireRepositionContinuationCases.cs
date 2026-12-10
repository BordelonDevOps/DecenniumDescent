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
        private static Simulation CampRepoThreatened(uint seed,List<Command> commands=null,bool controlledPartyHit=false)
        {
            var s=CampRepoReady(seed,commands);string soldier=CampfireSourceRosterContent.Soldier,thief=CampfireSourceRosterContent.Thief;
            if(controlledPartyHit){
                CampRepoAdvance(s,thief,commands:commands);string blade=s.Capture().PortableEquipment.Single(x=>x.OwnerId==thief&&x.ProfileId=="martial-melee-weapons.shortsword"
                    &&s.Capture().MeleeWeaponReadiness.Any(w=>w.ItemId==x.Id&&w.Kind==WeaponReadinessKind.Held)).Id;
                CampRepoCommit(s,CampMeleeAttack(s,thief,soldier,blade,CharacterAbility.Dexterity),commands);
                Require(s.Capture().MeleeAttacks.Single().Attack.Hit&&s.Capture().Presses.Any(x=>x.ActorId==thief&&x.TargetId==soldier)
                    &&s.Capture().Lives.Single(x=>x.ActorId==soldier).Hp>0,"Explicit real controlled-party melee hit did not lawfully arm Press.");
            }
            CampRepoAdvance(s,CampfireSourceScenario.Enemies[1],commands:commands);CampRepoCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:1),commands);
            CampRepoAdvance(s,soldier,commands:commands);return s;
        }
        private static void CampRepoReplay(uint seed,byte[] initial,List<Command> commands,int checkpointCount,byte[] checkpoint,byte[] expected,string directory)
        {
            var codec=new SnapshotCodec();
            for(int mode=0;mode<5;mode++){
                var s=mode==0?World(CampfireSourceScenario.CreateRepositionPolicy(seed)):
                    new Simulation(CampfireSourceScenario.CreateRepositionPolicy(seed),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                foreach(var c in commands.Skip(mode==2?checkpointCount:0)){
                    var authority=CampPoisonAuthority(c);var result=s.Execute(authority,c);
                    Require(result.Outcome==Outcome.Committed,"Reposition complete mode "+mode+" rejected "+c.Kind+": "+result.Code);
                    if(mode==3){var bytes=Bytes(s);Require(s.Execute(authority,c).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(s)),"Reposition retry duplicated movement/budget/Press.");}
                    if(mode==4)s=new Simulation(CampfireSourceScenario.CreateRepositionPolicy(seed),codec.Decode(Bytes(s)),ExecutionProfile.Laboratory);
                }
                Require(expected.SequenceEqual(Bytes(s)),"Reposition complete mode "+mode+" diverged.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-reposition-path-"+mode+".ddsave"),s.Capture());
            }
            File.WriteAllLines(Path.Combine(directory,"campfire-reposition-five-paths.txt"),new[]{
                "Commands="+commands.Count+"; bytes="+expected.Length+"; five equal final saves.",
                "Fresh; restored genesis; restored actual pending Press after completed Reposition; exact retry each command; restore each command.",
                "Genuine original-load preparation, explicit controlled-party melee hit (not hostile-discovery evidence), actual hostile threat, paid half-Speed Reposition/noOA, actual Press follow, ownerEnd and2→1→0 recharge, ordinary and refreshed special movement."});
        }
        private static void AddCampfireRepositionContinuationCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_reposition_genuine_ordinary_oa_comparison_and_no_oa_step",()=>{
                uint seed=1;var s=CampRepoThreatened(seed);string soldier=CampfireSourceRosterContent.Soldier,enemy=CampfireSourceScenario.Enemies[1];
                var checkpoint=Bytes(s);var policy=CampfireSourceScenario.CreateRepositionPolicy(seed);var codec=new SnapshotCodec();
                var ordinary=new Simulation(policy,codec.Decode(checkpoint),ExecutionProfile.Laboratory);
                CampRepoCommit(ordinary,Tac(ordinary,CommandKind.TacticalStep,x:1,y:0));var pending=TestOnlyClubAttackPolicy.PendingMove(ordinary.Capture());
                Require(pending!=null&&pending.Reactors.SequenceEqual(new[]{enemy})&&ordinary.Capture().Actors.Single(x=>x.Id==soldier).X==2
                    &&ordinary.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).MovementSpent==new RuleQuantity(0),
                    "Real ordinary departure did not capture the actual enemy pre-exit OA without early movement payment.");
                var pendingBytes=Bytes(ordinary);new FileSaveStore().Save(Path.Combine(directory,"campfire-reposition-ordinary-pending-oa.ddsave"),ordinary.Capture());
                var restored=new Simulation(policy,codec.Decode(pendingBytes),ExecutionProfile.Laboratory);var decline=Tac(ordinary,CommandKind.RespondOpportunityAttack,pending.Id,actor:enemy,choice:false);
                CampRepoCommit(ordinary,decline);CampRepoCommit(restored,decline);Require(Bytes(ordinary).SequenceEqual(Bytes(restored)),"Real pending ordinary OA changed on restore/decline.");
                uint random=s.Capture().RandomState;CampRepoCommit(s,Tac(s,CommandKind.ActivateTacticalReposition));CampRepoCommit(s,Tac(s,CommandKind.TacticalRepositionStep,x:1,y:0));
                var v=s.Capture();Require(TestOnlyClubAttackPolicy.PendingMove(v)==null&&v.TacticalMoves.Last().Reactors.Count==0
                    &&v.TacticalMoves.Last().Kind==TacticalMoveKind.TacticalReposition&&v.TacticalMoves.Last().CostPaid==5
                    &&v.WorldIntervals.Single(x=>x.ActorId==enemy).ReactionAvailable&&v.MeleeAttacks.Length==0&&v.RandomState==random
                    &&v.WorldIntervals.Single(x=>x.ActorId==soldier).MovementSpent==new RuleQuantity(0)
                    &&ordinary.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).MovementSpent==new RuleQuantity(5),
                    "Reposition created/spent the genuine hostile OA, rolled damage or debited ordinary movement.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-reposition-completed-no-oa.ddsave"),v);
            });
            cases.Add("campfire_reposition_actual_press_pending_recharge_and_five_paths",()=>{
                uint seed=SeedForNatural(18);var policy=CampfireSourceScenario.CreateRepositionPolicy(seed);var codec=new SnapshotCodec();
                var initial=Bytes(World(policy));var commands=new List<Command>();var s=CampRepoThreatened(seed,commands,true);
                string soldier=CampfireSourceRosterContent.Soldier,thief=CampfireSourceRosterContent.Thief,enemy=CampfireSourceScenario.Enemies[1];
                var before=s.Capture();CampRepoCommit(s,Tac(s,CommandKind.ActivateTacticalReposition),commands);var active=Bytes(s);
                Require(active.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(active),ExecutionProfile.Laboratory))),"Actual active budget failed strict restore.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-reposition-active-budget.ddsave"),s.Capture());
                CampRepoCommit(s,Tac(s,CommandKind.TacticalRepositionStep,x:1,y:0),commands);
                var offer=s.Capture().PressOffers.Single(x=>x.Status==PressOfferStatus.Pending);
                Require(offer.ActorId==thief&&offer.TargetId==soldier&&CampRepoRuntime(s.Capture()).RepositionBudgetRemaining==2
                    &&s.Capture().TacticalMoves.Last().Reactors.Count==0&&s.Capture().WorldIntervals.Single(x=>x.ActorId==enemy).ReactionAvailable
                    &&s.Capture().MeleeAttacks.Length==before.MeleeAttacks.Length,"No-OA movement suppressed actual Press or fired another attack.");
                var checkpoint=Bytes(s);int checkpointCount=commands.Count;
                new FileSaveStore().Save(Path.Combine(directory,"campfire-reposition-pending-press.ddsave"),s.Capture());
                CampRepoCommit(s,Tac(s,CommandKind.RespondPress,offer.Id,actor:thief,choice:true),commands);var followed=s.Capture();
                Require(followed.TacticalActors.Single(x=>x.ActorId==thief).PressConsumed&&followed.Actors.Single(x=>x.Id==thief).X==2
                    &&followed.Actors.Single(x=>x.Id==thief).Y==0&&followed.TacticalMoves.Last().Kind==TacticalMoveKind.Press
                    &&followed.TacticalMoves.Last().CostPaid==5&&CampRepoRuntime(followed).RepositionBudgetRemaining==2,
                    "Actual Press did not follow into the vacated space using its separate allowance.");
                CampRepoCommit(s,Tac(s,CommandKind.TacticalStep,x:0,y:1),commands);Require(CampRepoRuntime(s.Capture()).RepositionBudgetRemaining==2,"Ordinary continuation changed remaining special budget.");
                CampRepoCommit(s,Tac(s,CommandKind.EndRegularTurn),commands);Require(CampRepoRuntime(s.Capture()).RepositionTurnOrdinal==-1
                    &&CampRepoRuntime(s.Capture()).RepositionBudgetRemaining==0,"Own End retained an unused special route.");
                CampRepoAdvance(s,soldier,commands:commands);Require(CampRepoRuntime(s.Capture()).RepositionRechargeRemaining==1,"First owner Start did not tick recharge.");
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),Tac(s,CommandKind.ActivateTacticalReposition));
                CampRepoAdvance(s,soldier,true,commands);Require(CampRepoRuntime(s.Capture()).RepositionRechargeRemaining==0,"Second owner Start did not restore legal readiness.");
                CampRepoCommit(s,Tac(s,CommandKind.ActivateTacticalReposition),commands);CampRepoCommit(s,Tac(s,CommandKind.TacticalRepositionStep,x:0,y:2),commands);
                CampRepoCommit(s,Tac(s,CommandKind.EndRegularTurn),commands);
                CampRepoReplay(seed,initial,commands,checkpointCount,checkpoint,Bytes(s),directory);
                File.WriteAllText(Path.Combine(directory,"campfire-reposition-press-boundary.txt"),
                    "GENUINE explicit controlled-party-hit scenario: actual Thief own-turn shortsword hit against actual Soldier arms the source-permitted one-target Press, then actual Reposition preserves its follow. It is not hostile-target discovery or an enemy Press/ranged/Overwatch grant. No targeting, faction, equipment, HP, Action or source ownership was mutated.\n");
            });
        }
    }
}
#endif
