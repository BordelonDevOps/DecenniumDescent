#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    public enum StructuralDamageKind { Bludgeoning, Piercing, Slashing, Acid, Cold, Fire, Force, Lightning, Necrotic, Poison, Psychic, Radiant, Thunder }
    /// <summary>Ordinary mundane object procedure, without unprovided special defenses. Compatibility
    /// must be established before resolution. No attack, target eligibility or repair work is granted.</summary>
    public static class ObjectStructureRules
    {
        public static int MaterialAc(ObjectMaterial material) => material == ObjectMaterial.ClothPaperRope ? 11 : material == ObjectMaterial.GlassCrystal ? 13
            : material == ObjectMaterial.WoodLeather ? 15 : material == ObjectMaterial.Stone ? 17 : material == ObjectMaterial.IronSteel ? 19 : throw new ArgumentException("Unknown material.");
        public static ObjectStructureRecord Damage(ObjectStructureRecord item, long amount, StructuralDamageKind kind, bool physicallyCompatible)
        {
            if (item == null || amount < 0 || !Enum.IsDefined(typeof(StructuralDamageKind), kind)) throw new ArgumentException("Invalid structural damage.");
            if (!physicallyCompatible || kind == StructuralDamageKind.Poison || kind == StructuralDamageKind.Psychic) return item;
            return item.WithHp(amount >= item.Hp ? 0 : item.Hp - amount);
        }
        public static RuleQuantity RepairMaterialsCopper(ObjectStructureRecord item) => new RuleQuantity(item.BaselineCopper, 4);
        public static RuleTime RepairLabor(ObjectStructureRecord item) => new RuleTime(checked(Math.Max(10, item.MaximumHp) * 360));
        public static bool RepairSucceeds(int natural, int modifier) => PlaytestRolls.TaskCheck(natural, modifier, 10).Degree >= TaskDegree.Success;
    }
    /// <summary>Pre-authored occurrence for consequence integration. Result is already settled by a
    /// preceding order, whose ingredients/quality roll are outside this fixture. Not a damage command.</summary>
    public sealed class CraftingMishapFact
    {
        public string Id { get; }
        public string LeadId { get; }
        public RuleTime At { get; }
        public int Result { get; }
        public string ToolId { get; }
        public string StationId { get; }
        public string TradeId { get; }
        public IReadOnlyList<string> Participants { get; }
        public CraftingMishapFact(string id, int result, string lead = TestOnlyPolicy.CompanionId, RuleTime at = default,
            string[] participants = null,string toolId=SharedCraftingFixture.ToolId,string stationId=SharedCraftingFixture.StationId,
            string tradeId=SharedCraftingFixture.TradeId)
        {
            if (!Validation.ValidId(id) || result < 1 || result > 6
                || lead != TestOnlyPolicy.ActorId && lead != TestOnlyPolicy.CompanionId
                ||!Validation.ValidId(toolId)||!Validation.ValidId(stationId)||!Validation.ValidId(tradeId)) throw new ArgumentException("Invalid supplied mishap fact.");
            var people = participants ?? new[] { lead };
            if (people.Length < 1 || people.Length > 3 || !people.Contains(lead) || people.Distinct().Count() != people.Length || people.Any(x => x != TestOnlyPolicy.ActorId && x != TestOnlyPolicy.CompanionId && x != AdditionalTacticalActor.Id)) throw new ArgumentException("Invalid participating workers.");
            Id = id; LeadId = lead; At = at; Result = result; ToolId=toolId;StationId=stationId;TradeId=tradeId;
            Participants = Array.AsReadOnly(people.ToArray());
        }
        internal string Key
        {
            get
            {
                string legacy=Id+"|"+LeadId+"|"+At+"|"+Result+"|"+string.Join(",",Participants);
                if(ToolId==SharedCraftingFixture.ToolId&&StationId==SharedCraftingFixture.StationId
                    &&TradeId==SharedCraftingFixture.TradeId)return legacy;
                return legacy+"|"+ToolId+"|"+StationId+"|"+TradeId+"|custom-target-v1";
            }
        }
    }
    public sealed class SharedCraftingFixture
    {
        public const string ToolId = "craft.alchemist-kit", StationId = TestOnlyCropPolicy.PlotId, TradeId = "Alchemy";
        public long HeroHp { get; }
        public long CompanionHp { get; }
        public int ToolHp { get; }
        public bool HeroProficient { get; }
        public IReadOnlyList<CraftingMishapFact> Events { get; }
        public SharedCraftingFixture(long heroHp = 26, long companionHp = 26, int toolHp = 5, bool heroProficient = false, params CraftingMishapFact[] events)
        {
            if (heroHp < 1 || heroHp > 26 || companionHp < 1 || companionHp > 26 || toolHp < 0 || toolHp > 5 || events == null
                || events.Length > 32 || events.Any(x => x == null) || events.Select(x => x.Id).Distinct().Count() != events.Length) throw new ArgumentException("Invalid crafting facts.");
            HeroHp = heroHp; CompanionHp = companionHp; ToolHp = toolHp; HeroProficient = heroProficient; Events = Array.AsReadOnly(events.ToArray());
        }
        internal string Key => "craft-consequences-v1|wood-load-bearing-case|ordinary-defenses|compatible-bludgeoning|Alchemy-acid|tool50gp8lbHP5|two-legal-watches|retain-remedy-labor|"
            + HeroHp + "|" + CompanionHp + "|" + ToolHp + "|" + HeroProficient + "|" + string.Join(";", Events.Select(x => x.Key));
    }
    public static class CraftingRestrictions
    {
        public static bool StationUseBlocked(Snapshot s, string station) => s.CraftingIncidents.Any(x => !x.Remedied && x.StationId == station && x.Result == 1);
        public static bool OrderWorkBlocked(Snapshot s, string station) => StationUseBlocked(s, station) || s.CraftingIncidents.Any(x => !x.Remedied && x.Result == 5 && x.StationId == station);
        public static bool NewOrderBlocked(Snapshot s, string lead, string station, string trade) => OrderWorkBlocked(s, station)
            || s.CraftingIncidents.Any(x => !x.Remedied && x.Result == 6 && x.LeadId == lead && x.TradeId == trade);
        public static bool CraftingCheckBlocked(Snapshot s, string tool) => s.Structures.Single(x => x.Id == tool).Broken || s.CraftingIncidents.Any(x => !x.Remedied && x.Result == 2 && x.ToolId == tool);
    }
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private SharedCraftingFixture crafting;
        private int SelectedSchema => sourceCampfire ? Snapshot.SharedCharacterAdvancementSchema
            : campfireAmbush ? Snapshot.SoldierTacticalTechniquesSchema
            : surpriseEntryBinding != null ? Snapshot.SurpriseEntrySchema
            : reengagementDefinition != null ? Snapshot.ReengagementSchema
            : retreatDefinition != null ? Snapshot.RetreatSchema
            : reinforcementDefinition != null ? Snapshot.ReinforcementSchema
            : laterEncounterDefinition != null ? Snapshot.LaterEncounterSchema
            : charterAttemptProfile != null ? Snapshot.CharterAttemptSchema
            : nextCharterAgreementProfile != null ? Snapshot.NextCharterAgreementSchema
            : nextCharterPlanProfile != null ? Snapshot.NextCharterPlanSchema
            : expeditionCloseProfile != null ? Snapshot.ExpeditionEpisodeCloseSchema
            : expeditionBillProfile != null ? Snapshot.ExpeditionBillSchema
            : havenMealProfile!=null ? Snapshot.HavenMealSchema
            : havenSaleProfile!=null ? Snapshot.HavenSaleSchema
            : havenAppraisalProfile!=null ? Snapshot.HavenAppraisalSchema
            : miningAssistanceEnabled ? Snapshot.MiningAssistantSchema
            : recipe347Fixture != null ? Snapshot.PortableCountedLotSchema
            : harvestPreservationExposureEnabled ? Snapshot.HarvestPreservationExposureSchema
            : harvestPreservationTreatmentEnabled ? Snapshot.HarvestPreservationTreatmentSchema
            : harvestPreservationEnabled ? Snapshot.HarvestPreservationSchema
            : portableStorageFixture != null ? Snapshot.PortableStorageSchema
            : expeditionCampConstructionProfile != null ? Snapshot.TemporaryCampConstructionSchema
            : expeditionCampSiteProfile != null ? Snapshot.ExpeditionCampUseSchema
            : expeditionPressureProfile != null ? Snapshot.ExpeditionPressureLifecycleSchema
            : havenCareProfile != null ? Snapshot.HavenCareSchema
            : moraleRestProfile != null ? Snapshot.MoraleRestSchema
            : strainRecoveryProfile != null ? Snapshot.ExpeditionStrainRecoverySchema
            : restDebtProfile != null ? Snapshot.RestDebtSchema
            : dailyProvisioning!=null ? Snapshot.DailyProvisioningSchema
            : characterAdvancement!=null&&characterAdvancement.LevelFourAdvancementEnabled ? Snapshot.SharedCharacterAdvancementSchema
            : routeReconnaissanceFixture!=null ? Snapshot.RouteReconnaissanceSchema
            : routeMappingWorkFixture!=null ? Snapshot.RouteMappingWorkSchema
            : readyActionEnabled ? Snapshot.ReadyActionSchema : cacheExcavationEnabled ? Snapshot.BuriedCacheSchema : dodgeActionEnabled ? Snapshot.DodgeSchema : huntingTrapFixture!=null ? Snapshot.HuntingTrapSchema
            : routeMappingFixture!=null ? Snapshot.RouteMappingSchema
            : routeMotionFixture!=null ? Snapshot.RouteObservationSchema
            : routeTravelFixture!=null ? Snapshot.ExpeditionRouteSchema
            : observationFixture!=null ? Snapshot.ObservationSchema
            : ordinaryReceptacles!=null ? Snapshot.OrdinaryReceptacleSchema
            : prospectingFixture!=null ? Snapshot.ProspectingSchema
            : miningFixture!=null ? (miningFixture.MiningToolCandidateProfiles.Length>0?Snapshot.MiningToolCandidateSchema
                :miningFixture.MineralPreparationProfiles.Length>0?Snapshot.MineralPreparationSchema
                :expeditionAssignmentsEnabled?Snapshot.MiningExpeditionAssignmentSchema
                :miningFixture.DestructiveAssayProfiles.Length>0?Snapshot.DestructiveMiningAssaySchema
                :miningFixture.AssayProfiles.Length>0?Snapshot.MiningAssaySchema:Snapshot.MiningSchema)
            : harvestFixture!=null ? harvestFixture.SchemaVersion
            : offCalendarActivityEnabled ? Snapshot.OffCalendarActivitySchema
            : expeditionAssignmentsEnabled ? Snapshot.ExpeditionAssignmentSchema
            : fishingTrap!=null ? (fishingTrapLegacy?Snapshot.FishingTrapLegacySchema
            :fishingTrapBaitOnly?Snapshot.FishingTrapBaitSchema
            :fishingTrapProfiles.Length>1?Snapshot.FishingStockSchema:Snapshot.FishingTrapSchema)
            : characterAdvancement!=null&&characterAdvancement.DefensiveFormationSchemaEnabled ? Snapshot.DefensiveFormationSchema
            : characterAdvancement!=null&&characterAdvancement.SuppressionFireSchemaEnabled ? Snapshot.SuppressionFireSchema
            : characterAdvancement!=null&&characterAdvancement.CommandStepSchemaEnabled ? Snapshot.CommandStepSchema
            : characterAdvancement!=null&&characterAdvancement.TacticalAssessmentSchemaEnabled ? Snapshot.TacticalAssessmentSchema
            : characterAdvancement!=null&&characterAdvancement.HistorySchemaEnabled ? Snapshot.CharacterAdvancementHistorySchema
            : soldierCharacterBuild != null&&soldierCharacterBuild.TacticalTechniquesEnabled ? Snapshot.SoldierTacticalTechniquesSchema
            : soldierCharacterBuild != null ? Snapshot.SoldierInitialBuildSchema
            : soldierInitialLoadout != null ? Snapshot.SoldierInitialLoadoutSchema
            : overwatchExecution != null ? Snapshot.OverwatchExecutionSchema
            : overwatchRuntime != null ? Snapshot.OverwatchSchema
            : overwatchFoundation != null ? Snapshot.SharedBonusActionSchema
            : periodicRider != null ? Snapshot.PeriodicRiderSchema
            : rangedCombat != null ? Snapshot.RepeatingCrossbowSchema
            : characterAdvancement != null ? Snapshot.CharacterAdvancementSchema
            : portableKit != null ? Snapshot.PortableEquipmentSchema
            : supplyCache != null ? Snapshot.SupplyCacheSchema
            : manufacturing != null ? Snapshot.ManufacturingSchema
            : repair != null ? Snapshot.RepairWorkSchema
            : crafting != null ? Snapshot.CraftingConsequenceSchema
            : research != null ? Snapshot.FormulaWorkSchema
            : connectedCombat == null ? Snapshot.SharedWorldSchema
            : Snapshot.CalendarCombatSchema;
        private static string CraftingFingerprint(string prior, SharedCraftingFixture facts)
        {
            using (var sha = SHA256.Create()) return "TEST_ONLY.crafting-v1-" + string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(prior + "|" + facts.Key)).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
        }
        /// <summary>Adds the existing TEST_ONLY crafting-incident authority to a composed connected
        /// world before initialization. Non-default actor HP must be selected by the root constructor.</summary>
        public TestOnlySharedWorldPolicy EnableCraftingConsequences(SharedCraftingFixture fixture)
        {
            if(initializationStarted)throw new InvalidOperationException("World initialization has already started.");
            if(fixture==null||crafting!=null)throw new ArgumentException("Supply one explicit crafting-consequence fixture.");
            if(connectedCombat==null)throw new InvalidOperationException("CraftingConsequencesRequireConnectedCombat");
            if(fixture.HeroHp!=26||fixture.CompanionHp!=26)
                throw new InvalidOperationException("Non-default fixture HP requires selecting crafting in the root constructor.");
            crafting=fixture;
            ContentFingerprint=CraftingFingerprint(ContentFingerprint,fixture);
            return this;
        }
        private void InitializeCrafting(Snapshot s)
        {
            if (crafting == null) return;
            s.Structures = new[] { new ObjectStructureRecord(SharedCraftingFixture.ToolId, "tools.alchemist-s-supplies", TestOnlyPolicy.CompanionId,
                TestOnlyPolicy.CompanionId, RepairSiteLocationId, ObjectMaterial.WoodLeather, 5, crafting.ToolHp, 5000, new RuleQuantity(8)) };
        }
        private static bool Dying(ActorLifeRecord life) => life.Hp == 0 && !life.Dead && !life.Stable && life.UsesDeathSaves;
        private static void ReconcileDyingCadences(Snapshot s)
        {
            if (s.SchemaVersion < Snapshot.CraftingConsequenceSchema) return;
            s.DyingCadences = s.DyingCadences.Where(x => WorldTiming.ForActor(s, x.ActorId) == null
                && Dying(s.Lives.Single(a => a.ActorId == x.ActorId))).ToArray();
            foreach (var life in s.Lives.Where(x => Dying(x) && WorldTiming.ForActor(s, x.ActorId) == null).OrderBy(x => x.ActorId, StringComparer.Ordinal))
                if (!s.DyingCadences.Any(x => x.ActorId == life.ActorId)) s.DyingCadences = s.DyingCadences.Concat(new[] { new DyingCadenceRecord(life.ActorId, s.RuleClock) }).ToArray();
        }
        private static RuleTime? NextDyingMarker(Snapshot s)
        {
            if (s.SchemaVersion < Snapshot.CraftingConsequenceSchema) return null;
            var deadlines = s.DyingCadences.Select(x => x.NextAt).ToList();
            foreach (var life in s.Lives.Where(Dying)) {
                var owner = WorldTiming.ForActor(s, life.ActorId);
                if (owner == null) continue;
                long ordinal = owner.LatestStart(life.ActorId, owner.ProcessedSlot);
                if (ordinal < 0) ordinal = owner.Order.ToList().IndexOf(life.ActorId);
                else ordinal = checked(ordinal + owner.Order.Count);
                deadlines.Add(owner.Start(ordinal));
            }
            return deadlines.Count == 0 ? (RuleTime?)null : deadlines.Min();
        }
        private static void ProcessSharedLifeMarkers(Snapshot s, long previousSlot, string deferredActor = null)
        {
            // Expiry and absolute Stable recovery have already run. At a tie, established calendar
            // actors precede unscheduled actors, whose stable identity supplies deterministic order.
            if (s.WorldSchedule.ProcessedSlot != previousSlot && s.WorldSchedule.Start(s.WorldSchedule.ProcessedSlot) == s.RuleClock) {
                string actor = s.WorldSchedule.Order[(int)(s.WorldSchedule.ProcessedSlot % s.WorldSchedule.Order.Count)];
                if (actor != deferredActor && WorldTiming.ForActor(s, actor).Id == s.WorldSchedule.Id)
                    SaveWorldLifeMarker(s, actor, s.WorldSchedule.Id, s.WorldSchedule.Origin, s.WorldSchedule.ProcessedSlot, checked((int)s.WorldSchedule.ProcessedSlot));
            }
            foreach (var cadence in s.DyingCadences.Where(x => x.NextAt == s.RuleClock).OrderBy(x => x.ActorId, StringComparer.Ordinal).ToArray()) {
                SaveWorldLifeMarker(s, cadence.ActorId, "outside.dying", cadence.Onset, cadence.NextOrdinal, -1);
                s.DyingCadences = s.DyingCadences.Select(x => x.ActorId == cadence.ActorId ? new DyingCadenceRecord(x.ActorId, x.Onset, x.NextOrdinal + 1) : x).ToArray();
            }
            ReconcileDyingCadences(s);
        }
        private static void ProcessDeferredOldLifeMarker(Snapshot s, long previousSlot, string actor)
        {
            var calendar = s.WorldSchedule;
            long slot = calendar.ProcessedSlot;
            if (slot != previousSlot && calendar.Start(slot) == s.RuleClock
                && calendar.Order[(int)(slot % calendar.Order.Count)] == actor)
                SaveWorldLifeMarker(s, actor, calendar.Id, calendar.Origin, slot, checked((int)slot));
        }

        private static void SaveWorldLifeMarker(Snapshot s, string actor, string calendar, RuleTime origin, long ordinal, int turnOrdinal)
        {
            long sequence = s.WorldLifeMarkers.Length + 1L;
            ActorLifeRules.SaveAtMarker(s, actor, turnOrdinal, sequence);
            if (s.LifeEvents.Count(x => x.Kind == LifeEventKind.DeathSave) == sequence)
                s.WorldLifeMarkers = s.WorldLifeMarkers.Concat(new[] { new WorldLifeMarkerRecord(actor, calendar, origin, ordinal, sequence, s.RuleClock) }).ToArray();
        }
        private static bool CraftingCommand(CommandKind kind) => kind == CommandKind.DispatchCraftingMishap || kind == CommandKind.StartCraftRemedy || kind == CommandKind.PauseCraftRemedy;
        private string ResolveCraftingConsequence(Snapshot s, Command c)
        => ResolveCraftingConsequenceFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveCraftingConsequenceFailureV1(Snapshot s, Command c)
        {
            if (crafting == null) return NativeResolutionFailureV1.AtOrigin("CraftingConsequencesNotSelected","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",241);
            if (c.Inventory != null || c.Combat != null || c.X != 0 || c.Y != 0) return NativeResolutionFailureV1.AtOrigin("InvalidCraftingConsequenceRequest","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",242);
            if (PendingCalendarChoice(s)) return NativeResolutionFailureV1.AtOrigin("TacticalChoicePending","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",243);
            if (c.Kind != CommandKind.DispatchCraftingMishap) return ResolveRemedyFailureV1(s, c);
            var fact = crafting.Events.SingleOrDefault(x => x.Id == c.Target && x.LeadId == c.Actor);
            if (fact == null) return NativeResolutionFailureV1.AtOrigin("UnknownCraftingMishap","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",246);
            if (s.CraftingIncidents.Any(x => x.Id == fact.Id)) return NativeResolutionFailureV1.AtOrigin("CraftingMishapAlreadyResolved","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",247);
            if (s.RuleClock != fact.At) return NativeResolutionFailureV1.AtOrigin("WrongCraftingMishapTime","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",248);
            return ApplyCraftingMishapFailureV1(s,fact,c);
        }
        private string ApplyCraftingMishap(Snapshot s,CraftingMishapFact fact,Command cause)
        => ApplyCraftingMishapFailureV1(s,fact,cause)?.Code;

        private NativeResolutionFailureV1 ApplyCraftingMishapFailureV1(Snapshot s,CraftingMishapFact fact,Command cause)
        {
            if (s.CraftingIncidents.Length == CraftingConsequenceValidation.MaxIncidents) return NativeResolutionFailureV1.AtOrigin("CraftingIncidentCapacityReached","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",253);
            if (s.WorldTraversals.Any(x => x.ActorId == fact.LeadId && x.DistanceFeet != default)) return NativeResolutionFailureV1.AtOrigin("OffGridPhysicalConsequenceUnsupported","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",254);
            var before = s.Lives.Single(x => x.ActorId == fact.LeadId);
            if (before.Dead) return NativeResolutionFailureV1.AtOrigin("CraftingLeadDead","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",256);
            if (fact.Result == 4 && !TestOnlyClubAttackPolicy.DamageConditionCapacity(s, fact.LeadId)) return NativeResolutionFailureV1.AtOrigin("ConditionHistoryCapacityReached","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",257);
            uint initial = s.RandomState; int d4 = 0, wound = 0, injury = 0; long damage = 0, words = 0;
            if (fact.Result == 3) {
                var kit = s.Structures.Single(x => x.Id == fact.ToolId);
                var after = ObjectStructureRules.Damage(kit, 1, StructuralDamageKind.Bludgeoning, true);
                s.Structures = s.Structures.Select(x => x.Id == kit.Id ? after : x).ToArray(); damage = kit.Hp - after.Hp;
            }
            if (fact.Result == 4) {
                var draw = DiceStream.Draw(s.RandomState, 4); d4 = draw.Value + 1; damage = d4;
                damage = CharacterAdvancementRules.ReduceIncomingDamage(s,fact.LeadId,damage);
                if (View(s, fact.LeadId).Has(ConditionKind.Petrified)) damage = PlaytestConditions.PetrifiedDamage(damage);
                var character = s.Characters.Single(x => x.ActorId == fact.LeadId);
                int constitutionSave=checked(CharacterRuleFacts.From(character).AbilityModifier(CharacterAbility.Constitution)
                    +CharacterAdvancementRules.SaveProficiencyBonus(s,fact.LeadId,"CON")
                    +ExpeditionStrainRules.Current(s,fact.LeadId).SavingThrowModifier);
                var result = AuraOfFaithRules.Damage(s,before,cause?.Id??fact.Id, damage, s.RuleClock, draw.NextState, constitutionSave);
                s.RandomState = result.NextRandomState; words = checked(draw.WordsConsumed + result.WordsConsumed); wound = result.WoundRoll?.Natural ?? 0; injury = result.InjuryD6 ?? 0;
                TestOnlyClubAttackPolicy.ApplyLife(s, before, result.Outcome.State);
            }
            var required = new RuleTime(fact.Result == 1 || fact.Result == 6 ? 3600 : fact.Result == 2 ? 7200 : fact.Result == 5 ? 3600 * fact.Participants.Count : 0);
            s.CraftingIncidents = s.CraftingIncidents.Concat(new[] { new CraftingIncidentRecord(fact.Id, fact.LeadId, fact.ToolId, fact.StationId,
                fact.TradeId, fact.Result, fact.Participants, s.Revision + 1, s.RuleClock, s.RuleClock, required, default, Array.Empty<string>(), d4, damage, wound, injury, initial, s.RandomState, words) }).ToArray();
            if(fact.Result==4)SettleSpellDamage(s,fact.LeadId,"",cause?.Id,damage,false);
            ReconcileDyingCadences(s); PauseIncompatibleWork(s); ReconcileTraversal(s); return null;
        }
        private static void PutIncident(Snapshot s, CraftingIncidentRecord incident) => s.CraftingIncidents = s.CraftingIncidents.Select(x => x.Id == incident.Id ? incident : x).ToArray();
        private static string RemedyJobId(CraftingIncidentRecord incident) => "craft.remedy." + incident.Revision.ToString(CultureInfo.InvariantCulture);
        private bool RemedyCapable(Snapshot s, CraftingIncidentRecord incident, string actor)
        {
            if (incident.Result == 2 && ActiveManufacturing(s)) return false;
            if (incident.Result == 2 && TargetInActiveRepair(s, incident.ToolId)) return false;
            if (!CapableWorker(s, actor) || AvailableHands(s, actor) < 1 || s.WorldTraversals.Any(x => x.ActorId == actor)
                || s.InventoryCombat && s.WorldSchedule.Order.Contains(actor)) return false;
            bool recipeMining=recipe347Fixture!=null&&incident.TradeId=="Mining"
                &&s.Recipe347WorkOrders.Any(x=>x.IncidentId==incident.Id);
            if(recipeMining&&(incident.Result==2||incident.Result==1||incident.Result==5)) {
                var workshop=s.Recipe347Workshops.SingleOrDefault(x=>x.StationId==incident.StationId);
                var worker=s.Actors.SingleOrDefault(x=>x.Id==actor);
                var station=workshop==null?null:s.Structures.SingleOrDefault(x=>x.Id==workshop.StationStructureId
                    &&x.LocationId==workshop.SiteId&&!x.Broken);
                if(workshop==null||worker==null||station==null
                    ||!WorldSpatialQueries.WithinCardinalRange(worker.X,worker.Y,workshop.SiteX,workshop.SiteY,1))return false;
                if(incident.Result==2) {
                    var structure=s.Structures.SingleOrDefault(x=>x.Id==incident.ToolId);
                    var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==TestOnlyRecipe347Fixture.MiningToolsItemId);
                    if(incident.ToolId!=TestOnlyRecipe347Fixture.MiningToolsStructureId||structure==null||item==null
                        ||structure.LocationId!=PortableEquipmentValidation.GroundLocation(item)||item.CustodianId!=actor
                        ||item.Placement!=PortablePlacement.Ground||item.GroundX!=workshop.SiteX||item.GroundY!=workshop.SiteY
                        ||!PortableEquipmentRules.Accessible(s,actor,item)
                        ||!s.SkillTraining.Any(x=>x.ActorId==actor&&x.SkillId=="mining-tools"&&x.ProficiencyRank>0))return false;
                }
            } else if(!recipeMining) {
                var body = s.Actors.Single(x => x.Id == actor);
                if (Math.Max(Math.Abs(body.X - 3), Math.Abs(body.Y - 3)) > 1) return false;
            }
            if (incident.Result == 6 && actor != incident.LeadId) return false;
            if (incident.Result == 2 && !recipeMining&&actor != TestOnlyPolicy.CompanionId
                && !(actor == TestOnlyPolicy.ActorId && crafting.HeroProficient)) return false;
            return true;
        }
        private void BookRemedy(Snapshot s, CraftingIncidentRecord incident)
        {
            string job = RemedyJobId(incident);
            s.Work = s.Work.CancelFutureWork(job, s.RuleClock);
            if (incident.Workers.Count == 0) return;
            var left = CampGreens.Subtract(incident.RequiredLabor, incident.Labor);
            var duration = new RuleTime(left.Numerator, checked(left.Denominator * incident.Workers.Count));
            var end=CampGreens.Add(s.RuleClock,duration);
            RuleTime window=incident.TradeId=="Mining"&&recipe347Fixture!=null
                ?Recipe347WatchEnd(s.RuleClock):ResearchWindowEnd(s.RuleClock).Value;
            if(window<end)end=window;
            foreach (string worker in incident.Workers.OrderBy(x => x, StringComparer.Ordinal)) {
                string id = "remedy." + (s.Revision + 1).ToString(CultureInfo.InvariantCulture) + "." + worker;
                // A single command may stop several workers; the old interval is truncated first.
                if (s.Work.WorkerIntervals.Any(x => x.Id == id)) id += "." + s.Work.WorkerIntervals.Count.ToString(CultureInfo.InvariantCulture);
                s.Work = s.Work.Reserve(job, new[] { new WorkerInterval(id, job, worker, s.RuleClock, end) }, Array.Empty<ResourceReservation>());
            }
        }
        private string ResolveRemedy(Snapshot s, Command c)
        => ResolveRemedyFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveRemedyFailureV1(Snapshot s, Command c)
        {
            var incident = s.CraftingIncidents.SingleOrDefault(x => x.Id == c.Target);
            if (incident == null) return NativeResolutionFailureV1.AtOrigin("UnknownCraftingIncident","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",338);
            if (incident.Remedied) return NativeResolutionFailureV1.AtOrigin("CraftingRemedyComplete","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",339);
            var workers = incident.Workers.ToList();
            if (c.Kind == CommandKind.PauseCraftRemedy) {
                if (!workers.Remove(c.Actor)) return NativeResolutionFailureV1.AtOrigin("CraftRemedyNotWorking","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",342);
            } else {
                if (workers.Contains(c.Actor)) return NativeResolutionFailureV1.AtOrigin("CraftRemedyAlreadyWorking","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",344);
                if (!RemedyCapable(s, incident, c.Actor)) return NativeResolutionFailureV1.AtOrigin("CraftRemedyWorkerIneligible","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",345);
                if(!(incident.TradeId=="Mining"&&recipe347Fixture!=null)
                    &&!ResearchWindowEnd(s.RuleClock).HasValue)return NativeResolutionFailureV1.AtOrigin("CraftWorkWindowClosed","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",347);
                if (OrdinaryInventory.Busy(s, c.Actor)) return NativeResolutionFailureV1.AtOrigin("WorkerBusy","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",348);
                if (incident.Result != 5 && workers.Count != 0) return NativeResolutionFailureV1.AtOrigin("CraftRemedySingleWorker","engine/com.decennium.foundation/Laboratory/Model/SharedCraftingConsequences.cs",349);
                workers.Add(c.Actor);
            }
            var changed = incident.WithWork(s.RuleClock, incident.Labor, workers); PutIncident(s, changed); BookRemedy(s, changed); return null;
        }
        private void PauseIncompatibleRemedies(Snapshot s)
        {
            if (crafting == null) return;
            foreach (var incident in s.CraftingIncidents.Where(x => x.Workers.Count != 0).ToArray()) {
                var eligible = incident.Workers.Where(x => RemedyCapable(s, incident, x)).ToArray();
                if (eligible.Length == incident.Workers.Count) continue;
                var changed = incident.WithWork(s.RuleClock, incident.Labor, eligible); PutIncident(s, changed); BookRemedy(s, changed);
            }
        }
        private static RuleTime? NextRemedyBoundary(Snapshot s)
        {
            var ends = s.CraftingIncidents.Where(x => x.Workers.Count != 0).Select(x => s.Work.WorkerIntervals.First(w => w.JobId == RemedyJobId(x) && w.End > s.RuleClock).End).ToArray();
            return ends.Length == 0 ? (RuleTime?)null : ends.Min();
        }
        private static void CreditRemedyWork(Snapshot s, RuleTime elapsed)
        {
            foreach (var incident in s.CraftingIncidents.Where(x => x.Workers.Count != 0).ToArray()) {
                var labor = CampGreens.Add(incident.Labor, new RuleTime(checked(elapsed.Numerator * incident.Workers.Count), elapsed.Denominator));
                var workers = labor == incident.RequiredLabor || !s.Work.WorkerIntervals.Any(w => w.JobId == RemedyJobId(incident) && w.End > s.RuleClock) ? Array.Empty<string>() : incident.Workers.ToArray();
                PutIncident(s, incident.WithWork(s.RuleClock, labor, workers));
            }
        }
    }
}
#endif
