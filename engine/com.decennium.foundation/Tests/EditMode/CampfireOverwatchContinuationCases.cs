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
        private static void AddCampfireOverwatchContinuationCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_overwatch_actual_two_targets_and_five_paths",()=>{
                uint seed=CampOwTwoHitSeed();var policy=CampfireSourceScenario.CreateOverwatchPolicy(seed);var codec=new SnapshotCodec();
                var initial=Bytes(World(policy));var commands=new List<Command>();var s=CampOwLoaded(seed,commands);
                CampOwCommit(s,CampOwDesignation(s),commands);CampOwTrigger(s,0,3,3,commands);
                byte[] checkpoint=Bytes(s);int checkpointCount=commands.Count;
                var pending=s.Capture().OverwatchOffers.Single(x=>x.Status==OverwatchOfferStatus.Pending);
                Require(pending.MoveId==s.Capture().TacticalMoves.Last().Id&&s.Capture().TacticalMoves.Last().Status==TacticalMoveStatus.Completed,
                    "Overwatch offer did not retain the actual completed movement occurrence.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-pending-response.ddsave"),s.Capture());
                CampOwCommit(s,OverwatchResponse(s,true),commands);var pendingRider=Bytes(s);
                Require(pendingRider.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(pendingRider),ExecutionProfile.Laboratory))),"Actual pending rider failed strict restore.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-pending-rider.ddsave"),s.Capture());
                CampOwCommit(s,OverwatchRiderCommand(s,OverwatchRider.Snare),commands);
                CampHealingAdvance(s,CampfireSourceRosterContent.Soldier,commands:commands,beneficiarySelection:CampOwBeneficiaries());
                CampOwCommit(s,CampOwDesignation(s),commands);CampOwTrigger(s,1,4,2,commands);
                CampOwCommit(s,OverwatchResponse(s,true),commands);CampOwCommit(s,OverwatchRiderCommand(s,OverwatchRider.Bleed),commands);
                Require(s.Capture().RangedAttacks.Select(x=>x.TargetId).Distinct().Count()==2
                    &&s.Capture().RangedAttacks.All(x=>x.AttackerId==CampfireSourceRosterContent.Soldier)
                    &&s.Capture().RepeatingCrossbows.Single().LoadedBoltLots.Count==3&&s.Capture().AmmunitionLots.Single().AvailableQuantity==25,
                    "Two real targets were aliased or original finite ammunition was fabricated.");
                var bleed=s.Capture().PeriodicRiders.Single(x=>x.OwnerId==CampfireSourceRosterContent.Soldier);
                CampHealingAdvance(s,CampfireSourceScenario.Enemies[1],true,commands,CampOwBeneficiaries());
                Require(!s.Capture().PeriodicRiders.Single(x=>x.Id==bleed.Id).Present
                    &&s.Capture().PeriodicRiderEvents.Count(x=>x.Kind==PeriodicRiderEventKind.Tick&&x.RiderId==bleed.Id)==1,
                    "Actual Overwatch Bleed did not tick once at its target's next regular Start.");
                CampOwCommit(s,Tac(s,CommandKind.EndRegularTurn),commands);
                CampOwReplay(seed,initial,commands,checkpointCount,checkpoint,Bytes(s),directory);
            });
        }
    }
}
#endif
