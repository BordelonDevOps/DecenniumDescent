#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private IEnumerable<Command> DiscoverSourceMelee(Snapshot s,string actor)
        {
            if(!CampfireMeleeProfile.IsSelected(s)||!s.InventoryCombat||s.Encounter==null)yield break;
            int index=0;string turn=s.Encounter.CurrentTurnId;
            Command Make(CommandKind kind,string target="",int x=0,int y=0,CombatRequest combat=null,InventoryRequest inventory=null)
                =>new Command("camp.melee.option."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."+(index++).ToString(CultureInfo.InvariantCulture),
                    actor,s.Revision,kind,target,x,y,combat:combat,inventory:inventory);
            IEnumerable<CombatRequest> Weapons(bool choice=false)
            {
                if(s.Creatures.Any(x=>x.ActorId==actor)) {
                    foreach(AttackKnockoutMode mode in Enum.GetValues(typeof(AttackKnockoutMode)))
                        yield return new CombatRequest(turn,choice:choice,featureId:SourceMeleeWeaponRules.HeavyBlow,
                            knockout:mode,pressInstruction:PressHitInstruction.KeepExisting);
                    yield break;
                }
                foreach(var ready in s.MeleeWeaponReadiness.Where(x=>x.Kind==WeaponReadinessKind.Held).OrderBy(x=>x.ItemId,StringComparer.Ordinal)) {
                    var item=s.PortableEquipment.Single(x=>x.Id==ready.ItemId);if(item.CustodianId!=actor)continue;
                    var profile=SourceMeleeWeaponRules.Profile(item.ProfileId);if(profile==null)continue;
                    foreach(var ability in profile.Finesse?new[]{CharacterAbility.Strength,CharacterAbility.Dexterity}:new[]{CharacterAbility.Strength})
                        foreach(int hands in profile.VersatileDieSides>0?new[]{1,2}:new[]{1})
                            foreach(AttackKnockoutMode mode in Enum.GetValues(typeof(AttackKnockoutMode)))
                                foreach(PressHitInstruction pressMode in Enum.GetValues(typeof(PressHitInstruction)))
                                    yield return new CombatRequest(turn,item.Id,choice:choice,weaponAbility:ability,weaponGripHands:hands,
                                        knockout:mode,pressInstruction:pressMode);
                }
            }
            var knockout=s.MeleeAttacks.SingleOrDefault(x=>x.Pending);
            if(knockout!=null) {
                if(actor==knockout.AttackerId)foreach(bool choice in new[]{false,true})
                    yield return Make(CommandKind.ResolveKnockout,knockout.Id,combat:new CombatRequest(turn,choice:choice));
                yield break;
            }
            var move=TestOnlyClubAttackPolicy.PendingMove(s);
            if(move!=null) {
                if(move.ResponseIndex<move.Reactors.Count&&move.Reactors[move.ResponseIndex]==actor) {
                    yield return Make(CommandKind.RespondOpportunityAttack,move.Id,combat:new CombatRequest(turn,choice:false));
                    foreach(var request in Weapons(true))yield return Make(CommandKind.RespondOpportunityAttack,move.Id,combat:request);
                }
                yield break;
            }
            var press=TestOnlyClubAttackPolicy.CurrentPressOffer(s);
            if(press!=null) {
                if(press.ActorId==actor)foreach(bool choice in new[]{false,true})
                    yield return Make(CommandKind.RespondPress,press.Id,combat:new CombatRequest(turn,choice:choice));
                yield break;
            }
            var step=PendingCommandStepOffer(s);
            if(step!=null) {
                if(step.AllyActorId==actor) {
                    yield return Make(CommandKind.RespondCommandStep,step.Id,combat:new CombatRequest(turn,choice:false));
                    var ally=s.Actors.Single(x=>x.Id==actor);
                    for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)if(dx!=0||dy!=0)
                        yield return Make(CommandKind.RespondCommandStep,step.Id,ally.X+dx,ally.Y+dy,new CombatRequest(turn,choice:true));
                }
                yield break;
            }
            if(s.Encounter.CurrentActor!=actor)yield break;
            foreach(var target in s.Actors.Where(x=>x.Id!=actor&&!SoldierTacticalFeatures.IsAlly(s,actor,x.Id)).OrderBy(x=>x.Id,StringComparer.Ordinal))
                foreach(var request in Weapons())yield return Make(request.FeatureId==""?CommandKind.AttackMeleeWeapon:CommandKind.AttackCreatureFeature,target.Id,combat:request);
            foreach(var item in s.PortableEquipment.Where(x=>x.OwnerId==actor).OrderBy(x=>x.Id,StringComparer.Ordinal)) {
                if(SourceMeleeWeaponRules.IsWeaponProfile(item.ProfileId)||s.RepeatingCrossbows.Any(x=>x.Id==item.Id)) {
                    foreach(var kind in new[]{HandlingKind.Retrieve,HandlingKind.Stow,HandlingKind.Drop,HandlingKind.Pickup})
                        yield return Make(CommandKind.HandleMeleeWeapon,item.Id,inventory:new InventoryRequest(new RuleQuantity(1),handling:kind));
                    yield return Make(CommandKind.ReleaseMeleeGrip,item.Id);
                }
                if(item.ProfileId=="armor-and-shields.shield") {
                    yield return Make(CommandKind.DoffPortableShield,item.Id);
                    yield return Make(CommandKind.EquipPortableItem,item.Id);
                    foreach(var kind in new[]{HandlingKind.Drop,HandlingKind.Pickup})
                        yield return Make(CommandKind.HandlePortableEquipment,item.Id,inventory:new InventoryRequest(new RuleQuantity(1),handling:kind));
                }
            }
            // Native crossbows have their own physical record and are not portable aliases.
            foreach(var crossbow in s.RepeatingCrossbows.Where(x=>x.OwnerId==actor).OrderBy(x=>x.Id,StringComparer.Ordinal))
                foreach(var kind in new[]{HandlingKind.Drop,HandlingKind.Pickup})
                    yield return Make(CommandKind.HandleMeleeWeapon,crossbow.Id,inventory:new InventoryRequest(new RuleQuantity(1),handling:kind));
            foreach(var kind in new[]{CommandKind.DropProne,CommandKind.StandFromProne,CommandKind.Disengage})yield return Make(kind,turn);
            if(SourceMeleeClassRules.Owns(s,actor,CharacterFeatureIds.CommandStep)) {
                var action=CommandStepCandidates(s).OrderByDescending(x=>x.Revision)
                    .FirstOrDefault(x=>CommandStepActionReceipt(s,x.Id,actor,s.Encounter.TurnOrdinal,turn)!=null);
                if(action!=null)foreach(var ally in s.TacticalAllies.Where(x=>x.Includes(actor)).Select(x=>x.Other(actor)).OrderBy(x=>x,StringComparer.Ordinal))
                    yield return Make(CommandKind.OfferCommandStep,ally,combat:new CombatRequest(turn,action.Id));
            }
        }

        // CommandStepActionReceipt requires a receipt at or after this actor's
        // current Start. Only prune the prefix in a single encounter with dense
        // revisions and unambiguous IDs. Core uniqueness is scoped by principal,
        // but Command Step looks up just the ID. Preserve its existing failure
        // behavior on collisions and still validate each candidate in full.
        private static IEnumerable<CommandReceipt> CommandStepCandidates(Snapshot s)
        {
            var rows=s.Receipts;
            if(!CampfireCompletionProfile.IsSelected(s)||s.ClosedEncounters?.Length!=0
                ||rows==null||rows.Length!=s.Revision||s.Encounter.StartRevisions.Count==0
                ||s.Encounter.StartRevisions.Count!=s.Encounter.ObservedOrdinals.Count
                ||s.Encounter.ObservedOrdinals.Last()!=s.Encounter.TurnOrdinal)return rows;
            var ids=new HashSet<string>(StringComparer.Ordinal);
            for(int i=0;i<rows.Length;i++)
                if(rows[i]==null||rows[i].Revision!=i+1||!ids.Add(rows[i].Id))return rows;
            long start=s.Encounter.StartRevisions.Last();
            return rows.Where(row=>row.Revision>=start);
        }
    }
}
#endif
