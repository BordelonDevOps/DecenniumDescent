#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool OwnPresenceRouteV1(Snapshot s,Command c,Authority observation)
            =>observation!=null&&observation.Principal==RecoveryOpponentGrant.Principal
                &&observation.Controls(c.Actor)&&c.Actor==PostRecoveryEncounterDefinition.Actor
                &&s.PostRecoveryEncounter!=null&&s.Actors.Any(x=>x.Id==c.Actor);

        private static FrightenedUseRecord PresenceUseV1(Snapshot s,Command c,CommandReceipt receipt)
        {
            if(receipt==null)return null;
            var use=s.FrightenedUses.SingleOrDefault(x=>x.CommandId==receipt.Id&&x.Revision==receipt.Revision&&x.ActorId==c.Actor);
            if(use==null||use.SourceId!=FrightenedProfile.SourceId||use.SourceRevision!=FrightenedProfile.SourceRevision
                ||use.Id!="fear.use."+receipt.Revision.ToString(System.Globalization.CultureInfo.InvariantCulture)
                ||c.IntimidatingPresence==null||!use.TargetIds.SequenceEqual(c.IntimidatingPresence.TargetIds))
                throw new InvalidOperationException("Missing exact native Presence use binding.");
            return use;
        }

        private static ExpeditionConditionalObligationV1[] PresenceObligationsV1(Snapshot s,Command c,Authority observation,CommandReceipt receipt)
        {
            if(!OwnPresenceRouteV1(s,c,observation)||receipt==null)return Array.Empty<ExpeditionConditionalObligationV1>();
            // A broken optional rich descriptor cannot alter the native admission result.
            // Required use fields separately report ProjectionUnavailable for that defect.
            try {if(PresenceUseV1(s,c,receipt)==null)return Array.Empty<ExpeditionConditionalObligationV1>();}
            catch(Exception) {return Array.Empty<ExpeditionConditionalObligationV1>();}
            return new[]{new ExpeditionConditionalObligationV1("presence.repeat_and_recharge",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativePresenceUse,ExpeditionObligationConsequenceV1.NativeRepeatAndRechargeRequireExecution)};
        }

        private static bool ProjectPresenceFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            string key=definition.Key;
            if(!key.StartsWith("presence.",StringComparison.Ordinal)
                ||c.Kind!=CommandKind.UseIntimidatingPresence&&c.Kind!=CommandKind.EndRegularTurn)return false;
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            ExpeditionFactV1 Present(ExpeditionValueV1 value,ExpeditionFactAvailabilityV1 availability,bool causal=false)
                =>new ExpeditionFactV1(definition,availability,value,causes:causal?new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)}:null);
            // Existing source-seat and target-seat grants are disjoint. Do not enumerate
            // private target save rows or let their presence alter the public field shape.
            if(key.StartsWith("presence.target.save.",StringComparison.Ordinal)||!OwnPresenceRouteV1(s,c,observation)) {
                facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            bool recharge=key.StartsWith("presence.recharge.",StringComparison.Ordinal);
            FrightenedUseRecord use=null;
            if(c.Kind==CommandKind.UseIntimidatingPresence) {
                if(receipt==null) {facts.Add(Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));return true;}
                use=PresenceUseV1(s,c,receipt);
            } else if(!s.FrightenedUses.Any(x=>x.ActorId==c.Actor&&x.SourceId==FrightenedProfile.SourceId
                &&s.Receipts.Any(r=>r.Principal==authority.Principal&&r.Id==x.CommandId&&r.Revision==x.Revision))) {
                facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {facts.Add(Absent());return true;}
            if(recharge) {
                var current=s.AbilityRecharges.SingleOrDefault(x=>x.ActorId==c.Actor&&x.AbilityId==FrightenedProfile.SourceId);
                if(current==null)throw new InvalidOperationException("Owned Presence use requires native recharge state.");
                var value=key=="presence.recharge.remaining.current"?ExpeditionValueV1.OfInteger(current.Remaining)
                    :key=="presence.recharge.last_local_start.current"?ExpeditionValueV1.OfInteger(current.LastLocalStart)
                    :ExpeditionValueV1.OfTime(current.LastStartAt);
                facts.Add(Present(value,ExpeditionFactAvailabilityV1.ObservedCurrent));return true;
            }
            if(key=="presence.targets") {
                facts.Add(new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.Retained,
                    values:use.TargetIds.Where(id=>AttackTargetVisibleV1(s,observation,c.Actor,id)).Select(ExpeditionValueV1.OfIdentity),
                    causes:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)}));return true;
            }
            var retained=key=="presence.use.id"?ExpeditionValueV1.OfIdentity(use.Id)
                :key=="presence.use.command_id"?ExpeditionValueV1.OfIdentity(use.CommandId)
                :key=="presence.use.revision"?ExpeditionValueV1.OfInteger(use.Revision)
                :key=="presence.use.actor_id"?ExpeditionValueV1.OfIdentity(use.ActorId)
                :key=="presence.use.ability_id"?ExpeditionValueV1.OfIdentity(use.SourceId)
                :key=="presence.use.at"?ExpeditionValueV1.OfTime(use.At)
                :key=="presence.use.epoch_id"?ExpeditionValueV1.OfIdentity(use.EpochId)
                :key=="presence.use.local_start"?ExpeditionValueV1.OfInteger(use.LocalStart)
                :throw new InvalidOperationException("Unbound Presence field.");
            facts.Add(Present(retained,ExpeditionFactAvailabilityV1.Retained,true));return true;
        }
    }
}
#endif
