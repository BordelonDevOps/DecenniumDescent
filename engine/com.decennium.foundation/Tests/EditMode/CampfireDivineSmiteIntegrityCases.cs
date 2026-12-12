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
        // Explicitly detached control: Unconscious owns a separate Prone consequence identity.
        // This journal is never restored or represented as an earned source132 campaign.
        private static Snapshot CampDivineMechanicalUnconscious(Snapshot input,string target,string id)
        {
            var s=input.Copy();var at=new ConditionStamp(s.RuleClock);
            var history=ConditionHistory.Restore(s.Conditions.Single(x=>x.Target==target));
            if(!history.Journal.Now.Equals(at))history=history.Append(ConditionOperation.Advance(id+".sync",at)).State;
            history=history.Append(ConditionOperation.Apply(id+".apply",at,new ConditionApplicationData(id,
                "TEST_ONLY.mechanical-owner","TEST_ONLY.divine-smite-control","Unconscious",
                new ConditionStamp(s.RuleClock.AddSeconds(60)),"expiry",true),proneId:id+".prone")).State;
            s.Conditions=s.Conditions.Select(x=>x.Target==target?history.Journal:x).ToArray();return s;
        }
        private static SourceDivineSmiteUse CampDivineCopyUse(SourceDivineSmiteUse u,int? conviction=null,int? wisdom=null,
            CombatAttackRoll attack=null,CastingActivityRecord activity=null,bool missingActivity=false)
            =>new SourceDivineSmiteUse(u.CommandId,u.AttackId,u.Revision,u.ActorId,u.TargetId,u.SourceBindingId,u.SourceRevision,
                u.CalendarId,u.TurnOrdinal,u.At,conviction??u.ConvictionBefore,u.ProficiencyBonus,wisdom??u.WisdomModifier,u.Scale,
                attack??u.Attack,u.Damage,u.Before,u.After,missingActivity?null:activity??u.Activity);
        private static void AddCampfireDivineSmiteIntegrityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_divine_smite_labeled_conditions_defenses_range_and_strict_history",()=>{
                uint seed=CampDivineSeed(18);string cleric=CampfireSourceRosterContent.Cleric,target=CampfireSourceScenario.Enemies[0];
                var policy=CampfireSourceScenario.CreateDivineSmitePolicy(seed);var codec=new SnapshotCodec();var s=CampDivineAtCleric(seed);
                var command=CampDivine(s,target);var original=Bytes(s);var controls=new List<string>();
                // Detached defense inputs exercise the real paid resolver, not an invented resistant Deep Dwarf campaign.
                foreach(string defense in new[]{"resistance","immunity","petrified"}){
                    var staged=defense=="petrified"?CampHealingMechanicalCondition(s.Capture(),target,"Petrified","divine.component.petrified"):s.Capture();
                    if(defense!="petrified")staged.Creatures=staged.Creatures.Select(x=>x.ActorId==target?new CreatureActorRecord(x.ActorId,x.SourceId,x.SourceRevision,x.SourcePath,x.SourceSha256,
                        x.Abilities,x.ArmorClass,x.MaximumHp,x.WalkingSpeed,x.ClassificationKnown,x.Types,x.LivingRecipient,
                        defense=="resistance"?new[]{"radiant"}:x.DamageResistances,defense=="immunity"?new[]{"radiant"}:x.DamageImmunities,x.ConditionImmunities):x).ToArray();
                    staged.Lives=staged.Lives.Select(x=>x.ActorId==target?new ActorLifeRecord(x.ActorId,x.MaximumHp,x.Hp,3,x.LinkedInjuries,x.Stable,x.Dead,x.UsesDeathSaves,
                        x.DeathSuccesses,x.DeathFailures,x.StableUntil,x.LastDeathTurn,x.Prone,x.HeldItems):x).ToArray();
                    Require(policy.QueryCommand(staged,CampfireSourceScenario.PlayerAuthority(),command).Admissible&&policy.Resolve(staged,command)==null,
                        "Detached radiant defense resolver rejected "+defense);
                    var u=staged.SourceDivineSmite.Uses.Single();long expected=defense=="immunity"?0:u.Damage.Raw/2;
                    Require(u.Attack.Hit&&u.Damage.Defense.DamageType=="radiant"&&u.Damage.Total==expected
                        &&u.TemporaryAbsorbed==Math.Min(3,expected)&&u.NormalHpLost==expected-Math.Min(3,expected)
                        &&u.After.TemporaryHp==3-Math.Min(3,expected)&&u.After.Hp==68-u.NormalHpLost
                        &&CampDivineConviction(staged)==4&&staged.WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent,
                        "Detached radiant defense/temporary HP conservation failed: "+defense);
                    controls.Add("MECHANICAL: "+defense+" and temporaryHP3 through actual paid nonweapon radiant resolver; no source-built modified-defense history.");
                }
                foreach(int feet in new[]{60,65}){
                    var staged=s.Capture();var caster=staged.Actors.Single(x=>x.Id==cleric);var body=staged.Actors.Single(x=>x.Id==target);
                    body.X=caster.X+feet/5;body.Y=caster.Y;uint random=staged.RandomState;
                    var q=policy.QueryCommand(staged,CampfireSourceScenario.PlayerAuthority(),command);var failure=policy.Resolve(staged,command);
                    Require(q.Admissible==(feet==60)&&(failure==null)==(feet==60),"Detached inclusive60ft range bound failed.");
                    if(feet==65)Require(staged.RandomState==random&&CampDivineConviction(staged)==5&&!staged.WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent,
                        "Detached beyond-range refusal paid or drew RNG.");
                }
                controls.Add("MECHANICAL: detached60/65ft target positions check the admitted nonweapon range bound only; no enlarged playable arena or supported save is claimed.");
                foreach(string condition in new[]{"Blinded","Stunned"}){
                    var staged=CampHealingMechanicalCondition(s.Capture(),cleric,condition,"divine.component.caster."+condition.ToLowerInvariant());uint random=staged.RandomState;
                    Require(!policy.QueryCommand(staged,CampfireSourceScenario.PlayerAuthority(),command).Admissible&&policy.Resolve(staged,command)!=null
                        &&staged.RandomState==random&&CampDivineConviction(staged)==5&&!staged.WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent,
                        "Detached caster "+condition+" ignored actual perception/action admission.");
                }
                Require(original.SequenceEqual(Bytes(s)),"Detached defense/range/condition controls changed the genuine campaign.");

                // Earn the close-hostile geometry; only the named unsupported condition producer is arranged.
                string near=CampfireSourceScenario.Enemies[4];var close=CampDivineAtCleric(seed);CampDivineAdvance(close,near);
                CampDivineCommit(close,Tac(close,CommandKind.TacticalStep,x:1,y:2));CampDivineCommit(close,Tac(close,CommandKind.TacticalStep,x:1,y:1));
                CampDivineAdvance(close,cleric);var closeBytes=Bytes(close);
                var blinded=CampHealingMechanicalCondition(close.Capture(),near,"Blinded","divine.component.hostile.blind");
                Require(policy.Resolve(blinded,CampDivine(close,target))==null&&blinded.SourceDivineSmite.Uses.Single().Attack.Second==0,
                    "A close hostile unable to see the Cleric still imposed ranged disadvantage.");
                foreach(string condition in new[]{"Unconscious","Paralyzed"}){
                    string id="divine.component.target."+condition.ToLowerInvariant();
                    var staged=condition=="Unconscious"?CampDivineMechanicalUnconscious(close.Capture(),near,id)
                        :CampHealingMechanicalCondition(close.Capture(),near,condition,id);
                    Require(policy.Resolve(staged,CampDivine(close,near))==null,"Detached adjacent critical condition was refused.");
                    var u=staged.SourceDivineSmite.Uses.Single();Require(u.Attack.Hit&&u.Attack.Critical&&u.Damage.Dice.Count==2&&u.Damage.Modifier==4,
                        "Actual adjacent "+condition+" hit failed d8-only critical doubling.");
                }
                Require(closeBytes.SequenceEqual(Bytes(close)),"Detached close-condition controls changed genuine positioning/history.");
                controls.Add("MECHANICAL: real close geometry plus explicitly unearned Blinded/Unconscious/Paralyzed conditions. No production condition command or modified save is claimed.");

                CampDivineCommit(s,command);CampDivineAdvance(s,cleric,true);CampDivineCommit(s,CampInvocation(s,new[]{cleric}));
                var genuine=s.Capture();var use=genuine.SourceDivineSmite.Uses.Single();var live=Bytes(s);var rejected=new List<string>();
                void Reject(Func<Snapshot,Snapshot> forge,string label){
                    bool denied=false;byte[] malformed=null;
                    try{malformed=codec.Encode(forge(genuine.Copy()));}catch(ArgumentException){denied=true;}catch(InvalidDataException){denied=true;}
                    if(malformed!=null){Require(!live.SequenceEqual(malformed),"Malformed Smite control is a no-op: "+label);
                        try{_=new Simulation(policy,codec.Decode(malformed),ExecutionProfile.Laboratory);}catch(ArgumentException){denied=true;}catch(InvalidDataException){denied=true;}}
                    Require(denied&&live.SequenceEqual(Bytes(s)),"Strict restore accepted "+label+" or changed genuine bytes.");rejected.Add(label);
                }
                Reject(b=>{b.SourceDivineSmite=b.SourceDivineSmite.WithUses(Array.Empty<SourceDivineSmiteUse>());return b;},"removed actual paid Smite and activity");
                Reject(b=>{b.SourceInvocation=b.SourceInvocation.WithUses(Array.Empty<SourceDivineInvocationUse>());return b;},"removed shared-pool Invocation predecessor");
                Reject(b=>{b.CampfireResources=b.CampfireResources.Select(x=>x.ActorId==cleric&&x.ResourceId=="cleric.conviction"
                    ?new CampfireResourcePoolRecord(x.ActorId,x.ResourceId,x.Maximum,x.Current+1,x.FundingId,x.InitialAmount):x).ToArray();return b;},"refunded actual shared Conviction");
                Reject(b=>{b.SourceDivineSmite=b.SourceDivineSmite.WithUses(new[]{CampDivineCopyUse(use,conviction:4)});return b;},"invented earlier shared-pool debit");
                Reject(b=>{b.SourceDivineSmite=b.SourceDivineSmite.WithUses(new[]{CampDivineCopyUse(use,wisdom:5)});return b;},"wrong actual source WIS");
                Reject(b=>{var a=use.Attack;var changed=new CombatAttackRoll(a.First,a.Second,a.Selected,a.Modifier+1,a.ArmorClass,a.Hit,a.Critical,a.RandomBefore,a.RandomAfter,a.Words);
                    b.SourceDivineSmite=b.SourceDivineSmite.WithUses(new[]{CampDivineCopyUse(use,attack:changed)});return b;},"invented attack modifier");
                Reject(b=>{b.SourceDivineSmite=b.SourceDivineSmite.WithUses(new[]{CampDivineCopyUse(use,missingActivity:true)});return b;},"missing required magical activity");
                Reject(b=>{var a=use.Activity;b.SourceDivineSmite=b.SourceDivineSmite.WithUses(new[]{CampDivineCopyUse(use,
                    activity:new CastingActivityRecord(a.CommandId,a.Revision,a.Turn,a.At,CastingActivityKind.Spell))});return b;},"relabelled class ability as a spell");
                Reject(b=>{var a=use.Activity;b.SourceDivineSmite=b.SourceDivineSmite.WithUses(new[]{CampDivineCopyUse(use,
                    activity:new CastingActivityRecord(a.CommandId,a.Revision,new SpellTurnIdentity(cleric,use.CalendarId,use.TurnOrdinal+10,use.TurnOrdinal+10),a.At,a.Kind))});return b;},"moved activity to another own turn");
                var olderPolicy=CampfireSourceScenario.CreateHazardPolicy(seed);var older=World(olderPolicy);var oldBytes=Bytes(older);
                Require(older.Capture().WireSchemaVersion==131&&older.Capture().SourceDivineSmite==null
                    &&oldBytes.SequenceEqual(Bytes(new Simulation(olderPolicy,codec.Decode(oldBytes),ExecutionProfile.Laboratory))),"Earlier131 factory/save acquired132 state.");
                Throws<ArgumentException>(()=>new Simulation(olderPolicy,codec.Decode(live),ExecutionProfile.Laboratory));
                File.WriteAllLines(Path.Combine(directory,"campfire-divine-smite-integrity-and-component-limits.txt"),controls.Concat(rejected.Select(x=>"NEGATIVE RESTORE: "+x)).Concat(new[]{
                    "No current source producer for positive Cleric strain/cooling, resistant Deep Dwarves, Petrified, paralysis, blindness or a60ft arena was fabricated. All genuine gameplay and five-path evidence are separate.",
                    "Prior131 factory bytes restored unchanged here. Original accepted saved inputs are checked separately by the coordinator."}));
            });
        }
    }
}
#endif
