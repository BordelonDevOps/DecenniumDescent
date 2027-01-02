#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>A supported, actually owned action remains visible even when it has no admitted
    /// variant. These presentation facts grant no authority and never supply executable commands.</summary>
    public sealed class CampfireActionCard
    {
        public CommandKind Kind { get; }
        public IReadOnlyList<Command> AvailableCommands { get; }
        public bool Available => AvailableCommands.Count != 0;
        public string NativeReason { get; }
        public string BlockedReason { get; }
        public string Description { get; }
        public string EquipmentGuidance { get; }
        internal CampfireActionCard(CommandKind kind,IEnumerable<Command> commands,string nativeReason,
            string blockedReason,string description,string equipmentGuidance)
        {
            Kind=kind;AvailableCommands=Array.AsReadOnly(commands.ToArray());NativeReason=Available?"":nativeReason??"";
            BlockedReason=Available?"":blockedReason??"No legal option in the current state.";
            Description=description??"";EquipmentGuidance=equipmentGuidance??"";
        }
    }

    /// <summary>Source128 presentation catalog. Only connected handlers and actual owned source
    /// grants are catalogued; missing class mechanics do not become contextual action cards.</summary>
    public static class CampfireActionPresentationCatalog
    {
        internal sealed class Projection
        {
            internal Command[] Commands { get; }
            internal IReadOnlyList<CampfireActionCard> Cards { get; }
            internal Projection(Command[] commands,IReadOnlyList<CampfireActionCard> cards)
            {Commands=commands;Cards=cards;}
        }

        public static Command Intent(Command command)=>command?.Kind==CommandKind.DeclareCampfireOpening?command.CampfireOpening.Intent:command;

        internal static IReadOnlyList<CampfireActionCard> Build(Snapshot s,string actor,
            IReadOnlyList<Command> available,IReadOnlyDictionary<CommandKind,string> refusals)
        {
            if(!CampfireGenesisProfile.IsSelected(s)||!CampfireSourceScenario.Party.Contains(actor))
                return Array.Empty<CampfireActionCard>();
            var kinds=SupportedKinds(s,actor).Concat(available.Select(x=>Intent(x).Kind)).Distinct().ToArray();
            return Array.AsReadOnly(kinds.Select(kind=> {
                var commands=available.Where(x=>Intent(x).Kind==kind).ToArray();
                string native=refusals.TryGetValue(kind,out var code)&&SafeReason(code)?code:"";
                return new CampfireActionCard(kind,commands,native,commands.Length==0?Blocked(s,actor,kind,native):"",
                    Describe(s,actor,kind),Equipment(s,actor,kind));
            }).ToArray());
        }

        private static bool Owns(Snapshot s,string actor,string feature)
            =>s.CharacterFeatureGrants.Any(x=>x.ActorId==actor&&x.FeatureId==feature&&CampfireGenesisProfile.ValidGrant(s,x));

        private static IEnumerable<CommandKind> SupportedKinds(Snapshot s,string actor)
        {
            yield return CommandKind.AttackMeleeWeapon;
            yield return CommandKind.HandleMeleeWeapon;
            yield return CommandKind.TacticalStep;
            yield return CommandKind.SelectCombatStance;
            yield return CommandKind.Disengage;
            yield return CommandKind.StandFromProne;
            if(CampfireApproachProfile.IsSelected(s)) {
                yield return CommandKind.Hide;
                yield return CommandKind.Search;
            }
            if(s.PortableEquipment.Any(x=>x.OwnerId==actor&&x.ProfileId=="armor-and-shields.shield")) {
                yield return CommandKind.DoffPortableShield;
                yield return CommandKind.EquipPortableItem;
                yield return CommandKind.HandlePortableEquipment;
            }
            if(s.RepeatingCrossbows.Any(x=>x.OwnerId==actor)) {
                yield return CommandKind.AttackRepeatingCrossbow;
                yield return CommandKind.ReloadRepeatingCrossbow;
            }
            if(SoldierSniperShotRules.Owns(s,actor))yield return CommandKind.SniperShot;
            foreach(var kind in new[]{CommandKind.WarningShot,CommandKind.CoveringFire})
                if(CampfireTechniquesProfile.Owns(s,actor,kind))yield return kind;
            if(CampfireOverwatchProfile.Owns(s,actor))yield return CampfireCoordinatedProfile.IsSelected(s)&&!s.InventoryCombat
                ?CommandKind.PrepareOverwatch:CommandKind.DesignateOverwatch;
            if(CampfireCoordinatedProfile.IsSelected(s)&&actor==CampfireSourceRosterContent.Thief) {
                if(!s.InventoryCombat)yield return CommandKind.PrepareBackstab;
                else {
                    if(CampfireThiefValidation.Owns(s,CampfireThiefValidation.Cunning))yield return CommandKind.UseCunningMovement;
                    if(CampfireThiefValidation.Owns(s,CampfireThiefValidation.Vanish))yield return CommandKind.UseVanish;
                }
            }
            if(s.InventoryCombat)foreach(var kind in new[]{CommandKind.TacticalAssessment,CommandKind.SuppressionFire})
                if(CampfireCommanderProfile.Owns(s,actor,kind))yield return kind;
            if(CampfireRepositionProfile.Owns(s,actor))yield return CommandKind.ActivateTacticalReposition;
            if(Owns(s,actor,CharacterFeatureIds.CommandStep))yield return CommandKind.OfferCommandStep;
            if(CampfireHealingProfile.Owns(s,actor,ClericRpProfile.HealingRite))yield return CommandKind.UseHealingRite;
            if(CampfireConsecrationProfile.Owns(s,actor,ConsecrationProfile.Consecrate))yield return CommandKind.UseConsecrate;
            if(CampfireInvocationProfile.Owns(s,actor))yield return CommandKind.UseDivineInvocation;
            if(s.InventoryCombat&&actor==CampfireSourceRosterContent.Cleric&&s.SourceWard!=null){
                if(s.SourceWard.ShieldPending){
                    yield return CommandKind.CastShield;
                    yield return CommandKind.DeclineShield;
                }
                yield return CommandKind.CastArcaneWard;
                yield return CommandKind.CastSanctuary;
                if(CampfireMedicProfile.IsSelected(s))yield return CommandKind.UseTraumaResponse;
                yield return CommandKind.CastSpareTheDying;
                if(s.SourceWard.SanctuaryTarget!="")yield return CommandKind.EndSanctuary;
            }
            if(s.InventoryCombat&&actor==CampfireSourceRosterContent.Cleric&&CampfireChantProfile.IsSelected(s)){
                yield return s.SourceChant?.Active==true?CommandKind.MaintainSacredChant:CommandKind.StartSacredChant;
                if(s.SourceChant?.Active==true&&s.Encounter?.CurrentActor==actor)yield return CommandKind.EndSacredChant;
            }
            if(s.InventoryCombat&&CampfireFeintProfile.Owns(s,actor))yield return CommandKind.UseFeint;
            if(s.InventoryCombat&&actor==CampfireSourceRosterContent.Paladin&&CampfireBulwarkProfile.IsSelected(s))
                yield return CommandKind.TakeGuard;
            if(s.InventoryCombat&&CampfireProtectiveProfile.Owns(s,actor))yield return CommandKind.UseProtectiveStance;
            if(s.InventoryCombat&&CampfireGuardianProfile.Owns(s,actor,CampfireGuardianProfile.Challenge))
                yield return CommandKind.UseRighteousChallenge;
            if(s.InventoryCombat&&CampfireGuardianProfile.Owns(s,actor,CampfireGuardianProfile.Bolstering))
                yield return CommandKind.UseBolsteringPresence;
            if(CampfireDivineSmiteProfile.Owns(s,actor))yield return CommandKind.UseDivineSmite;
            if(CampfireLayOnHandsProfile.Owns(s,actor))yield return CommandKind.UseLayOnHands;
            if(CampfireBlessingProfile.Owns(s,actor))yield return CommandKind.CastKnownSpell;
            if(CampfireSmiteProfile.Owns(s,actor))yield return CommandKind.ResolveMercifulSmite;
            if(CampfireHealingProfile.Owns(s,actor,CampfireHealingProfile.MercyFeature))yield return CommandKind.SelectMercyBeneficiaries;
            if(CampfirePoisonProfile.Owns(s,actor))yield return CommandKind.ApplyPreparedPoison;
        }

        // Only own allowances/readiness and ordinary exposed-target constraints are copied to
        // presentation. Unknown/internal protection or history failures are not disclosed here.
        private static bool SafeReason(string code)
            =>new[]{"WrongRegularTurn","TacticalChoicePending","ActionAlreadySpent","BonusActionAlreadySpent",
                "HideAttemptUnchanged","ActionAlreadySpent","VanishUseUnavailable","CunningMovementRecharging",
                "BonusActionUnavailable","ReactionUnavailable","ConditionPreventsAction","ActorCannotAct",
                "StanceRequired","TargetOutOfReach","TargetOutOfRange","NoAmmunition","CrossbowNotHeld",
                "TwoHandsRequired","LoadingHandRequired","MagazineFull","AmmunitionInaccessible",
                "InsufficientCarriedBolts","InsufficientResonance","InsufficientConviction",
                "TraumaKitInaccessible","TraumaFreeHandRequired","TraumaKitExhausted","TraumaRequiresStationaryAccess",
                "ChantAlreadyActive","ChantMaintenanceNotDue","ChantCannotConcentrate",
                "InsufficientLayOnHandsPoints","WarningShotRecharging","CoveringFireRecharging",
                "InsufficientLoadedBolts","TacticalAssessmentRecharging","SuppressionFireRecharging",
                "DivineInvocationRecharging","SourceWeaponNotHeld","HandlingHandRequired",
                "InteractionBudgetUnavailable","ShieldMustBeDoffedToDrop","ShieldMustBeHeldToDon",
                "ShieldNotWorn","SourceWeaponNotBodyStowed","SourceWeaponNotGrounded",
                "LayOnHandsFreeHandRequired","SpellSomaticHandUnavailable","SpellVerbalComponentUnavailable",
                "RankedCastingBlockedByDissonance","ActivityMustBeginAtOwnStart","OrdinaryActivityAlreadyPending","ActionUnavailable","ActivityRequiresStationaryActor"}.Contains(code,StringComparer.Ordinal);

        private static string Blocked(Snapshot s,string actor,CommandKind kind,string native)
        {
            var life=s.Lives.Single(x=>x.ActorId==actor);
            if(life.Dead)return "This character is dead.";
            if(!ActorLifeRules.CanAct(s,actor))return "This character cannot currently act.";
            if(TestOnlySharedWorldPolicy.PendingCalendarChoice(s))return "Resolve the pending response first.";
            if(s.Encounter==null&&CampfireApproachProfile.IsSelected(s)){
                if(kind==CommandKind.PrepareBackstab)return s.SourceApproach.Phase!=CampfireApproachPhase.Approach
                    ?"Enter the campsite before planning a strike.":!SourceThiefRules.AttemptedHide(s)
                    ?"Use Hide before planning a strike.":"Stand within 5 ft of a visible dwarf with a finesse blade ready.";
                if(kind==CommandKind.PrepareOverwatch)return s.SourceApproach.Phase!=CampfireApproachPhase.Approach
                    ?"Enter the campsite to prepare Overwatch.":"Stand still with a loaded crossbow, a clear zone and a Bonus Action available.";
                if(kind==CommandKind.DesignateOverwatch)return "Available on your combat turn. Prepare and load your crossbow before combat.";
                if(s.SourceApproach.PendingActivity!=null)return "Finish or cancel the current preparation first.";
                if(native=="ActivityMustBeginAtOwnStart")return "Continue time to this companion’s next Start before beginning this activity.";
                if(native=="ActivityRequiresStationaryActor")return "Finish the current movement step before preparing.";
            } else if(s.Encounter==null||s.Encounter.CurrentActor!=actor)return "Wait for this character's turn.";
            if(s.InventoryCombat&&CampfireCoordinatedProfile.IsSelected(s)){
                if(kind==CommandKind.Hide&&actor==CampfireSourceRosterContent.Thief)
                    return native=="NoNewHidingOpportunity"?"Find new cover, break sight or use Vanish."
                        :native=="ActionAlreadySpent"?"Hide requires an Action.":"Break enemy sight and keep an Action available.";
                if(kind==CommandKind.UseCunningMovement)
                    return SourceThiefRules.CunningRecharge(s)>0?"Recharging · "+SourceThiefRules.CunningRecharge(s)+" turn starts left."
                        :"Needs a Bonus Action and a free destination within half Speed.";
                if(kind==CommandKind.UseVanish)return SourceThiefRules.VanishAvailable(s)?"Needs a Bonus Action.":"Vanish spent · recovers on a short rest.";
            }
            if(kind==CommandKind.TakeGuard){
                if(SourceGuardRules.Ready(s))return "Guard is ready for the next attack.";
                if(SourceGuardRules.Cancelled(TestOnlyClubAttackPolicy.ConditionsFor(s,actor).View().Clauses))
                    return "Cannot Guard while Staggered.";
                if(SourceGuardRules.Active(s))return "The first attack has spent your Guard bonus.";
                if(!TestOnlyClubAttackPolicy.HasStance(s))return "Choose a stance first.";
                if(s.WorldIntervals.Any(i=>i.ActorId==actor&&i.ActionSpent))return "Action already spent this turn.";
                return "Guard is unavailable right now.";
            }
            if(kind==CommandKind.UseProtectiveStance&&s.SourceProtective!=null)
                return SourceProtectiveRules.Active(s)
                    ?SourceProtectiveRules.Available(s)?"Already active. Interpose when an adjacent ally takes a weapon hit."
                        :"Already active. Interpose is unavailable."
                    :"Protective Stance already used. Recharges on a short rest.";
            if(kind==CommandKind.UseRighteousChallenge&&s.SourceChallenge!=null)
                return "Challenge already used this encounter.";
            if(kind==CommandKind.UseBolsteringPresence&&s.SourceBolstering!=null)
                return "Bolstering Presence already used. Recharges on a short rest.";
            if(kind==CommandKind.UseTraumaResponse){
                if(s.Encounter?.CurrentActor!=actor)return "Available on the Cleric’s turn.";
                if(!TestOnlyClubAttackPolicy.HasStance(s))return "Choose a stance first.";
                if(s.WorldIntervals.Any(i=>i.ActorId==actor&&i.ActionSpent))return "Already used this turn’s Action.";
                if(CampfireMedicProfile.Remaining(s)==0)return "No healer’s kit charges left.";
                if(native=="TraumaKitInaccessible")return "The healer’s kit must be within reach.";
                if(native=="TraumaFreeHandRequired"){
                    bool dying=s.Lives.Any(l=>l.ActorId!=actor&&CampfireSourceScenario.Party.Contains(l.ActorId)
                        &&l.Hp==0&&!l.Dead&&!l.Stable);
                    return dying?"Needs a free hand and a clear path to a dying ally within 5 ft."
                        :"No dying ally. Use healing for injured or stable allies. Aid also requires a free hand.";
                }
                if(native=="TraumaRequiresStationaryAccess")return "Finish moving before using the kit.";
                return "Move beside a dying ally. Stable companions need healing instead.";
            }
            if(CampfireWardProfile.Own(kind)&&s.SourceWard!=null){
                if(!CampfireWardProfile.IsResponse(kind)&&!TestOnlyClubAttackPolicy.HasStance(s))return "Choose a stance first.";
                if(kind!=CommandKind.EndSanctuary){
                    if(!TestOnlySharedWorldPolicy.WardHandsAvailable(s))return "Needs a free hand. Stow the mace under Weapons.";
                    if(kind!=CommandKind.CastSpareTheDying&&!TestOnlySharedWorldPolicy.WardFocusAvailable(s))return "Wear the holy symbol to cast.";
                }
                if(native=="ActionAlreadySpent")return "Action already spent this turn.";
                if(native=="InsufficientResonance")return "Needs "+TestOnlySharedWorldPolicy.WardCost(s,kind)+" RP.";
                if(native=="RankedCastingBlockedByDissonance")return "Too much Dissonance for ranked spells.";
                if(kind==CommandKind.CastSpareTheDying)return "Needs a dying companion at 0 HP within 30 ft.";
                if(native=="SpellVerbalComponentUnavailable")return "The Cleric cannot speak.";
            }
            if(CampfireChantCommands.Own(kind)&&s.InventoryCombat&&!TestOnlyClubAttackPolicy.HasStance(s))
                return "Choose a combat stance first.";
            if(kind==CommandKind.MaintainSacredChant&&!SourceChantRules.ReadyToMaintain(s))
                return "Already chanted this turn. Sustain on your next turn.";
            int cooldown=CommanderRecharge(s,actor,kind);
            if(cooldown>0)return "Recharging · "+cooldown+" Soldier turn"+(cooldown==1?"":"s")+" remaining.";
            switch(native) {
                case "ActionAlreadySpent":return "Action already spent this turn.";
                case "BonusActionAlreadySpent":case "BonusActionUnavailable":return "Bonus Action is unavailable this turn.";
                case "StanceRequired":return "Choose a combat stance first.";
                case "TargetOutOfReach":return "No legal target is within melee reach.";
                case "TargetOutOfRange":return "No legal target is within range.";
                case "NoAmmunition":return "The crossbow magazine is empty. Reload first.";
                case "CrossbowNotHeld":return "The actual crossbow must be held.";
                case "LoadingHandRequired":return "Free a hand before reloading.";
                case "TwoHandsRequired":return "The required weapon grip is unavailable.";
                case "MagazineFull":return "The crossbow magazine is already full.";
                case "InsufficientCarriedBolts":case "AmmunitionInaccessible":return "No accessible reserve bolts for this reload.";
                case "InsufficientResonance":return "Not enough RP.";
                case "InsufficientConviction":return "Not enough Conviction.";
                case "ChantAlreadyActive":return "Sacred Chant is already active.";
                case "ChantMaintenanceNotDue":return "Sustain on your next turn.";
                case "ChantCannotConcentrate":return "The Cleric cannot concentrate right now.";
                case "InsufficientLayOnHandsPoints":return "Not enough Lay on Hands points.";
                case "WarningShotRecharging":case "CoveringFireRecharging":case "DivineInvocationRecharging":return "This ability is recharging.";
                case "SourceWeaponNotHeld":return "Draw a weapon before attacking.";
                case "HandlingHandRequired":case "LayOnHandsFreeHandRequired":case "SpellSomaticHandUnavailable":return "A free hand is required.";
                case "InteractionBudgetUnavailable":return "No handling allowance remains this turn.";
                case "ShieldMustBeDoffedToDrop":return "Remove the worn shield before dropping it.";
                case "ShieldMustBeHeldToDon":return "The shield must be held before equipping it.";
                case "ShieldNotWorn":return "The shield is not currently worn.";
                case "SourceWeaponNotBodyStowed":return "This item is not currently stowed on the character.";
                case "SourceWeaponNotGrounded":return "This item is not on the ground.";
                case "SpellVerbalComponentUnavailable":return "The verbal spell component is unavailable.";
                case "RankedCastingBlockedByDissonance":return "Current casting strain prevents this spell.";
            }
            var interval=s.WorldIntervals.SingleOrDefault(x=>x.ActorId==actor);
            if(interval!=null&&interval.ActionSpent&&new[]{CommandKind.AttackMeleeWeapon,CommandKind.AttackRepeatingCrossbow,
                CommandKind.ReloadRepeatingCrossbow,CommandKind.SniperShot,CommandKind.WarningShot,CommandKind.CoveringFire,CommandKind.SuppressionFire,
                CommandKind.StartSacredChant,CommandKind.UseHealingRite,CommandKind.UseConsecrate,CommandKind.UseDivineInvocation,CommandKind.UseDivineSmite,CommandKind.UseLayOnHands,
                CommandKind.CastKnownSpell,CommandKind.Disengage,CommandKind.DoffPortableShield,CommandKind.EquipPortableItem}.Contains(kind))
                return "Action already spent this turn.";
            if(kind==CommandKind.UseProtectiveStance)
                return CharacterAdvancementRules.BonusActionAvailable(s,actor)?"Protective Stance is unavailable now.":"Bonus Action already spent.";
            if(kind==CommandKind.TacticalAssessment)
                return CharacterAdvancementRules.BonusActionAvailable(s,actor)
                    ?"Requires another ally and a visible enemy within 60 ft.":"Bonus Action already spent.";
            if(kind==CommandKind.UseRighteousChallenge||kind==CommandKind.UseBolsteringPresence){
                if(!CharacterAdvancementRules.BonusActionAvailable(s,actor))return "Bonus Action already spent.";
                return kind==CommandKind.UseRighteousChallenge?"Requires a visible enemy within 30 ft."
                    :"Choose up to three allies within 15 ft who can see you. You can include yourself.";
            }
            if(kind==CommandKind.UseFeint){
                int remaining=SourceFeintRules.Recharge(s);
                if(remaining>0)return "Recharging · "+remaining+" of the Thief’s turn starts remaining.";
                if(!CharacterAdvancementRules.BonusActionAvailable(s,actor))return "Bonus Action already spent.";
                return "Choose an enemy within 10 ft who can see you and whom you can see.";
            }
            if(kind==CommandKind.MaintainSacredChant&&!CharacterAdvancementRules.BonusActionAvailable(s,actor))
                return "No Bonus Action left. Sacred Chant will end this turn.";
            int requiredRp=kind==CommandKind.StartSacredChant?1:kind==CommandKind.UseDivineInvocation?3:
                kind==CommandKind.UseHealingRite||kind==CommandKind.UseConsecrate?2:0;
            if(requiredRp>0&&(s.ResonancePools.SingleOrDefault(x=>x.ActorId==actor)?.Current??0)<requiredRp)
                return "Not enough RP.";
            int requiredConviction=kind==CommandKind.UseDivineInvocation?2:kind==CommandKind.UseDivineSmite?1:0;
            if(requiredConviction>0&&(s.CampfireResources.SingleOrDefault(x=>x.ActorId==actor&&x.ResourceId=="cleric.conviction")?.Current??0)<requiredConviction)
                return "Not enough Conviction.";
            if(kind==CommandKind.UseLayOnHands&&(s.CampfireResources.SingleOrDefault(x=>x.ActorId==actor&&x.ResourceId==CampfireLayOnHandsProfile.PoolId)?.Current??0)==0)
                return "No Lay on Hands points remain.";
            if(kind==CommandKind.ResolveMercifulSmite)return "A successful eligible melee hit opens the Smite choice.";
            if(kind==CommandKind.SelectMercyBeneficiaries)return "Mercy selection opens at this character's regular Start.";
            if(kind==CommandKind.ApplyPreparedPoison)return CampfireInfiltrationProfile.IsSelected(s)
                ?"Requires an unused dose, a free hand and an eligible held weapon."
                :"Requires an actual prepared dose and an eligible held weapon. Fresh encounter entry supplies no doses.";
            if(kind==CommandKind.StandFromProne&&!life.Prone)return "This character is already standing.";
            if(kind==CommandKind.AttackMeleeWeapon&&!HeldMelee(s,actor))return "Draw a weapon through Weapon handling first.";
            var weapon=s.RepeatingCrossbows.SingleOrDefault(x=>x.OwnerId==actor);
            if(IsCrossbow(kind)&&weapon!=null) {
                if(weapon.HeldBy!=actor||weapon.CustodianId!=actor)return "The actual crossbow must be held.";
                if(kind==CommandKind.SuppressionFire&&weapon.LoadedBoltLots.Count<3)
                    return "Needs 3 loaded bolts · "+weapon.LoadedBoltLots.Count+" loaded.";
                if(CampfireTenShotProfile.IsSelected(s)&&(kind==CommandKind.ReloadRepeatingCrossbow||weapon.LoadedBoltLots.Count==0)
                    &&!HasReserve(s,actor))return "No accessible reserve bolts.";
                if(kind!=CommandKind.ReloadRepeatingCrossbow&&weapon.LoadedBoltLots.Count==0)return "The crossbow magazine is empty. Reload first.";
            }
            if(CampfireChantCommands.Own(kind))return "Sacred Chant needs concentration and an audible prayer during combat.";
            if(kind==CommandKind.SuppressionFire)return "Choose a clear 15 ft square containing at least one visible enemy.";
            if(kind==CommandKind.OfferCommandStep)return "Requires an eligible completed own Action and a willing adjacent ally.";
            return "No legal option in the current state. Check turn, target, resources and equipment.";
        }

        public static int CommanderRecharge(Snapshot s,string actor,CommandKind kind)
        {
            if(kind!=CommandKind.TacticalAssessment&&kind!=CommandKind.SuppressionFire)return 0;
            if(!CampfireCommanderProfile.Owns(s,actor,kind))return 0;
            var state=s.CharacterFeatureRuntime.FirstOrDefault(x=>x.ActorId==actor);
            return kind==CommandKind.TacticalAssessment?state?.TacticalAssessmentRechargeRemaining??0:state?.SuppressionFireRechargeRemaining??0;
        }
        private static bool HeldMelee(Snapshot s,string actor)
            =>s.MeleeWeaponReadiness.Any(x=>x.Kind==WeaponReadinessKind.Held&&s.PortableEquipment.Any(p=>
                p.Id==x.ItemId&&p.CustodianId==actor)&&s.Lives.Single(l=>l.ActorId==actor).HeldItems.Contains(x.ItemId));
        private static bool HasReserve(Snapshot s,string actor)=>s.AmmunitionLots.Any(x=>
            x.OwnerId==actor&&x.CustodianId==actor&&x.Accessible&&x.AvailableQuantity>0);
        private static bool IsCrossbow(CommandKind kind)=>kind==CommandKind.AttackRepeatingCrossbow
            ||kind==CommandKind.ReloadRepeatingCrossbow||kind==CommandKind.SniperShot
            ||kind==CommandKind.WarningShot||kind==CommandKind.CoveringFire||kind==CommandKind.DesignateOverwatch||kind==CommandKind.SuppressionFire;
        private static string Equipment(Snapshot s,string actor,CommandKind kind)
        {
            if(IsCrossbow(kind)) {
                var weapon=s.RepeatingCrossbows.SingleOrDefault(x=>x.OwnerId==actor);if(weapon==null)return "";
                int capacity=CampfireTenShotProfile.Capacity(s,weapon);
                string stock="Magazine: "+weapon.LoadedBoltLots.Count+" / "+capacity+". ";
                if(capacity==10&&weapon.HeldBy==actor&&weapon.CustodianId==actor)
                    return stock+(weapon.LoadedBoltLots.Count==capacity?"Fully loaded."
                        :HasReserve(s,actor)?"Reload up to 5 bolts per Action.":"No accessible reserve bolts.");
                if(weapon.HeldBy!=actor||weapon.CustodianId!=actor)return stock+"Use an available weapon-handling option to hold the crossbow.";
                bool worn=s.PortableEquipment.Any(x=>x.CustodianId==actor&&x.ProfileId=="armor-and-shields.shield"&&x.Placement==PortablePlacement.Worn);
                bool held=s.PortableEquipment.Any(x=>x.CustodianId==actor&&x.ProfileId=="armor-and-shields.shield"&&x.Placement==PortablePlacement.Carried&&x.HeldHands>0);
                return stock+(worn?"To load: Remove shield, drop the removed shield through Equipment handling, then Reload. Each step keeps its native cost."
                    :held?"Drop the held shield through Equipment handling to free the loading hand, then Reload. Each step keeps its native cost."
                    :"Reload uses actual reserve bolts and its native action; it is not free preparation.");
            }
            if(kind==CommandKind.AttackMeleeWeapon||kind==CommandKind.HandleMeleeWeapon) {
                if(HeldMelee(s,actor))return "Choose the actual held weapon, grip and attack variant.";
                if(actor==CampfireSourceRosterContent.Cleric)return "Weapon handling: Retrieve mace. Drawing uses the native handling allowance.";
                if(actor==CampfireSourceRosterContent.Soldier)return "For the dagger, free a hand by dropping the held crossbow, then Retrieve dagger. Each step keeps its native handling cost.";
                return "Use Weapon handling to retrieve a stowed weapon or pick up a dropped weapon.";
            }
            return "";
        }
        private static string Describe(Snapshot s,string actor,CommandKind kind)
        {
            if(kind==CommandKind.TakeGuard)return "Gain +2 AC against the first attack before your next turn, hit or miss. Stacks with Guarded (+1). Stronger magic can replace the bonus. Staggered ends Guard.";
            if(kind==CommandKind.PrepareBackstab)return "Mark a dwarf within 5 ft and choose a blade. A companion can open combat. Strike first on your turn while the dwarf is still surprised and undisturbed.";
            if(kind==CommandKind.CancelPreparedBackstab)return "Clear your planned strike without attacking.";
            if(kind==CommandKind.CastArcaneWard)return "Action · 0 RP · 30 ft. A visible ally gains +1 AC until your next turn. Only the strongest temporary bonus applies.";
            if(kind==CommandKind.CastSanctuary)return "Action · 30 ft · Concentration up to 60 seconds. Direct attackers must save against Wisdom. Replaces Chant. Ends on dealing damage or forcing a hostile save.";
            if(kind==CommandKind.UseTraumaResponse)return "Action · 1 kit charge · 5 ft. Stabilize a dying ally and restore 1 HP if recovery is allowed. Requires a free hand.";
            if(kind==CommandKind.CastSpareTheDying)return "Action · 0 RP · 30 ft. Stabilize a dying ally at 0 HP. No healing.";
            if(kind==CommandKind.CastShield)return "Reaction · 30 ft. +5 AC before this attack rolls and until your next turn. Only the strongest temporary bonus applies.";
            if(kind==CommandKind.DeclineShield)return "Resolve the attack without spending RP or a Reaction.";
            if(kind==CommandKind.EndSanctuary)return "Release concentration on Sanctuary.";
            if(kind==CommandKind.EndSacredChant)return "Release concentration now. Remaining pulses are lost and spent RP stays spent.";
            if(CampfireChantCommands.Own(kind)){
                string purpose=s.SourceChant?.Active==true&&s.SourceChant.Pulse==2
                    ?"Sermon of Purpose has resolved. The last pulse gives no more Conviction."
                    :"Sermon of Purpose grants 1 Conviction on pulse 2, up to your limit.";
                string pulses=CampfireChantProfile.Healing(s)
                    ?"Over 3 turns, each pulse can restore 1 HP to you and conscious allies within 15 ft. Requires hearing and a clear path. No revival or cure."
                    :"Three pulses over three turns.";
                return pulses+" "+purpose;
            }
            if(kind==CommandKind.UseVanish)return "Invisible through your next turn. Enemies can still strike a known square. Move unseen or use Hide. Attacking, dealing damage or forcing a save ends Vanish.";
            if(kind==CommandKind.UseCunningMovement)return "Slip through hostile spaces without opportunity attacks. Finish on a vacant tile within half Speed.";
            if(kind==CommandKind.PrepareOverwatch)return "Set a 15 ft zone for combat. Reserves your first Bonus Action. Moving before combat clears the plan.";
            if(kind==CommandKind.CancelPreparedOverwatch)return "Release the zone and your reserved Bonus Action.";
            if(kind==CommandKind.DesignateOverwatch&&CampfireCoordinatedProfile.IsSelected(s))
                return "Watch a 15 ft square. Fire or hold when an enemy enters, moves, attacks an ally or reveals itself inside.";
            if(kind==CommandKind.TacticalAssessment)
                return "Reveal a foe’s armor category and cover. One ally gets +1 on their next attack against that foe through the end of the Soldier’s next turn.";
            if(kind==CommandKind.SuppressionFire)
                return "Fire 3 bolts at up to 3 foes in a 15 ft square. Roll 1d6 piercing once. Each foe makes a DC 13 DEX save for half. Failure also reduces Speed by 10 ft through the end of the Soldier’s next turn.";
            if(kind==CommandKind.UseProtectiveStance)
                return "+1 AC until your next turn starts or you lose consciousness. Does not stack with Blessing. Spend your Reaction once to take up to 3 damage directly to HP for an adjacent ally hit by a weapon.";
            if(kind==CommandKind.UseRighteousChallenge)
                return "On a failed Wisdom save, the enemy attacks others with disadvantage while it sees you, through the end of its next turn. It can still choose its target.";
            if(kind==CommandKind.UseBolsteringPresence)
                return "Give up to three allies who see you 2 temporary HP and +2 on their next save against Charmed or Frightened. Lasts until your next turn starts. Temporary HP never stack.";
            if(kind==CommandKind.UseFeint)
                return "Bonus Action · 10 ft · Recharge 2\nChoose Dexterity or Charisma for Deception against an enemy who sees you. Success gives advantage on your next weapon attack against that enemy this turn.";
            if(kind==CommandKind.UseDivineSmite) {
                var facts=CharacterRuleFacts.ForActor(s,actor);int wisdom=facts.AbilityModifier(CharacterAbility.Wisdom);
                return "Action · 1 Conviction · 60 ft\n+"+(facts.ProficiencyBonus+wisdom)+" to hit · 1d8+"+Math.Max(1,wisdom)
                    +" radiant damage. Choose one enemy. A committed miss still spends the Action and Conviction.";
            }
            if(kind==CommandKind.AttackMeleeWeapon)
                return Owns(s,actor,SourceMeleeClassRules.SneakFeatureId)
                    ?"Attack with an actual held weapon. Sneak Attack applies automatically to an eligible own-turn finesse hit; it is not a separate attack action."
                    :"Attack with an actual held melee weapon. Choose the target, grip and native attack variant.";
            if(kind==CommandKind.ResolveMercifulSmite)return "After an eligible melee hit, choose ordinary damage or a paid Merciful Smite.";
            if(kind==CommandKind.SniperShot)return "The Soldier's actual Sniper Shot uses the loaded crossbow and native Action/Bonus Action costs.";
            if(kind==CommandKind.WarningShot||kind==CommandKind.CoveringFire)return "A native crossbow technique with its own recharge and actual loaded ammunition.";
            if(kind==CommandKind.DesignateOverwatch)return "Designate a native zone; supported movement triggers can offer an actual Reaction shot.";
            if(kind==CommandKind.ActivateTacticalReposition)return "Activate the actual half-Speed budget, then choose an explicit Reposition destination.";
            if(kind==CommandKind.CastKnownSpell)return "Cast the currently supported Blessing of the Meek binding.";
            if(kind==CommandKind.ApplyPreparedPoison)return "Apply a genuinely prepared Bloodleech, Crippler or Venombite dose to an eligible held weapon.";
            return "Choose an available native option. This card alone never spends resources or performs an action.";
        }
    }
}
#endif
