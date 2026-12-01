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
        private static readonly CommandKind[] MagicDescriptionKinds={CommandKind.AwardCharacterMilestone,CommandKind.AdvanceCharacterLevel,
            CommandKind.AcquireEarnedSpell,CommandKind.CastKnownSpell,CommandKind.GroundCastingStrain,CommandKind.EndSpellConcentration,
            CommandKind.FocusDetectedAura,CommandKind.UseHealingRite,CommandKind.UseDivineInvocation,CommandKind.UseConsecrate};
        private static ExpeditionCommandCatalogV1 ReadMagicCatalog(ConnectedExpeditionSession session)
        {
            var sim=CastingSimulation(session);var state=sim.Capture();var before=Bytes(sim);
            var catalog=session.DescribeCommandsV1(ExpeditionSeat.Player,ClericRpProfile.Actor,state.Revision);
            Require(catalog.Disposition==ExpeditionCatalogDispositionV1.Available,"Magic catalog is incomplete.");
            var magic=catalog.Operations.Where(d=>MagicDescriptionKinds.Contains(d.Kind)).ToArray();
            Require(magic.Length==19&&magic.Select(d=>d.VariantKey).Distinct().Count()==19,"Selected magic census differs from fixed nineteen variants.");
            foreach(var d in magic) {
                Require(d.KnownCosts.All(c=>c.Amount==null||c.Amount.Kind!=ExpeditionValueKindV1.Integer
                    ||c.Amount.IntegerWidth==ExpeditionIntegerWidthV1.Int64),"Command cost lost Int64 width.");
                for(int i=0;i<d.Examples.Count;i++) {
                    var e=d.Examples[i];Require(e.ExampleOrdinal==i&&e.Command.ExpectedRevision==state.Revision,"Magic example origin/order changed.");
                    if(i>0)Require(CommandCanonicalOrderV1.Compare(d.Examples[i-1].Command,e.Command)<0,"Magic examples are not canonical unique commands.");
                    if(e.Assessment.Disposition==ExpeditionAssessmentDispositionV1.ProjectionUnavailable) {
                        var type=typeof(ConnectedExpeditionSession);var flags=System.Reflection.BindingFlags.NonPublic;
                        var grant=(Authority)type.GetMethod("SeatCommandGrant",flags|System.Reflection.BindingFlags.Instance)
                            .Invoke(session,new object[]{state,ExpeditionSeat.Player,e.Command});
                        grant=(Authority)type.GetMethod("SubmissionGrantAfterHostPrefixV1",flags|System.Reflection.BindingFlags.Static)
                            .Invoke(null,new object[]{state,ExpeditionSeat.Player,e.Command,grant});
                        var origin=sim.AssessCommandFactsV1(grant,e.Command,state.Revision).Constraint;
                        throw new Exception("Magic projection failed: "+d.VariantKey+"/"+e.Command.Target+"/"+origin?.SourcePath+":"+origin?.SourceLine+"/"+origin?.NativeCode);
                    }
                    if(e.Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.RequestUnavailable)
                        Require(e.Assessment.Diagnostic.Stage==null&&e.Assessment.InitialEligibility==null&&e.Assessment.CommitFeasibility==null,
                            "Protected magic reason leaked stage/eligibility/feasibility.");
                }
            }
            Require(before.SequenceEqual(Bytes(sim)),"Magic description mutated authoritative state.");
            Require(OperatorCatalogSignature(catalog)==OperatorCatalogSignature(session.DescribeCommandsV1(ExpeditionSeat.Player,ClericRpProfile.Actor,state.Revision)),
                "Repeated description was not deterministic.");
            return catalog;
        }
        private static Command MagicExample(ConnectedExpeditionSession session,string variant,Func<Command,bool> match=null)
        {
            var d=ReadMagicCatalog(session).Operations.Single(x=>x.VariantKey==variant);
            var e=d.Examples.First(x=>match==null||match(x.Command));
            Require(e.Assessment.Admissible,"Generated magic request was not admissible: "+variant);return e.Command;
        }
        private static void MagicRestoreAndRetry(ConnectedExpeditionSession session,Command command,string directory,string name)
        {
            string save=Path.Combine(directory,name+".ddsave");session.Save(save);var before=Bytes(CastingSimulation(session));
            string signature=OperatorCatalogSignature(ReadMagicCatalog(session));session.Restore(save);
            Require(signature==OperatorCatalogSignature(ReadMagicCatalog(session))&&before.SequenceEqual(Bytes(CastingSimulation(session))),"Magic restore changed projection/state.");
            Require(session.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Duplicate
                &&before.SequenceEqual(Bytes(CastingSimulation(session))),"Magic exact retry repeated payment or settlement.");
        }
        private static void AddAdmittedMagicCatalogCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_magic_catalog_domains_and_denied_candidates",()=>{
                var session=NewWorkControlExpedition();var catalog=ReadMagicCatalog(session);
                var acquire=catalog.Operations.Single(d=>d.Kind==CommandKind.AcquireEarnedSpell);
                Require(acquire.Parameters.Single(p=>p.ParameterPath=="Command.Target").Alternatives.Count==7
                    &&acquire.Support==ExpeditionOperationSupportV1.NativeUnavailable&&acquire.Examples.Count==0,"Acquire lost source catalog or invented positive acquisition.");
                Require(catalog.Operations.Single(d=>d.VariantKey=="cast.detect-magic").Examples.Count==0
                    &&catalog.Operations.Single(d=>d.VariantKey=="cast.dispel-magic-lesser").Examples.Count==0,"Declaration granted unearned repertoire.");
                foreach(var variant in new[]{"advance.cleric2","advance.bishop3"}) {
                    var d=catalog.Operations.Single(x=>x.VariantKey==variant);var c=d.Examples.Single().Command;
                    Require(!d.Examples.Single().Assessment.Admissible&&d.KnownCosts.Count==0,"Advancement declaration became award/payment.");
                    Require(c.Advancement.UsesClericSettlementReceipt&&!c.Advancement.UsesLegacyPairReceipt
                        &&c.Advancement.AsiAbilityIncreases.Count==0&&c.Advancement.FeatId=="","Explicit advancement constructor changed.");
                    Require(d.Parameters.Count(p=>!p.CallerSettable)==4,"Derived advancement aliases became caller inputs.");
                }
                var invocation=catalog.Operations.Single(d=>d.Kind==CommandKind.UseDivineInvocation);
                Require(invocation.Examples.Count==11&&invocation.Examples.All(e=>!e.Assessment.Admissible),"Unowned Invocation filtered structural elections or granted ability.");
                Require(invocation.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ResonancePoints).Amount.Integer==3
                    &&invocation.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ConvictionPoints).Amount.Integer==2,"Invocation payment multiplied by recipients.");
                var rite=catalog.Operations.Single(d=>d.Kind==CommandKind.UseHealingRite);
                Require(rite.Examples.Count==8&&rite.Examples.Count(e=>e.Command.HealingRite==null)==2,"Rite lost null versus explicit None or filtered hidden cures.");
                foreach(var spell in new[]{"arcane-ward","guidance","purify-food-and-drink","sanctuary","spare-the-dying","detect-magic","dispel-magic-lesser"}) {
                    var effect=catalog.Operations.Single(d=>d.VariantKey=="cast."+spell).Effect;
                    Require(effect!=null&&effect.RequiresConcentration==(spell=="sanctuary"||spell=="detect-magic"),"Source concentration declaration missing.");
                    if(spell=="arcane-ward")Require(effect.DurationKind==ExpeditionEffectDurationKindV1.NextActualCasterStart&&effect.Duration==null,"Ward became fixed elapsed duration.");
                    else if(spell=="guidance"||spell=="sanctuary"||spell=="detect-magic")Require(effect.Duration.Time==new RuleTime(spell=="detect-magic"?600:60),"Fixed spell duration changed.");
                    else Require(effect.DurationKind==ExpeditionEffectDurationKindV1.NoPersistentEffect&&effect.Duration==null,"Nonpersistent spell acquired a duration.");
                }
                var zone=catalog.Operations.Single(d=>d.Kind==CommandKind.UseConsecrate);
                Require(zone.Effect.Radius.Quantity==new RuleQuantity(15)&&zone.Effect.Duration.Time==new RuleTime(18),"Ordinary Consecrate radius/lifetime missing.");
                foreach(var p in zone.Parameters.Where(p=>p.ParameterPath.StartsWith("Command.GetConsecrateRequest().")))
                    Require(p.DomainKind==ExpeditionDomainKindV1.Constrained&&p.LowerBound.Integer==int.MinValue&&p.UpperBound.Integer==int.MaxValue,"Consecrate narrowed signed native coordinate domain.");
                Require(zone.Examples.Count<=1&&zone.Examples.All(e=>e.Command.X==0&&e.Command.Y==0),"Consecrate grid search or outer-coordinate confusion.");
                session.SetSeatEnabled(ExpeditionSeat.Player,false);
                Require(session.DescribeCommandsV1(ExpeditionSeat.Player,ClericRpProfile.Actor,0).Disposition==ExpeditionCatalogDispositionV1.NotAuthorized,"Revocation retained magic disclosure.");
            });
            cases.Add("int05_magic_catalog_generated_earned_utility_restore_replay",()=>{
                const string hero=ConnectedExpeditionSession.Hero;
                var endings=new List<byte[]>();
                for(int path=0;path<2;path++) {
                    var session=EarnClericObjective(false,selected:NewWorkControlExpedition());
                    var award=MagicExample(session,"AwardCharacterMilestone.native",c=>c.Target==ClericMilestoneDeclaration.FixedId);CommitVialRoute(session,award);
                    var advance=MagicExample(session,"advance.cleric2");CommitVialRoute(session,advance);
                    MagicRestoreAndRetry(session,advance,directory,"magic-cleric2-"+path);
                    ReachClericOwnSlot(session);
                    var guidance=MagicExample(session,"cast.guidance",c=>c.Target==hero);CommitVialRoute(session,guidance);
                    ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
                    var detect=MagicExample(session,"cast.detect-magic");CommitVialRoute(session,detect);
                    ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
                    var focus=MagicExample(session,"FocusDetectedAura.native");CommitVialRoute(session,focus);
                    MagicRestoreAndRetry(session,focus,directory,"magic-focused-"+path);
                    Require(ReadMagicCatalog(session).Operations.Single(d=>d.Kind==CommandKind.FocusDetectedAura).Examples.Any(e=>e.Command.Target==focus.Target),"Already-focused aura disappeared from candidate domain.");
                    var end=MagicExample(session,"EndSpellConcentration.native");
                    Require(ReadMagicCatalog(session).Operations.Single(d=>d.Kind==CommandKind.EndSpellConcentration).KnownCosts.Count==0,"Free end gained Action or Time0 cost.");
                    CommitVialRoute(session,end);ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
                    var ground=MagicExample(session,"GroundCastingStrain.native");CommitVialRoute(session,ground);
                    MagicRestoreAndRetry(session,ground,directory,"magic-ground-pending-"+path);
                    ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);endings.Add(Bytes(CastingSimulation(session)));
                }
                Require(endings[0].SequenceEqual(endings[1]),"Generated magic continuation did not replay deterministically.");
            });
            cases.Add("int05_magic_catalog_generated_bishop_invocation_consecrate",()=>{
                const string actor=ClericRpProfile.Actor,hero=ConnectedExpeditionSession.Hero;
                var session=FundBishop(directory,expedition:NewWorkControlExpedition());
                string funded=Path.Combine(directory,"magic-funded.ddsave");session.Save(funded);
                session.Restore(Path.Combine(directory,"earned3-awarded.ddsave"));
                var before=ShortRestCapture(session);var advance=MagicExample(session,"advance.bishop3");CommitVialRoute(session,advance);
                var after=ShortRestCapture(session);
                Require(after.ResonancePools.Single().Current==before.ResonancePools.Single().Current
                    &&after.Lives.Single(l=>l.ActorId==actor).Hp==before.Lives.Single(l=>l.ActorId==actor).Hp,"Generated advancement refilled funding or health.");
                MagicRestoreAndRetry(session,advance,directory,"magic-bishop3");session.Restore(funded);ReachClericOwnSlot(session);
                var invocation=MagicExample(session,"UseDivineInvocation.native",c=>c.DivineInvocation.TargetIds.Count==2&&c.DivineInvocation.CurePreference==RadianceCurePreference.None);
                before=ShortRestCapture(session);CommitVialRoute(session,invocation);after=ShortRestCapture(session);
                Require(before.ResonancePools.Single().Current-after.ResonancePools.Single().Current==3
                    &&before.ConvictionBalance.Current-after.ConvictionBalance.Current==2,"Invocation failed exact total payment.");
                MagicRestoreAndRetry(session,invocation,directory,"magic-invocation");ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
                var consecrate=MagicExample(session,"UseConsecrate.native");CommitVialRoute(session,consecrate);
                MagicRestoreAndRetry(session,consecrate,directory,"magic-consecrate");
            });
        }
    }
}
#endif
