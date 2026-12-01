#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // Fixed accepted registry metadata, ordered per native operation.
        private static readonly IReadOnlyDictionary<string,ExpeditionFactDefinitionV1> TacticalFactDefinitionsV1 =
            new Dictionary<string,ExpeditionFactDefinitionV1>(StringComparer.Ordinal) {
                { "clock.before",new ExpeditionFactDefinitionV1("clock.before",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F001
                { "clock.after",new ExpeditionFactDefinitionV1("clock.after",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F002
                { "clock.current",new ExpeditionFactDefinitionV1("clock.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F003
                { "clock.elapsed.actual",new ExpeditionFactDefinitionV1("clock.elapsed.actual",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F004
                { "clock.elapsed.historical",new ExpeditionFactDefinitionV1("clock.elapsed.historical",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F005
                { "decision.current.kind",new ExpeditionFactDefinitionV1("decision.current.kind",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentContinuation,codeFamily:"Decennium.Foundation.Laboratory.ExpeditionDecisionKind") }, // TO-F023
                { "decision.current.id",new ExpeditionFactDefinitionV1("decision.current.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F024
                { "decision.current.actor_id",new ExpeditionFactDefinitionV1("decision.current.actor_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F025
                { "decision.current.turn_id",new ExpeditionFactDefinitionV1("decision.current.turn_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F026
                { "ledger.action_spent.before",new ExpeditionFactDefinitionV1("ledger.action_spent.before",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F027
                { "ledger.action_spent.after",new ExpeditionFactDefinitionV1("ledger.action_spent.after",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F028
                { "ledger.action_spent.current",new ExpeditionFactDefinitionV1("ledger.action_spent.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F029
                { "ledger.dash_paid.before",new ExpeditionFactDefinitionV1("ledger.dash_paid.before",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F030
                { "ledger.dash_paid.after",new ExpeditionFactDefinitionV1("ledger.dash_paid.after",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F031
                { "ledger.dash_paid.current",new ExpeditionFactDefinitionV1("ledger.dash_paid.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F032
                { "ledger.movement_spent.before",new ExpeditionFactDefinitionV1("ledger.movement_spent.before",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.AttemptInterval,quantityDimension:ExpeditionQuantityDimensionV1.DistanceFeet) }, // TO-F033
                { "ledger.movement_spent.after",new ExpeditionFactDefinitionV1("ledger.movement_spent.after",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.AttemptInterval,quantityDimension:ExpeditionQuantityDimensionV1.DistanceFeet) }, // TO-F034
                { "ledger.movement_spent.current",new ExpeditionFactDefinitionV1("ledger.movement_spent.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,quantityDimension:ExpeditionQuantityDimensionV1.DistanceFeet) }, // TO-F035
                { "ledger.reaction_available.before",new ExpeditionFactDefinitionV1("ledger.reaction_available.before",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F036
                { "ledger.reaction_available.after",new ExpeditionFactDefinitionV1("ledger.reaction_available.after",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F037
                { "ledger.reaction_available.current",new ExpeditionFactDefinitionV1("ledger.reaction_available.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F038
                { "ledger.interval_index.current",new ExpeditionFactDefinitionV1("ledger.interval_index.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F039
                { "ledger.press_consumed.current",new ExpeditionFactDefinitionV1("ledger.press_consumed.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F040
                { "cost.action.count.actual",new ExpeditionFactDefinitionV1("cost.action.count.actual",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F041
                { "cost.reaction.count.actual",new ExpeditionFactDefinitionV1("cost.reaction.count.actual",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F042
                { "cost.dash.count.actual",new ExpeditionFactDefinitionV1("cost.dash.count.actual",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F043
                { "cost.movement.feet.actual",new ExpeditionFactDefinitionV1("cost.movement.feet.actual",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.AttemptInterval,quantityDimension:ExpeditionQuantityDimensionV1.DistanceFeet) }, // TO-F044
                { "cost.press_entitlement.count.actual",new ExpeditionFactDefinitionV1("cost.press_entitlement.count.actual",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F045
                { "cost.historical",new ExpeditionFactDefinitionV1("cost.historical",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:null,availableValueAllowed:false) }, // TO-F046
                { "stance.actor_id",new ExpeditionFactDefinitionV1("stance.actor_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F047
                { "stance.revision",new ExpeditionFactDefinitionV1("stance.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F048
                { "stance.turn_ordinal",new ExpeditionFactDefinitionV1("stance.turn_ordinal",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F049
                { "stance.selected",new ExpeditionFactDefinitionV1("stance.selected",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"Decennium.Foundation.CombatStance") }, // TO-F050
                { "stance.expiry_boundary",new ExpeditionFactDefinitionV1("stance.expiry_boundary",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F051
                { "stance.active.current",new ExpeditionFactDefinitionV1("stance.active.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"Decennium.Foundation.CombatStance") }, // TO-F052
                { "dash.paid.after_attempt",new ExpeditionFactDefinitionV1("dash.paid.after_attempt",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F248
                { "dash.payment.historical",new ExpeditionFactDefinitionV1("dash.payment.historical",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:null,availableValueAllowed:false) }, // TO-F249
                { "dash.lock.applied_revision.current",new ExpeditionFactDefinitionV1("dash.lock.applied_revision.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentContinuation,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F250
                { "dash.lock.applied_at.current",new ExpeditionFactDefinitionV1("dash.lock.applied_at.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F251
                { "dash.lock.deadline.current",new ExpeditionFactDefinitionV1("dash.lock.deadline.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F252
                { "life.hp.before",new ExpeditionFactDefinitionV1("life.hp.before",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F006
                { "life.hp.after",new ExpeditionFactDefinitionV1("life.hp.after",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F007
                { "life.hp.current",new ExpeditionFactDefinitionV1("life.hp.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F008
                { "life.temporary_hp.before",new ExpeditionFactDefinitionV1("life.temporary_hp.before",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F009
                { "life.temporary_hp.after",new ExpeditionFactDefinitionV1("life.temporary_hp.after",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F010
                { "life.temporary_hp.current",new ExpeditionFactDefinitionV1("life.temporary_hp.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F011
                { "life.dead.before",new ExpeditionFactDefinitionV1("life.dead.before",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F012
                { "life.dead.after",new ExpeditionFactDefinitionV1("life.dead.after",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F013
                { "life.dead.current",new ExpeditionFactDefinitionV1("life.dead.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F014
                { "life.hp.delta.actual",new ExpeditionFactDefinitionV1("life.hp.delta.actual",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F015
                { "life.hp.delta.historical",new ExpeditionFactDefinitionV1("life.hp.delta.historical",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F016
                { "life.temporary_hp.delta.actual",new ExpeditionFactDefinitionV1("life.temporary_hp.delta.actual",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F017
                { "life.conditions.current",new ExpeditionFactDefinitionV1("life.conditions.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation ,cardinality:ExpeditionCardinalityV1.List,codeFamily:"ConditionClause") }, // TO-F018
                { "life.event.subject_id",new ExpeditionFactDefinitionV1("life.event.subject_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F019
                { "life.event.kind",new ExpeditionFactDefinitionV1("life.event.kind",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit ,codeFamily:"Decennium.Foundation.LifeEventKind") }, // TO-F020
                { "life.event.at",new ExpeditionFactDefinitionV1("life.event.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F021
                { "life.event.revision",new ExpeditionFactDefinitionV1("life.event.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F022
                { "turn.boundary.revision",new ExpeditionFactDefinitionV1("turn.boundary.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F112
                { "turn.boundary.ordinal",new ExpeditionFactDefinitionV1("turn.boundary.ordinal",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit ,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F113
                { "turn.boundary.at",new ExpeditionFactDefinitionV1("turn.boundary.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F114
                { "turn.ended_id",new ExpeditionFactDefinitionV1("turn.ended_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F115
                { "presence.recharge.remaining.current",new ExpeditionFactDefinitionV1("presence.recharge.remaining.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentContinuation ,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F131
                { "presence.recharge.last_local_start.current",new ExpeditionFactDefinitionV1("presence.recharge.last_local_start.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentContinuation ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F132
                { "presence.recharge.last_start_at.current",new ExpeditionFactDefinitionV1("presence.recharge.last_start_at.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F133
                { "presence.recharge.remaining.after_attempt",new ExpeditionFactDefinitionV1("presence.recharge.remaining.after_attempt",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval ,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F134
                { "seal.id.current",new ExpeditionFactDefinitionV1("seal.id.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F135
                { "seal.cell.x.current",new ExpeditionFactDefinitionV1("seal.cell.x.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation ,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F136
                { "seal.cell.y.current",new ExpeditionFactDefinitionV1("seal.cell.y.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation ,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F137
                { "seal.torn.current",new ExpeditionFactDefinitionV1("seal.torn.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F138
                { "seal.tear.revision",new ExpeditionFactDefinitionV1("seal.tear.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F139
                { "seal.tear.actor_id",new ExpeditionFactDefinitionV1("seal.tear.actor_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F140
                { "seal.tear.actor_cell.x",new ExpeditionFactDefinitionV1("seal.tear.actor_cell.x",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit ,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F141
                { "seal.tear.actor_cell.y",new ExpeditionFactDefinitionV1("seal.tear.actor_cell.y",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit ,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F142
                { "seal.tear.at",new ExpeditionFactDefinitionV1("seal.tear.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F143
                { "seal.tear.action_ledger",new ExpeditionFactDefinitionV1("seal.tear.action_ledger",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit ,codeFamily:"Decennium.Foundation.SealActionLedger") }, // TO-F144
                { "seal.tear.action_calendar_id",new ExpeditionFactDefinitionV1("seal.tear.action_calendar_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F145
                { "seal.tear.action_interval",new ExpeditionFactDefinitionV1("seal.tear.action_interval",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F146
                { "seal.torn.after_attempt",new ExpeditionFactDefinitionV1("seal.torn.after_attempt",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F147
                { "activity.calendar_id.current",new ExpeditionFactDefinitionV1("activity.calendar_id.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F172
                { "activity.interval_index.current",new ExpeditionFactDefinitionV1("activity.interval_index.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F173
                { "activity.action.current",new ExpeditionFactDefinitionV1("activity.action.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation ,codeFamily:"Decennium.Foundation.WorldActionCommitment") }, // TO-F174
                { "activity.movement_spent.current",new ExpeditionFactDefinitionV1("activity.movement_spent.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation ,quantityDimension:ExpeditionQuantityDimensionV1.DistanceFeet) }, // TO-F175
                { "activity.dash_paid.current",new ExpeditionFactDefinitionV1("activity.dash_paid.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F176
                { "activity.action.command_id.current",new ExpeditionFactDefinitionV1("activity.action.command_id.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F177
                { "activity.action.revision.current",new ExpeditionFactDefinitionV1("activity.action.revision.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation ,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F178
                { "seal.tear.in_initiative",new ExpeditionFactDefinitionV1("seal.tear.in_initiative",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F253
                { "attack.id",new ExpeditionFactDefinitionV1("attack.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F053
                { "attack.original_revision",new ExpeditionFactDefinitionV1("attack.original_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F054
                { "attack.original_turn_ordinal",new ExpeditionFactDefinitionV1("attack.original_turn_ordinal",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F055
                { "attack.attacker_id",new ExpeditionFactDefinitionV1("attack.attacker_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F056
                { "attack.target_id",new ExpeditionFactDefinitionV1("attack.target_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F057
                { "attack.weapon_or_feature_id",new ExpeditionFactDefinitionV1("attack.weapon_or_feature_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F058
                { "attack.at",new ExpeditionFactDefinitionV1("attack.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F059
                { "attack.knockout_instruction",new ExpeditionFactDefinitionV1("attack.knockout_instruction",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"Decennium.Foundation.AttackKnockoutMode") }, // TO-F060
                { "attack.press_instruction",new ExpeditionFactDefinitionV1("attack.press_instruction",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"Decennium.Foundation.PressHitInstruction") }, // TO-F061
                { "attack.opportunity",new ExpeditionFactDefinitionV1("attack.opportunity",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F062
                { "attack.hit",new ExpeditionFactDefinitionV1("attack.hit",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F063
                { "attack.critical",new ExpeditionFactDefinitionV1("attack.critical",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F064
                { "attack.incoming_damage.effective",new ExpeditionFactDefinitionV1("attack.incoming_damage.effective",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F065
                { "attack.resolving_revision",new ExpeditionFactDefinitionV1("attack.resolving_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F066
                { "attack.pending.current",new ExpeditionFactDefinitionV1("attack.pending.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F067
                { "attack.knockout_chosen",new ExpeditionFactDefinitionV1("attack.knockout_chosen",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F068
                { "attack.resolved_at.actual",new ExpeditionFactDefinitionV1("attack.resolved_at.actual",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F069
                { "attack.resolved_at.historical",new ExpeditionFactDefinitionV1("attack.resolved_at.historical",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F070
                { "press.active.target_id.current",new ExpeditionFactDefinitionV1("press.active.target_id.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F098
                { "press.active.armed_revision.current",new ExpeditionFactDefinitionV1("press.active.armed_revision.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentContinuation,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F099
                { "press.active.expiry_boundary.current",new ExpeditionFactDefinitionV1("press.active.expiry_boundary.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F100
                { "sanctuary.admission_id",new ExpeditionFactDefinitionV1("sanctuary.admission_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F101
                { "sanctuary.actor_id",new ExpeditionFactDefinitionV1("sanctuary.actor_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F102
                { "sanctuary.original_target_id",new ExpeditionFactDefinitionV1("sanctuary.original_target_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F103
                { "sanctuary.source_revision",new ExpeditionFactDefinitionV1("sanctuary.source_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F104
                { "sanctuary.attack_source",new ExpeditionFactDefinitionV1("sanctuary.attack_source",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"Decennium.Foundation.SanctuaryAttackSource") }, // TO-F105
                { "sanctuary.source_command_id",new ExpeditionFactDefinitionV1("sanctuary.source_command_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F106
                { "sanctuary.resolution_status",new ExpeditionFactDefinitionV1("sanctuary.resolution_status",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"Decennium.Foundation.SanctuaryAdmissionStatus") }, // TO-F107
                { "sanctuary.resolved_target_id",new ExpeditionFactDefinitionV1("sanctuary.resolved_target_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F108
                { "sanctuary.resolved_revision",new ExpeditionFactDefinitionV1("sanctuary.resolved_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F109
                { "sanctuary.resolution_command_id",new ExpeditionFactDefinitionV1("sanctuary.resolution_command_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F110
                { "sanctuary.pending.current",new ExpeditionFactDefinitionV1("sanctuary.pending.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F111
                { "move.id",new ExpeditionFactDefinitionV1("move.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F075
                { "move.original_revision",new ExpeditionFactDefinitionV1("move.original_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F076
                { "move.actor_id",new ExpeditionFactDefinitionV1("move.actor_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F077
                { "move.from.x",new ExpeditionFactDefinitionV1("move.from.x",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F078
                { "move.from.y",new ExpeditionFactDefinitionV1("move.from.y",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F079
                { "move.to.x",new ExpeditionFactDefinitionV1("move.to.x",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F080
                { "move.to.y",new ExpeditionFactDefinitionV1("move.to.y",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F081
                { "move.kind",new ExpeditionFactDefinitionV1("move.kind",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"Decennium.Foundation.TacticalMoveKind") }, // TO-F082
                { "move.resolved_revision",new ExpeditionFactDefinitionV1("move.resolved_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F083
                { "move.terminal_status",new ExpeditionFactDefinitionV1("move.terminal_status",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"Decennium.Foundation.TacticalMoveStatus") }, // TO-F084
                { "move.status.current",new ExpeditionFactDefinitionV1("move.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentContinuation,codeFamily:"Decennium.Foundation.TacticalMoveStatus") }, // TO-F085
                { "move.cost_paid",new ExpeditionFactDefinitionV1("move.cost_paid",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F086
                { "move.parent_press_offer_id",new ExpeditionFactDefinitionV1("move.parent_press_offer_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F087
                { "press.offer.id",new ExpeditionFactDefinitionV1("press.offer.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F088
                { "press.offer.provoking_move_id",new ExpeditionFactDefinitionV1("press.offer.provoking_move_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F089
                { "press.offer.actor_id",new ExpeditionFactDefinitionV1("press.offer.actor_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F090
                { "press.offer.target_id",new ExpeditionFactDefinitionV1("press.offer.target_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F091
                { "press.offer.created_revision",new ExpeditionFactDefinitionV1("press.offer.created_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F092
                { "press.offer.armed_revision",new ExpeditionFactDefinitionV1("press.offer.armed_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F093
                { "press.offer.resolved_revision",new ExpeditionFactDefinitionV1("press.offer.resolved_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F094
                { "press.offer.response_status",new ExpeditionFactDefinitionV1("press.offer.response_status",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"Decennium.Foundation.PressOfferStatus") }, // TO-F095
                { "press.offer.status.current",new ExpeditionFactDefinitionV1("press.offer.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentContinuation,codeFamily:"Decennium.Foundation.PressOfferStatus") }, // TO-F096
                { "press.arming.expiry_historical",new ExpeditionFactDefinitionV1("press.arming.expiry_historical",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit,availableValueAllowed:false) }, // TO-F097
                { "opportunity.response.move_id",new ExpeditionFactDefinitionV1("opportunity.response.move_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F071
                { "opportunity.response.taken",new ExpeditionFactDefinitionV1("opportunity.response.taken",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F072
                { "opportunity.response.knockout_instruction",new ExpeditionFactDefinitionV1("opportunity.response.knockout_instruction",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"Decennium.Foundation.AttackKnockoutMode") }, // TO-F073
                { "opportunity.response.press_instruction",new ExpeditionFactDefinitionV1("opportunity.response.press_instruction",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"Decennium.Foundation.PressHitInstruction") }, // TO-F074
                { "travel.edge.started_revision.current",new ExpeditionFactDefinitionV1("travel.edge.started_revision.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentContinuation,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F148
                { "travel.edge.from.x.current",new ExpeditionFactDefinitionV1("travel.edge.from.x.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentContinuation,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F149
                { "travel.edge.from.y.current",new ExpeditionFactDefinitionV1("travel.edge.from.y.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentContinuation,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F150
                { "travel.edge.to.x.current",new ExpeditionFactDefinitionV1("travel.edge.to.x.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentContinuation,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F151
                { "travel.edge.to.y.current",new ExpeditionFactDefinitionV1("travel.edge.to.y.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentContinuation,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F152
                { "travel.edge.distance_feet.current",new ExpeditionFactDefinitionV1("travel.edge.distance_feet.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentContinuation,quantityDimension:ExpeditionQuantityDimensionV1.DistanceFeet) }, // TO-F153
                { "travel.edge.running.current",new ExpeditionFactDefinitionV1("travel.edge.running.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F154
                { "travel.edge.status.current",new ExpeditionFactDefinitionV1("travel.edge.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentContinuation,codeFamily:"Decennium.Foundation.WorldTraversalStatus") }, // TO-F155
                { "travel.edge.exact.x.current",new ExpeditionFactDefinitionV1("travel.edge.exact.x.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentContinuation,quantityDimension:ExpeditionQuantityDimensionV1.GridCoordinate) }, // TO-F156
                { "travel.edge.exact.y.current",new ExpeditionFactDefinitionV1("travel.edge.exact.y.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentContinuation,quantityDimension:ExpeditionQuantityDimensionV1.GridCoordinate) }, // TO-F157
                { "travel.edge.remaining_feet.current",new ExpeditionFactDefinitionV1("travel.edge.remaining_feet.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentContinuation,quantityDimension:ExpeditionQuantityDimensionV1.DistanceFeet) }, // TO-F158
                { "travel.edge.calendar_id.current",new ExpeditionFactDefinitionV1("travel.edge.calendar_id.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F159
                { "travel.edge.interval_index.current",new ExpeditionFactDefinitionV1("travel.edge.interval_index.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentContinuation,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F160
                { "travel.edge.personal_start.current",new ExpeditionFactDefinitionV1("travel.edge.personal_start.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F161
                { "travel.edge.movement_spent.current",new ExpeditionFactDefinitionV1("travel.edge.movement_spent.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentContinuation,quantityDimension:ExpeditionQuantityDimensionV1.DistanceFeet) }, // TO-F162
                { "travel.edge.movement_remaining.current",new ExpeditionFactDefinitionV1("travel.edge.movement_remaining.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentContinuation,quantityDimension:ExpeditionQuantityDimensionV1.DistanceFeet) }, // TO-F163
                { "travel.edge_present.before",new ExpeditionFactDefinitionV1("travel.edge_present.before",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F164
                { "travel.edge_present.after",new ExpeditionFactDefinitionV1("travel.edge_present.after",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F165
                { "travel.edge_present.current",new ExpeditionFactDefinitionV1("travel.edge_present.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F166
                { "travel.edge.after_attempt.started_revision",new ExpeditionFactDefinitionV1("travel.edge.after_attempt.started_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F167
                { "travel.edge.after_attempt.distance_feet",new ExpeditionFactDefinitionV1("travel.edge.after_attempt.distance_feet",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.AttemptInterval,quantityDimension:ExpeditionQuantityDimensionV1.DistanceFeet) }, // TO-F168
                { "travel.edge.after_attempt.status",new ExpeditionFactDefinitionV1("travel.edge.after_attempt.status",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval,codeFamily:"Decennium.Foundation.WorldTraversalStatus") }, // TO-F169
                { "travel.edge.terminal_historical",new ExpeditionFactDefinitionV1("travel.edge.terminal_historical",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,availableValueAllowed:false) }, // TO-F170
                { "travel.edge.completed.actual",new ExpeditionFactDefinitionV1("travel.edge.completed.actual",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F171
                { "reinforcement.event.kind",new ExpeditionFactDefinitionV1("reinforcement.event.kind",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"Decennium.Foundation.ReinforcementEventKind") }, // TO-F179
                { "reinforcement.event.revision",new ExpeditionFactDefinitionV1("reinforcement.event.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F180
                { "reinforcement.event.at",new ExpeditionFactDefinitionV1("reinforcement.event.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F181
                { "reinforcement.event.distance_feet",new ExpeditionFactDefinitionV1("reinforcement.event.distance_feet",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.ResolvingCommit,quantityDimension:ExpeditionQuantityDimensionV1.DistanceFeet) }, // TO-F182
                { "reinforcement.event.command_id",new ExpeditionFactDefinitionV1("reinforcement.event.command_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F183
                { "reinforcement.pending.current",new ExpeditionFactDefinitionV1("reinforcement.pending.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F184
                { "reinforcement.carried.movement_spent",new ExpeditionFactDefinitionV1("reinforcement.carried.movement_spent",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.ResolvingCommit,quantityDimension:ExpeditionQuantityDimensionV1.DistanceFeet) }, // TO-F185
                { "reinforcement.carried.action_spent",new ExpeditionFactDefinitionV1("reinforcement.carried.action_spent",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F186
                { "reinforcement.carried.dash_paid",new ExpeditionFactDefinitionV1("reinforcement.carried.dash_paid",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F187
                { "reinforcement.carried.reaction_available",new ExpeditionFactDefinitionV1("reinforcement.carried.reaction_available",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F188
                { "reinforcement.carried.bonus_action_available",new ExpeditionFactDefinitionV1("reinforcement.carried.bonus_action_available",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F189
                { "hide.attempt.id",new ExpeditionFactDefinitionV1("hide.attempt.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F190
                { "hide.attempt.started_at",new ExpeditionFactDefinitionV1("hide.attempt.started_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F191
                { "hide.attempt.due_boundary",new ExpeditionFactDefinitionV1("hide.attempt.due_boundary",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F192
                { "hide.attempt.status.current",new ExpeditionFactDefinitionV1("hide.attempt.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentContinuation,codeFamily:"Decennium.Foundation.ExplorationHideStatus") }, // TO-F193
                { "hide.attempt.ended_at",new ExpeditionFactDefinitionV1("hide.attempt.ended_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F194
                { "hide.attempt.status.after_attempt",new ExpeditionFactDefinitionV1("hide.attempt.status.after_attempt",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval,codeFamily:"Decennium.Foundation.ExplorationHideStatus") }, // TO-F195
                { "hide.attempt.start_revision",new ExpeditionFactDefinitionV1("hide.attempt.start_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F196
                { "hide.attempt.end_revision",new ExpeditionFactDefinitionV1("hide.attempt.end_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F197
                { "hide.attempt.end_command_id",new ExpeditionFactDefinitionV1("hide.attempt.end_command_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F198
                { "observation.action.id",new ExpeditionFactDefinitionV1("observation.action.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F210
                { "observation.action.actor_id",new ExpeditionFactDefinitionV1("observation.action.actor_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F211
                { "observation.action.kind",new ExpeditionFactDefinitionV1("observation.action.kind",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"Decennium.Foundation.ObservationActionKind") }, // TO-F212
                { "observation.action.revision",new ExpeditionFactDefinitionV1("observation.action.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F213
                { "observation.action.at",new ExpeditionFactDefinitionV1("observation.action.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F214
                { "observation.action.cell.x",new ExpeditionFactDefinitionV1("observation.action.cell.x",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,quantityDimension:ExpeditionQuantityDimensionV1.GridCoordinate) }, // TO-F215
                { "observation.action.cell.y",new ExpeditionFactDefinitionV1("observation.action.cell.y",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,quantityDimension:ExpeditionQuantityDimensionV1.GridCoordinate) }, // TO-F216
                { "hide.action.recorded",new ExpeditionFactDefinitionV1("hide.action.recorded",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F217
                { "observation.known.actor_id.current",new ExpeditionFactDefinitionV1("observation.known.actor_id.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F220
                { "observation.known.x.current",new ExpeditionFactDefinitionV1("observation.known.x.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,quantityDimension:ExpeditionQuantityDimensionV1.GridCoordinate) }, // TO-F221
                { "observation.known.y.current",new ExpeditionFactDefinitionV1("observation.known.y.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,quantityDimension:ExpeditionQuantityDimensionV1.GridCoordinate) }, // TO-F222
                { "observation.known.evidence.current",new ExpeditionFactDefinitionV1("observation.known.evidence.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"Decennium.Foundation.ObservationEvidenceKind") }, // TO-F223
                { "observation.known.evidence_at.current",new ExpeditionFactDefinitionV1("observation.known.evidence_at.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F224
                { "guidance.consumed.actual",new ExpeditionFactDefinitionV1("guidance.consumed.actual",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F225
                { "search.attempt.id",new ExpeditionFactDefinitionV1("search.attempt.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F199
                { "search.attempt.started_at",new ExpeditionFactDefinitionV1("search.attempt.started_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F200
                { "search.attempt.due_boundary",new ExpeditionFactDefinitionV1("search.attempt.due_boundary",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F201
                { "search.attempt.status.current",new ExpeditionFactDefinitionV1("search.attempt.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentContinuation,codeFamily:"Decennium.Foundation.ExplorationSearchViewStatus") }, // TO-F202
                { "search.attempt.ended_at",new ExpeditionFactDefinitionV1("search.attempt.ended_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F203
                { "search.attempt.status.after_attempt",new ExpeditionFactDefinitionV1("search.attempt.status.after_attempt",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval,codeFamily:"Decennium.Foundation.ExplorationSearchViewStatus") }, // TO-F204
                { "search.found_cell.x",new ExpeditionFactDefinitionV1("search.found_cell.x",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F208
                { "search.found_cell.y",new ExpeditionFactDefinitionV1("search.found_cell.y",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F209
                { "search.attempt.start_revision",new ExpeditionFactDefinitionV1("search.attempt.start_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F205
                { "search.attempt.end_revision",new ExpeditionFactDefinitionV1("search.attempt.end_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F206
                { "search.attempt.end_command_id",new ExpeditionFactDefinitionV1("search.attempt.end_command_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F207
                { "search.action.outcome",new ExpeditionFactDefinitionV1("search.action.outcome",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"ObservationActionOutcome") }, // TO-F218
                { "search.found_actor_id.current",new ExpeditionFactDefinitionV1("search.found_actor_id.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F219
                { "presence.use.id",new ExpeditionFactDefinitionV1("presence.use.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F116
                { "presence.use.command_id",new ExpeditionFactDefinitionV1("presence.use.command_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F117
                { "presence.use.revision",new ExpeditionFactDefinitionV1("presence.use.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F118
                { "presence.use.actor_id",new ExpeditionFactDefinitionV1("presence.use.actor_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F119
                { "presence.use.ability_id",new ExpeditionFactDefinitionV1("presence.use.ability_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F120
                { "presence.use.at",new ExpeditionFactDefinitionV1("presence.use.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F121
                { "presence.use.epoch_id",new ExpeditionFactDefinitionV1("presence.use.epoch_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F122
                { "presence.use.local_start",new ExpeditionFactDefinitionV1("presence.use.local_start",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F123
                { "presence.targets",new ExpeditionFactDefinitionV1("presence.targets",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit,cardinality:ExpeditionCardinalityV1.List) }, // TO-F124
                { "presence.target.save.target_id",new ExpeditionFactDefinitionV1("presence.target.save.target_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F125
                { "presence.target.save.revision",new ExpeditionFactDefinitionV1("presence.target.save.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F126
                { "presence.target.save.at",new ExpeditionFactDefinitionV1("presence.target.save.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F127
                { "presence.target.save.repeat",new ExpeditionFactDefinitionV1("presence.target.save.repeat",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F128
                { "presence.target.save.success",new ExpeditionFactDefinitionV1("presence.target.save.success",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F129
                { "presence.target.save.admission_prevented",new ExpeditionFactDefinitionV1("presence.target.save.admission_prevented",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F130
            };
        private static readonly string[] SelectCombatStanceFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "stance.actor_id",
            "stance.revision",
            "stance.turn_ordinal",
            "stance.selected",
            "stance.expiry_boundary",
            "stance.active.current",
        };
        private static readonly string[] EncounterDashFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "dash.paid.after_attempt",
            "dash.payment.historical",
            "dash.lock.applied_revision.current",
            "dash.lock.applied_at.current",
            "dash.lock.deadline.current",
        };
        private static readonly string[] EndRegularTurnFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "life.hp.before",
            "life.hp.after",
            "life.hp.current",
            "life.temporary_hp.before",
            "life.temporary_hp.after",
            "life.temporary_hp.current",
            "life.dead.before",
            "life.dead.after",
            "life.dead.current",
            "life.hp.delta.actual",
            "life.hp.delta.historical",
            "life.temporary_hp.delta.actual",
            "life.conditions.current",
            "life.event.subject_id",
            "life.event.kind",
            "life.event.at",
            "life.event.revision",
            "turn.boundary.revision",
            "turn.boundary.ordinal",
            "turn.boundary.at",
            "turn.ended_id",
            "stance.actor_id",
            "stance.revision",
            "stance.turn_ordinal",
            "stance.selected",
            "stance.expiry_boundary",
            "stance.active.current",
            "presence.recharge.remaining.current",
            "presence.recharge.last_local_start.current",
            "presence.recharge.last_start_at.current",
            "presence.recharge.remaining.after_attempt",
            "dash.lock.applied_revision.current",
            "dash.lock.applied_at.current",
            "dash.lock.deadline.current",
        };
        private static readonly string[] TearExposedSealFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "activity.calendar_id.current",
            "activity.interval_index.current",
            "activity.action.current",
            "activity.movement_spent.current",
            "activity.dash_paid.current",
            "activity.action.command_id.current",
            "activity.action.revision.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "seal.id.current",
            "seal.cell.x.current",
            "seal.cell.y.current",
            "seal.torn.current",
            "seal.tear.revision",
            "seal.tear.actor_id",
            "seal.tear.actor_cell.x",
            "seal.tear.actor_cell.y",
            "seal.tear.at",
            "seal.tear.action_ledger",
            "seal.tear.action_calendar_id",
            "seal.tear.action_interval",
            "seal.torn.after_attempt",
            "seal.tear.in_initiative",
        };
        private static readonly string[] AttackClubFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "life.hp.before",
            "life.hp.after",
            "life.hp.current",
            "life.temporary_hp.before",
            "life.temporary_hp.after",
            "life.temporary_hp.current",
            "life.dead.before",
            "life.dead.after",
            "life.dead.current",
            "life.hp.delta.actual",
            "life.hp.delta.historical",
            "life.temporary_hp.delta.actual",
            "life.conditions.current",
            "life.event.subject_id",
            "life.event.kind",
            "life.event.at",
            "life.event.revision",
            "attack.id",
            "attack.original_revision",
            "attack.original_turn_ordinal",
            "attack.attacker_id",
            "attack.target_id",
            "attack.weapon_or_feature_id",
            "attack.at",
            "attack.knockout_instruction",
            "attack.press_instruction",
            "attack.opportunity",
            "attack.hit",
            "attack.critical",
            "attack.incoming_damage.effective",
            "attack.resolving_revision",
            "attack.pending.current",
            "attack.knockout_chosen",
            "attack.resolved_at.actual",
            "attack.resolved_at.historical",
            "press.active.target_id.current",
            "press.active.armed_revision.current",
            "press.active.expiry_boundary.current",
            "sanctuary.admission_id",
            "sanctuary.actor_id",
            "sanctuary.original_target_id",
            "sanctuary.source_revision",
            "sanctuary.attack_source",
            "sanctuary.source_command_id",
            "sanctuary.resolution_status",
            "sanctuary.resolved_target_id",
            "sanctuary.resolved_revision",
            "sanctuary.resolution_command_id",
            "sanctuary.pending.current",
        };
        private static readonly string[] AttackCreatureFeatureFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "life.hp.before",
            "life.hp.after",
            "life.hp.current",
            "life.temporary_hp.before",
            "life.temporary_hp.after",
            "life.temporary_hp.current",
            "life.dead.before",
            "life.dead.after",
            "life.dead.current",
            "life.hp.delta.actual",
            "life.hp.delta.historical",
            "life.temporary_hp.delta.actual",
            "life.conditions.current",
            "life.event.subject_id",
            "life.event.kind",
            "life.event.at",
            "life.event.revision",
            "attack.id",
            "attack.original_revision",
            "attack.original_turn_ordinal",
            "attack.attacker_id",
            "attack.target_id",
            "attack.weapon_or_feature_id",
            "attack.at",
            "attack.knockout_instruction",
            "attack.press_instruction",
            "attack.opportunity",
            "attack.hit",
            "attack.critical",
            "attack.incoming_damage.effective",
            "attack.resolving_revision",
            "attack.pending.current",
            "attack.knockout_chosen",
            "attack.resolved_at.actual",
            "attack.resolved_at.historical",
            "press.active.target_id.current",
            "press.active.armed_revision.current",
            "press.active.expiry_boundary.current",
            "sanctuary.admission_id",
            "sanctuary.actor_id",
            "sanctuary.original_target_id",
            "sanctuary.source_revision",
            "sanctuary.attack_source",
            "sanctuary.source_command_id",
            "sanctuary.resolution_status",
            "sanctuary.resolved_target_id",
            "sanctuary.resolved_revision",
            "sanctuary.resolution_command_id",
            "sanctuary.pending.current",
        };
        private static readonly string[] TacticalStepFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "life.hp.before",
            "life.hp.after",
            "life.hp.current",
            "life.temporary_hp.before",
            "life.temporary_hp.after",
            "life.temporary_hp.current",
            "life.dead.before",
            "life.dead.after",
            "life.dead.current",
            "life.hp.delta.actual",
            "life.hp.delta.historical",
            "life.temporary_hp.delta.actual",
            "life.conditions.current",
            "life.event.subject_id",
            "life.event.kind",
            "life.event.at",
            "life.event.revision",
            "move.id",
            "move.original_revision",
            "move.actor_id",
            "move.from.x",
            "move.from.y",
            "move.to.x",
            "move.to.y",
            "move.kind",
            "move.status.current",
            "move.parent_press_offer_id",
            "move.resolved_revision",
            "move.terminal_status",
            "move.cost_paid",
            "press.offer.id",
            "press.offer.provoking_move_id",
            "press.offer.actor_id",
            "press.offer.target_id",
            "press.offer.created_revision",
            "press.offer.armed_revision",
            "press.offer.resolved_revision",
            "press.offer.response_status",
            "press.offer.status.current",
            "press.arming.expiry_historical",
        };
        private static readonly string[] RespondPressFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "life.hp.before",
            "life.hp.after",
            "life.hp.current",
            "life.temporary_hp.before",
            "life.temporary_hp.after",
            "life.temporary_hp.current",
            "life.dead.before",
            "life.dead.after",
            "life.dead.current",
            "life.hp.delta.actual",
            "life.hp.delta.historical",
            "life.temporary_hp.delta.actual",
            "life.conditions.current",
            "life.event.subject_id",
            "life.event.kind",
            "life.event.at",
            "life.event.revision",
            "press.offer.id",
            "press.offer.provoking_move_id",
            "press.offer.actor_id",
            "press.offer.target_id",
            "press.offer.created_revision",
            "press.offer.armed_revision",
            "press.offer.resolved_revision",
            "press.offer.response_status",
            "press.offer.status.current",
            "press.arming.expiry_historical",
            "press.active.target_id.current",
            "press.active.armed_revision.current",
            "press.active.expiry_boundary.current",
            "move.id",
            "move.original_revision",
            "move.actor_id",
            "move.from.x",
            "move.from.y",
            "move.to.x",
            "move.to.y",
            "move.kind",
            "move.status.current",
            "move.parent_press_offer_id",
            "move.resolved_revision",
            "move.terminal_status",
            "move.cost_paid",
        };
        private static readonly string[] ResolveKnockoutFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "life.hp.before",
            "life.hp.after",
            "life.hp.current",
            "life.temporary_hp.before",
            "life.temporary_hp.after",
            "life.temporary_hp.current",
            "life.dead.before",
            "life.dead.after",
            "life.dead.current",
            "life.hp.delta.actual",
            "life.hp.delta.historical",
            "life.temporary_hp.delta.actual",
            "life.conditions.current",
            "life.event.subject_id",
            "life.event.kind",
            "life.event.at",
            "life.event.revision",
            "attack.id",
            "attack.original_revision",
            "attack.original_turn_ordinal",
            "attack.attacker_id",
            "attack.target_id",
            "attack.weapon_or_feature_id",
            "attack.at",
            "attack.knockout_instruction",
            "attack.press_instruction",
            "attack.opportunity",
            "attack.hit",
            "attack.critical",
            "attack.incoming_damage.effective",
            "attack.resolving_revision",
            "attack.pending.current",
            "attack.knockout_chosen",
            "attack.resolved_at.actual",
            "attack.resolved_at.historical",
            "move.id",
            "move.original_revision",
            "move.actor_id",
            "move.from.x",
            "move.from.y",
            "move.to.x",
            "move.to.y",
            "move.kind",
            "move.status.current",
            "move.parent_press_offer_id",
            "move.resolved_revision",
            "move.terminal_status",
            "move.cost_paid",
            "press.offer.id",
            "press.offer.provoking_move_id",
            "press.offer.actor_id",
            "press.offer.target_id",
            "press.offer.created_revision",
            "press.offer.armed_revision",
            "press.offer.resolved_revision",
            "press.offer.response_status",
            "press.offer.status.current",
            "press.arming.expiry_historical",
            "sanctuary.admission_id",
            "sanctuary.actor_id",
            "sanctuary.original_target_id",
            "sanctuary.source_revision",
            "sanctuary.attack_source",
            "sanctuary.source_command_id",
            "sanctuary.resolution_status",
            "sanctuary.resolved_target_id",
            "sanctuary.resolved_revision",
            "sanctuary.resolution_command_id",
            "sanctuary.pending.current",
        };
        private static readonly string[] RespondOpportunityAttackFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "life.hp.before",
            "life.hp.after",
            "life.hp.current",
            "life.temporary_hp.before",
            "life.temporary_hp.after",
            "life.temporary_hp.current",
            "life.dead.before",
            "life.dead.after",
            "life.dead.current",
            "life.hp.delta.actual",
            "life.hp.delta.historical",
            "life.temporary_hp.delta.actual",
            "life.conditions.current",
            "life.event.subject_id",
            "life.event.kind",
            "life.event.at",
            "life.event.revision",
            "opportunity.response.move_id",
            "opportunity.response.taken",
            "opportunity.response.knockout_instruction",
            "opportunity.response.press_instruction",
            "attack.id",
            "attack.original_revision",
            "attack.original_turn_ordinal",
            "attack.attacker_id",
            "attack.target_id",
            "attack.weapon_or_feature_id",
            "attack.at",
            "attack.knockout_instruction",
            "attack.press_instruction",
            "attack.opportunity",
            "attack.hit",
            "attack.critical",
            "attack.incoming_damage.effective",
            "attack.resolving_revision",
            "attack.pending.current",
            "attack.knockout_chosen",
            "attack.resolved_at.actual",
            "attack.resolved_at.historical",
            "move.id",
            "move.original_revision",
            "move.actor_id",
            "move.from.x",
            "move.from.y",
            "move.to.x",
            "move.to.y",
            "move.kind",
            "move.status.current",
            "move.parent_press_offer_id",
            "move.resolved_revision",
            "move.terminal_status",
            "move.cost_paid",
            "press.offer.id",
            "press.offer.provoking_move_id",
            "press.offer.actor_id",
            "press.offer.target_id",
            "press.offer.created_revision",
            "press.offer.armed_revision",
            "press.offer.resolved_revision",
            "press.offer.response_status",
            "press.offer.status.current",
            "press.arming.expiry_historical",
            "sanctuary.admission_id",
            "sanctuary.actor_id",
            "sanctuary.original_target_id",
            "sanctuary.source_revision",
            "sanctuary.attack_source",
            "sanctuary.source_command_id",
            "sanctuary.resolution_status",
            "sanctuary.resolved_target_id",
            "sanctuary.resolved_revision",
            "sanctuary.resolution_command_id",
            "sanctuary.pending.current",
        };
        private static readonly string[] RespondSanctuaryFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "life.hp.before",
            "life.hp.after",
            "life.hp.current",
            "life.temporary_hp.before",
            "life.temporary_hp.after",
            "life.temporary_hp.current",
            "life.dead.before",
            "life.dead.after",
            "life.dead.current",
            "life.hp.delta.actual",
            "life.hp.delta.historical",
            "life.temporary_hp.delta.actual",
            "life.conditions.current",
            "life.event.subject_id",
            "life.event.kind",
            "life.event.at",
            "life.event.revision",
            "sanctuary.admission_id",
            "sanctuary.actor_id",
            "sanctuary.original_target_id",
            "sanctuary.source_revision",
            "sanctuary.attack_source",
            "sanctuary.source_command_id",
            "sanctuary.resolution_status",
            "sanctuary.resolved_target_id",
            "sanctuary.resolved_revision",
            "sanctuary.resolution_command_id",
            "sanctuary.pending.current",
            "attack.id",
            "attack.original_revision",
            "attack.original_turn_ordinal",
            "attack.attacker_id",
            "attack.target_id",
            "attack.weapon_or_feature_id",
            "attack.at",
            "attack.knockout_instruction",
            "attack.press_instruction",
            "attack.opportunity",
            "attack.hit",
            "attack.critical",
            "attack.incoming_damage.effective",
            "attack.resolving_revision",
            "attack.pending.current",
            "attack.knockout_chosen",
            "attack.resolved_at.actual",
            "attack.resolved_at.historical",
            "opportunity.response.move_id",
            "opportunity.response.taken",
            "opportunity.response.knockout_instruction",
            "opportunity.response.press_instruction",
            "move.id",
            "move.original_revision",
            "move.actor_id",
            "move.from.x",
            "move.from.y",
            "move.to.x",
            "move.to.y",
            "move.kind",
            "move.status.current",
            "move.parent_press_offer_id",
            "move.resolved_revision",
            "move.terminal_status",
            "move.cost_paid",
            "press.offer.id",
            "press.offer.provoking_move_id",
            "press.offer.actor_id",
            "press.offer.target_id",
            "press.offer.created_revision",
            "press.offer.armed_revision",
            "press.offer.resolved_revision",
            "press.offer.response_status",
            "press.offer.status.current",
            "press.arming.expiry_historical",
        };
        private static readonly string[] BeginWorldStepFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "travel.edge.started_revision.current",
            "travel.edge.from.x.current",
            "travel.edge.from.y.current",
            "travel.edge.to.x.current",
            "travel.edge.to.y.current",
            "travel.edge.distance_feet.current",
            "travel.edge.running.current",
            "travel.edge.status.current",
            "travel.edge.exact.x.current",
            "travel.edge.exact.y.current",
            "travel.edge.remaining_feet.current",
            "travel.edge.calendar_id.current",
            "travel.edge.interval_index.current",
            "travel.edge.personal_start.current",
            "travel.edge.movement_spent.current",
            "travel.edge.movement_remaining.current",
            "travel.edge_present.before",
            "travel.edge_present.after",
            "travel.edge_present.current",
            "travel.edge.after_attempt.started_revision",
            "travel.edge.after_attempt.distance_feet",
            "travel.edge.after_attempt.status",
            "travel.edge.terminal_historical",
            "travel.edge.completed.actual",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "activity.calendar_id.current",
            "activity.interval_index.current",
            "activity.action.current",
            "activity.movement_spent.current",
            "activity.dash_paid.current",
            "activity.action.command_id.current",
            "activity.action.revision.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "dash.lock.applied_revision.current",
            "dash.lock.applied_at.current",
            "dash.lock.deadline.current",
        };
        private static readonly string[] SuspendWorldStepFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "travel.edge.started_revision.current",
            "travel.edge.from.x.current",
            "travel.edge.from.y.current",
            "travel.edge.to.x.current",
            "travel.edge.to.y.current",
            "travel.edge.distance_feet.current",
            "travel.edge.running.current",
            "travel.edge.status.current",
            "travel.edge.exact.x.current",
            "travel.edge.exact.y.current",
            "travel.edge.remaining_feet.current",
            "travel.edge.calendar_id.current",
            "travel.edge.interval_index.current",
            "travel.edge.personal_start.current",
            "travel.edge.movement_spent.current",
            "travel.edge.movement_remaining.current",
            "travel.edge_present.before",
            "travel.edge_present.after",
            "travel.edge_present.current",
            "travel.edge.after_attempt.started_revision",
            "travel.edge.after_attempt.distance_feet",
            "travel.edge.after_attempt.status",
            "travel.edge.terminal_historical",
            "travel.edge.completed.actual",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "activity.calendar_id.current",
            "activity.interval_index.current",
            "activity.action.current",
            "activity.movement_spent.current",
            "activity.dash_paid.current",
            "activity.action.command_id.current",
            "activity.action.revision.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "reinforcement.event.kind",
            "reinforcement.event.revision",
            "reinforcement.event.at",
            "reinforcement.event.distance_feet",
            "reinforcement.event.command_id",
            "reinforcement.pending.current",
        };
        private static readonly string[] ResumeWorldStepFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "travel.edge.started_revision.current",
            "travel.edge.from.x.current",
            "travel.edge.from.y.current",
            "travel.edge.to.x.current",
            "travel.edge.to.y.current",
            "travel.edge.distance_feet.current",
            "travel.edge.running.current",
            "travel.edge.status.current",
            "travel.edge.exact.x.current",
            "travel.edge.exact.y.current",
            "travel.edge.remaining_feet.current",
            "travel.edge.calendar_id.current",
            "travel.edge.interval_index.current",
            "travel.edge.personal_start.current",
            "travel.edge.movement_spent.current",
            "travel.edge.movement_remaining.current",
            "travel.edge_present.before",
            "travel.edge_present.after",
            "travel.edge_present.current",
            "travel.edge.after_attempt.started_revision",
            "travel.edge.after_attempt.distance_feet",
            "travel.edge.after_attempt.status",
            "travel.edge.terminal_historical",
            "travel.edge.completed.actual",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "activity.calendar_id.current",
            "activity.interval_index.current",
            "activity.action.current",
            "activity.movement_spent.current",
            "activity.dash_paid.current",
            "activity.action.command_id.current",
            "activity.action.revision.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "dash.lock.applied_revision.current",
            "dash.lock.applied_at.current",
            "dash.lock.deadline.current",
            "reinforcement.event.kind",
            "reinforcement.event.revision",
            "reinforcement.event.at",
            "reinforcement.event.distance_feet",
            "reinforcement.event.command_id",
            "reinforcement.pending.current",
        };
        private static readonly string[] BeginReinforcementApproachFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "travel.edge.started_revision.current",
            "travel.edge.from.x.current",
            "travel.edge.from.y.current",
            "travel.edge.to.x.current",
            "travel.edge.to.y.current",
            "travel.edge.distance_feet.current",
            "travel.edge.running.current",
            "travel.edge.status.current",
            "travel.edge.exact.x.current",
            "travel.edge.exact.y.current",
            "travel.edge.remaining_feet.current",
            "travel.edge.calendar_id.current",
            "travel.edge.interval_index.current",
            "travel.edge.personal_start.current",
            "travel.edge.movement_spent.current",
            "travel.edge.movement_remaining.current",
            "travel.edge_present.before",
            "travel.edge_present.after",
            "travel.edge_present.current",
            "travel.edge.after_attempt.started_revision",
            "travel.edge.after_attempt.distance_feet",
            "travel.edge.after_attempt.status",
            "travel.edge.terminal_historical",
            "travel.edge.completed.actual",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "activity.calendar_id.current",
            "activity.interval_index.current",
            "activity.action.current",
            "activity.movement_spent.current",
            "activity.dash_paid.current",
            "activity.action.command_id.current",
            "activity.action.revision.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "reinforcement.event.kind",
            "reinforcement.event.revision",
            "reinforcement.event.at",
            "reinforcement.event.distance_feet",
            "reinforcement.event.command_id",
            "reinforcement.pending.current",
            "reinforcement.carried.movement_spent",
            "reinforcement.carried.action_spent",
            "reinforcement.carried.dash_paid",
            "reinforcement.carried.reaction_available",
            "reinforcement.carried.bonus_action_available",
        };
        private static readonly string[] HideFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "hide.attempt.id",
            "hide.attempt.started_at",
            "hide.attempt.due_boundary",
            "hide.attempt.status.current",
            "hide.attempt.ended_at",
            "hide.attempt.status.after_attempt",
            "hide.attempt.start_revision",
            "hide.attempt.end_revision",
            "hide.attempt.end_command_id",
            "observation.action.id",
            "observation.action.actor_id",
            "observation.action.kind",
            "observation.action.revision",
            "observation.action.at",
            "observation.action.cell.x",
            "observation.action.cell.y",
            "hide.action.recorded",
            "observation.known.actor_id.current",
            "observation.known.x.current",
            "observation.known.y.current",
            "observation.known.evidence.current",
            "observation.known.evidence_at.current",
            "guidance.consumed.actual",
        };
        private static readonly string[] SearchFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "activity.calendar_id.current",
            "activity.interval_index.current",
            "activity.action.current",
            "activity.movement_spent.current",
            "activity.dash_paid.current",
            "activity.action.command_id.current",
            "activity.action.revision.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "search.attempt.id",
            "search.attempt.started_at",
            "search.attempt.due_boundary",
            "search.attempt.status.current",
            "search.attempt.ended_at",
            "search.attempt.status.after_attempt",
            "search.found_cell.x",
            "search.found_cell.y",
            "search.attempt.start_revision",
            "search.attempt.end_revision",
            "search.attempt.end_command_id",
            "observation.action.id",
            "observation.action.actor_id",
            "observation.action.kind",
            "observation.action.revision",
            "observation.action.at",
            "observation.action.cell.x",
            "observation.action.cell.y",
            "search.action.outcome",
            "search.found_actor_id.current",
            "observation.known.actor_id.current",
            "observation.known.x.current",
            "observation.known.y.current",
            "observation.known.evidence.current",
            "observation.known.evidence_at.current",
            "guidance.consumed.actual",
        };
        private static readonly string[] CancelExplorationHideFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "hide.attempt.id",
            "hide.attempt.started_at",
            "hide.attempt.due_boundary",
            "hide.attempt.status.current",
            "hide.attempt.ended_at",
            "hide.attempt.status.after_attempt",
            "hide.attempt.start_revision",
            "hide.attempt.end_revision",
            "hide.attempt.end_command_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "observation.known.actor_id.current",
            "observation.known.x.current",
            "observation.known.y.current",
            "observation.known.evidence.current",
            "observation.known.evidence_at.current",
        };
        private static readonly string[] CancelExplorationSearchFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "search.attempt.id",
            "search.attempt.started_at",
            "search.attempt.due_boundary",
            "search.attempt.status.current",
            "search.attempt.ended_at",
            "search.attempt.status.after_attempt",
            "search.found_cell.x",
            "search.found_cell.y",
            "search.attempt.start_revision",
            "search.attempt.end_revision",
            "search.attempt.end_command_id",
            "activity.calendar_id.current",
            "activity.interval_index.current",
            "activity.action.current",
            "activity.movement_spent.current",
            "activity.dash_paid.current",
            "activity.action.command_id.current",
            "activity.action.revision.current",
            "observation.known.actor_id.current",
            "observation.known.x.current",
            "observation.known.y.current",
            "observation.known.evidence.current",
            "observation.known.evidence_at.current",
        };
        private static readonly string[] UseIntimidatingPresenceFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "decision.current.kind",
            "decision.current.id",
            "decision.current.actor_id",
            "decision.current.turn_id",
            "ledger.action_spent.before",
            "ledger.action_spent.after",
            "ledger.action_spent.current",
            "ledger.dash_paid.before",
            "ledger.dash_paid.after",
            "ledger.dash_paid.current",
            "ledger.movement_spent.before",
            "ledger.movement_spent.after",
            "ledger.movement_spent.current",
            "ledger.reaction_available.before",
            "ledger.reaction_available.after",
            "ledger.reaction_available.current",
            "ledger.interval_index.current",
            "ledger.press_consumed.current",
            "cost.action.count.actual",
            "cost.reaction.count.actual",
            "cost.dash.count.actual",
            "cost.movement.feet.actual",
            "cost.press_entitlement.count.actual",
            "cost.historical",
            "life.hp.before",
            "life.hp.after",
            "life.hp.current",
            "life.temporary_hp.before",
            "life.temporary_hp.after",
            "life.temporary_hp.current",
            "life.dead.before",
            "life.dead.after",
            "life.dead.current",
            "life.hp.delta.actual",
            "life.hp.delta.historical",
            "life.temporary_hp.delta.actual",
            "life.conditions.current",
            "life.event.subject_id",
            "life.event.kind",
            "life.event.at",
            "life.event.revision",
            "presence.use.id",
            "presence.use.command_id",
            "presence.use.revision",
            "presence.use.actor_id",
            "presence.use.ability_id",
            "presence.use.at",
            "presence.use.epoch_id",
            "presence.use.local_start",
            "presence.targets",
            "presence.target.save.target_id",
            "presence.target.save.revision",
            "presence.target.save.at",
            "presence.target.save.repeat",
            "presence.target.save.success",
            "presence.target.save.admission_prevented",
            "presence.recharge.remaining.current",
            "presence.recharge.last_local_start.current",
            "presence.recharge.last_start_at.current",
            "presence.recharge.remaining.after_attempt",
        };
        private static bool TacticalFactsKindV1(CommandKind kind)
            =>kind==CommandKind.SelectCombatStance||kind==CommandKind.EncounterDash
                ||kind==CommandKind.EndRegularTurn||kind==CommandKind.TearExposedSeal||DirectAttackFactsKindV1(kind)||MovementFactsKindV1(kind)||kind==CommandKind.ResolveKnockout||ResponseFactsKindV1(kind)||TravelFactsKindV1(kind)||ObservationFactsKindV1(kind)||kind==CommandKind.UseIntimidatingPresence||RestFactsKindV1(kind)||CareFactsKindV1(kind)||PhysicalFactsKindV1(kind)||EconomyFactsKindV1(kind)||CharterFactsKindV1(kind)||WaterFillFactsKindV1(kind)||MiningFactsKindV1(kind)||KnowledgeWorkFactsKindV1(kind)||kind==CommandKind.CloseExpeditionEpisode||AdvancementFactsKindV1(kind)||MagicUtilityFactsKindV1(kind)||kind==CommandKind.CastKnownSpell||kind==CommandKind.UseHealingRite||FinalMagicFactsKindV1(kind);
        private static string[] TacticalFactKeysV1(CommandKind kind)
            =>FinalMagicFactsKindV1(kind)?FinalMagicFactKeysV1(kind):kind==CommandKind.UseHealingRite?RiteFactKeysV1:kind==CommandKind.CastKnownSpell?CastFactKeysV1:MagicUtilityFactsKindV1(kind)?MagicUtilityFactKeysV1(kind):AdvancementFactsKindV1(kind)?AdvancementFactKeysV1(kind):kind==CommandKind.CloseExpeditionEpisode?CloseFactKeysV1:KnowledgeWorkFactsKindV1(kind)?KnowledgeWorkFactKeysV1(kind):MiningFactsKindV1(kind)?MiningFactKeysV1(kind):WaterFillFactsKindV1(kind)?WaterFillFactKeysV1():CharterFactsKindV1(kind)?CharterFactKeysV1(kind)
                :EconomyFactsKindV1(kind)?EconomyFactKeysV1(kind)
                :PhysicalFactsKindV1(kind)?PhysicalFactKeysV1(kind)
                :CareFactsKindV1(kind)?CareFactKeysV1(kind)
                :RestFactsKindV1(kind)?RestFactKeysV1(kind)
                :kind==CommandKind.UseIntimidatingPresence?UseIntimidatingPresenceFactKeysV1
                :kind==CommandKind.Hide?HideFactKeysV1
                :kind==CommandKind.Search?SearchFactKeysV1
                :kind==CommandKind.CancelExplorationHide?CancelExplorationHideFactKeysV1
                :kind==CommandKind.CancelExplorationSearch?CancelExplorationSearchFactKeysV1
                :kind==CommandKind.BeginWorldStep?BeginWorldStepFactKeysV1
                :kind==CommandKind.SuspendWorldStep?SuspendWorldStepFactKeysV1
                :kind==CommandKind.ResumeWorldStep?ResumeWorldStepFactKeysV1
                :kind==CommandKind.BeginReinforcementApproach?BeginReinforcementApproachFactKeysV1
                :kind==CommandKind.SelectCombatStance?SelectCombatStanceFactKeysV1
                :kind==CommandKind.EncounterDash?EncounterDashFactKeysV1
                :kind==CommandKind.EndRegularTurn?EndRegularTurnFactKeysV1
                :kind==CommandKind.TearExposedSeal?TearExposedSealFactKeysV1
                :kind==CommandKind.AttackClub?AttackClubFactKeysV1
                :kind==CommandKind.AttackCreatureFeature?AttackCreatureFeatureFactKeysV1
                :kind==CommandKind.TacticalStep?TacticalStepFactKeysV1:kind==CommandKind.RespondPress?RespondPressFactKeysV1:kind==CommandKind.ResolveKnockout?ResolveKnockoutFactKeysV1
                :kind==CommandKind.RespondOpportunityAttack?RespondOpportunityAttackFactKeysV1:RespondSanctuaryFactKeysV1;
        private static readonly ExpeditionConditionalObligationV1[] StanceObligationsV1 = {
            new ExpeditionConditionalObligationV1("stance.expiry_policy",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativeOwnStart,ExpeditionObligationConsequenceV1.StanceUsesRecordedExpiryBoundary)
        };
        private static readonly ExpeditionConditionalObligationV1[] DashObligationsV1 = {
            new ExpeditionConditionalObligationV1("dash.native_payment",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativeUnpaidDash,ExpeditionObligationConsequenceV1.DashRequiresEligibleActionPayment)
        };
        // Variant shape depends only on the caller-supplied public target, never hidden state.
        private static string[] RequestedFactKeysV1(Command command)
            =>command.Kind!=CommandKind.Interact?TacticalFactKeysV1(command.Kind)
                :command.Target==SupplyCacheFixture.CacheId?CacheInteractionKeysV1
                :command.Target==SharedFishingTrapFixture.TrapId?TrapInteractionKeysV1:Array.Empty<string>();
        private static IReadOnlyList<ExpeditionFactV1> UnavailableRequestedFactsV1(Command command,ExpeditionFactAvailabilityV1 availability,
            bool hasObservationGrant=true,bool hasTargetLifeGrant=true)
            =>command.Kind==CommandKind.CastKnownSpell
                ?Array.AsReadOnly(CastFactKeysV1.Select(key=>new ExpeditionFactV1(CastFactDefinitionsV1[key],
                    !hasObservationGrant||ProtectedCastFactV1(command,key)?ExpeditionFactAvailabilityV1.Withheld:availability)).ToArray())
                :command.Kind==CommandKind.Interact
                ?Array.AsReadOnly(RequestedFactKeysV1(command).Select(key=>new ExpeditionFactV1(AssessmentFactDefinitionV1(key),
                    hasObservationGrant?availability:ExpeditionFactAvailabilityV1.Withheld)).ToArray())
                :UnavailableTacticalFactsV1(command.Kind,availability,hasObservationGrant,hasTargetLifeGrant);
        private static IReadOnlyList<ExpeditionFactV1> UnavailableTacticalFactsV1(CommandKind kind,ExpeditionFactAvailabilityV1 availability,bool hasObservationGrant=true,bool hasTargetLifeGrant=true)
            =>Array.AsReadOnly(TacticalFactKeysV1(kind).Select(key=>new ExpeditionFactV1(AssessmentKindFactDefinitionV1(kind,key),
                (kind==CommandKind.UseIntimidatingPresence&&key.StartsWith("presence.target.save.",StringComparison.Ordinal)
                    ||kind==CommandKind.Hide&&key=="guidance.consumed.actual"
                    ||kind==CommandKind.UseConsecrate&&key=="consecrate.attack-contributions"
                    ||!hasObservationGrant&&!key.StartsWith("clock.",StringComparison.Ordinal)&&key!="turn.ended_id"
                    ||(DirectAttackFactsKindV1(kind)||kind==CommandKind.ResolveKnockout||ResponseFactsKindV1(kind))&&!hasTargetLifeGrant&&key.StartsWith("life.",StringComparison.Ordinal)
                        &&!key.StartsWith("life.event.",StringComparison.Ordinal))?ExpeditionFactAvailabilityV1.Withheld:availability)).ToArray());

        // Keep the existing assessment transaction intact. Project only after its read
        // context has ended, inside the same session gate and a new owning read scope.
        public ExpeditionAssessmentV1 AssessCommandV1(ExpeditionSeat seat,Command command,long expectedObservationRevision)
        {
            lock(gate) {
                var result=AssessSeatCommandBaseV1(seat,command,expectedObservationRevision);
                return AttachTacticalFactsV1(result,command,SeatGrant(seat),SeatCommandGrant(simulation.Capture(),seat,command),expectedObservationRevision);
            }
        }
        public ExpeditionAssessmentV1 AssessDefenderCommandV1(Authority grant,Command command,long expectedObservationRevision)
        {
            lock(gate) {
                var result=AssessDefenderCommandBaseV1(grant,command,expectedObservationRevision);
                // A trusted command grant carries no ordinary seat observation rights.
                return AttachTacticalFactsV1(result,command,null,grant,expectedObservationRevision);
            }
        }
        private ExpeditionAssessmentV1 AttachTacticalFactsV1(ExpeditionAssessmentV1 result,Command command,
            Authority observationGrant,Authority commandGrant,long expectedObservationRevision)
        {
            if(command==null||!result.Supported||result.Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized
                ||!TacticalFactsKindV1(command.Kind))return result;
            IReadOnlyList<ExpeditionFactV1> facts;
            IReadOnlyList<ExpeditionConditionalObligationV1> obligations=Array.Empty<ExpeditionConditionalObligationV1>();
            var observed=simulation.Capture();
            if(expectedObservationRevision!=observed.Revision||!ValidHostPayloadV1(observed,command))
                facts=UnavailableRequestedFactsV1(command,ExpeditionFactAvailabilityV1.Withheld);
            else {
                bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    using var conditions=ConditionResolutionScope.EnterRead(context,current);
                    var receipt=result.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                        ?current.Receipts.SingleOrDefault(x=>x.Principal==commandGrant.Principal&&x.Id==command.Id
                            &&x.Revision==result.MatchingReceiptRevision):null;
                    bool conflict=receipt==null&&current.Receipts.Any(x=>x.Principal==commandGrant.Principal&&x.Id==command.Id);
                    bool ownsActor=observationGrant!=null&&observationGrant.Controls(command.Actor)
                        &&current.Actors.Any(x=>x.Id==command.Actor);
                    string acting=ActingActor(current,out var decision,out string decisionId);
                    bool ledgerAllowed=ownsActor&&(receipt!=null||current.InventoryCombat
                        &&current.Encounter.CurrentActor==command.Actor||acting==command.Actor);
                    if(EconomyFactsKindV1(command.Kind)||CharterFactsKindV1(command.Kind)||WaterFillFactsKindV1(command.Kind)||MiningFactsKindV1(command.Kind)||KnowledgeWorkFactsKindV1(command.Kind)||command.Kind==CommandKind.CloseExpeditionEpisode||AdvancementFactsKindV1(command.Kind)||MagicUtilityFactsKindV1(command.Kind)||command.Kind==CommandKind.CastKnownSpell||command.Kind==CommandKind.UseHealingRite||FinalMagicFactsKindV1(command.Kind))obligations=Array.Empty<ExpeditionConditionalObligationV1>();
                    else if(PhysicalFactsKindV1(command.Kind))obligations=PhysicalObligationsV1(current,command,observationGrant,receipt);
                    else if(CareFactsKindV1(command.Kind))obligations=CareObligationsV1(current,command,observationGrant,receipt);
                    else if(RestFactsKindV1(command.Kind))obligations=RestObligationsV1(current,command,observationGrant,result.Admissible);
                    else if(command.Kind==CommandKind.UseIntimidatingPresence)obligations=PresenceObligationsV1(current,command,observationGrant,receipt);
                    else if(ObservationFactsKindV1(command.Kind))obligations=ObservationObligationsV1(current,command,observationGrant,receipt);
                    else if(TravelFactsKindV1(command.Kind))obligations=TravelObligationsV1(current,command,observationGrant,commandGrant,receipt,ledgerAllowed);
                    else if(ResponseFactsKindV1(command.Kind))obligations=command.Kind==CommandKind.RespondSanctuary?SanctuaryResponseObligationsV1:OpportunityResponseObligationsV1;
                    else if(MovementFactsKindV1(command.Kind)||command.Kind==CommandKind.ResolveKnockout)obligations=MovementObligationsV1;
                    else if(DirectAttackFactsKindV1(command.Kind))obligations=AttackObligationsV1;
                    else if(command.Kind==CommandKind.EndRegularTurn)obligations=TurnBoundaryObligationsV1;
                    else if(command.Kind==CommandKind.TearExposedSeal) {
                        if(ownsActor&&TestOnlySharedWorldPolicy.CanSeeFerrySeal(current,command.Actor))obligations=SealObligationsV1;
                    } else if(ledgerAllowed)obligations=command.Kind==CommandKind.SelectCombatStance?StanceObligationsV1:DashObligationsV1;
                    return ProjectSelectedCommandFactsV1(current,command,observationGrant,commandGrant,receipt,conflict,ledgerAllowed,acting,decision,decisionId);
                },out IReadOnlyList<ExpeditionFactV1> projectedFacts);
                facts=projected?projectedFacts:UnavailableRequestedFactsV1(command,ExpeditionFactAvailabilityV1.ProjectionUnavailable,observationGrant!=null,OwnsTacticalFactLifeV1(observed,command,observationGrant,commandGrant));
            }
            return new ExpeditionAssessmentV1(result.ObservedRevision,result.Profile,result.Actor,result.Kind,result.Supported,
                result.Disposition,result.Diagnostic,result.InitialEligibility,result.CommitFeasibility,result.MatchingReceiptRevision,facts,obligations);
        }
        private IReadOnlyList<ExpeditionFactV1> ProjectSelectedCommandFactsV1(Snapshot current,Command command,
            Authority observationGrant,Authority commandGrant,CommandReceipt receipt,bool conflict,bool ledgerAllowed,string acting,
            ExpeditionDecisionKind decision,string decisionId)
        {
            if(AdvancementFactsKindV1(command.Kind))return ProjectAdvancementAssessmentFactsV1(current,command,observationGrant,commandGrant,receipt,conflict);
            if(FinalMagicFactsKindV1(command.Kind))return ProjectFinalMagicAssessmentFactsV1(current,command,observationGrant,commandGrant,receipt,conflict);
            if(command.Kind==CommandKind.UseHealingRite)return ProjectRiteAssessmentFactsV1(current,command,observationGrant,commandGrant,receipt,conflict);
            if(command.Kind==CommandKind.CastKnownSpell)return ProjectCastAssessmentFactsV1(current,command,observationGrant,commandGrant,receipt,conflict);
            if(MagicUtilityFactsKindV1(command.Kind))return ProjectMagicUtilityAssessmentFactsV1(current,command,observationGrant,commandGrant,receipt,conflict);
            if(command.Kind==CommandKind.CloseExpeditionEpisode)return ProjectCloseAssessmentFactsV1(current,command,observationGrant,commandGrant,receipt,conflict);
            if(KnowledgeWorkFactsKindV1(command.Kind))return ProjectKnowledgeWorkAssessmentFactsV1(current,command,observationGrant,commandGrant,receipt,conflict);
            if(MiningFactsKindV1(command.Kind))return ProjectMiningAssessmentFactsV1(current,command,observationGrant,commandGrant,receipt,conflict);
            if(WaterFillFactsKindV1(command.Kind))return ProjectWaterFillAssessmentFactsV1(current,command,observationGrant,commandGrant,receipt,conflict);
            if(CharterFactsKindV1(command.Kind))return ProjectCharterAssessmentFactsV1(current,command,observationGrant,commandGrant,receipt,conflict);
            if(EconomyFactsKindV1(command.Kind))return ProjectEconomyAssessmentFactsV1(current,command,observationGrant,commandGrant,receipt,conflict);
            return ProjectTacticalAssessmentFactsV1(current,command,observationGrant,commandGrant,receipt,conflict,
                ledgerAllowed,acting,decision,decisionId);
        }

        private static IReadOnlyList<ExpeditionFactV1> ProjectTacticalAssessmentFactsV1(Snapshot current,Command command,
            Authority observationGrant,Authority commandGrant,CommandReceipt receipt,bool conflict,bool ledgerAllowed,string acting,
            ExpeditionDecisionKind decision,string decisionId)
        {
            var facts=new List<ExpeditionFactV1>();
            bool ownsDecision=observationGrant!=null&&observationGrant.Controls(acting);
            bool ownsResponse=ownsDecision&&(decision==ExpeditionDecisionKind.Opportunity
                ||decision==ExpeditionDecisionKind.Knockout||decision==ExpeditionDecisionKind.Press);
            bool ownsTurn=current.InventoryCombat&&observationGrant!=null
                &&(ownsResponse||observationGrant.Controls(current.Encounter.CurrentActor));
            foreach(string key in RequestedFactKeysV1(command)) {
                var definition=AssessmentFactDefinitionV1(key);
                ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                    =>new ExpeditionFactV1(definition,availability);
                ExpeditionFactV1 Present(ExpeditionValueV1 value,ExpeditionFactAvailabilityV1 availability,bool causal=false)
                    =>new ExpeditionFactV1(definition,availability,value,causes:causal?new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)}:null);
                try {
                    if(ProjectPhysicalFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict))continue;
                    if(ProjectCareFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict))continue;
                    if(ProjectRestFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict))continue;
                    if(ProjectPresenceFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict))continue;
                    if(ProjectObservationFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict))continue;
                    if(ProjectTravelFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict,ledgerAllowed))continue;
                    if(ProjectResponseFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict))continue;
                    if(ProjectKnockoutFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict))continue;
                    if(ProjectMovementFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict))continue;
                    if(ProjectAttackFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict))continue;
                    if(ProjectBoundaryFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict,ledgerAllowed))continue;
                    if(key=="clock.current") {facts.Add(Present(ExpeditionValueV1.OfTime(current.RuleClock),ExpeditionFactAvailabilityV1.ObservedCurrent));continue;}
                    if(key.StartsWith("decision.",StringComparison.Ordinal)) {
                        bool allowed=key=="decision.current.turn_id"?ownsTurn:ownsDecision;
                        if(!allowed) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));continue;}
                        ExpeditionValueV1 value=key=="decision.current.kind"?ExpeditionValueV1.OfDecision(decision)
                            :key=="decision.current.actor_id"?ExpeditionValueV1.OfIdentity(acting)
                            :key=="decision.current.turn_id"?ExpeditionValueV1.OfIdentity(current.Encounter.CurrentTurnId)
                            :decisionId==""?null:ExpeditionValueV1.OfIdentity(decisionId);
                        facts.Add(value==null?Absent():Present(value,ExpeditionFactAvailabilityV1.ObservedCurrent));continue;
                    }
                    bool clock=key.StartsWith("clock.",StringComparison.Ordinal);
                    if(!clock&&!ledgerAllowed) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));continue;}
                    bool currentField=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation
                        ||definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation;
                    if(currentField) {
                        var ledger=current.WorldIntervals.SingleOrDefault(x=>x.ActorId==command.Actor);
                        var tactical=current.TacticalActors.SingleOrDefault(x=>x.ActorId==command.Actor);
                        ExpeditionValueV1 value=null;
                        switch(key) {
                            case "ledger.action_spent.current":if(ledger!=null)value=ExpeditionValueV1.OfBoolean(ledger.ActionSpent);break;
                            case "ledger.dash_paid.current":if(ledger!=null)value=ExpeditionValueV1.OfBoolean(ledger.DashPaid);break;
                            case "ledger.movement_spent.current":if(ledger!=null)value=ExpeditionValueV1.OfQuantity(ledger.MovementSpent,ExpeditionQuantityDimensionV1.DistanceFeet);break;
                            case "ledger.reaction_available.current":if(tactical!=null)value=ExpeditionValueV1.OfBoolean(tactical.ReactionAvailable);break;
                            case "ledger.interval_index.current":if(ledger!=null)value=ExpeditionValueV1.OfInteger(ledger.LastStart);break;
                            case "ledger.press_consumed.current":if(tactical!=null)value=ExpeditionValueV1.OfBoolean(tactical.PressConsumed);break;
                            case "stance.active.current":var stance=TestOnlyClubAttackPolicy.ActiveStance(current,command.Actor);
                                if(stance!=null)value=ExpeditionValueV1.OfStance(stance.Kind);break;
                            case "dash.lock.applied_revision.current":
                            case "dash.lock.applied_at.current":
                            case "dash.lock.deadline.current":
                                var dash=ExpeditionStrainRules.DashLocked(current,command.Actor)
                                    ?current.ExpeditionDashLocks.Single(x=>x.ActorId==command.Actor):null;
                                if(dash!=null)value=key=="dash.lock.applied_revision.current"?ExpeditionValueV1.OfInteger(dash.AppliedRevision)
                                    :ExpeditionValueV1.OfTime(key=="dash.lock.applied_at.current"?dash.AppliedAt:dash.Deadline);break;
                            default:throw new InvalidOperationException("Unbound current tactical field.");
                        }
                        bool required=key=="ledger.reaction_available.current"||key=="ledger.press_consumed.current"
                            ||key.StartsWith("ledger.",StringComparison.Ordinal)&&WorldTiming.ForActor(current,command.Actor)!=null;
                        facts.Add(value==null?Absent(required?ExpeditionFactAvailabilityV1.ProjectionUnavailable
                            :ExpeditionFactAvailabilityV1.NotApplicable):Present(value,ExpeditionFactAvailabilityV1.ObservedCurrent));continue;
                    }
                    if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval&&key!="clock.elapsed.historical") {
                        facts.Add(Absent());continue;
                    }
                    if(receipt==null) {facts.Add(Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));continue;}
                    if(key=="clock.elapsed.historical"||key=="cost.historical"||key=="dash.payment.historical") {
                        facts.Add(Absent(ExpeditionFactAvailabilityV1.NotRetained));continue;
                    }
                    var selected=current.Stances.SingleOrDefault(x=>x.Revision==receipt.Revision&&x.ActorId==command.Actor);
                    if(selected==null) {facts.Add(Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable));continue;}
                    var encounter=EncounterHistory.AtRevision(current,receipt.Revision);
                    if(!EncounterHistory.MatchesTurn(encounter,selected.TurnOrdinal,command.Actor)
                        ||command.Combat==null||(int)selected.Kind!=command.Combat.Stance||command.Combat.TurnId!=encounter.Id+".turn."
                            +selected.TurnOrdinal.ToString(System.Globalization.CultureInfo.InvariantCulture))
                        throw new InvalidOperationException("Missing exact retained stance turn binding.");
                    ExpeditionValueV1 selectedValue=key=="stance.actor_id"?ExpeditionValueV1.OfIdentity(selected.ActorId)
                        :key=="stance.revision"?ExpeditionValueV1.OfInteger(selected.Revision)
                        :key=="stance.turn_ordinal"?ExpeditionValueV1.OfInteger(selected.TurnOrdinal)
                        :key=="stance.selected"?ExpeditionValueV1.OfStance(selected.Kind)
                        :key=="stance.expiry_boundary"?ExpeditionValueV1.OfTime(selected.ExpiresAt)
                        :throw new InvalidOperationException("Unbound retained tactical field.");
                    facts.Add(Present(selectedValue,ExpeditionFactAvailabilityV1.Retained,true));
                } catch(Exception) {facts.Add(Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable));}
            }
            return Array.AsReadOnly(facts.ToArray());
        }
    }
}
#endif
