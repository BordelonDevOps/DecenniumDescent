using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation
{
    public sealed class SnapshotCodec
    {
        public const int LegacyMaxBytes = 1024 * 1024;
        public const int MaxBytes = 2 * 1024 * 1024;
        public const int ConditionMaxBytes = 6 * 1024 * 1024;
        private static int Limit(int schema) => schema >= Snapshot.ConditionSchema ? ConditionMaxBytes : schema >= Snapshot.ActorLifeSchema ? MaxBytes : LegacyMaxBytes;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private const int Magic = 0x31464444; // DDF1, little endian. Checksum detects corruption, not tampering.
        public byte[] Encode(Snapshot state)
        {
            Validation.Snapshot(state);
            return EncodeCanonical(state);
        }

#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
        // The private owning checkpoint is the only non-test caller in the gated friend assembly.
        // This compares existing validated state; it does not authenticate arbitrary input.
        internal bool MatchesValidatedPredecessor(Snapshot current, byte[] expectedCanonical)
        {
            if(current==null||expectedCanonical==null)return false;
            var actual=EncodeWithCapacityHint(current,expectedCanonical.Length);
            return actual.AsSpan().SequenceEqual(expectedCanonical);
        }
#endif

        // Scratch belongs to one continuation encode. WriteText still writes
        // the exact byte count followed by strict UTF-8, including empty text.
        private sealed class JournalWriter : BinaryWriter
        {
            internal const int ShortText=512;
            internal readonly byte[] TextBytes=new byte[Utf8.GetMaxByteCount(ShortText)];
            internal JournalWriter(Stream stream):base(stream,Utf8,true){}
        }

        private sealed class JournalReader : BinaryReader
        {
            internal readonly byte[] TextBytes=new byte[512];
            internal JournalReader(Stream stream):base(stream,Utf8,true){}
        }

        private byte[] EncodeCanonical(Snapshot state) => EncodeWithCapacityHint(state,0);

        private static bool InRevisionOrder(CommandReceipt[] receipts)
        {
            for(int i=1;i<receipts.Length;i++)
                if(receipts[i-1].Revision>receipts[i].Revision)return false;
            return true;
        }

        private byte[] EncodeWithCapacityHint(Snapshot state,long sizeHint)
        {
            byte[] payload;
            bool continuationJournal=CampfireContinuationProfile.IsSelected(state);
            // The comparison size is only a bounded initial capacity. A mismatch
            // must still be fully encoded and compared, including a larger result.
            // A fresh journal has no comparison hint. Estimate space from the
            // roster and history to avoid repeated buffer growth in longer fights.
            // No estimate sets a limit or changes how many bytes are written.
            if(continuationJournal&&sizeHint==0)
                sizeHint=2L*CombatJournalStream.SegmentBytes+320L*state.Receipts.Length;
            int capacity=continuationJournal
                ? (int)Math.Max(CombatJournalStream.SegmentBytes,Math.Min(sizeHint,8L*CombatJournalStream.SegmentBytes))
                : 0;
            using (var stream = new MemoryStream(capacity))
            using (var writer = continuationJournal ? new JournalWriter(stream) : new BinaryWriter(stream, Utf8, true))
            {
                writer.Write(Magic); writer.Write(state.WireSchemaVersion);
                WriteText(writer, state.ContentFingerprint); WriteText(writer, RandomV1.Algorithm);
                writer.Write(state.TestOnly); writer.Write(state.Revision); writer.Write(state.Clock); writer.Write(state.RandomState);
                writer.Write(state.Actors.Length);
                foreach (var a in state.Actors.OrderBy(x => x.Id, StringComparer.Ordinal))
                { WriteText(writer, a.Id); writer.Write(a.X); writer.Write(a.Y); writer.Write(a.Tokens); }
                writer.Write(state.Objects.Length);
                foreach (var o in state.Objects.OrderBy(x => x.Id, StringComparer.Ordinal))
                { WriteText(writer, o.Id); writer.Write(o.X); writer.Write(o.Y); writer.Write(o.Opened); }
                writer.Write(state.Receipts.Length);
                // Normal journal append and restore already produce this stable
                // order. Preserve the canonical sort for any out-of-order input.
                var receipts=continuationJournal&&InRevisionOrder(state.Receipts)
                    ? (System.Collections.Generic.IEnumerable<CommandReceipt>)state.Receipts
                    : state.Receipts.OrderBy(x => x.Revision);
                foreach (var r in receipts)
                { WriteText(writer, r.Principal); WriteText(writer, r.Id); WriteText(writer, r.Fingerprint); writer.Write(r.Revision); }
                if (state.SchemaVersion >= Snapshot.WorkSchema)
                {
                    writer.Write(state.RuleClock.Numerator); writer.Write(state.RuleClock.Denominator);
                    WriteText(writer, DiceStream.MappingVersion);
                    byte[] work = new WorkLedgerCodec().Encode(state.Work,state.SchemaVersion>=Snapshot.InventorySchema?2:1);
                    writer.Write(work.Length); writer.Write(work);
                }
                if (state.SchemaVersion >= Snapshot.CropSchema) CropRecordCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.InventorySchema) InventoryRecordCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.VesselSchema) WaterVesselCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.MovableVesselSchema) VesselHandlingCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.EncounterSchema) FixedEncounterCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.ActorLifeSchema) ActorLifeCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.ClubAttackSchema) ClubAttackCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.PostureSchema) ActorMovementCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.TacticalMovementSchema) TacticalMovementCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.ConditionSchema) {
                    writer.Write(state.Conditions.Length);
                    foreach (var journal in state.Conditions.OrderBy(x => x.Target, StringComparer.Ordinal)) {
                        byte[] component = new ConditionJournalCodec().Encode(journal,state); writer.Write(component.Length); writer.Write(component);
                    }
                }
                if (state.SchemaVersion >= Snapshot.SharedWorldSchema) {
                    writer.Write(state.ClosedEncounters.Length);
                    foreach (var closed in state.ClosedEncounters.OrderBy(x => x.Encounter.StartRevisions[0])) {
                        FixedEncounterCodec.WriteRecord(writer, closed.Encounter, state.SchemaVersion >= Snapshot.CalendarCombatSchema); writer.Write(closed.ClosedRevision);
                        writer.Write(closed.ClosedAt.Numerator); writer.Write(closed.ClosedAt.Denominator); WriteText(writer, closed.Reason);
                    }
                    WorldScheduleCodec.Write(writer, state);
                }
                if (state.SchemaVersion >= Snapshot.FormulaWorkSchema) FormulaWorkCodec.Write(writer, state);
                if (state.SchemaVersion >= Snapshot.CraftingConsequenceSchema) CraftingConsequenceCodec.Write(writer, state);
                if (state.SchemaVersion >= Snapshot.RepairWorkSchema) RepairWorkCodec.Write(writer, state);
                if (state.SchemaVersion >= Snapshot.ManufacturingSchema) ManufacturingCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.SupplyCacheSchema) SupplyCacheCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.PortableEquipmentSchema) PortableEquipmentCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.CharacterAdvancementSchema) CharacterAdvancementCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.RepeatingCrossbowSchema) RangedCombatCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.PeriodicRiderSchema) PeriodicRiderCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.OverwatchSchema) OverwatchCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.OverwatchExecutionSchema) OverwatchExecutionCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.SoldierInitialBuildSchema) CharacterAdvancementCodec.WriteInitialBuild(writer,state);
                if (state.SchemaVersion >= Snapshot.SoldierTacticalTechniquesSchema) SoldierTacticalFeatureCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.FishingTrapLegacySchema) FishingTrapCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.ExpeditionAssignmentSchema) ExpeditionAssignmentCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.OffCalendarActivitySchema) WorldActivityCodec.Write(writer, state);
                if (state.SchemaVersion >= Snapshot.HarvestSchema) HarvestCodec.Write(writer, state, state.SchemaVersion);
                if (state.SchemaVersion >= Snapshot.MiningSchema) MiningCodec.Write(writer, state);
                if (state.SchemaVersion >= Snapshot.ProspectingSchema) ProspectingCodec.Write(writer, state);
                if (state.SchemaVersion >= Snapshot.MiningAssaySchema) MiningAssayCodec.Write(writer, state);
                if (state.SchemaVersion >= Snapshot.DestructiveMiningAssaySchema) DestructiveMiningAssayCodec.Write(writer, state);
                if (state.SchemaVersion >= Snapshot.MineralPreparationSchema) MineralPreparationCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.MiningToolCandidateSchema) MiningToolCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.OrdinaryReceptacleSchema) OrdinaryReceptacleCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.ObservationSchema) ObservationCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.ExpeditionRouteSchema) ExpeditionRouteTravelCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.RouteObservationSchema) ExpeditionRouteSpatialCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.RouteMappingSchema) ExpeditionRouteMappingCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.HuntingTrapSchema) HuntingTrapCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.BuriedCacheSchema) CacheExcavationCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.ReadyActionSchema) ReadyActionCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.RouteMappingWorkSchema) ExpeditionRouteMappingWorkCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.RouteReconnaissanceSchema) ExpeditionRouteReconnaissanceCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.DailyProvisioningSchema) ExpeditionProvisioningCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.ExpeditionPressureSchema) ExpeditionPressureCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.ExpeditionCampUseSchema) ExpeditionCampCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.TemporaryCampConstructionSchema) TemporaryCampConstructionCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.PortableStorageSchema) PortableEquipmentCodec.WriteStorageProfiles(writer,state);
                if (state.SchemaVersion >= Snapshot.Recipe347Schema) Recipe347Codec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.HarvestPreservationSchema) HarvestRequirementWorkCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.HarvestPreservationTreatmentSchema) HarvestPreservationTreatmentCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.HarvestPreservationExposureSchema) HarvestPreservationEvidenceCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.HavenAppraisalSchema) HavenAppraisalCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.HavenSaleSchema) HavenSaleCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.HavenMealSchema) HavenMealPurchaseCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.ExpeditionBillSchema) ExpeditionBillCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.ExpeditionEpisodeCloseSchema) ExpeditionEpisodeCloseCodec.Write(writer,state.ExpeditionEpisodeClose);
                if (state.SchemaVersion >= Snapshot.NextCharterPlanSchema) NextCharterPlanCodec.Write(writer,state);
                if (state.SchemaVersion >= Snapshot.NextCharterAgreementSchema) NextCharterAgreementCodec.Write(writer,state.NextCharterAgreement);
                if (state.SchemaVersion >= Snapshot.CharterAttemptSchema) CharterAttemptCodec.Write(writer,state.CharterAttempt);
                if (state.SchemaVersion >= Snapshot.LaterEncounterSchema) LaterEncounterCodec.Write(writer,state.LaterEncounter);
                if (state.SchemaVersion >= Snapshot.ReinforcementSchema) ReinforcementCodec.Write(writer,state.Reinforcement);
                if (state.SchemaVersion >= Snapshot.RetreatSchema) RetreatCodec.Write(writer,state.Retreat);
                if (state.SchemaVersion >= Snapshot.ReengagementSchema) ReengagementCodec.Write(writer, state.Reengagement);
                if (state.SchemaVersion == Snapshot.SurpriseEntrySchema) SurpriseEntryCodec.Write(writer, state.SurpriseEntry);
                if (state.ExplorationSearch != null) ExplorationSearchCodec.Write(writer, state.ExplorationSearch);
                if (state.ExplorationHide != null) ExplorationHideCodec.Write(writer, state.ExplorationHide);
                if (state.BloodSpecimen != null) ConnectedBloodSpecimenCodec.Write(writer, state.BloodSpecimen);
                if (state.ConnectedBatch != null) ConnectedRecipe4BatchCodec.Write(writer, state.ConnectedBatch);
                if (state.ConnectedCarriedVial)
                    writer.Write(state.ConnectedCompanionStabilization ? ConnectedVialRules.StabilizationMarker
                        : state.ConnectedCompanionDose ? ConnectedVialRules.CompanionMarker
                        : state.ConnectedTacticalVial ? ConnectedVialRules.TacticalMarker
                        : state.ConnectedStowedVial ? ConnectedVialRules.StowMarker : ConnectedVialRules.Marker);
                if (state.ConnectedCompanionStabilization) CompanionStabilizationCodec.Write(writer, state.CompanionStabilizations);
                if (state.ConnectedWoundTreatment) {
                    writer.Write(WoundTreatmentStation.Marker);
                    WoundTreatmentCodec.Write(writer, state.WoundTreatments);
                }
                if (state.ConnectedConsumeDecay) {
                    writer.Write(ConsumeDecaySite.Marker);
                    ConsumeDecayCodec.Write(writer, state.ConsumeDecay);
                }
                if (state.ConnectedShortRest) {
                    writer.Write(ShortRestBerth.Marker);
                    ShortRestCodec.Write(writer, state.ShortRests);
                }
                if (state.ConnectedFleshWarden) {
                    writer.Write(FleshWardenProfile.Marker);
                    FleshWardenCodec.Write(writer, state.FleshWarden);
                }
                if (state.ConnectedClericRp) {
                    writer.Write(ClericRpProfile.Marker);
                    ResonanceCodec.Write(writer, state);
                }
                if (state.ConnectedClericRepertoire) {
                    writer.Write(ClericRepertoireProfile.Marker);
                    SpellRepertoireCodec.Write(writer, state);
                }
                if (state.ConnectedFrightened) {
                    writer.Write(FrightenedProfile.Marker);
                    FrightenedCodec.Write(writer, state);
                }
                if (state.ConnectedClericSettlement) {
                    writer.Write(ClericSettlementProfile.Marker);
                    ClericSettlementCodec.Write(writer, state);
                }
                if (state.ConnectedClericCasting) {
                    writer.Write(SpellCastingProfile.Marker);
                    SpellCastingCodec.Write(writer, state);
                }
                if (state.ConnectedClericLongRest) {
                    writer.Write(ClericLongRestProfile.Marker);
                    ClericLongRestCodec.Write(writer, state);
                }
                if (state.PostRecoveryEncounter != null) {
                    writer.Write(PostRecoveryProfile.Marker);
                    PostRecoveryEncounterCodec.Write(writer, state.PostRecoveryEncounter);
                }
                if (state.BishopEntry != null) {
                    writer.Write(BishopProfile.Marker);
                    BishopEntryCodec.Write(writer,state.BishopEntry);
                }
                if (state.DeclaredGeometry != null) {
                    writer.Write(DeclaredGeometryProfile.Marker);
                    DeclaredGeometryCodec.Write(writer, state.DeclaredGeometry);
                }
                if (state.FerryWraith != null) {
                    writer.Write(FerryWraithProfile.Marker);
                    FerryWraithCodec.Write(writer,state);
                }
                if (state.Consecration != null) {
                    writer.Write(ConsecrationProfile.Marker);
                    ConsecrationCodec.Write(writer,state.Consecration);
                }
                if (state.OrdinaryMagic != null) {
                    writer.Write(OrdinaryMagicProfile.Marker);
                    OrdinaryMagicCodec.Write(writer,state.OrdinaryMagic);
                }
                if (state.CampfireGenesis != null) {
                    writer.Write(CampfireGenesisProfile.Marker);
                    CampfireGenesisCodec.Write(writer,state);
                }
                if(CampfireMeleeProfile.IsSelected(state)) {
                    writer.Write(CampfireMeleeProfile.Marker);SourceMeleeCodec.Write(writer,state);
                }
                if(CampfireHealingProfile.IsSelected(state)) {
                    writer.Write(CampfireHealingProfile.Marker);SourceHealingCodec.Write(writer,state);
                }
                if(CampfireConsecrationProfile.IsSelected(state)) {
                    writer.Write(CampfireConsecrationProfile.Marker);SourceConsecrationCodec.Write(writer,state);
                }
                if(CampfireInvocationProfile.IsSelected(state)) {
                    writer.Write(CampfireInvocationProfile.Marker);SourceInvocationCodec.Write(writer,state);
                }
                if(CampfireLayOnHandsProfile.IsSelected(state)) {
                    writer.Write(CampfireLayOnHandsProfile.Marker);SourceLayOnHandsCodec.Write(writer,state);
                }
                if(CampfireSmiteProfile.IsSelected(state)) {
                    writer.Write(CampfireSmiteProfile.Marker);SourceSmiteCodec.Write(writer,state);
                }
                if(CampfireBlessingProfile.IsSelected(state)) {
                    writer.Write(CampfireBlessingProfile.Marker);SourceBlessingCodec.Write(writer,state);
                }
                if(CampfirePoisonProfile.IsSelected(state)) {
                    writer.Write(CampfirePoisonProfile.Marker);SourcePoisonCodec.Write(writer,state);
                }
                if(CampfireOverwatchProfile.IsSelected(state))writer.Write(CampfireOverwatchProfile.Marker);
                if(CampfireTechniquesProfile.IsSelected(state))writer.Write(CampfireTechniquesProfile.Marker);
                if(CampfireRepositionProfile.IsSelected(state))writer.Write(CampfireRepositionProfile.Marker);
                if(CampfireHazardProfile.IsSelected(state)){writer.Write(CampfireHazardProfile.Marker);SourceCampfireHazardCodec.Write(writer,state);}
                if(CampfireDivineSmiteProfile.IsSelected(state)){writer.Write(CampfireDivineSmiteProfile.Marker);SourceDivineSmiteCodec.Write(writer,state);}
                if(CampfireApproachProfile.IsSelected(state)){writer.Write(CampfireApproachProfile.Marker);SourceApproachCodec.Write(writer,state);}
                if(CampfireCompletionProfile.IsSelected(state))writer.Write(CampfireCompletionProfile.Marker);
                if (CampfireFeintProfile.IsSelected(state)) SourceFeintCodec.Write(writer, state);
                if (CampfireGuardianProfile.IsSelected(state)) SourceGuardianCodec.Write(writer, state);
                if (CampfireProtectiveProfile.IsSelected(state)) SourceProtectiveCodec.Write(writer, state);
                if (CampfireCommanderProfile.IsSelected(state)) WriteAssessmentContexts(writer,state);
                if (CampfireChantProfile.IsSelected(state)) {
                    var chant=state.SourceChant;
                    writer.Write(CampfireChantProfile.Marker);
                    writer.Write(chant.Active); writer.Write(chant.Pulse); writer.Write(chant.LastTurn);
                    writer.Write(chant.SaveRevision); writer.Write(chant.SaveDamage);
                    writer.Write(chant.SaveRoll); writer.Write(chant.SaveModifier);
                    writer.Write(chant.SaveDc); writer.Write(chant.SavePassed);
                }
                if(CampfireWardProfile.IsSelected(state)){
                    var w=state.SourceWard;
                    writer.Write((byte)0xde);
                    WriteText(writer,w.WardTarget);WriteText(writer,w.ShieldTarget);WriteText(writer,w.SanctuaryTarget);
                    WriteText(writer,w.PendingAttacker);WriteText(writer,w.PendingTarget);WriteText(writer,w.SaveActor);
                    writer.Write(w.WardRevision);writer.Write(w.ShieldRevision);writer.Write(w.SanctuaryRevision);writer.Write(w.PendingRevision);
                    writer.Write(w.SaveRevision);writer.Write(w.SaveDamage);writer.Write(w.SanctuaryDc);writer.Write(w.StableD4);
                    writer.Write(w.SaveRoll);writer.Write(w.SaveModifier);writer.Write(w.SaveDc);
                    writer.Write(w.MagicThisTurn);writer.Write(w.ShieldPending);writer.Write(w.SavePassed);
                    writer.Write(w.SanctuaryUntil.Numerator);writer.Write(w.SanctuaryUntil.Denominator);
                    writer.Write(w.Strain.Dissonance);WriteText(writer,w.Strain.LastSpellId);
                    writer.Write(w.Strain.Refrain);writer.Write(w.Strain.LastCastRevision);
                    writer.Write(w.RpPaid);foreach(long revision in w.Paid)writer.Write(revision);
                    writer.Write(w.Intervals.Count);
                    foreach(var key in w.Intervals.Keys.OrderBy(x=>x,StringComparer.Ordinal)){
                        WriteText(writer,key);writer.Write(w.Intervals[key]);writer.Write(w.Blocked.Contains(key));
                    }
                }
                if(CampfireMedicProfile.IsSelected(state)){
                    writer.Write(CampfireMedicProfile.Marker);
                    writer.Write(state.SourceTrauma.Length);
                    foreach(var use in state.SourceTrauma){
                        WriteText(writer,use.CommandId);writer.Write(use.Revision);WriteText(writer,use.TargetId);
                        writer.Write(use.RandomBefore);writer.Write(use.RandomAfter);
                        writer.Write(use.StableD4);writer.Write(use.ActualGain);
                    }
                }
                if(CampfireBulwarkProfile.IsSelected(state)){
                    writer.Write(CampfireBulwarkProfile.Marker);
                    var guard=state.SourceGuard;
                    writer.Write(guard!=null);
                    if(guard!=null){
                        writer.Write(guard.Revision);writer.Write(guard.TurnOrdinal);
                        writer.Write(guard.SpentRevision);writer.Write(guard.CancelledRevision);
                    }
                }
                writer.Flush();
                if(continuationJournal)return CombatJournalStream.Pack(stream.GetBuffer(),checked((int)stream.Length));
                payload = stream.ToArray();
            }
            if (payload.Length + 32 > Limit(state.WireSchemaVersion)) throw new InvalidDataException("Save exceeds schema size limit.");
            using (var hash = SHA256.Create()) return payload.Concat(hash.ComputeHash(payload)).ToArray();
        }
        public Snapshot Decode(byte[] data)
        {
            if (data == null) throw new InvalidDataException("Invalid save length.");
            using (var input = new MemoryStream(data, false))
                if (CombatJournalStream.HasMarker(input)) return ReadContinuation(input,data);
            if (data.Length < 40 || data.Length > ConditionMaxBytes) throw new InvalidDataException("Invalid save length.");
            int length = data.Length - 32;
            using (var hash = SHA256.Create())
                if (!hash.ComputeHash(data, 0, length).SequenceEqual(data.Skip(length))) throw new InvalidDataException("Save checksum mismatch.");
            using (var stream = new MemoryStream(data, 0, length, false))
                return DecodePayload(stream, false);
        }

        internal Snapshot DecodeContinuation(Stream source) => ReadContinuation(source,null);

        private Snapshot ReadContinuation(Stream source,byte[] original)
        {
            Snapshot state;
            long decodedLength;
            using (var pages = new CombatJournalStream(source)) {
                state = DecodePayload(pages, true);
                decodedLength = pages.Length;
            }
            // Readers may normalize rationals and collections. Even a correctly
            // framed journal must have exactly the bytes the writer would emit.
            var canonical = EncodeWithCapacityHint(state,decodedLength);
            if (source.Length != canonical.Length)
                throw new InvalidDataException("Noncanonical continuation length.");
            // Decode(byte[]) already owns the exact range read by its private
            // MemoryStream. Compare all bytes directly after full reconstruction.
            if(original!=null){
                if(!original.AsSpan().SequenceEqual(canonical))
                    throw new InvalidDataException("Noncanonical continuation.");
                return state;
            }
            source.Position = 0;
            var buffer = new byte[CombatJournalStream.SegmentBytes];
            for (int offset = 0; offset < canonical.Length; ) {
                int count = source.Read(buffer, 0, Math.Min(buffer.Length, canonical.Length - offset));
                if (count == 0) throw new InvalidDataException("Incomplete continuation.");
                if(!buffer.AsSpan(0,count).SequenceEqual(canonical.AsSpan(offset,count)))
                    throw new InvalidDataException("Noncanonical continuation.");
                offset += count;
            }
            return state;
        }

        private Snapshot DecodePayload(Stream stream, bool journal)
        {
            long length = stream.Length;
            try
            {
                using (var reader = journal ? new JournalReader(stream) : new BinaryReader(stream, Utf8, true))
                {
                    if (reader.ReadInt32() != Magic) throw new InvalidDataException("Unsupported save format.");
                    int wireSchema = reader.ReadInt32();
                    bool bishopEnvelope = wireSchema == Snapshot.BishopEntrySchema || wireSchema == Snapshot.DeclaredGeometrySchema || wireSchema == Snapshot.FerryWraithSchema || (wireSchema == Snapshot.ConsecrationSchema || wireSchema == Snapshot.OrdinaryMagicSchema);
                    // The selected ordinary observation extensions use the schema51 feature payload.
                    int schema = wireSchema switch {
                        Snapshot.ExplorationSearchSchema => Snapshot.ObservationSchema,
                        Snapshot.ExplorationHideSchema => Snapshot.ObservationSchema,
                        Snapshot.ConnectedExplorationObservationSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedBloodSpecimenSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedRecipe4BatchSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedCarriedVialSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedStowedVialSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedTacticalVialSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedCompanionDoseSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedCompanionStabilizationSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedWoundTreatmentSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedConsumeDecaySchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedShortRestSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedFleshWardenSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedClericRpSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedClericRepertoireSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedFrightenedSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedClericSettlementSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedClericCastingSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConnectedClericLongRestSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.PostRecoveryEncounterSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.BishopEntrySchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.DeclaredGeometrySchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.FerryWraithSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.ConsecrationSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.OrdinaryMagicSchema => Snapshot.SurpriseEntrySchema,
                        Snapshot.CampfireGenesisSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireMeleeSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireHealingSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireConsecrationSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireInvocationSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireLayOnHandsSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireSmiteSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireBlessingSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfirePoisonSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireOverwatchSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireTechniquesSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireRepositionSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireHazardSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireDivineSmiteSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireApproachSchema => Snapshot.SharedCharacterAdvancementSchema,
                        Snapshot.CampfireCompletionSchema => Snapshot.SharedCharacterAdvancementSchema,
                        _ => wireSchema
                    };
                    if (!journal && length + 32 > Limit(wireSchema)) throw new InvalidDataException("Save exceeds schema size limit.");
                    if (schema != Snapshot.ExpeditionPressureSchema && schema != Snapshot.ExpeditionPressureLifecycleSchema && schema != Snapshot.ExpeditionCampUseSchema && schema != Snapshot.TemporaryCampConstructionSchema && schema != Snapshot.PortableStorageSchema && schema != Snapshot.Recipe347Schema && schema != Snapshot.PortableCountedLotSchema && schema != Snapshot.HarvestPreservationSchema && schema != Snapshot.HarvestPreservationTreatmentSchema && schema != Snapshot.HarvestPreservationExposureSchema && schema != Snapshot.HavenCareSchema && schema != Snapshot.MoraleRestSchema && schema != Snapshot.ExpeditionStrainRecoverySchema && schema != Snapshot.RestDebtSchema && schema != Snapshot.DailyProvisioningSchema && schema != Snapshot.RouteReconnaissanceSchema && schema != Snapshot.RouteMappingWorkSchema && schema != Snapshot.ReadyActionSchema && schema != Snapshot.HuntingTrapSchema && schema != Snapshot.DodgeSchema && schema != Snapshot.RouteMappingSchema && schema != Snapshot.RouteObservationSchema && schema != Snapshot.ExpeditionRouteSchema && schema != Snapshot.ObservationSchema && schema != Snapshot.OrdinaryReceptacleSchema && schema != Snapshot.MiningToolCandidateSchema && schema != Snapshot.MineralPreparationSchema && schema != Snapshot.MiningExpeditionAssignmentSchema && schema != Snapshot.DestructiveMiningAssaySchema && schema != Snapshot.MiningAssaySchema && schema != Snapshot.ProspectingSchema && schema != Snapshot.Schema && schema != Snapshot.WorkSchema && schema != Snapshot.CropSchema && schema != Snapshot.InventorySchema && schema != Snapshot.VesselSchema && schema != Snapshot.MovableVesselSchema && schema != Snapshot.EncounterSchema && schema != Snapshot.ActorLifeSchema && schema != Snapshot.ClubAttackSchema && schema != Snapshot.PostureSchema && schema != Snapshot.TacticalMovementSchema && schema != Snapshot.ConditionSchema && schema != Snapshot.SharedWorldSchema && schema != Snapshot.CalendarCombatSchema && schema != Snapshot.FormulaWorkSchema && schema != Snapshot.CraftingConsequenceSchema && schema != Snapshot.RepairWorkSchema && schema != Snapshot.ManufacturingSchema && schema != Snapshot.SupplyCacheSchema && schema != Snapshot.PortableEquipmentSchema && schema != Snapshot.CharacterAdvancementSchema && schema != Snapshot.RepeatingCrossbowSchema && schema != Snapshot.PeriodicRiderSchema && schema != Snapshot.SharedBonusActionSchema && schema != Snapshot.OverwatchSchema && schema != Snapshot.OverwatchExecutionSchema && schema != Snapshot.SoldierInitialLoadoutSchema && schema != Snapshot.SoldierInitialBuildSchema && schema != Snapshot.SoldierTacticalTechniquesSchema && schema != Snapshot.CharacterAdvancementHistorySchema && schema != Snapshot.TacticalAssessmentSchema && schema != Snapshot.CommandStepSchema && schema != Snapshot.SuppressionFireSchema && schema != Snapshot.DefensiveFormationSchema && schema != Snapshot.FishingTrapLegacySchema && schema != Snapshot.FishingTrapBaitSchema && schema != Snapshot.FishingTrapSchema && schema != Snapshot.FishingStockSchema && schema != Snapshot.ExpeditionAssignmentSchema && schema != Snapshot.OffCalendarActivitySchema && schema != Snapshot.HarvestSchema && schema != Snapshot.HarvestManifestSchema && schema != Snapshot.MiningSchema && schema != Snapshot.BuriedCacheSchema && schema != Snapshot.SharedCharacterAdvancementSchema && schema != Snapshot.MiningAssistantSchema && schema != Snapshot.HavenAppraisalSchema && schema != Snapshot.HavenSaleSchema && schema != Snapshot.HavenMealSchema && schema != Snapshot.ExpeditionBillSchema && schema != Snapshot.ExpeditionEpisodeCloseSchema && schema != Snapshot.NextCharterPlanSchema && schema != Snapshot.NextCharterAgreementSchema && schema != Snapshot.CharterAttemptSchema && schema != Snapshot.LaterEncounterSchema && schema != Snapshot.ReinforcementSchema && schema != Snapshot.RetreatSchema && schema != Snapshot.ReengagementSchema && schema != Snapshot.SurpriseEntrySchema)
                        throw new InvalidDataException("Unsupported save schema.");
                    string fingerprint = ReadText(reader);
                    if (ReadText(reader) != RandomV1.Algorithm) throw new InvalidDataException("Unsupported RNG version.");
                    var s = new Snapshot { SchemaVersion = schema, ContentFingerprint = fingerprint, TestOnly = ReadBool(reader), Revision = reader.ReadInt64(),
                        Clock = reader.ReadInt64(), RandomState = reader.ReadUInt32() };
                    bool approachEnvelope = wireSchema == Snapshot.CampfireApproachSchema || wireSchema == Snapshot.CampfireCompletionSchema;
                    if (journal != CampfireContinuationProfile.IsHeader(s) || journal && wireSchema != Snapshot.CampfireCompletionSchema)
                        throw new InvalidDataException("Mismatched continuation envelope.");
                    var capacity = CombatHistoryCapacity.ForRead(wireSchema, s);
                    if (CampfireCompletionProfile.SelectedFingerprint(fingerprint) != (wireSchema == Snapshot.CampfireCompletionSchema))
                        throw new InvalidDataException("Invalid completion profile envelope.");
                    s.Actors = new ActorState[ReadCount(reader, 64)];
                    for (int i = 0; i < s.Actors.Length; i++) s.Actors[i] = new ActorState {
                        Id = ReadText(reader), X = reader.ReadInt32(), Y = reader.ReadInt32(), Tokens = reader.ReadInt32() };
                    s.Objects = new ObjectState[ReadCount(reader, 64)];
                    for (int i = 0; i < s.Objects.Length; i++) s.Objects[i] = new ObjectState {
                        Id = ReadText(reader), X = reader.ReadInt32(), Y = reader.ReadInt32(), Opened = ReadBool(reader) };
                    s.Receipts = new CommandReceipt[ReadHistoryCount(reader, s, Validation.MaxReceipts, 20)];
                    for (int i = 0; i < s.Receipts.Length; i++) s.Receipts[i] = new CommandReceipt {
                        Principal = ReadText(reader), Id = ReadText(reader), Fingerprint = ReadText(reader), Revision = reader.ReadInt64() };
                    if (journal)
                        for (int i = 0; i < s.Receipts.Length; i++)
                            if (s.Receipts[i].Revision != i + 1L)
                                throw new InvalidDataException("Noncanonical continuation receipt order.");
                    if (schema >= Snapshot.WorkSchema)
                    {
                        s.RuleClock = new RuleTime(reader.ReadInt64(), reader.ReadInt64());
                        if (ReadText(reader) != DiceStream.MappingVersion) throw new InvalidDataException("Unsupported dice mapping.");
                        int workLength = ReadCount(reader, WorkLedgerCodec.MaxBytes);
                        byte[] work = reader.ReadBytes(workLength);
                        if (work.Length != workLength) throw new EndOfStreamException();
                        s.Work = new WorkLedgerCodec().Decode(work,schema>=Snapshot.InventorySchema?2:1);
                    }
                    if (schema >= Snapshot.CropSchema) CropRecordCodec.Read(reader,s);
                    if (schema >= Snapshot.InventorySchema) InventoryRecordCodec.Read(reader,s);
                    if (schema >= Snapshot.VesselSchema) WaterVesselCodec.Read(reader,s);
                    if (schema >= Snapshot.MovableVesselSchema) VesselHandlingCodec.Read(reader,s);
                    if (schema >= Snapshot.EncounterSchema) FixedEncounterCodec.Read(reader,s,capacity);
                    if (schema >= Snapshot.ActorLifeSchema) ActorLifeCodec.Read(reader,s);
                    if (schema >= Snapshot.ClubAttackSchema) ClubAttackCodec.Read(reader,s,capacity);
                    if (schema >= Snapshot.PostureSchema) ActorMovementCodec.Read(reader,s);
                    if (schema >= Snapshot.TacticalMovementSchema) TacticalMovementCodec.Read(reader,s,capacity);
                    if (schema >= Snapshot.ConditionSchema) {
                        s.Conditions = new ConditionJournal[ReadCount(reader, Snapshot.MaxActors)];
                        for (int i = 0; i < s.Conditions.Length; i++) {
                            int count = ReadHistoryCount(reader, s, ConditionJournalCodec.MaxBytes, 1); byte[] component = reader.ReadBytes(count);
                            if (component.Length != count) throw new EndOfStreamException();
                            s.Conditions[i] = new ConditionJournalCodec().Decode(component,s);
                        }
                    }
                    if (schema >= Snapshot.SharedWorldSchema) {
                        s.ClosedEncounters = new ClosedEncounterRecord[ReadCount(reader, EncounterHistory.MaxClosedEncounters)];
                        for (int i = 0; i < s.ClosedEncounters.Length; i++)
                            s.ClosedEncounters[i] = new ClosedEncounterRecord(FixedEncounterCodec.ReadRecord(reader, schema >= Snapshot.CalendarCombatSchema, capacity), reader.ReadInt64(),
                                new RuleTime(reader.ReadInt64(), reader.ReadInt64()), ReadText(reader));
                        WorldScheduleCodec.Read(reader, s);
                    }
                    if (schema >= Snapshot.FormulaWorkSchema) FormulaWorkCodec.Read(reader, s);
                    if (schema >= Snapshot.CraftingConsequenceSchema) CraftingConsequenceCodec.Read(reader, s);
                    if (schema >= Snapshot.RepairWorkSchema) RepairWorkCodec.Read(reader, s);
                    if(schema >= Snapshot.ManufacturingSchema)ManufacturingCodec.Read(reader,s);
                    if(schema >= Snapshot.SupplyCacheSchema)SupplyCacheCodec.Read(reader,s);
                    if(schema >= Snapshot.PortableEquipmentSchema)PortableEquipmentCodec.Read(reader,s);
                    if(schema >= Snapshot.CharacterAdvancementSchema)CharacterAdvancementCodec.Read(reader,s);
                    if(schema >= Snapshot.RepeatingCrossbowSchema)RangedCombatCodec.Read(reader,s);
                    if(schema >= Snapshot.PeriodicRiderSchema)PeriodicRiderCodec.Read(reader,s);
                    if(schema >= Snapshot.OverwatchSchema)OverwatchCodec.Read(reader,s);
                    if(schema >= Snapshot.OverwatchExecutionSchema)OverwatchExecutionCodec.Read(reader,s);
                    if(schema >= Snapshot.SoldierInitialBuildSchema)CharacterAdvancementCodec.ReadInitialBuild(reader,s);
                    if(schema >= Snapshot.SoldierTacticalTechniquesSchema)SoldierTacticalFeatureCodec.Read(reader,s);
                    if(schema >= Snapshot.FishingTrapLegacySchema)FishingTrapCodec.Read(reader,s,schema);
                    if(schema >= Snapshot.ExpeditionAssignmentSchema)ExpeditionAssignmentCodec.Read(reader,s);
                    if(schema >= Snapshot.OffCalendarActivitySchema)WorldActivityCodec.Read(reader,s);
                    if(schema >= Snapshot.HarvestSchema)HarvestCodec.Read(reader,s,schema);
                    if(schema >= Snapshot.MiningSchema)MiningCodec.Read(reader,s);
                    if(schema >= Snapshot.ProspectingSchema)ProspectingCodec.Read(reader,s);
                    if(schema >= Snapshot.MiningAssaySchema)MiningAssayCodec.Read(reader,s);
                    if(schema >= Snapshot.DestructiveMiningAssaySchema)DestructiveMiningAssayCodec.Read(reader,s);
                    if(schema >= Snapshot.MineralPreparationSchema)MineralPreparationCodec.Read(reader,s);
                    if(schema >= Snapshot.MiningToolCandidateSchema)MiningToolCodec.Read(reader,s);
                    if(schema >= Snapshot.OrdinaryReceptacleSchema)OrdinaryReceptacleCodec.Read(reader,s);
                    if(schema >= Snapshot.ObservationSchema)ObservationCodec.Read(reader,s);
                    if(schema >= Snapshot.ExpeditionRouteSchema)ExpeditionRouteTravelCodec.Read(reader,s);
                    if(schema >= Snapshot.RouteObservationSchema)ExpeditionRouteSpatialCodec.Read(reader,s);
                    if(schema >= Snapshot.RouteMappingSchema)ExpeditionRouteMappingCodec.Read(reader,s);
                    if(schema >= Snapshot.HuntingTrapSchema)HuntingTrapCodec.Read(reader,s);
                    if(schema >= Snapshot.BuriedCacheSchema)CacheExcavationCodec.Read(reader,s);
                    if(schema >= Snapshot.ReadyActionSchema)ReadyActionCodec.Read(reader,s);
                    if(schema >= Snapshot.RouteMappingWorkSchema)ExpeditionRouteMappingWorkCodec.Read(reader,s);
                    if(schema >= Snapshot.RouteReconnaissanceSchema)ExpeditionRouteReconnaissanceCodec.Read(reader,s);
                    if(schema >= Snapshot.DailyProvisioningSchema)ExpeditionProvisioningCodec.Read(reader,s,wireSchema == Snapshot.ConnectedClericLongRestSchema || (wireSchema == Snapshot.PostRecoveryEncounterSchema || bishopEnvelope));
                    if(schema >= Snapshot.ExpeditionPressureSchema)ExpeditionPressureCodec.Read(reader,s);
                    if(schema >= Snapshot.ExpeditionCampUseSchema)ExpeditionCampCodec.Read(reader,s);
                    if(schema >= Snapshot.TemporaryCampConstructionSchema)TemporaryCampConstructionCodec.Read(reader,s);
                    if(schema >= Snapshot.PortableStorageSchema)PortableEquipmentCodec.ReadStorageProfiles(reader,s);
                    if(schema >= Snapshot.Recipe347Schema)Recipe347Codec.Read(reader,s);
                    if(schema >= Snapshot.HarvestPreservationSchema)HarvestRequirementWorkCodec.Read(reader,s);
                    if(schema >= Snapshot.HarvestPreservationTreatmentSchema)HarvestPreservationTreatmentCodec.Read(reader,s);
                    if(schema >= Snapshot.HarvestPreservationExposureSchema)HarvestPreservationEvidenceCodec.Read(reader,s);
                    if(schema >= Snapshot.HavenAppraisalSchema)HavenAppraisalCodec.Read(reader,s);
                    if(schema >= Snapshot.HavenSaleSchema)HavenSaleCodec.Read(reader,s);
                    if(schema >= Snapshot.HavenMealSchema)HavenMealPurchaseCodec.Read(reader,s);
                    if(schema >= Snapshot.ExpeditionBillSchema)ExpeditionBillCodec.Read(reader,s);
                    if(schema >= Snapshot.ExpeditionEpisodeCloseSchema)s.ExpeditionEpisodeClose=ExpeditionEpisodeCloseCodec.Read(reader);
                    if(schema >= Snapshot.NextCharterPlanSchema)NextCharterPlanCodec.Read(reader,s);
                    if(schema >= Snapshot.NextCharterAgreementSchema)s.NextCharterAgreement=NextCharterAgreementCodec.Read(reader,s);
                    if(schema >= Snapshot.CharterAttemptSchema)s.CharterAttempt=CharterAttemptCodec.Read(reader);
                    if(schema >= Snapshot.LaterEncounterSchema)s.LaterEncounter=LaterEncounterCodec.Read(reader);
                    if(schema >= Snapshot.ReinforcementSchema)ReinforcementCodec.Read(reader,s);
                    if(schema >= Snapshot.RetreatSchema)s.Retreat=RetreatCodec.Read(reader);
                    if (schema >= Snapshot.ReengagementSchema) ReengagementCodec.Read(reader, s);
                    if (schema == Snapshot.SurpriseEntrySchema) SurpriseEntryCodec.Read(reader, s);
                    s.ConnectedClericLongRest = wireSchema == Snapshot.ConnectedClericLongRestSchema || (wireSchema == Snapshot.PostRecoveryEncounterSchema || bishopEnvelope);
                    s.ConnectedClericCasting = s.ConnectedClericLongRest || wireSchema == Snapshot.ConnectedClericCastingSchema;
                    s.ConnectedClericSettlement = s.ConnectedClericCasting || wireSchema == Snapshot.ConnectedClericSettlementSchema;
                    s.ConnectedFrightened = s.ConnectedClericSettlement || wireSchema == Snapshot.ConnectedFrightenedSchema;
                    s.ConnectedClericRepertoire = s.ConnectedFrightened || wireSchema == Snapshot.ConnectedClericRepertoireSchema;
                    s.ConnectedClericRp = s.ConnectedClericRepertoire || wireSchema == Snapshot.ConnectedClericRpSchema;
                    s.ConnectedFleshWarden = wireSchema == Snapshot.ConnectedFleshWardenSchema;
                    s.ConnectedShortRest = s.ConnectedFleshWarden || wireSchema == Snapshot.ConnectedShortRestSchema;
                    s.ConnectedConsumeDecay = s.ConnectedShortRest || wireSchema == Snapshot.ConnectedConsumeDecaySchema;
                    s.ConnectedWoundTreatment = s.ConnectedConsumeDecay || wireSchema == Snapshot.ConnectedWoundTreatmentSchema;
                    bool carriedVialEnvelope = s.ConnectedWoundTreatment || wireSchema == Snapshot.ConnectedCarriedVialSchema
                        || wireSchema == Snapshot.ConnectedStowedVialSchema || wireSchema == Snapshot.ConnectedTacticalVialSchema
                        || wireSchema == Snapshot.ConnectedCompanionDoseSchema || wireSchema == Snapshot.ConnectedCompanionStabilizationSchema;
                    if (wireSchema == Snapshot.ExplorationSearchSchema || wireSchema == Snapshot.ExplorationHideSchema
                        || wireSchema == Snapshot.ConnectedExplorationObservationSchema || wireSchema == Snapshot.ConnectedBloodSpecimenSchema
                        || wireSchema == Snapshot.ConnectedRecipe4BatchSchema || carriedVialEnvelope || s.ConnectedClericRp)
                        ExplorationSearchCodec.Read(reader, s);
                    if (wireSchema == Snapshot.ExplorationHideSchema || wireSchema == Snapshot.ConnectedExplorationObservationSchema
                        || wireSchema == Snapshot.ConnectedBloodSpecimenSchema || wireSchema == Snapshot.ConnectedRecipe4BatchSchema
                        || carriedVialEnvelope || s.ConnectedClericRp)
                        ExplorationHideCodec.Read(reader, s);
                    if (wireSchema == Snapshot.ConnectedBloodSpecimenSchema || wireSchema == Snapshot.ConnectedRecipe4BatchSchema
                        || carriedVialEnvelope || s.ConnectedClericRp)
                        s.BloodSpecimen = ConnectedBloodSpecimenCodec.Read(reader);
                    if (wireSchema == Snapshot.ConnectedRecipe4BatchSchema || carriedVialEnvelope || s.ConnectedClericRp)
                        s.ConnectedBatch = ConnectedRecipe4BatchCodec.Read(reader);
                    if (carriedVialEnvelope) {
                        s.ConnectedCompanionStabilization = s.ConnectedWoundTreatment || wireSchema == Snapshot.ConnectedCompanionStabilizationSchema;
                        s.ConnectedCompanionDose = s.ConnectedCompanionStabilization || wireSchema == Snapshot.ConnectedCompanionDoseSchema;
                        s.ConnectedTacticalVial = s.ConnectedCompanionDose || wireSchema == Snapshot.ConnectedTacticalVialSchema;
                        s.ConnectedStowedVial = s.ConnectedTacticalVial || wireSchema == Snapshot.ConnectedStowedVialSchema;
                        byte marker = s.ConnectedCompanionStabilization ? ConnectedVialRules.StabilizationMarker
                            : s.ConnectedCompanionDose ? ConnectedVialRules.CompanionMarker
                            : s.ConnectedTacticalVial ? ConnectedVialRules.TacticalMarker
                            : s.ConnectedStowedVial ? ConnectedVialRules.StowMarker : ConnectedVialRules.Marker;
                        if (reader.ReadByte() != marker) throw new InvalidDataException("Invalid carried vial marker.");
                        s.ConnectedCarriedVial = true;
                    }
                    if (s.ConnectedCompanionStabilization) s.CompanionStabilizations = CompanionStabilizationCodec.Read(reader);
                    if (s.ConnectedWoundTreatment) {
                        if (reader.ReadByte() != WoundTreatmentStation.Marker) throw new InvalidDataException("Invalid Wound treatment marker.");
                        s.WoundTreatments = WoundTreatmentCodec.Read(reader);
                    }
                    if (s.ConnectedConsumeDecay) {
                        if (reader.ReadByte() != ConsumeDecaySite.Marker) throw new InvalidDataException("Invalid Consume Decay marker.");
                        s.ConsumeDecay = ConsumeDecayCodec.Read(reader);
                    }
                    if (s.ConnectedShortRest) {
                        if (reader.ReadByte() != ShortRestBerth.Marker) throw new InvalidDataException("Invalid Short Rest marker.");
                        s.ShortRests = ShortRestCodec.Read(reader);
                    }
                    if (s.ConnectedFleshWarden) {
                        if (reader.ReadByte() != FleshWardenProfile.Marker) throw new InvalidDataException("Invalid Flesh Warden marker.");
                        s.FleshWarden = FleshWardenCodec.Read(reader);
                    }
                    if (s.ConnectedClericRp) {
                        if (reader.ReadByte() != ClericRpProfile.Marker) throw new InvalidDataException("Invalid Cleric RP marker.");
                        ResonanceCodec.Read(reader, s);
                    }
                    if (s.ConnectedClericRepertoire) {
                        if (reader.ReadByte() != ClericRepertoireProfile.Marker) throw new InvalidDataException("Invalid repertoire marker.");
                        SpellRepertoireCodec.Read(reader, s);
                    }
                    if (s.ConnectedFrightened) {
                        if (reader.ReadByte() != FrightenedProfile.Marker) throw new InvalidDataException("Invalid Frightened marker.");
                        FrightenedCodec.Read(reader, s);
                    }
                    if (s.ConnectedClericSettlement) {
                        if (reader.ReadByte() != ClericSettlementProfile.Marker) throw new InvalidDataException("Invalid Cleric settlement marker.");
                        ClericSettlementCodec.Read(reader, s, (wireSchema == Snapshot.ConsecrationSchema || wireSchema == Snapshot.OrdinaryMagicSchema));
                    }
                    if (s.ConnectedClericCasting) {
                        if (reader.ReadByte() != SpellCastingProfile.Marker) throw new InvalidDataException("Invalid casting marker.");
                        SpellCastingCodec.Read(reader, s,bishopEnvelope);
                    }
                    if (s.ConnectedClericLongRest) {
                        if (reader.ReadByte() != ClericLongRestProfile.Marker) throw new InvalidDataException("Invalid Long Rest marker.");
                        ClericLongRestCodec.Read(reader, s, bishopEnvelope);
                    }
                    if ((wireSchema == Snapshot.PostRecoveryEncounterSchema || bishopEnvelope)) {
                        if (reader.ReadByte() != PostRecoveryProfile.Marker) throw new InvalidDataException("Invalid post-recovery encounter marker.");
                        s.PostRecoveryEncounter = PostRecoveryEncounterCodec.Read(reader);
                    }
                    if (bishopEnvelope) {
                        if (reader.ReadByte() != BishopProfile.Marker) throw new InvalidDataException("Invalid Bishop marker.");
                        s.BishopEntry = BishopEntryCodec.Read(reader);
                    }
                    if (wireSchema == Snapshot.DeclaredGeometrySchema || wireSchema == Snapshot.FerryWraithSchema || (wireSchema == Snapshot.ConsecrationSchema || wireSchema == Snapshot.OrdinaryMagicSchema)) {
                        if (reader.ReadByte() != DeclaredGeometryProfile.Marker) throw new InvalidDataException("Invalid declared geometry marker.");
                        s.DeclaredGeometry = DeclaredGeometryCodec.Read(reader);
                    }
                    if (wireSchema == Snapshot.FerryWraithSchema || (wireSchema == Snapshot.ConsecrationSchema || wireSchema == Snapshot.OrdinaryMagicSchema)) {
                        if (reader.ReadByte() != FerryWraithProfile.Marker) throw new InvalidDataException("Invalid Ferry-Wraith marker.");
                        FerryWraithCodec.Read(reader,s);
                    }
                    if ((wireSchema == Snapshot.ConsecrationSchema || wireSchema == Snapshot.OrdinaryMagicSchema)) {
                        if (reader.ReadByte()!=ConsecrationProfile.Marker)throw new InvalidDataException("Invalid Consecration marker.");
                        s.Consecration=ConsecrationCodec.Read(reader);
                    }
                    if (wireSchema == Snapshot.OrdinaryMagicSchema) {
                        if (reader.ReadByte() != OrdinaryMagicProfile.Marker) throw new InvalidDataException("Invalid ordinary-magic marker.");
                        s.OrdinaryMagic = OrdinaryMagicCodec.Read(reader);
                    }
                    if (wireSchema == Snapshot.CampfireGenesisSchema || wireSchema == Snapshot.CampfireMeleeSchema || wireSchema == Snapshot.CampfireHealingSchema || wireSchema == Snapshot.CampfireConsecrationSchema || wireSchema == Snapshot.CampfireInvocationSchema || wireSchema == Snapshot.CampfireLayOnHandsSchema || wireSchema == Snapshot.CampfireSmiteSchema || wireSchema == Snapshot.CampfireBlessingSchema || wireSchema == Snapshot.CampfirePoisonSchema || (wireSchema == Snapshot.CampfireOverwatchSchema || (wireSchema == Snapshot.CampfireTechniquesSchema || (wireSchema == Snapshot.CampfireRepositionSchema || (wireSchema == Snapshot.CampfireHazardSchema || (wireSchema == Snapshot.CampfireDivineSmiteSchema || approachEnvelope)))))) {
                        if (reader.ReadByte() != CampfireGenesisProfile.Marker) throw new InvalidDataException("Invalid Campfire genesis marker.");
                        CampfireGenesisCodec.Read(reader,s);
                    }
                    if(wireSchema == Snapshot.CampfireMeleeSchema || wireSchema == Snapshot.CampfireHealingSchema || wireSchema == Snapshot.CampfireConsecrationSchema || wireSchema == Snapshot.CampfireInvocationSchema || wireSchema == Snapshot.CampfireLayOnHandsSchema || wireSchema == Snapshot.CampfireSmiteSchema || wireSchema == Snapshot.CampfireBlessingSchema || wireSchema == Snapshot.CampfirePoisonSchema || (wireSchema == Snapshot.CampfireOverwatchSchema || (wireSchema == Snapshot.CampfireTechniquesSchema || (wireSchema == Snapshot.CampfireRepositionSchema || (wireSchema == Snapshot.CampfireHazardSchema || (wireSchema == Snapshot.CampfireDivineSmiteSchema || approachEnvelope)))))) {
                        if(reader.ReadByte()!=CampfireMeleeProfile.Marker)throw new InvalidDataException("Invalid source melee marker.");
                        SourceMeleeCodec.Read(reader,s);
                    }
                    if(wireSchema == Snapshot.CampfireHealingSchema || wireSchema == Snapshot.CampfireConsecrationSchema || wireSchema == Snapshot.CampfireInvocationSchema || wireSchema == Snapshot.CampfireLayOnHandsSchema || wireSchema == Snapshot.CampfireSmiteSchema || wireSchema == Snapshot.CampfireBlessingSchema || wireSchema == Snapshot.CampfirePoisonSchema || (wireSchema == Snapshot.CampfireOverwatchSchema || (wireSchema == Snapshot.CampfireTechniquesSchema || (wireSchema == Snapshot.CampfireRepositionSchema || (wireSchema == Snapshot.CampfireHazardSchema || (wireSchema == Snapshot.CampfireDivineSmiteSchema || approachEnvelope)))))) {
                        if(reader.ReadByte()!=CampfireHealingProfile.Marker)throw new InvalidDataException("Invalid source healing marker.");
                        SourceHealingCodec.Read(reader,s);
                    }
                    if(wireSchema == Snapshot.CampfireConsecrationSchema || wireSchema == Snapshot.CampfireInvocationSchema || wireSchema == Snapshot.CampfireLayOnHandsSchema || wireSchema == Snapshot.CampfireSmiteSchema || wireSchema == Snapshot.CampfireBlessingSchema || wireSchema == Snapshot.CampfirePoisonSchema || (wireSchema == Snapshot.CampfireOverwatchSchema || (wireSchema == Snapshot.CampfireTechniquesSchema || (wireSchema == Snapshot.CampfireRepositionSchema || (wireSchema == Snapshot.CampfireHazardSchema || (wireSchema == Snapshot.CampfireDivineSmiteSchema || approachEnvelope)))))) {
                        if(reader.ReadByte()!=CampfireConsecrationProfile.Marker)throw new InvalidDataException("Invalid source Consecration marker.");
                        SourceConsecrationCodec.Read(reader,s);
                    }
                    if(wireSchema == Snapshot.CampfireInvocationSchema || wireSchema == Snapshot.CampfireLayOnHandsSchema || wireSchema == Snapshot.CampfireSmiteSchema || wireSchema == Snapshot.CampfireBlessingSchema || wireSchema == Snapshot.CampfirePoisonSchema || (wireSchema == Snapshot.CampfireOverwatchSchema || (wireSchema == Snapshot.CampfireTechniquesSchema || (wireSchema == Snapshot.CampfireRepositionSchema || (wireSchema == Snapshot.CampfireHazardSchema || (wireSchema == Snapshot.CampfireDivineSmiteSchema || approachEnvelope)))))) {
                        if(reader.ReadByte()!=CampfireInvocationProfile.Marker)throw new InvalidDataException("Invalid source Invocation marker.");
                        SourceInvocationCodec.Read(reader,s);
                    }
                    if(wireSchema == Snapshot.CampfireLayOnHandsSchema || wireSchema == Snapshot.CampfireSmiteSchema || wireSchema == Snapshot.CampfireBlessingSchema || wireSchema == Snapshot.CampfirePoisonSchema || (wireSchema == Snapshot.CampfireOverwatchSchema || (wireSchema == Snapshot.CampfireTechniquesSchema || (wireSchema == Snapshot.CampfireRepositionSchema || (wireSchema == Snapshot.CampfireHazardSchema || (wireSchema == Snapshot.CampfireDivineSmiteSchema || approachEnvelope)))))) {
                        if(reader.ReadByte()!=CampfireLayOnHandsProfile.Marker)throw new InvalidDataException("Invalid source Lay on Hands marker.");
                        SourceLayOnHandsCodec.Read(reader,s);
                    }
                    if(wireSchema == Snapshot.CampfireSmiteSchema || wireSchema == Snapshot.CampfireBlessingSchema || wireSchema == Snapshot.CampfirePoisonSchema || (wireSchema == Snapshot.CampfireOverwatchSchema || (wireSchema == Snapshot.CampfireTechniquesSchema || (wireSchema == Snapshot.CampfireRepositionSchema || (wireSchema == Snapshot.CampfireHazardSchema || (wireSchema == Snapshot.CampfireDivineSmiteSchema || approachEnvelope)))))) {
                        if(reader.ReadByte()!=CampfireSmiteProfile.Marker)throw new InvalidDataException("Invalid source Smite marker.");
                        SourceSmiteCodec.Read(reader,s);
                    }
                    if(wireSchema == Snapshot.CampfireBlessingSchema || wireSchema == Snapshot.CampfirePoisonSchema || (wireSchema == Snapshot.CampfireOverwatchSchema || (wireSchema == Snapshot.CampfireTechniquesSchema || (wireSchema == Snapshot.CampfireRepositionSchema || (wireSchema == Snapshot.CampfireHazardSchema || (wireSchema == Snapshot.CampfireDivineSmiteSchema || approachEnvelope)))))) {
                        if(reader.ReadByte()!=CampfireBlessingProfile.Marker)throw new InvalidDataException("Invalid source Blessing marker.");
                        SourceBlessingCodec.Read(reader,s);
                    }
                    if(wireSchema == Snapshot.CampfirePoisonSchema || (wireSchema == Snapshot.CampfireOverwatchSchema || (wireSchema == Snapshot.CampfireTechniquesSchema || (wireSchema == Snapshot.CampfireRepositionSchema || (wireSchema == Snapshot.CampfireHazardSchema || (wireSchema == Snapshot.CampfireDivineSmiteSchema || approachEnvelope)))))) {
                        if(reader.ReadByte()!=CampfirePoisonProfile.Marker)throw new InvalidDataException("Invalid source poison marker.");
                        SourcePoisonCodec.Read(reader,s);
                    }
                    if((wireSchema == Snapshot.CampfireOverwatchSchema || (wireSchema == Snapshot.CampfireTechniquesSchema || (wireSchema == Snapshot.CampfireRepositionSchema || (wireSchema == Snapshot.CampfireHazardSchema || (wireSchema == Snapshot.CampfireDivineSmiteSchema || approachEnvelope)))))&&reader.ReadByte()!=CampfireOverwatchProfile.Marker)
                        throw new InvalidDataException("Invalid source Overwatch marker.");
                    if((wireSchema == Snapshot.CampfireTechniquesSchema || (wireSchema == Snapshot.CampfireRepositionSchema || (wireSchema == Snapshot.CampfireHazardSchema || (wireSchema == Snapshot.CampfireDivineSmiteSchema || approachEnvelope))))&&reader.ReadByte()!=CampfireTechniquesProfile.Marker)
                        throw new InvalidDataException("Invalid source techniques marker.");
                    if((wireSchema == Snapshot.CampfireRepositionSchema || (wireSchema == Snapshot.CampfireHazardSchema || (wireSchema == Snapshot.CampfireDivineSmiteSchema || approachEnvelope)))&&reader.ReadByte()!=CampfireRepositionProfile.Marker)
                        throw new InvalidDataException("Invalid source Reposition marker.");
                    if(wireSchema==Snapshot.CampfireHazardSchema||(wireSchema==Snapshot.CampfireDivineSmiteSchema||approachEnvelope)){if(reader.ReadByte()!=CampfireHazardProfile.Marker)throw new InvalidDataException("Invalid campfire hazard marker.");SourceCampfireHazardCodec.Read(reader,s);}
                    if((wireSchema==Snapshot.CampfireDivineSmiteSchema||approachEnvelope)){if(reader.ReadByte()!=CampfireDivineSmiteProfile.Marker)throw new InvalidDataException("Invalid campfire Divine Smite marker.");SourceDivineSmiteCodec.Read(reader,s);}
                    if(approachEnvelope){if(reader.ReadByte()!=CampfireApproachProfile.Marker)throw new InvalidDataException("Invalid campfire approach marker.");SourceApproachCodec.Read(reader,s);}
                    if(wireSchema==Snapshot.CampfireCompletionSchema&&reader.ReadByte()!=CampfireCompletionProfile.Marker)
                        throw new InvalidDataException("Invalid Campfire completion marker.");
                    if (CampfireFeintProfile.IsSelected(s)) SourceFeintCodec.Read(reader, s);
                    if (CampfireGuardianProfile.IsSelected(s)) SourceGuardianCodec.Read(reader, s);
                    if (CampfireProtectiveProfile.IsSelected(s)) SourceProtectiveCodec.Read(reader, s);
                    if (CampfireCommanderProfile.IsSelected(s)) ReadAssessmentContexts(reader,s);
                    if (CampfireChantProfile.IsSelected(s)) {
                        if (reader.ReadByte()!=CampfireChantProfile.Marker) throw new InvalidDataException("Invalid Sacred Chant marker.");
                        s.SourceChant=new SourceChantState {
                            Active=ReadBool(reader), Pulse=reader.ReadInt32(), LastTurn=reader.ReadInt64(),
                            SaveRevision=reader.ReadInt64(), SaveDamage=reader.ReadInt64(),
                            SaveRoll=reader.ReadInt32(), SaveModifier=reader.ReadInt32(),
                            SaveDc=reader.ReadInt32(), SavePassed=ReadBool(reader)
                        };
                    }
                    if(CampfireWardProfile.IsSelected(s)){
                        if(reader.ReadByte()!=0xde)throw new InvalidDataException("Missing defense state.");
                        var w=s.SourceWard=new SourceWardState{
                            WardTarget=ReadText(reader),ShieldTarget=ReadText(reader),SanctuaryTarget=ReadText(reader),
                            PendingAttacker=ReadText(reader),PendingTarget=ReadText(reader),SaveActor=ReadText(reader),
                            WardRevision=reader.ReadInt64(),ShieldRevision=reader.ReadInt64(),SanctuaryRevision=reader.ReadInt64(),
                            PendingRevision=reader.ReadInt64(),SaveRevision=reader.ReadInt64(),SaveDamage=reader.ReadInt64(),
                            SanctuaryDc=reader.ReadInt32(),StableD4=reader.ReadInt32(),SaveRoll=reader.ReadInt32(),
                            SaveModifier=reader.ReadInt32(),SaveDc=reader.ReadInt32(),MagicThisTurn=ReadBool(reader),
                            ShieldPending=ReadBool(reader),SavePassed=ReadBool(reader),
                            SanctuaryUntil=new RuleTime(reader.ReadInt64(),reader.ReadInt64()),
                            Strain=new CastingStrainRecord(CampfireDivineSmiteProfile.OwnerId,reader.ReadInt32(),ReadText(reader),reader.ReadInt32(),reader.ReadInt64()),
                            RpPaid=reader.ReadInt32()
                        };
                        if(w.RpPaid<0||w.RpPaid>s.ResonancePools.Single(x=>x.ActorId==w.Strain.ActorId).Maximum)
                            throw new InvalidDataException("Invalid defense payments.");
                        for(int i=0;i<w.RpPaid;i++)w.Paid.Add(reader.ReadInt64());
                        int count=reader.ReadInt32();
                        if(count<0||count>s.Actors.Length)throw new InvalidDataException("Invalid Sanctuary save count.");
                        for(int i=0;i<count;i++){
                            string key=ReadText(reader);w.Intervals.Add(key,reader.ReadInt64());
                            if(ReadBool(reader))w.Blocked.Add(key);
                        }
                    }
                    if(CampfireMedicProfile.IsSelected(s)){
                        if(reader.ReadByte()!=CampfireMedicProfile.Marker)throw new InvalidDataException("Missing medic state.");
                        int count=reader.ReadInt32();
                        if(count<0||count>CampfireMedicProfile.Charges)throw new InvalidDataException("Invalid Trauma Response count.");
                        s.SourceTrauma=new SourceTraumaUse[count];
                        for(int i=0;i<count;i++)
                            s.SourceTrauma[i]=new SourceTraumaUse(ReadText(reader),reader.ReadInt64(),ReadText(reader),
                                reader.ReadUInt32(),reader.ReadUInt32(),reader.ReadInt32(),reader.ReadInt64());
                    }
                    if(CampfireBulwarkProfile.IsSelected(s)){
                        if(reader.ReadByte()!=CampfireBulwarkProfile.Marker)throw new InvalidDataException("Missing Guard state.");
                        if(reader.ReadBoolean())s.SourceGuard=new SourceGuardUse(reader.ReadInt64(),reader.ReadInt64(),
                            reader.ReadInt64(),reader.ReadInt64());
                    }
                    if (stream.Position != length) throw new InvalidDataException("Unexpected trailing save data.");
                    Validation.Snapshot(s);
                    if (s.WireSchemaVersion != wireSchema) throw new InvalidDataException("Save envelope does not match its validated layout.");
                    return s;
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is EndOfStreamException || ex is OverflowException)
            { throw new InvalidDataException("Malformed save.", ex); }
        }
        // Wire 134 extension selected only by the new c1 fingerprint. The original
        // tactical record still owns all facts, including the exact activation pose.
        private static void WriteAssessmentContexts(BinaryWriter writer,Snapshot s)
        {
            writer.Write(CampfireCommanderProfile.Marker);
            writer.Write(s.TacticalAssessments.Length);
            void Quantity(RuleQuantity q){writer.Write(q.Numerator);writer.Write(q.Denominator);}
            foreach(var assessment in s.TacticalAssessments.OrderBy(x=>x.AppliedRevision)) {
                var context=assessment.SourceContext;
                WriteText(writer,assessment.Id);WriteText(writer,context.GeometryBinding);
                Quantity(context.SourceX);Quantity(context.SourceY);Quantity(context.EnemyX);Quantity(context.EnemyY);
            }
        }
        private static void ReadAssessmentContexts(BinaryReader reader,Snapshot s)
        {
            if(reader.ReadByte()!=CampfireCommanderProfile.Marker
                ||ReadHistoryCount(reader,s,SoldierTacticalFeatureValidation.MaxAssessments,72)!=s.TacticalAssessments.Length)
                throw new InvalidDataException("Invalid Commander marker or assessment count.");
            RuleQuantity Quantity()=>new RuleQuantity(reader.ReadInt64(),reader.ReadInt64());
            var contexts=new System.Collections.Generic.Dictionary<string,TacticalAssessmentSourceContext>(StringComparer.Ordinal);
            string geometry=CampfireCommanderProfile.GeometryBindingFor(s);
            foreach(var assessment in s.TacticalAssessments.OrderBy(x=>x.AppliedRevision)) {
                if(ReadText(reader)!=assessment.Id||ReadText(reader)!=geometry)
                    throw new InvalidDataException("Invalid assessment context binding.");
                contexts.Add(assessment.Id,new TacticalAssessmentSourceContext(Quantity(),Quantity(),Quantity(),Quantity(),geometry));
            }
            s.TacticalAssessments=s.TacticalAssessments.Select(x=>x.WithSourceContext(contexts[x.Id])).ToArray();
        }

        // Check the backing bytes before allocating any variable-size history.
        // Per-record and active-state constraints still apply independently.
        internal static int ReadHistoryCount(BinaryReader reader, Snapshot state, int legacy, int minimumBytes)
        {
            if (!CampfireContinuationProfile.IsHeader(state)) return ReadCount(reader, legacy);
            int count = reader.ReadInt32();
            if (count < 0 || minimumBytes <= 0 || count > (reader.BaseStream.Length - reader.BaseStream.Position) / minimumBytes)
                throw new InvalidDataException("Invalid history length.");
            return count;
        }

        internal static int ReadCount(BinaryReader reader, int maximum)
        { int n = reader.ReadInt32(); if (n < 0 || n > maximum) throw new InvalidDataException("Invalid collection length."); return n; }
        internal static bool ReadBool(BinaryReader reader)
        { byte b = reader.ReadByte(); if (b > 1) throw new InvalidDataException("Invalid boolean."); return b == 1; }
        internal static void WriteText(BinaryWriter writer, string value)
        {
            if(writer is JournalWriter journal&&value!=null&&value.Length<=JournalWriter.ShortText){
                int count=Utf8.GetBytes(value,0,value.Length,journal.TextBytes,0);
                writer.Write(count);
                writer.Write(journal.TextBytes,0,count);
                return;
            }
            byte[] bytes = Utf8.GetBytes(value); writer.Write(bytes.Length); writer.Write(bytes);
        }
        internal static string ReadText(BinaryReader reader)
        {
            int n = ReadCount(reader, 512);
            if(reader is JournalReader journal){
                // Match ReadBytes across short reads. Never decode the unused tail
                // left by a longer value in this same reader.
                int filled=0;
                while(filled<n){
                    int count=reader.Read(journal.TextBytes,filled,n-filled);
                    if(count==0)throw new EndOfStreamException();
                    filled+=count;
                }
                return Utf8.GetString(journal.TextBytes,0,n);
            }
            byte[] bytes = reader.ReadBytes(n);
            if (bytes.Length != n) throw new EndOfStreamException(); return Utf8.GetString(bytes);
        }
    }

    public interface IFileCommit
    {
        void Commit(string temporary, string destination, string backup);
    }
    public sealed class SameVolumeCommit : IFileCommit
    {
        public void Commit(string temporary, string destination, string backup)
        {
            if (File.Exists(destination)) File.Replace(temporary, destination, backup, true);
            else File.Move(temporary, destination);
        }
    }
    // Single writer, stable local path, completed-command boundaries only. No silent backup fallback.
    public sealed class FileSaveStore
    {
        private readonly SnapshotCodec codec = new SnapshotCodec();
        private readonly IFileCommit committer;
        public FileSaveStore() : this(new SameVolumeCommit()) { }
        public FileSaveStore(IFileCommit committer) { this.committer = committer ?? throw new ArgumentNullException(nameof(committer)); }
        public Snapshot Load(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (CombatJournalStream.HasMarker(stream)) {
                    CombatJournalStream.VerifyFile(stream);
                    return codec.DecodeContinuation(stream);
                }
                if (stream.Length > SnapshotCodec.ConditionMaxBytes) throw new InvalidDataException("Save exceeds size limit.");
                using (var memory = new MemoryStream()) { stream.CopyTo(memory); return codec.Decode(memory.ToArray()); }
            }
        }
        public void Save(string path, Snapshot snapshot)
        {
            byte[] bytes = codec.Encode(snapshot);
            string full = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            // A corrupt current file must not replace the last-known-good backup.
            if (File.Exists(full))
            {
                Snapshot current = Load(full);
                if (current.SchemaVersion != snapshot.SchemaVersion || current.ContentFingerprint != snapshot.ContentFingerprint
                    || current.TestOnly != snapshot.TestOnly)
                    throw new InvalidDataException("Existing save has a different schema or content scope; use a separate destination.");
            }
            WriteAndCommit(full, bytes, full + ".bak");
        }
        // Explicit user recovery. Validate domain/content before writing; preserve both the
        // selected backup and the displaced primary. Caller must serialize all file operations.
        public string RecoverBackup(string path, Action<Snapshot> validate)
        {
            if (validate == null) throw new ArgumentNullException(nameof(validate));
            string full = Path.GetFullPath(path);
            Snapshot recovered = Load(full + ".bak");
            validate(recovered.Copy());
            string preserved = File.Exists(full) ? full + ".recovery-evidence-" + Guid.NewGuid().ToString("N") : null;
            WriteAndCommit(full, codec.Encode(recovered), preserved);
            return preserved;
        }
        private void WriteAndCommit(string full, byte[] bytes, string backup)
        {
            string temporary = full + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                Load(temporary);
                committer.Commit(temporary, full, backup);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }
}
