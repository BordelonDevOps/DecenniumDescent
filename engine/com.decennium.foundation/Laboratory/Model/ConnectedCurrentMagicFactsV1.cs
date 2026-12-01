#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool OwnClericFactAccessV1(Snapshot s,Authority observation,string actor)
            =>OwnPhysicalActorV1(s,observation,actor)&&s.ConnectedClericRp&&actor==ClericRpProfile.Actor;
        private static bool OwnRepertoireFactAccessV1(Snapshot s,Authority observation,string actor)
            =>OwnPhysicalActorV1(s,observation,actor)&&s.ConnectedClericRepertoire&&actor==ClericRpProfile.Actor;
        private static bool OwnSettlementFactAccessV1(Snapshot s,Authority observation,string actor)
            =>OwnPhysicalActorV1(s,observation,actor)&&s.ConnectedClericSettlement&&actor==ClericRpProfile.Actor;
        private static bool CurrentMagicKeyV1(string key)
            =>key.StartsWith("magic.current.",StringComparison.Ordinal)||key.StartsWith("repertoire.current.",StringComparison.Ordinal)
                ||key.StartsWith("character.current.",StringComparison.Ordinal);

        // Only scalar current subviews are materialized here. No aura sensing, full actor view,
        // historical replay or command eligibility is needed for these registered fields.
        private static IReadOnlyList<ExpeditionFactV1> ProjectCurrentMagicFactV1(Snapshot s,string actor,Authority observation,
            ExpeditionFactDefinitionV1 definition)
        {
            string key=definition.Key;var rows=new List<ExpeditionFactV1>();
            void Absent(ExpeditionFactAvailabilityV1 availability)=>rows.Add(new ExpeditionFactV1(definition,availability));
            void Present(ExpeditionValueV1 value,ExpeditionFactInstanceV1 instance=null)=>rows.Add(new ExpeditionFactV1(definition,
                ExpeditionFactAvailabilityV1.ObservedCurrent,value,instance:instance));
            if(key.StartsWith("repertoire.",StringComparison.Ordinal)) {
                if(!OwnRepertoireFactAccessV1(s,observation,actor)) {Absent(ExpeditionFactAvailabilityV1.Withheld);return rows;}
                var spells=new ExpeditionRepertoireView(s,actor).KnownSpells;
                if(spells.Count==0) {Absent(ExpeditionFactAvailabilityV1.NotApplicable);return rows;}
                for(int i=0;i<spells.Count;i++) {
                    var spell=spells[i];ExpeditionValueV1 value;
                    switch(key) {
                        case "repertoire.current.spell":value=ExpeditionValueV1.OfIdentity(spell.Id);break;
                        case "repertoire.current.class":value=ExpeditionValueV1.OfPublicClassV1(spell.CastingClass);break;
                        case "repertoire.current.school":value=ExpeditionValueV1.OfPublicSchoolV1(spell.School);break;
                        case "repertoire.current.rank":value=ExpeditionValueV1.OfInteger(spell.Rank);break;
                        case "repertoire.current.origin":value=ExpeditionValueV1.OfSpellAcquisitionOrigin(spell.Origin);break;
                        case "repertoire.current.acquired-class-level":value=ExpeditionValueV1.OfInteger(spell.AcquiredClassLevel);break;
                        case "repertoire.current.acquired-revision":value=ExpeditionValueV1.OfInteger(spell.AcquiredRevision);break;
                        case "repertoire.current.source-revision":value=ExpeditionValueV1.OfPublicSourceIdentityV1(spell.SourceRevision,ExpeditionIdentityRoleV1.PublicSourceRevision);break;
                        case "repertoire.current.procedure-sha256":value=ExpeditionValueV1.OfPublicSourceIdentityV1(spell.ProcedureSha256,ExpeditionIdentityRoleV1.PublicProcedureSha256);break;
                        case "repertoire.current.casting-supported":value=ExpeditionValueV1.OfBoolean(spell.CastingSupported);break;
                        default:throw new InvalidOperationException("Unknown current repertoire fact.");
                    }
                    Present(value,new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.KnownSpell,i,spell.Id));
                }
                return rows;
            }
            if(key=="magic.current.rp"||key=="magic.current.rp-maximum"||key=="character.current.cleric-level"||key=="character.current.owned-cards") {
                if(!OwnClericFactAccessV1(s,observation,actor)) {Absent(ExpeditionFactAvailabilityV1.Withheld);return rows;}
                var cleric=new ExpeditionClericView(s);
                if(key=="character.current.owned-cards")rows.Add(new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.ObservedCurrent,
                    values:cleric.OwnedCards.Select(ExpeditionValueV1.OfIdentity)));
                else Present(ExpeditionValueV1.OfInteger(key=="magic.current.rp"?cleric.CurrentRp:key=="magic.current.rp-maximum"?cleric.MaximumRp:cleric.ClassLevel));
                return rows;
            }
            if(key.StartsWith("character.current.",StringComparison.Ordinal)) {
                if(!OwnSettlementFactAccessV1(s,observation,actor)) {Absent(ExpeditionFactAvailabilityV1.Withheld);return rows;}
                if(key=="character.current.conviction"&&s.ConnectedClericLongRest&&s.ConvictionBalance==null
                    &&s.ClericLongRestSettlements.Any(x=>x.Benefit==ClericLongRestBenefit.Eligible))
                    throw new InvalidOperationException("Required current Conviction balance is missing.");
                var settlement=new ExpeditionClericSettlementView(s);
                if(key=="character.current.invocation-path") {
                    if(string.IsNullOrEmpty(settlement.InvocationPath))Absent(ExpeditionFactAvailabilityV1.NotApplicable);
                    else Present(ExpeditionValueV1.OfIdentity(settlement.InvocationPath));
                } else if(key=="character.current.conviction-maximum")Present(ExpeditionValueV1.OfInteger(settlement.ConvictionMaximum));
                else if(key=="character.current.conviction") {
                    if(settlement.ConvictionCurrent.HasValue)Present(ExpeditionValueV1.OfInteger(settlement.ConvictionCurrent.Value));
                    else Absent(ExpeditionFactAvailabilityV1.NotApplicable);
                } else throw new InvalidOperationException("Unknown current cleric fact.");
                return rows;
            }
            if(!OwnPhysicalActorV1(s,observation,actor)||!s.ConnectedClericCasting) {Absent(ExpeditionFactAvailabilityV1.Withheld);return rows;}
            if(actor==ClericRpProfile.Actor&&!s.CastingStrain.Any(x=>x.ActorId==actor))throw new InvalidOperationException("Required current casting state is missing.");
            var casting=new ExpeditionCastingView(s,actor,Array.Empty<ExpeditionMagicAuraView>());
            if(key=="magic.current.dissonance"||key=="magic.current.dissonance-limit"||key=="magic.current.refrain") {
                int? value=key=="magic.current.dissonance"?casting.Dissonance:key=="magic.current.dissonance-limit"?casting.DissonanceLimit:casting.Refrain;
                if(value.HasValue)Present(ExpeditionValueV1.OfInteger(value.Value));else Absent(ExpeditionFactAvailabilityV1.NotApplicable);
            } else if(key=="magic.current.concentration.expires-at") {
                if(casting.ConcentrationExpiresAt.HasValue)Present(ExpeditionValueV1.OfTime(casting.ConcentrationExpiresAt.Value));else Absent(ExpeditionFactAvailabilityV1.NotApplicable);
            } else {
                string value=key=="magic.current.last-spell"?casting.LastSpellId:key=="magic.current.concentration.effect"?casting.ConcentrationEffectId
                    :key=="magic.current.concentration.spell"?casting.ConcentrationSpellId:throw new InvalidOperationException("Unknown current magic fact.");
                if(string.IsNullOrEmpty(value))Absent(ExpeditionFactAvailabilityV1.NotApplicable);else Present(ExpeditionValueV1.OfIdentity(value));
            }
            return rows;
        }
    }
}
#endif
