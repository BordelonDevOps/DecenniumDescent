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
        private static int CampDivineConviction(Snapshot s)=>s.CampfireResources.Single(x=>x.ActorId==CampfireSourceRosterContent.Cleric&&x.ResourceId=="cleric.conviction").Current;
        private static Command CampDivine(Simulation s,string target=null)
            =>new Command("camp.divine."+(s.Capture().Revision+1),CampfireSourceRosterContent.Cleric,s.Capture().Revision,CommandKind.UseDivineSmite,target??CampfireSourceScenario.Enemies[0]);
        private static void CampDivineCommit(Simulation s,Command c,List<Command> commands=null,Authority authority=null)
        {
            authority=authority??CampSourceAuthority(c.Actor);var bytes=Bytes(s);var q=s.QueryCommand(authority,c);
            var a=s.AssessCommandFactsV1(authority,c,s.Capture().Revision);
            Require(q.Supported&&q.Admissible&&a.Admissible&&bytes.SequenceEqual(Bytes(s)),"Divine Smite read rejected/mutated "+c.Kind+": "+q.Code+" / "+a.Constraint?.NativeCode);
            if(c.Kind==CommandKind.UseDivineSmite)Require(q.Costs.Count==2
                &&q.Costs.Any(x=>x.Kind=="action"&&x.ResourceId==""&&x.Amount==1)
                &&q.Costs.Any(x=>x.Kind=="conviction"&&x.ResourceId==c.Actor&&x.Amount==1),"Divine Smite did not expose exactly Action1 and actor Conviction1.");
            var result=s.Execute(authority,c);Require(result.Outcome==Outcome.Committed,"Divine Smite route "+c.Kind+" rejected: "+result.Code);commands?.Add(c);
        }
        private static void CampDivineAdvance(Simulation s,string actor,bool next=false,List<Command> commands=null,CombatStance stance=CombatStance.Guarded)
        {
            int count=0;
            while(next||s.Capture().Encounter.CurrentActor!=actor){
                CampHealingReady(s,commands,Array.Empty<string>());CampDivineCommit(s,Tac(s,CommandKind.EndRegularTurn),commands);
                next=false;Require(++count<=10,"Divine Smite route exceeded one actual roster cycle.");
            }
            if(s.Capture().MercyPending!=null)CampHealingReady(s,commands,Array.Empty<string>());
            if(!s.Capture().Stances.Any(x=>x.ActorId==actor&&x.TurnOrdinal==s.Capture().Encounter.TurnOrdinal)
                &&s.Capture().Lives.Single(x=>x.ActorId==actor).Hp>0)
                CampDivineCommit(s,Tac(s,CommandKind.SelectCombatStance,stance:(int)stance),commands);
        }
        private static Simulation CampDivineAtCleric(uint seed=1,List<Command> commands=null,CombatStance stance=CombatStance.Guarded)
        {
            var s=World(CampfireSourceScenario.CreateDivineSmitePolicy(seed));CampHealingBegin(s,commands,Array.Empty<string>());
            CampDivineAdvance(s,CampfireSourceRosterContent.Cleric,commands:commands,stance:stance);return s;
        }
        private static uint CampDivineSeed(int natural)
        {for(uint seed=1;seed<1000000;seed++)if(PlaytestDice.RollD20(seed).Natural==natural)return seed;throw new InvalidOperationException("No bounded Divine Smite seed.");}
        private static void CampDivineReject(Simulation s,Authority authority,Command c)
        {
            var bytes=Bytes(s);var query=s.QueryCommand(authority,c);var assessment=s.AssessCommandFactsV1(authority,c,s.Capture().Revision);
            Require(!query.Admissible&&!assessment.Admissible&&bytes.SequenceEqual(Bytes(s)),"Rejected Smite query/assessment admitted or mutated state.");
            var result=s.Execute(authority,c);Require(result.Outcome==Outcome.Rejected&&bytes.SequenceEqual(Bytes(s)),"Rejected Smite request changed state: "+result.Code);
        }
        private static void AddCampfireDivineSmiteCases(Dictionary<string,Action> cases,string directory)
        {
            AddCampfireDivineSmiteContinuationCases(cases,directory);AddCampfireDivineSmiteIntegrityCases(cases,directory);
            cases.Add("campfire_divine_smite_paid_hit_miss_critical_and_real_stances",()=>{
                string cleric=CampfireSourceRosterContent.Cleric,target=CampfireSourceScenario.Enemies[0];
                foreach(int natural in new[]{1,18,20})foreach(var stance in new[]{CombatStance.Guarded,CombatStance.Aggressive,CombatStance.Focused}){
                    uint seed=CampDivineSeed(natural);var s=CampDivineAtCleric(seed,stance:stance);
                    // Real issued shield remains worn; the actual mace is drawn with first ordinary handling.
                    // This class technique requires neither free hands nor a focus/weapon payload.
                    CampDivineCommit(s,CampMeleeHandle(s,cleric,cleric+".mace.1",HandlingKind.Retrieve));
                    var before=s.Capture();Require(before.Lives.Single(x=>x.ActorId==cleric).HeldItems.Contains(cleric+".mace.1"),"Actual mace handling was skipped.");
                    var command=CampDivine(s,target);CampDivineCommit(s,command);var after=s.Capture();var use=after.SourceDivineSmite.Uses.Single();
                    var attack=PlaytestDice.RollD20(seed);
                    Require(after.WireSchemaVersion==132&&use.ActorId==cleric&&use.TargetId==target&&use.SourceId=="cleric.base.divine-smite"
                        &&use.CommandId==command.Id&&use.Revision==after.Revision&&use.Attack.RandomBefore==seed
                        &&use.Attack.Selected==natural&&use.Attack.Second==0&&use.Attack.Modifier==6&&use.ProficiencyBonus==2&&use.WisdomModifier==4&&use.Scale==1
                        &&use.Attack.RandomAfter==attack.NextRandomState&&use.Attack.Words==attack.WordsConsumed
                        &&use.Attack.Hit==(natural!=1)&&use.Attack.Critical==(natural==20),"Actual Divine Smite attack identity/PB/WIS/hit/critical changed with an unrelated stance.");
                    Require(use.ActionPaid==1&&use.ConvictionPaid==1&&use.ConvictionBefore==5&&use.ConvictionAfter==4&&CampDivineConviction(after)==4
                        &&use.RpPaid==0&&after.ResonancePools.Single(x=>x.ActorId==cleric).Current==9
                        &&after.WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent&&use.MagicalActivity
                        &&CampfireDivineSmiteProfile.HasMagicalActivity(after,cleric,use.CalendarId,use.TurnOrdinal)
                        &&after.SourceInvocation.Dissonance==before.SourceInvocation.Dissonance
                        &&after.AbilityRecharges.SequenceEqual(before.AbilityRecharges)&&after.RuleClock==before.RuleClock,
                        "Hit/miss payment invented RP, cooldown, clock advancement or Dissonance changes, or omitted magical activity.");
                    var activity=use.Activity;
                    Require(after.SourceDivineSmite.Activities.Count==1&&activity.CommandId==command.Id&&activity.Revision==use.Revision
                        &&activity.At==use.At&&activity.Kind==CastingActivityKind.MagicalClassAbility&&activity.IsMagical
                        &&activity.Turn.ActorId==cleric&&activity.Turn.EpochId==use.CalendarId
                        &&activity.Turn.LocalStart==use.TurnOrdinal&&activity.Turn.GlobalStart==use.TurnOrdinal&&!activity.Turn.IsCarried,
                        "Paid hit/miss lacks its exact own-turn magical class activity identity.");
                    if(natural==1)Require(use.Damage==null&&use.Before.SameAs(use.After)&&after.RandomState==attack.NextRandomState,"Committed natural1 miss rolled damage or changed target life.");
                    else {
                        uint random=attack.NextRandomState;long words=0;var dice=new List<int>();
                        for(int i=0;i<(natural==20?2:1);i++){var draw=DiceStream.Draw(random,8);random=draw.NextState;words+=draw.WordsConsumed;dice.Add(draw.Value+1);}
                        long total=dice.Sum()+4;var damage=use.Damage;
                        Require(damage.Dice.SequenceEqual(dice)&&damage.Modifier==4&&damage.Raw==total&&damage.Total==total
                            &&damage.Defense.DamageType=="radiant"&&damage.Defense.EventId==use.AttackId&&damage.Defense.TargetId==target
                            &&damage.DiceWords==words&&damage.EffectsSeed==random&&damage.FinalRandom==random&&after.RandomState==random
                            &&damage.EffectsWords==0&&damage.WoundNatural==0&&damage.NormalHpLost==total&&damage.TemporaryAbsorbed==0
                            &&use.ActualHpLost==total&&use.Before.Hp==68&&use.After.Hp==68-total,
                            "Native radiant event lost d8-only critical doubling, single WIS modifier, actual life loss or exact RNG.");
                        if(natural==18)Require(use.Attack.Selected+use.Attack.Modifier>=use.Attack.ArmorClass+10&&!use.Attack.Critical,"Beating AC by10 invented a critical.");
                    }
                    Require(after.RangedAttacks.Length==0&&after.MeleeAttacks.Length==0&&after.SourceSmite.Offers.Count==0
                        &&after.SourceInvocation.Uses.Count==0&&after.HealingRites.Length==0&&after.SourceRadianceUses.Length==0,
                        "Divine Smite fabricated a weapon, Paladin Smite, Invocation or Rite producer.");
                    var bytes=Bytes(s);Require(s.Execute(CampSourceAuthority(cleric),command).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(s)),"Exact Smite retry repaid or rerolled.");
                    Require(bytes.SequenceEqual(Bytes(new Simulation(CampfireSourceScenario.CreateDivineSmitePolicy(seed),new SnapshotCodec().Decode(bytes),ExecutionProfile.Laboratory))),"Paid actual Smite failed strict restore.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-divine-smite-"+natural+"-"+stance+".ddsave"),after);
                }
            });
            cases.Add("campfire_divine_smite_genuine_close_hostile_and_prone_disadvantage",()=>{
                string cleric=CampfireSourceRosterContent.Cleric,near=CampfireSourceScenario.Enemies[4],far=CampfireSourceScenario.Enemies[0];const uint seed=19;
                foreach(bool prone in new[]{false,true}){
                    var s=CampDivineAtCleric(seed);CampDivineAdvance(s,near);
                    CampDivineCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:2));CampDivineCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:1));
                    if(prone)CampDivineCommit(s,Tac(s,CommandKind.DropProne));
                    CampDivineAdvance(s,cleric);var before=s.Capture();CampDivineCommit(s,CampDivine(s,prone?near:far));
                    // The accepted condition procedure gives ranged attacks disadvantage against Prone
                    // at every distance; adjacent-target advantage belongs to melee only.
                    var use=s.Capture().SourceDivineSmite.Uses.Single();var expected=PlaytestDice.RollD20(before.RandomState,0,prone?2:1);
                    Require(use.Attack.First==expected.First&&use.Attack.Second==(expected.Second??0)&&use.Attack.Selected==expected.Natural
                        &&use.Attack.RandomAfter==expected.NextRandomState&&use.Attack.Modifier==6,
                        "Actual close-hostile/ranged-Prone disadvantage was lost or incorrectly cancelled.");
                    Require(use.Attack.Second!=0,"Genuine ranged disadvantage did not retain its second attack die.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-divine-smite-close-prone-"+prone+".ddsave"),s.Capture());
                }
            });
            cases.Add("campfire_divine_smite_current_authority_pure_reads_and_atomic_refusals",()=>{
                var s=CampDivineAtCleric(CampDivineSeed(18));string cleric=CampfireSourceRosterContent.Cleric,target=CampfireSourceScenario.Enemies[0];
                var allowed=new Authority("camp.player",new[]{cleric},false,false,Array.Empty<string>(),Array.Empty<string>());
                var denied=new Authority("camp.player",Array.Empty<string>());var command=CampDivine(s,target);var initial=Bytes(s);
                var rows=s.DiscoverCommands(allowed,cleric).Where(x=>x.Command.Kind==CommandKind.UseDivineSmite).ToArray();
                Require(rows.Length==6&&rows.Select(x=>x.Command.Target).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(CampfireSourceScenario.Enemies.OrderBy(x=>x,StringComparer.Ordinal)),"Source discovery did not enumerate actual enemy Smite targets.");
                foreach(var row in rows){var q=s.QueryCommand(allowed,row.Command);var a=s.AssessCommandFactsV1(allowed,row.Command,s.Capture().Revision);Require(q.Admissible==row.Query.Admissible&&q.Admissible==a.Admissible,"Smite discovery/query/assessment disagree.");}
                Require(initial.SequenceEqual(Bytes(s)),"Smite read/discovery drew RNG or changed history.");
                CampDivineReject(s,denied,command);
                foreach(string invalid in new[]{cleric,CampfireSourceRosterContent.Paladin,"missing.enemy"})CampDivineReject(s,allowed,CampDivine(s,invalid));
                CampDivineReject(s,allowed,new Command("camp.divine.payload",cleric,s.Capture().Revision,CommandKind.UseDivineSmite,target,combat:new CombatRequest(s.Capture().Encounter.CurrentTurnId)));
                CampDivineReject(s,CampfireSourceScenario.PlayerAuthority(),new Command("camp.divine.unowned",CampfireSourceRosterContent.Paladin,s.Capture().Revision,CommandKind.UseDivineSmite,target));
                CampDivineCommit(s,command,authority:allowed);CampDivineReject(s,denied,command);
                var paid=Bytes(s);Require(s.Execute(allowed,command).Outcome==Outcome.Duplicate&&paid.SequenceEqual(Bytes(s)),"Caster-only current authority could not retry its actual enemy attack.");
                CampDivineReject(s,allowed,new Command(command.Id,cleric,command.ExpectedRevision,CommandKind.UseDivineSmite,CampfireSourceScenario.Enemies[1]));
                CampDivineReject(s,allowed,CampDivine(s));
                CampDivineCommit(s,Tac(s,CommandKind.EndRegularTurn));CampDivineReject(s,allowed,CampDivine(s));
                File.WriteAllText(Path.Combine(directory,"campfire-divine-smite-authority.txt"),"GENUINE: caster-only camp.player authority with no inventory or recipient grants can attack the enemy. Revoked caster authority blocks fresh and matching retry; target/payload/ownership/Action/turn/conflict refusals preserve full bytes.\n");
            });
        }
    }
}
#endif
