#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal static SanctuaryAdmissionRecord PendingSanctuary(Snapshot s)=>s.ConnectedClericCasting
            ?s.SanctuaryAdmissions.SingleOrDefault(x=>x.Pending):null;

        private static bool SanctuaryAttackCommand(Command c)=>c.Kind==CommandKind.AttackClub || c.Kind==CommandKind.AttackUnarmed
            || c.Kind==CommandKind.AttackCreatureFeature
            || c.Kind==CommandKind.RespondOpportunityAttack&&c.Combat?.Choice==true;

        private static string SanctuaryAttackTarget(Snapshot s,Command c)=>c.Kind==CommandKind.RespondOpportunityAttack
            ?TestOnlyClubAttackPolicy.PendingMove(s)?.ActorId:c.Target;

        private static SpellEffectRecord SanctuaryOn(Snapshot s,string target)=>s.ConnectedClericCasting
            ?s.SpellEffects.SingleOrDefault(x=>x.Present&&x.SpellId=="sanctuary"&&x.TargetId==target&&x.ExpiresAt>s.RuleClock):null;

        internal static bool SanctuaryTargetProhibited(Snapshot s,string actor,string target)
        {
            var ward=SanctuaryOn(s,target);if(ward==null)return false;
            var turn=CurrentCastingTurn(s,actor);if(turn==null)return false;
            return s.SpellSaves.Any(x=>x.Kind==SpellSaveKind.SanctuaryWisdom&&x.EffectId==ward.Id
                &&x.SubjectId==actor&&x.AttackerTurn.SameAs(turn)&&!x.Success);
        }

        // The probe follows the existing source's pure attack preflight. It never resolves
        // a future WIS save to decide whether an attack request can be submitted.
        private string AssessSanctuaryGate(Snapshot s,Command c,out SpellEffectRecord ward,out SpellTurnIdentity turn)
        => AssessSanctuaryGateFailureV1(s,c,out ward,out turn)?.Code;

        private NativeResolutionFailureV1 AssessSanctuaryGateFailureV1(Snapshot s,Command c,out SpellEffectRecord ward,out SpellTurnIdentity turn)
        {
            ward=SanctuaryOn(s,SanctuaryAttackTarget(s,c));turn=null;
            if(ward==null)return null;
            NativeResolutionFailureV1 failure=IsRegularMeleeKindV1(c.Kind)
                ?MeleeSanctuaryPreflightConstraintV1(s,c)                :OpportunitySanctuaryPreflightConstraintV1(s,c);
            if(failure!=null)return failure;
            return SanctuaryAdmissionConstraintV1(s,c,ward,out turn);
        }

        private static NativeCommandConstraintV1 SanctuaryAdmissionConstraintV1(Snapshot s,Command c,SpellEffectRecord ward,out SpellTurnIdentity turn)
        {
            turn=CurrentCastingTurn(s,c.Actor);if(turn==null)return new NativeCommandConstraintV1("SanctuaryAttackerCalendarUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs", 39);
            string wardId=ward.Id;var attackerTurn=turn;
            var prior=s.SpellSaves.SingleOrDefault(x=>x.Kind==SpellSaveKind.SanctuaryWisdom&&x.EffectId==wardId
                &&x.SubjectId==c.Actor&&x.AttackerTurn.SameAs(attackerTurn));
            if(prior!=null)return prior.Success?null:new NativeCommandConstraintV1("SanctuaryTargetProhibitedThisInterval", "engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs", 43);
            if(SpellDamageCapacityFailure(s,ward.TargetId,otherPossibleSaves:1)!=null
                || s.SanctuaryAdmissions.Length>=SpellCastingProfile.MaxAdmissions)
                return new NativeCommandConstraintV1("CastingHistoryFull", "engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs", 46);
            return null;
        }

        private string BeginSanctuaryGate(Snapshot s,Command c,out bool suspended,bool assessOnly)
        => BeginSanctuaryGateFailureV1(s,c,out suspended,assessOnly,out _)?.Code;

        private NativeResolutionFailureV1 BeginSanctuaryGateFailureV1(Snapshot s,Command c,out bool suspended,bool assessOnly,out bool resolvedSave)
        {
            suspended=false;resolvedSave=false;
            NativeResolutionFailureV1 failure=AssessSanctuaryGateFailureV1(s,c,out var ward,out var turn);
            if(failure!=null || ward==null || assessOnly)return failure;
            if(s.SpellSaves.Any(x=>x.Kind==SpellSaveKind.SanctuaryWisdom&&x.EffectId==ward.Id
                &&x.SubjectId==c.Actor&&x.AttackerTurn.SameAs(turn)))return null;
            var cast=s.SpellCasts.Single(x=>x.CommandId==ward.CastId);
            int modifier=checked(ActorNumericFacts.ForActor(s,c.Actor).AbilityModifier(CharacterAbility.Wisdom)
                +CharacterAdvancementRules.SaveProficiencyBonus(s,c.Actor,"WIS")+ExpeditionStrainRules.Current(s,c.Actor).SavingThrowModifier);
            int basis=modifier;var aura=AuraOfFaithRules.Qualify(s,c.Actor);modifier=AuraOfFaithRules.Modifier(aura,basis);
            uint before=s.RandomState;var roll=PlaytestDice.RollD20(before);
            string saveId="spell.save."+(s.Revision+1).ToString(CultureInfo.InvariantCulture)+"."+s.SpellSaves.Length.ToString(CultureInfo.InvariantCulture);
            var save=new SpellSaveRecord(saveId,SpellSaveKind.SanctuaryWisdom,ward.Id,c.Actor,c.Id,s.Revision+1,s.RuleClock,turn,0,
                cast.SpellDc,modifier,roll.First,roll.Second??0,roll.Natural,(long)roll.Natural+modifier>=cast.SpellDc,
                before,roll.NextRandomState,roll.WordsConsumed);
            AuraOfFaithRules.RecordSave(s,aura,AuraSaveConsumer.Sanctuary,saveId,basis,cast.SpellDc,roll.Natural,false,save.Success,before,roll.NextRandomState,roll.WordsConsumed);
            s.SpellSaves=s.SpellSaves.Append(save).ToArray();s.RandomState=roll.NextRandomState;resolvedSave=true;
            if(save.Success)return null;
            bool reaction=c.Kind==CommandKind.RespondOpportunityAttack;
            var source=reaction?SanctuaryAttackSource.Opportunity:c.Kind==CommandKind.AttackUnarmed
                ?SanctuaryAttackSource.RegularUnarmed:c.Kind==CommandKind.AttackCreatureFeature
                    ?SanctuaryAttackSource.RegularCreatureFeature:SanctuaryAttackSource.RegularMelee;
            s.SanctuaryAdmissions=s.SanctuaryAdmissions.Append(SanctuaryAdmissionRecord.Begin(
                "sanctuary."+(s.Revision+1).ToString(CultureInfo.InvariantCulture),save.Id,ward.TargetId,c,
                source,reaction?c.Target:"")).ToArray();
            suspended=true;return null;
        }

        private static void FinishSanctuary(Snapshot s,SanctuaryAdmissionRecord pending,Command response)
        {
            bool retarget=response.SanctuaryResponse.Kind==SanctuaryResponseKind.Retarget;
            s.SanctuaryAdmissions=s.SanctuaryAdmissions.Select(x=>x.Id==pending.Id
                ?x.Finish(retarget?SanctuaryAdmissionStatus.Retargeted:SanctuaryAdmissionStatus.Forgone,response.Id,s.Revision+1,
                    retarget?response.SanctuaryResponse.TargetId:""):x).ToArray();
        }

        private string AssessSanctuaryResponse(Snapshot s,Command c,out Command continuation)
            => AssessSanctuaryResponseFailureV1(s,c,out continuation)?.Code;

        private NativeResolutionFailureV1 AssessSanctuaryResponseFailureV1(Snapshot s,Command c,out Command continuation)
            =>AssessSanctuaryResponseConstraintV1(s,c,out continuation);

        private NativeCommandConstraintV1 AssessSanctuaryResponseConstraintV1(Snapshot s,Command c,out Command continuation)
        {
            continuation=null;var pending=PendingSanctuary(s);
            if(pending==null)return new NativeCommandConstraintV1("NoPendingSanctuaryAdmission", "engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs", 90);
            var responseKind = NonSanctuaryResponseConstraintV1(c);
            if(responseKind!=null)return responseKind;
            if(c.Actor!=pending.ActorId)return new NativeCommandConstraintV1("WrongSanctuaryController", "engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs", 92);
            if(c.Target!=pending.Id || c.SanctuaryResponse==null || c.X!=0 || c.Y!=0 || c.Inventory!=null || c.Combat!=null
                ||c.Ranged!=null || c.Advancement!=null || c.SpellCast!=null || c.Guidance!=null)return new NativeCommandConstraintV1("InvalidSanctuaryResponse", "engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs", 94);
            var source=CommandHistory.Read(s.Receipts.Single(x=>x.Id==pending.SourceCommandId&&x.Revision==pending.SourceRevision));
            bool retarget=c.SanctuaryResponse.Kind==SanctuaryResponseKind.Retarget;
            if(retarget) {
                // The sole target of this actual opportunity occurrence is its provoker.
                // Its failed ward gate cannot grant a different reaction target or an Action.
                if(pending.Source==SanctuaryAttackSource.Opportunity)return new NativeCommandConstraintV1("SanctuaryRetargetOutsideOriginalSource", "engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs", 100);
                if(pending.Source!=SanctuaryAttackSource.RegularMelee&&pending.Source!=SanctuaryAttackSource.RegularUnarmed
                    &&pending.Source!=SanctuaryAttackSource.RegularCreatureFeature)
                    return new NativeCommandConstraintV1("SanctuaryAttackSourceUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs", 103);
                if(c.SanctuaryResponse.TargetId==pending.OriginalTargetId)return new NativeCommandConstraintV1("SanctuaryTargetProhibitedThisInterval", "engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs", 104);
                continuation=new Command(c.Id,c.Actor,s.Revision,source.Kind,c.SanctuaryResponse.TargetId,combat:source.Combat);
            } else if(pending.Source==SanctuaryAttackSource.Opportunity) {
                continuation=new Command(c.Id,c.Actor,s.Revision,CommandKind.RespondOpportunityAttack,pending.OpportunityId,
                    combat:new CombatRequest(source.Combat.TurnId));
            } else if(pending.Source!=SanctuaryAttackSource.RegularMelee&&pending.Source!=SanctuaryAttackSource.RegularUnarmed
                &&pending.Source!=SanctuaryAttackSource.RegularCreatureFeature)
                return new NativeCommandConstraintV1("SanctuaryAttackSourceUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs", 111);
            var save=s.SpellSaves.Single(x=>x.Id==pending.SaveId);
            if(!save.AttackerTurn.SameAs(CurrentCastingTurn(s,c.Actor)))return new NativeCommandConstraintV1("SanctuarySourceIntervalExpired", "engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs", 113);
            if(continuation==null)return null;
            // The immutable continuation comes from the validated source receipt. The old
            // probe finished only this admission before entering with sanctuaryChecked=true.
            // These shared preflights skip that outer gate. The exact immutable admission
            // is threaded to the retreat pending-choice guard; all other choices remain pending.
            // No admission is finished and no continuation is executed during this read.
            return IsRegularMeleeKindV1(continuation.Kind)
                ?MeleeSanctuaryPreflightConstraintV1(s,continuation,pending)
                :OpportunitySanctuaryPreflightConstraintV1(s,continuation,pending);
        }

        private string ResolveSanctuaryResponse(Snapshot s,Command c,bool assessOnly)
        => ResolveSanctuaryResponseFailureV1(s,c,assessOnly)?.Code;

        private NativeResolutionFailureV1 ResolveSanctuaryResponseFailureV1(Snapshot s,Command c,bool assessOnly)
        {
            NativeResolutionFailureV1 failure=AssessSanctuaryResponseFailureV1(s,c,out var continuation);
            if(failure!=null || assessOnly)return failure;
            var pending=PendingSanctuary(s);FinishSanctuary(s,pending,c);
            return continuation==null?null:ResolveCoreFailureV1(s,continuation,sanctuaryChecked:true)?.ForCommand(continuation).AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
        }

        private CommandQueryResult QuerySanctuaryCommand(Snapshot s,Command c)
        {
            string failure=ResolveCore(s.Copy(),c,assessTactical:true);
            bool reaction=c.Kind==CommandKind.RespondOpportunityAttack;
            return new CommandQueryResult(true,failure==null,failure??"Available",s.Revision,
                failure==null&&SanctuaryAttackCommand(c)?new[]{new CommandCost(reaction?"reaction":"action","",1)}:null);
        }
    }
}
#endif
