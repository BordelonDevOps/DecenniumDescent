#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static void RefreshSourceApproachAwareness(Snapshot s,Command cause)
        {
            if(!CampfireApproachProfile.IsSelected(s)||s.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation)return;
            bool staging=CampfireScoutedProfile.Staging(s);
            var rows=s.SourceApproach.Awareness.ToList();
            foreach(var known in s.ObserverKnowledge.Where(x=>x.HasLastKnownLocation&&x.Evidence!=ObservationEvidenceKind.None)) {
                if(!CampfireApproachProfile.IsLocal(s,known.ObserverId)||!CampfireApproachProfile.IsLocal(s,known.TargetId)
                    ||staging&&ObservationRules.DefenderObservingParty(known.ObserverId,known.TargetId)
                    ||SoldierTacticalFeatures.IsAlly(s,known.ObserverId,known.TargetId)
                    ||rows.Any(x=>x.ObserverId==known.ObserverId&&x.ThreatId==known.TargetId))continue;
                rows.Add(new SourceThreatAwarenessRecord(known.ObserverId,known.TargetId,cause.Id,s.Revision+1,known.EvidenceAt,
                    known.Evidence==ObservationEvidenceKind.DirectSight||known.Evidence==ObservationEvidenceKind.DirectSightLimit
                        ?SourceThreatEvidenceKind.DirectSight:SourceThreatEvidenceKind.KnownThreat));
            }
            s.SourceApproach=s.SourceApproach.WithAwareness(rows);
        }
        private static bool SourceApproachEnemyAware(Snapshot s)=>!CampfireScoutedProfile.Staging(s)
            &&s.SourceApproach.Awareness.Any(x=>CampfireSourceScenario.Enemies.Contains(x.ObserverId));
        private static bool SourceApproachPreparedGroundAvailable(Snapshot s,string actor)
        {
            var body=s.Actors.Single(x=>x.Id==actor);
            return CampfireApproachProfile.PreparedGroundQualified(actor,body.X,body.Y)
                &&!s.SourceApproach.PreparedGroundUses.Any(x=>x.ActorId==actor);
        }
        private static void ConsumeSourceApproachPreparedGround(Snapshot s,string actor,Command c,SourcePreparedGroundConsumer consumer)
        {
            var body=s.Actors.Single(x=>x.Id==actor);
            s.SourceApproach=s.SourceApproach.WithPreparedGroundUses(s.SourceApproach.PreparedGroundUses.Append(
                new SourcePreparedGroundUseRecord(actor,c.Id,s.Revision+1,s.RuleClock,consumer,body.X,body.Y)));
        }
        private void StartSourceApproachInitiative(Snapshot s,Command cause)
        {
            if(s.SourceApproach.Initiative!=null)throw new InvalidOperationException("Initiative was already drawn.");
            RefreshSourceApproachAwareness(s,cause);
            // Surprise is resolved from earned defender awareness before WithInitiative
            // ends scouted staging. Normal observation resumes on that same command.
            var surprised=CampfireApproachProfile.Enemies.Where(actor=>!s.SourceApproach.Awareness.Any(x=>x.ObserverId==actor)).ToArray();
            var draws=new List<SourceInitiativeDrawRecord>();
            foreach(string actor in CampfireApproachProfile.Actors) {
                var facts=CharacterStateFacts.ForActor(s,actor);
                int dex=ActorNumericFacts.ForActor(s,actor).AbilityModifier(CharacterAbility.Dexterity);
                int feature=s.CharacterFeatureGrants.Where(x=>x.ActorId==actor&&CampfireGenesisProfile.ValidGrant(s,x))
                    .Sum(x=>x.FeatureId=="soldier.base.tactical-awareness"?2:x.FeatureId=="thief.arch.combat-opener"?5:0);
                int injury=facts.InjuryPenalty(CharacterAbility.Dexterity,initiative:true);
                bool advantage=SourceApproachPreparedGroundAvailable(s,actor);
                bool disadvantage=View(s,actor).Has(ConditionKind.Poisoned)||FrightenedRules.VisibleSource(s,actor);
                uint before=s.RandomState;var roll=PlaytestDice.RollD20(before,advantageSources:advantage?1:0,disadvantageSources:disadvantage?1:0);
                s.RandomState=roll.NextRandomState;
                draws.Add(new SourceInitiativeDrawRecord(actor,dex,feature,injury,0,advantage,disadvantage,
                    roll.First,roll.Second??0,roll.Natural,before,roll.NextRandomState,roll.WordsConsumed));
                if(advantage)ConsumeSourceApproachPreparedGround(s,actor,cause,SourcePreparedGroundConsumer.Initiative);
            }
            s.WorldTraversals=s.WorldTraversals.Select(x=>x.With(x.DistanceFeet,WorldTraversalStatus.Suspended)).ToArray();
            s.SourceApproach=s.SourceApproach.WithInitiative(new SourceApproachInitiativeEvent(cause.Id,s.Revision+1,s.RuleClock,draws,surprised));
            if(!draws.Where(x=>CampfireSourceScenario.Party.Contains(x.ActorId)).GroupBy(x=>x.Total).Any(g=>g.Count()>1))
                EnterSourceApproachCombat(s,cause,CampfireSourceScenario.Party);
        }
        private void EnterSourceApproachCombat(Snapshot s,Command cause,IReadOnlyList<string> pcPriority)
        {
            var before=s.WorldSchedule;
            var order=s.SourceApproach.Draws.OrderByDescending(x=>x.Total)
                .ThenBy(x=>CampfireSourceScenario.Enemies.Contains(x.ActorId)?0:1)
                .ThenBy(x=>CampfireSourceScenario.Party.Contains(x.ActorId)?pcPriority.ToList().IndexOf(x.ActorId):0)
                .ThenBy(x=>x.ActorId,StringComparer.Ordinal).Select(x=>x.ActorId).ToArray();
            var watch=PayPreparedWatch(s);
            var carried=order.Select((actor,i)=>new SourceApproachActorCarry(Interval(s,actor),
                CharacterAdvancementRules.BonusActionAvailable(s,actor),i,s.SourceApproach.SurprisedActors.Contains(actor))).ToArray();
            var entry=new SourceApproachEntryRecord(cause.Id,s.Revision+1,s.RuleClock,before,"camp.approach.combat",order,carried,s.WorldTraversals);
            s.SourceApproach=s.SourceApproach.WithEntry(entry);
            s.WorldSchedule=new WorldScheduleRecord(entry.EncounterCalendarId,s.RuleClock,order);
            s.Encounter=new FixedEncounterRecord("camp.approach.encounter",s.RuleClock,order,new[]{s.Revision+1});
            s.WorldIntervals=carried.Select(x=>new WorldIntervalRecord(x.ActorId,-1,x.Interval.MovementSpent,x.Interval.ActionSpent,
                x.Interval.DashPaid,x.Interval.ReactionAvailable&&!x.Surprised,x.Interval.Interactions)).ToArray();
            s.TacticalActors=carried.Select(x=>new ActorTacticalRecord(x.ActorId,-1,x.Interval.ReactionAvailable&&!x.Surprised)).ToArray();
            s.ActorMovement=s.ActorMovement.Select(x=>new ActorMovementRecord(x.ActorId,x.BaseWalkingSpeed,-1)).ToArray();
            s.BonusActions=carried.Select(x=>new ActorBonusActionRecord(x.ActorId,-1,x.BonusActionAvailable)).ToArray();
            s.CharacterFeatureRuntime=s.CharacterFeatureRuntime.Select(x=>RebaseSourceApproachFeatureCursor(x,-1)).ToArray();
            s.ShieldStationarity=s.ShieldStationarity.Select(x=>new ShieldStationarityRecord(x.ActorId,-1,x.MovedSinceRegularStart,sourceBootstrap:true)).ToArray();
            // Ordinary calendar cursors were never paid tactical designations. The first
            // real encounter Start now establishes their new epoch identity.
            s.OverwatchIntervals=Array.Empty<OverwatchIntervalRecord>();
            ActivatePreparedWatch(s,watch);
            s.SourcePoison=s.SourcePoison.WithEntry(cause.Id,s.Revision+1,s.RuleClock);
            s.InventoryCombat=true;s.InventoryTurnActor=order[0];
            RefreshIntervals(s);
            s.InventoryInteractions=Interval(s,order[0]).Interactions;
            ActorLifeRules.RegularStart(s,0);
            SourceCampfireHazardRules.OwnStart(s);
            ProduceSourceMercyStart(s,cause);
        }
        private NativeCommandConstraintV1 SourceApproachEntryConstraintV1(Snapshot s,Command c)
        {
            if(c.Kind==CommandKind.DeclareCampfireOpening||c.Kind==CommandKind.ResolveCampfireInitiativeTie) {
                var watch=PreparedWatchEntryFailure(s,c);if(watch!=null)return watch;
            }
            if(c.Kind==CommandKind.ResolveCampfireInitiativeTie)return CampfireSourceScenario.Party.Contains(c.Actor)
                &&s.SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice
                &&c.Target==CampfireApproachProfile.SceneId&&c.CampfireInitiativeTie!=null?null:ApproachConstraint("InitiativeTieUnavailable");
            if(c.Kind==CommandKind.DiscardCampfireOpening)return s.SourceApproach.Opening?.Status==SourceOpeningIntentStatus.Pending
                &&s.SourceApproach.Opening.Intent.Actor==c.Actor&&c.Target==s.SourceApproach.Opening.CommandId?null:ApproachConstraint("OpeningIntentUnavailable");
            if(s.SourceApproach.Phase!=CampfireApproachPhase.Approach||c.CampfireOpening==null
                ||c.CampfireOpening.Intent.Actor!=c.Actor||c.CampfireOpening.Intent.Target!=c.Target
                ||s.SourceApproach.Opening!=null||s.SourceApproach.PendingActivity!=null||s.WorldTraversals.Length!=0)
                return ApproachConstraint("OpeningDeclarationUnavailable");
            if(!CampfireSourceScenario.Party.Contains(c.Actor)||!ActorLifeRules.CanAct(s,c.Actor))
                return ApproachConstraint("OpeningActorUnavailable");
            if(c.Target!=""&&(!s.Lives.Any(x=>x.ActorId==c.Target&&!x.Dead)
                ||SoldierTacticalFeatures.IsAlly(s,c.Actor,c.Target)||!ObservationRules.LocationKnown(s,c.Actor,c.Target)
                ||CampfireScoutedProfile.IsSelected(s)&&!IsScoutedOpeningTarget(s,c.CampfireOpening.Intent,c.Target)))
                return ApproachConstraint("OpeningTargetUnavailable");
            var intent=c.CampfireOpening.Intent;
            if(intent.Id==c.Id||s.Receipts.Any(x=>x.Id==intent.Id)||intent.ExpectedRevision!=c.ExpectedRevision
                ||!Validation.ValidId(intent.Combat?.TurnId??intent.Ranged?.TurnId??"campfire.unused.turn"))
                return ApproachConstraint("OpeningCommandIdentityUnavailable");
            if(!DiscoverSourceApproachIntentChoices(s,c.Actor).Any(x=>x.Kind==intent.Kind
                &&new CampfireOpeningRequest(x).Rebind(intent.ExpectedRevision,
                    intent.Combat?.TurnId??intent.Ranged?.TurnId??"campfire.unused.turn",intent.Target==""?null:intent.Target).Fingerprint==intent.Fingerprint))
                return ApproachConstraint("OpeningOwnedChoiceUnavailable");
            return null;
        }
        private NativeResolutionFailureV1 ResolveSourceApproachEntryFailureV1(Snapshot s,Command c)
        {
            if(c.Kind==CommandKind.DiscardCampfireOpening) {
                s.SourceApproach=s.SourceApproach.WithOpening(s.SourceApproach.Opening.WithResolution(SourceOpeningIntentStatus.Invalidated,c.Id,s.Revision+1));return null;
            }
            if(c.Kind==CommandKind.ResolveCampfireInitiativeTie) {EnterSourceApproachCombat(s,c,c.CampfireInitiativeTie.ActorOrder);return null;}
            s.SourceApproach=s.SourceApproach.WithOpening(new SourceOpeningIntentRecord(c.Id,s.Revision+1,s.RuleClock,c.CampfireOpening.Intent));
            StartSourceApproachInitiative(s,c);return null;
        }
        private static CharacterFeatureRuntimeRecord RebaseSourceApproachFeatureCursor(CharacterFeatureRuntimeRecord x,int start)
            =>new CharacterFeatureRuntimeRecord(x.ActorId,start,x.BonusActionAvailable,x.RepositionRechargeRemaining,
                -1,0,x.WarningShotRechargeRemaining,x.CoveringFireRechargeRemaining,
                x.TacticalAssessmentRechargeRemaining,x.SuppressionFireRechargeRemaining);
        private static void StartSourceApproachCarriedFeatures(Snapshot s,string actor,int start)
        {
            s.CharacterFeatureRuntime=s.CharacterFeatureRuntime.Select(x=>x.ActorId==actor?RebaseSourceApproachFeatureCursor(x,start):x).ToArray();
            s.ShieldStationarity=s.ShieldStationarity.Select(x=>x.ActorId==actor
                ?new ShieldStationarityRecord(x.ActorId,start,x.MovedSinceRegularStart):x).ToArray();
        }
        private static WorldIntervalRecord SourceApproachRefreshInterval(Snapshot s,WorldIntervalRecord before,long start)
        {
            var carry=s.SourceApproach?.Entry?.Actors.SingleOrDefault(x=>x.ActorId==before.ActorId);
            bool first=CampfireApproachProfile.IsSelected(s)&&carry!=null&&before.LastStart<0&&start==carry.FirstTurnOrdinal;
            if(!first)return new WorldIntervalRecord(before.ActorId,start);
            // The coordinated Soldier refreshes the ordinary Reaction at Start.
            // The separately paid interval retains its spent or held shot.
            bool reaction=CampfireCoordinatedProfile.IsSelected(s)&&before.ActorId==CampfireOverwatchProfile.OwnerId
                ?new ReactionClock(before.ReactionAvailable,carry.Surprised,before.LastStart).RegularStart(start).Available
                :before.ReactionAvailable;
            return new WorldIntervalRecord(before.ActorId,start,before.MovementSpent,before.ActionSpent,before.DashPaid,
                reaction&&!carry.Surprised,before.Interactions);
        }
    }
}
#endif
