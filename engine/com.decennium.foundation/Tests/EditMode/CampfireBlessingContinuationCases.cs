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
        private static void AddCampfireBlessingContinuationCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_blessing_genuine_thresholds_caster_start_expiry_and_five_paths",()=>{
                string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                foreach(int loss in new[]{20,21}){
                    var threshold=CampBlessTwoInjuries(CampBlessTwoInjurySeed(loss),paladin);
                    Require(threshold.Capture().Lives.Single(x=>x.ActorId==paladin).Hp==40-loss,"Threshold was not earned by the two actual Heavy Blows.");
                    CampBlessCommit(threshold,CampBlessing(threshold));var use=threshold.Capture().SourceBlessing.Uses.Single();
                    Require(use.HpBefore==40-loss&&use.EffectiveMax==40&&use.ArmorEligible==(loss==21)
                        &&(use.ArmorEffect!=null)==(loss==21)&&CampfireBlessingProfile.ArmorBonus(threshold.Capture(),paladin)==(loss==21?2:0),
                        "Blessing used post-heal HP or treated exactly half as strictly below half.");
                }
                uint seed=CampBlessTwoInjurySeed(18,true);var policy=CampfireSourceScenario.CreateBlessingPolicy(seed);var codec=new SnapshotCodec();
                var initial=Bytes(World(policy));var commands=new List<Command>();var s=CampBlessTwoInjuries(seed,cleric,commands);
                CampBlessCommit(s,CampBlessing(s,cleric),commands);var active=s.Capture();var cast=active.SourceBlessing.Uses.Single();
                Require(cast.HpBefore==17&&cast.EffectiveMax==35&&cast.Dice.Count==2&&cast.CastingModifier==2&&cast.RequestedHealing==cast.Dice.Sum()+2
                    &&cast.ArmorEffect.Present&&!cast.ArmorEffect.RequiresConcentration&&cast.ArmorEffect.ExpiresAt==active.WorldSchedule.Start(20)
                    &&active.MercyHealing.Single().ProducerKind==SourceHealingProducerKind.Blessing&&active.MercyHealing.Single().ActualGain==1,
                    "Genuine nonself Blessing lost source dice, typed Mercy or caster-Start AC timing.");
                var checkpoint=Bytes(s);int checkpointCount=commands.Count;
                new FileSaveStore().Save(Path.Combine(directory,"campfire-blessing-active-effect.ddsave"),active);
                CampHealingAdvance(s,cleric,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
                Require(CampfireBlessingProfile.ArmorBonus(s.Capture(),cleric)==2,"Recipient Start expired a caster-Start effect.");
                string enemy=CampfireSourceScenario.Enemies[4];
                CampHealingAdvance(s,enemy,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
                CampHealingCommit(s,CampMeleeAttack(s,enemy,cleric),commands);var protectedAttack=s.Capture().MeleeAttacks.Last();
                Require(protectedAttack.Attack.Selected==14&&protectedAttack.Attack.ArmorClass==20&&!protectedAttack.Attack.Hit,
                    "Actual attack did not use the retained +2 AC against the real Cleric.");
                CampHealingAdvance(s,CampfireSourceScenario.Enemies[5],commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
                CampHealingCommit(s,Tac(s,CommandKind.EndRegularTurn),commands);var pending=s.Capture();
                Require(pending.MercyPending!=null&&pending.MercyPending.SourceActorId==paladin&&CampfireBlessingProfile.ArmorBonus(pending,cleric)==0
                    &&pending.SourceBlessing.Uses.Single().ArmorEffect.EndReason==SpellEffectEndReason.Expired,
                    "Actual next caster Start did not expire AC before the pending Mercy response.");
                var pendingBytes=Bytes(s);Require(pendingBytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(pendingBytes),ExecutionProfile.Laboratory))),
                    "Expired effect plus actual pending start selection failed strict restoration.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-blessing-expired-pending-start.ddsave"),pending);
                CampHealingReady(s,commands,CampSmiteBeneficiaries());
                CampHealingAdvance(s,enemy,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
                CampHealingCommit(s,CampMeleeAttack(s,enemy,cleric),commands);
                Require(s.Capture().MeleeAttacks.Last().Attack.ArmorClass==19,"Continued combat retained expired AC or lost actual Guarded stance.");
                var expected=Bytes(s);
                for(int mode=0;mode<5;mode++){
                    var path=mode==0?World(CampfireSourceScenario.CreateBlessingPolicy(seed)):
                        new Simulation(CampfireSourceScenario.CreateBlessingPolicy(seed),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                    foreach(var c in commands.Skip(mode==2?checkpointCount:0)){
                        CampSourceCommit(path,c);
                        if(mode==3){var bytes=Bytes(path);Require(path.Execute(CampSourceAuthority(c.Actor),c).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(path)),
                            "Blessing complete-path retry repeated healing, dice, strain, armor expiry or a regular Start.");}
                        if(mode==4)path=new Simulation(CampfireSourceScenario.CreateBlessingPolicy(seed),codec.Decode(Bytes(path)),ExecutionProfile.Laboratory);
                    }
                    Require(expected.SequenceEqual(Bytes(path)),"Complete Blessing mode "+mode+" diverged.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-blessing-path-"+mode+".ddsave"),path.Capture());
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-blessing-five-paths.txt"),new[]{
                    "Commands="+commands.Count+"; bytes="+expected.Length+"; five equal final saves.",
                    "Fresh; restored genesis; restored actual active AC; exact retry each command; restore each command.",
                    "Two genuine Heavy Blows -> paid nonself Blessing/Mercy -> recipient Start retains AC -> actual protected attack -> expiry before caster's pending Mercy selection -> continued combat. Equal/below-half branches use actual Paladin injuries."});
            });
            cases.Add("campfire_blessing_genuine_oath_priming_consumption_expiry_and_shared_smite_rp",()=>{
                string paladin=CampfireSourceRosterContent.Paladin,enemy=CampfireSourceScenario.Enemies[5],sword=paladin+".longsword.1";
                var oa=CampBlessStart(CampBlessThenHitSeed(),true);CampHealingCommit(oa,Tac(oa,CommandKind.TacticalStep,x:1,y:1));
                CampHealingAdvance(oa,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());CampBlessCommit(oa,CampBlessing(oa));
                CampHealingAdvance(oa,enemy,beneficiarySelection:CampSmiteBeneficiaries());CampHealingCommit(oa,Tac(oa,CommandKind.TacticalStep,x:3,y:3));
                var departure=TestOnlyClubAttackPolicy.PendingMove(oa.Capture());Require(departure!=null,"Actual enemy departure omitted a lawful OA.");
                CampSmiteCommit(oa,SourceClassAttack(oa,enemy,"martial-melee-weapons.longsword",opportunity:true,moveId:departure.Id));
                var hit=oa.Capture().MeleeAttacks.Last();Require(hit.Opportunity&&hit.Attack.Hit&&oa.Capture().SourceSmite.PendingHit==null,
                    "Actual off-turn hit was missing or incorrectly offered level4 reactive Smite.");
                Require(CampfireBlessingProfile.CurrentOathEntitlement(oa.Capture(),paladin)?.AttackId==hit.Id,"Lawful OA did not prime the next Oath.");
                CampHealingAdvance(oa,paladin,beneficiarySelection:CampSmiteBeneficiaries());var next=CampBlessing(oa);CampBlessCommit(oa,next);var use=oa.Capture().SourceBlessing.Uses.Last();
                Require(use.PrimingAttackId==hit.Id&&use.OathDiscount==1&&use.DissonanceBefore==1&&use.DissonanceAfter==2&&use.AppliedRefrain==1
                    &&use.RpBefore==2&&use.RpAfter==0&&CampfireBlessingProfile.CurrentOathEntitlement(oa.Capture(),paladin)==null,
                    "Oath discount vented old strain, reduced RP/Refrain, or survived its one actual cast.");
                var paidBytes=Bytes(oa);Require(oa.Execute(CampfireSourceScenario.PlayerAuthority(),next).Outcome==Outcome.Duplicate&&paidBytes.SequenceEqual(Bytes(oa)),
                    "Primed Blessing retry consumed entitlement again.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-blessing-oa-primed-second-cast.ddsave"),oa.Capture());
                // Two real hits before one cast cannot be banked into two later Oaths.
                var bank=CampBlessStart(SourceClassRepeatedHitSeed(8,2,5),true);CampHealingCommit(bank,Tac(bank,CommandKind.TacticalStep,x:1,y:1));
                CampHealingAdvance(bank,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());CampSmiteCommit(bank,CampMeleeAttack(bank,paladin,enemy,sword));
                CampSmiteCommit(bank,CampSmiteElection(bank,0));var older=bank.Capture().MeleeAttacks.Last();
                CampHealingAdvance(bank,enemy,beneficiarySelection:CampSmiteBeneficiaries());CampHealingCommit(bank,Tac(bank,CommandKind.TacticalStep,x:3,y:3));
                var move=TestOnlyClubAttackPolicy.PendingMove(bank.Capture());CampSmiteCommit(bank,SourceClassAttack(bank,enemy,"martial-melee-weapons.longsword",opportunity:true,moveId:move.Id));
                var press=TestOnlyClubAttackPolicy.CurrentPressOffer(bank.Capture());
                Require(press!=null&&press.ActorId==paladin,"Actual armed Press after the bank-route OA was not retained.");
                CampHealingCommit(bank,PressChoice(bank,false));
                var newer=bank.Capture().MeleeAttacks.Last();CampHealingAdvance(bank,paladin,beneficiarySelection:CampSmiteBeneficiaries());CampBlessCommit(bank,CampBlessing(bank));
                Require(bank.Capture().SourceBlessing.Uses.Single().PrimingAttackId==newer.Id&&newer.Id!=older.Id
                    &&CampfireBlessingProfile.CurrentOathEntitlement(bank.Capture(),paladin)==null,"An older unconsumed hit reappeared after a newer primed Oath.");
                CampHealingAdvance(bank,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());CampBlessCommit(bank,CampBlessing(bank));
                Require(bank.Capture().SourceBlessing.Uses.Last().OathDiscount==0&&bank.Capture().SourceBlessing.Uses.Last().DissonanceAfter==2,
                    "Historical direct hits were banked beyond the actual consumed/expiry boundary.");
                // An unused actual hit remains through the next Paladin turn, then expires.
                var expiry=CampBlessStart(SourceClassRepeatedHitSeed(8,2,5),true);CampHealingCommit(expiry,Tac(expiry,CommandKind.TacticalStep,x:1,y:1));
                CampHealingAdvance(expiry,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());CampSmiteCommit(expiry,CampMeleeAttack(expiry,paladin,enemy,sword));CampSmiteCommit(expiry,CampSmiteElection(expiry,0));
                CampHealingAdvance(expiry,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());Require(CampfireBlessingProfile.CurrentOathEntitlement(expiry.Capture(),paladin)!=null,"Unused direct hit expired before the next turn ended.");
                CampHealingAdvance(expiry,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());CampBlessCommit(expiry,CampBlessing(expiry));
                Require(expiry.Capture().SourceBlessing.Uses.Single().OathDiscount==0,"Expired direct hit discounted an unrelated future Oath.");
                // One genuine paid Smite and one Blessing share the original four RP.
                var shared=CampBlessStart(SourceClassRepeatedHitSeed(8,2,5),true);CampHealingCommit(shared,Tac(shared,CommandKind.TacticalStep,x:1,y:1));
                CampHealingAdvance(shared,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());CampSmiteCommit(shared,CampMeleeAttack(shared,paladin,enemy,sword));
                CampSmiteCommit(shared,CampSmiteElection(shared,1));CampSmiteFinishAllocation(shared,paladin);
                CampHealingAdvance(shared,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());CampBlessCommit(shared,CampBlessing(shared));
                Require(shared.Capture().ResonancePools.Single(x=>x.ActorId==paladin).Current==1&&shared.Capture().SourceBlessing.Uses.Single().RpPaid==2
                    &&shared.Capture().SourceBlessing.Uses.Single().OathDiscount==1,"Paid Smite and primed Blessing did not debit one finite source RP pool.");
                CampHealingAdvance(shared,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());CampHealingReject(shared,CampfireSourceScenario.PlayerAuthority(),CampBlessing(shared));
                new FileSaveStore().Save(Path.Combine(directory,"campfire-blessing-shared-smite-rp.ddsave"),shared.Capture());
            });
        }
    }
}
#endif
