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
        private static void AddCampfireApproachPoisonCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_approach_real_watch_and_ordinary_poison",()=>{
                var p=CampfireSourceScenario.CreateApproachPolicy();var sim=World(p);string actor=CampfireSourceRosterContent.Thief;
                var begin=EntryOptions(p,sim,actor).Single(c=>c.Kind==CommandKind.BeginPoisonPreparation);EntryCommit(sim,begin);
                Require(sim.Capture().SourcePoison.Doses.Count==0,"Beginning the Watch created poison early.");
                EntrySave(sim,Path.Combine(directory,"approach-watch-pending.ddsave"));var restored=EntryCopy(sim);
                var clock=EntryOptions(p,sim,actor,true).Single(c=>c.Kind==CommandKind.AdvanceClock);EntryCommit(sim,clock);EntryCommit(restored,clock);
                Require(Bytes(sim).SequenceEqual(Bytes(restored))&&sim.Capture().SourcePoison.Doses.Count==3
                    &&sim.Capture().RuleClock==new RuleTime(28800),"Real secured Watch failed completion, resource output or restore.");
                // The actual one-handed shortsword already leaves a free coating hand; retain it.
                var s=sim.Capture();int index=s.WorldSchedule.Order.ToList().IndexOf(actor);long slot=s.WorldSchedule.SlotAt(s.RuleClock);
                long ordinal=index>slot?index:index+((slot-index)/s.WorldSchedule.Order.Count+1)*s.WorldSchedule.Order.Count;
                EntryClockTo(p,sim,actor,s.WorldSchedule.Start(ordinal));
                var coat=EntryOptions(p,sim,actor).First(c=>c.Kind==CommandKind.ApplyPreparedPoison);var before=sim.Capture();
                var cost=sim.QueryCommand(EntryGrant(coat),coat).Costs;
                Require(cost.Any(c=>c.Kind=="bonus-action"&&c.Amount==1)&&!cost.Any(c=>c.Kind=="action"),"Ordinary coating invented an additional Action.");
                EntryCommit(sim,coat);var pending=sim.Capture().SourceApproach.PendingActivity;
                Require(pending!=null&&pending.BonusActionPaid&&!pending.ActionPaid&&pending.DueAt==before.RuleClock.AddSeconds(6)
                    &&sim.Capture().SourcePoison.Coatings.Count==0,"Ordinary coating failed real six-second Bonus Action work.");
                EntrySave(sim,Path.Combine(directory,"approach-coating-pending.ddsave"));restored=EntryCopy(sim);
                clock=EntryOptions(p,sim,actor,true).Single(c=>c.Kind==CommandKind.AdvanceClock);EntryCommit(sim,clock);EntryCommit(restored,clock);
                var coating=sim.Capture().SourcePoison.Coatings.Single();
                Require(coating.At==pending.DueAt&&coating.ExpiresAt==pending.DueAt.AddSeconds(60)
                    &&Bytes(sim).SequenceEqual(Bytes(restored)),"Coating expiry started before completion or restored differently.");
                var bytes=Bytes(sim);Require(sim.Execute(EntryGrant(coat),coat).Outcome==Outcome.Duplicate&&Bytes(sim).SequenceEqual(bytes),"Coating retry duplicated payment or result.");
                EntryBegin(p,sim,actor);Require(sim.Capture().SourcePoison.Coatings.Single().Present,"Leaving preparation silently discarded real coating.");
                EntrySave(sim,Path.Combine(directory,"approach-prepared-coating.ddsave"));EntryReplay(sim);
            });
        }
    }
}
#endif
