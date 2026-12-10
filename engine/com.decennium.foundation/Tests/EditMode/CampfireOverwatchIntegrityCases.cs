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
        private static void AddCampfireOverwatchIntegrityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_overwatch_authority_pure_reads_and_atomic_refusals",()=>{
                uint seed=SeedForNatural(18);var s=CampOwLoaded(seed);string soldier=CampfireSourceRosterContent.Soldier;
                var player=CampfireSourceScenario.PlayerAuthority();var noActor=new Authority("camp.player",Array.Empty<string>());
                var noInventory=new Authority("camp.player",CampfireSourceScenario.Party,false,true,Array.Empty<string>(),CampfireSourceScenario.Party);
                var frozen=Bytes(s);var options=s.DiscoverCommands(player,soldier).Where(x=>x.Command.Kind==CommandKind.DesignateOverwatch).ToArray();
                Require(options.Length==3&&options.All(x=>x.Command.Y==2&&x.Command.X>=0&&x.Command.X<=2&&x.Query.Admissible
                    &&s.QueryCommand(player,x.Command).Admissible&&s.AssessCommandFactsV1(player,x.Command,s.Capture().Revision).Admissible)
                    &&frozen.SequenceEqual(Bytes(s)),"Source zone discovery omitted valid occupied ground, admitted blocked2,1, or mutated reads.");
                var designation=CampOwDesignation(s);CampHealingReject(s,noActor,designation);CampHealingReject(s,noInventory,designation);
                CampHealingReject(s,player,CampOwDesignation(s,2,1));CampOwCommit(s,designation);var designated=Bytes(s);
                Require(s.Execute(player,designation).Outcome==Outcome.Duplicate&&designated.SequenceEqual(Bytes(s)),"Zone retry charged another Bonus Action.");
                CampHealingReject(s,noActor,designation);CampHealingReject(s,noInventory,designation);
                CampHealingAdvance(s,CampfireSourceScenario.Enemies[0],beneficiarySelection:CampOwBeneficiaries());
                CampOwCommit(s,Tac(s,CommandKind.TacticalStep,x:4,y:1));
                Require(s.Capture().OverwatchOffers.Length==0&&s.Capture().RepeatingCrossbows.Single().LoadedBoltLots.Count==5
                    &&s.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).ReactionAvailable,
                    "Inside-to-outside movement alone created an Overwatch occurrence or payment.");
                CampOwCommit(s,Tac(s,CommandKind.TacticalStep,x:4,y:2));CampOwDeclineOas(s);
                Require(s.Capture().OverwatchOffers.Any(x=>x.Status==OverwatchOfferStatus.Pending),"Actual outside-to-inside movement lost its Overwatch offer.");
                var offered=Bytes(s);var choices=s.DiscoverCommands(player,soldier).Where(x=>x.Command.Kind==CommandKind.RespondOverwatch).ToArray();
                Require(choices.Length==2&&choices.Select(x=>x.Command.Combat.Choice).Distinct().Count()==2&&offered.SequenceEqual(Bytes(s)),"Actual offer discovery lost accept/decline or changed history.");
                var response=OverwatchResponse(s,true);
                // Detached guard input only: pending gameplay does not permit a separate target-death command.
                var invalidTarget=s.Capture();var alive=invalidTarget.Lives.Single(x=>x.ActorId==CampfireSourceScenario.Enemies[0]);
                invalidTarget.Lives=invalidTarget.Lives.Select(x=>x.ActorId==alive.ActorId?new ActorLifeRecord(x.ActorId,x.MaximumHp,0,0,
                    x.LinkedInjuries,false,true,x.UsesDeathSaves,x.DeathSuccesses,x.DeathFailures,null,x.LastDeathTurn,true,Array.Empty<string>()):x).ToArray();
                var invalidBefore=invalidTarget.Copy();var native=CampfireSourceScenario.CreateOverwatchPolicy(seed);
                Require(!native.QueryCommand(invalidTarget,player,response).Admissible&&native.Resolve(invalidTarget,response)!=null
                    &&invalidTarget.RandomState==invalidBefore.RandomState&&invalidTarget.RangedAttacks.Length==0
                    &&invalidTarget.RepeatingCrossbows.Single().SameAs(invalidBefore.RepeatingCrossbows.Single())
                    &&ReferenceEquals(invalidTarget.WorldIntervals.Single(x=>x.ActorId==soldier),invalidBefore.WorldIntervals.Single(x=>x.ActorId==soldier))
                    &&invalidTarget.OverwatchOffers.Single().SameAs(invalidBefore.OverwatchOffers.Single())&&offered.SequenceEqual(Bytes(s)),
                    "Detached ineligible-target guard paid or rolled an attack, altered its pending offer, or changed genuine gameplay.");
                CampHealingReject(s,noActor,response);CampHealingReject(s,noInventory,response);CampOwCommit(s,response);
                var pending=Bytes(s);Require(s.Execute(player,response).Outcome==Outcome.Duplicate&&pending.SequenceEqual(Bytes(s)),"Shot retry repeated the attack roll or bolt/Reaction payment.");
                CampHealingReject(s,noActor,response);CampHealingReject(s,noInventory,response);
                var riders=s.DiscoverCommands(player,soldier).Where(x=>x.Command.Kind==CommandKind.ResolveOverwatchRider).ToArray();
                Require(riders.Length==3&&riders.Select(x=>x.Command.OverwatchRider).Distinct().Count()==3&&pending.SequenceEqual(Bytes(s)),"Actual hit discovery lost its three legal rider choices.");
                var choice=OverwatchRiderCommand(s,OverwatchRider.Snare);CampHealingReject(s,noActor,choice);CampHealingReject(s,noInventory,choice);
                // Staggered has no owning journal kind or current source126 producer. Do not invent a custom inlet.
                Throws<ArgumentException>(()=>CampHealingMechanicalCondition(s.Capture(),CampfireSourceScenario.Enemies[0],"Staggered","ow.mechanical.staggered"));
                Require(pending.SequenceEqual(Bytes(s)),"Rejected unsupported Staggered identity altered genuine history.");
                CampOwCommit(s,choice);var final=Bytes(s);Require(s.Execute(player,choice).Outcome==Outcome.Duplicate&&final.SequenceEqual(Bytes(s)),"Rider retry duplicated effects.");
                CampHealingReject(s,noActor,choice);CampHealingReject(s,noInventory,choice);
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-current-authority.ddsave"),s.Capture());
                // Unsupported ally-attack occurrence must reject only while a real available shot could qualify.
                var guard=CampOwLoaded(seed,afterDoff:v=>{CampHealingAdvance(v,CampfireSourceRosterContent.Paladin,beneficiarySelection:CampOwBeneficiaries());
                    CampOwCommit(v,Tac(v,CommandKind.TacticalStep,x:1,y:1));});CampOwCommit(guard,CampOwDesignation(guard));
                CampHealingAdvance(guard,CampfireSourceScenario.Enemies[5],beneficiarySelection:CampOwBeneficiaries());
                var attack=CampMeleeAttack(guard,CampfireSourceScenario.Enemies[5],CampfireSourceRosterContent.Paladin);
                CampHealingReject(guard,CampfireSourceScenario.EnemyAuthority(),attack);
                CampOwCommit(guard,Tac(guard,CommandKind.TacticalStep,x:3,y:3));CampOwDeclineOas(guard);CampOwCommit(guard,OverwatchResponse(guard,false));
                CampOwCommit(guard,Tac(guard,CommandKind.TacticalStep,x:2,y:2));
                CampOwCommit(guard,CampMeleeAttack(guard,CampfireSourceScenario.Enemies[5],CampfireSourceRosterContent.Paladin));
                Require(guard.Capture().MeleeAttacks.Length==1&&guard.Capture().RangedAttacks.Length==0,
                    "A Base-forfeited interval became artificial protection from an actual hostile melee attack.");
                // Earned empty magazine: one real loaded bolt is spent by an ordinary paid shot.
                var empty=CampOwLoaded(seed,bolts:1);CampHealingAdvance(empty,soldier,true,beneficiarySelection:CampOwBeneficiaries());
                CampOwCommit(empty,CampSourceRanged(empty,CommandKind.AttackRepeatingCrossbow,CampfireSourceScenario.Enemies[0]));
                CampOwCommit(empty,CampOwDesignation(empty));uint emptyRandom=empty.Capture().RandomState;
                CampHealingAdvance(empty,CampfireSourceScenario.Enemies[0],beneficiarySelection:CampOwBeneficiaries());
                CampOwCommit(empty,Tac(empty,CommandKind.TacticalStep,x:3,y:3));var dry=empty.Capture();
                Require(dry.RepeatingCrossbows.Single().LoadedBoltLots.Count==0&&dry.AmmunitionLots.Single().AvailableQuantity==29
                    &&dry.OverwatchOffers.Length==1&&dry.OverwatchOffers.Single().Status==OverwatchOfferStatus.Invalidated
                    &&dry.RangedAttacks.Length==1&&dry.RandomState==emptyRandom
                    &&dry.WorldIntervals.Single(x=>x.ActorId==soldier).ReactionAvailable
                    &&dry.OverwatchIntervals.Single(x=>x.ActorId==soldier&&x.LastRegularStart==dry.WorldIntervals.Single(w=>w.ActorId==soldier).LastStart).ShotStatus==OverwatchShotStatus.Available,
                    "A genuine empty magazine retained an eligible occurrence, refunded/created ammunition, or spent Reaction/RNG.");
                CampHealingReject(empty,player,new Command("camp.ow.no-ammunition",soldier,dry.Revision,CommandKind.RespondOverwatch,"camp.ow.uncreated-offer",
                    combat:new CombatRequest(dry.Encounter.CurrentTurnId,choice:true)));
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-earned-empty-magazine.ddsave"),dry);
                File.WriteAllLines(Path.Combine(directory,"campfire-overwatch-refusal-limits.txt"),new[]{
                    "GENUINE: actual one-bolt reload, paid ordinary shot, empty magazine, valid designation and real movement retain Reaction/RNG; the captured occurrence is explicitly Invalidated without becoming a pending or accepted shot.",
                    "MECHANICAL GUARD ONLY: death is deliberately arranged on a detached copy of a real pending offer; actual admission/resolution rejects without payment, attack or RNG. It is never restored as a gameplay history. Genuine predeparture KO prevention is qualified separately.",
                    "The separate genuine two-rider case qualifies paid source Lay on Hands curing both real riders using established explicit nonally recipient authority; older shared controls retain capped/adjusted-zero coverage separately.",
                    "Staggered has no owning journal identity or current source126 producer. Its input rejection is explicit; the future Push guard is source/static evidence only, not a fabricated executable Staggered campaign."});
            });
            cases.Add("campfire_overwatch_strict_offer_shot_rider_and_interval_history",()=>{
                uint seed=SeedForNatural(18);var s=CampOwLoaded(seed);var policy=CampfireSourceScenario.CreateOverwatchPolicy(seed);var codec=new SnapshotCodec();
                CampOwCommit(s,CampOwDesignation(s));CampOwTrigger(s,0,3,3);var offered=s.Capture();
                CampOwCommit(s,OverwatchResponse(s,true));var paid=s.Capture();CampOwCommit(s,OverwatchRiderCommand(s,OverwatchRider.Bleed));var applied=s.Capture();
                var denied=new List<string>();void Reject(Snapshot baseline,Func<Snapshot,Snapshot> forge,string label){
                    var live=Bytes(s);var original=codec.Encode(baseline);byte[] malformed=null;bool rejected=false;
                    try{malformed=codec.Encode(forge(baseline.Copy()));}catch(ArgumentException){rejected=true;}catch(InvalidDataException){rejected=true;}
                    if(malformed!=null){Require(!original.SequenceEqual(malformed),"No-op malformed Overwatch input: "+label);
                        try{_=new Simulation(policy,codec.Decode(malformed),ExecutionProfile.Laboratory);}catch(ArgumentException){rejected=true;}catch(InvalidDataException){rejected=true;}}
                    Require(rejected&&live.SequenceEqual(Bytes(s)),"Forged Overwatch history accepted "+label+" or changed genuine state.");denied.Add(label);
                }
                Reject(offered,b=>{b.OverwatchOffers=Array.Empty<OverwatchOfferRecord>();return b;},"erased actual completed movement offer");
                Reject(offered,b=>{var o=b.OverwatchOffers.Single();b.OverwatchOffers=new[]{new OverwatchOfferRecord(o.Id,o.MoveId,o.OwnerId,CampfireSourceScenario.Enemies[1],o.DesignationId,o.CreatedRevision,o.SourceAppliedRevision)};return b;},"aliased movement target");
                Reject(offered,b=>{b.OverwatchDesignations=Array.Empty<OverwatchDesignationRecord>();return b;},"erased owning zone");
                Reject(paid,b=>{b.RangedAttacks=Array.Empty<RangedAttackRecord>();return b;},"erased paid actual shot");
                Reject(paid,b=>{b.WorldIntervals=b.WorldIntervals.Select(x=>x.ActorId==CampfireSourceRosterContent.Soldier?x.WithReaction(true):x).ToArray();return b;},"refunded one shared Reaction projection");
                Reject(paid,b=>{b.OverwatchIntervals=b.OverwatchIntervals.Select(x=>x.WithStatus(OverwatchShotStatus.Available)).ToArray();return b;},"refunded interval shot entitlement");
                Reject(paid,b=>{b.OverwatchRiderChoices=Array.Empty<OverwatchRiderChoiceRecord>();return b;},"erased paid hit pending choice");
                Reject(applied,b=>{b.PeriodicRiders=Array.Empty<PeriodicRiderRecord>();return b;},"erased selected one-tick source Bleed");
                Reject(applied,b=>{b.OverwatchRiderChoices=Array.Empty<OverwatchRiderChoiceRecord>();return b;},"kept Bleed without actual rider election");
                var bytes=Bytes(s);Require(bytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory))),"Actual chosen Bleed history did not strictly restore.");
                var old=World(CampfireSourceScenario.CreatePoisonPolicy(seed));var oldBytes=Bytes(old);
                Require(old.Capture().WireSchemaVersion==125&&old.Capture().OverwatchIntervals.Length==0
                    &&oldBytes.SequenceEqual(Bytes(new Simulation(CampfireSourceScenario.CreatePoisonPolicy(seed),codec.Decode(oldBytes),ExecutionProfile.Laboratory))),
                    "Older source125 genesis acquired126 Overwatch intervals or changed bytes.");
                Throws<ArgumentException>(()=>new Simulation(CampfireSourceScenario.CreatePoisonPolicy(seed),codec.Decode(bytes),ExecutionProfile.Laboratory));
                File.WriteAllLines(Path.Combine(directory,"campfire-overwatch-malformed-controls.txt"),denied.Concat(new[]{
                    "Negative malformed inputs only; non-no-op guards. No forged histories are adopted as genuine campaigns. Actual older accepted saved inputs are a separate codec-byte check."}));
            });
        }
    }
}
#endif
