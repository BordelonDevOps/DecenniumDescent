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
        private static void AddCampfireTacticalMeleeCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_tactical_melee",()=>{
                const string thief=CampfireSourceRosterContent.Thief,soldier=CampfireSourceRosterContent.Soldier,
                    paladin=CampfireSourceRosterContent.Paladin;
                string target=CampfireSourceScenario.Enemies[2];
                TestOnlySharedWorldPolicy policy=null;
                Simulation sim=null;
                uint seed=0;
                Command Find(string actor,CommandKind kind,Func<Command,bool> match=null)
                {
                    var grant=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority()
                        :CampfireSourceScenario.Enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
                    var c=policy.DiscoverCommands(sim.Capture(),grant,actor)
                        .FirstOrDefault(x=>x.Kind==kind&&(match==null||match(x))&&sim.QueryCommand(grant,x).Admissible);
                    Require(c!=null,"Missing "+kind+" for "+actor+" at seed "+seed+" r"+sim.Capture().Revision);
                    return c;
                }
                void Play(Command c)
                {
                    var result=sim.Execute(EntryGrant(c),c);
                    Require(result.Outcome==Outcome.Committed,c.Kind+" failed at r"+c.ExpectedRevision+" with "+result.Code);
                }
                void Start(uint random,string actor)
                {
                    seed=random;
                    policy=CampfireSourceScenario.CreateTacticalPolicy(seed);
                    sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    Play(Find(actor,CommandKind.BeginCampfireApproach));
                }
                void Walk(string actor,string route)
                {
                    foreach(char ch in route){
                        int dx=ch=='W'?-1:ch=='E'?1:0,dy=ch=='N'?1:ch=='S'?-1:0;
                        Play(Find(actor,CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==dx&&c.Y==dy));
                        while(sim.Capture().WorldTraversals.Length!=0)Play(Find(actor,CommandKind.AdvanceClock));
                    }
                }
                void Guard(string actor)
                {
                    if(sim.Capture().MercyPending!=null)
                        Play(Find(actor,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0));
                    Play(Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded));
                }
                void HoldUntil(string actor)
                {
                    for(int i=0;i<21;i++){
                        var turn=sim.Capture().Encounter;
                        if(i>0)Guard(turn.CurrentActor);
                        if(turn.CurrentActor==actor&&turn.Round==2)return;
                        Play(Find(turn.CurrentActor,CommandKind.EndRegularTurn));
                    }
                    throw new InvalidOperationException("Round 2 did not reach "+actor);
                }
                void Declare(string actor)
                {
                    Play(Find(actor,CommandKind.DeclareCampfireOpening,c=>c.Target==target
                        &&c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon
                        &&c.CampfireOpening.Intent.Combat.WeaponAbility==(actor==thief?CharacterAbility.Dexterity:CharacterAbility.Strength)
                        &&c.CampfireOpening.Intent.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome
                        &&c.CampfireOpening.Intent.Combat.PressInstruction==PressHitInstruction.KeepExisting));
                }
                CampfireAttackPreview Commit(Command attack,bool hidden=false)
                {
                    var raw=Bytes(sim);
                    var game=new CampfireSourceSession(seed:seed,saved:raw,fullReplay:true);
                    var legal=game.Options(attack.Actor).Single(c=>c.Id==attack.Id&&c.Target==attack.Target&&c.Kind==attack.Kind);
                    var preview=game.PreviewAttack(legal);
                    Require(preview!=null&&preview.TargetId==target&&preview.Exact!=hidden&&game.PreviewAttack(attack)==null
                        &&ReferenceEquals(preview,game.PreviewAttack(legal))&&raw.SequenceEqual(game.Save()),
                        "Forecast unavailable, disclosed to a foreign command or changed the session.");
                    Play(attack);
                    Require(game.SubmitPlayer(legal).Outcome==Outcome.Committed&&game.PreviewAttack(legal)==null
                        &&game.Save().SequenceEqual(Bytes(sim)),"Stale forecast or divergent replay after preview.");
                    var s=sim.Capture();
                    var rolled=s.SourceSmite.PendingHit?.Attack??s.MeleeAttacks.Single(x=>x.Revision==s.Revision).Attack;
                    if(hidden){
                        Require(preview.HitBasisPoints==-1&&preview.Modifier==0&&preview.ArmorClass==0
                            &&!preview.Advantage&&!preview.Disadvantage&&preview.Position.Bonus==0
                            &&preview.AbilityLabel==""&&preview.PercentText=="Odds unavailable","Hidden result leaked.");
                    }else{
                        int hits=Enumerable.Range(1,20).Count(face=>PlaytestRolls.AttackRoll(face,rolled.Modifier,rolled.ArmorClass).Hit);
                        int expected=preview.Advantage?10000-25*(20-hits)*(20-hits):preview.Disadvantage?25*hits*hits:500*hits;
                        Require(preview.HitBasisPoints==expected&&preview.Modifier==rolled.Modifier&&preview.ArmorClass==rolled.ArmorClass
                            &&(rolled.Second!=0)==(preview.Advantage||preview.Disadvantage),"Forecast differs from committed roll.");
                    }
                    return preview;
                }

                // Matched hidden and failed Hide traces must disclose the same forecast.
                CampfireAttackPreview previous=null;
                foreach(uint random in new uint[]{19,9,816}){
                    Start(random,thief);
                    Play(Find(thief,CommandKind.AdvanceClock));Play(Find(thief,CommandKind.Hide));
                    Play(Find(thief,CommandKind.AdvanceClock));Walk(thief,"NWWWNNNNNNEEEES");
                    if(random==816)Walk(soldier,"EEEEEENNN");
                    Declare(thief);
                    if(random==816){
                        Guard(soldier);Play(Find(soldier,CommandKind.EndRegularTurn));
                    }
                    Guard(thief);
                    var intended=sim.Capture().SourceApproach.Opening.Intent;
                    var preview=Commit(Find(thief,CommandKind.AttackMeleeWeapon,c=>c.Id==intended.Id),true);
                    var attack=sim.Capture().MeleeAttacks.Single();
                    Require(attack.Attack.Modifier==8&&attack.Damage.Provenance.Source.AttackModifier==8
                        &&(attack.Attack.Second!=0)==(random!=9),"Prepared modifier stacked, changed stealth, or was omitted.");
                    if(previous!=null)Require(preview.Reason==previous.Reason&&preview.Cover==previous.Cover
                        &&preview.PercentText==previous.PercentText,"Private Hide success can be distinguished.");
                    previous=preview;
                }

                // The enemy leaves the Thief's reach. Its departure cell, still
                // opposite a staged loaded Soldier, owns the only attack forecast.
                HoldUntil(target);
                Play(Find(target,CommandKind.TacticalStep,c=>c.X==7&&c.Y==8));
                var pending=TestOnlyClubAttackPolicy.PendingMove(sim.Capture());
                Require(pending!=null&&pending.Reactors.Contains(thief),"No genuine opportunity at the departure pose.");
                var oa=Commit(Find(thief,CommandKind.RespondOpportunityAttack,c=>c.Combat.Choice
                    &&c.Combat.WeaponAbility==CharacterAbility.Dexterity&&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome));
                var reaction=sim.Capture().MeleeAttacks.Single(x=>x.Opportunity);
                Require(oa.Position.Pincer&&!oa.Position.Prepared&&oa.Modifier==8&&reaction.TargetId==target
                    &&reaction.Damage.Provenance.Source.AttackModifier==oa.Modifier
                    &&!sim.Capture().TacticalActors.Single(a=>a.ActorId==thief).ReactionAvailable,
                    "Opportunity forecast lost its actual target, double-counted support or failed to pay Reaction.");
                EntrySave(sim,Path.Combine(directory,"tactical-melee-opportunity.ddsave"));

                Start(210,paladin);Walk(paladin,"WWNNNNEEEEEENNN");Play(Find(paladin,CommandKind.AdvanceClock));
                Declare(paladin);Guard(paladin);
                var before=Bytes(sim);
                var blade=Commit(Find(paladin,CommandKind.AttackMeleeWeapon,c=>c.Target==target));
                var frozen=sim.Capture().SourceSmite.PendingHit;
                Require(blade.Position.Prepared&&blade.Position.Bonus==2&&blade.AbilityLabel=="STR"
                    &&frozen!=null&&frozen.WeaponSource.AttackModifier==blade.Modifier,"Smite failed to retain prepared roll.");
                EntrySave(sim,Path.Combine(directory,"tactical-melee-smite.ddsave"));
                Play(Find(paladin,CommandKind.ResolveMercifulSmite,c=>c.MercifulSmite.RpPaid==1));
                var paid=sim.Capture().MeleeAttacks.Single();
                Require(paid.Attack.SameAs(frozen.Attack)&&paid.Damage.Smite?.RpPaid==1
                    &&paid.Damage.Provenance.Source.AttackModifier==blade.Modifier&&Bytes(sim).SequenceEqual(
                        new CampfireSourceSession(seed:seed,saved:Bytes(sim),fullReplay:true).Save()),
                    "Smite continuation changed modifiers, rerolled the hit or diverged under strict replay.");

                // Two actual opponents flank the Paladin from (8,7) and (6,8).
                sim=new Simulation(policy,new SnapshotCodec().Decode(before),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Play(Find(paladin,CommandKind.DiscardCampfireOpening));
                string enemy=CampfireSourceScenario.Enemies[0];
                HoldUntil(enemy);
                Play(Find(enemy,CommandKind.AttackCreatureFeature,c=>c.Target==paladin));
                var hostile=sim.Capture().MeleeAttacks.Single();
                Require(hostile.Attack.Modifier==7&&hostile.Damage.Provenance.Source.AttackModifier==7
                    &&hostile.Damage.Provenance.Source.BaseDamageModifier==2,"Heavy Blow lost its pincer or gained bonus damage.");
            });
        }
    }
}
#endif
