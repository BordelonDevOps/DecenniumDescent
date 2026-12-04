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
        private static Simulation CampPoisonCleric(uint seed,List<Command> commands=null,Action<Simulation> partial=null)
        {
            var s=CampPoisonPrepared(seed,commands,partial);CampPoisonAdverseApproach(s,commands);
            CampPoisonCommit(s,CampPoisonCoat(s),commands);CampPoisonCommit(s,CampPoisonAttack(s,CampfireSourceRosterContent.Cleric),commands);
            var current=s.Capture();var attack=current.MeleeAttacks.Single();var save=current.SourcePoison.Saves.Single();
            Require(attack.Attack.Hit&&!attack.Attack.Critical&&attack.Damage.Provenance.RawDamage==5
                &&!attack.Damage.Provenance.Groups.Any(x=>x.SourceId=="thief.engine.sneak-attack")
                &&current.Lives.Single(x=>x.ActorId==CampfireSourceRosterContent.Cleric).Hp==30
                &&save.Dc==14&&save.ConstitutionModifier==3&&save.ProficiencyBonus==0&&save.Wounds==0&&save.StrainModifier==0
                &&save.Aura.Qualified&&save.Aura.Bonus==1&&save.Modifier==4&&!save.Success&&!save.RawAdvantage&&!save.RawDisadvantage
                &&save.RecipeId=="poison.venombite"&&CampPoisoned(current,CampfireSourceRosterContent.Cleric),
                "Genuine adverse route lost exact injury, selected Sneak eligibility, CON+Faith save or native Venombite.");
            return s;
        }
        private static void AddCampfirePoisonContinuationCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_poison_genuine_venombite_rite_cure_and_five_paths",()=>{
                uint seed=CampPoisonClericSeed();var policy=CampfireSourceScenario.CreatePoisonPolicy(seed);var codec=new SnapshotCodec();
                var initial=Bytes(World(policy));var commands=new List<Command>();byte[] checkpoint=null;int checkpointCount=0;
                var s=CampPoisonCleric(seed,commands,p=>{checkpoint=Bytes(p);checkpointCount=commands.Count;});
                string cleric=CampfireSourceRosterContent.Cleric,thief=CampfireSourceRosterContent.Thief;
                var application=s.Capture().SourcePoison.Applications.Single();var coating=s.Capture().SourcePoison.Coatings.Single();
                Require(application.NormalComponentId!=""&&application.CriticalComponentId==""&&!application.CapacityPrevented
                    &&application.NextTargetTurn==48011&&application.NormalExpiresAt==s.Capture().WorldSchedule.Start(48012),
                    "Actual Venombite lost original next-future target-End identity.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-actual-poisoned-cleric.ddsave"),s.Capture());
                CampHealingAdvance(s,cleric,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
                Require(CampPoisoned(s.Capture(),cleric)&&s.Capture().RuleClock<application.NormalExpiresAt,"Genuine Poisoned expired before its intended cure turn.");
                var cure=CampHealingRite(s,cleric,RadianceCurePreference.Poisoned);CampHealingCommit(s,cure,commands);var healed=s.Capture();
                Require(!CampPoisoned(healed,cleric)&&healed.HealingRites.Single().ActualGain==5
                    &&healed.SourceRadianceUses.Single().EndedApplicationIds.SequenceEqual(new[]{application.NormalComponentId})
                    &&healed.SourceRadianceUses.Single().AdditionalGain==0&&healed.ResonancePools.Single(x=>x.ActorId==cleric).Current==7
                    &&healed.SourcePoison.Coatings.Single().Id==coating.Id&&healed.SourcePoison.Coatings.Single().Present,
                    "Positive original Rite did not cure exact earned Poisoned, or its capped Radiance erased coating/source history.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-actual-rite-cured.ddsave"),healed);
                CampHealingAdvance(s,thief,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
                CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:1),commands);
                CampPoisonCommit(s,CampPoisonAttack(s,CampfireSourceScenario.Enemies[1]),commands);
                Require(s.Capture().SourcePoison.AttackAttempts.Count==2&&s.Capture().SourcePoison.Coatings.Single().EndReason==SourcePoisonCoatingEndReason.AttemptsSpent,
                    "Cured gameplay could not continue using the actual remaining coating attempt.");
                var expected=Bytes(s);
                for(int mode=0;mode<5;mode++){
                    var path=mode==0?World(CampfireSourceScenario.CreatePoisonPolicy(seed)):
                        new Simulation(CampfireSourceScenario.CreatePoisonPolicy(seed),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                    foreach(var c in commands.Skip(mode==2?checkpointCount:0)){
                        var authority=CampPoisonAuthority(c);var result=path.Execute(authority,c);
                        Require(result.Outcome==Outcome.Committed,"Poison complete mode "+mode+" rejected "+c.Kind+": "+result.Code);
                        if(mode==3){var bytes=Bytes(path);Require(path.Execute(authority,c).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(path)),
                            "Poison retry repeated rest, dose, attack/save, healing, condition cure or a regular Start.");}
                        if(mode==4)path=new Simulation(CampfireSourceScenario.CreatePoisonPolicy(seed),codec.Decode(Bytes(path)),ExecutionProfile.Laboratory);
                    }
                    Require(expected.SequenceEqual(Bytes(path)),"Complete poison mode "+mode+" diverged.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-path-"+mode+".ddsave"),path.Capture());
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-poison-five-paths.txt"),new[]{
                    "Commands="+commands.Count+"; bytes="+expected.Length+"; five equal final saves.",
                    "Fresh; restored zero-dose genesis; restored genuine partial preparation; exact retry each command; restore each command.",
                    "Real initial8h -> three physical doses -> Bonus Action coating -> paid actual shortsword5 damage -> failedCON3+Faith1/DC14 -> positive paid Rite self-cure before expiry -> actual later attack with remaining attempt. No fabricated rest, HP, condition, RNG or resource history."});
            });
            cases.Add("campfire_poison_genuine_zero_gain_invocation_and_rite_distinction",()=>{
                uint seed=CampPoisonClericSeed();var s=CampPoisonCleric(seed);string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                var application=s.Capture().SourcePoison.Applications.Single();CampHealingAdvance(s,paladin,beneficiarySelection:CampSmiteBeneficiaries());
                CampLayCommit(s,CampLayCommand(s,cleric,4));var filled=s.Capture();
                Require(filled.SourceLayOnHands.Uses.Single().ActualGain==4&&filled.MercyHealing.Single().ActualGain==1
                    &&filled.Lives.Single(x=>x.ActorId==cleric).Hp==35&&CampPoisoned(filled,cleric),
                    "Actual LoH4+Mercy1 did not establish fullHP with the same still-present Poisoned component.");
                CampHealingAdvance(s,cleric,beneficiarySelection:CampSmiteBeneficiaries());var before=Bytes(s);var codec=new SnapshotCodec();
                foreach(string branch in new[]{"invocation","rite","no-cure"}){
                    var path=new Simulation(CampfireSourceScenario.CreatePoisonPolicy(seed),codec.Decode(before),ExecutionProfile.Laboratory);
                    if(branch=="invocation"){
                        var command=CampInvocation(path,new[]{cleric},cleric,RadianceCurePreference.Poisoned);CampInvocationCommit(path,command);
                        var use=path.Capture().SourceInvocation.Uses.Single();
                        Require(use.Recipients.Single().ActualGain==0&&use.EndedApplicationIds.SequenceEqual(new[]{application.NormalComponentId})
                            &&!CampPoisoned(path.Capture(),cleric)&&path.Capture().ResonancePools.Single(x=>x.ActorId==cleric).Current==6
                            &&path.Capture().CampfireResources.Single(x=>x.ResourceId=="cleric.conviction").Current==3,
                            "Genuine fullHP Invocation incorrectly shared Rite's positive-gain cure gate or lost payment.");
                    }else{
                        CampHealingCommit(path,CampHealingRite(path,cleric,branch=="rite"?RadianceCurePreference.Poisoned:RadianceCurePreference.None));
                        Require(path.Capture().HealingRites.Single().ActualGain==0&&path.Capture().SourceRadianceUses.Length==0
                            &&CampPoisoned(path.Capture(),cleric)&&path.Capture().ResonancePools.Single(x=>x.ActorId==cleric).Current==7,
                            "Zero actual base Rite/no-cure route removed earned Poisoned or refunded its real Action/RP.");
                    }
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-zero-gain-"+branch+".ddsave"),path.Capture());
                    CampHealingAdvance(path,CampfireSourceRosterContent.Soldier,beneficiarySelection:CampSmiteBeneficiaries());
                    Require(path.Capture().RuleClock==application.NormalExpiresAt&&!CampPoisoned(path.Capture(),cleric),
                        "Exact natural target-End did not end the actual condition independently of cure choice.");
                }
                Require(before.SequenceEqual(Bytes(s)),"Separated cure branches mutated their genuine shared checkpoint.");
            });
        }
    }
}
#endif
