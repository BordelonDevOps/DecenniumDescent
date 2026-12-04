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
        private static Command CampBlessing(Simulation simulation,string target=null,string focus=null,bool willing=false,bool focused=false)
        {
            var s=simulation.Capture();string paladin=CampfireSourceRosterContent.Paladin;
            return new Command("camp.blessing."+(s.Revision+1),paladin,s.Revision,CommandKind.CastKnownSpell,target??paladin,
                spellCast:new SpellCastRequest(CampfireBlessingProfile.SpellId,focus??paladin+".amulet.1",willing,focused));
        }
        private static void CampBlessCommit(Simulation simulation,Command command,List<Command> commands=null,Authority authority=null)
        {
            authority=authority??CampSourceAuthority(command.Actor);var frozen=Bytes(simulation);var s=simulation.Capture();
            var query=simulation.QueryCommand(authority,command);var assessment=simulation.AssessCommandFactsV1(authority,command,s.Revision);
            Require(query.Supported&&query.Admissible&&assessment.Admissible&&frozen.SequenceEqual(Bytes(simulation)),
                "Blessing read rejected/mutated "+command.Kind+": "+query.Code+" / "+assessment.Constraint?.NativeCode);
            if(command.Kind==CommandKind.CastKnownSpell)Require(query.Costs.Count==2&&query.Costs.Any(x=>x.Kind=="action"&&x.Amount==1)
                &&query.Costs.Any(x=>x.Kind=="rp"&&x.ResourceId==command.Actor&&x.Amount==2+s.SourceBlessing.Strain.RankedSurcharge(2,2)),
                "Blessing query lost actual Action/base2RP or source strain surcharge.");
            var result=simulation.Execute(authority,command);Require(result.Outcome==Outcome.Committed,"Blessing route rejected "+command.Kind+": "+result.Code);commands?.Add(command);
        }
        private static Simulation CampBlessStart(uint seed=1,bool swordReady=false,List<Command> commands=null)
        {
            var s=World(CampfireSourceScenario.CreateBlessingPolicy(seed));string paladin=CampfireSourceRosterContent.Paladin;
            CampHealingBegin(s,commands,CampSmiteBeneficiaries());
            if(swordReady){
                CampHealingCommit(s,Portable(s,CommandKind.DoffPortableShield,paladin+".shield.1",actor:paladin),commands);
                CampHealingCommit(s,Portable(s,CommandKind.HandlePortableEquipment,paladin+".shield.1",handling:HandlingKind.Drop,actor:paladin),commands);
            }else CampHealingCommit(s,CampMeleeHandle(s,paladin,paladin+".longsword.1",HandlingKind.Stow),commands);
            return s;
        }
        private static uint CampBlessTwoInjurySeed(int total,bool armorWitness=false)
        {
            for(uint seed=1;seed<1000000;seed++){
                uint r=seed;int damage=0;bool valid=true;
                for(int i=0;i<2;i++){var hit=PlaytestDice.RollD20(r);if(hit.Natural<15||hit.Natural==20){valid=false;break;}r=hit.NextRandomState;damage+=CampSmiteDice(ref r,10,1)+2;}
                if(!valid||damage!=total)continue;CampSmiteDice(ref r,6,2);
                if(!armorWitness||PlaytestDice.RollD20(r).Natural==14)return seed;
            }throw new InvalidOperationException("No bounded source injury/Blessing input sequence.");
        }
        private static uint CampBlessCapSeed()
        {
            for(uint seed=1;seed<1000000;seed++){var hit=PlaytestDice.RollD20(seed);if(hit.Natural<15||hit.Natural==20)continue;
                uint r=hit.NextRandomState;if(CampSmiteDice(ref r,10,1)+2==4&&CampSmiteDice(ref r,6,2)+2>4)return seed;}
            throw new InvalidOperationException("No bounded capped Blessing input.");
        }
        private static uint CampBlessThenHitSeed()
        {
            for(uint seed=1;seed<1000000;seed++){uint r=seed;CampSmiteDice(ref r,6,2);var hit=PlaytestDice.RollD20(r);if(hit.Natural>=15&&hit.Natural<20)return seed;}
            throw new InvalidOperationException("No bounded cast-then-melee input.");
        }
        private static Simulation CampBlessTwoInjuries(uint seed,string target,List<Command> commands=null)
        {
            var s=CampBlessStart(seed,commands:commands);string first=CampfireSourceScenario.Enemies[4],second=CampfireSourceScenario.Enemies[5];
            CampHealingAdvance(s,first,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
            CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:2),commands);CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:1),commands);
            CampHealingCommit(s,CampMeleeAttack(s,first,target),commands);
            CampHealingAdvance(s,second,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
            CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:2),commands);CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:0,y:1),commands);
            CampHealingCommit(s,CampMeleeAttack(s,second,target),commands);
            CampHealingAdvance(s,CampfireSourceRosterContent.Paladin,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());return s;
        }
        private static void AddCampfireBlessingCases(Dictionary<string,Action> cases,string directory)
        {
            AddCampfireBlessingContinuationCases(cases,directory);AddCampfireBlessingActivityCases(cases,directory);
            AddCampfireBlessingIntegrityCases(cases,directory);AddCampfireBlessingMechanicalCases(cases,directory);
            cases.Add("campfire_blessing_genuine_capped_zero_recovery_refrain_and_finite_rp",()=>{
                uint seed=CampBlessCapSeed();var s=CampBlessStart(seed);string paladin=CampfireSourceRosterContent.Paladin,enemy=CampfireSourceScenario.Enemies[5];
                CampHealingAdvance(s,enemy,beneficiarySelection:CampSmiteBeneficiaries());CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:1));
                CampHealingCommit(s,CampMeleeAttack(s,enemy,paladin));CampHealingAdvance(s,paladin,beneficiarySelection:CampSmiteBeneficiaries());
                Require(s.Capture().Lives.Single(x=>x.ActorId==paladin).Hp==36,"Actual four-point injury was not earned.");
                CampBlessCommit(s,CampBlessing(s));var first=s.Capture();var a=first.SourceBlessing.Uses.Single();
                Require(a.HpBefore==36&&a.CastingModifier==2&&a.Dice.Count==2&&a.RequestedHealing==a.Dice.Sum()+2&&a.ActualGain==4
                    &&a.RpBefore==4&&a.RpAfter==2&&a.DissonanceBefore==0&&a.DissonanceAfter==1&&a.AppliedRefrain==0&&a.OathDiscount==0
                    &&!a.ArmorEligible&&a.ArmorEffect==null&&first.MercyHealing.Single().ProducerKind==SourceHealingProducerKind.Blessing
                    &&first.MercyHealing.Single().ActualGain==0&&first.MercyHealing.Single().AllowanceConsumed,"Paid capped Blessing changed source dice/cost/strain or zero-Mercy semantics.");
                CampHealingAdvance(s,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());CampBlessCommit(s,CampBlessing(s));var after=s.Capture();var b=after.SourceBlessing.Uses.Last();
                Require(b.ActualGain==0&&b.HpBefore==40&&b.RpBefore==2&&b.RpAfter==0&&b.DissonanceBefore==1&&b.DissonanceAfter==3&&b.AppliedRefrain==1
                    &&after.MercyHealing.Length==1&&after.SourceBlessing.Strain.Dissonance==3&&after.SourceBlessing.Strain.Refrain==1
                    &&after.CastingStrain.Length==0&&after.SpellCasts.Length==0&&after.CampfireResources.Single(x=>x.ResourceId=="paladin.lay-on-hands").Current==20,
                    "Second paid full-HP Blessing lost actual Refrain, finite RP or fabricated legacy/LoH state.");
                CampHealingAdvance(s,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),CampBlessing(s));
                CampHealingAdvance(s,CampfireSourceRosterContent.Cleric,beneficiarySelection:CampSmiteBeneficiaries());var idle=s.Capture().SourceBlessing;
                Require(idle.Strain.Dissonance==2&&idle.Strain.Refrain==1&&idle.Strain.LastCastRevision==b.Revision&&!idle.TurnEnds.Last().MagicalActivity,
                    "Actual passive idle End reset Refrain or failed its single decay.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-blessing-exhausted-refrain.ddsave"),s.Capture());
            });
            cases.Add("campfire_blessing_actual_components_authority_reads_and_retries",()=>{
                var s=World(CampfireSourceScenario.CreateBlessingPolicy());string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                var authority=CampfireSourceScenario.PlayerAuthority();CampHealingBegin(s,beneficiaries:CampSmiteBeneficiaries());
                CampHealingReject(s,authority,CampBlessing(s,cleric));
                CampHealingCommit(s,CampMeleeHandle(s,paladin,paladin+".longsword.1",HandlingKind.Stow));
                CampHealingReject(s,authority,CampBlessing(s,cleric,focus:""));CampHealingReject(s,authority,CampBlessing(s,cleric,focus:cleric+".focus.1"));
                CampHealingReject(s,authority,CampBlessing(s,cleric,willing:true));CampHealingReject(s,authority,CampBlessing(s,cleric,focused:true));
                CampHealingReject(s,authority,CampBlessing(s,CampfireSourceScenario.Enemies[5]));
                var cast=CampBlessing(s,cleric);var onlyCaster=new Authority("camp.player",new[]{paladin},false,true,new[]{paladin},new[]{paladin});
                var noInventory=new Authority("camp.player",CampfireSourceScenario.Party,false,true,Array.Empty<string>(),CampfireSourceScenario.Party);
                CampHealingReject(s,onlyCaster,cast);CampHealingReject(s,noInventory,cast);CampHealingReject(s,new Authority("camp.player",Array.Empty<string>()),cast);
                var bytes=Bytes(s);var choices=s.DiscoverCommands(authority,paladin).Where(x=>x.Command.Kind==CommandKind.CastKnownSpell).ToArray();
                Require(choices.Length==4&&choices.Select(x=>x.Command.Target).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(CampfireSourceScenario.Party.OrderBy(x=>x,StringComparer.Ordinal))
                    &&choices.All(x=>x.Command.SpellCast.SpellId==CampfireBlessingProfile.SpellId&&x.Query.Admissible&&s.QueryCommand(authority,x.Command).Admissible
                        &&s.AssessCommandFactsV1(authority,x.Command,s.Capture().Revision).Admissible)&&bytes.SequenceEqual(Bytes(s)),"Source Blessing discovery/read facts changed state or substituted another repertoire.");
                var restored=new Simulation(CampfireSourceScenario.CreateBlessingPolicy(),new SnapshotCodec().Decode(bytes),ExecutionProfile.Laboratory);
                CampBlessCommit(s,cast);CampBlessCommit(restored,cast);var paid=Bytes(s);var use=s.Capture().SourceBlessing.Uses.Single();
                Require(paid.SequenceEqual(Bytes(restored))&&use.FocusItemId==paladin+".amulet.1"&&use.FocusWorn&&!use.FocusHeld&&use.AvailableHands>=1,
                    "Paid source cast failed restore or treated worn focus as a gesture-hand exemption.");
                Require(s.Execute(authority,cast).Outcome==Outcome.Duplicate&&paid.SequenceEqual(Bytes(s)),"Blessing retry repeated payment, strain, dice or effects.");
                CampHealingReject(s,onlyCaster,cast);CampHealingReject(s,noInventory,cast);CampHealingReject(s,new Authority("camp.player",Array.Empty<string>()),cast);
                CampHealingReject(s,authority,new Command(cast.Id,cast.Actor,cast.ExpectedRevision,cast.Kind,paladin,spellCast:cast.SpellCast));
                CampHealingReject(s,authority,CampBlessing(s,cleric));
                new FileSaveStore().Save(Path.Combine(directory,"campfire-blessing-paid-authority.ddsave"),s.Capture());
            });
        }
    }
}
#endif
