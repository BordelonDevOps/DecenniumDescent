using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>Strict reconstruction of an existing receipt payload. This supplies no authority,
    /// source eligibility or state validation; callers still replay through their selected policy.</summary>
    public static class CommandHistory
    {
        // The set contains only enum constants. Repeated validation need not box
        // each historical value or perform a reflection lookup on the Unity host.
        private static readonly System.Collections.Generic.HashSet<CommandKind> DefinedKinds =
            new System.Collections.Generic.HashSet<CommandKind>((CommandKind[])Enum.GetValues(typeof(CommandKind)));

        public static Command Read(CommandReceipt receipt)
        {
            if (receipt == null || !Validation.ValidId(receipt.Id) || !Validation.ValidId(receipt.Principal)
                || receipt.Revision < 1 || string.IsNullOrEmpty(receipt.Fingerprint) || receipt.Fingerprint.Length > 512)
                throw new ArgumentException("Invalid command receipt.");
            var p = receipt.Fingerprint.Split('|');
            GuidanceChoice guidance = null;
            if (p.Length >= 8 && p[p.Length - 2] == "guidance-v1") {
                guidance = new GuidanceChoice(p[p.Length - 1]);
                p = p.Take(p.Length - 2).ToArray();
            }
            if (p.Length != 6 && p.Length != 8 && p.Length != 9 && p.Length != 10 && p.Length != 11 && p.Length != 12 && p.Length != 13 && p.Length != 14 && p.Length != 16) throw new ArgumentException("Invalid receipt fields.");
            int Int(string value) => int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int n)
                ? n : throw new ArgumentException("Invalid receipt integer.");
            long Long(string value) => long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long n)
                ? n : throw new ArgumentException("Invalid receipt quantity.");
            var kind = (CommandKind)Int(p[0]);
            if (!DefinedKinds.Contains(kind) || !Validation.ValidId(p[1]) || p[2] != "" && !Validation.ValidId(p[2]))
                throw new ArgumentException("Invalid receipt identity or command kind.");
            InventoryRequest inventory = null; CombatRequest combat = null; CharacterAdvancementRequest advancement=null; RangedRequest ranged=null;
            SuppressionFireRequest suppression=null;
            DefensiveFormationRequest defensiveFormation=null;
            ExpeditionAssignmentRequest expeditionAssignment=null;
            HarvestSelectionRequest harvestSelection=null;
            MiningSelectionRequest miningSelection=null;
            ProspectingExposureRequest prospectingExposure=null;
            RouteMappingWorkRequest routeMappingWork=null;
            IntimidatingPresenceRequest intimidatingPresence=null;
            HealingRiteRequest healingRite=null;
            MercySelectionRequest mercySelection=null;
            SpellCastRequest spellCast=null;
            SanctuaryResponseRequest sanctuaryResponse=null;
            DivineInvocationRequest divineInvocation=null;
            LayOnHandsRequest layOnHands=null;
            SourcePoisonApplyRequest poisonApply=null;
            CampfireOpeningRequest campfireOpening=null;CampfireInitiativeTieRequest campfireInitiativeTie=null;
            if(p.Length==8&&p[6]=="campfire-opening-v1") {
                if(kind!=CommandKind.DeclareCampfireOpening&&kind!=CommandKind.PrepareBackstab)throw new ArgumentException("Invalid opening receipt.");
                campfireOpening=CampfireOpeningRequest.Parse(p[7]);
            }
            if(p.Length==8&&p[6]=="campfire-tie-v1") {
                if(kind!=CommandKind.ResolveCampfireInitiativeTie)throw new ArgumentException("Invalid initiative tie receipt.");
                campfireInitiativeTie=new CampfireInitiativeTieRequest(p[7].Split(','));
            }
            if((kind==CommandKind.DeclareCampfireOpening||kind==CommandKind.PrepareBackstab)!=(campfireOpening!=null)||(kind==CommandKind.ResolveCampfireInitiativeTie)!=(campfireInitiativeTie!=null))
                throw new ArgumentException("Missing approach choice payload.");
            if(p.Length==8&&p[6]=="poison-apply-v1") {
                if(kind!=CommandKind.ApplyPreparedPoison)throw new ArgumentException("Invalid poison application receipt.");
                poisonApply=new SourcePoisonApplyRequest(p[7]);
            }
            if(kind==CommandKind.ApplyPreparedPoison&&poisonApply==null)throw new ArgumentException("Missing prepared poison selection.");
            MercifulSmiteRequest mercifulSmite=null;SmiteHealingRequest smiteHealing=null;
            if(p.Length==8&&p[6]=="merciful-smite-v1") {
                if(kind!=CommandKind.ResolveMercifulSmite)throw new ArgumentException("Invalid Smite election receipt.");
                mercifulSmite=new MercifulSmiteRequest(Int(p[7]));
            }
            if(p.Length==8&&p[6]=="smite-healing-v1") {
                if(kind!=CommandKind.AllocateMercifulSmiteHealing)throw new ArgumentException("Invalid Smite healing receipt.");
                var rows=p[7].Length==0?Array.Empty<string>():p[7].Split(',');
                smiteHealing=new SmiteHealingRequest(rows.Select(value=>{
                    var parts=value.Split(':');if(parts.Length!=2)throw new ArgumentException("Invalid Smite allocation tuple.");
                    return new SmiteHealingAllocation(parts[0],Int(parts[1]));}));
            }
            if(kind==CommandKind.ResolveMercifulSmite&&mercifulSmite==null||kind==CommandKind.AllocateMercifulSmiteHealing&&smiteHealing==null)
                throw new ArgumentException("Missing Smite selection.");
            if(p.Length==9&&p[6]=="lay-on-hands-v1") {
                if(kind!=CommandKind.UseLayOnHands)throw new ArgumentException("Invalid Lay on Hands receipt.");
                layOnHands=new LayOnHandsRequest((LayOnHandsMode)Int(p[7]),Int(p[8]));
            }
            if(kind==CommandKind.UseLayOnHands&&layOnHands==null)throw new ArgumentException("Missing Lay on Hands selection.");
            ConsecrateRequest consecrate=null;
            if(p.Length==9&&p[6]=="consecrate-v1") {
                if(kind!=CommandKind.UseConsecrate)throw new ArgumentException("Invalid Consecrate receipt.");
                consecrate=new ConsecrateRequest(Int(p[7]),Int(p[8]));
            }
            if(kind==CommandKind.UseConsecrate&&consecrate==null)throw new ArgumentException("Missing Consecrate center.");
            if(p.Length==10&&p[6]=="divine-invocation-v1") {
                if(kind!=CommandKind.UseDivineInvocation)throw new ArgumentException("Invalid Invocation receipt.");
                divineInvocation=new DivineInvocationRequest(p[7].Split(','),p[8],(RadianceCurePreference)Int(p[9]));
            }
            if(kind==CommandKind.UseDivineInvocation&&divineInvocation==null)throw new ArgumentException("Missing Invocation selection.");
            OverwatchRider rider=OverwatchRider.None;
            if (guidance != null && kind != CommandKind.Hide && kind != CommandKind.Search && kind != CommandKind.StabilizeCompanion)
                throw new ArgumentException("Guidance receipt has no admitted check consumer.");
            if (p.Length == 11 && p[6] == "spell-cast-v1") {
                if (kind != CommandKind.CastKnownSpell || p[9] != "0" && p[9] != "1" || p[10] != "0" && p[10] != "1")
                    throw new ArgumentException("Invalid ordinary spell receipt.");
                spellCast = new SpellCastRequest(p[7], p[8], p[9] == "1", p[10] == "1");
            }
            if (p.Length == 9 && p[6] == "sanctuary-response-v1") {
                if (kind != CommandKind.RespondSanctuary) throw new ArgumentException("Invalid Sanctuary response receipt.");
                sanctuaryResponse = new SanctuaryResponseRequest((SanctuaryResponseKind)Int(p[7]), p[8]);
            }
            if(p.Length==8&&p[6]=="overwatch-rider-v1") {
                rider=(OverwatchRider)Int(p[7]);
                if(kind!=CommandKind.ResolveOverwatchRider||p[6]!="overwatch-rider-v1"||rider==OverwatchRider.None
                    ||!Enum.IsDefined(typeof(OverwatchRider),rider))throw new ArgumentException("Invalid Overwatch rider receipt.");
            }
            if(p.Length==8&&p[6]=="character-level-v2") {
                if(kind!=CommandKind.AdvanceCharacterLevel)throw new ArgumentException("Invalid advancement choice-list receipt.");
                string[] choices=p[7].Length==0?Array.Empty<string>():p[7].Split(',');
                advancement=new CharacterAdvancementRequest(choices);
            }
            if(p.Length==10&&p[6]=="character-level-v4") {
                if(kind!=CommandKind.AdvanceCharacterLevel)throw new ArgumentException("Invalid earned Cleric receipt.");
                advancement=new CharacterAdvancementRequest(p[7].Length==0?Array.Empty<string>():p[7].Split(','),p[8],p[9]);
            }
            if(p.Length==8&&p[6]=="mercy-selection-v1") {
                if(kind!=CommandKind.SelectMercyBeneficiaries)throw new ArgumentException("Invalid Mercy selection receipt.");
                mercySelection=new MercySelectionRequest(p[7].Length==0?Array.Empty<string>():p[7].Split(','));
            }
            if(kind==CommandKind.SelectMercyBeneficiaries&&mercySelection==null)throw new ArgumentException("Missing Mercy selection.");
            if(p.Length==8&&p[6]=="healing-rite-v1") {
                if(kind!=CommandKind.UseHealingRite)throw new ArgumentException("Invalid Healing Rite choice receipt.");
                healingRite=new HealingRiteRequest((RadianceCurePreference)Int(p[7]));
            }
            if(p.Length==10&&p[6]=="character-level-v3") {
                if(kind!=CommandKind.AdvanceCharacterLevel)throw new ArgumentException("Invalid advancement operation receipt.");
                string[] choices=p[7].Length==0?Array.Empty<string>():p[7].Split(',');
                CharacterAbility[] increases=p[8].Length==0?Array.Empty<CharacterAbility>()
                    :p[8].Split(',').Select(value=>(CharacterAbility)Int(value)).ToArray();
                advancement=new CharacterAdvancementRequest(choices,increases,p[9]);
            }
            if(p.Length==9&&p[6]=="defensive-formation-v1") {
                if(kind!=CommandKind.ActivateDefensiveFormation)throw new ArgumentException("Defensive Formation payload has the wrong command kind.");
                string[] recipients=p[8].Length==0?Array.Empty<string>():p[8].Split(',');
                defensiveFormation=new DefensiveFormationRequest(p[7],recipients);
            }
            if(p.Length==9&&p[6]!="defensive-formation-v1"&&p[6]!="prospecting-exposure-v1"&&p[6]!="sanctuary-response-v1"&&p[6]!="consecrate-v1"&&p[6]!="lay-on-hands-v1") {
                if(kind!=CommandKind.AdvanceCharacterLevel||p[6]!="character-level-v1"||p[7]!=""&&!Validation.ValidId(p[7])||p[8]!=""&&!Validation.ValidId(p[8]))throw new ArgumentException("Invalid advancement receipt version or choices.");
                advancement=new CharacterAdvancementRequest(p[7],p[8]);
            }
            if (p.Length == 10 && p[6] == "inventory-v1") {
                var q = p[7].Split('/'); if (q.Length != 2) throw new ArgumentException("Invalid receipt fraction.");
                inventory = new InventoryRequest(new RuleQuantity(Long(q[0]), Long(q[1])), p[8], (HandlingKind)Int(p[9]));
            }
            if(p.Length==10&&p[6]=="expedition-assignment-v1") {
                if(kind!=CommandKind.AssignExpeditionWork)throw new ArgumentException("Expedition assignment payload has the wrong command kind.");
                expeditionAssignment=new ExpeditionAssignmentRequest((ExpeditionWorkProcedure)Int(p[7]),p[8],p[9]);
            }
            if(p.Length==16&&p[6]=="expedition-mining-assignment-v1") {
                if(kind!=CommandKind.AssignExpeditionWork||p[12]!="0"&&p[12]!="1")
                    throw new ArgumentException("Mining assignment payload has the wrong command kind or hurry flag.");
                string[] categories=p[13].Length==0?Array.Empty<string>():p[13].Split(',');
                var selection=new MiningSelectionRequest(p[10],categories,(MiningAbilityChoice)Int(p[11]),p[12]=="1",p[14],p[15]);
                expeditionAssignment=new ExpeditionAssignmentRequest((ExpeditionWorkProcedure)Int(p[7]),p[8],p[9],selection);
            }
            if(p.Length==10&&p[6]=="suppression-fire-v1") {
                if(kind!=CommandKind.SuppressionFire)throw new ArgumentException("Suppression Fire payload has the wrong command kind.");
                string[] targets=p[9].Length==0?Array.Empty<string>():p[9].Split(',');
                suppression=new SuppressionFireRequest(p[7],p[8],targets);
            }
            if (p.Length == 11 && p[6] == "ranged-v1") {
                if ((kind != CommandKind.AttackRepeatingCrossbow && kind != CommandKind.ReloadRepeatingCrossbow
                    &&kind!=CommandKind.WarningShot&&kind!=CommandKind.CoveringFire&&kind!=CommandKind.SniperShot) || p[6] != "ranged-v1")
                    throw new ArgumentException("Unknown ranged receipt version or command.");
                ranged = new RangedRequest(p[7], p[8], p[9], Int(p[10]));
            }
            if (p.Length >= 12 && p[6] != "mining-selection-v1" && p[6] != "mining-selection-v2"
                && p[6] != "expedition-mining-assignment-v1") {
                if(p[6]=="combat-v4") {
                    if(p.Length!=16||p[11]!="0"&&p[11]!="1"||p[12]!="0"&&p[12]!="1"||p[13]!=""
                        ||kind!=CommandKind.AttackMeleeWeapon&&kind!=CommandKind.RespondOpportunityAttack)
                        throw new ArgumentException("Invalid physical melee receipt.");
                    combat=new CombatRequest(p[7],p[8],Int(p[9]),(AttackKnockoutMode)Int(p[10]),p[11]=="1",
                        (PressHitInstruction)Int(p[12]),"",(CharacterAbility)Int(p[14]),Int(p[15]));
                } else if(p[6]=="combat-v3") {
                    if(p.Length!=14||p[11]!="0"&&p[11]!="1"||p[12]!="0"&&p[12]!="1"||!Validation.ValidId(p[13])
                        ||kind!=CommandKind.AttackCreatureFeature&&kind!=CommandKind.RespondOpportunityAttack)
                        throw new ArgumentException("Invalid source attack receipt.");
                    combat=new CombatRequest(p[7],p[8],Int(p[9]),(AttackKnockoutMode)Int(p[10]),p[11]=="1",
                        (PressHitInstruction)Int(p[12]),p[13]);
                } else {
                    if (p[6] != (p.Length == 12 ? "combat-v1" : "combat-v2") || p.Length == 13 && p[12] != "1"
                        || p[11] != "0" && p[11] != "1") throw new ArgumentException("Invalid combat receipt version or flag.");
                    combat = new CombatRequest(p[7], p[8], Int(p[9]), (AttackKnockoutMode)Int(p[10]), p[11] == "1",
                        p.Length == 13 ? PressHitInstruction.KeepExisting : PressHitInstruction.ArmOrReplace);
                }
            }
            if(p.Length==11&&p[6]=="harvest-selection-v1") {
                if(kind!=CommandKind.StartHarvest)throw new ArgumentException("Harvest selection payload has the wrong command kind.");
                string[] categories=p[8].Length==0?Array.Empty<string>():p[8].Split(',');
                harvestSelection=new HarvestSelectionRequest(p[7],categories,p[9],p[10]);
            }
            if(p.Length==13&&p[6]=="mining-selection-v1") {
                if(kind!=CommandKind.StartMining||p[9]!="0"&&p[9]!="1")throw new ArgumentException("Mining selection payload has the wrong command kind or hurry flag.");
                string[] categories=p[10].Length==0?Array.Empty<string>():p[10].Split(',');
                miningSelection=new MiningSelectionRequest(p[7],categories,(MiningAbilityChoice)Int(p[8]),p[9]=="1",p[11],p[12]);
            }
            if(p.Length==14&&p[6]=="mining-selection-v2") {
                if(kind!=CommandKind.StartMining||p[9]!="0"&&p[9]!="1"||!Validation.ValidId(p[13]))
                    throw new ArgumentException("Mining selection v2 payload has the wrong command kind, hurry flag, or assistant.");
                string[] categories=p[10].Length==0?Array.Empty<string>():p[10].Split(',');
                miningSelection=new MiningSelectionRequest(p[7],categories,(MiningAbilityChoice)Int(p[8]),p[9]=="1",p[11],p[12],p[13]);
            }
            if(p.Length==9&&p[6]=="prospecting-exposure-v1") {
                if(kind!=CommandKind.RecordProspectingExposure)throw new ArgumentException("Prospecting exposure payload has the wrong command kind.");
                prospectingExposure=new ProspectingExposureRequest(p[7],p[8]);
            }
            if(p.Length==8&&p[6]=="route-map-team-v1") {
                if(kind!=CommandKind.StartRouteMappingWork)throw new ArgumentException("Map Route team payload has the wrong command kind.");
                routeMappingWork=new RouteMappingWorkRequest(p[7].Length==0?Array.Empty<string>():p[7].Split(','));
            }
            if (p.Length == 8 && p[6] == "intimidating-presence-v1") {
                if (kind != CommandKind.UseIntimidatingPresence || p[2] != "" || p[4] != "0" || p[5] != "0")
                    throw new ArgumentException("Intimidating Presence receipt has the wrong command shape.");
                intimidatingPresence = new IntimidatingPresenceRequest(p[7].Length == 0 ? Array.Empty<string>() : p[7].Split(','));
            }
            if (kind == CommandKind.UseIntimidatingPresence && intimidatingPresence == null)
                throw new ArgumentException("Intimidating Presence requires its immutable target selection.");
            if (kind == CommandKind.RespondSanctuary && sanctuaryResponse == null)
                throw new ArgumentException("Sanctuary response requires its immutable selection.");
            var command = new Command(receipt.Id, p[1], receipt.Revision - 1, kind, p[2], Int(p[4]), Int(p[5]), inventory, combat,advancement,ranged,rider,suppression,defensiveFormation,expeditionAssignment,harvestSelection,miningSelection,prospectingExposure,routeMappingWork,intimidatingPresence,healingRite,spellCast,guidance,sanctuaryResponse,divineInvocation,consecrate,mercySelection,layOnHands,mercifulSmite,smiteHealing,poisonApply,campfireOpening,campfireInitiativeTie);
            if (CampfireProtectiveProfile.IsCommand(kind) && !CampfireProtectiveProfile.ValidShape(command))
                throw new ArgumentException("Invalid Protective Stance receipt payload.");
            if (CampfireGuardianProfile.IsCommand(kind) && !CampfireGuardianProfile.ValidShape(command))
                throw new ArgumentException("Invalid guardian receipt payload.");
            if (kind == CommandKind.TakeGuard && !CampfireBulwarkProfile.ValidShape(command))
                throw new ArgumentException("Invalid Guard receipt.");
            if (kind == CommandKind.UseTraumaResponse && !CampfireMedicProfile.ValidShape(command))
                throw new ArgumentException("Invalid Trauma Response receipt.");
            if (CampfireWardProfile.Own(kind) && !CampfireWardProfile.ValidShape(command))
                throw new ArgumentException("Malformed defense payload.");
            if (CampfireChantCommands.Own(kind) && !CampfireChantCommands.ValidShape(command))
                throw new ArgumentException("Invalid Sacred Chant receipt.");
            if (CampfireCoordinatedProfile.Own(kind) && !CampfireCoordinatedProfile.ValidShape(command))
                throw new ArgumentException("Invalid coordinated action receipt.");
            if (kind == CommandKind.UseFeint && !CampfireFeintProfile.ValidShape(command))
                throw new ArgumentException("Invalid Feint receipt payload.");
            // Includes expected revision and exact canonical numeric representation, versions and fields.
            if (!command.MatchesReceipt(receipt)) throw new ArgumentException("Noncanonical or inconsistent command receipt.");
            return command;
        }
    }
}
