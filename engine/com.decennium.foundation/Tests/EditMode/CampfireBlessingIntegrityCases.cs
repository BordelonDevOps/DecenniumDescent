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
        private static SourceBlessingUse CampBlessCopyUse(SourceBlessingUse u,int? rpBefore=null,int? surcharge=null,
            int? beforeStrain=null,int? afterStrain=null,string priming=null,RuleTime? primingExpiry=null,
            string focus=null,int? modifier=null,long? potential=null,long? hpAfter=null)
            =>new SourceBlessingUse(u.CommandId,u.Revision,u.ActorId,u.SourceBindingId,u.SourceRevision,u.TargetId,u.Turn,u.At,
                rpBefore??u.RpBefore,surcharge??u.Surcharge,beforeStrain??u.DissonanceBefore,afterStrain??u.DissonanceAfter,
                u.AppliedRefrain,priming??u.PrimingAttackId,primingExpiry??u.PrimingExpiresAt,focus??u.FocusItemId,u.FocusHeld,u.FocusWorn,
                u.AvailableHands,u.Dice,modifier??u.CastingModifier,u.HpBefore,u.EffectiveMax,potential??u.Potential,hpAfter??u.HpAfter,
                u.RandomBefore,u.RandomAfter,u.WordsConsumed,u.ArmorEffect);
        private static void AddCampfireBlessingIntegrityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_blessing_strict_cast_strain_activity_entitlement_armor_and_mercy_forgeries",()=>{
                uint seed=CampBlessTwoInjurySeed(18);var policy=CampfireSourceScenario.CreateBlessingPolicy(seed);var codec=new SnapshotCodec();
                string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                var s=CampBlessTwoInjuries(seed,cleric);CampBlessCommit(s,CampBlessing(s,cleric));var active=s.Capture();var u=active.SourceBlessing.Uses.Single();
                var rejected=new List<string>();
                void Reject(Snapshot genuine,Func<Snapshot,Snapshot> forge,string label){
                    var live=Bytes(s);var original=codec.Encode(genuine);bool denied=false;byte[] malformed=null;
                    try{malformed=codec.Encode(forge(genuine.Copy()));}
                    catch(ArgumentException){denied=true;}catch(InvalidDataException){denied=true;}
                    if(malformed!=null){
                        Require(!original.SequenceEqual(malformed),"Malformed Blessing control is a no-op: "+label);
                        try{_=new Simulation(policy,codec.Decode(malformed),ExecutionProfile.Laboratory);}
                        catch(ArgumentException){denied=true;}catch(InvalidDataException){denied=true;}
                    }
                    Require(denied&&live.SequenceEqual(Bytes(s)),"Malformed Blessing history accepted "+label+" or changed genuine state.");rejected.Add(label);
                }
                Reject(active,b=>{b.SourceBlessing=b.SourceBlessing.WithUses(Array.Empty<SourceBlessingUse>());return b;},"removed actual paid cast");
                Reject(active,b=>{b.ResonancePools=b.ResonancePools.Select(x=>x.ActorId==paladin?new ResonancePoolRecord(x.ActorId,x.Maximum,4,x.InitialFunding):x).ToArray();return b;},"refunded source RP");
                Reject(active,b=>{b.SourceBlessing=b.SourceBlessing.WithUses(new[]{CampBlessCopyUse(u,rpBefore:3)});return b;},"invented prior RP payment");
                Reject(active,b=>{b.SourceBlessing=b.SourceBlessing.WithUses(new[]{CampBlessCopyUse(u,beforeStrain:6,afterStrain:7,surcharge:1)});return b;},"invented positive strain and surcharge history");
                Reject(active,b=>{b.SourceBlessing=b.SourceBlessing.WithUses(new[]{CampBlessCopyUse(u,priming:"camp.forged.melee-hit",primingExpiry:u.ArmorEffect.ExpiresAt,afterStrain:0)});return b;},"invented Oath priming hit");
                Reject(active,b=>{b.SourceBlessing=b.SourceBlessing.WithUses(new[]{CampBlessCopyUse(u,focus:cleric+".amulet.1")});return b;},"borrowed another character's focus");
                Reject(active,b=>{b.SourceBlessing=b.SourceBlessing.WithUses(new[]{CampBlessCopyUse(u,modifier:3)});return b;},"changed actual source Charisma modifier");
                Reject(active,b=>{b.SourceBlessing=b.SourceBlessing.WithActivities(Array.Empty<CastingActivityRecord>());return b;},"removed paid spell activity");
                Reject(active,b=>{var a=b.SourceBlessing.Activities.Single();b.SourceBlessing=b.SourceBlessing.WithActivities(new[]{new CastingActivityRecord(a.CommandId,a.Revision,a.Turn,a.At,CastingActivityKind.MagicalClassAbility)});return b;},"relabelled spell as class ability");
                Reject(active,b=>{b.SourceBlessing=b.SourceBlessing.WithActivities(b.SourceBlessing.Activities.Concat(b.SourceBlessing.Activities));return b;},"duplicated activity to counterfeit a turn");
                Reject(active,b=>{var e=u.ArmorEffect;var delayed=new SpellEffectRecord(e.Id,e.CastId,e.CastRevision,e.SpellId,e.CasterId,e.TargetId,e.StartedAt,
                    e.ExpiresAt.AddSeconds(6),e.ExpiryKind,e.ExpiryTurn,e.RequiresConcentration);
                    b.SourceBlessing=b.SourceBlessing.WithUses(new[]{u.WithArmorEffect(delayed)});return b;},"extended AC past actual next caster Start");
                Reject(active,b=>{b.SourceBlessing=b.SourceBlessing.WithUses(new[]{u.WithArmorEffect(null)});return b;},"removed required preheal-threshold AC");
                Reject(active,b=>{b.MercyHealing=Array.Empty<SourceMercyHealingRecord>();return b;},"erased typed shared Mercy allowance");
                Reject(active,b=>{b.MercyHealing=b.MercyHealing.Select(m=>new SourceMercyHealingRecord(m.ProducerCommandId,m.Revision,m.At,m.Qualification,
                    m.BaseGain,m.HpBefore,m.Potential,m.HpAfter,SourceHealingProducerKind.LayOnHands)).ToArray();return b;},"relabelled Blessing Mercy as another producer");
                CampHealingAdvance(s,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());
                CampHealingAdvance(s,cleric,beneficiarySelection:CampSmiteBeneficiaries());var ended=s.Capture();var decay=ended.SourceBlessing.TurnEnds.Last();
                Require(!decay.MagicalActivity&&decay.Before==1&&decay.After==0,"Integrity route did not earn an actual passive End.");
                Reject(ended,b=>{b.SourceBlessing=b.SourceBlessing.WithTurnEnds(b.SourceBlessing.TurnEnds.Take(b.SourceBlessing.TurnEnds.Count-1));return b;},"removed actual idle End settlement");
                Reject(ended,b=>{b.SourceBlessing=b.SourceBlessing.WithUses(new[]{u});return b;},"revived expired AC without a new cast");
                foreach(int wire in new[]{117,118,119,120,121,122,123}){
                    var older=wire==117?CampfireSourceScenario.CreatePolicy():wire==118?CampfireSourceScenario.CreateMeleePolicy():
                        wire==119?CampfireSourceScenario.CreateHealingPolicy():wire==120?CampfireSourceScenario.CreateConsecrationPolicy():
                        wire==121?CampfireSourceScenario.CreateInvocationPolicy():wire==122?CampfireSourceScenario.CreateLayOnHandsPolicy():CampfireSourceScenario.CreateSmitePolicy();
                    var old=World(older);var bytes=Bytes(old);
                    Require(old.Capture().WireSchemaVersion==wire&&old.Capture().SourceBlessing==null&&bytes.SequenceEqual(Bytes(new Simulation(older,codec.Decode(bytes),ExecutionProfile.Laboratory))),
                        "Accepted earlier source factory acquired wire124 state or changed bytes.");
                    Throws<ArgumentException>(()=>new Simulation(older,codec.Decode(Bytes(s)),ExecutionProfile.Laboratory));
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-blessing-integrity.txt"),rejected.Concat(new[]{
                    "Malformed negative inputs only, with an explicit encoded-byte no-op guard. No fabricated RP, condition, high-strain history, extra Action or melee entitlement is claimed as genuine gameplay. Actual older accepted files are checked separately."}));
            });
        }
    }
}
#endif
