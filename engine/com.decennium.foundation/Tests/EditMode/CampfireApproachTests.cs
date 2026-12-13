#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private const string ApproachSoldier="camp.party.soldier",ApproachShield="camp.party.soldier.shield.1";
        private static PortableEquipmentRecord ApproachShieldState(Snapshot s)=>s.PortableEquipment.Single(x=>x.Id==ApproachShield);
        private static RepeatingCrossbowRecord ApproachCrossbow(Snapshot s)=>s.RepeatingCrossbows.Single(x=>x.Id==CampfireSourceRosterContent.SoldierWeaponId);
        private static int ApproachReserve(Snapshot s)=>s.AmmunitionLots.Single(x=>x.Id==CampfireSourceRosterContent.SoldierAmmoLotId).AvailableQuantity;
        private static WorldIntervalRecord ApproachInterval(Snapshot s)=>s.WorldIntervals.Single(x=>x.ActorId==ApproachSoldier);
        private static Authority ApproachAuthority(Command c)=>c.Kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority():CampfireSourceScenario.PlayerAuthority();
        private static Command ApproachChoice(TestOnlySharedWorldPolicy policy,Simulation sim,CommandKind kind,Func<Command,bool> pick=null,bool admitted=true)
        {
            var snapshot=sim.Capture();var player=CampfireSourceScenario.PlayerAuthority();
            var choice=policy.DiscoverCommands(snapshot,player,ApproachSoldier).FirstOrDefault(c=>c.Kind==kind&&(pick==null||pick(c))
                &&(!admitted||sim.QueryCommand(player,c).Admissible));
            Require(choice!=null,"Missing genuine preparation option: "+kind+" at "+snapshot.RuleClock);return choice;
        }
        private static void ApproachCommit(Simulation sim,Command command)
        {
            var bytes=Bytes(sim);var authority=ApproachAuthority(command);var query=sim.QueryCommand(authority,command);
            Require(query.Supported&&query.Admissible&&bytes.SequenceEqual(Bytes(sim)),"Preparation query refused or mutated "+command.Kind+": "+query.Code);
            var result=sim.Execute(authority,command);Require(result.Outcome==Outcome.Committed,"Preparation command refused "+command.Kind+": "+result.Code);
        }
        private static Command ApproachClock(Simulation sim,long numerator,long denominator=1)
        {
            var s=sim.Capture();return new Command("camp.approach.test.clock."+(s.Revision+1),ApproachSoldier,s.Revision,CommandKind.AdvanceClock,
                x:checked((int)numerator),y:checked((int)denominator));
        }
        private static void ApproachAdvance(Simulation sim,long numerator,long denominator=1)=>ApproachCommit(sim,ApproachClock(sim,numerator,denominator));
        private static void ApproachOwnStart(Simulation sim,bool next=false)
        {
            var s=sim.Capture();var interval=ApproachInterval(s);long ordinal=interval.LastStart;
            if(ordinal<0)ordinal=s.WorldSchedule.Order.ToList().IndexOf(ApproachSoldier);
            else if(next||s.WorldSchedule.Start(ordinal)<s.RuleClock)ordinal+=s.WorldSchedule.Order.Count;
            var at=s.WorldSchedule.Start(ordinal);if(at==s.RuleClock)return;
            var delta=RuleTime.FromFraction((BigInteger)at.Numerator*s.RuleClock.Denominator-(BigInteger)s.RuleClock.Numerator*at.Denominator,
                (BigInteger)at.Denominator*s.RuleClock.Denominator);
            ApproachAdvance(sim,delta.Numerator,delta.Denominator);
            var now=sim.Capture();Require(now.RuleClock==at&&ApproachInterval(now).LastStart==ordinal,"Clock did not reach the Soldier's exact real Start.");
        }
        private static void ApproachReject(Simulation sim,Command command,Authority authority=null)
        {
            var bytes=Bytes(sim);authority=authority??ApproachAuthority(command);var query=sim.QueryCommand(authority,command);
            Require(!query.Admissible&&bytes.SequenceEqual(Bytes(sim)),"Illegal preparation query was admitted or changed native bytes.");
            var result=sim.Execute(authority,command);
            Require(result.Outcome==Outcome.Rejected&&bytes.SequenceEqual(Bytes(sim)),"Illegal preparation input changed native bytes: "+result.Code);
        }
        private static void ApproachDuplicate(Simulation sim,Command original)
        {
            var bytes=Bytes(sim);var result=sim.Execute(ApproachAuthority(original),original);
            Require(result.Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(sim)),"Exact preparation retry replayed payment, time, physical outcome or RNG.");
        }
        private static void ApproachPending(Simulation sim,Command command,int seconds,bool action)
        {
            var before=sim.Capture();var query=sim.QueryCommand(ApproachAuthority(command),command);
            Require(query.Costs.Any(x=>x.Kind=="active-seconds"&&x.Amount==seconds)
                &&query.Costs.Any(x=>x.Kind=="action"&&x.Amount==1)==action,"Preparation query omitted the actual duration or Action cost.");
            ApproachCommit(sim,command);var after=sim.Capture();var pending=after.SourceApproach.PendingActivity;
            Require(pending!=null&&pending.Command.Id==command.Id&&pending.Revision==after.Revision
                &&pending.StartedAt==before.RuleClock&&pending.DueAt==before.RuleClock.AddSeconds(seconds)
                &&pending.ActionPaid==action&&!pending.BonusActionPaid&&after.RuleClock==before.RuleClock
                &&after.RandomState==before.RandomState,"Preparation did not retain one truthful unpaid-result pending activity.");
            if(action)Require(ApproachInterval(after).ActionSpent,"Pending Action activity did not pay the existing actor interval.");
            ApproachDuplicate(sim,command);
        }
        private static Simulation ApproachRestore(Simulation sim,string path)
        {
            new FileSaveStore().Save(path,sim.Capture());var restored=new FileSaveStore().Load(path);
            var copy=new Simulation(CampfireSourceScenario.CreateApproachPolicy(),restored,ExecutionProfile.Laboratory);
            Require(Bytes(sim).SequenceEqual(Bytes(copy)),"Pending preparation save/restore changed canonical native bytes.");return copy;
        }
        private static void ApproachCompleted(Simulation sim,Command command)
        {
            var s=sim.Capture();var row=s.SourceApproach.Activities.Single(x=>x.Command.Id==command.Id);
            Require(s.SourceApproach.PendingActivity==null&&row.Status==SourceApproachActivityStatus.Completed&&row.EndedAt==row.DueAt,
                "Preparation completion was early, late, duplicated or left pending.");
        }
        private static void AddCampfireApproachCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_approach_preparation_lifecycle",()=>{
                var policy=CampfireSourceScenario.CreateApproachPolicy();var sim=World(policy);var initial=sim.Capture();
                Require(initial.WireSchemaVersion==133&&initial.TestOnly&&initial.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation
                    &&initial.Encounter==null&&initial.Revision==0&&initial.SourceApproach.PendingActivity==null
                    &&ApproachCrossbow(initial).LoadedBoltLots.Count==0&&ApproachReserve(initial)==30
                    &&ApproachCrossbow(initial).HeldBy==ApproachSoldier&&ApproachCrossbow(initial).GripHands==1
                    &&ApproachShieldState(initial).Placement==PortablePlacement.Worn
                    &&CampfireSourceScenario.Enemies.All(id=>!CampfireApproachProfile.IsLocal(initial,id)),"Source133 genesis supplied combat, loaded ammunition or local enemies before preparation.");
                ApproachReject(sim,ApproachChoice(policy,sim,CommandKind.DoffPortableShield,c=>c.Target==ApproachShield,admitted:false));
                ApproachOwnStart(sim);
                ApproachReject(sim,ApproachChoice(policy,sim,CommandKind.ReloadRepeatingCrossbow,admitted:false));
                var doff=ApproachChoice(policy,sim,CommandKind.DoffPortableShield,c=>c.Target==ApproachShield);
                ApproachReject(sim,doff,CampfireSourceScenario.EnemyAuthority());
                ApproachPending(sim,doff,6,true);
                Require(ApproachShieldState(sim.Capture()).Placement==PortablePlacement.Worn,"Shield changed at activity start rather than completion.");
                var pending=sim.Capture();ApproachReject(sim,new Command("camp.approach.illegal.concurrent",ApproachSoldier,pending.Revision,CommandKind.DoffPortableShield,ApproachShield));
                ApproachAdvance(sim,5);
                Require(sim.Capture().SourceApproach.PendingActivity!=null&&ApproachShieldState(sim.Capture()).Placement==PortablePlacement.Worn,"Shield was removed before six real seconds elapsed.");
                var doffCopy=ApproachRestore(sim,Path.Combine(directory,"approach-doff-pending.ddsave"));
                var finish=ApproachClock(sim,1);ApproachCommit(sim,finish);ApproachCommit(doffCopy,finish);
                Require(Bytes(sim).SequenceEqual(Bytes(doffCopy)),"Restored pending shield activity completed differently.");ApproachCompleted(sim,doff);
                Require(ApproachShieldState(sim.Capture()).Placement==PortablePlacement.Carried&&ApproachShieldState(sim.Capture()).HeldHands==1
                    &&sim.Capture().Lives.Single(x=>x.ActorId==ApproachSoldier).HeldItems.Contains(ApproachShield),"Completed doff did not leave the actual shield held.");
                var drop=ApproachChoice(policy,sim,CommandKind.HandlePortableEquipment,c=>c.Target==ApproachShield&&c.Inventory.Handling==HandlingKind.Drop);
                ApproachPending(sim,drop,1,false);ApproachAdvance(sim,1,2);
                Require(ApproachShieldState(sim.Capture()).Placement==PortablePlacement.Carried,"One-second drop resolved early.");
                ApproachAdvance(sim,1,2);ApproachCompleted(sim,drop);
                Require(ApproachShieldState(sim.Capture()).Placement==PortablePlacement.Ground
                    &&!sim.Capture().Lives.Single(x=>x.ActorId==ApproachSoldier).HeldItems.Contains(ApproachShield),"Completed drop did not free the actual loading hand.");
                ApproachReject(sim,ApproachChoice(policy,sim,CommandKind.ReloadRepeatingCrossbow,admitted:false));
                ApproachOwnStart(sim);var reload=ApproachChoice(policy,sim,CommandKind.ReloadRepeatingCrossbow);
                Require(reload.Ranged.Amount==5&&sim.QueryCommand(CampfireSourceScenario.PlayerAuthority(),reload).Costs.Any(x=>x.Kind=="ammunition"&&x.Amount==5),"Reload did not reserve the actual five available bolts.");
                ApproachPending(sim,reload,6,true);
                Require(ApproachCrossbow(sim.Capture()).LoadedBoltLots.Count==0&&ApproachReserve(sim.Capture())==30,"Reload transferred ammunition before completion.");
                ApproachAdvance(sim,5);
                Require(ApproachCrossbow(sim.Capture()).LoadedBoltLots.Count==0&&ApproachReserve(sim.Capture())==30,"Reload created partial or premature ammunition at five seconds.");
                var reloadCopy=ApproachRestore(sim,Path.Combine(directory,"approach-reload-pending.ddsave"));
                finish=ApproachClock(sim,1);ApproachCommit(sim,finish);ApproachCommit(reloadCopy,finish);ApproachCompleted(sim,reload);
                var ready=sim.Capture();Require(ApproachCrossbow(ready).LoadedBoltLots.Count==5&&ApproachReserve(ready)==25
                    &&ready.Encounter==null&&ready.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation
                    &&ready.RandomState==initial.RandomState&&Bytes(sim).SequenceEqual(Bytes(reloadCopy)),"Completed real reload failed exact5/25 or changed encounter/RNG/restore continuation.");
                ApproachDuplicate(sim,reload);new FileSaveStore().Save(Path.Combine(directory,"approach-loaded-five-reserve25.ddsave"),ready);
                var replay=World(CampfireSourceScenario.CreateApproachPolicy());foreach(var receipt in ready.Receipts)ApproachCommit(replay,CommandHistory.Read(receipt));
                Require(Bytes(sim).SequenceEqual(Bytes(replay)),"Preparation receipts did not independently replay to exact native bytes.");

                var cancelPolicy=CampfireSourceScenario.CreateApproachPolicy();var cancelled=World(cancelPolicy);ApproachOwnStart(cancelled);
                var cancelledDoff=ApproachChoice(cancelPolicy,cancelled,CommandKind.DoffPortableShield,c=>c.Target==ApproachShield);
                ApproachPending(cancelled,cancelledDoff,6,true);ApproachAdvance(cancelled,2);
                var beforeCancel=cancelled.Capture();var cancel=ApproachChoice(cancelPolicy,cancelled,CommandKind.CancelCampfireActivity);
                ApproachCommit(cancelled,cancel);var afterCancel=cancelled.Capture();
                Require(afterCancel.SourceApproach.PendingActivity==null&&afterCancel.SourceApproach.Activities.Single().Status==SourceApproachActivityStatus.Cancelled
                    &&afterCancel.RuleClock==beforeCancel.RuleClock&&ApproachInterval(afterCancel).ActionSpent
                    &&ApproachShieldState(afterCancel).Placement==PortablePlacement.Worn&&ApproachCrossbow(afterCancel).LoadedBoltLots.Count==0
                    &&ApproachReserve(afterCancel)==30&&afterCancel.RandomState==initial.RandomState,"Cancellation refunded time/Action, invented an outcome or retained reservation.");
                ApproachDuplicate(cancelled,cancel);ApproachDuplicate(cancelled,cancelledDoff);
                ApproachReject(cancelled,ApproachChoice(cancelPolicy,cancelled,CommandKind.DoffPortableShield,c=>c.Target==ApproachShield,admitted:false));
                ApproachRestore(cancelled,Path.Combine(directory,"approach-cancelled-activity.ddsave"));
                ApproachOwnStart(cancelled,true);var resumed=ApproachChoice(cancelPolicy,cancelled,CommandKind.DoffPortableShield,c=>c.Target==ApproachShield);
                ApproachPending(cancelled,resumed,6,true);ApproachAdvance(cancelled,6);ApproachCompleted(cancelled,resumed);
                Require(cancelled.Capture().SourceApproach.Activities.Count==2&&ApproachShieldState(cancelled.Capture()).Placement==PortablePlacement.Carried,
                    "Normal later Start failed to permit a newly paid activity after cancellation.");
            });
        }
    }
}
#endif
