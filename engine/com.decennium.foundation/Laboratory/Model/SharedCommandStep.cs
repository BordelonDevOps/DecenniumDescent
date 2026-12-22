#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Schema32 execution of the source-approved Soldier Command Step passive. The offer
    /// points to the paid action receipt; the ally's response and separate five-foot movement are
    /// persisted in the existing command and tactical-movement ledgers.</summary>
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal static CommandStepOfferRecord PendingCommandStepOffer(Snapshot s)
            =>s.CommandStepOffers.SingleOrDefault(x=>x.Status==CommandStepOfferStatus.Pending);

        private static bool CommandStepAction(CommandKind kind)
            =>kind==CommandKind.HandleMeleeWeapon||kind==CommandKind.AttackMeleeWeapon||kind==CommandKind.SniperShot||kind==CommandKind.AttackClub||kind==CommandKind.AttackUnarmed||kind==CommandKind.AttackRepeatingCrossbow||kind==CommandKind.ReloadRepeatingCrossbow
                ||kind==CommandKind.WarningShot||kind==CommandKind.CoveringFire||kind==CommandKind.DoffPortableShield
                ||kind==CommandKind.Disengage||kind==CommandKind.EncounterDash||kind==CommandKind.HandleInventory
                ||kind==CommandKind.HandleVessel||kind==CommandKind.HandlePortableEquipment||kind==CommandKind.EquipPortableItem
                ||kind==CommandKind.RemovePortableItem||kind==CommandKind.OpenPortableContainer||kind==CommandKind.ClosePortableContainer
                ||kind==CommandKind.CurePeriodicRider;

        private static Command CommandStepActionReceipt(Snapshot s,string actionId,string actor,int turnOrdinal,string turnId)
        {
            var receipt=s.Receipts.SingleOrDefault(x=>x.Id==actionId);
            if(receipt==null||receipt.Revision>s.Revision)return null;
            Command action;
            try{action=CommandHistory.Read(receipt);}catch(ArgumentException){return null;}
            if(action.Actor!=actor||!CommandStepAction(action.Kind)&&!CampfireCommanderProfile.PaidVolley(s,action))return null;
            var encounter=EncounterHistory.AtRevision(s,receipt.Revision);
            if(encounter==null||!EncounterHistory.MatchesTurn(encounter,turnOrdinal,actor)
                ||encounter.Id+".turn."+turnOrdinal.ToString(CultureInfo.InvariantCulture)!=turnId)return null;
            long start=0,nextStart=long.MaxValue;
            for(int i=0;i<encounter.StartRevisions.Count;i++) {
                int ordinal=encounter.ObservedOrdinals[i];
                if(encounter.ActorAt(ordinal)!=actor)continue;
                if(ordinal==turnOrdinal)start=Math.Max(start,encounter.StartRevisions[i]);
                else if(ordinal>turnOrdinal)nextStart=Math.Min(nextStart,encounter.StartRevisions[i]);
            }
            if(start==0||receipt.Revision<start||receipt.Revision>=nextStart)return null;
            if(CampfireMeleeProfile.IsSelected(s)&&(action.Kind==CommandKind.HandleMeleeWeapon||action.Kind==CommandKind.HandlePortableEquipment)
                &&!CampfireMeleeProfile.PaidHandlingReceipt(s,receipt,start))return null;
            string recordedTurn=action.Combat?.TurnId??action.Ranged?.TurnId??action.SuppressionFire?.TurnId;
            if(!string.IsNullOrEmpty(recordedTurn)&&recordedTurn!=turnId)return null;
            return action;
        }

        private string AssessCommandStepOffer(Snapshot s,Command c,out string actionId)
            => AssessCommandStepOfferFailureV1(s,c,out actionId)?.Code;

        private NativeResolutionFailureV1 AssessCommandStepOfferFailureV1(Snapshot s,Command c,out string actionId)
            =>AssessCommandStepOfferConstraintV1(s,c,out actionId);

        private NativeCommandConstraintV1 AssessCommandStepOfferConstraintV1(Snapshot s,Command c,out string actionId)
        {
            actionId="";
            if(s.SchemaVersion<Snapshot.CommandStepSchema)return new NativeCommandConstraintV1("CommandStepNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 50);
            if(c.Kind!=CommandKind.OfferCommandStep||c.Inventory!=null||c.Advancement!=null||c.Ranged!=null||c.Combat==null
                ||c.X!=0||c.Y!=0||c.Combat.Stance!=0||c.Combat.Choice||c.Combat.Knockout!=AttackKnockoutMode.OrdinaryOutcome
                ||c.Combat.PressInstruction!=PressHitInstruction.ArmOrReplace)return new NativeCommandConstraintV1("InvalidCommandStepOffer", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 53);
            if(!s.InventoryCombat||s.Encounter==null)return new NativeCommandConstraintV1("CommandStepRequiresEncounter", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 54);
            if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 55);
            if(c.Actor!=s.Encounter.CurrentActor||c.Combat.TurnId!=s.Encounter.CurrentTurnId)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 56);
            if(!s.CharacterFeatureGrants.Any(x=>x.ActorId==c.Actor&&x.FeatureId==CharacterFeatureIds.CommandStep
                &&x.ClassName=="Soldier"&&(CampfireMeleeProfile.IsSelected(s)
                    ?x.ClassLevel>=3&&CampfireGenesisProfile.ValidGrant(s,x)
                    :x.ClassLevel==3&&x.Origin==CharacterFeatureGrantOrigin.SelectedCard)))return new NativeCommandConstraintV1("FeatureNotOwned", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 58);
            if(!TestOnlyClubAttackPolicy.ActionSpent(s))return new NativeCommandConstraintV1("CommandStepRequiresCompletedAction", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 59);
            if(CommandStepActionReceipt(s,c.Combat.WeaponId,c.Actor,s.Encounter.TurnOrdinal,s.Encounter.CurrentTurnId)==null)
                return new NativeCommandConstraintV1("CommandStepActionReceiptUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 61);
            if(!s.TacticalAllies.Any(x=>x.Includes(c.Actor)&&x.Includes(c.Target))||c.Target==c.Actor
                ||!s.WorldSchedule.Order.Contains(c.Target))return new NativeCommandConstraintV1("CommandStepTargetMustBeAlly", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 63);
            var source=s.Actors.Single(a=>a.Id==c.Actor);var ally=s.Actors.Single(a=>a.Id==c.Target);
            if(PlanarCombatGeometry.DistanceFeet(new CombatCell(source.X,source.Y),new CombatCell(ally.X,ally.Y))!=5)
                return new NativeCommandConstraintV1("CommandStepAllyMustBeAdjacent", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 66);
            int round=checked((int)(s.Encounter.Round - 1));
            if(s.CommandStepOffers.Any(x=>x.SoldierActorId==c.Actor&&x.RoundOrdinal==round&&x.Status==CommandStepOfferStatus.Accepted))
                return new NativeCommandConstraintV1("CommandStepAlreadyUsedThisRound", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 69);
            if(s.CommandStepOffers.Length>=CampfireContinuationProfile.Limit(s,128))return new NativeCommandConstraintV1("CommandStepHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 70);
            if(PendingCommandStepOffer(s)!=null)return new NativeCommandConstraintV1("CommandStepChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 71);
            actionId=c.Combat.WeaponId;return null;
        }

        private string AssessCommandStepResponse(Snapshot s,Command c,out CommandStepOfferRecord offer)
            => AssessCommandStepResponseFailureV1(s,c,out offer)?.Code;

        private NativeResolutionFailureV1 AssessCommandStepResponseFailureV1(Snapshot s,Command c,out CommandStepOfferRecord offer)
            =>AssessCommandStepResponseConstraintV1(s,c,out offer);

        private NativeCommandConstraintV1 AssessCommandStepResponseConstraintV1(Snapshot s,Command c,out CommandStepOfferRecord offer)
        {
            offer=PendingCommandStepOffer(s);
            if(s.SchemaVersion<Snapshot.CommandStepSchema)return new NativeCommandConstraintV1("CommandStepNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 78);
            if(c.Kind!=CommandKind.RespondCommandStep||c.Inventory!=null||c.Advancement!=null||c.Ranged!=null||c.Combat==null
                ||c.Combat.WeaponId!=""||c.Combat.Stance!=0||c.Combat.Knockout!=AttackKnockoutMode.OrdinaryOutcome
                ||c.Combat.PressInstruction!=PressHitInstruction.ArmOrReplace)
                return new NativeCommandConstraintV1("InvalidCommandStepResponse", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 82);
            if(!s.InventoryCombat||s.Encounter==null)return new NativeCommandConstraintV1("CommandStepRequiresEncounter", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 83);
            if(offer==null)return new NativeCommandConstraintV1("NoPendingCommandStepChoice", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 84);
            if(c.Target!=offer.Id||c.Actor!=offer.AllyActorId||c.Combat.TurnId!=s.Encounter.CurrentTurnId
                ||offer.TurnId!=s.Encounter.CurrentTurnId||offer.TurnOrdinal!=s.Encounter.TurnOrdinal)return new NativeCommandConstraintV1("WrongCommandStepResponder", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 86);
            if(!c.Combat.Choice&&(c.X!=0||c.Y!=0))return new NativeCommandConstraintV1("InvalidCommandStepDecline", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 87);
            if(c.Combat.Choice) {
                string allyId=offer.AllyActorId,soldierId=offer.SoldierActorId;int round=offer.RoundOrdinal;
                var body=s.Actors.Single(x=>x.Id==allyId);
                var failure=bodies.CommandStepDestinationConstraintV1(s,offer,body.X,body.Y,c.X,c.Y);
                if(failure!=null)return failure;
                if(s.CommandStepOffers.Any(x=>x.SoldierActorId==soldierId&&x.RoundOrdinal==round
                    &&x.Status==CommandStepOfferStatus.Accepted))return new NativeCommandConstraintV1("CommandStepAlreadyUsedThisRound", "engine/com.decennium.foundation/Laboratory/Model/SharedCommandStep.cs", 94);
            }
            return null;
        }

        internal string ResolveCommandStepOffer(Snapshot s,Command c)
        => ResolveCommandStepOfferFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveCommandStepOfferFailureV1(Snapshot s,Command c)
        {
            NativeResolutionFailureV1 failure=AssessCommandStepOfferFailureV1(s,c,out string actionId);if(failure!=null)return failure;
            int ordinal=s.Encounter.TurnOrdinal,round=ordinal/s.Encounter.Order.Count;
            var offer=new CommandStepOfferRecord(c.Id,actionId,s.Encounter.CurrentTurnId,c.Actor,c.Target,ordinal,round,s.Revision+1);
            s.CommandStepOffers=s.CommandStepOffers.Concat(new[]{offer}).ToArray();return null;
        }

        internal string ResolveCommandStepResponse(Snapshot s,Command c)
        => ResolveCommandStepResponseFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveCommandStepResponseFailureV1(Snapshot s,Command c)
        {
            NativeResolutionFailureV1 failure=AssessCommandStepResponseFailureV1(s,c,out var offer);if(failure!=null)return failure;
            if(!c.Combat.Choice) {
                s.CommandStepOffers=s.CommandStepOffers.Select(x=>x.Id==offer.Id
                    ?x.Resolve(CommandStepOfferStatus.Declined,s.Revision+1,c.Id):x).ToArray();return null;
            }
            string moveId="move."+(s.Revision+1).ToString(CultureInfo.InvariantCulture);
            var accepted=offer.Resolve(CommandStepOfferStatus.Accepted,s.Revision+1,c.Id,moveId);
            s.CommandStepOffers=s.CommandStepOffers.Select(x=>x.Id==offer.Id?accepted:x).ToArray();
            NativeResolutionFailureV1 movement=bodies.BeginCommandStepFailureV1(s,accepted,c.X,c.Y);if(movement!=null)return movement.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
            NativeResolutionFailureV1 overwatch=QueueCompletedMovementOverwatchFailureV1(s);if(overwatch!=null)return overwatch.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
            NormalizePendingOverwatchOffers(s);return null;
        }
    }
}
#endif
