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
        private static TestOnlySharedWorldPolicy SniperGameplayPolicy(uint seed=1,string tip=SoldierSniperShotRules.Standard,int quantity=20)
            =>TacticalTechniquePolicy(seed,26,26).EnableSoldierSniperShotV1(tip,quantity);
        private static TestOnlySharedWorldPolicy SniperObservationPolicy(uint seed,bool poisoned)
            =>new TestOnlySharedWorldPolicy(SoldierCharacterBuildFixture.ForTacticalTechniques(),new OverwatchFoundationFixture(),
                new CharacterAdvancementFixture(null,false,false,true,true,true,true,true),new SharedCombatFixture(26,seed,26),
                conditions:poisoned?new ConditionCombatFixture(CCApply("sniper-poison", "Poisoned")):null)
                .EnableObservation(new ObservationFixture(8,8,Array.Empty<ObservationGridCell>(),new[]{
                    new ObservationSightProfile(TestOnlyPolicy.ActorId,30,30),
                    new ObservationSightProfile(TestOnlyPolicy.CompanionId,0,0),
                    new ObservationSightProfile(AdditionalTacticalActor.Id,0,0)}))
                .EnableSoldierSniperShotV1();
        private static uint SniperUnseenHitSeed(bool poisoned)
        {
            for(uint seed=1;seed<100000;seed++) {
                var roll=PlaytestDice.RollD20(seed,advantageSources:1,disadvantageSources:poisoned?1:0);
                if(roll.Natural==18&&DiceStream.Draw(roll.NextRandomState,12).Value+1>=3)return seed;
            }
            throw new InvalidOperationException("No bounded seed found for native unseen Sniper hit.");
        }
        private static bool SniperBonusAvailable(Snapshot s)=>s.BonusActions.Any(x=>x.ActorId==TestOnlyPolicy.ActorId)
            ?s.BonusActions.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).Available
            :s.CharacterFeatureRuntime.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).BonusActionAvailable;
        private static Command SniperCommand(Simulation s)=>TacticalTechniqueCommand(s,CommandKind.SniperShot,AdditionalTacticalActor.Id);
        private static void SniperAdvanceToSlot(Simulation s,long slot)
        {
            int guard=0;
            while(s.Capture().WorldSchedule.ProcessedSlot<slot&&guard++<20)TacEnd(s);
            Require(s.Capture().WorldSchedule.ProcessedSlot==slot,"Native turn advancement did not reach the retained target-start marker.");
        }
        private static void SniperConservation(Snapshot s,int expected)
        {
            var lot=s.AmmunitionLots.Single(x=>x.Id==RepeatingCrossbowFixture.AmmunitionId);
            int loaded=s.RepeatingCrossbows.Sum(x=>x.LoadedBoltLots.Count(id=>id==lot.Id));
            int fired=s.RangedAttacks.Count(x=>x.AmmunitionLotId==lot.Id);
            Require(lot.OriginalQuantity==expected&&lot.AvailableQuantity+loaded+fired==expected,
                "Actual reserve, magazine and fired projectile identities did not conserve the authored quantity.");
        }
        private static void AddSoldierSniperShotCases(Dictionary<string,Action> cases,string directory)
        {
            var host=TestOnlySharedWorldPolicy.Host();var codec=new SnapshotCodec();
            cases.Add("soldier_sniper_source_built_level_one_grant_preserves_selections_and_explicit_stock",()=>{
                var legacy=World(TacticalTechniquePolicy()).Capture();var p=SniperGameplayPolicy(quantity:30);var s=World(p);var initial=s.Capture();
                var actor=initial.Characters.Single(x=>x.ActorId==TestOnlyPolicy.ActorId);
                var grant=initial.CharacterFeatureGrants.Single(x=>x.ActorId==actor.ActorId&&x.FeatureId==SoldierSniperShotRules.FeatureId);
                Require(actor.ProfileId==CharacterAdvancementProfileIds.TestOnlySoldierLevel1InitialBuild
                    &&actor.Levels.Count==1&&actor.Levels[0].ClassName=="Soldier"
                    &&initial.InitialCharacterLoadouts.Any(x=>x.ActorId==actor.ActorId)
                    &&grant.ClassLevel==1&&grant.Origin==CharacterFeatureGrantOrigin.AutomaticClassFeature
                    &&initial.CharacterFeatureGrants.Where(x=>x.Origin==CharacterFeatureGrantOrigin.InitialClassSelection)
                        .Select(x=>x.FeatureId).SequenceEqual(legacy.CharacterFeatureGrants.Where(x=>x.Origin==CharacterFeatureGrantOrigin.InitialClassSelection).Select(x=>x.FeatureId))
                    &&initial.RepeatingCrossbows.Single().LoadedBoltLots.Count==0
                    &&initial.AmmunitionLots.Single().AvailableQuantity==30,
                    "The new automatic grant replaced a selected card, bypassed genuine Soldier creation, or began with unearned loaded ammunition.");
                Require(initial.CharacterFeatureGrants.Where(x=>x.FeatureId==SoldierSniperShotRules.FeatureId)
                    .All(x=>initial.Characters.Single(c=>c.ActorId==x.ActorId).Levels.Any(l=>l.ClassName=="Soldier")),
                    "A non-Soldier acquired Sniper Shot from equipment possession.");
                PrepareSoldierTechniqueTurn(s);SniperConservation(s.Capture(),30);
                Require(s.Capture().RepeatingCrossbows.Single().LoadedBoltLots.Count==5&&s.Capture().AmmunitionLots.Single().AvailableQuantity==25,
                    "The separately authored thirty-bolt allocation was not five actually loaded plus twenty-five reserve.");
                var path=Path.Combine(directory,"soldier-sniper-source-built-loaded.ddsave");new FileSaveStore().Save(path,s.Capture());
                Require(Bytes(s).SequenceEqual(Bytes(new Simulation(p,new FileSaveStore().Load(path),ExecutionProfile.Laboratory))),
                    "Source-built grants or actual loaded projectile identities changed on strict restore.");
            });
            cases.Add("soldier_sniper_hit_miss_critical_pay_both_allowances_and_replay_exactly",()=>{
                var evidence=new List<string>{"Genuine accepted Soldier-1 build; this is not the Campfire level-4 character."};
                foreach(int natural in new[]{18,1,20}) {
                    var p=SniperGameplayPolicy(SeedForNatural(natural));var s=World(p);PrepareSoldierTechniqueTurn(s);
                    var before=s.Capture();var beforeBytes=Bytes(s);var restoredBefore=new Simulation(p,codec.Decode(beforeBytes),ExecutionProfile.Laboratory);
                    var command=SniperCommand(s);WorldCommit(s,command);WorldCommit(restoredBefore,command);var after=s.Capture();var shot=after.RangedAttacks.Single();
                    var amendment=shot.Damage.Amendment;bool hit=natural!=1;
                    Require(shot.Attack.Selected==natural&&shot.Attack.Hit==hit&&shot.Attack.Critical==(natural==20)
                        &&amendment!=null&&amendment.AttackKind=="sniper"&&amendment.BaseDieSides==12
                        &&after.WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).ActionSpent&&!SniperBonusAvailable(after)
                        &&after.RepeatingCrossbows.Single().LoadedBoltLots.Count==4&&after.AmmunitionLots.Single().AvailableQuantity==15
                        &&after.RuleClock==before.RuleClock&&after.Presses.Length==before.Presses.Length
                        &&Bytes(s).SequenceEqual(Bytes(restoredBefore)),
                        "Sniper Shot did not commit one native attack, both allowances and one actual loaded projectile with deterministic restore continuation.");
                    if(hit) {
                        var first=DiceStream.Draw(shot.Attack.RandomAfter,12);var expectedDice=natural==20
                            ?new[]{first.Value+1,DiceStream.Draw(first.NextState,12).Value+1}:new[]{first.Value+1};
                        int dex=CharacterRuleFacts.ForActor(before,TestOnlyPolicy.ActorId).AbilityModifier(CharacterAbility.Dexterity);
                        Require(shot.Damage.Dice.SequenceEqual(expectedDice)&&amendment.DexterityModifier==dex&&amendment.AmmunitionModifier==2
                            &&amendment.InitialDamageBeforeBonus==Math.Max(0,expectedDice.Sum()+dex+2+amendment.OtherModifier)
                            &&shot.Damage.Total==amendment.InitialDamageBeforeBonus+amendment.ConcealmentBonus,
                            "Sniper Shot failed exact d12/2d12 replay or counted DEX/ammunition incorrectly.");
                    } else Require(shot.Damage.Dice.Count==0&&shot.Damage.Total==0&&shot.Damage.DiceWords==0
                        &&shot.Damage.FinalRandom==shot.Attack.RandomAfter&&after.PeriodicRiders.Length==before.PeriodicRiders.Length,
                        "A miss rolled damage, created a rider or failed to retain the attack's exact RNG endpoint.");
                    SniperConservation(after,20);var finalBytes=Bytes(s);
                    var path=Path.Combine(directory,"soldier-sniper-natural-"+natural+".ddsave");new FileSaveStore().Save(path,after);
                    var restored=new Simulation(p,new FileSaveStore().Load(path),ExecutionProfile.Laboratory);
                    Require(finalBytes.SequenceEqual(Bytes(restored))&&restored.Execute(host,command).Outcome==Outcome.Duplicate
                        &&finalBytes.SequenceEqual(Bytes(restored)),"A committed shot's strict restore or exact retry spent resources or changed RNG.");
                    evidence.Add("natural="+natural+";dice="+string.Join(",",shot.Damage.Dice)+";DEX="+amendment.DexterityModifier
                        +";ammo="+amendment.AmmunitionModifier+";other="+amendment.OtherModifier+";concealed="+amendment.Concealed
                        +";initial="+amendment.InitialDamageBeforeBonus+";bonus="+amendment.ConcealmentBonus+";afterDefense="+shot.Damage.AfterDefense);
                }
                File.WriteAllLines(Path.Combine(directory,"soldier-sniper-native-shot-evidence.txt"),evidence);
            });
            cases.Add("soldier_sniper_unavailable_allowances_empty_magazine_and_authority_reject_atomically",()=>{
                var empty=World(SniperGameplayPolicy());BeginEncounter(empty);
                WorldCommit(empty,Tac(empty,CommandKind.SelectCombatStance,stance:(int)CombatStance.Aggressive));
                RejectUnchanged(empty,host,SniperCommand(empty),"NoAmmunition");
                var spent=World(SniperGameplayPolicy());PrepareSoldierTechniqueTurn(spent);
                WorldCommit(spent,Tac(spent,CommandKind.ActivateTacticalReposition));
                Require(!SniperBonusAvailable(spent.Capture()),"The native Tactical Reposition did not actually spend the Bonus Action.");
                RejectUnchanged(spent,host,SniperCommand(spent),"BonusActionAlreadySpent");
                var s=World(SniperGameplayPolicy());PrepareSoldierTechniqueTurn(s);var intended=SniperCommand(s);
                RejectUnchanged(s,new Authority("sniper.no-control",Array.Empty<string>()),intended,"NotAuthorized");
                var stale=new Command("sniper.stale",intended.Actor,intended.ExpectedRevision-1,intended.Kind,intended.Target,ranged:intended.Ranged);
                var frozen=Bytes(s);var staleResult=s.Execute(host,stale);
                Require(staleResult.Outcome==Outcome.Rejected&&Bytes(s).SequenceEqual(frozen),"A stale Sniper request changed live state.");
                WorldCommit(s,TacticalTechniqueCommand(s,CommandKind.AttackRepeatingCrossbow,AdditionalTacticalActor.Id));
                Require(SniperBonusAvailable(s.Capture()),"An ordinary attack unexpectedly spent the Bonus Action.");
                RejectUnchanged(s,host,SniperCommand(s),"ActionAlreadySpent");
            });
            cases.Add("soldier_sniper_native_query_discovery_are_pure_and_expose_actual_costs",()=>{
                var s=World(SniperGameplayPolicy(SeedForNatural(18)));PrepareSoldierTechniqueTurn(s);var before=Bytes(s);
                var commands=s.DiscoverCommands(host,TestOnlyPolicy.ActorId).Where(x=>x.Command.Kind==CommandKind.SniperShot).ToArray();
                Require(commands.Length==1,"The genuine eligible Soldier did not discover its native Sniper command.");
                for(int repeat=0;repeat<3;repeat++) {
                    var q=s.QueryCommand(host,commands[0].Command);
                    Require(q.Supported&&q.Admissible&&q.Costs.Count==3
                        &&q.Costs.Single(x=>x.Kind=="action").Amount==1
                        &&q.Costs.Single(x=>x.Kind=="bonus-action").Amount==1
                        &&q.Costs.Single(x=>x.Kind=="ammunition").Amount==1
                        &&q.Costs.Single(x=>x.Kind=="ammunition").ResourceId==RepeatingCrossbowFixture.AmmunitionId
                        &&Bytes(s).SequenceEqual(before),"Sniper query/discovery omitted a cost, fabricated ammunition or changed state/RNG.");
                }
            });
            cases.Add("soldier_sniper_typed_facade_preserves_authority_purity_costs_and_protected_results",()=>{
                var p=SniperGameplayPolicy(SeedForNatural(18),SoldierSniperShotRules.Crush);var s=World(p);PrepareSoldierTechniqueTurn(s);
                var facade=new SoldierSniperCommandsV1(s);string actor=TestOnlyPolicy.ActorId;
                var owner=new Authority(host.Principal,new[]{actor},inventoryOwners:new[]{actor});
                var revoked=new Authority(host.Principal,Array.Empty<string>(),inventoryOwners:new[]{actor});
                var noInventory=new Authority(host.Principal,new[]{actor});
                long revision=s.Capture().Revision;var before=Bytes(s);
                var description=facade.Describe(owner,actor,revision);
                Require(description.Status==SoldierSniperReadStatusV1.Available&&description.AutomaticFeaturePresent==true
                    &&description.Actor==actor&&description.ActionCost==1&&description.BonusActionCost==1&&description.ProjectileCost==1
                    &&description.BaseDieSides==12&&description.OrdinaryCrossbowDieSides==10&&description.OverwatchCrossbowDieSides==8
                    &&description.ActionSpent==false&&description.BonusActionAvailable==true
                    &&description.Weapons.Count==1&&description.Weapons[0].Loaded.Count==5
                    &&description.Weapons[0].Loaded.All(x=>x.LotId==RepeatingCrossbowFixture.AmmunitionId&&x.ProfileId==SoldierSniperShotRules.Crush&&!x.DetailsWithheld)
                    &&description.VisibleTargets.Contains(AdditionalTacticalActor.Id),
                    "The owning description lost the genuine feature, costs, weapon dice, actual magazine or natively visible target.");
                var discovery=facade.Discover(owner,actor,revision);
                var option=discovery.Options.Single(x=>x.Request.Target==AdditionalTacticalActor.Id&&x.Assessment.Admissible);
                Require(discovery.Status==SoldierSniperReadStatusV1.Available
                    &&facade.Explain(owner,option.Request,revision).Status==SoldierSniperReadStatusV1.NotRetained,
                    "Discovery did not expose an admissible native request or fabricated a pre-execution history result.");
                for(int i=0;i<3;i++) {
                    var repeated=facade.Discover(owner,actor,revision).Options.Single(x=>x.Request.Target==AdditionalTacticalActor.Id).Request;
                    Require(facade.Assess(owner,option.Request,revision).Admissible
                        &&repeated.Id==option.Request.Id&&repeated.Actor==option.Request.Actor
                        &&repeated.ExpectedRevision==option.Request.ExpectedRevision&&repeated.Target==option.Request.Target
                        &&repeated.TurnId==option.Request.TurnId&&repeated.WeaponId==option.Request.WeaponId
                        &&Bytes(s).SequenceEqual(before),
                        "Repeated owning assessment/discovery changed state, RNG, receipt identity or its deterministic typed request.");
                }
                var denied=facade.Describe(revoked,actor,revision);var stale=facade.Describe(owner,actor,revision-1);
                Require(denied.Status==SoldierSniperReadStatusV1.NotAuthorized&&denied.Actor==""&&denied.AutomaticFeaturePresent==null
                    &&denied.Weapons.Count==0&&denied.VisibleTargets.Count==0
                    &&stale.Status==SoldierSniperReadStatusV1.StaleObservation&&stale.Actor==""&&stale.ActionSpent==null
                    &&facade.Describe(noInventory,actor,revision).Weapons.Count==0,
                    "A revoked, stale or inventory-unprivileged read disclosed protected actor/equipment fields.");
                var unauthorizedAssessment=facade.Assess(revoked,option.Request,revision);
                Require(unauthorizedAssessment.Status==SoldierSniperReadStatusV1.NotAuthorized
                    &&unauthorizedAssessment.MatchingReceiptRevision==null&&Bytes(s).SequenceEqual(before),
                    "Unauthorized assessment exposed receipt/eligibility details or changed native state.");
                var submitted=facade.Execute(owner,option.Request);var after=s.Capture();var native=after.RangedAttacks.Single();
                Require(submitted.Outcome==Outcome.Committed&&submitted.Result.Status==SoldierSniperReadStatusV1.Available
                    &&submitted.Result.ActionCostCommitted==1&&submitted.Result.BonusActionCostCommitted==1&&submitted.Result.ProjectilesCommitted==1
                    &&submitted.Result.TargetDependentDetailsWithheld&&submitted.Result.AmmunitionModifier==null
                    &&submitted.Result.Concealed==null&&submitted.Result.ConcealmentBonus==null
                    &&submitted.Result.InitialDamageBeforeBonus==null&&submitted.Result.DamageBeforeDefense==null&&submitted.Result.DamageAfterDefense==null,
                    "The typed execution bypassed native payment or disclosed Crush/Plate, concealment or defense-dependent arithmetic from shooter ownership alone.");
                var allFacts=facade.Explain(host,option.Request,after.Revision);
                Require(allFacts.Status==SoldierSniperReadStatusV1.Available&&!allFacts.TargetDependentDetailsWithheld
                    &&allFacts.AmmunitionModifier==0&&allFacts.BaseDieSides==12
                    &&allFacts.DamageDice.SequenceEqual(native.Damage.Dice)&&allFacts.DamageBeforeDefense==native.Damage.Total
                    &&allFacts.DamageAfterDefense==native.Damage.AfterDefense,
                    "A separately authorized target controller did not receive the actual retained native result decomposition.");
                var frozen=Bytes(s);var replayAssessment=facade.Assess(owner,option.Request,after.Revision);
                Require(replayAssessment.Status==SoldierSniperReadStatusV1.AlreadyCommitted&&replayAssessment.MatchingReceiptRevision==after.Revision
                    &&facade.Execute(owner,option.Request).Outcome==Outcome.Duplicate&&Bytes(s).SequenceEqual(frozen),
                    "Typed exact retry rechecked spent gameplay eligibility or paid again.");
                Require(facade.Assess(revoked,option.Request,after.Revision).Status==SoldierSniperReadStatusV1.NotAuthorized
                    &&facade.Explain(revoked,option.Request,after.Revision).Status==SoldierSniperReadStatusV1.NotAuthorized
                    &&facade.Explain(noInventory,option.Request,after.Revision).Status==SoldierSniperReadStatusV1.Unavailable
                    &&facade.Execute(revoked,option.Request).Outcome==Outcome.Rejected&&Bytes(s).SequenceEqual(frozen),
                    "Current authority was not checked before exposing or retrying a matching historical receipt.");
                var restored=new Simulation(p,codec.Decode(frozen),ExecutionProfile.Laboratory);
                var restoredResult=new SoldierSniperCommandsV1(restored).Explain(owner,option.Request,after.Revision);
                Require(restoredResult.Status==SoldierSniperReadStatusV1.Available&&restoredResult.TargetDependentDetailsWithheld
                    &&restoredResult.DamageDice.SequenceEqual(submitted.Result.DamageDice)&&Bytes(restored).SequenceEqual(frozen),
                    "Typed retained results or disclosure rights changed on strict native save/replay.");
            });
            cases.Add("soldier_sniper_current_inventory_authority_precedes_fresh_execution_and_receipts",()=>{
                var p=SniperGameplayPolicy(SeedForNatural(18));var s=World(p);PrepareSoldierTechniqueTurn(s);
                string actor=TestOnlyPolicy.ActorId;
                var owner=new Authority(host.Principal,new[]{actor},inventoryOwners:new[]{actor});
                var revokedInventory=new Authority(host.Principal,new[]{actor});
                var command=SniperCommand(s);
                var request=new SniperShotRequestV1(command.Id,command.Actor,command.ExpectedRevision,command.Target,
                    command.Ranged.TurnId,command.Ranged.WeaponId);
                var facade=new SoldierSniperCommandsV1(s);
                void DeniedBeforeReceipt(Simulation current,SoldierSniperCommandsV1 surface,string phase) {
                    var before=Bytes(current);long revision=current.Capture().Revision;
                    var native=current.AssessCommandFactsV1(revokedInventory,command,revision);
                    var projected=surface.Assess(revokedInventory,request,revision);
                    Require(native.Status==NativeAssessmentStatusV1.Rejected
                        &&native.Constraint?.NativeCode=="InventoryNotAuthorized"
                        &&native.MatchingReceiptRevision==null&&native.InitialEligibility==null&&native.CommitFeasibility==null
                        &&projected.Status==SoldierSniperReadStatusV1.Unavailable&&!projected.Admissible
                        &&projected.MatchingReceiptRevision==null&&Bytes(current).SequenceEqual(before),
                        phase+": missing current inventory authority reached gameplay eligibility or exposed a matching receipt.");
                    RejectUnchanged(current,revokedInventory,command,"InventoryNotAuthorized");
                    var submitted=surface.Execute(revokedInventory,request);
                    Require(submitted.Outcome==Outcome.Rejected&&submitted.Assessment.MatchingReceiptRevision==null
                        &&submitted.Result==null&&Bytes(current).SequenceEqual(before),
                        phase+": native or typed execution spent resources or accepted a receipt without current inventory rights.");
                }
                DeniedBeforeReceipt(s,facade,"Fresh source-built shot");
                var accepted=facade.Execute(owner,request);
                Require(accepted.Outcome==Outcome.Committed&&s.Capture().RangedAttacks.Count()==1,
                    "The control shot with actual actor and inventory authority did not commit.");
                var committed=Bytes(s);
                Require(facade.Execute(owner,request).Outcome==Outcome.Duplicate&&Bytes(s).SequenceEqual(committed),
                    "The authorized exact retry did not preserve its paid native receipt.");
                DeniedBeforeReceipt(s,facade,"Matching receipt after inventory revocation");
                var restored=new Simulation(p,codec.Decode(committed),ExecutionProfile.Laboratory);
                DeniedBeforeReceipt(restored,new SoldierSniperCommandsV1(restored),"Restored matching receipt after inventory revocation");
                Require(Bytes(restored).SequenceEqual(committed),"Authority denial changed the strict-restored native history.");
                File.WriteAllBytes(Path.Combine(directory,"soldier-sniper-inventory-authority.ddsave"),committed);
            });
            cases.Add("soldier_sniper_typed_exact_retry_after_lawful_turn_advance_keeps_current_details",()=>{
                var p=SniperGameplayPolicy(SeedForNatural(18));var s=World(p);PrepareSoldierTechniqueTurn(s);
                string actor=TestOnlyPolicy.ActorId;var owner=new Authority(host.Principal,new[]{actor},inventoryOwners:new[]{actor});
                var revokedInventory=new Authority(host.Principal,new[]{actor});var facade=new SoldierSniperCommandsV1(s);
                var command=SniperCommand(s);var request=new SniperShotRequestV1(command.Id,actor,command.ExpectedRevision,
                    command.Target,command.Ranged.TurnId,command.Ranged.WeaponId);
                var first=facade.Execute(owner,request);Require(first.Outcome==Outcome.Committed,"The owned control shot did not commit.");
                TacEnd(s);long currentRevision=s.Capture().Revision;var frozen=Bytes(s);
                Require(currentRevision>first.Revision,"The native end-turn command did not advance the observation revision.");
                var duplicate=facade.Execute(owner,request);
                Require(duplicate.Outcome==Outcome.Duplicate&&duplicate.Revision==first.Revision
                    &&duplicate.Result.Status==SoldierSniperReadStatusV1.Available
                    &&duplicate.Result.CommitRevision==first.Revision&&duplicate.Result.ObservedRevision==currentRevision
                    &&duplicate.Assessment.MatchingReceiptRevision==first.Revision
                    &&duplicate.Result.DamageDice.SequenceEqual(first.Result.DamageDice)&&Bytes(s).SequenceEqual(frozen),
                    "A lawful later-turn retry lost the original receipt or used its old commit revision as the current result observation.");
                var denied=facade.Execute(revokedInventory,request);
                Require(denied.Outcome==Outcome.Rejected&&denied.Result==null&&denied.Assessment.MatchingReceiptRevision==null
                    &&Bytes(s).SequenceEqual(frozen),"Refreshing retry details bypassed current inventory authority or changed state.");
                var restored=new Simulation(p,codec.Decode(frozen),ExecutionProfile.Laboratory);
                var replay=new SoldierSniperCommandsV1(restored).Execute(owner,request);
                Require(replay.Outcome==Outcome.Duplicate&&replay.Revision==first.Revision
                    &&replay.Result.Status==SoldierSniperReadStatusV1.Available&&replay.Result.CommitRevision==first.Revision
                    &&replay.Result.ObservedRevision==currentRevision&&Bytes(restored).SequenceEqual(frozen),
                    "The current-observation exact retry did not survive strict save/restore.");
            });
            cases.Add("soldier_sniper_earned_command_step_uses_paid_shot_receipt_and_replays_ally_move",()=>{
                var p=CommandStepPolicy().EnableSoldierSniperShotV1();var s=World(p);
                WorldCommit(s,AwardMilestone(s,"opening.milestone.soldier-2",id:"sniper-step.milestone.2"));
                WorldCommit(s,AdvanceLevel(s,id:"sniper-step.advance.2"));
                WorldCommit(s,AwardMilestone(s,"opening.milestone.soldier-3",id:"sniper-step.milestone.3"));
                WorldCommit(s,new Command("sniper-step.advance.3",TestOnlyPolicy.ActorId,s.Capture().Revision,
                    CommandKind.AdvanceCharacterLevel,"opening.milestone.soldier-3",
                    advancement:new CharacterAdvancementRequest(new[]{CharacterFeatureIds.CommandStep,CharacterFeatureIds.TacticalAssessment})));
                Require(s.Capture().Characters.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).Levels.Count==3
                    &&s.Capture().CharacterFeatureGrants.Any(x=>x.ActorId==TestOnlyPolicy.ActorId
                        &&x.FeatureId==CharacterFeatureIds.CommandStep&&x.ClassLevel==3),
                    "Command Step was not acquired through the actual earned Soldier level-three producer.");
                WorldStep(s,-1,0,actor:TestOnlyPolicy.CompanionId);WorldAdvance(s,1);
                WorldStep(s,0,-1,actor:TestOnlyPolicy.CompanionId);WorldAdvance(s,1);
                WorldStep(s,-1,0,actor:TestOnlyPolicy.CompanionId);WorldAdvance(s,1);
                WorldStep(s,0,-1,actor:TestOnlyPolicy.CompanionId);WorldAdvance(s,1);WorldAdvance(s,2);
                PrepareSoldierTechniqueTurn(s);
                var before=Bytes(s);var replay=new Simulation(p,codec.Decode(before),ExecutionProfile.Laboratory);
                var shot=SniperCommand(s);WorldCommit(s,shot);WorldCommit(replay,shot);
                Require(Bytes(s).SequenceEqual(Bytes(replay)),"The paid Sniper Action did not replay before Command Step discovery.");
                var offer=s.DiscoverCommands(host,TestOnlyPolicy.ActorId).Single(x=>x.Command.Kind==CommandKind.OfferCommandStep);
                Require(offer.Query.Admissible&&offer.Command.Combat.WeaponId==shot.Id
                    &&s.Capture().WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).ActionSpent
                    &&!SniperBonusAvailable(s.Capture())&&s.Capture().RepeatingCrossbows.Single().LoadedBoltLots.Count==4,
                    "The lawful Command Step offer was not linked to the actual Action-plus-Bonus-Action Sniper receipt.");
                WorldCommit(s,offer.Command);WorldCommit(replay,offer.Command);var pending=Bytes(s);
                Require(pending.SequenceEqual(Bytes(replay)),"The pending Command Step offer did not replay after the real shot.");
                s=new Simulation(p,codec.Decode(pending),ExecutionProfile.Laboratory);
                var allyBefore=s.Capture().WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.CompanionId);
                var response=s.DiscoverCommands(host,TestOnlyPolicy.CompanionId).Single(x=>x.Command.Kind==CommandKind.RespondCommandStep
                    &&x.Command.Combat.Choice&&x.Command.X==1&&x.Command.Y==0);
                WorldCommit(s,response.Command);WorldCommit(replay,response.Command);var state=s.Capture();
                var accepted=state.CommandStepOffers.Single(x=>x.Id==offer.Command.Id);
                var movement=state.TacticalMoves.Single(x=>x.Id==accepted.MoveId);
                Require(accepted.Status==CommandStepOfferStatus.Accepted&&movement.Kind==TacticalMoveKind.CommandStep
                    &&movement.Status==TacticalMoveStatus.Completed&&movement.ParentCommandStepOffer==accepted.Id
                    &&movement.CostPaid==5&&movement.Reactors.Count==0
                    &&state.Actors.Single(x=>x.Id==TestOnlyPolicy.CompanionId).X==1
                    &&state.Actors.Single(x=>x.Id==TestOnlyPolicy.CompanionId).Y==0
                    &&state.WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.CompanionId).MovementSpent==allyBefore.MovementSpent
                    &&state.RangedAttacks.Count()==1&&state.RepeatingCrossbows.Single().LoadedBoltLots.Count==4
                    &&Bytes(s).SequenceEqual(Bytes(replay)),
                    "The willing ally move lost the paid shot link, consumed normal movement/ammunition, or diverged after pending restore.");
                var finished=Bytes(s);var restored=new Simulation(p,codec.Decode(finished),ExecutionProfile.Laboratory);
                Require(Bytes(restored).SequenceEqual(finished)&&restored.Execute(host,response.Command).Outcome==Outcome.Duplicate
                    &&Bytes(restored).SequenceEqual(finished),"The completed Sniper-linked Command Step failed strict restore or exact retry.");
                File.WriteAllBytes(Path.Combine(directory,"soldier-sniper-command-step-pending.ddsave"),pending);
                File.WriteAllBytes(Path.Combine(directory,"soldier-sniper-command-step-complete.ddsave"),finished);
            });
            cases.Add("soldier_sniper_actual_tips_apply_once_to_ordinary_warning_covering_and_sniper_hits",()=>{
                foreach(string tip in new[]{SoldierSniperShotRules.Standard,SoldierSniperShotRules.Bleed,SoldierSniperShotRules.Crush})
                foreach(var kind in new[]{CommandKind.AttackRepeatingCrossbow,CommandKind.WarningShot,CommandKind.CoveringFire,CommandKind.SniperShot}) {
                    var s=World(SniperGameplayPolicy(SeedForNatural(18),tip));PrepareSoldierTechniqueTurn(s);
                    WorldCommit(s,TacticalTechniqueCommand(s,kind,AdditionalTacticalActor.Id));var state=s.Capture();var shot=state.RangedAttacks.Single();
                    var amendment=shot.Damage.Amendment;int modifier=tip==SoldierSniperShotRules.Standard?2:tip==SoldierSniperShotRules.Bleed?3:0;
                    Require(shot.Attack.Hit&&amendment.AmmunitionModifier==modifier
                        &&amendment.BaseDieSides==(kind==CommandKind.SniperShot?12:10)
                        &&state.AmmunitionLots.Single(x=>x.Id==shot.AmmunitionLotId).ProfileId==tip
                        &&(kind!=CommandKind.WarningShot||amendment.DexterityModifier==0)
                        &&state.PeriodicRiders.Count(x=>x.ProfileId=="ammunition.bleed.v1"&&x.Present)==(tip==SoldierSniperShotRules.Bleed?1:0),
                        "An individual native shot lost its actual tip, changed its base die, granted Warning Shot DEX, or treated non-Plate armor as Plate.");
                    SniperConservation(state,20);
                }
            });
            cases.Add("soldier_sniper_genuine_bleed_hit_ticks_twice_and_restores_between_target_starts",()=>{
                var p=SniperGameplayPolicy(SeedForNatural(18),SoldierSniperShotRules.Bleed);var s=World(p);PrepareSoldierTechniqueTurn(s);
                WorldCommit(s,SniperCommand(s));var afterHit=s.Capture();var rider=afterHit.PeriodicRiders.Single(x=>x.ProfileId=="ammunition.bleed.v1");
                long hp=afterHit.Lives.Single(x=>x.ActorId==AdditionalTacticalActor.Id).Hp;uint random=afterHit.RandomState;
                Require(rider.Present&&rider.RemainingTicks==2&&rider.NextStartSlot>afterHit.WorldSchedule.ProcessedSlot,
                    "A genuine Bleed projectile did not schedule exactly two future target starts.");
                SniperAdvanceToSlot(s,rider.NextStartSlot);var once=s.Capture();var remaining=once.PeriodicRiders.Single(x=>x.Id==rider.Id);
                Require(remaining.Present&&remaining.RemainingTicks==1&&once.Lives.Single(x=>x.ActorId==AdditionalTacticalActor.Id).Hp==hp-1
                    &&once.RandomState==random,"The first fixed Bleed tick used damage RNG, incorrect damage, or expired the second tick.");
                var path=Path.Combine(directory,"soldier-sniper-bleed-between-starts.ddsave");new FileSaveStore().Save(path,once);
                var restored=new Simulation(p,new FileSaveStore().Load(path),ExecutionProfile.Laboratory);
                Require(Bytes(s).SequenceEqual(Bytes(restored)),"The remaining Bleed marker changed during strict restore.");
                SniperAdvanceToSlot(s,remaining.NextStartSlot);SniperAdvanceToSlot(restored,remaining.NextStartSlot);var twice=s.Capture();
                Require(!twice.PeriodicRiders.Single(x=>x.Id==rider.Id).Present
                    &&twice.Lives.Single(x=>x.ActorId==AdditionalTacticalActor.Id).Hp==hp-2&&twice.RandomState==random
                    &&Bytes(s).SequenceEqual(Bytes(restored)),"Bleed did not expire after exactly two deterministic native regular starts.");
            });
            cases.Add("soldier_sniper_native_unseen_bonus_survives_cancelled_advantage_without_unseen_firing_disclosure",()=>{
                // Explicit authored sight profiles and a declared condition event; this is not
                // acceptance of general stealth, Campfire sensory content or a hidden-state save edit.
                foreach(bool poisoned in new[]{false,true}) {
                    var p=SniperObservationPolicy(SniperUnseenHitSeed(poisoned),poisoned);var s=World(p);
                    if(poisoned)WorldCommit(s,CCCommand(s,"sniper-poison"));
                    PrepareSoldierTechniqueTurn(s);var before=s.Capture();
                    Require(ObservationRules.CanSee(before,TestOnlyPolicy.ActorId,AdditionalTacticalActor.Id)
                        &&!ObservationRules.CanSee(before,AdditionalTacticalActor.Id,TestOnlyPolicy.ActorId)
                        &&!ObservationRules.LocationKnown(before,AdditionalTacticalActor.Id,TestOnlyPolicy.ActorId),
                        "Authored sensing did not produce the actual asymmetric pre-shot observation state.");
                    var saved=Bytes(s);var replay=new Simulation(p,codec.Decode(saved),ExecutionProfile.Laboratory);var command=SniperCommand(s);
                    WorldCommit(s,command);WorldCommit(replay,command);var after=s.Capture();var shot=after.RangedAttacks.Single();var a=shot.Damage.Amendment;
                    Require(shot.Attack.Hit&&a.Concealed&&a.ConcealmentBonus>0
                        &&a.ConcealmentBonus==a.InitialDamageBeforeBonus*3/20
                        &&shot.Damage.Total==a.InitialDamageBeforeBonus+a.ConcealmentBonus
                        &&(poisoned?shot.Attack.Second==0:shot.Attack.Second>0)
                        &&!ObservationRules.LocationKnown(after,AdditionalTacticalActor.Id,TestOnlyPolicy.ActorId)
                        &&!ObservationRules.CanSee(after,AdditionalTacticalActor.Id,TestOnlyPolicy.ActorId)
                        &&after.ObserverKnowledge.Where(x=>x.ObserverId==AdditionalTacticalActor.Id&&x.TargetId==TestOnlyPolicy.ActorId)
                            .All(x=>x.Evidence!=ObservationEvidenceKind.AttackEvidence)
                        &&!ObservationRules.LocationKnown(after,TestOnlyPolicy.CompanionId,TestOnlyPolicy.ActorId)
                        &&Bytes(s).SequenceEqual(Bytes(replay)),
                        "Unseen entitlement was mistaken for final advantage, firing was disclosed to an observer without sight, or native replay changed the result.");
                }
            });
            cases.Add("soldier_sniper_source_built_overwatch_uses_actual_tips_d8_reaction_and_pending_replay",()=>{
                foreach(string tip in new[]{SoldierSniperShotRules.Standard,SoldierSniperShotRules.Bleed,SoldierSniperShotRules.Crush}) {
                    var p=TacticalTechniquePolicy(SeedForNatural(18)).EnableSoldierOverwatchV1(
                        new OverwatchDesignationFixture(),new OverwatchExecutionFixture()).EnableSoldierSniperShotV1(tip);
                    var s=World(p);
                    Require(s.Capture().PeriodicRiders.Length==0&&s.Capture().PeriodicRiderEvents.Length==0,
                        "Source-built Overwatch began with synthetic rider events or preexisting effects.");
                    PrepareSoldierTechniqueTurn(s);
                    WorldCommit(s,new Command("sniper.ow.designate",TestOnlyPolicy.ActorId,s.Capture().Revision,CommandKind.DesignateOverwatch,
                        s.Capture().Encounter.CurrentTurnId,x:1,y:-1));
                    Require(!SniperBonusAvailable(s.Capture()),"Real Overwatch designation did not pay its Bonus Action.");
                    int guard=0;while(s.Capture().Encounter.CurrentActor!=AdditionalTacticalActor.Id&&guard++<3)TacEnd(s);
                    Require(s.Capture().Encounter.CurrentActor==AdditionalTacticalActor.Id,"The real enemy turn did not arrive for the Overwatch trigger.");
                    if(TestOnlyClubAttackPolicy.ActiveStance(s.Capture(),AdditionalTacticalActor.Id)==null)
                        WorldCommit(s,Tac(s,CommandKind.SelectCombatStance,actor:AdditionalTacticalActor.Id,stance:(int)CombatStance.Guarded));
                    TacStep(s,3,0);var offered=s.Capture();
                    Require(offered.OverwatchOffers.Count(x=>x.Status==OverwatchOfferStatus.Pending)==1,
                        "Actual movement into the paid source-built Overwatch zone did not create its response.");
                    var pending=Bytes(s);var replay=new Simulation(p,codec.Decode(pending),ExecutionProfile.Laboratory);
                    Require(pending.SequenceEqual(Bytes(replay)),"Pending source-built Overwatch response did not round-trip canonically.");
                    var response=OverwatchResponse(s,true);WorldCommit(s,response);WorldCommit(replay,response);var after=s.Capture();var shot=after.RangedAttacks.Single();
                    var amendment=shot.Damage.Amendment;int expected=tip==SoldierSniperShotRules.Standard?2:tip==SoldierSniperShotRules.Bleed?3:0;
                    var die=DiceStream.Draw(shot.Attack.RandomAfter,8);
                    Require(shot.Attack.Hit&&!shot.Attack.Critical&&shot.Damage.Dice.SequenceEqual(new[]{die.Value+1})
                        &&amendment.AttackKind=="overwatch"&&amendment.BaseDieSides==8&&!amendment.Concealed
                        &&amendment.AmmunitionModifier==expected&&amendment.ConcealmentBonus==0
                        &&after.RepeatingCrossbows.Single().LoadedBoltLots.Count==4&&after.AmmunitionLots.Single().AvailableQuantity==15
                        &&!after.TacticalActors.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).ReactionAvailable
                        &&!after.WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).ReactionAvailable
                        &&after.WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).ActionSpent
                            ==offered.WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).ActionSpent
                        &&after.OverwatchRiderChoices.Single().Status==OverwatchRiderChoiceStatus.Pending
                        &&Bytes(s).SequenceEqual(Bytes(replay)),
                        "Overwatch lost d8, actual tip identity, one Reaction/projectile payment or its separately pending native rider choice.");
                    SniperConservation(after,20);var afterBytes=Bytes(s);
                    Require(s.Execute(host,response).Outcome==Outcome.Duplicate&&afterBytes.SequenceEqual(Bytes(s)),
                        "An exact Overwatch-response retry paid or rolled again.");
                    var pendingPath=Path.Combine(directory,"soldier-sniper-overwatch-"+tip+"-pending-rider.ddsave");new FileSaveStore().Save(pendingPath,after);
                    replay=new Simulation(p,new FileSaveStore().Load(pendingPath),ExecutionProfile.Laboratory);
                    Require(afterBytes.SequenceEqual(Bytes(replay)),"Actual special ammunition or pending rider choice changed on strict restore.");
                    var choice=OverwatchRiderCommand(s,tip==SoldierSniperShotRules.Bleed?OverwatchRider.Bleed:OverwatchRider.Snare);
                    WorldCommit(s,choice);WorldCommit(replay,choice);
                    Require(Bytes(s).SequenceEqual(Bytes(replay)),"Restored source-owned rider choice changed deterministic continuation.");
                    if(tip==SoldierSniperShotRules.Bleed) {
                        var chosen=s.Capture();var ammo=chosen.PeriodicRiders.Single(x=>x.ProfileId=="ammunition.bleed.v1");
                        var overwatch=chosen.PeriodicRiders.Single(x=>x.ProfileId==PeriodicRiderFixture.ProfileId);
                        Require(ammo.NextStartSlot==overwatch.NextStartSlot&&ammo.RemainingTicks==2&&overwatch.RemainingTicks==1,
                            "Actual ammo and separately selected Overwatch Bleed did not retain distinct source clocks.");
                        SniperAdvanceToSlot(s,ammo.NextStartSlot);SniperAdvanceToSlot(replay,ammo.NextStartSlot);var first=s.Capture();
                        var ammoTick=first.PeriodicRiderEvents.Single(x=>x.Kind==PeriodicRiderEventKind.Tick&&x.RiderId==ammo.Id);
                        var owTick=first.PeriodicRiderEvents.Single(x=>x.Kind==PeriodicRiderEventKind.Tick&&x.RiderId==overwatch.Id);
                        Require(ammoTick.Outcome==PeriodicRiderOutcome.FamilyLost&&ammoTick.Die==0&&ammoTick.Amount==0&&ammoTick.WordsConsumed==0
                            &&owTick.Outcome==PeriodicRiderOutcome.Damage&&owTick.Die>=1&&owTick.Die<=4
                            &&first.PeriodicRiders.Single(x=>x.Id==ammo.Id).RemainingTicks==1
                            &&!first.PeriodicRiders.Single(x=>x.Id==overwatch.Id).Present&&Bytes(s).SequenceEqual(Bytes(replay)),
                            "Native d4-versus-fixed-one arbitration stacked damage, consumed ammo RNG or discarded the second ammunition tick.");
                    }
                }
            });
            cases.Add("soldier_sniper_automatic_grant_survives_genuine_earned_level_two_three_four",()=>{
                var p=new TestOnlySharedWorldPolicy(SoldierCharacterBuildFixture.ForTacticalTechniques(),new OverwatchFoundationFixture(),
                    new CharacterAdvancementFixture(null,false,false,true,true,true,true,true),new SharedCombatFixture(26,1,26))
                    .EnableSoldierSniperShotV1();var s=World(p);
                AdvanceSoldierToLevelThree(s,"sniper.earned");
                WorldCommit(s,AwardMilestone(s,"opening.milestone.soldier-4",id:"sniper.milestone.4"));
                WorldCommit(s,new Command("sniper.advance.4",TestOnlyPolicy.ActorId,s.Capture().Revision,CommandKind.AdvanceCharacterLevel,
                    "opening.milestone.soldier-4",advancement:new CharacterAdvancementRequest(new[]{CharacterFeatureIds.DefensiveFormation},
                        new[]{CharacterAbility.Wisdom,CharacterAbility.Wisdom})));
                var state=s.Capture();
                Require(state.Characters.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).Levels.Count==4
                    &&state.CharacterAdvancements.Where(x=>x.ActorId==TestOnlyPolicy.ActorId).Select(x=>x.ClassLevel).SequenceEqual(new[]{2,3,4})
                    &&state.CharacterFeatureGrants.Count(x=>x.ActorId==TestOnlyPolicy.ActorId&&x.FeatureId==SoldierSniperShotRules.FeatureId)==1
                    &&state.CharacterAdvancements.All(x=>!x.SelectedFeatureIds.Contains(SoldierSniperShotRules.FeatureId))
                    &&Bytes(s).SequenceEqual(Bytes(new Simulation(p,codec.Decode(Bytes(s)),ExecutionProfile.Laboratory))),
                    "Earned advancement duplicated/lost the automatic feature, spent a selection on it, or failed strict replay.");
            });
            cases.Add("soldier_sniper_legacy_content_retains_d10_no_tip_bonus_and_old_save_layout",()=>{
                var p=TacticalTechniquePolicy(SeedForNatural(20),26,26);var s=World(p);PrepareSoldierTechniqueTurn(s);
                RejectUnchanged(s,host,SniperCommand(s),"SniperShotNotOwned");
                WorldCommit(s,TacticalTechniqueCommand(s,CommandKind.AttackRepeatingCrossbow,AdditionalTacticalActor.Id));var state=s.Capture();var shot=state.RangedAttacks.Single();
                var first=DiceStream.Draw(shot.Attack.RandomAfter,10);var second=DiceStream.Draw(first.NextState,10);
                Require(!SoldierSniperContent.IsEnabled(state)&&shot.Damage.Amendment==null
                    &&shot.Damage.Dice.SequenceEqual(new[]{first.Value+1,second.Value+1})
                    &&state.AmmunitionLots.Single().ProfileId=="ammunition.crossbow-bolts-20"
                    &&shot.Damage.FlatModifier==2&&Bytes(s).SequenceEqual(Bytes(new Simulation(p,codec.Decode(Bytes(s)),ExecutionProfile.Laboratory))),
                    "The opt-in amendment changed historical d10 damage, ammunition bonuses, save encoding or replay.");
            });
            cases.Add("soldier_sniper_isolated_record_tampering_and_legacy_quantity_limits_reject",()=>{
                Throws<ArgumentException>(()=>new AmmunitionLotRecord("probe.lot","ammunition.crossbow-bolts-20","probe.owner","probe.owner",21,21,true));
                Throws<ArgumentException>(()=>new AmmunitionLotRecord("probe.lot",SoldierSniperShotRules.Standard,"probe.owner","probe.owner",1001,1001,true));
                Throws<ArgumentException>(()=>new RangedDamageAmendment("sniper",10,0,2,0,false,0,12));
                Throws<ArgumentException>(()=>new RangedDamageAmendment("ordinary",10,0,2,0,true,1,12));
                Throws<ArgumentException>(()=>new RangedDamageAmendment("warning",10,1,2,0,false,0,13));
                Throws<ArgumentException>(()=>new RangedDamageAmendment("sniper",12,0,2,0,true,3,12));
                var valid=new RangedDamageAmendment("sniper",12,0,2,0,true,1,12);
                Throws<ArgumentException>(()=>new RangedDamageRoll(new[]{10},3,14,14,1,1,1,0,0,0,0,valid));
                Throws<ArgumentException>(()=>new RangedDamageRoll(Array.Empty<int>(),2,2,2,0,1,1,0,0,0,0,
                    new RangedDamageAmendment("sniper",12,0,2,0,false,0,2)));
                Require(new RangedDamageRoll(Array.Empty<int>(),0,0,0,0,1,1,0,0,0,0,
                    new RangedDamageAmendment("sniper",12,0,0,0,true,0,0)).Amendment.Concealed,
                    "A miss could not truthfully retain its pre-reveal concealment entitlement.");
            });
            cases.Add("soldier_sniper_isolated_integer_type_allocation_vectors_and_overflow",()=>{
                for(long a=0;a<=20;a++)for(long b=0;b<=20;b++)for(long c=0;c<=20;c++) {
                    var input=new[]{new KeyValuePair<string,long>("piercing",a),new KeyValuePair<string,long>("fire",b),new KeyValuePair<string,long>("cold",c)};
                    var result=SoldierSniperShotRules.ApplyConcealment(input);var reversed=SoldierSniperShotRules.ApplyConcealment(input.Reverse());
                    Require(result.Values.Sum()==(a+b+c)*23/20&&result.OrderBy(x=>x.Key,StringComparer.Ordinal).SequenceEqual(reversed.OrderBy(x=>x.Key,StringComparer.Ordinal)),
                        "The isolated typed-damage calculation changed the exact total or depended on input order.");
                }
                var tied=SoldierSniperShotRules.ApplyConcealment(new[]{new KeyValuePair<string,long>("fire",3),new KeyValuePair<string,long>("cold",3),new KeyValuePair<string,long>("piercing",1)});
                Require(tied["cold"]==4&&tied["fire"]==3&&tied["piercing"]==1,"Canonical type ID did not break an equal fractional-remainder tie.");
                Require(SoldierSniperShotRules.Bonus(15)==2&&SoldierSniperShotRules.Bonus(16)==2&&SoldierSniperShotRules.Bonus(18)==2&&SoldierSniperShotRules.Bonus(13)==1,
                    "Owner-approved example bonus arithmetic changed.");
                Throws<ArgumentOutOfRangeException>(()=>SoldierSniperShotRules.Bonus(-1));
                Throws<OverflowException>(()=>SoldierSniperShotRules.ApplyConcealment(new[]{new KeyValuePair<string,long>("piercing",long.MaxValue)}));
                Throws<OverflowException>(()=>SoldierSniperShotRules.ApplyConcealment(new[]{new KeyValuePair<string,long>("piercing",long.MaxValue),new KeyValuePair<string,long>("piercing",1)}));
            });
        }
    }
}
#endif
