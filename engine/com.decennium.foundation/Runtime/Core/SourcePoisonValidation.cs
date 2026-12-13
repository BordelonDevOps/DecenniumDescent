using System;
using System.Linq;

namespace Decennium.Foundation
{
    public static partial class CampfirePoisonProfile
    {
        public const string BloodleechProfile="thief.bloodleech.bleed";
        internal static bool ValidAuraCause(Snapshot s,SourceAuraOfFaithSaveRecord save)
        {
            if(!IsSelected(s)||s.SourcePoison==null)return false;
            if(save.Consumer==AuraSaveConsumer.Poison)return s.SourcePoison.Saves.Any(x=>x.Id==save.CauseId&&x.Revision==save.Revision
                &&x.At==save.At&&x.TargetId==save.Qualification.TargetId&&x.Modifier==save.Modifier&&x.Dc==save.Dc&&x.Selected==save.Natural
                &&x.Success==save.Success&&x.AutomaticFailure==save.AutomaticFailure&&x.RandomBefore==save.RandomBefore&&x.RandomAfter==save.RandomAfter&&x.WordsConsumed==save.WordsConsumed);
            return save.Consumer==AuraSaveConsumer.Wound&&s.SourcePoison.Ticks.Any(x=>x.EventId==save.CauseId&&x.Revision==save.Revision
                &&x.At==save.At&&x.Defense.TargetId==save.Qualification.TargetId);
        }
        internal static void ValidateMercy(Snapshot s,SourceMercyHealingRecord healing)
        {
            var use=s.SourcePoison?.CriticalHealing.SingleOrDefault(x=>x.SettlementCommandId==healing.ProducerCommandId&&x.ActorId==healing.ProducerTargetId);
            Check(IsSelected(s)&&use!=null&&healing.ProducerKind==SourceHealingProducerKind.Bloodleech&&use.Revision==healing.Revision
                &&use.At==healing.At&&use.ActualGain>0&&use.ActualGain==healing.BaseGain&&use.HpAfter==healing.HpBefore,
                "Bloodleech Mercy lost its actual positive once-per-dose recovery.");
        }
        private static void ValidateEffects(Snapshot s)
        {
            var p=s.SourcePoison;
            Check(p.AttackAttempts.Select(x=>x.AttackId).Distinct(StringComparer.Ordinal).Count()==p.AttackAttempts.Count
                &&p.Saves.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()==p.Saves.Count&&p.Saves.Select(x=>x.AttackId).Distinct(StringComparer.Ordinal).Count()==p.Saves.Count
                &&p.Applications.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()==p.Applications.Count&&p.Applications.Select(x=>x.SaveId).Distinct(StringComparer.Ordinal).Count()==p.Applications.Count
                &&p.Consumptions.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()==p.Consumptions.Count&&p.Consumptions.Select(x=>x.ApplicationId+"|"+x.Component).Distinct(StringComparer.Ordinal).Count()==p.Consumptions.Count
                &&p.CriticalHealing.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()==p.CriticalHealing.Count&&p.CriticalHealing.Select(x=>x.DoseId).Distinct(StringComparer.Ordinal).Count()==p.CriticalHealing.Count
                &&p.Ticks.Select(x=>x.EventId).Distinct(StringComparer.Ordinal).Count()==p.Ticks.Count,"Duplicate poison history or allowance.");
            Check(p.AttackAttempts.Count(x=>x.Status==SourcePoisonAttemptStatus.Pending)<=1,"Multiple unresolved poison attacks.");
            foreach(var attempt in p.AttackAttempts) {
                var coating=p.Coatings.SingleOrDefault(x=>x.Id==attempt.CoatingId);var attack=s.MeleeAttacks.SingleOrDefault(x=>x.Id==attempt.AttackId);
                var request=Receipt(s,attempt.CommandId,attempt.Revision);
                Check(coating!=null&&attack!=null&&request!=null&&attempt.Revision<=s.Revision&&attempt.At<=s.RuleClock
                    &&coating.Revision<attempt.Revision&&attempt.At>=coating.At&&attempt.At<coating.ExpiresAt
                    &&attempt.DoseId==coating.DoseId&&attempt.SourceOwnerId==coating.ActorId&&attempt.WeaponId==coating.WeaponId
                    &&attack.Revision==attempt.Revision&&attack.At==attempt.At&&attack.AttackerId==attempt.WielderId&&attack.TargetId==attempt.TargetId
                    &&attack.WeaponId==attempt.WeaponId&&attack.Attack.Hit==attempt.Hit&&attack.Attack.Critical==attempt.Critical
                    &&request.Actor==attempt.WielderId&&(request.Kind==CommandKind.RespondOpportunityAttack
                        ?s.TacticalMoves.Any(x=>x.Id==request.Target&&x.ActorId==attempt.TargetId):request.Target==attempt.TargetId)
                    &&(request.Kind==CommandKind.AttackMeleeWeapon||request.Kind==CommandKind.RespondOpportunityAttack&&request.Combat.Choice)
                    &&attempt.AttemptsBefore==2-p.AttackAttempts.Count(x=>x.CoatingId==coating.Id&&x.Revision<attempt.Revision),
                    "Coating consumption lost its actual original committed melee attack.");
                if(attempt.Status==SourcePoisonAttemptStatus.Pending)Check(attack.Pending,"Poison pending continuation has no genuine pending knockout.");
                else Check(!attack.Pending&&attempt.ResolvedRevision==attack.ResolvedRevision&&attempt.ResolvedRevision<=s.Revision
                    &&Receipt(s,attempt.ResolutionCommandId,attempt.ResolvedRevision)!=null,"Poison resolution lost its completed original attack.");
                if(attempt.Status==SourcePoisonAttemptStatus.Saved||attempt.Status==SourcePoisonAttemptStatus.Failed)Check(p.Saves.Any(x=>x.Id==attempt.SaveId&&x.AttackId==attempt.AttackId
                    &&x.Revision==attempt.ResolvedRevision&&x.SettlementCommandId==attempt.ResolutionCommandId&&x.Success==(attempt.Status==SourcePoisonAttemptStatus.Saved)),"Poison attempt lost its actual save result.");
                else Check(!p.Saves.Any(x=>x.AttackId==attempt.AttackId),"Miss, death or pending attack invented a poison save.");
            }
            foreach(var coating in p.Coatings) {
                var attempts=p.AttackAttempts.Where(x=>x.CoatingId==coating.Id).OrderBy(x=>x.Revision).ToArray();
                Check(attempts.Length<=2&&coating.EndReason==SourcePoisonCoatingEndReason.AttemptsSpent==(attempts.Length==2),"Coating attempt count or ending differs.");
                if(attempts.Length==2)Check(coating.EndRevision==attempts[1].Revision&&coating.EndCauseId==attempts[1].CommandId&&coating.EndedAt==attempts[1].At,"Coating ending lost its second actual attack.");
                foreach(var attack in s.MeleeAttacks.Where(x=>x.WeaponId==coating.WeaponId&&x.Revision>coating.Revision&&x.At<coating.ExpiresAt
                    &&(coating.EndReason!=SourcePoisonCoatingEndReason.AttemptsSpent||x.Revision<=coating.EndRevision)))
                    Check(p.AttackAttempts.Any(x=>x.AttackId==attack.Id&&x.CoatingId==coating.Id),"A committed coated attack omitted attempt consumption.");
            }
            foreach(var save in p.Saves) {
                var attempt=p.AttackAttempts.SingleOrDefault(x=>x.AttackId==save.AttackId);var attack=s.MeleeAttacks.SingleOrDefault(x=>x.Id==save.AttackId);
                var dose=attempt==null?null:p.Doses.SingleOrDefault(x=>x.Id==attempt.DoseId);
                var character=s.Characters.SingleOrDefault(x=>x.ActorId==save.TargetId);var creature=s.Creatures.SingleOrDefault(x=>x.ActorId==save.TargetId);
                var scores=character?.Abilities??creature?.Abilities;var build=CampfireGenesisProfile.Character(s,save.TargetId);
                int proficiency=build?.TrainingIds.Contains("save.con")==true?2:0;
                bool dwarf=s.CampfireGenesis.Allocations.Any(x=>x.ActorId==save.TargetId&&x.Kind=="AncestryCapability"&&x.ProfileId=="dwarven-resilience-poison-save-advantage-and-poison-damage-resistance");
                Check(attempt!=null&&attack!=null&&dose!=null&&scores!=null&&save.Revision==attempt.ResolvedRevision&&save.At==attack.At
                    &&save.OwnerId==attempt.SourceOwnerId&&save.TargetId==attempt.TargetId&&save.RecipeId==dose.RecipeId&&save.Dc==14
                    &&save.ConstitutionModifier==(int)Math.Floor((scores[(int)CharacterAbility.Constitution]-10)/2.0)&&save.ProficiencyBonus==proficiency
                    &&(!dwarf||save.RawAdvantage)&&save.RandomBefore==attack.Damage.FinalRandom&&save.Revision<=s.Revision&&save.At<=s.RuleClock
                    &&Receipt(s,save.SettlementCommandId,save.Revision)!=null&&!save.AutomaticFailure,"Poison save lost current native actor facts or post-damage stream.");
                Check(s.SourceAuraSaves.Count(x=>x.Consumer==AuraSaveConsumer.Poison&&x.CauseId==save.Id&&ValidAuraCause(s,x))==1,"Poison save lost source Aura qualification.");
                Check(p.Applications.Count(x=>x.SaveId==save.Id)==(save.Success?0:1),"Poison application coverage differs from failed saves.");
            }
            foreach(var application in p.Applications) {
                var save=p.Saves.SingleOrDefault(x=>x.Id==application.SaveId);var attempt=save==null?null:p.AttackAttempts.Single(x=>x.AttackId==save.AttackId);
                var epoch=CampfireApproachProfile.IsSelected(s)?WorldTiming.FindEpoch(s,application.CalendarId):s.WorldSchedule;
                Check(epoch!=null,"Poison application lost its historical calendar.");
                long slot=epoch.SlotAt(application.At);int index=epoch.Order.ToList().IndexOf(application.TargetId);
                long next=checked(slot+1+(index-(slot+1)%epoch.Order.Count+epoch.Order.Count)%epoch.Order.Count);
                var endpoint=epoch.Start(checked(next+(application.RecipeId=="poison.bloodleech"?epoch.Order.Count:1)));
                var greatest=p.Applications.Where(x=>x.Revision<application.Revision&&x.OwnerId==application.OwnerId&&x.TargetId==application.TargetId&&x.RecipeId==application.RecipeId)
                    .Select(x=>x.NormalExpiresAt).Append(endpoint).Max();
                Check(save!=null&&!save.Success&&application.Revision==save.Revision&&application.At==save.At&&application.OwnerId==save.OwnerId
                    &&application.TargetId==save.TargetId&&application.RecipeId==save.RecipeId&&application.CalendarId==epoch.Id&&application.NextTargetTurn==next
                    &&application.NormalExpiresAt>=endpoint&&application.NormalExpiresAt<=greatest,"Poison component lost failed-save cause or next-future-turn expiry.");
                if(application.CriticalExpiresAt.HasValue) {
                    var criticalEndpoint=epoch.Start(checked(next+1));
                    var greatestCritical=p.Applications.Where(x=>x.Revision<application.Revision&&x.OwnerId==application.OwnerId&&x.TargetId==application.TargetId&&x.RecipeId==application.RecipeId&&x.CriticalExpiresAt.HasValue)
                        .Select(x=>x.CriticalExpiresAt.Value).Append(criticalEndpoint).Max();
                    Check(attempt.Critical&&application.RecipeId!="poison.bloodleech"&&application.CriticalExpiresAt>=criticalEndpoint&&application.CriticalExpiresAt<=greatestCritical,"Critical poison rider lost critical hit or legal expiry.");
                }
                Check((application.CriticalExpiresAt.HasValue)==(attempt.Critical&&application.RecipeId!="poison.bloodleech"),"Critical poison component eligibility differs.");
                if(application.NormalComponentId!="") {
                    if(application.RecipeId=="poison.bloodleech")Check(s.PeriodicRiders.Any(x=>x.Id==application.NormalComponentId&&x.ProfileId==BloodleechProfile&&x.OwnerId==application.OwnerId&&x.TargetId==application.TargetId&&x.ApplyingDc==14),"Bloodleech application lost native rider.");
                    else if(application.RecipeId=="poison.venombite")Check(s.Conditions.Single(x=>x.Target==application.TargetId).Operations.Any(x=>x.Kind==ConditionOperationKind.Apply
                        &&x.Application.Id==application.NormalComponentId&&x.Application.Kind=="Poisoned"),"Venombite application lost actual Poisoned journal.");
                    else Check(application.NormalComponentId==application.Id+".attack","Crippler attack component identity differs.");
                }
                if(application.CriticalComponentId!="")Check(application.CriticalComponentId==application.Id+".critical","Critical poison component identity differs.");
            }
            foreach(var consumption in p.Consumptions) {
                var application=p.Applications.SingleOrDefault(x=>x.Id==consumption.ApplicationId);
                Check(application!=null&&consumption.Revision>=application.Revision&&consumption.Revision<=s.Revision&&consumption.At>=application.At&&consumption.At<=s.RuleClock,"Poison consumption lost component history.");
                if(consumption.Component==SourcePoisonComponentKind.Normal)Check(application.RecipeId=="poison.crippler"&&application.NormalComponentId!=""&&consumption.At<application.NormalExpiresAt
                    &&s.MeleeAttacks.Any(x=>x.Id==consumption.CauseId&&x.AttackerId==application.TargetId&&x.Revision==consumption.Revision)
                        ||application.RecipeId=="poison.crippler"&&application.NormalComponentId!=""&&consumption.At<application.NormalExpiresAt
                        &&s.RangedAttacks.Any(x=>x.Id==consumption.CauseId&&x.AttackerId==application.TargetId&&x.Revision==consumption.Revision)
                        ||application.RecipeId=="poison.crippler"&&application.NormalComponentId!=""&&consumption.At<application.NormalExpiresAt
                        &&CampfireDivineSmiteProfile.IsSelected(s)&&(s.SourceDivineSmite?.Uses.Any(x=>x.AttackId==consumption.CauseId&&x.ActorId==application.TargetId&&x.Revision==consumption.Revision)??false),"Crippler consumption lacks actual attack.");
                else Check(application.RecipeId=="poison.venombite"&&application.CriticalComponentId!=""&&consumption.At<application.CriticalExpiresAt
                    &&s.SourceAuraSaves.Any(x=>x.CauseId==consumption.CauseId&&x.Qualification.TargetId==application.TargetId&&x.Revision==consumption.Revision
                        &&(x.Consumer==AuraSaveConsumer.Wound||x.Consumer==AuraSaveConsumer.Poison||x.Consumer==AuraSaveConsumer.Push&&CampfireOverwatchProfile.ValidAuraCause(s,x))),"Venombite consumption lacks actual eligible save.");
            }
            foreach(var healing in p.CriticalHealing) {
                var attempt=p.AttackAttempts.SingleOrDefault(x=>x.AttackId==healing.AttackId);var dose=p.Doses.SingleOrDefault(x=>x.Id==healing.DoseId);
                var save=p.Saves.SingleOrDefault(x=>x.AttackId==healing.AttackId);
                Check(attempt!=null&&attempt.Hit&&attempt.Critical&&dose?.RecipeId=="poison.bloodleech"&&attempt.DoseId==dose.Id
                    &&attempt.SourceOwnerId==healing.ActorId&&save!=null&&!save.Success&&save.Revision==healing.Revision&&save.At==healing.At
                    &&healing.SettlementCommandId==save.SettlementCommandId&&healing.RandomBefore==save.RandomAfter,"Bloodleech recovery lost its actual failed critical poison save.");
            }
            foreach(var rider in s.PeriodicRiders.Where(x=>x.ProfileId==BloodleechProfile)) {
                Check(rider.SourceId==BloodleechProfile&&rider.FamilyId=="family.bleeding"&&rider.OwnerId==OwnerId&&rider.ApplyingDc==14&&rider.RemainingTicks<=2
                    &&new[]{"piercing","slashing","bludgeoning"}.Contains(rider.DamageType)&&p.Applications.Any(x=>x.NormalComponentId==rider.Id),"Bloodleech native rider lost source application.");
            }
            foreach(var tick in p.Ticks) {
                var rider=s.PeriodicRiders.SingleOrDefault(x=>x.Id==tick.RiderId);var result=s.PeriodicRiderEvents.SingleOrDefault(x=>x.EventId==tick.EventId);
                var defense=tick.Defense;var journal=s.Conditions.SingleOrDefault(x=>x.Target==defense.TargetId);
                Check(rider?.ProfileId==BloodleechProfile&&result!=null&&result.Kind==PeriodicRiderEventKind.Tick&&result.RiderId==rider.Id
                    &&result.Revision==tick.Revision&&result.At==tick.At&&result.TargetId==rider.TargetId&&defense.TargetId==rider.TargetId
                    &&defense.DamageType==rider.DamageType&&defense.Raw==result.Die&&defense.Effective==result.Amount&&!defense.SuccessfulSaveHalf
                    &&tick.Revision<=s.Revision&&tick.At<=s.RuleClock&&journal!=null&&defense.ConditionOperationCount>=0&&defense.ConditionOperationCount<=journal.Operations.Count
                    &&defense.ConditionPolicyId==journal.PolicyId&&defense.ConditionOrigin.Equals(journal.Origin)
                    &&journal.Operations.Take(defense.ConditionOperationCount).All(x=>x.At.CompareTo(defense.ConditionEvaluation)<=0),"Bloodleech tick lost actual native defense or condition prefix.");
            }
            foreach(var cure in s.PeriodicRiderEvents.Where(x=>x.Kind==PeriodicRiderEventKind.MagicalHealing&&x.SourceId.StartsWith("source.",StringComparison.Ordinal))) {
                var receipt=s.Receipts.SingleOrDefault(x=>x.Revision==cure.Revision);var command=receipt==null?null:CommandHistory.Read(receipt);
                Check(command!=null&&cure.Outcome==PeriodicRiderOutcome.HealingCure&&cure.Amount>0&&cure.RandomBefore==cure.RandomAfter&&cure.WordsConsumed==0
                    &&MagicalHealingCause(s,command,cure),"Bloodleech cure lost actual magical producer potential.");
            }
        }
        private static bool MagicalHealingCause(Snapshot s,Command command,PeriodicRiderEventRecord cure)
        {
            if(cure.SourceId=="source.mercy")return s.MercyHealing.Any(x=>x.ProducerCommandId==command.Id&&x.ProducerTargetId==cure.TargetId&&x.Revision==cure.Revision
                &&x.At==cure.At&&x.Requested==cure.Amount&&x.ActualGain==cure.HitPointGain&&x.Qualification.OwnerId==cure.ActorId);
            if(cure.SourceId!="source."+command.Kind||cure.ActorId!=command.Actor)return false;
            if(command.Kind==CommandKind.UseHealingRite)return s.HealingRites.Any(x=>x.CommandId==command.Id&&x.TargetId==cure.TargetId&&x.Revision==cure.Revision&&x.ActualGain==cure.HitPointGain&&x.Die+x.Modifier==cure.Amount);
            if(command.Kind==CommandKind.UseDivineInvocation)return s.SourceInvocation.Uses.Any(x=>x.CommandId==command.Id&&x.Revision==cure.Revision&&x.RequestedHealing==cure.Amount&&x.Recipients.Any(y=>y.TargetId==cure.TargetId&&y.ActualGain==cure.HitPointGain));
            if(command.Kind==CommandKind.UseLayOnHands)return s.SourceLayOnHands.Uses.Any(x=>x.CommandId==command.Id&&x.Revision==cure.Revision&&x.TargetId==cure.TargetId&&x.RequestedHealing==cure.Amount&&x.ActualGain==cure.HitPointGain);
            if(command.Kind==CommandKind.CastKnownSpell)return s.SourceBlessing.Uses.Any(x=>x.CommandId==command.Id&&x.Revision==cure.Revision&&x.TargetId==cure.TargetId&&x.RequestedHealing==cure.Amount&&x.ActualGain==cure.HitPointGain);
            if(command.Kind==CommandKind.AllocateMercifulSmiteHealing)return s.SourceSmite.Healing.Any(x=>x.CommandId==command.Id&&x.Revision==cure.Revision&&x.Choice.Allocations.Any(y=>y.TargetId==cure.TargetId&&y.Points==cure.Amount)&&x.Recipients.Any(y=>y.TargetId==cure.TargetId&&y.ActualGain==cure.HitPointGain));
            return false;
        }
    }
}
