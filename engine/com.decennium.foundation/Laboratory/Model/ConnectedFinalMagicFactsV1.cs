#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool OwnInvocationFactsV1(Snapshot s,Authority observation,string actor)
            =>OwnSettlementFactAccessV1(s,observation,actor)&&s.BishopEntry!=null&&BishopProfile.Earned(s)
                &&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor&&x.FeatureId==BishopProfile.Invocation&&BishopProfile.ValidGrant(s,x));
        private static bool OwnConsecrateFactsV1(Snapshot s,Authority observation,string actor)
            =>OwnClericFactAccessV1(s,observation,actor)&&ConsecrationRules.Owns(s,actor,ConsecrationProfile.Consecrate);
        private static DivineInvocationRecord InvocationProofV1(Snapshot s,Command c,CommandReceipt receipt)
        {
            var use=s.BishopEntry.Invocations.SingleOrDefault(x=>x.CommandId==receipt.Id&&x.Revision==receipt.Revision);
            var activity=MagicActivityFactV1(s,c,receipt,CastingActivityKind.MagicalClassAbility);MagicContextFactV1(s,activity);
            if(use==null||use.ActorId!=c.Actor||c.DivineInvocation==null||use.Choice.Fingerprint!=c.DivineInvocation.Fingerprint
                ||use.At>s.RuleClock||use.At!=activity.At||!use.Turn.SameAs(activity.Turn)
                ||use.Revision<=BishopProfile.Advancement(s).Revision
                ||!use.Recipients.Select(x=>x.TargetId).SequenceEqual(use.Choice.TargetIds))
                throw new InvalidOperationException("Invocation lacks its exact owned choice/activity/source binding.");
            return use;
        }
        private static bool InvocationCureProofV1(Snapshot s,DivineInvocationRecord use)
        {
            if(use.CureOperationId=="") {
                if(use.EndedApplicationIds.Count!=0)throw new InvalidOperationException("Invocation cure lacks its operation.");
                return false;
            }
            var journal=s.Conditions.SingleOrDefault(x=>x.Target==use.Choice.CureTargetId);
            var cure=journal?.Operations.SingleOrDefault(x=>x.Id==use.CureOperationId);
            if(cure==null||cure.Kind!=ConditionOperationKind.Cure||!cure.At.Equals(use.CureAt)||use.CureAt.Time!=use.At
                ||use.Choice.CurePreference==RadianceCurePreference.None||cure.Subject!=use.Choice.CurePreference.ToString()
                ||use.CureOperationId!=use.CommandId+".invocation.cure"||use.EndedApplicationIds.Count==0
                ||!use.Recipients.Any(x=>x.TargetId==use.Choice.CureTargetId)
                ||use.EndedApplicationIds.Any(id=>!journal.Operations.Any(x=>x.Kind==ConditionOperationKind.Apply&&x.Application.Id==id
                    &&x.Application.Kind==use.Choice.CurePreference.ToString()&&x.Application.GenericCureAllowed&&x.At.CompareTo(use.CureAt)<=0
                    &&(!x.Application.Expires.HasValue||x.Application.Expires.Value.CompareTo(use.CureAt)>0))))
                throw new InvalidOperationException("Invocation cure lacks its exact selected patient/stamp/application proof.");
            return true;
        }
        private static ConsecrationZone ConsecrateProofV1(Snapshot s,Command c,CommandReceipt receipt)
        {
            var zone=s.Consecration.Zones.SingleOrDefault(x=>x.CommandId==receipt.Id&&x.Revision==receipt.Revision);
            var payload=c.GetConsecrateRequest();
            if(zone==null||payload==null||zone.OwnerId!=c.Actor||zone.X!=payload.X||zone.Y!=payload.Y||zone.At>s.RuleClock)
                throw new InvalidOperationException("Terrain lacks its exact original owner/cell/receipt.");
            if(s.ConnectedClericCasting) {
                var activity=MagicActivityFactV1(s,c,receipt,CastingActivityKind.MagicalClassAbility);var context=MagicContextFactV1(s,activity);
                if(activity.At!=zone.At||activity.Turn.EpochId!=zone.EpochId||activity.Turn.LocalStart!=zone.LocalStart
                    ||context!=null&&context.InInitiative!=zone.InInitiative)
                    throw new InvalidOperationException("Terrain lacks its full retained activity context.");
            }
            return zone;
        }
        private static CommandReceipt ConsecrateEndingProofV1(Snapshot s,ConsecrationZone zone)
        {
            if(zone.End==ConsecrationEnd.Active)return null;
            if(zone.EndRevision<=zone.Revision||zone.EndRevision>s.Revision||zone.EndAt>s.RuleClock||zone.EndAt<zone.At
                ||zone.End==ConsecrationEnd.Expiry&&zone.EndAt!=zone.ExpiresAt)
                throw new InvalidOperationException("Terrain ending has invalid retained time/revision.");
            // Native ending stores a revision, not a command ID. Resolve only that exact unique receipt.
            var receipt=s.Receipts.SingleOrDefault(x=>x.Revision==zone.EndRevision);
            if(receipt==null)throw new InvalidOperationException("Terrain ending receipt is missing.");
            if(zone.End==ConsecrationEnd.Replacement) {
                var replacement=s.Consecration.Zones.SingleOrDefault(x=>x.OwnerId==zone.OwnerId&&x.Revision==zone.EndRevision&&x.At==zone.EndAt);
                var command=CommandHistory.Read(receipt);
                if(replacement==null||command.Kind!=CommandKind.UseConsecrate||command.Id!=replacement.CommandId)
                    throw new InvalidOperationException("Terrain replacement lacks its actual later use.");
                ConsecrateProofV1(s,command,receipt);
            }
            return receipt;
        }
        private static IReadOnlyList<ExpeditionFactV1> ProjectFinalMagicAssessmentFactsV1(Snapshot s,Command c,
            Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            var facts=new List<ExpeditionFactV1>();bool invocation=c.Kind==CommandKind.UseDivineInvocation;
            foreach(string key in FinalMagicFactKeysV1(c.Kind)) {
                var definition=FinalMagicFactDefinitionsV1[key];
                void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>facts.Add(new ExpeditionFactV1(definition,a));
                void Present(ExpeditionValueV1 value,CommandReceipt cause=null,ExpeditionFactInstanceV1 instance=null) {
                    bool current=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation||definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation;
                    facts.Add(new ExpeditionFactV1(definition,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,value,
                        causes:current||cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)},instance:instance));
                }
                try {
                    if(key=="consecrate.attack-contributions"||conflict||!OwnPhysicalActorV1(s,observation,c.Actor)
                        ||receipt!=null&&(authority==null||receipt.Principal!=authority.Principal||receipt.Id!=c.Id||receipt.Fingerprint!=c.Fingerprint)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    if(CurrentMagicKeyV1(key)) {facts.AddRange(ProjectCurrentMagicFactV1(s,c.Actor,observation,definition));continue;}
                    if(invocation) {
                        if(key=="invocation.recharge.current") {
                            if(!OwnSettlementFactAccessV1(s,observation,c.Actor)||s.BishopEntry==null)Absent(ExpeditionFactAvailabilityV1.Withheld);
                            else if(!BishopProfile.Earned(s))Absent();
                            else Present(ExpeditionValueV1.OfInteger(s.AbilityRecharges.SingleOrDefault(x=>x.ActorId==c.Actor&&x.AbilityId==BishopProfile.Invocation)?.Remaining??0));
                            continue;
                        }
                        if(!OwnInvocationFactsV1(s,observation,c.Actor)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        bool recipient=key.StartsWith("invocation.recipient.",StringComparison.Ordinal),cure=key.StartsWith("invocation.cure.",StringComparison.Ordinal);
                        var visible=recipient?c.DivineInvocation?.TargetIds.Where(x=>OwnPhysicalActorV1(s,observation,x)).ToArray():null;
                        if(recipient&&(visible==null||visible.Length==0)
                            ||cure&&c.DivineInvocation?.CurePreference!=RadianceCurePreference.None
                                &&!OwnPhysicalActorV1(s,observation,c.DivineInvocation?.CureTargetId)) {
                            Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                        }
                        if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                        if(receipt==null) {Absent();continue;}
                        var use=InvocationProofV1(s,c,receipt);
                        if(cure&&use.Choice.CurePreference==RadianceCurePreference.None) {Absent();continue;}
                        if(recipient) {
                            for(int i=0;i<visible.Length;i++) {
                                var row=use.Recipients.Single(x=>x.TargetId==visible[i]);ExpeditionValueV1 value;
                                switch(key) {
                                    case "invocation.recipient.target":value=ExpeditionValueV1.OfIdentity(row.TargetId);break;
                                    case "invocation.recipient.hp-before":value=ExpeditionValueV1.OfInteger(row.HpBefore);break;
                                    case "invocation.recipient.potential":value=ExpeditionValueV1.OfInteger(row.Potential);break;
                                    case "invocation.recipient.hp-after":value=ExpeditionValueV1.OfInteger(row.HpAfter);break;
                                    default:value=ExpeditionValueV1.OfInteger(row.ActualGain);break;
                                }
                                Present(value,receipt,new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.AffectedTarget,i,row.TargetId));
                            }
                            continue;
                        }
                        if(key.StartsWith("invocation.origin.",StringComparison.Ordinal)) {Present(MagicOriginFactV1(use.Turn,key.Substring("invocation.origin.".Length)),receipt);continue;}
                        ExpeditionValueV1 result;
                        switch(key) {
                            case "invocation.at":result=ExpeditionValueV1.OfTime(use.At);break;
                            case "invocation.rp.before":result=ExpeditionValueV1.OfInteger(use.RpBefore);break;
                            case "invocation.rp.paid":result=ExpeditionValueV1.OfInteger(use.RpPaid);break;
                            case "invocation.rp.after":result=ExpeditionValueV1.OfInteger(use.RpAfter);break;
                            case "invocation.conviction.before":result=ExpeditionValueV1.OfInteger(use.ConvictionBefore);break;
                            case "invocation.conviction.paid":result=ExpeditionValueV1.OfInteger(use.ConvictionPaid);break;
                            case "invocation.conviction.after":result=ExpeditionValueV1.OfInteger(use.ConvictionAfter);break;
                            case "invocation.dissonance.before":result=ExpeditionValueV1.OfInteger(use.DissonanceBefore);break;
                            case "invocation.dissonance.after":result=ExpeditionValueV1.OfInteger(use.DissonanceAfter);break;
                            case "invocation.vent.actual":result=ExpeditionValueV1.OfInteger(use.ActualVent);break;
                            case "invocation.requested-healing":result=ExpeditionValueV1.OfInteger(use.RequestedHealing);break;
                            case "invocation.cure.target":
                                if(use.Choice.CurePreference==RadianceCurePreference.None) {Absent();continue;}
                                result=ExpeditionValueV1.OfIdentity(use.Choice.CureTargetId);break;
                            case "invocation.cure.preference":result=ExpeditionValueV1.OfRadianceCurePreference(use.Choice.CurePreference);break;
                            case "invocation.cure.applied":result=ExpeditionValueV1.OfBoolean(InvocationCureProofV1(s,use));break;
                            default:throw new InvalidOperationException("Unknown Invocation field.");
                        }
                        Present(result,receipt);continue;
                    }
                    if(key.StartsWith("consecrate.current.",StringComparison.Ordinal)) {
                        if(s.Consecration==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        var visible=s.Consecration.Zones.Where(x=>x.Present(s.RuleClock)
                            &&(x.OwnerId==c.Actor||ConsecrationRules.PerceivesCenter(s,c.Actor,x.X,x.Y))).SingleOrDefault();
                        if(visible==null) {Absent(OwnConsecrateFactsV1(s,observation,c.Actor)?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.Withheld);continue;}
                        bool ownerVisible=visible.OwnerId==c.Actor||ObservationRules.CanSee(s,c.Actor,visible.OwnerId);
                        var view=new ConsecrationZoneView(visible,ownerVisible);
                        if(key=="consecrate.current.owner"&&!ownerVisible) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        Present(key=="consecrate.current.center"?ExpeditionValueV1.OfGridCell(new CombatCell(view.X,view.Y))
                            :key=="consecrate.current.radius-feet"?ExpeditionValueV1.OfInteger(view.RadiusFeet)
                            :key=="consecrate.current.expires-at"?ExpeditionValueV1.OfTime(view.ExpiresAt):ExpeditionValueV1.OfIdentity(view.OwnerId));continue;
                    }
                    if(!OwnConsecrateFactsV1(s,observation,c.Actor)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(key=="consecrate.recharge.current") {
                        var recharge=s.AbilityRecharges.SingleOrDefault(x=>x.ActorId==c.Actor&&x.AbilityId==ConsecrationProfile.Consecrate);
                        if(recharge==null)Absent();else Present(ExpeditionValueV1.OfInteger(recharge.Remaining));continue;
                    }
                    if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                    if(receipt==null) {Absent();continue;}
                    bool causeKey=key=="consecrate.end.revision"||key=="consecrate.end.cause";
                    if(causeKey) {
                        var candidate=s.Consecration.Zones.SingleOrDefault(x=>x.CommandId==receipt.Id&&x.Revision==receipt.Revision);
                        if(candidate==null||candidate.End!=ConsecrationEnd.Active
                            &&!s.Receipts.Any(x=>x.Revision==candidate.EndRevision&&authority!=null&&x.Principal==authority.Principal)) {
                            Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                        }
                    }
                    var zone=ConsecrateProofV1(s,c,receipt);
                    if(key.StartsWith("consecrate.end.",StringComparison.Ordinal)) {
                        var ending=ConsecrateEndingProofV1(s,zone);
                        if(key=="consecrate.end.status-now")Present(ExpeditionValueV1.OfConsecrationEnd(zone.End),receipt);
                        else if(ending==null)Absent();
                        else if(key=="consecrate.end.at")Present(ExpeditionValueV1.OfTime(zone.EndAt),MagicDisclosedCauseV1(ending,authority));
                        else Present(key=="consecrate.end.revision"?ExpeditionValueV1.OfInteger(ending.Revision):ExpeditionValueV1.OfIdentity(ending.Id),ending);
                        continue;
                    }
                    ExpeditionValueV1 terrain;
                    switch(key) {
                        case "consecrate.at":terrain=ExpeditionValueV1.OfTime(zone.At);break;
                        case "consecrate.center-x":terrain=ExpeditionValueV1.OfInteger(zone.X);break;
                        case "consecrate.center-y":terrain=ExpeditionValueV1.OfInteger(zone.Y);break;
                        case "consecrate.expires-at":terrain=ExpeditionValueV1.OfTime(zone.ExpiresAt);break;
                        case "consecrate.rp.before":terrain=ExpeditionValueV1.OfInteger(zone.RpBefore);break;
                        case "consecrate.rp.after":terrain=ExpeditionValueV1.OfInteger(zone.RpAfter);break;
                        case "consecrate.in-initiative":terrain=ExpeditionValueV1.OfBoolean(zone.InInitiative);break;
                        case "consecrate.epoch":terrain=ExpeditionValueV1.OfIdentity(zone.EpochId);break;
                        case "consecrate.local-start":terrain=ExpeditionValueV1.OfInteger(zone.LocalStart);break;
                        default:throw new InvalidOperationException("Unknown Consecrate field.");
                    }
                    Present(terrain,receipt);
                } catch(Exception ex) when(ex is ArgumentException||ex is InvalidOperationException||ex is OverflowException) {
                    Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);
                }
            }
            return facts;
        }
    }
}
#endif
