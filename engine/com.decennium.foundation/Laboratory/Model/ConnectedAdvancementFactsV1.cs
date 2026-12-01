#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool OwnAdvancementFactAccessV1(Snapshot s,Authority observation,Command c)
            =>OwnSettlementFactAccessV1(s,observation,c.Actor)
                &&(c.Target==ClericMilestoneDeclaration.FixedId&&s.ClericMilestone!=null
                    ||c.Target==BishopProfile.Milestone&&s.BishopEntry!=null);

        private static CommandReceipt AdvancementReceiptV1(Snapshot s,Authority authority,long revision,CommandKind kind,string actor,string milestone)
        {
            var receipt=OwnFactReceiptV1(s,authority,revision);
            if(receipt==null) {
                if(!s.Receipts.Any(x=>x.Revision==revision))throw new InvalidOperationException("Required advancement receipt is missing.");
                return null;
            }
            var c=CommandHistory.Read(receipt);
            if(c.Kind!=kind||c.Actor!=actor||c.Target!=milestone)throw new InvalidOperationException("Advancement receipt does not bind its source.");
            return receipt;
        }

        private static IReadOnlyList<ExpeditionFactV1> ProjectAdvancementAssessmentFactsV1(Snapshot s,Command c,
            Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            var facts=new List<ExpeditionFactV1>();
            foreach(string key in AdvancementFactKeysV1(c.Kind)) {
                var definition=AdvancementFactDefinitionsV1[key];
                void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>facts.Add(new ExpeditionFactV1(definition,a));
                void Present(ExpeditionValueV1 value,CommandReceipt cause=null,ExpeditionFactInstanceV1 instance=null) {
                    bool current=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation||definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation;
                    facts.Add(new ExpeditionFactV1(definition,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,value,
                        causes:current||cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)},instance:instance));
                }
                try {
                    if(conflict||!OwnPhysicalActorV1(s,observation,c.Actor)
                        ||receipt!=null&&(authority==null||receipt.Principal!=authority.Principal||receipt.Id!=c.Id||receipt.Fingerprint!=c.Fingerprint)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    if(CurrentMagicKeyV1(key)) {facts.AddRange(ProjectCurrentMagicFactV1(s,c.Actor,observation,definition));continue;}
                    if(!OwnAdvancementFactAccessV1(s,observation,c)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    bool bishop=c.Target==BishopProfile.Milestone;
                    if(key=="milestone.objective.completed-revision") {
                        long? revision=bishop?s.BishopEntry.Departure?.Complete==true?s.BishopEntry.Departure.CompletedRevision:(long?)null:s.ClericObjective?.Revision;
                        if(revision.HasValue)Present(ExpeditionValueV1.OfInteger(revision.Value));else Absent();continue;
                    }
                    bool spell=key.StartsWith("advancement.spell.",StringComparison.Ordinal),feature=key.StartsWith("advancement.feature.",StringComparison.Ordinal);
                    if(spell&&!OwnRepertoireFactAccessV1(s,observation,c.Actor)||feature&&!OwnClericFactAccessV1(s,observation,c.Actor)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                    if(receipt==null) {Absent();continue;}
                    var origin=CommandHistory.Read(receipt);
                    if(origin.Kind!=c.Kind||origin.Actor!=c.Actor||origin.Target!=c.Target)throw new InvalidOperationException("Wrong advancement command origin.");
                    var milestone=s.CharacterMilestones.SingleOrDefault(x=>x.ActorId==c.Actor&&x.MilestoneId==c.Target);
                    if(milestone==null)throw new InvalidOperationException("Committed progression has no retained milestone.");
                    long? objective=bishop?s.BishopEntry.Departure?.Complete==true?s.BishopEntry.Departure.CompletedRevision:(long?)null:s.ClericObjective?.Revision;
                    if(!objective.HasValue||objective.Value>=milestone.AwardedRevision)throw new InvalidOperationException("Milestone has no preceding selected objective proof.");
                    if(c.Kind==CommandKind.AwardCharacterMilestone) {
                        if(milestone.AwardedRevision!=receipt.Revision)throw new InvalidOperationException("Award has the wrong receipt revision.");
                        if(key=="milestone.consumed-revision") {
                            if(milestone.ConsumedRevision==0) {Absent();continue;}
                            var consume=AdvancementReceiptV1(s,authority,milestone.ConsumedRevision,CommandKind.AdvanceCharacterLevel,c.Actor,c.Target);
                            if(consume==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                            if(!s.CharacterAdvancements.Any(x=>x.ActorId==c.Actor&&x.MilestoneId==c.Target&&x.Revision==consume.Revision))
                                throw new InvalidOperationException("Consumed milestone has no matching advancement.");
                            Present(ExpeditionValueV1.OfInteger(milestone.ConsumedRevision),consume);continue;
                        }
                        Present(key=="milestone.id"?ExpeditionValueV1.OfIdentity(milestone.MilestoneId)
                            :key=="milestone.actor"?ExpeditionValueV1.OfIdentity(milestone.ActorId)
                            :key=="milestone.awarded-revision"?ExpeditionValueV1.OfInteger(milestone.AwardedRevision)
                            :key=="milestone.consumed-now"?ExpeditionValueV1.OfBoolean(milestone.ConsumedRevision>0)
                            :throw new InvalidOperationException("Unknown milestone fact."),receipt);continue;
                    }
                    // The earlier award is internal source proof, not a disclosed causal identity.
                    // Its principal does not erase the independently owned advancement outcome.
                    var award=s.Receipts.SingleOrDefault(x=>x.Revision==milestone.AwardedRevision);
                    if(award==null)throw new InvalidOperationException("Required earlier award receipt is missing.");
                    var awardCommand=CommandHistory.Read(award);
                    if(awardCommand.Kind!=CommandKind.AwardCharacterMilestone||awardCommand.Actor!=c.Actor||awardCommand.Target!=c.Target)
                        throw new InvalidOperationException("Earlier award does not bind the selected milestone.");
                    var advancement=s.CharacterAdvancements.SingleOrDefault(x=>x.ActorId==c.Actor&&x.MilestoneId==c.Target&&x.Revision==receipt.Revision);
                    if(advancement==null||milestone.ConsumedRevision!=receipt.Revision||award.Revision>=receipt.Revision
                        ||advancement.ClassName!="Cleric"||advancement.ClassLevel!=(bishop?3:2)||advancement.NewTotalLevel!=(bishop?3:2)
                        ||origin.Advancement==null||!origin.Advancement.FeatureIds.SequenceEqual(advancement.SelectedFeatureIds))
                        throw new InvalidOperationException("Advancement is not its selected atomic earned transaction.");
                    if(feature) {
                        var expected=bishop?BishopProfile.SelectedCards.ToArray():ClericSettlementProfile.SelectedCards
                            .Concat(new[]{ClericSettlementProfile.Attunement,ClericSettlementProfile.Radiance}).ToArray();
                        var acquired=s.CharacterFeatureGrants.Where(x=>x.ActorId==c.Actor&&x.GrantedRevision==advancement.Revision
                            &&x.MilestoneId==c.Target&&x.ClassName==advancement.ClassName&&x.ClassLevel==advancement.ClassLevel).ToArray();
                        if(acquired.Length!=expected.Length||expected.Any(id=>!acquired.Any(x=>x.FeatureId==id
                            &&x.Origin==(!bishop&&(id==ClericSettlementProfile.Attunement||id==ClericSettlementProfile.Radiance)
                                ?CharacterFeatureGrantOrigin.EarnedAutomaticClassFeature:CharacterFeatureGrantOrigin.SelectedCard))))
                            throw new InvalidOperationException("Required selected earned feature provenance is missing.");
                        var owned=new HashSet<string>(new ExpeditionClericView(s).OwnedCards,StringComparer.Ordinal);
                        var rows=acquired.Where(x=>owned.Contains(x.FeatureId)).OrderBy(x=>x.FeatureId,StringComparer.Ordinal).ToArray();
                        if(rows.Length==0) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        for(int i=0;i<rows.Length;i++) {
                            var row=rows[i];Present(key=="advancement.feature.id"?ExpeditionValueV1.OfIdentity(row.FeatureId)
                                :key=="advancement.feature.origin"?ExpeditionValueV1.OfCharacterFeatureGrantOrigin(row.Origin)
                                :key=="advancement.feature.class-level"?ExpeditionValueV1.OfInteger(row.ClassLevel)
                                :key=="advancement.feature.granted-revision"?ExpeditionValueV1.OfInteger(row.GrantedRevision)
                                :key=="advancement.feature.milestone"?ExpeditionValueV1.OfIdentity(row.MilestoneId)
                                :throw new InvalidOperationException("Unknown feature provenance."),receipt,
                                new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.AdvancementFeature,i,row.FeatureId));
                        }
                        continue;
                    }
                    if(spell) {
                        string selected=bishop?BishopProfile.Dispel:origin.Advancement.EarnedSpell;
                        var current=new HashSet<string>(new ExpeditionRepertoireView(s,c.Actor).KnownSpells.Select(x=>x.Id),StringComparer.Ordinal);
                        var rows=s.KnownSpells.Where(x=>current.Contains(x.SpellId)&&x.ActorId==c.Actor&&x.SpellId==selected
                            &&x.Origin==SpellAcquisitionOrigin.EarnedClassLevel&&x.ClassName==advancement.ClassName&&x.ClassLevel==advancement.ClassLevel
                            &&x.LevelOrdinal==advancement.NewTotalLevel&&x.MilestoneId==c.Target&&x.AcquiredRevision==receipt.Revision)
                            .OrderBy(x=>x.SpellId,StringComparer.Ordinal).ToArray();
                        if(rows.Length!=1)throw new InvalidOperationException("Required selected earned spell provenance is missing.");
                        for(int i=0;i<rows.Length;i++) {
                            var row=rows[i];ExpeditionValueV1 value;
                            switch(key) {
                                case "advancement.spell.id":value=ExpeditionValueV1.OfIdentity(row.SpellId);break;
                                case "advancement.spell.origin":value=ExpeditionValueV1.OfSpellAcquisitionOrigin(row.Origin);break;
                                case "advancement.spell.class-level":value=ExpeditionValueV1.OfInteger(row.ClassLevel);break;
                                case "advancement.spell.level-ordinal":value=ExpeditionValueV1.OfInteger(row.LevelOrdinal);break;
                                case "advancement.spell.acquired-revision":value=ExpeditionValueV1.OfInteger(row.AcquiredRevision);break;
                                case "advancement.spell.milestone":value=ExpeditionValueV1.OfIdentity(row.MilestoneId);break;
                                case "advancement.spell.entitlement":value=ExpeditionValueV1.OfIdentity(row.EntitlementId);break;
                                case "advancement.spell.school":value=ExpeditionValueV1.OfPublicSchoolV1(row.School);break;
                                case "advancement.spell.rank":value=ExpeditionValueV1.OfInteger(row.Rank);break;
                                case "advancement.spell.source-revision":value=ExpeditionValueV1.OfPublicSourceIdentityV1(row.SourceRevision,ExpeditionIdentityRoleV1.PublicSourceRevision);break;
                                case "advancement.spell.procedure-sha256":value=ExpeditionValueV1.OfPublicSourceIdentityV1(row.ProcedureSha256,ExpeditionIdentityRoleV1.PublicProcedureSha256);break;
                                default:throw new InvalidOperationException("Unknown earned spell fact.");
                            }
                            Present(value,receipt,new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.AdvancementSpell,i,row.SpellId));
                        }
                        continue;
                    }
                    if(key.StartsWith("advancement.hit-die.",StringComparison.Ordinal)) {
                        var die=s.CharacterHitDice.SingleOrDefault(x=>x.ActorId==c.Actor&&x.ClassName==advancement.ClassName&&x.LevelOrdinal==advancement.NewTotalLevel);
                        if(die==null)throw new InvalidOperationException("Earned advancement has no required bound Hit Die.");
                        Present(key=="advancement.hit-die.class"?ExpeditionValueV1.OfPublicClassV1(die.ClassName)
                            :key=="advancement.hit-die.level-ordinal"?ExpeditionValueV1.OfInteger(die.LevelOrdinal)
                            :key=="advancement.hit-die.size"?ExpeditionValueV1.OfInteger(die.DieSize)
                            :key=="advancement.hit-die.spent-now"?ExpeditionValueV1.OfBoolean(die.Spent)
                            :throw new InvalidOperationException("Unknown earned Hit Die fact."),receipt,
                            new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.AdvancementHitDie,0,c.Actor));continue;
                    }
                    if(key.StartsWith("advancement.path.",StringComparison.Ordinal)||key.StartsWith("advancement.conviction-capacity.",StringComparison.Ordinal)) {
                        if(bishop) {Absent();continue;}
                        var path=s.ClericInvocationPath;var capacity=s.ConvictionCapacity;
                        if(key.StartsWith("advancement.path.",StringComparison.Ordinal)) {
                            if(path==null||path.ActorId!=c.Actor||path.AcquiredRevision!=receipt.Revision||path.MilestoneId!=c.Target
                                ||path.PathId!=origin.Advancement.InvocationPath)throw new InvalidOperationException("Missing exact acquired Invocation path.");
                            Present(key=="advancement.path.id"?ExpeditionValueV1.OfIdentity(path.PathId)
                                :key=="advancement.path.acquired-revision"?ExpeditionValueV1.OfInteger(path.AcquiredRevision)
                                :ExpeditionValueV1.OfIdentity(path.MilestoneId),receipt);
                        } else {
                            if(capacity==null||capacity.ActorId!=c.Actor||capacity.PoolAcquiredRevision!=receipt.Revision||capacity.PoolMilestoneId!=c.Target)
                                throw new InvalidOperationException("Missing exact acquired Conviction capacity.");
                            Present(key=="advancement.conviction-capacity.acquired-revision"?ExpeditionValueV1.OfInteger(capacity.PoolAcquiredRevision)
                                :key=="advancement.conviction-capacity.maximum"?ExpeditionValueV1.OfInteger(capacity.Maximum)
                                :ExpeditionValueV1.OfIdentity(capacity.PoolMilestoneId),receipt);
                        }
                        continue;
                    }
                    if(key=="advancement.selected-features") {
                        facts.Add(new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.Retained,values:advancement.SelectedFeatureIds.Select(ExpeditionValueV1.OfIdentity),
                            causes:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)}));continue;
                    }
                    ExpeditionValueV1 scalar;
                    switch(key) {
                        case "advancement.milestone":scalar=ExpeditionValueV1.OfIdentity(advancement.MilestoneId);break;
                        case "advancement.class":scalar=ExpeditionValueV1.OfPublicClassV1(advancement.ClassName);break;
                        case "advancement.previous-total-level":scalar=ExpeditionValueV1.OfInteger(advancement.PreviousTotalLevel);break;
                        case "advancement.new-total-level":scalar=ExpeditionValueV1.OfInteger(advancement.NewTotalLevel);break;
                        case "advancement.class-level":scalar=ExpeditionValueV1.OfInteger(advancement.ClassLevel);break;
                        case "advancement.base-hp-gain":scalar=ExpeditionValueV1.OfInteger(advancement.BaseHpGain);break;
                        case "advancement.hp-method":scalar=ExpeditionValueV1.OfHitPointGainMethod(advancement.HitPointMethod);break;
                        case "advancement.maximum-hp.before":scalar=ExpeditionValueV1.OfInteger(advancement.MaximumHpBefore);break;
                        case "advancement.maximum-hp.after":scalar=ExpeditionValueV1.OfInteger(advancement.MaximumHpAfter);break;
                        case "advancement.current-hp.before":scalar=ExpeditionValueV1.OfInteger(advancement.CurrentHpBefore);break;
                        case "advancement.current-hp.after":scalar=ExpeditionValueV1.OfInteger(advancement.CurrentHpAfter);break;
                        default:throw new InvalidOperationException("Unknown advancement fact.");
                    }
                    Present(scalar,receipt);
                } catch(ArgumentException) {Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);}
                  catch(InvalidOperationException) {Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);}
                  catch(OverflowException) {Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);}
            }
            return Array.AsReadOnly(facts.ToArray());
        }
    }
}
#endif
