#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Explicit fixed roster encounter in the supplied arena. The schema29 Soldier build
    /// schedules its companion ally alongside the hostile actor. This supplies test facts, not
    /// enemy content or AI.</summary>
    public sealed class SharedCombatFixture
    {
        public long EnemyHp { get; }
        public long EnemyMaximumHp { get; }
        public uint Seed { get; }
        public SharedCombatFixture(long enemyHp=26,uint seed=1,long enemyMaximumHp=26)
        {if(enemyHp<1||enemyMaximumHp<enemyHp||enemyMaximumHp>26||seed==0)throw new ArgumentException("Invalid connected combat fixture.");EnemyHp=enemyHp;EnemyMaximumHp=enemyMaximumHp;Seed=seed;}
    }
    public sealed partial class TestOnlySharedWorldPolicy
    {
        /// <summary>Opts this TEST_ONLY shared simulation into schema56's persisted Dodge Action.</summary>
        public TestOnlySharedWorldPolicy EnableDodgeAction()
        {
            if(initializationStarted)throw new InvalidOperationException("Dodge content must be selected before Initial().");
            if(dodgeActionEnabled)return this;
            dodgeActionEnabled=true;
            using(var hash=SHA256.Create())ContentFingerprint="TEST_ONLY.dodge-v1-"+string.Concat(hash.ComputeHash(
                Encoding.UTF8.GetBytes(ContentFingerprint+"|source-dodge-until-next-regular-start|schema56"))
                .Select(x=>x.ToString("x2",System.Globalization.CultureInfo.InvariantCulture)));
            return this;
        }
        /// <summary>Opts a connected TEST_ONLY calendar into the persisted nonspell Ready Action
        /// slice. Named-target five-foot club/unarmed attacks use schema58 and the shared reaction queue.</summary>
        public TestOnlySharedWorldPolicy EnableReadyAction()
        {
            if(initializationStarted)throw new InvalidOperationException("Ready Action content must be selected before Initial().");
            if(readyActionEnabled)return this;
            if(connectedCombat==null)throw new InvalidOperationException("Ready Action requires the connected tactical calendar fixture.");
            readyActionEnabled=true;
            using(var hash=SHA256.Create())ContentFingerprint="TEST_ONLY.ready-action-v1-"+string.Concat(hash.ComputeHash(
                Encoding.UTF8.GetBytes(ContentFingerprint+"|named-target-enters-five-foot-reach|club-or-unarmed|shared-post-step-order|exact-shared-clock-own-start-expiry|schema58"))
                .Select(x=>x.ToString("x2",System.Globalization.CultureInfo.InvariantCulture)));
            return this;
        }
        /// <summary>Opts this TEST_ONLY shared world into explicit planar observation content.
        /// Call before Initial(); the map, per-actor ranges and records are part of schema51 saves.</summary>
        public TestOnlySharedWorldPolicy EnableObservation(ObservationFixture fixture)
            => EnableObservation(fixture, ObservationAlgorithmVersion.ExactPathIntervalsV2);

        /// <summary>Selects the explicit observation procedure used by saved schema51 histories.
        /// LegacySampledV1 is retained for replaying authentic saves created before exact intervals.</summary>
        public TestOnlySharedWorldPolicy EnableObservation(ObservationFixture fixture,
            ObservationAlgorithmVersion algorithmVersion)
        {
            if (fixture == null) throw new ArgumentNullException(nameof(fixture));
            if (algorithmVersion != ObservationAlgorithmVersion.LegacySampledV1
                && algorithmVersion != ObservationAlgorithmVersion.ExactPathIntervalsV2)
                throw new ArgumentOutOfRangeException(nameof(algorithmVersion));
            if (initializationStarted) throw new InvalidOperationException("Observation content must be selected before Initial().");
            if (observationFixture != null) throw new InvalidOperationException("Observation content is already selected.");
            if (routeTravelFixture != null) throw new InvalidOperationException("RouteObservationIntegrationUnsupported");
            observationFixture = fixture;
            observationAlgorithmVersion = algorithmVersion;
            ContentFingerprint = ObservationFixture.BindFingerprint(ContentFingerprint, fixture, algorithmVersion);
            return this;
        }

        /// <summary>Opts this TEST_ONLY fixture into the saved site-aware assignment increment.
        /// Call before Initial(); the selected schema and content fingerprint are part of the save scope.</summary>
        public TestOnlySharedWorldPolicy EnableExpeditionAssignments()
        {
            if (expeditionAssignmentsEnabled) return this;
            if (!PhysicalFishingEnabled && miningFixture==null && !cacheExcavationEnabled && !cropAssignmentsEnabled)
                throw new InvalidOperationException("Expedition assignments require an enabled physical work procedure.");
            expeditionAssignmentsEnabled = true;
            using (var hash = System.Security.Cryptography.SHA256.Create())
                ContentFingerprint = "TEST_ONLY.site-assignment-v1-" + string.Concat(hash.ComputeHash(
                    System.Text.Encoding.UTF8.GetBytes(ContentFingerprint + "|site-aware-work-assignment-v1"))
                    .Select(x => x.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)));
            return this;
        }

        /// <summary>Opts this TEST_ONLY world into player-directed assignments for the existing
        /// prepared Camp Greens plot. Crop timing, costs, freshness and output remain owned by
        /// CampGreens; the assignment adds no crop state or alternate work authority.</summary>
        public TestOnlySharedWorldPolicy EnableCampGreensAssignments()
        {
            if (initializationStarted) throw new InvalidOperationException("Camp Greens assignments must be selected before Initial().");
            if (cropAssignmentsEnabled) return this;
            cropAssignmentsEnabled = true;
            if (!expeditionAssignmentsEnabled) EnableExpeditionAssignments();
            string key = "camp-greens-assignment-v1|" + TestOnlyCropPolicy.PlotId + "|"
                + TestOnlyCropPolicy.SeedLotId + "|" + TestOnlyCropPolicy.WaterLotId + "|"
                + CampGreens.SeedPacketsPerPlant.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|"
                + CampGreens.WaterPintsPerWork.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|"
                + CampGreens.FoodPoundsPerHarvest.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|"
                + CampGreens.PlantSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|"
                + CampGreens.TendSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|"
                + CampGreens.GrowthSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|"
                + CampGreens.CareSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|"
                + CampGreens.WindowSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|"
                + CampGreens.HarvestSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|"
                + CampGreensSiteX.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|"
                + CampGreensSiteY.ToString(System.Globalization.CultureInfo.InvariantCulture);
            using (var hash = System.Security.Cryptography.SHA256.Create())
                ContentFingerprint = "TEST_ONLY.farm-assign-v1-" + string.Concat(hash.ComputeHash(
                    System.Text.Encoding.UTF8.GetBytes(ContentFingerprint + "|" + key))
                    .Select(x => x.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)));
            return this;
        }

        /// <summary>Opts the finite TEST_ONLY cache fixture into one shallow buried-site procedure.
        /// Requires an actual portable kit so the shovel is present as equipment state.</summary>
        public TestOnlySharedWorldPolicy EnableBuriedCacheExcavation()
        {
            if (initializationStarted) throw new InvalidOperationException("Cache excavation must be selected before Initial().");
            if (cacheExcavationEnabled) return this;
            if (portableKit == null || supplyCache == null || !supplyCache.HasTools || supplyCache.HasKey)
                throw new InvalidOperationException("Buried-cache excavation requires the portable-kit cache fixture and actual thieves' tools.");
            if (contentManifest != null)
            {
                var shovel = contentManifest.ResolveRuntime("adventuring-gear.shovel");
                if (shovel == null || shovel.SemanticId != "adventuring-gear.shovel"
                    || !contentManifest.Supports(shovel, ContentOperation.PortableEquipment)
                    || !contentManifest.Supports(shovel, ContentOperation.PortableInteraction))
                    throw new InvalidOperationException("Buried-cache excavation requires the source-resolved shovel content profile.");
            }
            cacheExcavationEnabled = true;
            if (!expeditionAssignmentsEnabled) EnableExpeditionAssignments();
            using (var hash = System.Security.Cryptography.SHA256.Create())
                ContentFingerprint = "TEST_ONLY.buried-cache-v1-" + string.Concat(hash.ComputeHash(
                    System.Text.Encoding.UTF8.GetBytes(ContentFingerprint + "|one-authored-safe-cache|shovel|300-active-seconds|retain-progress"))
                    .Select(x => x.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)));
            return this;
        }

        /// <summary>Opts this TEST_ONLY site-assignment profile into fixed-origin off-calendar
        /// six-second activity accounting. The companion remains outside tactical initiative.</summary>
        public TestOnlySharedWorldPolicy EnableOffCalendarActivity()
        {
            if (offCalendarActivityEnabled) return this;
            if (!expeditionAssignmentsEnabled)
                throw new InvalidOperationException("Off-calendar activity requires the persisted site-assignment profile.");
            offCalendarActivityEnabled = true;
            using (var hash = System.Security.Cryptography.SHA256.Create())
                ContentFingerprint = "TEST_ONLY.world-activity-v1-" + string.Concat(hash.ComputeHash(
                    System.Text.Encoding.UTF8.GetBytes(ContentFingerprint + "|off-calendar-activity-v1|origin-six-second-buckets|shared-action-work-exclusion"))
                    .Select(x => x.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)));
            return this;
        }

        public static TestOnlySharedWorldPolicy WithFishingTrap(SharedFishingTrapFixture fishingTrap,uint seed=1)
        {
            if(fishingTrap==null)throw new ArgumentNullException(nameof(fishingTrap));
            var policy=new TestOnlySharedWorldPolicy(new SharedCombatFixture(seed:seed));
            policy.fishingTrap=fishingTrap;policy.fishingTrapProfiles=new[]{fishingTrap};
            policy.ContentFingerprint=FishingTrapFingerprint(policy.ContentFingerprint,fishingTrap);
            return policy;
        }
        public static TestOnlySharedWorldPolicy WithFishingTrapAndRepair(SharedFishingTrapFixture fishingTrap,
            SharedRepairFixture repair, SharedCraftingFixture crafting = null, uint seed = 1, int walkingSpeed = 30)
        {
            if (fishingTrap == null || repair == null) throw new ArgumentNullException(fishingTrap == null ? nameof(fishingTrap) : nameof(repair));
            var policy = new TestOnlySharedWorldPolicy(new SharedCombatFixture(seed: seed), null,
                crafting ?? new SharedCraftingFixture(toolHp: 0), repair, walkingSpeed);
            policy.fishingTrap = fishingTrap; policy.fishingTrapProfiles = new[] { fishingTrap };
            policy.ContentFingerprint = FishingTrapFingerprint(policy.ContentFingerprint, fishingTrap);
            return policy.EnableExpeditionAssignments();
        }
        /// <summary>Physical schema38 witness with multiple independently supplied world Trap profiles.
        /// Distinct opportunities may reference one physical creature at the same site; response allocation remains single-body.</summary>
        public static TestOnlySharedWorldPolicy WithFishingTraps(System.Collections.Generic.IEnumerable<SharedFishingTrapFixture> profiles,uint seed=1)
        {
            if(profiles==null)throw new ArgumentNullException(nameof(profiles));
            var rows=profiles.OrderBy(x=>x?.TrapIdentity,StringComparer.Ordinal).ToArray();
            if(rows.Length<2||rows.Any(x=>x==null)||rows.SelectMany(x=>new[]{x.TrapIdentity,x.OpportunityIdentity,
                x.BaitLotIdentity,x.SupportIdentity,x.ReceiverIdentity,x.ReceiverSupportIdentity,x.StockVersionIdentity})
                    .Distinct(StringComparer.Ordinal).Count()!=rows.Length*7
                ||rows.GroupBy(x=>x.CreatureIdentity,StringComparer.Ordinal).Any(g=>g.Select(x=>x.SiteIdentity).Distinct(StringComparer.Ordinal).Count()!=1)
                ||rows.GroupBy(x=>x.SetterId,StringComparer.Ordinal).Any(g=>g.Select(x=>x.ProficiencyRank).Distinct().Count()!=1))
                throw new ArgumentException("Multiple Trap profiles require distinct physical operation identities, shared candidate bodies confined to one site, and a consistent fishing-tackle rank per setter.",nameof(profiles));
            var policy=new TestOnlySharedWorldPolicy(new SharedCombatFixture(seed:seed));
            policy.fishingTrapProfiles=rows;policy.fishingTrap=rows[0];
            policy.ContentFingerprint=FishingTrapSetFingerprint(policy.ContentFingerprint,rows);
            return policy;
        }
        /// <summary>Schema38 TEST_ONLY profile for source-bound unattended-Trap responsibility handover.
        /// Existing schema37/38 profiles retain their original behavior and fingerprints.</summary>
        public static TestOnlySharedWorldPolicy WithFishingTrapResponsibilityHandover(
            System.Collections.Generic.IEnumerable<SharedFishingTrapFixture> profiles,uint seed=1)
        {
            var policy=WithFishingTraps(profiles,seed);
            if(policy.fishingTrapProfiles.GroupBy(x=>x.SetterId,StringComparer.Ordinal).Any(g=>
                g.Select(x=>x.InitialSetterWisdomScore).Distinct().Count()!=1
                ||g.Select(x=>x.InitialSetterIntelligenceScore).Distinct().Count()!=1))
                throw new ArgumentException("A setter must have one consistent initial character record across fishing profiles.",nameof(profiles));
            policy.fishingTrapResponsibilityHandoverEnabled=true;
            policy.ContentFingerprint=FishingTrapHandoverFingerprint(policy.ContentFingerprint,policy.fishingTrapProfiles);
            return policy;
        }
        /// <summary>Historical schema35 authority used only to verify old save replay. New sessions
        /// must use schema37, which requires actual stock and physical equipment records.</summary>
        public static TestOnlySharedWorldPolicy WithLegacyFishingTrap(SharedFishingTrapFixture fishingTrap,uint seed=1)
        {
            if(fishingTrap==null)throw new ArgumentNullException(nameof(fishingTrap));
            var policy=new TestOnlySharedWorldPolicy(new SharedCombatFixture(seed:seed));
            policy.fishingTrap=fishingTrap;policy.fishingTrapProfiles=new[]{fishingTrap};policy.fishingTrapLegacy=true;
            policy.ContentFingerprint=LegacyFishingTrapFingerprint(policy.ContentFingerprint,fishingTrap);
            return policy;
        }
        /// <summary>Historical schema36 authority used to verify the bait/timing-only save projection.</summary>
        public static TestOnlySharedWorldPolicy WithBaitOnlyFishingTrap(SharedFishingTrapFixture fishingTrap,uint seed=1)
        {
            if(fishingTrap==null)throw new ArgumentNullException(nameof(fishingTrap));
            var policy=new TestOnlySharedWorldPolicy(new SharedCombatFixture(seed:seed));
            policy.fishingTrap=fishingTrap;policy.fishingTrapProfiles=new[]{fishingTrap};policy.fishingTrapBaitOnly=true;
            policy.ContentFingerprint=BaitOnlyFishingTrapFingerprint(policy.ContentFingerprint,fishingTrap);
            return policy;
        }
        public TestOnlySharedWorldPolicy(RepeatingCrossbowFixture rangedCombat,SharedCombatFixture combat,int walkingSpeed=30,
            ConditionCombatFixture conditions=null,params TacticalTerrainCell[] terrain)
            :this(combat,walkingSpeed,conditions,terrain)
        {
            if(combat==null||rangedCombat==null)throw new ArgumentException("Repeating crossbow combat requires its connected encounter and explicit shooter fixture.");
            this.rangedCombat=rangedCombat;ContentFingerprint=RepeatingCrossbowFixture.BindFingerprint(ContentFingerprint,rangedCombat);
        }
        private static void SyncCalendarBodies(Snapshot s)
        {
            foreach(var interval in s.WorldIntervals) {
                if (WorldTiming.ForActor(s, interval.ActorId).Id != s.WorldSchedule.Id) continue;
                int start=checked((int)interval.LastStart);var before=s.TacticalActors.Single(x=>x.ActorId==interval.ActorId);
                if(before.LastRegularStart!=start){
                    var carry=CampfireApproachProfile.IsSelected(s)?s.SourceApproach?.Entry?.Actors.SingleOrDefault(x=>x.ActorId==interval.ActorId):null;
                    bool first=carry!=null&&before.LastRegularStart<0&&start==carry.FirstTurnOrdinal;
                    ExpireSourceBolstering(s,interval.ActorId,start);
                    SoldierTacticalFeatures.ExpireStartMarker(s,interval.ActorId,start,s.Revision+1);
                    s.TacticalActors=s.TacticalActors.Select(x=>x.ActorId==interval.ActorId?new ActorTacticalRecord(x.ActorId,start,interval.ReactionAvailable):x).ToArray();
                    if(first)StartSourceApproachCarriedFeatures(s,interval.ActorId,start);
                    else CharacterAdvancementRules.RegularStart(s,interval.ActorId,start);
                    if(first)s.BonusActions=s.BonusActions.Select(x=>x.ActorId==interval.ActorId?new ActorBonusActionRecord(x.ActorId,start,carry.BonusActionAvailable):x).ToArray();
                    TestOnlySharedWorldPolicy.OverwatchRegularStart(s,interval.ActorId,start,s.Revision+1);
                }
                s.ActorMovement=s.ActorMovement.Select(x=>x.ActorId==interval.ActorId?new ActorMovementRecord(x.ActorId,x.BaseWalkingSpeed,start):x).ToArray();
            }
        }
        private static void ObserveCalendar(Snapshot s, bool completingExit = false)
        {
            var e=s.Encounter;if(e==null)return;
            if (completingExit && (WorldTiming.IsLaterActive(s) || PostRecoveryProfile.Active(s) || FerryWraithProfile.Active(s)) && ResolvedConflict(s) && !PendingCalendarChoice(s)) return;
            int slot=WorldTiming.EncounterOrdinal(s);
            if(slot!=e.TurnOrdinal)s.Encounter=e.ObserveIn(s,s.Revision+1,slot);
            if(s.InventoryCombat)s.InventoryTurnActor=s.Encounter.CurrentActor;
        }
        private static void PauseParticipantWork(Snapshot s,string actor)
        {
            PauseTemporaryCampConstructionForActor(s,actor);
            PauseFishingTrapForActor(s,actor);
            foreach(var job in s.FormulaWork.Where(x=>x.WorkerId==actor&&x.Status==FormulaWorkStatus.Working).ToArray())PauseFormula(s,job);
            foreach(var crop in s.Crops.Where(x=>x.Tasks.Any(t=>t.WorkerId==actor&&t.Status==CropWorkStatus.Working)).ToArray())CampGreens.Pause(s,crop.Id,actor);
            foreach(var fill in s.WaterFills.Where(x=>x.WorkerId==actor&&x.Status==WaterFillStatus.Working).ToArray())WaterFilling.Pause(s,fill);
            foreach(var intake in s.Intakes.Where(x=>x.ActorId==actor&&x.Status==IntakeStatus.Working).ToArray())OrdinaryInventory.Interrupt(s,intake,IntakeStatus.CombatInterrupted);
            foreach(var attempt in s.SupplyCacheAttempts.Where(x=>x.ActorId==actor&&x.Status==SupplyCacheAttemptStatus.Working).ToArray())InterruptSupplyCacheAttempt(s,attempt);
            foreach(var attempt in s.HarvestAttempts.Where(x=>x.WorkerId==actor&&x.Status==HarvestAttemptStatus.Working).ToArray())PauseHarvest(s,attempt);
        }
        private NativeCommandConstraintV1 CalendarEntryConstraintV1(Snapshot s,Command c)
        {
            if(CampfirePoisonProfile.IsSelected(s)) {var phase=SourcePoisonPhaseConstraint(s,c);if(phase!=null)return phase;}
            if(harvestPreservationTreatmentEnabled&&s.HarvestPreservationTreatmentAttempts.Any(x=>
                x.Status==HarvestPreservationTreatmentStatus.Working))return new NativeCommandConstraintV1("HarvestTreatmentInterruptionUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 259);
            if(s.RestIntervals.Any(x=>x.Status==RestIntervalStatus.Active))return new NativeCommandConstraintV1("RestInterruptionAuthorityUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 260);
            if(c.Inventory!=null||c.Combat!=null||c.Target!=""||c.X!=0||c.Y!=0||!s.WorldSchedule.Order.Contains(c.Actor))return new NativeCommandConstraintV1("InvalidSharedCombatEntry", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 261);
            if(s.InventoryCombat)return new NativeCommandConstraintV1("AlreadyInTacticalControl", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 262);
            if(s.LaterEncounter?.FirstExit!=null)return new NativeCommandConstraintV1("FixedConflictAlreadyResolved", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 263);
            if(s.WorldTraversals.Length!=0)return new NativeCommandConstraintV1("OffGridCombatEntryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 264);
            if(s.WorldSchedule.ProcessedSlot>=int.MaxValue)return new NativeCommandConstraintV1("CombatCalendarCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 265);
            if(routeMotionFixture!=null&&s.RouteTravelSpatial.Any(x=>!x.Detached
                &&(x.X.Denominator!=1||x.Y.Denominator!=1)))return new NativeCommandConstraintV1("OffGridCombatEntryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 267);
            return null;
        }

        private string EnterCalendarCombat(Snapshot s,Command c)
        => EnterCalendarCombatFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 EnterCalendarCombatFailureV1(Snapshot s,Command c)
        {
            var entryFailure=CalendarEntryConstraintV1(s,c);if(entryFailure!=null)return entryFailure;
            if(routeTravelFixture!=null)
                foreach(var travel in s.RouteTravels.Where(x=>x.Status==ExpeditionRouteTravelStatus.Moving).ToArray())
                    SetRouteTravel(s,travel.With(travel.NominalEffort,ExpeditionRouteTravelStatus.Paused));
            if(routeMotionFixture!=null)
                foreach(var spatial in s.RouteTravelSpatial.Where(x=>!x.Detached).ToArray())
                    SetRouteSpatial(s,spatial.With(spatial.X,spatial.Y,true));
            if(CampfirePoisonProfile.IsSelected(s))s.SourcePoison=s.SourcePoison.WithEntry(c.Id,s.Revision+1,s.RuleClock);
            if(s.Encounter==null)s.Encounter=new FixedEncounterRecord("world.fixed-conflict",s.WorldSchedule.Origin,s.WorldSchedule.Order,new[]{s.Revision+1},new[]{(int)s.WorldSchedule.ProcessedSlot});
            foreach(string actor in s.WorldSchedule.Order)PauseParticipantWork(s,actor);
            // Starts have already been processed by shared advancement. Do not replay one here.
            s.InventoryCombat=true;s.InventoryTurnActor=s.Encounter.CurrentActor;s.InventoryInteractions=Interval(s,s.Encounter.CurrentActor).Interactions;
            ReconcileExpeditionBill(s);
            ReconcileNextCharterPlan(s);
            if(miningAssistanceEnabled)PauseIncompatibleMining(s);
            PauseIncompatibleTemporaryCampConstruction(s);
            PauseIncompatibleCacheExcavation(s);
            PauseIncompatibleRemedies(s);PauseIncompatibleRepairs(s);PauseIncompatibleManufacturing(s);PauseIncompatibleRecipe347(s);
            PauseIncompatibleHarvesting(s);ProduceSourceMercyStart(s,c);return null;
        }
        internal static bool PendingCalendarChoice(Snapshot s)=>s.SourceWard?.ShieldPending==true||PendingCalendarChoiceAfterSanctuaryV1(s,null);
        // Only the exact immutable admission being answered is virtually completed. Every
        // other choice remains pending; execution calls the ordinary null-context wrapper.
        private static bool PendingCalendarChoiceAfterSanctuaryV1(Snapshot s,SanctuaryAdmissionRecord completingSanctuary)
            =>s.SourceSmite?.PendingHit!=null||CampfireSmiteProfile.PendingAllocation(s)!=null
            ||s.MercyPending!=null||PendingSanctuary(s)!=null&&!ReferenceEquals(PendingSanctuary(s),completingSanctuary)
            ||s.MeleeAttacks.Any(x=>x.Pending)||TestOnlyClubAttackPolicy.PendingMove(s)!=null
            ||TestOnlyClubAttackPolicy.CurrentPressOffer(s)!=null||s.OverwatchOffers.Any(x=>x.Status==OverwatchOfferStatus.Pending)
            ||s.ReadyOccurrences.Any(x=>x.Status==ReadyOccurrenceStatus.Pending)
            ||s.OverwatchRiderChoices.Any(x=>x.Status==OverwatchRiderChoiceStatus.Pending)||PendingCommandStepOffer(s)!=null
            ||s.InventoryCombat&&s.HuntingTrapTriggers.Any(x=>x.Status==HuntingTrapTriggerStatus.Pending)
            ||s.DefensiveFormations.Any(x=>x.Active&&x.Shifts.Any(y=>y.Status==DefensiveFormationShiftStatus.AwaitingResponse
                ||y.Status==DefensiveFormationShiftStatus.Moving));
        private static bool ResolvedConflict(Snapshot s)
        {
            if (CampfireCompletionProfile.IsSelected(s)) return CampfireApproachProfile.SideEliminated(s);
            if (s.ContentFingerprint.StartsWith("TEST_ONLY.campfire-v1-", StringComparison.Ordinal))
                return CampfireAmbushScenario.Enemies.All(id => s.Lives.Single(x => x.ActorId == id).Dead)
                    || CampfireAmbushScenario.Party.All(id => s.Lives.Single(x => x.ActorId == id).Dead);
            string opponent = FerryWraithProfile.Active(s) ? FerryWraithProfile.Actor : PostRecoveryProfile.Active(s) ? PostRecoveryEncounterDefinition.Actor : WorldTiming.IsLaterActive(s) ? s.LaterEncounter.Definition.DefenderId : AdditionalTacticalActor.Id;
            return s.Lives.Single(x => x.ActorId == opponent).Dead;
        }
        private static bool UsesUnimplementedCalendarRouteV1(CommandKind kind)
            => TestOnlyFillingPolicy.IsWaterFillCommand(kind) || kind==CommandKind.CancelExplorationSearch
                || kind==CommandKind.StartMining || kind==CommandKind.PauseMining || kind==CommandKind.ResumeMining;

        // These kinds have no tactical leaf. All intervening response branches reject them
        // before effects. Share that exact native rejection path with current-state reads.
        private NativeCommandConstraintV1 UnimplementedCalendarConstraintV1(Snapshot s,Command c)
            =>CalendarNonResponsePrefixConstraintV1(s,c) ?? UnsupportedCalendarInventoryConstraintV1();

        private static NativeCommandConstraintV1 UnsupportedCalendarInventoryConstraintV1()
            =>new NativeCommandConstraintV1("ClubCommandNotImplemented",
                "engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs",158);

        private NativeCommandConstraintV1 CalendarNonResponsePrefixConstraintV1(Snapshot s,Command c)
            =>CalendarPendingNonResponseConstraintV1(s,c)??CalendarActorConstraintV1(s,c);
        private static NativeCommandConstraintV1 CalendarActorConstraintV1(Snapshot s,Command c)
        {
            if(!s.Encounter.Order.Contains(c.Actor))return new NativeCommandConstraintV1("ActorOutsideEncounter", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 407);
            return null;
        }
        private NativeCommandConstraintV1 CalendarPendingNonResponseConstraintV1(Snapshot s,Command c)
        {
            if(PendingDefensiveFormationShift(s)!=null)return new NativeCommandConstraintV1("DefensiveFormationChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 303);
            if(PendingCommandStepOffer(s)!=null)return new NativeCommandConstraintV1("CommandStepChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 314);
            if(s.OverwatchRiderChoices.Any(x=>x.Status==OverwatchRiderChoiceStatus.Pending))return new NativeCommandConstraintV1("OverwatchRiderChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 323);
            if(TestOnlyClubAttackPolicy.PendingMove(s)==null) {
                var postStep=NextPostStepChoice(s);
            if(postStep==PostStepChoiceKind.Ready)return new NativeCommandConstraintV1("ReadyActionChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 335);
            if(postStep==PostStepChoiceKind.Overwatch)return new NativeCommandConstraintV1("OverwatchChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 346);
            }
            if(HasMovingDefensiveFormation(s))return new NativeCommandConstraintV1("DefensiveFormationContinuationPending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 363);
            return null;
        }
        private NativeCommandConstraintV1 CalendarInventoryConstraintV1(Snapshot s,Command c)
        {
            var prefix=CalendarNonResponsePrefixConstraintV1(s,c);if(prefix!=null)return prefix;
            if(c.Kind==CommandKind.PortionInventory||s.SchemaVersion<Snapshot.SupplyCacheSchema)return UnsupportedCalendarInventoryConstraintV1();
                if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 432);
                if(c.Actor!=s.Encounter.CurrentActor)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 433);
                if(!CapableWorker(s,c.Actor))return new NativeCommandConstraintV1("WorkerCannotPerformTask", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 434);
                if(AvailableHands(s,c.Actor)<1)return new NativeCommandConstraintV1("HandlingHandRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 435);
                var interval=Interval(s,c.Actor);
                if(s.InventoryInteractions!=interval.Interactions)return new NativeCommandConstraintV1("TacticalInteractionLedgerMismatch", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 437);
                if(interval.Interactions>=2)return new NativeCommandConstraintV1("InteractionBudgetUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 438);
                if(interval.Interactions==1&&interval.ActionSpent)return new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 439);
                if(interval.Interactions==1&&!Permissions(s,c.Actor).Action)return new NativeCommandConstraintV1("ConditionPreventsAction", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 440);
            return null;
        }
        private string ResolveCalendarInventory(Snapshot s,Command c)
        => ResolveCalendarInventoryFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveCalendarInventoryFailureV1(Snapshot s,Command c)
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.Resolver);
            var failure=CalendarInventoryConstraintV1(s,c);if(failure!=null)return failure;
                NativeResolutionFailureV1 handling=inventory.ResolveFailureV1(s,c);if(handling!=null)return handling;
                var spent=Interval(s,c.Actor).SpendInteraction();SetInterval(s,spent);s.InventoryInteractions=spent.Interactions;
                PauseIncompatibleWork(s);return null;
        }


        private NativeCommandConstraintV1 CalendarEndConstraintV1(Snapshot s,Command c)
        {
                if(c.Inventory!=null||c.Combat!=null||c.X!=0||c.Y!=0||c.Actor!=s.Encounter.CurrentActor||c.Target!=s.Encounter.CurrentTurnId)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 385);
                if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 386);
                var hazardFailure=SourceCampfireHazardRules.NextStartCapacity(s);if(hazardFailure!=null)return hazardFailure;
                bool exit=c.Kind==CommandKind.EndFixedEncounter;
                if(exit&&!ResolvedConflict(s))return new NativeCommandConstraintV1("ConflictNotResolved", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 388);
                if(TestOnlyClubAttackPolicy.Aware(s,c.Actor)&&!TestOnlyClubAttackPolicy.HasStance(s))return new NativeCommandConstraintV1("StanceRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 389);
                var schedule = WorldTiming.ForEncounter(s);
                if(schedule.ProcessedSlot>=int.MaxValue-1)return new NativeCommandConstraintV1("CombatCalendarCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 391);
                // Ordinary exits retain the observed next start. Later encounter exits
                // archive the outgoing start instead (see ObserveCalendar).
                bool recordsStart = !exit || !(WorldTiming.IsLaterActive(s) || PostRecoveryProfile.Active(s) || FerryWraithProfile.Active(s));
                var capacity=CombatHistoryCapacity.For(s);
                if(recordsStart && s.Encounter.StartRevisions.Count>=(exit?capacity.Turns:capacity.TurnsBeforeExit))return new NativeCommandConstraintV1("EncounterHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 392);
            return null;
        }
        private static NativeCommandConstraintV1 CalendarMobileConstraintV1(Command c)
        {
            if(c.Kind==CommandKind.SelectCombatStance&&c.Combat?.Stance==(int)CombatStance.Mobile)return new NativeCommandConstraintV1("SharedMobileDistanceNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 408);
            return null;
        }
        private static NativeCommandConstraintV1 CalendarDashConstraintV1(Snapshot s,Command c)
        {
                if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 413);
                if(c.Inventory!=null||c.Combat!=null||c.X!=0||c.Y!=0||c.Actor!=s.Encounter.CurrentActor||c.Target!=s.Encounter.CurrentTurnId)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 414);
                if(Interval(s,c.Actor).ActionSpent)return new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 415);
            return null;
        }
        private NativeCommandConstraintV1 BasicCalendarActionConstraintV1(Snapshot s,Command c)
        {
            var failure=CalendarPendingNonResponseConstraintV1(s,c);if(failure!=null)return failure;
            if(c.Kind==CommandKind.EndRegularTurn||c.Kind==CommandKind.EndFixedEncounter)return CalendarEndConstraintV1(s,c);
            failure=CalendarActorConstraintV1(s,c)??CalendarMobileConstraintV1(c);if(failure!=null)return failure;
            if(c.Kind==CommandKind.EncounterDash)return CalendarDashConstraintV1(s,c)??AssessDashPaymentConstraintV1(s,c.Actor,false);
            return bodies.AssessBasicActionConstraintV1(s,c);
        }

        private static NativeCommandConstraintV1 CalendarMeleeTargetConstraintV1(Snapshot s,Command c)
        {
            if (IsRegularMeleeKindV1(c.Kind) && !s.Encounter.Order.Contains(c.Target))
                return s.Reinforcement?.Pending == true && c.Target == s.Reinforcement.Definition.CompanionId
                    ? new NativeCommandConstraintV1("ReinforcementPreAdmissionCombatUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 411) : new NativeCommandConstraintV1("TargetOutsideEncounter", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 411);
            return null;
        }
        private static NativeCommandConstraintV1 CalendarMeleeZoneConstraintV1(Snapshot s,Command c)
        {
            if(IsRegularMeleeKindV1(c.Kind)&&AttackingFromActiveOverwatchZone(s,c.Actor,c.Target))
                return new NativeCommandConstraintV1("OverwatchAttackTriggerNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 446);
            return null;
        }
        private NativeCommandConstraintV1 MeleeCalendarConstraintV1(Snapshot s,Command c)
            =>CalendarPendingNonResponseConstraintV1(s,c)??CalendarActorConstraintV1(s,c)
                ??CalendarMeleeTargetConstraintV1(s,c)??CalendarMeleeZoneConstraintV1(s,c)
                ??bodies.AssessRegularMeleeConstraintV1(s,c);
        private NativeCommandConstraintV1 CalendarRepositionChoiceConstraintV1(Snapshot s)
        {
                if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 419);
            return null;
        }
        private NativeCommandConstraintV1 CalendarDesignationChoiceConstraintV1(Snapshot s)
        {
                if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 426);
            return null;
        }
        private NativeCommandConstraintV1 CalendarReinforcementTriggerConstraintV1(Snapshot s,Command c)
        {
            if (s.Reinforcement?.Pending == true && ReinforcementEdge(s) != null
                && (c.Kind == CommandKind.Ready || c.Kind == CommandKind.DesignateOverwatch))
                return new NativeCommandConstraintV1("ReinforcementApproachTriggerUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 424);
            return null;
        }
        private NativeCommandConstraintV1 TacticalDeclarationCalendarConstraintV1(Snapshot s,Command c)
        {
            var failure=CalendarPendingNonResponseConstraintV1(s,c)??CalendarActorConstraintV1(s,c)??CalendarMobileConstraintV1(c);
            if(failure!=null)return failure;
            if(c.Kind==CommandKind.ActivateTacticalReposition)return CalendarRepositionChoiceConstraintV1(s)
                ??CharacterAdvancementRules.AssessTacticalRepositionConstraintV1(s,c,out _,out _);
            failure=CalendarReinforcementTriggerConstraintV1(s,c);if(failure!=null)return failure;
            if(c.Kind==CommandKind.DesignateOverwatch)return CalendarDesignationChoiceConstraintV1(s)??AssessOverwatchDesignationConstraintV1(s,c,out _);
            if(c.Kind==CommandKind.Ready)return AssessReadyDeclarationConstraintV1(s,c);
            if(c.Kind==CommandKind.CurePeriodicRider)return AssessPeriodicMedicineConstraintV1(s,c,out _,out _,out _,out _);
            return bodies.AssessBodyMovementConstraintV1(s,c);
        }
        private static NativeCommandConstraintV1 CalendarFormationPendingKindConstraintV1(Command c)
        {
            if(c.Kind!=CommandKind.RespondDefensiveFormation)return new NativeCommandConstraintV1("DefensiveFormationChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 303);
            return null;
        }
        private static NativeCommandConstraintV1 CalendarNoFormationResponseConstraintV1(Command c)
        {
            if(c.Kind==CommandKind.RespondDefensiveFormation)return new NativeCommandConstraintV1("NoPendingDefensiveFormationChoice", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 311);
            return null;
        }
        private static NativeCommandConstraintV1 CalendarCommandStepPendingKindConstraintV1(Command c)
        {
            if(c.Kind!=CommandKind.RespondCommandStep)return new NativeCommandConstraintV1("CommandStepChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 314);
            return null;
        }
        private static NativeCommandConstraintV1 CalendarNoCommandStepResponseConstraintV1(Command c)
        {
            if(c.Kind==CommandKind.RespondCommandStep)return new NativeCommandConstraintV1("NoPendingCommandStepChoice", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 319);
            return null;
        }
        private NativeCommandConstraintV1 FormationCommandCalendarConstraintV1(Snapshot s,Command c)
        {
            if(PendingDefensiveFormationShift(s)!=null)return CalendarFormationPendingKindConstraintV1(c)
                ??AssessDefensiveFormationResponseConstraintV1(s,c,out _,out _);
            var failure=CalendarNoFormationResponseConstraintV1(c);if(failure!=null)return failure;
            if(PendingCommandStepOffer(s)!=null)return CalendarCommandStepPendingKindConstraintV1(c)
                ??AssessCommandStepResponseConstraintV1(s,c,out _);
            failure=CalendarNoCommandStepResponseConstraintV1(c);if(failure!=null)return failure;
            if(c.Kind==CommandKind.OfferCommandStep)return AssessCommandStepOfferConstraintV1(s,c,out _);
            return CalendarPendingNonResponseConstraintV1(s,c)??AssessDefensiveFormationConstraintV1(s,c,out _);
        }
        private static NativeCommandConstraintV1 CalendarRiderPendingKindConstraintV1(Command c)
        {
            if(c.Kind!=CommandKind.ResolveOverwatchRider)return new NativeCommandConstraintV1("OverwatchRiderChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 323);
            return null;
        }
        private static NativeCommandConstraintV1 CalendarReadyPendingKindConstraintV1(Command c)
        {
            if(c.Kind!=CommandKind.RespondReady)return new NativeCommandConstraintV1("ReadyActionChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 335);
            return null;
        }
        private static NativeCommandConstraintV1 CalendarOverwatchPendingKindConstraintV1(Command c)
        {
            if(c.Kind!=CommandKind.RespondOverwatch)return new NativeCommandConstraintV1("OverwatchChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 346);
            return null;
        }
        private NativeCommandConstraintV1 ReactionCalendarConstraintV1(Snapshot s,Command c,bool sanctuaryPreflight)
        {
            if(PendingDefensiveFormationShift(s)!=null)return CalendarFormationPendingKindConstraintV1(c);
            if(PendingCommandStepOffer(s)!=null)return CalendarCommandStepPendingKindConstraintV1(c);
            if(s.OverwatchRiderChoices.Any(x=>x.Status==OverwatchRiderChoiceStatus.Pending))return CalendarRiderPendingKindConstraintV1(c);
            if(TestOnlyClubAttackPolicy.PendingMove(s)==null) {
                var postStep=NextPostStepChoice(s);
                if(postStep==PostStepChoiceKind.Ready)return CalendarReadyPendingKindConstraintV1(c);
                if(postStep==PostStepChoiceKind.Overwatch)return CalendarOverwatchPendingKindConstraintV1(c);
            }
            // These three response kinds are expressly allowed during a moving formation.
            return CalendarActorConstraintV1(s,c)??CalendarMobileConstraintV1(c)
                ??CalendarMeleeTargetConstraintV1(s,c)??CalendarReinforcementTriggerConstraintV1(s,c)
                ??CalendarMeleeZoneConstraintV1(s,c)??bodies.AssessReactionInitialConstraintV1(s,c,sanctuaryPreflight);
        }
        private static NativeCommandConstraintV1 CalendarClockConstraintV1(Command c)
        {
            if(c.Kind==CommandKind.AdvanceClock)return new NativeCommandConstraintV1("TacticalDecisionClockPaused", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs", 300);
            return null;
        }
        private string ResolveCalendarCombat(Snapshot s, Command c, bool assessTactical = false)
        => ResolveCalendarCombatFailureV1(s,c,assessTactical)?.Code;

        private NativeResolutionFailureV1 ResolveCalendarCombatFailureV1(Snapshot s, Command c, bool assessTactical = false)
        {
            if(IsPhysicalInventoryKindV1(c.Kind))return ResolveCalendarInventoryFailureV1(s,c);
            if(UsesUnimplementedCalendarRouteV1(c.Kind))return UnimplementedCalendarConstraintV1(s,c);
            var clockFailure=CalendarClockConstraintV1(c);if(clockFailure!=null)return clockFailure;
            var formationResponse=PendingDefensiveFormationShift(s);
            if(formationResponse!=null) {
                var failureFormationPendingKind=CalendarFormationPendingKindConstraintV1(c);if(failureFormationPendingKind!=null)return failureFormationPendingKind;
                NativeResolutionFailureV1 formationError=ResolveDefensiveFormationResponseFailureV1(s,c);
                if(formationError==null) {
                    NativeResolutionFailureV1 formationTriggerError=QueueCompletedMovementOverwatchFailureV1(s)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);if(formationTriggerError!=null)return formationTriggerError;
                    NormalizePendingOverwatchOffers(s);NormalizePendingReadyOccurrences(s);FinishDefensiveFormationContinuation(s,c.Id);
                }
                return formationError;
            }
            var failureNoFormationResponse=CalendarNoFormationResponseConstraintV1(c);if(failureNoFormationResponse!=null)return failureNoFormationResponse;
            var commandStep=PendingCommandStepOffer(s);
            if(commandStep!=null) {
                var failureCommandStepPendingKind=CalendarCommandStepPendingKindConstraintV1(c);if(failureCommandStepPendingKind!=null)return failureCommandStepPendingKind;
                NativeResolutionFailureV1 stepError=ResolveCommandStepResponseFailureV1(s,c);
                if(stepError==null){NativeResolutionFailureV1 queued=QueueCompletedMovementOverwatchFailureV1(s)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);if(queued!=null)return queued;NormalizePendingOverwatchOffers(s);NormalizePendingReadyOccurrences(s);}
                return stepError;
            }
            var failureNoCommandStepResponse=CalendarNoCommandStepResponseConstraintV1(c);if(failureNoCommandStepResponse!=null)return failureNoCommandStepResponse;
            if(c.Kind==CommandKind.OfferCommandStep)return ResolveCommandStepOfferFailureV1(s,c);
            var riderChoice=s.OverwatchRiderChoices.SingleOrDefault(x=>x.Status==OverwatchRiderChoiceStatus.Pending);
            if(riderChoice!=null) {
                var riderKindFailure=CalendarRiderPendingKindConstraintV1(c);if(riderKindFailure!=null)return riderKindFailure;
                NativeResolutionFailureV1 riderError=ResolveOverwatchRiderChoiceFailureV1(s,c);if(riderError!=null)return riderError;
                NormalizePendingReadyOccurrences(s);ResolveOrderedHuntingTrapTrigger(s,c);
                bodies.ContinueTacticalFlow(s);NativeResolutionFailureV1 queueError=QueueCompletedMovementOverwatchFailureV1(s)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);if(queueError!=null)return queueError;
                NormalizePendingOverwatchOffers(s);NormalizePendingReadyOccurrences(s);
                FinishDefensiveFormationContinuation(s,c.Id);
                return null;
            }
            var pendingMove=TestOnlyClubAttackPolicy.PendingMove(s);
            if(pendingMove==null) {
                var postStep=NextPostStepChoice(s);
                if(postStep==PostStepChoiceKind.Ready) {
                    var readyKindFailure=CalendarReadyPendingKindConstraintV1(c);if(readyKindFailure!=null)return readyKindFailure;
                    NativeResolutionFailureV1 readyError=ResolveReadyResponseFailureV1(s,c);if(readyError!=null)return readyError;
                    NormalizePendingReadyOccurrences(s);ResolveOrderedHuntingTrapTrigger(s,c);
                    if(!s.MeleeAttacks.Any(x=>x.Pending)) {
                        bodies.ContinueTacticalFlow(s);NativeResolutionFailureV1 queueError=QueueCompletedMovementOverwatchFailureV1(s)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);if(queueError!=null)return queueError;
                        NormalizePendingOverwatchOffers(s);NormalizePendingReadyOccurrences(s);
                        ResolveOrderedHuntingTrapTrigger(s,c);FinishDefensiveFormationContinuation(s,c.Id);
                    }
                    return null;
                }
                if(postStep==PostStepChoiceKind.Overwatch) {
                    var overwatchKindFailure=CalendarOverwatchPendingKindConstraintV1(c);if(overwatchKindFailure!=null)return overwatchKindFailure;
                    NativeResolutionFailureV1 responseError=ResolveOverwatchResponseFailureV1(s,c);if(responseError!=null)return responseError;
                    NormalizePendingReadyOccurrences(s);ResolveOrderedHuntingTrapTrigger(s,c);
                    if(!s.OverwatchRiderChoices.Any(x=>x.Status==OverwatchRiderChoiceStatus.Pending)) {
                        bodies.ContinueTacticalFlow(s);NativeResolutionFailureV1 queueError=QueueCompletedMovementOverwatchFailureV1(s)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);if(queueError!=null)return queueError;
                        NormalizePendingOverwatchOffers(s);NormalizePendingReadyOccurrences(s);
                        ResolveOrderedHuntingTrapTrigger(s,c);
                        FinishDefensiveFormationContinuation(s,c.Id);
                    }
                    return null;
                }
                if(postStep==PostStepChoiceKind.Press&&c.Kind==CommandKind.RespondOverwatch)return NativeResolutionFailureV1.AtOrigin("EarlierPostStepChoicePending","engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs",357);
            } else if(c.Kind==CommandKind.RespondOverwatch)return NativeResolutionFailureV1.AtOrigin("OpportunityChoicePending","engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs",358);
            if(c.Kind==CommandKind.RespondReady)return NativeResolutionFailureV1.AtOrigin("NoPendingReadyChoice","engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs",359);
            if(c.Kind==CommandKind.RespondOverwatch)return NativeResolutionFailureV1.AtOrigin("NoPendingOverwatchChoice","engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs",360);
            if(c.Kind==CommandKind.ResolveOverwatchRider)return NativeResolutionFailureV1.AtOrigin("NoPendingOverwatchRiderChoice","engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs",361);
            if(HasMovingDefensiveFormation(s)&&c.Kind!=CommandKind.RespondOpportunityAttack&&c.Kind!=CommandKind.RespondPress
                &&c.Kind!=CommandKind.ResolveKnockout)return NativeResolutionFailureV1.AtOrigin("DefensiveFormationContinuationPending","engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs",363);
            if(c.Kind==CommandKind.TacticalAssessment)return ResolveTacticalAssessmentFailureV1(s,c);
            if(c.Kind==CommandKind.ActivateDefensiveFormation)return ResolveDefensiveFormationFailureV1(s,c);
            if(c.Kind==CommandKind.SuppressionFire) {
                NativeResolutionFailureV1 error=ResolveSuppressionFireFailureV1(s,c);if(error==null)NormalizePendingOverwatchOffers(s);return error;
            }
            if(c.Kind==CommandKind.SniperShot||c.Kind==CommandKind.AttackRepeatingCrossbow||c.Kind==CommandKind.ReloadRepeatingCrossbow
                ||c.Kind==CommandKind.WarningShot||c.Kind==CommandKind.CoveringFire) {
                NativeResolutionFailureV1 error=ResolveRepeatingCrossbowFailureV1(s,c);if(error==null)NormalizePendingOverwatchOffers(s);return error;
            }
            if(c.Kind==CommandKind.DispatchConditionEvent) {
                if(PendingCalendarChoice(s))return "TacticalChoicePending";
                var approach = ReinforcementEdge(s);
                if (approach?.ActorId == c.Actor && approach.DistanceFeet != default) {
                    var application = conditions?.Events.SingleOrDefault(x => x.Operation.Id == c.Target
                        && x.Target == c.Actor)?.Operation.Application;
                    if (application?.Kind == "Unconscious" || application?.Kind == "Prone")
                        return NativeResolutionFailureV1.AtOrigin("OffGridPhysicalConsequenceUnsupported","engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs",380);
                }
                NativeResolutionFailureV1 error=bodies.ResolveFailureV1(s,c);if(error==null){PauseIncompatibleWork(s);NormalizePendingOverwatchOffers(s);}return error;
            }
            if(c.Kind==CommandKind.EndRegularTurn||c.Kind==CommandKind.EndFixedEncounter) {
                var endFailure=CalendarEndConstraintV1(s,c);if(endFailure!=null)return endFailure;
                bool exit=c.Kind==CommandKind.EndFixedEncounter;
                var schedule=WorldTiming.ForEncounter(s);
                if (assessTactical) return null;
                var outgoing = s.Encounter;
                ExpireOverwatchSnares(s,c.Actor,outgoing.TurnOrdinal,s.Revision+1);
                if(c.Actor==CampfireSourceRosterContent.Cleric&&SourceChantRules.ReadyToMaintain(s))SourceChantRules.End(s);
                EndWardTurn(s,c.Actor);
                CharacterAdvancementRules.EndRegularTurn(s,c.Actor,outgoing.TurnOrdinal);
                NativeResolutionFailureV1 timeFailure=AdvanceToFailureV1(s,schedule.Start(schedule.ProcessedSlot+1),exit,c);
                if(timeFailure!=null)return timeFailure.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                if(s.ManufacturingAdvance!=null || s.Encounter==null)return null;
                CompleteSourceApproachFirstEnd(s,c,outgoing.TurnOrdinal);
                BeginWardTurn(s,s.Encounter.CurrentActor);
                s.InventoryInteractions=Interval(s,s.Encounter.CurrentActor).Interactions;
                SourceCampfireHazardRules.OwnStart(s);
                ProduceSourceMercyStart(s,c);
                // Time and consequences are committed even if the exit predicate no longer holds.
                if(exit&&ResolvedConflict(s)&&!PendingCalendarChoice(s)){
                    s.InventoryCombat=false;s.InventoryTurnActor="";s.InventoryInteractions=0;CharacterAdvancementRules.TacticalExit(s);
                    SourceChantRules.End(s);
                    if(s.SourceWard!=null){
                        s.SourceWard.EndSanctuary();
                        BeginWardTurn(s,WardCaster);
                    }
                    RecordActualCombatExit(s, outgoing, c);
                } else if(exit&&CampfireCompletionProfile.IsSelected(s)) {
                    // A settled Start can create a mandatory response. Preserve
                    // its receipt, any required stance, and the actual exit. A
                    // rejected candidate leaves the pre-command clock/RNG intact.
                    var capacity=CombatHistoryCapacity.For(s);
                    int followUp=PendingCalendarChoice(s)?1:0;
                    if(TestOnlyClubAttackPolicy.Aware(s,s.Encounter.CurrentActor)&&!TestOnlyClubAttackPolicy.HasStance(s))followUp++;
                    if(s.Encounter.StartRevisions.Count>=capacity.Turns
                        ||s.Receipts.Length+1+followUp>=capacity.Receipts)
                        return NativeResolutionFailureV1.AtOrigin("ContinuationCapacityReached",
                            "engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs",656)
                            .AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                }
                return null;
            }
            var actorFailure=CalendarActorConstraintV1(s,c);if(actorFailure!=null)return actorFailure;
            var mobileFailure=CalendarMobileConstraintV1(c);if(mobileFailure!=null)return mobileFailure;
            var targetFailure=CalendarMeleeTargetConstraintV1(s,c);if(targetFailure!=null)return targetFailure;
            if(c.Kind==CommandKind.EncounterDash) {
                var dashFailure=CalendarDashConstraintV1(s,c);if(dashFailure!=null)return dashFailure;
                return assessTactical?AssessDashPaymentFailureV1(s,c.Actor,false):PayRunFailureV1(s,c.Actor);
            }
            if(c.Kind==CommandKind.ActivateTacticalReposition) {
                var pendingChoice=CalendarRepositionChoiceConstraintV1(s);if(pendingChoice!=null)return pendingChoice;
                return CharacterAdvancementRules.ActivateTacticalRepositionFailureV1(s,c);
            }
            var triggerFailure=CalendarReinforcementTriggerConstraintV1(s,c);if(triggerFailure!=null)return triggerFailure;
            if(c.Kind==CommandKind.DesignateOverwatch) {
                var pendingChoice=CalendarDesignationChoiceConstraintV1(s);if(pendingChoice!=null)return pendingChoice;
                return ResolveOverwatchDesignationFailureV1(s,c);
            }
            if(c.Kind==CommandKind.Ready)return ResolveReadyDeclarationFailureV1(s,c);
            if(c.Kind==CommandKind.CurePeriodicRider)return ResolvePeriodicMedicineFailureV1(s,c);
            var zoneFailure=CalendarMeleeZoneConstraintV1(s,c);if(zoneFailure!=null)return zoneFailure;
            bool action=IsRegularMeleeKindV1(c.Kind)||c.Kind==CommandKind.Disengage||c.Kind==CommandKind.Dodge;
            NativeResolutionFailureV1 failure = bodies.ResolveFailureV1(s, c, assessTactical);
            if (failure != null || assessTactical) return failure;
            NativeResolutionFailureV1 triggerError=QueueCompletedMovementOverwatchFailureV1(s)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);if(triggerError!=null)return triggerError.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
            NormalizePendingOverwatchOffers(s);
            FinishDefensiveFormationContinuation(s,c.Id);
            if(action)SetInterval(s,PayActionWithEvidenceV1(s,Interval(s,c.Actor)));
            PauseIncompatibleWork(s);return null;
        }
    }
}
#endif
