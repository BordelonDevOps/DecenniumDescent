#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool OwnRiteFactAccessV1(Snapshot s,Authority observation,Command c)
            =>OwnClericFactAccessV1(s,observation,c.Actor)&&OwnPhysicalActorV1(s,observation,c.Target)
                &&s.CharacterFeatureGrants.Any(x=>x.ActorId==c.Actor&&x.FeatureId==ClericRpProfile.HealingRite&&ClericRpProfile.ValidInitialGrant(s,x));
        private static CharacterFeatureGrantRecord RiteAuraGrantV1(Snapshot s,string actor)
            =>s.BishopEntry==null?null:s.CharacterFeatureGrants.SingleOrDefault(x=>x.ActorId==actor&&x.FeatureId==BishopProfile.Aura&&BishopProfile.ValidGrant(s,x));
        private static HealingRiteRecord RiteProofV1(Snapshot s,Command c,CommandReceipt receipt)
        {
            var rite=s.HealingRites.SingleOrDefault(x=>x.CommandId==receipt.Id&&x.Revision==receipt.Revision);
            if(rite==null||rite.ActorId!=c.Actor||rite.TargetId!=c.Target||rite.SourceId!=ClericRpProfile.HealingRite
                ||rite.SourceRevision!=ClericRpProfile.SourceRevision||rite.At>s.RuleClock)
                throw new InvalidOperationException("Required paid Rite binding is missing.");
            if(s.ConnectedClericCasting) {
                var activity=MagicActivityFactV1(s,c,receipt,CastingActivityKind.MagicalClassAbility);MagicContextFactV1(s,activity);
                if(activity.At!=rite.At||activity.Turn.GlobalStart!=rite.TurnOrdinal)throw new InvalidOperationException("Rite activity origin differs.");
            }
            return rite;
        }
        private static ConsecratedGroundHealing RiteGroundProofV1(Snapshot s,HealingRiteRecord rite)
        {
            var ground=s.Consecration?.Healing.SingleOrDefault(x=>x.RiteCommandId==rite.CommandId);
            if(ground==null)return null;
            // Existing finite immutable predecessor selector; no current geometry or condition replay.
            ConsecrationProfile.AfterGround(s,rite);
            var zone=s.Consecration.Zones.Single(x=>x.CommandId==ground.ZoneCommandId);
            var command=CommandHistory.Read(MagicProofReceiptV1(s,zone.CommandId,zone.Revision));
            var payload=command.GetConsecrateRequest();
            if(command.Kind!=CommandKind.UseConsecrate||command.Actor!=zone.OwnerId||payload==null
                ||payload.X!=zone.X||payload.Y!=zone.Y)
                throw new InvalidOperationException("Ground does not bind its original terrain command.");
            return ground;
        }
        private static RadianceUseRecord RiteRadianceProofV1(Snapshot s,Command c,HealingRiteRecord rite)
        {
            var use=s.RadianceUses.SingleOrDefault(x=>x.RiteCommandId==rite.CommandId);
            if(use==null)return null;
            var ground=RiteGroundProofV1(s,rite);
            if(use.Revision!=rite.Revision||use.ActorId!=rite.ActorId||use.TargetId!=rite.TargetId||use.At.Time!=rite.At
                ||use.GlobalStart!=rite.TurnOrdinal||use.BaseHpAfter!=rite.HpAfter||rite.ActualGain<=0
                ||use.PreRadianceHp()!=(ground?.HpAfter??rite.HpAfter)
                ||use.CurePreference!=(c.HealingRite?.CurePreference??RadianceCurePreference.None)
                ||s.ClericInvocationPath==null||use.Revision<=s.ClericInvocationPath.AcquiredRevision)
                throw new InvalidOperationException("Radiance does not bind its actual Rite/predecessor.");
            if(s.ConnectedClericCasting) {
                var activity=s.CastingActivities.Single(x=>x.CommandId==rite.CommandId&&x.Revision==rite.Revision);
                if(activity.Turn.EpochId!=use.EpochId||activity.Turn.LocalStart!=use.LocalStart||activity.Turn.GlobalStart!=use.GlobalStart)
                    throw new InvalidOperationException("Radiance has a different full activity origin.");
            }
            return use;
        }
        private static bool RiteCureProofV1(Snapshot s,RadianceUseRecord use)
        {
            if(use.CureOperationId=="") {
                if(use.EndedApplicationIds.Count!=0)throw new InvalidOperationException("Cure applications lack their operation.");
                return false;
            }
            var journal=s.Conditions.SingleOrDefault(x=>x.Target==use.TargetId);
            var cure=journal?.Operations.SingleOrDefault(x=>x.Id==use.CureOperationId);
            if(cure==null||cure.Kind!=ConditionOperationKind.Cure||!cure.At.Equals(use.At)
                ||use.CurePreference==RadianceCurePreference.None||cure.Subject!=use.CurePreference.ToString()
                ||use.CureOperationId!=use.RiteCommandId+".radiance.cure"||use.EndedApplicationIds.Count==0
                ||use.EndedApplicationIds.Any(id=>!journal.Operations.Any(x=>x.Kind==ConditionOperationKind.Apply&&x.Application.Id==id
                    &&x.Application.Kind==use.CurePreference.ToString()&&x.Application.GenericCureAllowed&&x.At.CompareTo(use.At)<=0
                    &&(!x.Application.Expires.HasValue||x.Application.Expires.Value.CompareTo(use.At)>0))))
                throw new InvalidOperationException("Recorded Radiance cure does not bind its actual operation/applications.");
            return true;
        }
        private static AuraOfFaithHealingRecord RiteAuraProofV1(Snapshot s,Command c,HealingRiteRecord rite,CharacterFeatureGrantRecord grant)
        {
            var aura=s.BishopEntry.AuraHealing.SingleOrDefault(x=>x.RiteCommandId==rite.CommandId);
            if(aura==null)return null;
            var radiance=RiteRadianceProofV1(s,c,rite);var ground=radiance==null?RiteGroundProofV1(s,rite):null;
            if(aura.Revision!=rite.Revision||aura.At!=rite.At||aura.Qualification.TargetId!=rite.TargetId||aura.Qualification.OwnerId!=rite.ActorId
                ||aura.BaseGain!=rite.ActualGain||aura.HpBefore!=(radiance?.HpAfter??ground?.HpAfter??rite.HpAfter)
                ||aura.Qualification.AcquiredRevision!=grant.GrantedRevision||aura.Revision<=grant.GrantedRevision)
                throw new InvalidOperationException("Aura does not bind the acquired source and nonrecursive Rite chain.");
            var proof=s.Receipts.SingleOrDefault(x=>x.Revision==grant.GrantedRevision);
            var command=proof==null?null:CommandHistory.Read(proof);
            if(command==null||command.Kind!=CommandKind.AdvanceCharacterLevel||command.Actor!=rite.ActorId||command.Target!=BishopProfile.Milestone)
                throw new InvalidOperationException("Aura source lacks its actual Bishop advancement receipt.");
            return aura;
        }
        private static IReadOnlyList<ExpeditionFactV1> ProjectRiteAssessmentFactsV1(Snapshot s,Command c,
            Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            var facts=new List<ExpeditionFactV1>();
            foreach(string key in RiteFactKeysV1) {
                var definition=RiteFactDefinitionsV1[key];
                void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>facts.Add(new ExpeditionFactV1(definition,a));
                void Present(ExpeditionValueV1 value,CommandReceipt cause=null)=>facts.Add(new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.Retained,
                    value,causes:cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)}));
                try {
                    if(conflict||!OwnPhysicalActorV1(s,observation,c.Actor)
                        ||receipt!=null&&(authority==null||receipt.Principal!=authority.Principal||receipt.Id!=c.Id||receipt.Fingerprint!=c.Fingerprint)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    if(CurrentMagicKeyV1(key)) {facts.AddRange(ProjectCurrentMagicFactV1(s,c.Actor,observation,definition));continue;}
                    if(!OwnRiteFactAccessV1(s,observation,c)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    bool groundKey=key.StartsWith("rite.stage.ground.",StringComparison.Ordinal),radianceKey=key.StartsWith("rite.stage.radiance.",StringComparison.Ordinal),
                        auraKey=key.StartsWith("rite.stage.aura.",StringComparison.Ordinal),originKey=key.StartsWith("rite.origin.",StringComparison.Ordinal);
                    if(groundKey&&s.Consecration==null||originKey&&!s.ConnectedClericCasting) {Absent();continue;}
                    if(radianceKey&&(!OwnSettlementFactAccessV1(s,observation,c.Actor)||!RadianceRules.Owns(s,c.Actor))) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    var auraGrant=auraKey?RiteAuraGrantV1(s,c.Actor):null;
                    if(auraKey&&(!OwnSettlementFactAccessV1(s,observation,c.Actor)||auraGrant==null)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(key=="rite.stage.aura.acquired-revision"&&!s.Receipts.Any(x=>x.Revision==auraGrant.GrantedRevision&&authority!=null&&x.Principal==authority.Principal)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    if(key=="rite.stage.ground.zone-cause"&&!ConsecrationRules.Owns(s,c.Actor,ConsecrationProfile.Consecrate)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                    if(receipt==null) {Absent();continue;}
                    // Cause authorization precedes faults in the internal referenced terrain proof.
                    if(key=="rite.stage.ground.zone-cause") {
                        var candidate=s.Consecration.Healing.SingleOrDefault(x=>x.RiteCommandId==receipt.Id);
                        if(candidate!=null) {
                            var zone=s.Consecration.Zones.SingleOrDefault(x=>x.CommandId==candidate.ZoneCommandId);
                            if(zone==null||zone.OwnerId!=c.Actor||!s.Receipts.Any(x=>x.Id==zone.CommandId&&x.Revision==zone.Revision&&authority!=null&&x.Principal==authority.Principal)) {
                                Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                            }
                        }
                    }
                    var rite=RiteProofV1(s,c,receipt);
                    if(originKey) {
                        var activity=MagicActivityFactV1(s,c,receipt,CastingActivityKind.MagicalClassAbility);
                        Present(MagicOriginFactV1(activity.Turn,key.Substring("rite.origin.".Length)),receipt);continue;
                    }
                    if(groundKey||radianceKey||auraKey) {
                        var ground=groundKey?RiteGroundProofV1(s,rite):null;
                        var radiance=radianceKey?RiteRadianceProofV1(s,c,rite):null;
                        var aura=auraKey?RiteAuraProofV1(s,c,rite,auraGrant):null;
                        bool exists=groundKey?ground!=null:radianceKey?radiance!=null:aura!=null;
                        if(key.EndsWith(".recorded",StringComparison.Ordinal)) {Present(ExpeditionValueV1.OfBoolean(exists),receipt);continue;}
                        if(!exists) {Absent();continue;}
                        if(key=="rite.stage.ground.zone-cause") {
                            var zone=s.Consecration.Zones.Single(x=>x.CommandId==ground.ZoneCommandId);
                            var cause=MagicDisclosedCauseV1(MagicProofReceiptV1(s,zone.CommandId,zone.Revision),authority);
                            if(cause==null)Absent(ExpeditionFactAvailabilityV1.Withheld);else Present(ExpeditionValueV1.OfIdentity(zone.CommandId),cause);continue;
                        }
                        if(key=="rite.stage.radiance.cure-preference") {Present(ExpeditionValueV1.OfRadianceCurePreference(radiance.CurePreference),receipt);continue;}
                        if(key=="rite.stage.radiance.cure-applied") {Present(ExpeditionValueV1.OfBoolean(RiteCureProofV1(s,radiance)),receipt);continue;}
                        if(key=="rite.stage.aura.acquired-revision") {
                            var cause=AdvancementReceiptV1(s,authority,aura.Qualification.AcquiredRevision,CommandKind.AdvanceCharacterLevel,c.Actor,BishopProfile.Milestone);
                            if(cause==null)Absent(ExpeditionFactAvailabilityV1.Withheld);else Present(ExpeditionValueV1.OfInteger(aura.Qualification.AcquiredRevision),cause);continue;
                        }
                        long value;
                        if(key=="rite.stage.aura.requested")value=aura.Requested;
                        else if(key.EndsWith(".hp-before",StringComparison.Ordinal))value=groundKey?ground.HpBefore:radianceKey?radiance.PreRadianceHp():aura.HpBefore;
                        else if(key.EndsWith(".potential",StringComparison.Ordinal))value=groundKey?ground.Potential:radianceKey?radiance.AdditionalPotential:aura.Potential;
                        else if(key.EndsWith(".hp-after",StringComparison.Ordinal))value=groundKey?ground.HpAfter:radianceKey?radiance.HpAfter:aura.HpAfter;
                        else if(key.EndsWith(".actual-gain",StringComparison.Ordinal))value=groundKey?ground.ActualGain:radianceKey?radiance.AdditionalGain:aura.ActualGain;
                        else throw new InvalidOperationException("Unknown healing stage field.");
                        Present(ExpeditionValueV1.OfInteger(value),receipt);continue;
                    }
                    ExpeditionValueV1 basis;
                    switch(key) {
                        case "rite.target":basis=ExpeditionValueV1.OfIdentity(rite.TargetId);break;
                        case "rite.at":basis=ExpeditionValueV1.OfTime(rite.At);break;
                        case "rite.rp.before":basis=ExpeditionValueV1.OfInteger(rite.RpBefore);break;
                        case "rite.rp.paid":basis=ExpeditionValueV1.OfInteger(rite.RpPaid);break;
                        case "rite.rp.after":basis=ExpeditionValueV1.OfInteger(rite.RpAfter);break;
                        case "rite.stage.base.recorded":basis=ExpeditionValueV1.OfBoolean(true);break;
                        case "rite.stage.base.hp-before":basis=ExpeditionValueV1.OfInteger(rite.HpBefore);break;
                        case "rite.stage.base.rolled-potential":basis=ExpeditionValueV1.OfInteger(rite.RolledPotential);break;
                        case "rite.stage.base.potential":basis=ExpeditionValueV1.OfInteger(rite.Potential);break;
                        case "rite.stage.base.hp-after":basis=ExpeditionValueV1.OfInteger(rite.HpAfter);break;
                        case "rite.stage.base.actual-gain":basis=ExpeditionValueV1.OfInteger(rite.ActualGain);break;
                        default:throw new InvalidOperationException("Unknown Rite field.");
                    }
                    Present(basis,receipt);
                } catch(Exception ex) when(ex is ArgumentException||ex is InvalidOperationException||ex is OverflowException) {
                    Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);
                }
            }
            return facts;
        }
    }
}
#endif
