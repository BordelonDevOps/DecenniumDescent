#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>One explicit numerical shooter and authored planar sight lane for the schema22
    /// Repeating heavy crossbow profile. Training, visibility, cover and line of fire are supplied
    /// facts; this fixture does not claim a complete Soldier build or general ranged geometry.</summary>
    public sealed class RepeatingCrossbowFixture
    {
        public const string WeaponId="TEST_ONLY.actor-repeating-crossbow";
        public const string AmmunitionId="TEST_ONLY.actor-crossbow-bolts";
        public const string TrainingId="TEST_ONLY.soldier-martial-ranged-training";
        public string ShooterId { get; }
        public string TargetId { get; }
        public int ShooterX { get; }
        public int ShooterY { get; }
        public int TargetX { get; }
        public int TargetY { get; }
        public bool TargetLocationKnown { get; }
        public bool TargetVisible { get; }
        public bool LineOfFireClear { get; }
        public CombatCover TargetCover { get; }
        public bool Proficient { get; }
        public string ProficiencySource { get; }
        public int? LegacyProficiencyBonusProjection { get; }
        public RepeatingCrossbowFixture(bool targetLocationKnown=true,bool targetVisible=true,bool lineOfFireClear=true,
            CombatCover targetCover=CombatCover.None,bool proficient=true,bool shooterIsAdditional=false,int? legacyProficiencyBonusProjection=null)
        {
            ShooterId=shooterIsAdditional?AdditionalTacticalActor.Id:TestOnlyPolicy.ActorId;
            TargetId=shooterIsAdditional?TestOnlyPolicy.ActorId:AdditionalTacticalActor.Id;
            ShooterX=shooterIsAdditional?4:0;ShooterY=0;TargetX=shooterIsAdditional?0:4;TargetY=0;
            if(!Enum.IsDefined(typeof(CombatCover),targetCover))throw new ArgumentException("Unknown authored crossbow cover.");
            TargetLocationKnown=targetLocationKnown;TargetVisible=targetVisible;LineOfFireClear=lineOfFireClear;TargetCover=targetCover;
            if(legacyProficiencyBonusProjection.HasValue&&(legacyProficiencyBonusProjection.Value<0||legacyProficiencyBonusProjection.Value>10))
                throw new ArgumentOutOfRangeException(nameof(legacyProficiencyBonusProjection));
            Proficient=proficient;ProficiencySource=proficient?TrainingId:"";LegacyProficiencyBonusProjection=legacyProficiencyBonusProjection;
        }
        internal string Key=>"repeating-crossbow-schema22-v1|new.repeating-heavy-crossbow:20lb:80/320:1d10-piercing:two-hands:repeating5|"
            +ShooterId+"|"+TargetId+"|lane="+ShooterX+","+ShooterY+">"+TargetX+","+TargetY+"|known="+TargetLocationKnown+"|visible="+TargetVisible
            +"|clear="+LineOfFireClear+"|cover="+(int)TargetCover+"|dex10|pb2|proficient="+Proficient+"|training="+ProficiencySource
            +(LegacyProficiencyBonusProjection.HasValue?"|legacy-pb="+LegacyProficiencyBonusProjection.Value.ToString(CultureInfo.InvariantCulture):"")
            +"|kit=twenty-bolts-one-bundle-empty-magazine|combat-source=46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4";
        internal static string BindFingerprint(string prior,RepeatingCrossbowFixture facts)
        {
            using(var sha=SHA256.Create())return "TEST_ONLY.repeating-crossbow-v1-"+string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(prior+"|"+facts.Key))
                .Select(b=>b.ToString("x2",CultureInfo.InvariantCulture)));
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy : ICommandQueryPolicy
    {
        private RepeatingCrossbowFixture rangedCombat;
        private sealed class RepeatingCrossbowAssessment
        {
            public bool Attack;
            public int Amount;
            public RepeatingCrossbowRecord Weapon;
            public AmmunitionLotRecord AmmoLot;
            public WorldIntervalRecord Interval;
            public RangedAttackRequest AttackFacts;
            public CampfireWeaponPosition Adjustment;
            public bool Concealed;
            public int CarriedBolts;
            public CommandKind Technique;
        }
        private sealed class SuppressionFireAssessment
        {
            public WorldIntervalRecord Interval;
            public RepeatingCrossbowRecord Weapon;
            public string[] AmmunitionLots;
            public string[] TargetIds;
            public int ClassLevel;
            public int SaveDc;
        }

        public bool SupportsCommand(CommandKind kind)=>sourceCampfire?SourceCampfireCommand(kind):kind==CommandKind.SniperShot||kind==CommandKind.AttackRepeatingCrossbow||kind==CommandKind.ReloadRepeatingCrossbow
            ||consecrationDeclaration!=null&&kind==CommandKind.UseConsecrate
            ||ferryDeclaration!=null&&(kind==CommandKind.TearExposedSeal||kind==CommandKind.EncounterDash)
            ||connectedClericLongRest&&ClericLongRestProfile.IsCommand(kind)
            ||connectedClericCasting&&(SpellCastingProfile.IsUtilityCommand(kind)||SpellCastingProfile.IsPhysicalCommand(kind)||kind==CommandKind.StabilizeCompanion
                ||kind==CommandKind.AttackClub||kind==CommandKind.AttackUnarmed||kind==CommandKind.RespondOpportunityAttack
                ||ferryDeclaration!=null&&kind==CommandKind.AttackCreatureFeature)
            ||clericMilestoneDeclaration!=null&&kind==CommandKind.UseHealingRite
            ||clericRepertoireSelection!=null&&ClericRepertoireProfile.IsCommand(kind)
            ||connectedFrightened&&kind==CommandKind.UseIntimidatingPresence
            ||bishopDeclaration!=null&&kind==CommandKind.UseDivineInvocation
            ||havenAppraisalProfile!=null&&IsHavenAppraisalCommand(kind)
            ||havenSaleProfile!=null&&IsHavenSaleCommand(kind)
            ||expeditionBillProfile!=null&&IsExpeditionBillCommand(kind)
            ||nextCharterPlanProfile!=null&&IsNextCharterPlanCommand(kind)
            ||nextCharterAgreementProfile!=null&&IsNextCharterAgreementCommand(kind)
            ||charterAttemptProfile!=null&&IsCharterAttemptCommand(kind)
            ||expeditionCloseProfile!=null&&kind==CommandKind.CloseExpeditionEpisode
            ||havenMealProfile!=null&&kind==CommandKind.PurchaseHavenMeal
            ||firstWorkTendingEnabled&&(kind==CommandKind.TendCrop||kind==CommandKind.StartExpeditionWork)
            ||expeditionCampConstructionProfile!=null&&(kind==CommandKind.StartTemporaryCampConstruction
                ||kind==CommandKind.PauseTemporaryCampConstruction||kind==CommandKind.ResumeTemporaryCampConstruction
                ||kind==CommandKind.ResolveTemporaryCampConstruction)
            ||(portableStorageFixture!=null||connectedBloodSpecimen)&&PortableCommand(kind)
            ||harvestPreservationExposureEnabled&&(PortableCommand(kind)||kind==CommandKind.PortionInventory
                ||kind==CommandKind.RecordHarvestPreservationExposure)
            ||expeditionCampSiteProfile!=null&&(kind==CommandKind.BeginCampUse||kind==CommandKind.EndCampUse
                ||kind==CommandKind.BeginLyingLow||kind==CommandKind.EndLyingLow)
            ||kind==CommandKind.AwardCharacterMilestone||kind==CommandKind.AdvanceCharacterLevel
            ||kind==CommandKind.DoffPortableShield||kind==CommandKind.WarningShot||kind==CommandKind.CoveringFire
            ||kind==CommandKind.TacticalAssessment||kind==CommandKind.OfferCommandStep||kind==CommandKind.RespondCommandStep
            ||kind==CommandKind.SuppressionFire||kind==CommandKind.ActivateDefensiveFormation||kind==CommandKind.RespondDefensiveFormation
            ||kind==CommandKind.BeginWorldStep||kind==CommandKind.SuspendWorldStep||kind==CommandKind.ResumeWorldStep
            ||kind==CommandKind.StartRouteTravel||kind==CommandKind.PauseRouteTravel||kind==CommandKind.ResumeRouteTravel
            ||kind==CommandKind.StartRouteMappingWork||kind==CommandKind.PauseRouteMappingWork||kind==CommandKind.ResumeRouteMappingWork
            ||kind==CommandKind.StartRouteReconnaissance||kind==CommandKind.PauseRouteReconnaissance||kind==CommandKind.ResumeRouteReconnaissance
            ||kind==CommandKind.ConsumeTestOnlyRouteMappingResult
            ||fishingTrapResponsibilityHandoverEnabled&&kind==CommandKind.HandoverFishingTrapResponsibility
            ||kind==CommandKind.StartToolRepair||kind==CommandKind.PauseToolRepair
            ||kind==CommandKind.ResumeToolRepair||kind==CommandKind.CancelToolRepair
            ||kind==CommandKind.StartHarvest||kind==CommandKind.PauseHarvest||kind==CommandKind.ResumeHarvest
            ||harvestPreservationEnabled&&!harvestPreservationTreatmentEnabled&&HarvestRequirementWorkCommand(kind)
            ||(harvestPreservationTreatmentEnabled||connectedBloodSpecimen)&&HarvestPreservationTreatmentCommand(kind)
            ||kind==CommandKind.StartMining||kind==CommandKind.PauseMining||kind==CommandKind.ResumeMining
            ||kind==CommandKind.StartProspecting||kind==CommandKind.PauseProspecting||kind==CommandKind.ResumeProspecting
            ||kind==CommandKind.RecordProspectingExposure
            ||kind==CommandKind.StartMiningAssay||kind==CommandKind.PauseMiningAssay||kind==CommandKind.ResumeMiningAssay
            ||kind==CommandKind.CancelMiningAssay
            ||kind==CommandKind.StartMineralPreparation||kind==CommandKind.PauseMineralPreparation||kind==CommandKind.ResumeMineralPreparation
            ||recipe347Fixture!=null&&Recipe347Command(kind)
            ||recipe347Fixture!=null&&kind==CommandKind.PortionInventory
            ||recipe347Fixture!=null&&kind==CommandKind.StartCraftRemedy
            ||kind==CommandKind.ScheduleRestWatch||kind==CommandKind.BeginRest||kind==CommandKind.InterruptRest
            ||kind==CommandKind.BeginMoraleRest&&moraleRestProfile!=null
            ||kind==CommandKind.InterruptMoraleRest&&moraleRestProfile!=null
            ||kind==CommandKind.BeginHavenCare&&havenCareProfile!=null
            ||kind==CommandKind.InterruptHavenCare&&havenCareProfile!=null
            ||reinforcementDefinition!=null&&ReinforcementValidation.IsInstruction(kind)
            ||retreatDefinition!=null&&RetreatValidation.IsCommand(kind)
            ||surpriseEntryBinding!=null&&IsSurpriseEntryQuery(kind)
            ||kind==CommandKind.AdvanceClock&&(strainRecoveryProfile!=null||laterEncounterDefinition!=null)
            ||kind==CommandKind.ResolveExpeditionStrainRecovery
            ||kind==CommandKind.TacticalStep||kind==CommandKind.TacticalRepositionStep||kind==CommandKind.Interact
            ||kind==CommandKind.Dodge&&dodgeActionEnabled
            ||(kind==CommandKind.Ready||kind==CommandKind.RespondReady)&&readyActionEnabled
            ||kind==CommandKind.Search||explorationSearchDefinition!=null&&kind==CommandKind.CancelExplorationSearch
            ||explorationHideDefinition!=null&&(kind==CommandKind.Hide||kind==CommandKind.CancelExplorationHide)
            ||connectedCombat!=null&&(kind==CommandKind.EndRegularTurn||kind==CommandKind.EndFixedEncounter)
            ||connectedWorkControl&&TestOnlyFillingPolicy.IsWaterFillCommand(kind)
            ||connectedFormulaResearch&&(FormulaCommand(kind)||ManufacturingCommand(kind))
            ||kind==CommandKind.ResolveManufacturingQuality||kind==CommandKind.PauseManufacturing
            ||kind==CommandKind.ResumeManufacturing||kind==CommandKind.CancelManufacturing
            ||kind==CommandKind.PauseCacheExcavation||kind==CommandKind.ResumeCacheExcavation;

        public IEnumerable<Command> DiscoverCommands(Snapshot s,Authority authority,string actor)
            => DiscoverForActor(s,authority,actor,false);

        internal IEnumerable<Command> DiscoverApproachClocks(Snapshot s,Authority clock,string actor)
            => DiscoverForActor(s,clock,actor,true).Where(c=>c.Kind==CommandKind.AdvanceClock);

        private IEnumerable<Command> DiscoverForActor(Snapshot s,Authority authority,string actor,bool clocksOnly)
        {
            if(s==null||authority==null||!authority.Controls(actor)||!Validation.ValidId(actor))return Array.Empty<Command>();
            if(sourceCampfire)return DiscoverSourceCampfire(s,authority,actor,clocksOnly);
            if(s.FerryWraith!=null&&actor==FerryWraithProfile.Actor)return DiscoverFerryCommands(s,authority);
            if(PendingSanctuary(s)!=null)return DiscoverCastingCommands(s,authority,actor);
            if(HasPendingRecoveryOffer(s))return DiscoverStrainRecoveryChoices(s,actor);
            if(s.Encounter==null||!s.InventoryCombat)
                return DiscoverSharedWorldCommands(s,authority,actor).Concat(DiscoverObservationSearchCommands(s, actor))
                    .Concat(DiscoverExplorationHide(s, actor)).Concat(DiscoverConnectedFormulaWork(s, actor))
                    .Concat(DiscoverBloodTreatment(s, authority, actor)).Concat(DiscoverCastingCommands(s,authority,actor))
                    .Concat(DiscoverClericLongRest(s,actor)).Concat(DiscoverFerrySeal(s,actor)).Concat(DiscoverConsecrate(s,actor))
                    .Concat(DiscoverOrdinaryHealingRite(s,actor));
            var options=new System.Collections.Generic.List<Command>();
            options.AddRange(DiscoverCastingCommands(s,authority,actor));
            options.AddRange(DiscoverFerrySeal(s,actor));
            options.AddRange(DiscoverConsecrate(s,actor));
            options.AddRange(DiscoverOrdinaryHealingRite(s,actor));
            if(s.OrdinaryMagic!=null)options.AddRange(DiscoverDivineInvocation(s,actor));
            if(FerryWraithProfile.Active(s)&&s.Encounter.CurrentActor==actor
                &&(actor==FerryWraithProfile.Hero||actor==FerryWraithProfile.Companion))
                options.Add(new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".ferry.dash",actor,s.Revision,
                    CommandKind.EncounterDash,s.Encounter.CurrentTurnId));
            options.AddRange(DiscoverPostRecoveryCommands(s,actor));
            int optionIndex=0;
            options.AddRange(DiscoverManufacturingCommands(s,actor));
            options.AddRange(DiscoverConnectedRecipe4(s,actor));
            options.AddRange(DiscoverConnectedFormulaWork(s,actor));
            options.AddRange(DiscoverReinforcementCommands(s, authority, actor));
            options.AddRange(DiscoverRetreatCommands(s, authority, actor));
            if(PendingDefensiveFormationShift(s)!=null) {
                options.AddRange(DiscoverDefensiveFormationCommands(s,actor));return options;
            }
            var pendingStep=PendingCommandStepOffer(s);
            if(pendingStep!=null) {
                if(actor!=pendingStep.AllyActorId)return options;
                var decline=new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".commandstep.decline",actor,s.Revision,
                    CommandKind.RespondCommandStep,pendingStep.Id,combat:new CombatRequest(s.Encounter.CurrentTurnId,choice:false));
                if(AssessCommandStepResponse(s,decline,out _) == null)options.Add(decline);
                var body=s.Actors.Single(x=>x.Id==actor);
                foreach(var delta in new[]{new[]{-1,-1},new[]{-1,0},new[]{-1,1},new[]{0,-1},new[]{0,1},new[]{1,-1},new[]{1,0},new[]{1,1}}) {
                    var response=new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".commandstep.move."+(optionIndex++).ToString(CultureInfo.InvariantCulture),
                        actor,s.Revision,CommandKind.RespondCommandStep,pendingStep.Id,body.X+delta[0],body.Y+delta[1],
                        combat:new CombatRequest(s.Encounter.CurrentTurnId,choice:true));
                    if(AssessCommandStepResponse(s,response,out _) == null)options.Add(response);
                }
                return options;
            }
            if(NextPostStepChoice(s)==PostStepChoiceKind.Ready) {
                var occurrence=PendingReadyOccurrence(s);
                var ready=occurrence==null?null:s.ReadyActions.SingleOrDefault(x=>x.Id==occurrence.ReadyActionId&&x.Armed);
                if(ready!=null&&actor==ready.ActorId)foreach(bool accept in new[]{false,true}) {
                    var response=new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".ready."+(accept?"accept":"decline"),
                        actor,s.Revision,CommandKind.RespondReady,occurrence.Id,
                        combat:new CombatRequest(s.Encounter.CurrentTurnId,choice:accept,pressInstruction:PressHitInstruction.KeepExisting));
                    if(AssessReadyResponse(s,response,out _,out _) == null)options.Add(response);
                }
                return options;
            }
            options.AddRange(DiscoverDefensiveFormationCommands(s,actor));
            if(actor!=s.Encounter.CurrentActor)return options;
            string turnId=s.Encounter.CurrentTurnId;
            if(dodgeActionEnabled) {
                var dodge=new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".dodge",actor,s.Revision,
                    CommandKind.Dodge,combat:new CombatRequest(turnId));
                if(bodies.AssessDodgeAction(s,dodge)==null)options.Add(dodge);
            }
            if(readyActionEnabled) {
                foreach(var target in s.WorldSchedule.Order.Where(id=>id!=actor&&!SoldierTacticalFeatures.IsAlly(s,actor,id))
                    .OrderBy(id=>id,StringComparer.Ordinal)) {
                    var weapons=new[]{""}.Concat(s.Clubs.Where(x=>x.HeldBy==actor&&x.CustodianId==actor&&authority.MayUseInventory(x.OwnerId))
                        .Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal));
                    foreach(string readyWeapon in weapons) {
                        var ready=new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".ready."+(optionIndex++).ToString(CultureInfo.InvariantCulture),
                            actor,s.Revision,CommandKind.Ready,target,x:5,combat:new CombatRequest(turnId,readyWeapon,
                                pressInstruction:PressHitInstruction.KeepExisting));
                        if(AssessReadyDeclaration(s,ready)==null)options.Add(ready);
                    }
                }
            }
            options.AddRange(DiscoverContextualInteractions(s,authority,actor));
            options.AddRange(DiscoverTacticalMovementCommands(s,actor));
            options.AddRange(DiscoverObservationSearchCommands(s,actor));
            if(s.SchemaVersion>=Snapshot.CommandStepSchema&&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor
                &&x.FeatureId==CharacterFeatureIds.CommandStep&&x.Origin==CharacterFeatureGrantOrigin.SelectedCard)
                &&TestOnlyClubAttackPolicy.ActionSpent(s)) {
                string actionId=s.Receipts.OrderByDescending(x=>x.Revision)
                    .Select(x=>CommandStepActionReceipt(s,x.Id,actor,s.Encounter.TurnOrdinal,turnId)==null?"":x.Id)
                    .FirstOrDefault(x=>x!="")??"";
                if(actionId!="")foreach(var ally in s.TacticalAllies.Where(x=>x.Includes(actor)).Select(x=>x.Other(actor)).OrderBy(x=>x,StringComparer.Ordinal)) {
                    var offer=new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".commandstep.offer."+(optionIndex++).ToString(CultureInfo.InvariantCulture),
                        actor,s.Revision,CommandKind.OfferCommandStep,ally,combat:new CombatRequest(turnId,actionId));
                    if(AssessCommandStepOffer(s,offer,out _) == null)options.Add(offer);
                }
            }
            if(s.SchemaVersion>=Snapshot.SoldierInitialBuildSchema) {
                var build=s.InitialCharacterLoadouts.SingleOrDefault(x=>x.ActorId==actor);
                if(build!=null) {
                    var doff=new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".ranged."+(optionIndex++).ToString(CultureInfo.InvariantCulture),
                        actor,s.Revision,CommandKind.DoffPortableShield,build.ShieldId);
                    if(AssessPortableShieldDoff(s,doff,out var shield,out var doffCrossbow)==null
                        &&authority.MayUseInventory(shield.OwnerId)&&authority.MayUseInventory(doffCrossbow.OwnerId))options.Add(doff);
                }
            }
            if(rangedCombat==null||s.SchemaVersion<Snapshot.RepeatingCrossbowSchema||actor!=rangedCombat.ShooterId)return options;
            if(s.SchemaVersion>=Snapshot.TacticalAssessmentSchema
                &&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor&&x.FeatureId==CharacterFeatureIds.TacticalAssessment
                    &&x.Origin==CharacterFeatureGrantOrigin.SelectedCard)) {
                var assessmentTurnId=s.Encounter.CurrentTurnId;
                foreach(var ally in s.TacticalAllies.Where(x=>x.Includes(actor)).Select(x=>x.Other(actor)).OrderBy(x=>x,StringComparer.Ordinal)) {
                    var assessment=new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".assessment."+(optionIndex++).ToString(CultureInfo.InvariantCulture),
                        actor,s.Revision,CommandKind.TacticalAssessment,rangedCombat.TargetId,
                        combat:new CombatRequest(assessmentTurnId,ally));
                    if(AssessTacticalAssessment(s,assessment,out _) == null)options.Add(assessment);
                }
            }
            var weapon=s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==RepeatingCrossbowFixture.WeaponId);
            if(weapon==null||weapon.OwnerId!=actor||weapon.CustodianId!=actor||weapon.HeldBy!=actor
                ||!authority.MayUseInventory(weapon.OwnerId)||!s.Lives.Single(x=>x.ActorId==actor).HeldItems.Contains(weapon.Id))
                return options;

            var ammo=s.AmmunitionLots.SingleOrDefault(x=>x.Id==RepeatingCrossbowFixture.AmmunitionId);
            if(ammo!=null&&ammo.CustodianId==actor&&ammo.OwnerId==actor&&ammo.Accessible&&authority.MayUseInventory(ammo.OwnerId)) {
                int reloadMaximum=RepeatingFiveMagazine.ReloadMaximum(s,weapon,ammo);
                for(int amount=1;amount<=reloadMaximum;amount++) {
                    var request=new RangedRequest(turnId,weapon.Id,ammo.Id,amount);
                    options.Add(new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".ranged."+(optionIndex++).ToString(CultureInfo.InvariantCulture),
                        actor,s.Revision,CommandKind.ReloadRepeatingCrossbow,ranged:request));
                }
            }
            if(rangedCombat.TargetLocationKnown) {
                var request=new RangedRequest(turnId,weapon.Id,"",0);
                options.Add(new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".ranged."+optionIndex.ToString(CultureInfo.InvariantCulture),
                    actor,s.Revision,CommandKind.AttackRepeatingCrossbow,rangedCombat.TargetId,ranged:request));
                if(soldierSniperShotEnabled&&SoldierSniperShotRules.Owns(s,actor))
                    options.Add(new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".sniper",actor,s.Revision,
                        CommandKind.SniperShot,rangedCombat.TargetId,ranged:request));
                if(s.SchemaVersion>=Snapshot.SoldierTacticalTechniquesSchema) {
                    foreach(var technique in new[]{CommandKind.WarningShot,CommandKind.CoveringFire})
                        if(s.CharacterFeatureGrants.Any(x=>x.ActorId==actor&&x.FeatureId==SoldierTacticalFeatures.Technique(technique)))
                            options.Add(new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".ranged."+(++optionIndex).ToString(CultureInfo.InvariantCulture),
                                actor,s.Revision,technique,rangedCombat.TargetId,ranged:request));
                }
                if(s.SchemaVersion>=Snapshot.SuppressionFireSchema&&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor
                    &&x.FeatureId==CharacterFeatureIds.SuppressionFire&&x.Origin==CharacterFeatureGrantOrigin.SelectedCard)) {
                    var targets=new[]{rangedCombat.TargetId}.Where(id=>s.WorldSchedule.Order.Contains(id)).ToArray();
                    if(targets.Length!=0) {
                        var suppressionRequest=new SuppressionFireRequest(turnId,weapon.Id,targets);
                        var command=new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".suppression."+(optionIndex++).ToString(CultureInfo.InvariantCulture),
                            actor,s.Revision,CommandKind.SuppressionFire,x:rangedCombat.TargetX,y:rangedCombat.TargetY,suppressionFire:suppressionRequest);
                        if(AssessSuppressionFire(s,command,out _) == null)options.Add(command);
                    }
                }
            }
            return options;
        }

        public CommandQueryResult QueryCommand(Snapshot s,Authority authority,Command c)
        {
            if(SourceApproachOwnCommand(s,c)) {
                var denied=WorldOpeningConstraintV1(s,c)??SourceApproachCommandConstraintV1(s,c);
                var approachCosts=denied==null&&SourceApproachOrdinary(s)&&SourceApproachActivityCommand(c.Kind)
                    ?SourceApproachActivityCosts(s,c).ToArray():Array.Empty<CommandCost>();
                return new CommandQueryResult(true,denied==null,denied?.NativeCode??"Available",s.Revision,approachCosts);
            }
            if(sourceCampfire&&c.Kind!=CommandKind.ReloadRepeatingCrossbow&&c.Kind!=CommandKind.AttackRepeatingCrossbow&&c.Kind!=CommandKind.SniperShot
                &&!(sourceCampfireTechniques&&CampfireTechniquesProfile.IsCommand(c.Kind))) {
                var sourceFailure=SourceCampfireQueryConstraint(s,c);
                var sourceCosts=new System.Collections.Generic.List<CommandCost>();
                if(sourceFailure==null) {
                    if(CampfireMeleeProfile.IsSelected(s)&&SourceMeleeHandlingCommand(c.Kind))
                        sourceCosts.AddRange(SourceMeleeHandlingCosts(s,c));
                    else if(c.Kind==CommandKind.DoffPortableShield||c.Kind==CommandKind.EquipPortableItem)sourceCosts.Add(new CommandCost("action","",1));
                    else if(c.Kind==CommandKind.HandlePortableEquipment) {
                        sourceCosts.Add(new CommandCost("interaction","",1));
                        if(Interval(s,c.Actor).Interactions==1)sourceCosts.Add(new CommandCost("action","",1));
                    }
                    if(CampfireHealingProfile.IsSelected(s)&&c.Kind==CommandKind.UseHealingRite
                        ||CampfireConsecrationProfile.IsSelected(s)&&c.Kind==CommandKind.UseConsecrate) {
                        sourceCosts.Add(new CommandCost("action","",1));
                        sourceCosts.Add(new CommandCost("rp",c.Actor,2));
                    }
                    if(CampfireInvocationProfile.IsSelected(s)&&c.Kind==CommandKind.UseDivineInvocation) {
                        sourceCosts.Add(new CommandCost("action","",1));
                        sourceCosts.Add(new CommandCost("rp",c.Actor,3));
                        sourceCosts.Add(new CommandCost("conviction",c.Actor,2));
                    }
                    if(sourceCampfireCommander&&c.Kind==CommandKind.TacticalAssessment)
                        sourceCosts.Add(new CommandCost("bonus-action","",1));
                    if(sourceCampfireCommander&&c.Kind==CommandKind.SuppressionFire) {
                        sourceCosts.Add(new CommandCost("action","",1));
                        sourceCosts.Add(new CommandCost("ammunition",CampfireOverwatchProfile.AmmoLotId,3));
                    }
                    if(c.Kind==CommandKind.UseProtectiveStance) {
                        sourceCosts.Add(new CommandCost("bonus-action","",1));
                        sourceCosts.Add(new CommandCost("short-rest-use",CampfireProtectiveProfile.FeatureId,1));
                    }
                    if(c.Kind==CommandKind.RespondInterpose&&c.X==1)sourceCosts.Add(new CommandCost("reaction","",1));
                    if(c.Kind==CommandKind.TakeGuard)sourceCosts.Add(new CommandCost("action","",1));
                    if(c.Kind==CommandKind.UseTraumaResponse){
                        sourceCosts.Add(new CommandCost("action","",1));
                        sourceCosts.Add(new CommandCost("healer-kit-charge",CampfireMedicProfile.LotId,1));
                    }
                    if(CampfireWardProfile.Own(c.Kind)&&c.Kind!=CommandKind.EndSanctuary&&c.Kind!=CommandKind.DeclineShield){
                        sourceCosts.Add(new CommandCost(c.Kind==CommandKind.CastShield?"reaction":"action","",1));
                        int price=WardCost(s,c.Kind);
                        if(price!=0)sourceCosts.Add(new CommandCost("rp",c.Actor,price));
                    }
                    if(c.Kind==CommandKind.StartSacredChant) {
                        sourceCosts.Add(new CommandCost("action","",1));
                        sourceCosts.Add(new CommandCost("rp",c.Actor,1));
                    }
                    if(c.Kind==CommandKind.MaintainSacredChant)sourceCosts.Add(new CommandCost("bonus-action","",1));
                    if(CoordinatedThiefAction(s,c)) {
                        sourceCosts.Add(new CommandCost(c.Kind==CommandKind.Hide?"action":"bonus-action","",1));
                        if(c.Kind==CommandKind.UseVanish)sourceCosts.Add(new CommandCost("short-rest-use",CampfireThiefValidation.Vanish,1));
                    }
                    if(c.Kind==CommandKind.UseFeint||CampfireGuardianProfile.IsCommand(c.Kind))
                        sourceCosts.Add(new CommandCost("bonus-action","",1));
                    if(c.Kind==CommandKind.UseRighteousChallenge)sourceCosts.Add(new CommandCost("encounter-use",CampfireGuardianProfile.Challenge,1));
                    if(c.Kind==CommandKind.UseBolsteringPresence)sourceCosts.Add(new CommandCost("short-rest-use",CampfireGuardianProfile.Bolstering,1));
                    if(CampfireDivineSmiteProfile.IsSelected(s)&&c.Kind==CommandKind.UseDivineSmite) {
                        sourceCosts.Add(new CommandCost("action","",1));
                        sourceCosts.Add(new CommandCost("conviction",c.Actor,1));
                    }
                    if(CampfireLayOnHandsProfile.IsSelected(s)&&c.Kind==CommandKind.UseLayOnHands) {
                        sourceCosts.Add(new CommandCost("action","",1));
                        sourceCosts.Add(new CommandCost("lay-on-hands",c.Actor,c.LayOnHands.Points));
                    }
                    if(CampfirePoisonProfile.IsSelected(s)&&SourcePoisonCommand(c.Kind))sourceCosts.AddRange(SourcePoisonCosts(c));
                    if(CampfireOverwatchProfile.IsSelected(s)&&SourceOverwatchCommand(c.Kind))sourceCosts.AddRange(SourceOverwatchCosts(s,c));
                    if(CampfireBlessingProfile.IsSelected(s)&&c.Kind==CommandKind.CastKnownSpell)
                        sourceCosts.AddRange(SourceBlessingCosts(s,c));
                    if(CampfireSmiteProfile.IsSelected(s)&&c.Kind==CommandKind.ResolveMercifulSmite&&c.MercifulSmite.RpPaid>0)
                        sourceCosts.Add(new CommandCost("rp",c.Actor,c.MercifulSmite.RpPaid));
                    if(CampfireMeleeProfile.IsSelected(s)&&(IsRegularMeleeKindV1(c.Kind)||c.Kind==CommandKind.Disengage))
                        sourceCosts.Add(new CommandCost("action","",1));
                    if(CampfireRepositionProfile.IsSelected(s)&&c.Kind==CommandKind.ActivateTacticalReposition)
                        sourceCosts.Add(new CommandCost("bonus-action","",1));
                    if(CampfireRepositionProfile.IsSelected(s)&&c.Kind==CommandKind.TacticalRepositionStep) {
                        var repositionFailure=bodies.AssessTacticalMovementConstraintV1(s,c,out long repositionCost);
                        if(repositionFailure!=null)sourceFailure=repositionFailure;
                        else if(repositionCost>0)sourceCosts.Add(new CommandCost("reposition-feet","",repositionCost));
                    }
                    if(CampfireMeleeProfile.IsSelected(s)&&c.Kind==CommandKind.TacticalStep) {
                        var movementFailure=bodies.AssessTacticalMovementConstraintV1(s,c,out long movementCost);
                        if(movementFailure!=null)sourceFailure=movementFailure;
                        else if(movementCost>0)sourceCosts.Add(CampfireApproachProfile.IsSelected(s)
                            ?new CommandCost("movement-feet","",bodies.ExactTacticalMovementCost(s,c))
                            :new CommandCost("movement-feet","",movementCost));
                    }
                    if(CampfireMeleeProfile.IsSelected(s)&&c.Kind==CommandKind.StandFromProne) {
                        long standingCost=TestOnlyClubAttackPolicy.WalkingSpeed(s,c.Actor)/2;
                        if(standingCost>0)sourceCosts.Add(new CommandCost("movement-feet","",standingCost));
                    }
                    if(CampfireMeleeProfile.IsSelected(s)&&c.Kind==CommandKind.RespondOpportunityAttack&&c.Combat?.Choice==true)
                        sourceCosts.Add(new CommandCost("reaction","",1));
                }
                return new CommandQueryResult(SourceCampfireCommand(c.Kind),sourceFailure==null,sourceFailure?.NativeCode??"Available",s.Revision,sourceCosts);
            }
            if(c.Kind==CommandKind.EncounterDash&&ferryDeclaration!=null) {
                string dashFailure=ResolveCore(s.Copy(),c,assessTactical:true);
                return new CommandQueryResult(true,dashFailure==null,dashFailure??"Available",s.Revision,
                    dashFailure==null?new[]{new CommandCost("action","",1)}:null);
            }
            if(c.Kind==CommandKind.TearExposedSeal) {
                string sealFailure=ResolveCore(s.Copy(),c,assessTactical:true);
                return new CommandQueryResult(true,sealFailure==null,sealFailure??"Available",s.Revision,
                    sealFailure==null?new[]{new CommandCost("action","",1)}:null);
            }
            if (ClericLongRestProfile.IsCommand(c.Kind) || ClericLongRestProfile.Active(s) != null && c.Actor == ClericRpProfile.Actor) {
                string longRestFailure=ResolveCore(s.Copy(),c);
                return new CommandQueryResult(true,longRestFailure==null,longRestFailure??"Available",s.Revision);
            }
            if(s.ConnectedClericCasting&&(PendingSanctuary(s)!=null||c.Kind==CommandKind.RespondSanctuary||SanctuaryAttackCommand(c)))
                return QuerySanctuaryCommand(s,c);
            string guidanceFailure=GuidanceChoiceFailure(s,c);
            if(guidanceFailure!=null)return new CommandQueryResult(true,false,guidanceFailure,s.Revision);
            if(s.ConnectedClericCasting&&c.Kind==CommandKind.StabilizeCompanion) {
                string medicineFailure=ResolveCompanionStabilization(s,c,true);
                return new CommandQueryResult(true,medicineFailure==null,medicineFailure??"Available",s.Revision,
                    medicineFailure==null?new[]{new CommandCost("action","",1)}:null);
            }
            if(s.ConnectedClericCasting&&c.Kind==CommandKind.Hide&&s.InventoryCombat) {
                string hideQueryFailure=AssessObservationAction(s,c,out _);
                if(hideQueryFailure==null)hideQueryFailure=ResolveHide(s,c,true);
                return new CommandQueryResult(true,hideQueryFailure==null,hideQueryFailure??"Available",s.Revision,
                    hideQueryFailure==null?new[]{new CommandCost("action","",1)}:null);
            }
            if (ShortRestBerth.IsCommand(c.Kind) || ShortRestBerth.Active(s) != null && c.Actor == ShortRestBerth.Actor) {
                string restFailure = ResolveCore(s.Copy(), c);
                return new CommandQueryResult(true, restFailure == null, restFailure ?? "Available", s.Revision);
            }
            if (connectedFormulaResearch && (FormulaCommand(c.Kind) || ManufacturingCommand(c.Kind))
                || connectedBloodSpecimen && HarvestPreservationTreatmentCommand(c.Kind)) {
                string connectedResearchFailure = ResolveCore(s, c, assessFormula: true);
                var connectedCosts = connectedRecipe4Batch && connectedResearchFailure == null
                    ? ConnectedRecipe4Costs(s, c) : null;
                return new CommandQueryResult(true, connectedResearchFailure == null, connectedResearchFailure ?? "Available", s.Revision, connectedCosts);
            }
            var searchConflict = SearchActivityConflict(s, c);
            if (searchConflict != null) return new CommandQueryResult(true, false, searchConflict, s.Revision);
            var hideConflict = HideActivityConflict(s, c);
            if (hideConflict != null) return new CommandQueryResult(true, false, hideConflict, s.Revision);
            string pendingRecoveryFailure=PendingRecoveryChoiceFailure(s,c);
            if(pendingRecoveryFailure!=null)
                return new CommandQueryResult(true,false,pendingRecoveryFailure,s.Revision);
            if(IsStrainRecoveryCommand(c.Kind))return QueryStrainRecoveryChoice(s,c);
            if(IsMoraleRestCommand(c.Kind))return QueryMoraleRestCommand(s,c);
            if(IsHavenCareCommand(c.Kind))return QueryHavenCareCommand(s,c);
            string havenCareActorFailure=HavenCareActorCommandFailure(s,c);
            if(havenCareActorFailure!=null)
                return new CommandQueryResult(true,false,havenCareActorFailure,s.Revision);
            string restingActorFailure=RestingActorCommandFailure(s,c);
            if(restingActorFailure!=null)
                return new CommandQueryResult(true,false,restingActorFailure,s.Revision);
            if(IsRestDebtCommand(c.Kind))return QueryRestDebtCommand(s,c);
            string moraleRestingActorFailure=MoraleRestingActorCommandFailure(s,c);
            if(moraleRestingActorFailure!=null)
                return new CommandQueryResult(true,false,moraleRestingActorFailure,s.Revision);
            if(havenAppraisalProfile!=null&&IsHavenAppraisalCommand(c.Kind)) {
                string appraisalFailure=AssessHavenAppraisal(s,c,out _,out _);
                return new CommandQueryResult(true,appraisalFailure==null,appraisalFailure??"Available",s.Revision);
            }
            if(expeditionCloseProfile!=null&&c.Kind==CommandKind.CloseExpeditionEpisode) {
                string closeFailure=AssessExpeditionClose(s,c,out _);
                return new CommandQueryResult(true,closeFailure==null,closeFailure??"Available",s.Revision);
            }
            if(charterAttemptProfile!=null&&IsCharterAttemptCommand(c.Kind)) {
                string attemptFailure=AssessCharterAttempt(s,c,out _,out var attemptAssessment);
                return new CommandQueryResult(true,attemptFailure==null,attemptFailure??"Available",s.Revision,
                    null,null,null,null,null,null,null,attemptAssessment);
            }
            if(nextCharterAgreementProfile!=null&&IsNextCharterAgreementCommand(c.Kind)) {
                string agreementFailure=AssessNextCharterAgreementCommand(s,c,out _,out var agreementAssessment);
                return new CommandQueryResult(true,agreementFailure==null,agreementFailure??"Available",s.Revision,
                    null,null,null,null,null,null,agreementAssessment);
            }
            if(nextCharterPlanProfile!=null&&IsNextCharterPlanCommand(c.Kind)) {
                string planFailure=AssessNextCharterPlanCommand(s,c,out _,out _,out var planAssessment);
                return new CommandQueryResult(true,planFailure==null,planFailure??"Available",s.Revision,
                    null,null,null,null,null,planAssessment);
            }
            if(expeditionBillProfile!=null&&IsExpeditionBillCommand(c.Kind)) {
                string billFailure=AssessExpeditionBill(s,c,out _,out var billDraft);
                return new CommandQueryResult(true,billFailure==null,billFailure??"Available",s.Revision,
                    null,null,null,null,billFailure==null&&c.Kind==CommandKind.StartExpeditionBill?billDraft:null);
            }
            if(havenSaleProfile!=null&&IsHavenSaleCommand(c.Kind)) {
                string saleFailure=AssessHavenSale(s,c,out _,out var offer,out _);
                return new CommandQueryResult(true,saleFailure==null,saleFailure??"Available",s.Revision,
                    null,null,saleFailure==null&&c.Kind==CommandKind.StartHavenSale?offer:null);
            }
            if(havenMealProfile!=null&&c.Kind==CommandKind.PurchaseHavenMeal) {
                string mealFailure=ResolveHavenMealPurchase(s.Copy(),c,out var mealOffer);
                return new CommandQueryResult(true,mealFailure==null,mealFailure??"Available",s.Revision,
                    null,null,null,mealOffer);
            }
            string mealServingFailure=HavenMealServingCommandFailure(s,c);
            if(mealServingFailure!=null)return new CommandQueryResult(true,false,mealServingFailure,s.Revision);
            if (retreatDefinition != null && RetreatValidation.IsCommand(c.Kind)) {
                string retreatFailure = AssessRetreatInstruction(s, c);
                return new CommandQueryResult(true, retreatFailure == null, retreatFailure ?? "Available", s.Revision);
            }
            if (reinforcementDefinition != null && (ReinforcementValidation.IsInstruction(c.Kind) || IsReinforcementControl(s, c))) {
                string reinforcementFailure = ReinforcementValidation.IsInstruction(c.Kind) ? AssessReinforcementInstruction(s, c, out _)
                    : AssessReinforcementControl(s, c, out _);
                return new CommandQueryResult(true, reinforcementFailure == null, reinforcementFailure ?? "Available", s.Revision);
            }
            if (c.Kind == CommandKind.AdvanceClock && laterEncounterDefinition != null) {
                string clockFailure = AssessLaterClockQuery(s, c);
                return new CommandQueryResult(true, clockFailure == null, clockFailure ?? "Available", s.Revision);
            }
            if(c.Kind==CommandKind.AdvanceClock&&strainRecoveryProfile!=null) {
                string clockFailure=ResolveCore(s.Copy(),c);
                return new CommandQueryResult(true,clockFailure==null,clockFailure??"Available",s.Revision);
            }
            if((c.Kind==CommandKind.EndRegularTurn||c.Kind==CommandKind.EndFixedEncounter)
                &&connectedCombat!=null&&s.InventoryCombat) {
                string turnFailure=ResolveCore(s.Copy(),c);
                return new CommandQueryResult(true,turnFailure==null,turnFailure??"Available",s.Revision);
            }
            if(firstWorkTendingEnabled&&(c.Kind==CommandKind.TendCrop||c.Kind==CommandKind.StartExpeditionWork
                &&s.ExpeditionAssignments.Any(x=>x.Id==c.Target&&x.Procedure==ExpeditionWorkProcedure.CropTending))) {
                string tendingFailure=ResolveCore(s.Copy(),c);
                return new CommandQueryResult(true,tendingFailure==null,tendingFailure??"Available",s.Revision);
            }
            var sharedWorld=QuerySharedWorldCommand(s,authority,c);
            if(sharedWorld!=null)return sharedWorld;
            if((c.Kind==CommandKind.Ready||c.Kind==CommandKind.RespondReady)&&readyActionEnabled) {
                string readyFailure;
                if(c.Kind==CommandKind.Ready)readyFailure=AssessReadyDeclaration(s,c);
                else readyFailure=AssessReadyResponse(s,c,out _,out _);
                var readyCosts=readyFailure==null&&c.Kind==CommandKind.Ready
                    ?new[]{new CommandCost("action","",1)}
                    :readyFailure==null&&c.Kind==CommandKind.RespondReady&&c.Combat.Choice
                        ?new[]{new CommandCost("reaction","",1)}:Array.Empty<CommandCost>();
                return new CommandQueryResult(true,readyFailure==null,readyFailure??"Available",s.Revision,readyCosts);
            }
            if(c.Kind==CommandKind.Dodge&&dodgeActionEnabled) {
                string dodgeFailure=bodies.AssessDodgeAction(s,c);
                var dodgeCosts=dodgeFailure==null?new[]{new CommandCost("action","",1)}:Array.Empty<CommandCost>();
                return new CommandQueryResult(true,dodgeFailure==null,dodgeFailure??"Available",s.Revision,dodgeCosts);
            }
            if(c.Kind==CommandKind.ActivateDefensiveFormation||c.Kind==CommandKind.RespondDefensiveFormation)
                return QueryDefensiveFormation(s,c);
            if(c.Kind==CommandKind.OfferCommandStep) {
                string offerFailure=AssessCommandStepOffer(s,c,out _);
                return new CommandQueryResult(true,offerFailure==null,offerFailure??"Available",s.Revision,Array.Empty<CommandCost>());
            }
            if(c.Kind==CommandKind.RespondCommandStep) {
                string responseFailure=AssessCommandStepResponse(s,c,out _);
                return new CommandQueryResult(true,responseFailure==null,responseFailure??"Available",s.Revision,Array.Empty<CommandCost>());
            }
            if(c.Kind==CommandKind.TacticalAssessment) {
                string assessmentFailure=AssessTacticalAssessment(s,c,out _);
                var assessmentCosts=assessmentFailure==null?new[]{new CommandCost("bonus-action","",1)}:Array.Empty<CommandCost>();
                return new CommandQueryResult(true,assessmentFailure==null,assessmentFailure??"Available",s.Revision,assessmentCosts);
            }
            if(c.Kind==CommandKind.SuppressionFire) {
                string suppressionFailure=AssessSuppressionFire(s,c,out var facts);
                var suppressionCosts=new System.Collections.Generic.List<CommandCost>();
                if(suppressionFailure==null) {
                    suppressionCosts.Add(new CommandCost("action","",1));
                    foreach(var group in facts.AmmunitionLots.GroupBy(x=>x,StringComparer.Ordinal).OrderBy(x=>x.Key,StringComparer.Ordinal))
                        suppressionCosts.Add(new CommandCost("ammunition",group.Key,group.Count()));
                }
                return new CommandQueryResult(true,suppressionFailure==null,suppressionFailure??"Available",s.Revision,suppressionCosts);
            }
            if(c.Kind==CommandKind.DoffPortableShield) {
                string doffFailure=AssessPortableShieldDoff(s,c,out _,out _);
                var doffCosts=doffFailure==null?new[]{new CommandCost("action","",1)}:Array.Empty<CommandCost>();
                return new CommandQueryResult(true,doffFailure==null,doffFailure??"Available",s.Revision,doffCosts);
            }
            string failure=AssessRepeatingCrossbow(s,c,out var assessment);
            var costs=new System.Collections.Generic.List<CommandCost>();
            if(failure==null) {
                costs.Add(new CommandCost("action","",1));
                if(c.Kind==CommandKind.SniperShot)costs.Add(new CommandCost("bonus-action","",1));
                long bolts=c.Kind==CommandKind.ReloadRepeatingCrossbow?c.Ranged.Amount:1;
                string resource=c.Kind==CommandKind.ReloadRepeatingCrossbow?c.Ranged.AmmoLotId:c.Ranged.WeaponId;
                if(c.Kind==CommandKind.SniperShot||c.Kind==CommandKind.WarningShot||c.Kind==CommandKind.CoveringFire)resource=assessment.Weapon.LoadedBoltLots[0];
                costs.Add(new CommandCost("ammunition",resource,bolts));
            }
            return new CommandQueryResult(true,failure==null,failure??"Available",s.Revision,costs);
        }

        private sealed class TacticalAssessmentFacts
        {
            public string AllyId;
            public string ArmorCategory;
            public bool HasCover;
            public TacticalAssessmentSourceContext SourceContext;
        }

        private string AssessTacticalAssessment(Snapshot s,Command c,out TacticalAssessmentFacts facts)
            => AssessTacticalAssessmentFailureV1(s,c,out facts)?.Code;

        private NativeResolutionFailureV1 AssessTacticalAssessmentFailureV1(Snapshot s,Command c,out TacticalAssessmentFacts facts)
            =>AssessTacticalAssessmentConstraintV1(s,c,out facts);

        private NativeCommandConstraintV1 AssessTacticalAssessmentConstraintV1(Snapshot s,Command c,out TacticalAssessmentFacts facts)
        {
            facts=null;
            if(sourceCampfireCommander)return AssessSourceTacticalAssessment(s,c,out facts);
            if(rangedCombat==null||s.SchemaVersion<Snapshot.TacticalAssessmentSchema)return new NativeCommandConstraintV1("TacticalAssessmentNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 505);
            if(c.Inventory!=null||c.Advancement!=null||c.Ranged!=null||c.Combat==null||c.X!=0||c.Y!=0
                ||c.Combat.Stance!=0||c.Combat.Choice||c.Combat.Knockout!=AttackKnockoutMode.OrdinaryOutcome
                ||c.Combat.PressInstruction!=PressHitInstruction.ArmOrReplace)return new NativeCommandConstraintV1("InvalidTacticalAssessmentRequest", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 508);
            if(!s.InventoryCombat||s.Encounter==null)return new NativeCommandConstraintV1("TacticalAssessmentRequiresEncounter", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 509);
            if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 510);
            if(c.Actor!=s.Encounter.CurrentActor||c.Combat.TurnId!=s.Encounter.CurrentTurnId)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 511);
            if(c.Actor!=rangedCombat.ShooterId||c.Target!=rangedCombat.TargetId)return new NativeCommandConstraintV1("AssessmentObservationUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 512);
            if(!s.WorldSchedule.Order.Contains(c.Target)||SoldierTacticalFeatures.IsAlly(s,c.Actor,c.Target))return new NativeCommandConstraintV1("TargetMustBeEnemy", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 513);
            if(!s.CharacterFeatureGrants.Any(x=>x.ActorId==c.Actor&&x.FeatureId==CharacterFeatureIds.TacticalAssessment
                &&x.ClassName=="Soldier"&&x.ClassLevel==3&&x.Origin==CharacterFeatureGrantOrigin.SelectedCard))return new NativeCommandConstraintV1("FeatureNotOwned", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 515);
            var runtime=s.CharacterFeatureRuntime.SingleOrDefault(x=>x.ActorId==c.Actor);
            if(runtime==null)return new NativeCommandConstraintV1("FeatureRuntimeUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 517);
            if(runtime.TacticalAssessmentRechargeRemaining>0)return new NativeCommandConstraintV1("TacticalAssessmentRecharging", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 518);
            if(!CharacterAdvancementRules.BonusActionAvailable(s,c.Actor))return new NativeCommandConstraintV1("BonusActionUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 519);
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).BonusAction)return new NativeCommandConstraintV1("ConditionPreventsBonusAction", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 520);
            var ally=s.TacticalAllies.Where(x=>x.Includes(c.Actor)).Select(x=>x.Other(c.Actor)).SingleOrDefault(x=>x==c.Combat.WeaponId);
            if(ally==null||ally==c.Actor||!s.WorldSchedule.Order.Contains(ally))return new NativeCommandConstraintV1("InvalidAssessmentAlly", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 522);
            bool visible=rangedCombat.TargetVisible&&TestOnlyClubAttackPolicy.CanSee(s,c.Actor,c.Target);
            if(!visible)return new NativeCommandConstraintV1("TacticalAssessmentRequiresVisibleEnemy", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 524);
            var shooter=s.Actors.Single(a=>a.Id==c.Actor);var target=s.Actors.Single(a=>a.Id==c.Target);
            if(PlanarCombatGeometry.DistanceFeet(new CombatCell(shooter.X,shooter.Y),new CombatCell(target.X,target.Y))>60)
                return new NativeCommandConstraintV1("TacticalAssessmentOutOfRange", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 527);
            if(s.TacticalAssessments.Length>=CampfireContinuationProfile.Limit(s,SoldierTacticalFeatureValidation.MaxAssessments))return new NativeCommandConstraintV1("TacticalAssessmentHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 528);
            var armor=s.PortableEquipment.Where(x=>x.CustodianId==c.Target&&x.ParentId==""&&x.Placement==PortablePlacement.Worn
                &&x.ProfileId.StartsWith("armor-and-shields.",StringComparison.Ordinal)&&x.ProfileId!="armor-and-shields.shield").ToArray();
            string category;
            if(armor.Length==0)category="unarmored";
            else if(armor.Length==1&&armor[0].ProfileId=="armor-and-shields.chain-mail")category="heavy";
            else return new NativeCommandConstraintV1("AssessmentArmorCategoryUnbound", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 534);
            facts=new TacticalAssessmentFacts{AllyId=ally,ArmorCategory=category,HasCover=rangedCombat.TargetCover!=CombatCover.None};
            return null;
        }

        private string AssessSuppressionFire(Snapshot s,Command c,out SuppressionFireAssessment facts)
            => AssessSuppressionFireFailureV1(s,c,out facts)?.Code;

        private NativeResolutionFailureV1 AssessSuppressionFireFailureV1(Snapshot s,Command c,out SuppressionFireAssessment facts)
            =>AssessSuppressionFireConstraintV1(s,c,out facts);

        private NativeCommandConstraintV1 AssessSuppressionFireConstraintV1(Snapshot s,Command c,out SuppressionFireAssessment facts)
        {
            facts=null;
            bool commander=sourceCampfireCommander&&CampfireCommanderProfile.IsSelected(s);
            if(commander) {
                var shape=CampfireCommanderProfile.PayloadConstraintV1(s,c);
                if(shape!=null)return shape;
            }
            if(rangedCombat==null&&!commander||s.SchemaVersion<Snapshot.SuppressionFireSchema)return new NativeCommandConstraintV1("SuppressionFireNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 542);
            var request=c.SuppressionFire;
            if(request==null||c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null||c.Target!=""
                ||c.OverwatchRider!=OverwatchRider.None||request.WeaponId!=(commander?CampfireOverwatchProfile.WeaponId:RepeatingCrossbowFixture.WeaponId))
                return new NativeCommandConstraintV1("InvalidSuppressionFireRequest", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 546);
            if(!s.InventoryCombat||s.Encounter==null)return new NativeCommandConstraintV1("RangedCombatRequiresEncounter", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 547);
            if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 548);
            if(c.Actor!=s.Encounter.CurrentActor||request.TurnId!=s.Encounter.CurrentTurnId)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 549);
            var interval=Interval(s,c.Actor);
            if(interval.ActionSpent)return new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 551);
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).Action)return new NativeCommandConstraintV1("ConditionPreventsAction", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 552);
            if(!TestOnlyClubAttackPolicy.HasStance(s))return new NativeCommandConstraintV1("StanceRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 553);
            var grants=s.CharacterFeatureGrants.Where(x=>x.ActorId==c.Actor&&x.FeatureId==CharacterFeatureIds.SuppressionFire
                &&x.ClassName=="Soldier"&&x.ClassLevel==3&&x.Origin==CharacterFeatureGrantOrigin.SelectedCard).ToArray();
            if(commander?!CampfireCommanderProfile.Owns(s,c.Actor,c.Kind):grants.Length!=1)return new NativeCommandConstraintV1("FeatureNotOwned", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 556);
            var runtime=s.CharacterFeatureRuntime.SingleOrDefault(x=>x.ActorId==c.Actor);
            if(runtime==null)return new NativeCommandConstraintV1("FeatureRuntimeUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 558);
            if(runtime.SuppressionFireRechargeRemaining>0)return new NativeCommandConstraintV1("SuppressionFireRecharging", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 559);
            if(s.RepeatingCrossbows.Length!=1)return new NativeCommandConstraintV1("CrossbowUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 560);
            var weapon=s.RepeatingCrossbows.Single();
            if(weapon.Id!=request.WeaponId||weapon.HeldBy!=c.Actor||weapon.CustodianId!=c.Actor
                ||!s.Lives.Single(x=>x.ActorId==c.Actor).HeldItems.Contains(weapon.Id))return new NativeCommandConstraintV1("CrossbowNotHeld", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 563);
            if(weapon.LoadedBoltLots.Count<3)return new NativeCommandConstraintV1("InsufficientLoadedBolts", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 564);
            if(RepeatingCrossbowAttackHands(s,c.Actor,weapon)<2)return new NativeCommandConstraintV1("TwoHandsRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 565);
            var physicalFailure=TestOnlyClubAttackPolicy.PhysicalAttackConstraintV1(s,c.Actor);if(physicalFailure!=null)return physicalFailure;
            if(s.SuppressionFireVolleys.Length>=SoldierTacticalFeatureValidation.MaxSuppressionVolleys)return new NativeCommandConstraintV1("SuppressionFireHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 567);
            if(commander)return AssessCommanderVolley(s,c,weapon,interval,out facts);
            if(c.X!=rangedCombat.TargetX||c.Y!=rangedCombat.TargetY)return new NativeCommandConstraintV1("SuppressionZoneOutsideAuthoredFixture", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 568);
            var shooter=s.Actors.Single(a=>a.Id==c.Actor);
            long range=PlanarCombatGeometry.DistanceFeet(new CombatCell(shooter.X,shooter.Y),new CombatCell(c.X,c.Y));
            if(range>RepeatingCrossbowShotRules.MaximumRangeFeet)return new NativeCommandConstraintV1("SuppressionZoneOutOfRange", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 571);
            bool zoneLocationKnown=rangedCombat.TargetLocationKnown
                &&(!ObservationRules.Enabled(s)||ObservationRules.LocationKnown(s,c.Actor,rangedCombat.TargetId));
            bool zoneLineClear=rangedCombat.LineOfFireClear
                &&(!ObservationRules.Enabled(s)||ObservationGeometry.LineOfEffectClear(s,c.Actor,rangedCombat.TargetId));
            if(!zoneLocationKnown||!rangedCombat.TargetVisible||!zoneLineClear
                ||!TestOnlyClubAttackPolicy.CanSee(s,c.Actor,rangedCombat.TargetId))return new NativeCommandConstraintV1("SuppressionZoneNotPerceived", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 577);
            var targetIds=request.TargetIds;
            if(targetIds.Length<1||targetIds.Length>3)return new NativeCommandConstraintV1("SuppressionFireTargetCountInvalid", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 579);
            foreach(string targetId in targetIds) {
                if(targetId!=rangedCombat.TargetId||!s.WorldSchedule.Order.Contains(targetId)||SoldierTacticalFeatures.IsAlly(s,c.Actor,targetId))
                    return new NativeCommandConstraintV1("SuppressionTargetOutsideAuthoredFixture", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 582);
                var target=s.Actors.Single(a=>a.Id==targetId);var targetLife=s.Lives.Single(l=>l.ActorId==targetId);
                if(targetLife.Dead)return new NativeCommandConstraintV1("InvalidLivingTarget", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 584);
                if(Math.Abs((long)target.X-c.X)>1||Math.Abs((long)target.Y-c.Y)>1)return new NativeCommandConstraintV1("SuppressionTargetOutsideZone", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 585);
                if(rangedCombat.TargetCover==CombatCover.Total)return new NativeCommandConstraintV1("SuppressionTargetHasTotalCover", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 586);
                if(!TestOnlyClubAttackPolicy.DamageConditionCapacity(s,targetId))return new NativeCommandConstraintV1("ConditionHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 587);
            }
            var character=CharacterRuleFacts.ForActor(s,c.Actor);
            int level=grants[0].ClassLevel;
            int dc=checked(8+character.ProficiencyBonus+character.AbilityModifier(CharacterAbility.Constitution));
            facts=new SuppressionFireAssessment{Interval=interval,Weapon=weapon,AmmunitionLots=weapon.LoadedBoltLots.Take(3).ToArray(),
                TargetIds=targetIds,ClassLevel=level,SaveDc=dc};
            return null;
        }

        private string ResolveSuppressionFire(Snapshot s,Command c)
        => ResolveSuppressionFireFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveSuppressionFireFailureV1(Snapshot s,Command c)
        {
            NativeResolutionFailureV1 failure=AssessSuppressionFireFailureV1(s,c,out var facts);if(failure!=null)return failure;
            BreakSanctuaryForHostileSave(s,c.Actor,c.Id);
            var weapon=facts.Weapon;
            if(sourceCampfireCommander&&weapon.GripHands<2)weapon=weapon.WithGrip(2);
            s.RepeatingCrossbows=s.RepeatingCrossbows.Select(x=>x.Id==weapon.Id?weapon.WithMagazine(x.LoadedBoltLots.Skip(3).ToArray()):x).ToArray();
            // c1 level 4 uses common scaling tier S=1. Keep the older Soldier3 fixture's 3d6.
            uint damageBefore=s.RandomState,damageState=damageBefore;long damageWords=0;var dice=new int[sourceCampfireCommander?1:facts.ClassLevel];
            for(int i=0;i<dice.Length;i++){var draw=DiceStream.Draw(damageState,6);dice[i]=draw.Value+1;damageState=draw.NextState;damageWords=checked(damageWords+draw.WordsConsumed);}
            long sharedDamage=dice.Sum(x=>(long)x);s.RandomState=damageState;
            long expiry=SoldierTacticalFeatures.NextFutureStartSlot(s,c.Actor);
            var results=new System.Collections.Generic.List<SuppressionFireTargetResult>();var slows=new System.Collections.Generic.List<SuppressionSlowRecord>();
            int slowIndex=0;
            foreach(string targetId in facts.TargetIds.OrderBy(x=>x,StringComparer.Ordinal)) {
                var actor=s.Actors.Single(x=>x.Id==targetId);var life=s.Lives.Single(x=>x.ActorId==targetId);
                var character=ActorNumericFacts.ForActor(s,targetId);
                // A volley originates at the shooter, not the selected area centre.
                // Steady Aim affects weapon attacks only, never a DEX saving throw.
                var cover=new CoverResult(CampfireTacticalProfile.Cover(s,c.Actor,targetId));
                int modifier=checked(character.AbilityModifier(CharacterAbility.Dexterity)+CharacterAdvancementRules.SaveProficiencyBonus(s,targetId,"DEX")
                    +ExpeditionStrainRules.Current(s,targetId).SavingThrowModifier+cover.DefenseBonus.Value);
                int basis=modifier;var aura=AuraOfFaithRules.Qualify(s,targetId);modifier=AuraOfFaithRules.Modifier(aura,basis);
                uint saveBefore=s.RandomState,saveAfter=saveBefore;long saveWords=0;int natural=0;long total=0;bool success=false;
                bool automaticFailure=life.Hp==0||life.Dead||TestOnlyClubAttackPolicy.ConditionsFor(s,targetId).View().AutomaticStrengthDexterityFailure;
                if(!automaticFailure) {
                    var save=PlaytestDice.RollD20(s.RandomState,TestOnlyClubAttackPolicy.DodgeEffective(s,targetId)?1:0);natural=save.Natural;saveAfter=save.NextRandomState;saveWords=save.WordsConsumed;
                    var rolled=PlaytestRolls.SavingThrow(natural,modifier,facts.SaveDc);total=rolled.Total;success=rolled.Success;s.RandomState=saveAfter;
                }
                AuraOfFaithRules.RecordSave(s,aura,AuraSaveConsumer.SuppressionFire,c.Id,basis,facts.SaveDc,natural,automaticFailure,success,saveBefore,saveAfter,saveWords);
                long targetDamage=success?sharedDamage/2:sharedDamage;
                long afterDefense=SharedTypedDamage.Resolve(s,c.Id,targetId,"piercing",sharedDamage,success).Effective;
                uint lifeBefore=s.RandomState;
                int constitutionSave=checked(character.AbilityModifier(CharacterAbility.Constitution)
                    +CharacterAdvancementRules.SaveProficiencyBonus(s,targetId,"CON")
                    +ExpeditionStrainRules.Current(s,targetId).SavingThrowModifier);
                var rolledDamage=AuraOfFaithRules.Damage(s,life,c.Id,afterDefense,s.RuleClock,lifeBefore,
                    constitutionSaveModifier:constitutionSave,critical:false,melee:false,knockout:KnockoutInstruction.OrdinaryOutcome);
                s.RandomState=rolledDamage.NextRandomState;TestOnlyClubAttackPolicy.ApplyLife(s,life,rolledDamage.Outcome.State);
                results.Add(new SuppressionFireTargetResult(targetId,actor.X,actor.Y,natural,modifier,total,success,targetDamage,afterDefense,
                    saveBefore,saveAfter,saveWords,lifeBefore,rolledDamage.NextRandomState,rolledDamage.WordsConsumed));
                SettleSpellDamage(s,targetId,c.Actor,c.Id,afterDefense);
                if(!success) {
                    if(s.SuppressionSlows.Length+slows.Count>=SoldierTacticalFeatureValidation.MaxSuppressionSlows)return NativeResolutionFailureV1.AtOrigin("SuppressionSlowCapacityReached","engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs",635).AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                    string slowId="suppression-slow."+N(s.Revision+1)+"."+N(slowIndex++);
                    slows.Add(new SuppressionSlowRecord(slowId,c.Id,c.Actor,targetId,s.Revision+1,expiry));
                }
            }
            var volley=new SuppressionFireVolleyRecord(c.Id,s.Revision+1,s.Encounter.TurnOrdinal,c.Actor,weapon.Id,facts.AmmunitionLots,
                s.RuleClock,c.X,c.Y,facts.ClassLevel,facts.SaveDc,dice,sharedDamage,damageBefore,damageState,damageWords,results.ToArray());
            s.SuppressionFireVolleys=s.SuppressionFireVolleys.Concat(new[]{volley}).ToArray();
            s.SuppressionSlows=s.SuppressionSlows.Concat(slows).ToArray();
            var runtime=s.CharacterFeatureRuntime.Single(x=>x.ActorId==c.Actor).UseSuppressionFire();
            s.CharacterFeatureRuntime=s.CharacterFeatureRuntime.Select(x=>x.ActorId==c.Actor?runtime:x).ToArray();
            SetInterval(s,PayActionWithEvidenceV1(s,facts.Interval));return null;
        }

        private string ResolveTacticalAssessment(Snapshot s,Command c)
        => ResolveTacticalAssessmentFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveTacticalAssessmentFailureV1(Snapshot s,Command c)
        {
            NativeResolutionFailureV1 failure=AssessTacticalAssessmentFailureV1(s,c,out var facts);if(failure!=null)return failure;
            if(!CharacterAdvancementRules.SpendBonusAction(s,c.Actor))return NativeResolutionFailureV1.AtOrigin("BonusActionUnavailable","engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs",652);
            var runtime=s.CharacterFeatureRuntime.Single(x=>x.ActorId==c.Actor).UseTacticalAssessment();
            s.CharacterFeatureRuntime=s.CharacterFeatureRuntime.Select(x=>x.ActorId==c.Actor?runtime:x).ToArray();
            long expiry=SoldierTacticalFeatures.NextFutureStartSlot(s,c.Actor);
            var record=new TacticalAssessmentRecord(c.Id,c.Actor,facts.AllyId,c.Target,s.Revision+1,s.RuleClock,expiry,
                facts.ArmorCategory,facts.HasCover,facts.SourceContext);
            s.TacticalAssessments=s.TacticalAssessments.Concat(new[]{record}).ToArray();
            return null;
        }

        private void InitializeRepeatingCrossbow(Snapshot s)
        {
            if(rangedCombat==null)return;
            if(s.SchemaVersion<Snapshot.RepeatingCrossbowSchema||s.Actors.All(a=>a.Id!=rangedCombat.ShooterId)
                ||s.Actors.All(a=>a.Id!=rangedCombat.TargetId)||s.Characters.All(c=>c.ActorId!=rangedCombat.ShooterId)
                ||CharacterRuleFacts.ForActor(s,rangedCombat.ShooterId).AbilityScore(CharacterAbility.Dexterity)!=10)
                throw new ArgumentException("The explicit crossbow fixture does not match the selected actor roster.");
            var shooter=s.Actors.Single(a=>a.Id==rangedCombat.ShooterId);
            var target=s.Actors.Single(a=>a.Id==rangedCombat.TargetId);
            if(shooter.X!=rangedCombat.ShooterX||shooter.Y!=rangedCombat.ShooterY||target.X!=rangedCombat.TargetX||target.Y!=rangedCombat.TargetY)
                throw new ArgumentException("The authored ranged lane does not match the initial combat cells.");
            var oldWeapon=s.Clubs.Single(c=>c.HeldBy==rangedCombat.ShooterId);
            s.Clubs=s.Clubs.Select(c=>c.Id==oldWeapon.Id?new ClubInstance(c.Id,c.ProfileId,c.OwnerId,c.CustodianId,"",shooter.X,shooter.Y):c).ToArray();
            s.Lives=s.Lives.Select(l=>l.ActorId==rangedCombat.ShooterId?ActorLifeRules.Record(l.ActorId,ActorLifeRules.Read(l),l.Prone,new[]{RepeatingCrossbowFixture.WeaponId}):l).ToArray();
            var shooterFacts=CharacterRuleFacts.ForActor(s,rangedCombat.ShooterId);
            s.RepeatingCrossbows=new[]{new RepeatingCrossbowRecord(RepeatingCrossbowFixture.WeaponId,"new.repeating-heavy-crossbow",rangedCombat.ShooterId,
                rangedCombat.ShooterId,rangedCombat.ShooterId,2,shooter.X,shooter.Y)};
            s.AmmunitionLots=new[]{new AmmunitionLotRecord(RepeatingCrossbowFixture.AmmunitionId,"ammunition.crossbow-bolts-20",rangedCombat.ShooterId,
                rangedCombat.ShooterId,20,20,true)};
            s.RangedCombatants=new[]{new RangedCombatantRecord(rangedCombat.ShooterId,shooterFacts.AbilityScore(CharacterAbility.Dexterity),
                rangedCombat.LegacyProficiencyBonusProjection??shooterFacts.ProficiencyBonus,
                rangedCombat.Proficient,rangedCombat.ProficiencySource)};
        }

        private NativeCommandConstraintV1 RangedOutsideEncounterConstraintV1(Command c)
        {
            if(c.Kind==CommandKind.TacticalAssessment)return new NativeCommandConstraintV1("TacticalAssessmentRequiresEncounter", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1052);
            if(c.Kind==CommandKind.SuppressionFire)return rangedCombat==null?new NativeCommandConstraintV1("RangedCommandNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1056):new NativeCommandConstraintV1("RangedCombatRequiresEncounter", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1056);
            return rangedCombat==null?new NativeCommandConstraintV1("RangedCommandNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1059):new NativeCommandConstraintV1("RangedCombatRequiresEncounter", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1059);
        }

        private static bool HasCloseHostile(Snapshot s,ActorState shooter,bool visibleOnly=false)
        {
            return s.WorldSchedule.Order.Where(id=>id!=shooter.Id&&!SoldierTacticalFeatures.IsAlly(s,shooter.Id,id)).Any(id=>{
                if(visibleOnly&&!TestOnlyClubAttackPolicy.CanSee(s,shooter.Id,id))return false;
                var other=s.Actors.Single(a=>a.Id==id);var otherLife=s.Lives.Single(l=>l.ActorId==id);
                bool incapacitated=otherLife.Dead||otherLife.Hp==0||TestOnlyClubAttackPolicy.ConditionsFor(s,id).View().Clauses.Incapacitated;
                return PlanarCombatGeometry.CloseHostileDisadvantage(SourceApproachSpatial.RequestDistanceFeet(s,shooter,other),true,incapacitated,TestOnlyClubAttackPolicy.CanSee(s,id,shooter.Id));
            });
        }

        private string AssessRepeatingCrossbow(Snapshot s,Command c,out RepeatingCrossbowAssessment assessment)
            => AssessRepeatingCrossbowFailureV1(s,c,out assessment)?.Code;

        private NativeResolutionFailureV1 AssessRepeatingCrossbowFailureV1(Snapshot s,Command c,out RepeatingCrossbowAssessment assessment)
            =>AssessRepeatingCrossbowConstraintV1(s,c,out assessment);

        private NativeCommandConstraintV1 AssessRepeatingCrossbowConstraintV1(Snapshot s,Command c,out RepeatingCrossbowAssessment assessment,bool ordinaryReload=false)
        {
            assessment=new RepeatingCrossbowAssessment{Attack=c.Kind==CommandKind.SniperShot||c.Kind==CommandKind.AttackRepeatingCrossbow||c.Kind==CommandKind.WarningShot||c.Kind==CommandKind.CoveringFire,
                Technique=c.Kind};
            if(ordinaryReload&&(!CampfireApproachProfile.IsSelected(s)||s.Encounter!=null||c.Kind!=CommandKind.ReloadRepeatingCrossbow))return new NativeCommandConstraintV1("OrdinaryReloadUnavailable","engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs",785);
            if((rangedCombat==null&&!sourceCampfire)||s.SchemaVersion<Snapshot.RepeatingCrossbowSchema)return new NativeCommandConstraintV1("RangedCommandNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 690);
            if(assessment.Attack&&AttackingFromActiveOverwatchZone(s,c.Actor,c.Target))return new NativeCommandConstraintV1("OverwatchAttackTriggerNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 691);
            if(c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged==null||c.X!=0||c.Y!=0)return new NativeCommandConstraintV1("InvalidRangedPayload", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 692);
            if(!ordinaryReload&&(!s.InventoryCombat||s.Encounter==null))return new NativeCommandConstraintV1("RangedCombatRequiresEncounter", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 693);
            if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 694);
            if(!ordinaryReload&&(c.Actor!=s.Encounter.CurrentActor||c.Ranged.TurnId!=s.Encounter.CurrentTurnId))return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 695);
            var sniperFailure=SniperConstraint(s,c);if(sniperFailure!=null)return sniperFailure;
            var interval=Interval(s,c.Actor);assessment.Interval=interval;
            if(!ordinaryReload&&interval.ActionSpent)return new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 697);
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).Action)return new NativeCommandConstraintV1("ConditionPreventsAction", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 698);
            if(s.RepeatingCrossbows.Length!=1||c.Ranged.WeaponId!=(sourceCampfire?CampfireSourceRosterContent.SoldierWeaponId:RepeatingCrossbowFixture.WeaponId))return new NativeCommandConstraintV1("CrossbowUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 699);
            var weapon=s.RepeatingCrossbows.Single();assessment.Weapon=weapon;
            if(weapon.HeldBy!=c.Actor||weapon.CustodianId!=c.Actor||!s.Lives.Single(l=>l.ActorId==c.Actor).HeldItems.Contains(weapon.Id))return new NativeCommandConstraintV1("CrossbowNotHeld", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 701);
            if(!assessment.Attack) {
                var request=c.Ranged;
                if(c.Target!=""||request.Amount<1||request.AmmoLotId=="")return new NativeCommandConstraintV1("InvalidReloadRequest", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 704);
                var lot=s.AmmunitionLots.SingleOrDefault(x=>x.Id==request.AmmoLotId);
                if(lot==null||lot.CustodianId!=c.Actor||lot.OwnerId!=c.Actor||!lot.Accessible)return new NativeCommandConstraintV1("AmmunitionInaccessible", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 706);
                int space=CampfireTenShotProfile.Capacity(s,weapon)-weapon.LoadedBoltLots.Count;
                if(space==0)return new NativeCommandConstraintV1("MagazineFull", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 707);
                if(request.Amount>space)return new NativeCommandConstraintV1("ReloadExceedsMagazineCapacity", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 708);
                if(request.Amount>RepeatingFiveMagazine.MaxReloadPerAction)return new NativeCommandConstraintV1("ReloadExceedsActionLimit", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 816);
                if(request.Amount>lot.AvailableQuantity)return new NativeCommandConstraintV1("InsufficientCarriedBolts", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 709);
                int available=AvailableHands(s,c.Actor)+(weapon.GripHands==2?1:0);
                if(available<1)return new NativeCommandConstraintV1("LoadingHandRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 711);
                assessment.Amount=request.Amount;assessment.AmmoLot=lot;
                return null;
            }

            var attackRequest=c.Ranged;
            if(c.Target==""||attackRequest.Amount!=0||attackRequest.AmmoLotId!="")return new NativeCommandConstraintV1("InvalidRangedAttackRequest", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 717);
            if((sourceCampfire?!CampfireSourceScenario.Enemies.Contains(c.Target):c.Target!=rangedCombat.TargetId)||!s.WorldSchedule.Order.Contains(c.Target))return new NativeCommandConstraintV1("TargetOutsideEncounter", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 718);
            if(attackRequest.WeaponId!=weapon.Id||weapon.LoadedBoltLots.Count==0)return weapon.LoadedBoltLots.Count==0?new NativeCommandConstraintV1("NoAmmunition", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 719):new NativeCommandConstraintV1("CrossbowUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 719);
            if(c.Kind==CommandKind.WarningShot||c.Kind==CommandKind.CoveringFire) {
                if(s.SchemaVersion<Snapshot.SoldierTacticalTechniquesSchema)return new NativeCommandConstraintV1("TacticalFeatureNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 721);
                string feature=SoldierTacticalFeatures.Technique(c.Kind);
                bool owned=CampfireTechniquesProfile.IsSelected(s)?CampfireTechniquesProfile.Owns(s,c.Actor,c.Kind)
                    :s.CharacterFeatureGrants.Any(x=>x.ActorId==c.Actor&&x.FeatureId==feature
                        &&x.Origin==CharacterFeatureGrantOrigin.InitialClassSelection);
                if(!owned)return new NativeCommandConstraintV1("FeatureNotOwned", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 724);
                var runtime=s.CharacterFeatureRuntime.SingleOrDefault(x=>x.ActorId==c.Actor);if(runtime==null)return new NativeCommandConstraintV1("FeatureRuntimeUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 725);
                if(c.Kind==CommandKind.WarningShot&&runtime.WarningShotRechargeRemaining>0)return new NativeCommandConstraintV1("WarningShotRecharging", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 726);
                if(c.Kind==CommandKind.CoveringFire&&runtime.CoveringFireRechargeRemaining>0)return new NativeCommandConstraintV1("CoveringFireRecharging", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 727);
                if(SoldierTacticalFeatures.IsAlly(s,c.Actor,c.Target))return new NativeCommandConstraintV1("TargetMustBeEnemy", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 728);
            }
            if(!TestOnlyClubAttackPolicy.HasStance(s))return new NativeCommandConstraintV1("StanceRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 730);
            if(s.RangedAttacks.Length==128)return new NativeCommandConstraintV1("RangedAttackHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 731);
            if(s.SchemaVersion>=Snapshot.SoldierTacticalTechniquesSchema&&s.TacticalAttackAudits.Length>=CampfireContinuationProfile.Limit(s,SoldierTacticalFeatureValidation.MaxAttackAudits))return new NativeCommandConstraintV1("TacticalAttackAuditCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 732);
            var shooter=s.Actors.Single(a=>a.Id==c.Actor);var target=s.Actors.Single(a=>a.Id==c.Target);
            if(!sourceCampfire&&(shooter.X!=rangedCombat.ShooterX||shooter.Y!=rangedCombat.ShooterY||target.X!=rangedCombat.TargetX||target.Y!=rangedCombat.TargetY))
                return new NativeCommandConstraintV1("AuthoredRangedLaneRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 735);
            var life=s.Lives.SingleOrDefault(l=>l.ActorId==c.Target);if(life==null||life.Dead)return new NativeCommandConstraintV1("InvalidLivingTarget", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 736);
            if(!TestOnlyClubAttackPolicy.DamageConditionCapacity(s,c.Target))return new NativeCommandConstraintV1("ConditionHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 737);
            if(RepeatingCrossbowAttackHands(s,c.Actor,weapon)<2)return new NativeCommandConstraintV1("TwoHandsRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 738);
            var physicalFailure=TestOnlyClubAttackPolicy.PhysicalAttackConstraintV1(s,c.Actor);if(physicalFailure!=null)return physicalFailure;
            var combatant=s.RangedCombatants.Single(x=>x.ActorId==c.Actor);
            var attackerFacts=CharacterRuleFacts.ForActor(s,c.Actor);
            var targetFacts=ActorNumericFacts.ForActor(s,c.Target);
            int targetDex=targetFacts.AbilityScore(CharacterAbility.Dexterity);
            int armorClass=EffectiveArmorClass(s,c.Target,targetDex);
            bool targetLocationKnown=(sourceCampfire||rangedCombat.TargetLocationKnown)
                &&(!ObservationRules.Enabled(s)||ObservationRules.LocationKnown(s,c.Actor,c.Target));
            bool lineOfFireClear=(sourceCampfire||rangedCombat.LineOfFireClear)
                &&(!ObservationRules.Enabled(s)||ObservationGeometry.LineOfEffectClear(s,c.Actor,c.Target));
            bool targetVisible=(sourceCampfire||rangedCombat.TargetVisible)&&TestOnlyClubAttackPolicy.CanSee(s,c.Actor,c.Target);
            long distance=SourceApproachSpatial.RequestDistanceFeet(s,shooter,target);
            if(c.Kind==CommandKind.WarningShot&&(distance>60||!targetVisible))return new NativeCommandConstraintV1("WarningShotRequiresVisibleTargetWithin60Feet", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 751);
            if(c.Kind==CommandKind.CoveringFire&&(!targetLocationKnown||!targetVisible))return new NativeCommandConstraintV1("CoveringFireRequiresPerceivedTarget", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 752);
            bool attackerUnseen=!TestOnlyClubAttackPolicy.CanSee(s,c.Target,c.Actor);
            bool attackerInvisibleKnown=!ObservationRules.Enabled(s)||ObservationRules.InvisibleRevealed(s,c.Target,c.Actor);
            bool targetInvisibleKnown=!ObservationRules.Enabled(s)||ObservationRules.InvisibleRevealed(s,c.Actor,c.Target);
            bool targetUnseenDisadvantage=!targetVisible&&!(ObservationRules.Enabled(s)&&targetInvisibleKnown
                &&ObservationRules.InvisibleIsOnlySightBlocker(s,c.Actor,c.Target));
            bool attackerUnseenAdvantage=attackerUnseen&&!(ObservationRules.Enabled(s)&&attackerInvisibleKnown
                &&ObservationRules.InvisibleIsOnlySightBlocker(s,c.Target,c.Actor));
            bool closeHostile=HasCloseHostile(s,shooter);
            var attackerLife=s.Lives.Single(x=>x.ActorId==c.Actor);
            var incomingEffects=SoldierTacticalFeatures.ForAttack(s,c.Actor,c.Target);
            assessment.Adjustment=CampfireWeaponPosition.ForShot(s,c,c.Actor,c.Target);
            int flatAttack=checked((attackerLife.LinkedInjuries.Contains((int)Injury.OffensiveTrauma)?-1:0)-incomingEffects.CoveringFirePenalty
                +incomingEffects.TacticalAssessmentBonus+ExpeditionStrainRules.Current(s,c.Actor).AttackModifier+ConsecrationRules.AttackModifier(s,c.Actor)
                +SourcePoisonRules.AttackPenalty(s,c.Actor)+assessment.Adjustment.Position.Bonus);
            var rangedFacts=new RangedAttackRequest(distance,
                RepeatingCrossbowShotRules.NormalRangeFeet,RepeatingCrossbowShotRules.MaximumRangeFeet,armorClass,
                attackerFacts.AbilityModifier(CharacterAbility.Dexterity),attackerFacts.ProficiencyBonus,combatant.CrossbowProficient,flatAttack,
                sourceCampfire?assessment.Adjustment.EffectiveCover:rangedCombat.TargetCover,targetLocationKnown,targetVisible,lineOfFireClear,attackerUnseen,closeHostile,
                TestOnlyClubAttackPolicy.CombatConditions(s,c.Actor),TestOnlyClubAttackPolicy.CombatConditions(s,c.Target),
                attackerInvisibleLocationKnown:attackerInvisibleKnown,targetInvisibleLocationKnown:targetInvisibleKnown,
                frightenedSourceVisible:FrightenedRules.VisibleSource(s,c.Actor),
                additionalDisadvantageSources:(incomingEffects.WarningShot?1:0)
                    +(TestOnlyClubAttackPolicy.DodgeEffective(s,c.Target)&&TestOnlyClubAttackPolicy.CanSee(s,c.Target,c.Actor)?1:0),
                targetUnseenDisadvantage:targetUnseenDisadvantage,attackerUnseenAdvantage:attackerUnseenAdvantage);
            int carriedBolts=s.AmmunitionLots.Where(x=>x.CustodianId==c.Actor&&x.Accessible).Sum(x=>x.AvailableQuantity);
            var shotFailure=RepeatingCrossbowShotRules.CheckLegality(rangedFacts,RepeatingFiveMagazine.FromWeapon(s,weapon),carriedBolts);
            if(shotFailure!=RepeatingCrossbowShotFailure.None)return ShotFailureConstraintV1(shotFailure);
            string projectileFailure=ProjectileHitCapacity(s,weapon.LoadedBoltLots[0],c.Target);
            if(projectileFailure!=null)return new NativeCommandConstraintV1(projectileFailure,"engine/com.decennium.foundation/Laboratory/Model/SoldierSniperShot.cs",99);
            var poisonCapacity=SourcePoisonRules.AssessAttackCapacity(s,c.Actor,c.Target,"");if(poisonCapacity!=null)return poisonCapacity;
            assessment.Concealed=c.Kind==CommandKind.SniperShot&&attackerUnseenAdvantage;
            assessment.AttackFacts=rangedFacts;assessment.CarriedBolts=carriedBolts;
            return null;
        }

        private string ResolveRepeatingCrossbow(Snapshot s,Command c)
        => ResolveRepeatingCrossbowFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveRepeatingCrossbowFailureV1(Snapshot s,Command c)
        {
            NativeResolutionFailureV1 failure=AssessRepeatingCrossbowFailureV1(s,c,out var assessment);
            if(failure!=null)return failure;
            if(assessment.Attack)return ResolveRepeatingAttackFailureV1(s,c,assessment);
            ApplySourceReloadTransfer(s,assessment);
            SetInterval(s,PayActionWithEvidenceV1(s,assessment.Interval));return null;
        }

        private static void ApplySourceReloadTransfer(Snapshot s,RepeatingCrossbowAssessment assessment)
        {
            var lot=assessment.AmmoLot;var weapon=assessment.Weapon;
            // Release one hand to load. The successor restores its existing grip
            // afterwards. Historical reloads finish holding the weapon one-handed.
            int grip=CampfireTenShotProfile.IsSelected(s)?weapon.GripHands:1;
            s.AmmunitionLots=s.AmmunitionLots.Select(x=>x.Id==lot.Id?x.WithAvailable(x.AvailableQuantity-assessment.Amount):x).ToArray();
            s.RepeatingCrossbows=s.RepeatingCrossbows.Select(x=>x.Id==weapon.Id
                ?new RepeatingCrossbowRecord(x.Id,x.ProfileId,x.OwnerId,x.CustodianId,x.HeldBy,grip,x.CellX,x.CellY,x.LoadedBoltLots.Concat(Enumerable.Repeat(lot.Id,assessment.Amount)).ToArray()):x).ToArray();
        }

        private string ResolveRepeatingAttack(Snapshot s,Command c,RepeatingCrossbowAssessment assessment)
        => ResolveRepeatingAttackFailureV1(s,c,assessment)?.Code;

        private NativeResolutionFailureV1 ResolveRepeatingAttackFailureV1(Snapshot s,Command c,RepeatingCrossbowAssessment assessment)
        {
            var weapon=assessment.Weapon;var interval=assessment.Interval;
            bool changedGrip=weapon.LoadedBoltLots.Count>0&&weapon.GripHands==1;
            if(changedGrip)
                s.RepeatingCrossbows=s.RepeatingCrossbows.Select(x=>x.Id==weapon.Id?x.WithGrip(2):x).ToArray();
            weapon=s.RepeatingCrossbows.Single(x=>x.Id==weapon.Id);
            var attackerFacts=CharacterRuleFacts.ForActor(s,c.Actor);
            var life=s.Lives.Single(x=>x.ActorId==c.Target);
            uint randomBefore=s.RandomState;
            string attackId="ranged."+N(s.Revision+1);string technique=SoldierTacticalFeatures.Technique(c.Kind);
            RecordProjectileFiringEvidence(s,c);
            NativeResolutionFailureV1 captureFailure=SoldierTacticalFeatures.CaptureAndConsumeFailureV1(s,attackId,c.Actor,c.Target,technique,out _);
            if(captureFailure!=null)return changedGrip?captureFailure.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation):captureFailure;
            var shot=RepeatingCrossbowShotRules.Resolve(randomBefore,assessment.AttackFacts,RepeatingFiveMagazine.FromWeapon(s,weapon),assessment.CarriedBolts,c.Kind==CommandKind.SniperShot?12:10);
            if(!shot.Legal) {
                var shotFailure=ShotFailureCodeFailureV1(shot.Failure);
                // Defensive return after the same preflight legality checks. Older schemas
                // do not append an attack audit; don't invent a completed mutation there.
                return changedGrip||s.SchemaVersion>=Snapshot.SoldierTacticalTechniquesSchema
                    ?shotFailure?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation):shotFailure;
            }
            SourcePoisonRules.ConsumeAttackPenalty(s,c.Actor,attackId);
            var ammunitionLot=weapon.LoadedBoltLots[0];
            var magazine=weapon.LoadedBoltLots.Skip(1).ToArray();
            s.RepeatingCrossbows=s.RepeatingCrossbows.Select(x=>x.Id==weapon.Id?x.WithMagazine(magazine):x).ToArray();
            uint effectsSeed=shot.RandomStateAfter,next=effectsSeed;int[] dice=shot.DamageDice.ToArray();long diceWords=shot.RandomWordsConsumed-shot.Attack.Roll.WordsConsumed;
            int flatDamage=0,ammoModifier=0,dexModifier=0,otherModifier=0;long damageTotal=0,initialDamage=0,concealmentBonus=0,afterDefense=0;RolledDamage rolled=null;
            if(shot.Attack.Attack.Hit) {
                int aggressive=c.Kind==CommandKind.WarningShot?0:TestOnlyClubAttackPolicy.ActiveStance(s,c.Actor)?.Kind==CombatStance.Aggressive?2:0;
                dexModifier=c.Kind==CommandKind.WarningShot?0:attackerFacts.AbilityModifier(CharacterAbility.Dexterity);
                otherModifier=aggressive;ammoModifier=ProjectileModifier(s,ammunitionLot,c.Target);
                flatDamage=checked(dexModifier+otherModifier+ammoModifier);
                initialDamage=Math.Max(0L,dice.Sum(x=>(long)x)+flatDamage);
                concealmentBonus=assessment.Concealed?SoldierSniperShotRules.Bonus(initialDamage):0;
                damageTotal=checked(initialDamage+concealmentBonus);
                afterDefense=SharedTypedDamage.Resolve(s,attackId,c.Target,"piercing",damageTotal).Effective;
                int constitutionSave=checked(ActorNumericFacts.ForActor(s,c.Target).AbilityModifier(CharacterAbility.Constitution)
                    +CharacterAdvancementRules.SaveProficiencyBonus(s,c.Target,"CON")
                    +ExpeditionStrainRules.Current(s,c.Target).SavingThrowModifier);
                rolled=AuraOfFaithRules.Damage(s,life,CampfireMeleeProfile.IsSelected(s)?attackId:c.Id,afterDefense,s.RuleClock,effectsSeed,
                    constitutionSaveModifier:constitutionSave,critical:shot.Attack.Critical,melee:false,knockout:KnockoutInstruction.OrdinaryOutcome);
                next=rolled.NextRandomState;
            } else {dice=Array.Empty<int>();}
            var attack=shot.Attack.Attack;
            string shotKind=c.Kind==CommandKind.SniperShot?"sniper":c.Kind==CommandKind.WarningShot?"warning":c.Kind==CommandKind.CoveringFire?"covering":"ordinary";
            var amendment=SoldierSniperContent.IsEnabled(s)?new RangedDamageAmendment(shotKind,c.Kind==CommandKind.SniperShot?12:10,
                dexModifier,ammoModifier,otherModifier,assessment.Concealed,concealmentBonus,initialDamage):null;
            var damage=new RangedDamageRoll(dice,flatDamage,damageTotal,afterDefense,diceWords,effectsSeed,
                next,rolled?.WordsConsumed??0,rolled?.WoundRoll?.Natural??0,rolled?.InjuryD6??0,rolled?.StableD4??0,amendment);
            if(shot.Attack.Attack.Hit)TestOnlyClubAttackPolicy.ApplyLife(s,life,rolled.Outcome.State);
            var recordedAttack=new CombatAttackRoll(shot.Attack.Roll.First,shot.Attack.Roll.Second??0,shot.Attack.Roll.Natural,
                shot.Attack.AttackModifier,shot.Attack.EffectiveArmorClass,shot.Attack.Attack.Hit,shot.Attack.Critical,
                randomBefore,shot.Attack.Roll.NextRandomState,shot.Attack.Roll.WordsConsumed);
            s.RangedAttacks=s.RangedAttacks.Concat(new[]{new RangedAttackRecord(attackId,s.Revision+1,s.Encounter.TurnOrdinal,
                c.Actor,c.Target,weapon.Id,ammunitionLot,s.RuleClock,recordedAttack,damage)}).ToArray();
            ConsecrationRules.RecordAttack(s,attackId,c.Actor,recordedAttack.Modifier);
            if(shot.Attack.Attack.Hit)SoldierTacticalFeatures.ApplyHit(s,attackId,c.Actor,c.Target,c.Kind);
            SoldierTacticalFeatures.StartRecharge(s,c.Actor,c.Kind);
            s.RandomState=next;SetInterval(s,PayActionWithEvidenceV1(s,interval));
            if(c.Kind==CommandKind.SniperShot&&!CharacterAdvancementRules.SpendBonusAction(s,c.Actor))
                throw new InvalidOperationException("Admitted Sniper Shot lost its Bonus Action.");
            SettleProjectileHit(s,c,ammunitionLot,c.Target,attackId,shot.Attack.Attack.Hit);
            SettleSpellDamage(s,c.Target,c.Actor,c.Id,afterDefense);return null;
        }

        private static string ShotFailureCode(RepeatingCrossbowShotFailure failure)
            => ShotFailureCodeFailureV1(failure)?.Code;

        private static NativeResolutionFailureV1 ShotFailureCodeFailureV1(RepeatingCrossbowShotFailure failure)
            =>ShotFailureConstraintV1(failure);

        private static NativeCommandConstraintV1 ShotFailureConstraintV1(RepeatingCrossbowShotFailure failure)
        {
            if(failure==RepeatingCrossbowShotFailure.NoAmmunition)return new NativeCommandConstraintV1("NoAmmunition", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 847);
            if(failure==RepeatingCrossbowShotFailure.WrongWeaponRangeProfile)return new NativeCommandConstraintV1("RangedAttackWrongWeaponRangeProfile", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 848);
            if(failure==RepeatingCrossbowShotFailure.UnknownTargetLocation)return new NativeCommandConstraintV1("RangedAttackUnknownTargetLocation", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 849);
            if(failure==RepeatingCrossbowShotFailure.BlockedLineOfFire)return new NativeCommandConstraintV1("RangedAttackBlockedLineOfFire", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 850);
            if(failure==RepeatingCrossbowShotFailure.TotalCover)return new NativeCommandConstraintV1("RangedAttackTotalCover", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 851);
            return new NativeCommandConstraintV1("RangedAttackOutOfRange", "engine/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs", 852);
        }
        private static string N(long value)=>value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Small headless driver for the admitted Repeating crossbow commands. It selects an
    /// admissible shot first, otherwise loads the largest legal quantity, then submits that normal
    /// command through Simulation.Execute. This is a development harness, not game AI.</summary>
    public sealed class RepeatingCrossbowHeadlessController
    {
        public CommandResult Act(Simulation simulation,Authority authority,string actor)
        {
            if(simulation==null)throw new ArgumentNullException(nameof(simulation));
            if(authority==null)throw new ArgumentNullException(nameof(authority));
            if(!Validation.ValidId(actor))throw new ArgumentException("Invalid actor.",nameof(actor));
            var options=simulation.DiscoverCommands(authority,actor);
            var selected=options.FirstOrDefault(x=>x.Query.Admissible&&x.Command.Kind==CommandKind.AttackRepeatingCrossbow)
                ??options.Where(x=>x.Query.Admissible&&x.Command.Kind==CommandKind.ReloadRepeatingCrossbow)
                    .OrderByDescending(x=>x.Command.Ranged.Amount).FirstOrDefault();
            return selected==null?null:simulation.Execute(authority,selected.Command);
        }
    }
}
#endif
