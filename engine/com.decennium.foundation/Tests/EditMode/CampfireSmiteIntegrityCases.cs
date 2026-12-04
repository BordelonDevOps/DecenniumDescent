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
        private static void AddCampfireSmiteIntegrityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_smite_strict_pending_payment_allocation_mercy_and_round_forgeries",()=>{
                uint seed=CampSmiteInjurySeed();var policy=CampfireSourceScenario.CreateSmitePolicy(seed);var s=CampSmiteInjured(seed);
                string paladin=CampfireSourceRosterContent.Paladin;var codec=new SnapshotCodec();var rejected=new List<string>();
                CampSmiteCommit(s,CampMeleeAttack(s,paladin,CampfireSourceScenario.Enemies[5],paladin+".longsword.1"));
                var pending=s.Capture();var pendingBytes=Bytes(s);
                void Reject(Snapshot genuine,Func<Snapshot,Snapshot> forge,string label){
                    var live=Bytes(s);var original=codec.Encode(genuine);bool denied=false;byte[] malformed=null;
                    try{malformed=codec.Encode(forge(genuine.Copy()));}
                    catch(ArgumentException){denied=true;}catch(InvalidDataException){denied=true;}
                    if(malformed!=null){
                        Require(!original.SequenceEqual(malformed),"Malformed Smite control is a no-op: "+label);
                        try{_=new Simulation(policy,codec.Decode(malformed),ExecutionProfile.Laboratory);}
                        catch(ArgumentException){denied=true;}catch(InvalidDataException){denied=true;}
                    }
                    Require(denied&&live.SequenceEqual(Bytes(s)),"Malformed Smite history accepted "+label+" or changed genuine state.");rejected.Add(label);
                }
                Reject(pending,b=>{b.SourceSmite=b.SourceSmite.WithOffers(Array.Empty<SourceSmiteOfferRecord>());return b;},"removed actual frozen hit offer");
                var offer=pending.SourceSmite.PendingHit;
                Reject(pending,b=>{b.SourceSmite=b.SourceSmite.WithOffers(new[]{new SourceSmiteOfferRecord(offer.AttackId,offer.CommandId,offer.Revision,offer.ActorId,
                    offer.TargetId,offer.CalendarId,offer.TurnOrdinal,offer.Round+1,offer.At,offer.Request,offer.Attack,offer.WeaponSource,offer.WeaponDieSides,
                    offer.WeaponOwnerId,offer.WeaponCustodianId,offer.TargetBefore)});return b;},"changed actual round to reset paid allowance");
                Require(pendingBytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(pendingBytes),ExecutionProfile.Laboratory))),"Genuine pending hit did not restore strictly.");
                CampSmiteCommit(s,CampSmiteElection(s,2));var paid=s.Capture();var pay=paid.SourceSmite.Elections.Single();
                Reject(paid,b=>{b.SourceSmite=b.SourceSmite.WithElections(Array.Empty<SourceSmiteElectionRecord>());return b;},"removed elected RP payment");
                Reject(paid,b=>{b.ResonancePools=b.ResonancePools.Select(x=>x.ActorId==paladin?new ResonancePoolRecord(x.ActorId,x.Maximum,x.Current+2,x.InitialFunding):x).ToArray();return b;},"refunded actual finite RP");
                Reject(paid,b=>{b.SourceSmite=b.SourceSmite.WithElections(new[]{new SourceSmiteElectionRecord(pay.CommandId,pay.Revision,pay.AttackId,3,pay.RpPaid)});return b;},"invented payment predecessor");
                Reject(paid,b=>{b.SourceSmite=b.SourceSmite.WithElections(new[]{pay,pay});return b;},"duplicated same attack/round paid election");
                Reject(paid,b=>{var attack=b.MeleeAttacks.Single(x=>x.Id==pay.AttackId);var d=attack.Damage;
                    // Remove the actual nested paid component and retain a structurally ordinary weapon-only damage record.
                    var erased=new CombatDamageRoll(d.Dice,d.Provenance.RawDamage,d.DiceWords,d.EffectsSeed,d.FinalRandom,d.EffectsWords,
                        d.WoundNatural,d.InjuryD6,d.StableD4,d.Provenance);
                    b.MeleeAttacks=b.MeleeAttacks.Select(x=>x.Id==attack.Id?new MeleeAttackRecord(x.Id,x.Revision,x.ResolvedRevision,x.TurnOrdinal,
                        x.AttackerId,x.TargetId,x.WeaponId,x.At,x.Instruction,x.Attack,erased,x.Opportunity,x.PressInstruction):x).ToArray();return b;
                },"removed actual nested paid Smite record and radiant total");
                CampSmiteCommit(s,CampSmiteAllocation(s,CampSmiteBeneficiaries().Select(x=>new SmiteHealingAllocation(x,1))));var complete=s.Capture();var healing=complete.SourceSmite.Healing.Single();
                Reject(complete,b=>{b.SourceSmite=b.SourceSmite.WithHealing(Array.Empty<SourceSmiteHealingRecord>());return b;},"removed elected full healing allocation");
                Reject(complete,b=>{var selections=healing.Choice.Allocations.Take(2).ToArray();b.SourceSmite=b.SourceSmite.WithHealing(new[]{new SourceSmiteHealingRecord(
                    healing.CommandId,healing.Revision,healing.AttackId,healing.At,new SmiteHealingRequest(selections),healing.Recipients.Where(x=>selections.Any(a=>a.TargetId==x.TargetId)))});return b;},"forfeited part of the required total pool");
                Reject(complete,b=>{b.MercyHealing=Array.Empty<SourceMercyHealingRecord>();return b;},"erased shared Mercy consumption");
                Reject(complete,b=>{b.MercyHealing=b.MercyHealing.Select(m=>new SourceMercyHealingRecord(m.ProducerCommandId,m.Revision,m.At,m.Qualification,
                    m.BaseGain,m.HpBefore,m.Potential,m.HpAfter,SourceHealingProducerKind.LayOnHands)).ToArray();return b;},"relabelled allocation as another paid producer");
                foreach(int wire in new[]{117,118,119,120,121,122}){
                    var older=wire==117?CampfireSourceScenario.CreatePolicy():wire==118?CampfireSourceScenario.CreateMeleePolicy():wire==119?CampfireSourceScenario.CreateHealingPolicy():
                        wire==120?CampfireSourceScenario.CreateConsecrationPolicy():wire==121?CampfireSourceScenario.CreateInvocationPolicy():CampfireSourceScenario.CreateLayOnHandsPolicy();
                    var old=World(older);var original=Bytes(old);
                    Require(old.Capture().WireSchemaVersion==wire&&old.Capture().SourceSmite==null&&original.SequenceEqual(Bytes(new Simulation(older,codec.Decode(original),ExecutionProfile.Laboratory))),
                        "Accepted old source factory changed layout or acquired123 Smite state.");
                    Throws<ArgumentException>(()=>new Simulation(older,codec.Decode(Bytes(s)),ExecutionProfile.Laboratory));
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-smite-integrity.txt"),rejected.Concat(new[]{
                    "Malformed negative inputs only. No unearned paid offer, second Action, condition, RP, defense or allocation is presented as a genuine123 campaign. Actual older accepted save bytes are verified separately."}));
            });
        }
    }
}
#endif
