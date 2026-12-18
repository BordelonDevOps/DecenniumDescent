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
        private static void AddCampfireCommanderOpportunityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_commander_assessment_opportunity",()=>{
                const uint seed=7;
                const string soldier=CampfireSourceRosterContent.Soldier,thief=CampfireSourceRosterContent.Thief;
                string dwarf=CampfireSourceScenario.Enemies[0];
                var policy=CampfireSourceScenario.CreateCommanderPolicy(seed);
                var sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Command Find(string actor,CommandKind kind,Func<Command,bool> match=null)
                {
                    var grant=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority():
                        CampfireSourceScenario.Enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
                    return policy.DiscoverCommands(sim.Capture(),grant,actor)
                        .FirstOrDefault(c=>c.Kind==kind&&(match==null||match(c))&&sim.QueryCommand(grant,c).Admissible);
                }
                void Play(Command c)
                {
                    Require(c!=null,"Missing opportunity command at r"+sim.Capture().Revision);
                    var result=sim.Execute(EntryGrant(c),c);
                    Require(result.Outcome==Outcome.Committed,c.Kind+" at "+c.ExpectedRevision+" failed "+result.Code);
                }
                void Walk(string actor,string steps)
                {
                    foreach(char step in steps) {
                        int dx=step=='E'?1:step=='W'?-1:0,dy=step=='N'?1:0;
                        Play(Find(actor,CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==dx&&c.Y==dy));
                        while(sim.Capture().WorldTraversals.Length!=0)Play(Find(actor,CommandKind.AdvanceClock));
                    }
                }
                void Guard(string actor)
                {
                    if(actor==CampfireSourceRosterContent.Paladin)
                        Play(Find(actor,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0));
                    Play(Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded));
                }
                void Restore(byte[] bytes)
                {
                    policy=CampfireSourceScenario.CreateCommanderPolicy(seed);
                    sim=new Simulation(policy,new SnapshotCodec().Decode(bytes),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    Require(bytes.SequenceEqual(Bytes(sim)),"Commander checkpoint changed on restore.");
                }
                void Depart()
                {
                    Play(Find(soldier,CommandKind.EndRegularTurn));
                    Guard(dwarf);
                    Play(Find(dwarf,CommandKind.TacticalStep,c=>c.X==8&&c.Y==8));
                    var pending=TestOnlyClubAttackPolicy.PendingMove(sim.Capture());
                    Require(pending?.ActorId==dwarf&&pending.Reactors.SequenceEqual(new[]{thief}),
                        "The marked dwarf must leave the chosen Thief's reach.");
                }
                Command Swing()=>Find(thief,CommandKind.RespondOpportunityAttack,c=>c.Combat.Choice
                    &&c.Combat.WeaponAbility==CharacterAbility.Dexterity&&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome);

                // Stand beside Dwarf 1 and establish actual Soldier sight through the east lane.
                Play(Find(thief,CommandKind.BeginCampfireApproach));
                Walk(thief,"EEEEENNNNW");
                Walk(soldier,"EEEEEEEEE");
                Play(Find(thief,CommandKind.DeclareCampfireOpening,
                    c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon&&c.CampfireOpening.Intent.Target==""));
                Play(Find(thief,CommandKind.DiscardCampfireOpening));
                for(int turn=0;turn<20;turn++) {
                    var encounter=sim.Capture().Encounter;
                    Guard(encounter.CurrentActor);
                    if(encounter.Round==2&&encounter.CurrentActor==soldier)break;
                    Play(Find(encounter.CurrentActor,CommandKind.EndRegularTurn));
                }
                var checkpoint=Bytes(sim);
                Depart();
                Play(Swing());
                var control=sim.Capture().MeleeAttacks.Single().Attack;
                Require(control.Selected==1&&control.Modifier==6&&!control.Hit,"Missing unassessed control miss.");

                Restore(checkpoint);
                var assess=Find(soldier,CommandKind.TacticalAssessment,c=>c.Target==dwarf&&c.Combat.WeaponId==thief);
                Play(assess);
                Depart();
                var pendingBytes=Bytes(sim);
                EntrySave(sim,Path.Combine(directory,"commander-assessed-opportunity.ddsave"));
                var swing=Swing();
                Require(swing!=null&&pendingBytes.SequenceEqual(Bytes(sim)),"Query consumed the offered benefit.");
                Play(Find(thief,CommandKind.RespondOpportunityAttack,c=>!c.Combat.Choice));
                var declined=sim.Capture();
                Require(declined.TacticalAssessments.Single().Status==TacticalAssessmentStatus.Active
                    &&declined.WorldIntervals.Single(x=>x.ActorId==thief).ReactionAvailable&&declined.MeleeAttacks.Length==0,
                    "Declining spent the reaction or the assessment.");

                Restore(pendingBytes);
                Play(swing);
                var settled=sim.Capture();
                var miss=settled.MeleeAttacks.Single();
                var consumed=settled.TacticalAssessments.Single();
                Require(miss.Opportunity&&miss.AttackerId==thief&&miss.TargetId==dwarf&&!miss.Attack.Hit
                    &&miss.Attack.Selected==control.Selected&&miss.Attack.RandomBefore==control.RandomBefore
                    &&miss.Attack.Modifier==control.Modifier+1&&miss.Attack.ArmorClass==control.ArmorClass
                    &&consumed.Id==assess.Id&&consumed.Status==TacticalAssessmentStatus.Consumed&&consumed.ResolutionId==miss.Id
                    &&settled.TacticalAttackAudits.Single(x=>x.AttackId==miss.Id).ConsumedEffectIds.SequenceEqual(new[]{consumed.Id})
                    &&!settled.WorldIntervals.Single(x=>x.ActorId==thief).ReactionAvailable,
                    "The missed opportunity did not consume exactly the +1 for the assessed enemy and designated ally.");
                var terminal=Bytes(sim);
                Require(sim.Execute(EntryGrant(swing),swing).Outcome==Outcome.Duplicate&&terminal.SequenceEqual(Bytes(sim)),
                    "Retry rerolled the reaction.");
                var strict=new CampfireSourceSession(seed:seed,saved:pendingBytes,fullReplay:true);
                Require(strict.SubmitPlayer(swing).Outcome==Outcome.Committed&&terminal.SequenceEqual(strict.Save()),
                    "Full replay diverged after the pending opportunity.");
            });
        }
    }
}
#endif
