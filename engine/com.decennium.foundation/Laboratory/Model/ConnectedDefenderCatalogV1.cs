#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // Exact native origins reached by the trusted catalog. Registration provides
        // a truthful coarse refusal only; it grants no reason, stage or own-seat view.
        private static bool RegisteredDefenderCatalogConstraintV1(CommandKind kind,NativeCommandConstraintV1 origin)
        {
            if(origin==null)return false;
            bool Bound(string file,int line,string token)=>origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/"+file+".cs"
                &&origin.SourceLine==line&&origin.NativeCode==token;
            // The trusted route has no ordinary observation grant. Exact known
            // origins permit only the same opaque refusal, never party/source facts.
            bool attack=kind==CommandKind.AttackClub||kind==CommandKind.AttackCreatureFeature;
            bool body=attack||kind==CommandKind.SelectCombatStance||kind==CommandKind.TacticalStep;
            // The trusted grant supplies no ordinary OWN_ACTOR observation predicate.
            if((kind==CommandKind.SelectCombatStance||kind==CommandKind.AttackClub||kind==CommandKind.TacticalStep)
                &&Bound("TestOnlyClubAttackPolicy",184,"ActorCannotAct"))return true;
            if(kind!=CommandKind.RespondSanctuary&&Bound("SharedSanctuary",91,"SanctuaryChoicePending"))return true;
            if(RecoveryOriginCallerV1(kind)&&Bound("SharedStrainRecovery",129,"ExpeditionStrainRecoveryChoicePending"))return true;
            if((attack||kind==CommandKind.RespondSanctuary)&&Bound("TestOnlyClubAttackPolicy",255,"InvalidLivingTarget"))return true;
            if(attack&&Bound("SharedSanctuary",43,"SanctuaryTargetProhibitedThisInterval"))return true;
            if(body&&(Bound("TacticalMovementPolicy",288,"OpportunityChoicePending")||Bound("TacticalMovementPolicy",304,"PressChoicePending")))return true;
            if(kind==CommandKind.EndRegularTurn&&Bound("SharedWorldCombatPolicy",386,"TacticalChoicePending"))return true;
            if(kind==CommandKind.TacticalStep&&Bound("TacticalMovementPolicy",125,"ContinuationCapacityReached"))return true;
            if((body||kind==CommandKind.RespondOpportunityAttack||kind==CommandKind.RespondPress)
                &&Bound("TestOnlyClubAttackPolicy",164,"KnockoutChoicePending"))return true;
            if(kind==CommandKind.TacticalStep&&Bound("TacticalMovementPolicy",75,"InsufficientMovement"))return true;
            if(kind==CommandKind.SelectCombatStance)return Bound("TestOnlyClubAttackPolicy",207,"NoApplicableCargoPenalty")
                ||Bound("TestOnlyClubAttackPolicy",206,"StanceAlreadySelected")||Bound("SharedWorldCombatPolicy",408,"SharedMobileDistanceNotImplemented");
            if(kind==CommandKind.AttackClub)return Bound("TestOnlyClubAttackPolicy",232,"StanceRequired")
                ||Bound("TestOnlyClubAttackPolicy",226,"ActionAlreadySpent")||Bound("TestOnlyClubAttackPolicy",260,"TargetOutOfReach");
            if(kind==CommandKind.TacticalStep)return Bound("TestOnlyClubAttackPolicy",219,"StanceRequired")
                ||Bound("TacticalMovementPolicy",53,"BlockedTacticalStep")||Bound("TacticalMovementPolicy",54,"OccupiedTacticalStep");
            if(kind==CommandKind.EndRegularTurn)return Bound("SharedWorldCombatPolicy",389,"StanceRequired");
            if(kind==CommandKind.UseIntimidatingPresence)return Bound("SharedFrightened",45,"TacticalChoicePending")
                ||Bound("SharedFrightened",46,"WrongRegularTurn")||Bound("SharedFrightened",56,"IntimidatingPresenceRecharging")
                ||Bound("SharedFrightened",62,"IntimidatingPresenceTargetUnavailable")||Bound("SharedFrightened",66,"IntimidatingPresenceTargetUnavailable");
            if(kind==CommandKind.RespondSanctuary)return Bound("SharedSanctuary",90,"NoPendingSanctuaryAdmission")
                ||Bound("SharedSanctuary",100,"SanctuaryRetargetOutsideOriginalSource");
            return false;
        }
        /// <summary>Trusted LaterDefender descriptions. Automatic capabilities do not
        /// acquire a manual submission route. A supplied wider grant is never a player view.</summary>
        public ExpeditionCommandCatalogV1 DescribeDefenderCommandsV1(Authority grant,long expectedObservationRevision)
        {
            lock(gate) {
                var state=simulation.Capture();
                string profile=state.BishopEntry!=null?"TEST_ONLY.bishop-entry-v1"
                    :state.PostRecoveryEncounter!=null?"TEST_ONLY.post-recovery-encounter-v1":Profile;
                if(!LaterDefenderController.HasGrant(grant))return new ExpeditionCommandCatalogV1(state.Revision,profile,"",
                    ExpeditionCatalogDispositionV1.NotAuthorized,diagnostic:new ExpeditionDiagnosticV1(
                        ExpeditionConstraintCodeV1.AuthorityUnavailable,ExpeditionDiagnosticStageV1.HostAdmission));
                const string actor=TestOnlySharedWorldPolicy.LaterDefenderId;
                if(expectedObservationRevision!=state.Revision)return new ExpeditionCommandCatalogV1(state.Revision,profile,actor,
                    ExpeditionCatalogDispositionV1.StaleObservation,diagnostic:new ExpeditionDiagnosticV1(
                        ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation));
                var kinds=RegisteredSeatCatalogKindsV1.Where(k=>AutomaticDefenderAssessmentKindV1(k)
                    &&((ICommandAdmissionPolicy)policy).SupportsAdmission(k)
                    ||k==CommandKind.UseIntimidatingPresence&&state.ConnectedFrightened
                    ||k==CommandKind.RespondSanctuary&&state.ConnectedClericCasting).ToArray();
                bool read=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    using var conditions=ConditionResolutionScope.EnterRead(context,current);
                    // Only the canonical defender-owned inventory identity route is used.
                    // No Plan, tactical preference filter, admission or dispatch occurs here.
                    return BuildCombatCatalogDraftsV1(current,ExpeditionSeat.Player,actor,DefenderGrant,kinds,defenderRoute:true);
                },out List<CommandDescriptionDraftV1> drafts);
                if(!read)return new ExpeditionCommandCatalogV1(state.Revision,profile,actor,ExpeditionCatalogDispositionV1.ProjectionUnavailable,
                    diagnostic:new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.ProjectionUnavailable,ExpeditionDiagnosticStageV1.Projection));
                var descriptions=drafts.OrderBy(d=>(int)d.Kind).ThenBy(d=>d.Ordinal).Select(d=>new ExpeditionCommandDescriptionV1(
                    d.Kind,d.Variant,d.Ordinal,AutomaticDefenderAssessmentKindV1(d.Kind)?ExpeditionDispatchRouteV1.AutomaticDefender:ExpeditionDispatchRouteV1.ExplicitDefender,
                    d.Support,d.Parameters,d.Costs,d.Obligations,new[]{new ExpeditionPublicSourceV1(profile,ExpeditionSourceStatusV1.ExplicitFixture)},
                    ExpeditionDomainKindV1.IllustrativeOnly,d.Examples.Select((c,i)=>new ExpeditionCommandExampleV1(i,c,
                        AssessDefenderCommandV1(grant,c,state.Revision),d.ExampleCosts[i])),d.Absent,d.Present,d.Effect)).ToArray();
                return new ExpeditionCommandCatalogV1(state.Revision,profile,actor,ExpeditionCatalogDispositionV1.Available,descriptions);
            }
        }
    }
}
#endif
