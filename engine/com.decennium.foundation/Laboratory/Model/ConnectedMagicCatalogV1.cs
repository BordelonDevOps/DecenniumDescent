#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly CommandKind[] MagicCatalogKindsV1={CommandKind.AwardCharacterMilestone,CommandKind.AdvanceCharacterLevel,
            CommandKind.AcquireEarnedSpell,CommandKind.CastKnownSpell,CommandKind.GroundCastingStrain,CommandKind.EndSpellConcentration,
            CommandKind.FocusDetectedAura,CommandKind.UseHealingRite,CommandKind.UseDivineInvocation,CommandKind.UseConsecrate};
        private static readonly string[] MagicCatalogSpellsV1={"arcane-ward","guidance","purify-food-and-drink","sanctuary",
            "spare-the-dying","detect-magic","dispel-magic-lesser"};
        private static ExpeditionCostDescriptionV1[] MagicCostsV1(long rp=0,long conviction=0)
        {
            var result=new List<ExpeditionCostDescriptionV1>{new ExpeditionCostDescriptionV1("magic.action",ExpeditionCostKindV1.Action,
                ExpeditionCostTriggerV1.NativeActionExecution,ExpeditionValueV1.OfInteger(1L))};
            if(rp>0)result.Add(new ExpeditionCostDescriptionV1("magic.rp",ExpeditionCostKindV1.ResonancePoints,
                ExpeditionCostTriggerV1.NativeMagicalPayment,ExpeditionValueV1.OfInteger(rp),"Command.Actor"));
            if(conviction>0)result.Add(new ExpeditionCostDescriptionV1("magic.conviction",ExpeditionCostKindV1.ConvictionPoints,
                ExpeditionCostTriggerV1.NativeMagicalPayment,ExpeditionValueV1.OfInteger(conviction),"Command.Actor"));
            return result.ToArray();
        }
        private static ExpeditionConditionalObligationV1 MagicObligationV1(string key,ExpeditionObligationConsequenceV1 consequence)
            =>new ExpeditionConditionalObligationV1(key,ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativeMagicOrAdvancement,consequence,"Command.Actor","Command.Target");
        private static ExpeditionParameterDomainV1 MagicBooleanV1(string path,IEnumerable<bool> values,
            ExpeditionParameterRequirementV1 requirement=ExpeditionParameterRequirementV1.Optional,bool callerSettable=true)
            =>new ExpeditionParameterDomainV1(path,ExpeditionValueKindV1.Boolean,requirement,ExpeditionDomainKindV1.FiniteComplete,
                values.Select(ExpeditionValueV1.OfBoolean),callerSettable:callerSettable);
        private static ExpeditionParameterDomainV1 MagicIdentityListV1(string path,IEnumerable<string> members,params string[] constraints)
            =>new ExpeditionParameterDomainV1(path,ExpeditionValueKindV1.Identity,ExpeditionParameterRequirementV1.Required,
                ExpeditionDomainKindV1.FiniteComplete,members.Select(ExpeditionValueV1.OfParameterIdentityV1),
                cardinality:ExpeditionCardinalityV1.List,constraints:constraints);
        private static CommandDescriptionDraftV1 MagicDraftV1(Snapshot s,string actor,ConnectedCommandExampleIdsV1 ids,
            CommandKind kind,string variant,int ordinal,IEnumerable<string> targets,IEnumerable<Command> recipes,
            IEnumerable<ExpeditionParameterDomainV1> extra=null,ExpeditionCostDescriptionV1[] costs=null,
            IEnumerable<ExpeditionConditionalObligationV1> obligations=null,string payload=null,bool optionalPayload=false,
            ExpeditionOperationSupportV1 support=ExpeditionOperationSupportV1.Selected,params string[] idConstraints)
        {
            var parameters=CatalogCommonV1(kind,actor,s.Revision,targets.Distinct().OrderBy(x=>x,StringComparer.Ordinal));
            if(idConstraints.Length>0)parameters[0]=new ExpeditionParameterDomainV1("Command.Id",ExpeditionValueKindV1.Identity,
                ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.Constrained,
                constraints:parameters[0].ConstraintCodes.Concat(idConstraints));
            parameters.Add(CatalogIntegerV1("Command.X",0));parameters.Add(CatalogIntegerV1("Command.Y",0));
            parameters.Add(CatalogCodesV1("Command.OverwatchRider",typeof(OverwatchRider).FullName,new[]{ExpeditionValueV1.OfOverwatchRiderV1(OverwatchRider.None)}));
            if(extra!=null)parameters.AddRange(extra);
            var sorted=recipes.ToArray();Array.Sort(sorted,CommandCanonicalOrderV1.Compare);var unique=new List<Command>();
            foreach(var c in sorted)if(unique.Count==0||CommandCanonicalOrderV1.Compare(unique[unique.Count-1],c)!=0)unique.Add(c);
            var examples=unique.Select((c,i)=>CatalogReidentifyV1(c,ids.Allocate(s.Revision,kind,ordinal,i))).ToArray();
            var known=costs??Array.Empty<ExpeditionCostDescriptionV1>();
            return new CommandDescriptionDraftV1{Kind=kind,Variant=variant,Ordinal=ordinal,Support=support,Parameters=parameters.ToArray(),
                Costs=known,Obligations=(obligations??Array.Empty<ExpeditionConditionalObligationV1>()).ToArray(),Examples=examples,
                ExampleCosts=examples.Select(c=>known).ToArray(),Present=payload==null||optionalPayload?Array.Empty<string>():new[]{payload},
                Absent=FerryEmptyCatalogPayloadsV1.Append("Command.GetConsecrateRequest()").Where(p=>p!=payload).ToArray()};
        }

        private List<CommandDescriptionDraftV1> BuildMagicCatalogDraftsV1(Snapshot s,ExpeditionSeat seat,string actor,
            Authority observation,CommandKind[] selected,ConnectedCommandExampleIdsV1 ids)
        {
            var result=new List<CommandDescriptionDraftV1>();
            bool own=seat==ExpeditionSeat.Player&&OwnPhysicalActorV1(s,observation,actor)&&actor==Companion;
            bool casting=own&&OwnCastingFactAccessV1(s,observation,actor),repertoire=own&&OwnRepertoireFactAccessV1(s,observation,actor);
            bool settlement=own&&OwnSettlementFactAccessV1(s,observation,actor);
            Command Make(CommandKind kind,string target="",SpellCastRequest spell=null,HealingRiteRequest rite=null,
                DivineInvocationRequest invocation=null,ConsecrateRequest consecrate=null,CharacterAdvancementRequest advancement=null)
                =>new Command("hc1.temporary",actor,s.Revision,kind,target,spellCast:spell,healingRite:rite,divineInvocation:invocation,
                    consecrate:consecrate,advancement:advancement);
            void Add(CommandKind kind,string variant,int ordinal,IEnumerable<string> targets,IEnumerable<Command> examples,
                IEnumerable<ExpeditionParameterDomainV1> extra=null,ExpeditionCostDescriptionV1[] costs=null,
                IEnumerable<ExpeditionConditionalObligationV1> obligations=null,string payload=null,bool optionalPayload=false,
                ExpeditionOperationSupportV1 support=ExpeditionOperationSupportV1.Selected,params string[] idConstraints)
            {
                if(selected.Contains(kind))result.Add(MagicDraftV1(s,actor,ids,kind,variant,ordinal,targets,examples,extra,costs,
                    obligations,payload,optionalPayload,support,idConstraints));
            }
            var sourceIds=MagicCatalogSpellsV1.AsEnumerable().OrderBy(x=>x,StringComparer.Ordinal).ToArray();
            AddAdvancementCatalogDraftsV1(result,s,seat,actor,observation,selected,ids);
            Add(CommandKind.AcquireEarnedSpell,"AcquireEarnedSpell.native",0,repertoire?sourceIds:Array.Empty<string>(),Array.Empty<Command>(),
                obligations:new[]{MagicObligationV1("acquire.requires-advancement",ExpeditionObligationConsequenceV1.EarnedSpellOnlyThroughAtomicAdvancement)},
                support:ExpeditionOperationSupportV1.NativeUnavailable);

            var auras=casting?TestOnlySharedWorldPolicy.ObserveCasting(s,actor).Auras.Select(a=>a.ObservationId).ToArray():Array.Empty<string>();
            var concentration=casting?new ExpeditionCastingView(s,actor,Array.Empty<ExpeditionMagicAuraView>()).ConcentrationEffectId:"";
            Add(CommandKind.GroundCastingStrain,"GroundCastingStrain.native",0,own?new[]{""}:Array.Empty<string>(),
                casting?new[]{Make(CommandKind.GroundCastingStrain)}:Array.Empty<Command>(),costs:MagicCostsV1(),
                obligations:new[]{MagicObligationV1("ground.later-settlement",ExpeditionObligationConsequenceV1.GroundRecordsIntentReductionRequiresOriginSettlement)});
            var concentrations=concentration==""?Array.Empty<string>():new[]{concentration};
            Add(CommandKind.EndSpellConcentration,"EndSpellConcentration.native",0,concentrations,
                concentrations.Select(t=>Make(CommandKind.EndSpellConcentration,t)),
                obligations:new[]{MagicObligationV1("concentration.native-ending",ExpeditionObligationConsequenceV1.FreeEndPreservesPendingChoicesAndNativeCarry)});
            Add(CommandKind.FocusDetectedAura,"FocusDetectedAura.native",0,auras,auras.Select(t=>Make(CommandKind.FocusDetectedAura,t)),costs:MagicCostsV1(),
                obligations:new[]{MagicObligationV1("focus.current-perception",ExpeditionObligationConsequenceV1.CurrentDetectionAndPerceptionDoNotPromiseSchoolDisclosure)});

            for(int ordinal=0;ordinal<MagicCatalogSpellsV1.Length;ordinal++) {
                string spell=MagicCatalogSpellsV1[ordinal];bool willing=spell=="arcane-ward"||spell=="guidance"||spell=="sanctuary";
                bool focus=spell!="guidance"&&spell!="spare-the-dying";
                bool sourceSelected=s.ConnectedClericCasting&&SpellCastingProfile.IsAdmittedSpell(spell,s.BishopEntry!=null);
                bool known=casting&&sourceSelected&&new ExpeditionRepertoireView(s,actor).KnownSpells.Any(k=>k.Id==spell);
                bool focusKnown=casting&&PhysicalItemV1(s,observation,SpellCastingProfile.FocusId)!=null;
                IEnumerable<string> targets=Array.Empty<string>();
                if(known) {
                    if(spell==BishopProfile.Dispel)targets=auras;
                    else if(spell=="detect-magic")targets=new[]{actor};
                    else if(spell=="purify-food-and-drink")targets=policy.PublicPurifyLotCandidatesV1(s,observation,actor)
                        .Where(t=>{var c=Make(CommandKind.CastKnownSpell,t,new SpellCastRequest(spell,SpellCastingProfile.FocusId,false));
                            return ExposedCommand(s,seat,c.Kind)&&ExposedPayload(s,c)&&KnownTarget(s,seat,c);});
                    else targets=s.Actors.Where(a=>(a.Id==actor||ObservationRules.CanSee(s,actor,a.Id))
                        &&(willing?Party.Contains(a.Id)&&observation.Controls(a.Id):Party.Contains(a.Id)||a.Id==TestOnlySharedWorldPolicy.LaterDefenderId
                            ||s.PostRecoveryEncounter!=null&&a.Id==PostRecoveryEncounterDefinition.Actor)).Select(a=>a.Id);
                }
                var domain=targets.Distinct().OrderBy(t=>t,StringComparer.Ordinal).ToArray();
                bool focused=casting&&TestOnlyClubAttackPolicy.ActiveStance(s,actor)?.Kind==CombatStance.Focused;
                var examples=domain.Where(t=>!focus||focusKnown).SelectMany(t=>(spell=="sanctuary"&&focused?new[]{false,true}:new[]{false})
                    .Select(e=>Make(CommandKind.CastKnownSpell,t,new SpellCastRequest(spell,focus?SpellCastingProfile.FocusId:"",willing,e))));
                var extra=new[]{CatalogIdentityV1("Command.SpellCast.SpellId",new[]{spell}),
                    CatalogIdentityV1("Command.SpellCast.FocusItemId",!focus?new[]{""}:focusKnown?new[]{SpellCastingProfile.FocusId}:Array.Empty<string>()),
                    MagicBooleanV1("Command.SpellCast.WillingTarget",new[]{willing}),
                    new ExpeditionParameterDomainV1("Command.SpellCast.ElectFocusedDc",ExpeditionValueKindV1.Boolean,
                        ExpeditionParameterRequirementV1.Optional,ExpeditionDomainKindV1.FiniteComplete,
                        (spell=="sanctuary"?new[]{false,true}:new[]{false}).Select(ExpeditionValueV1.OfBoolean),
                        constraints:spell=="sanctuary"?new[]{"sanctuary.focused-election-requires-current-focused-and-unused-stance-revision"}:null)};
                var costs=Array.Empty<ExpeditionCostDescriptionV1>();
                if(casting&&sourceSelected) {
                    var access=SpellSourceCatalog.Get(spell).AccessFor("Cleric");var facts=CharacterRuleFacts.ForActor(s,actor);
                    var strain=s.CastingStrain.Single(c=>c.ActorId==actor);
                    long rp=access.BaseRpCost+(access.Rank==0?0:strain.RankedSurcharge(facts.ProficiencyBonus,facts.AbilityModifier(CharacterAbility.Wisdom)));
                    costs=MagicCostsV1(rp);
                }
                var obligations=new List<ExpeditionConditionalObligationV1>{MagicObligationV1("cast.native-lifecycle",
                    ExpeditionObligationConsequenceV1.NativeSpellExpiryConcentrationReplacementAndOriginSettlement)};
                if(spell=="guidance")obligations.Add(MagicObligationV1("guidance.later-check",ExpeditionObligationConsequenceV1.GuidanceRequiresLaterEligibleSelectedCheck));
                if(spell=="sanctuary")obligations.Add(MagicObligationV1("sanctuary.later-admission",ExpeditionObligationConsequenceV1.SanctuaryRequiresActualLaterAttackAdmission));
                Add(CommandKind.CastKnownSpell,"cast."+spell,ordinal,domain,examples,extra,costs,obligations,"Command.SpellCast",
                    support:sourceSelected?ExpeditionOperationSupportV1.Selected:ExpeditionOperationSupportV1.NotSelected,
                    idConstraints:new[]{"cast.command-id-plus-effect-must-be-native-valid-id"});
            }
            Add(CommandKind.CastKnownSpell,"cast.legacy-repertoire-denial",7,repertoire?sourceIds:Array.Empty<string>(),Array.Empty<Command>(),
                support:ExpeditionOperationSupportV1.NativeUnavailable);
            Add(CommandKind.CastKnownSpell,"cast.native-source-boundary-control",8,Array.Empty<string>(),Array.Empty<Command>(),
                extra:new[]{CatalogIdentityV1("Command.SpellCast.SpellId",new[]{"flare-spark","light"})},payload:"Command.SpellCast",
                support:ExpeditionOperationSupportV1.NativeUnavailable);

            var recipients=own&&s.ConnectedClericRp?Party.Where(t=>s.Actors.Any(a=>a.Id==t)).OrderBy(t=>t,StringComparer.Ordinal).ToArray():Array.Empty<string>();
            var rites=new List<Command>();
            foreach(var target in recipients) {
                rites.Add(Make(CommandKind.UseHealingRite,target));
                if(settlement)foreach(var cure in new[]{RadianceCurePreference.None,RadianceCurePreference.Frightened,RadianceCurePreference.Poisoned})
                    if(cure==RadianceCurePreference.None||observation.Controls(target))rites.Add(Make(CommandKind.UseHealingRite,target,rite:new HealingRiteRequest(cure)));
            }
            var cureDomain=settlement?new[]{RadianceCurePreference.None,RadianceCurePreference.Frightened,RadianceCurePreference.Poisoned}:Array.Empty<RadianceCurePreference>();
            Add(CommandKind.UseHealingRite,"UseHealingRite.native",0,recipients,rites,
                new[]{new ExpeditionParameterDomainV1("Command.HealingRite.CurePreference",ExpeditionValueKindV1.Code,
                    ExpeditionParameterRequirementV1.NativeConditional,ExpeditionDomainKindV1.FiniteComplete,cureDomain.Select(ExpeditionValueV1.OfRadianceCurePreference),
                    codeFamily:nameof(RadianceCurePreference),constraints:new[]{"rite.null-and-explicit-none-remain-distinct","rite.explicit-payload-requires-selected-settlement","rite.non-none-requires-recipient-control-and-actual-radiance"})},
                MagicCostsV1(2),new[]{MagicObligationV1("rite.native-healing-and-cure",ExpeditionObligationConsequenceV1.NativeHealingCapsAndElectedCureRemainIndependent),
                    MagicObligationV1("rite.owner-cadence",ExpeditionObligationConsequenceV1.RadianceAvailabilityUsesActualOwnerCadence)},"Command.HealingRite",true,
                idConstraints:new[]{"rite.elected-cure-command-id-derived-cure-and-sync-must-be-native-valid-ids"});

            AddInvocationAndConsecrateCatalogV1(result,s,seat,actor,observation,selected,ids);
            foreach(var draft in result) {
                if(draft.Kind==CommandKind.CastKnownSpell&&draft.Ordinal<7) {
                    string spell=MagicCatalogSpellsV1[draft.Ordinal];
                    draft.Effect=spell=="arcane-ward"?new ExpeditionEffectDescriptionV1(ExpeditionEffectDurationKindV1.NextActualCasterStart)
                        :spell=="guidance"||spell=="sanctuary"||spell=="detect-magic"
                            ?new ExpeditionEffectDescriptionV1(ExpeditionEffectDurationKindV1.ElapsedTime,spell!="guidance",new RuleTime(spell=="detect-magic"?600:60))
                            :new ExpeditionEffectDescriptionV1(ExpeditionEffectDurationKindV1.NoPersistentEffect);
                } else if(draft.Kind==CommandKind.UseConsecrate)draft.Effect=s.InventoryCombat
                    ?new ExpeditionEffectDescriptionV1(ExpeditionEffectDurationKindV1.ThirdOriginalOwnerStart,radius:new RuleQuantity(15))
                    :new ExpeditionEffectDescriptionV1(ExpeditionEffectDurationKindV1.ElapsedTime,duration:new RuleTime(18),radius:new RuleQuantity(15));
            }
            return result;
        }
    }
}
#endif
