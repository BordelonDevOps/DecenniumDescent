#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Schema26 TEST_ONLY execution of the first source-bound movement-triggered Base
    /// Overwatch lane. It uses the shared tactical Reaction, ranged attack, ammunition, life,
    /// calendar and periodic-rider records. Geometry remains restricted to the authored cardinal lane.</summary>
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private enum PostStepChoiceKind { None, Press, Overwatch, HuntingTrap, Ready }

        private sealed class OverwatchShotFacts
        {
            public OverwatchDesignationRecord Zone;
            public RepeatingCrossbowRecord Weapon;
            public AmmunitionLotRecord Ammunition;
            public CharacterRuleFacts Attacker;
            public ActorState Shooter;
            public ActorState Target;
            public ActorLifeRecord TargetLife;
            public RangedAttackResolution Attack;
            public RangedAttackRequest Request;
        }

        private static string OverwatchIdentity(string input)
        {
            using(var sha=SHA256.Create())return "overwatch."+string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(input)).Take(16)
                .Select(b=>b.ToString("x2",CultureInfo.InvariantCulture)));
        }

        private static OverwatchOfferRecord PendingOverwatchOffer(Snapshot s)
            =>s.OverwatchOffers.SingleOrDefault(x=>x.Status==OverwatchOfferStatus.Pending);

        public static bool AutomaticPushStrengthSaveFailure(Snapshot s,string targetId)
            =>TestOnlyClubAttackPolicy.ConditionsFor(s,targetId).View().AutomaticStrengthDexterityFailure;

        private static PostStepChoiceKind NextPostStepChoice(Snapshot s)
        {
            var events=new System.Collections.Generic.List<(long Created,long Source,string Id,PostStepChoiceKind Kind)>();
            var press=TestOnlyClubAttackPolicy.CurrentPressOffer(s);if(press!=null)
                events.Add((press.CreatedRevision,press.ArmedRevision,press.Id,PostStepChoiceKind.Press));
            var ow=PendingOverwatchOffer(s);if(ow!=null)
                events.Add((ow.CreatedRevision,ow.SourceAppliedRevision,ow.Id,PostStepChoiceKind.Overwatch));
            var trap=PendingHuntingTrapTrigger(s);if(trap!=null)
                events.Add((trap.CreatedRevision,trap.SourceAppliedRevision,trap.Id,PostStepChoiceKind.HuntingTrap));
            var ready=PendingReadyOccurrence(s);if(ready!=null)
                events.Add((ready.CreatedRevision,ready.SourceAppliedRevision,ready.Id,PostStepChoiceKind.Ready));
            return events.OrderBy(x=>x.Created).ThenBy(x=>x.Source).ThenBy(x=>x.Id,StringComparer.Ordinal)
                .Select(x=>x.Kind).FirstOrDefault();
        }

        internal static bool EarlierPostStepChoiceThanPress(Snapshot s)
        {
            var next=NextPostStepChoice(s);
            return next!=PostStepChoiceKind.None&&next!=PostStepChoiceKind.Press;
        }
        internal static bool NextPostStepAllowsPressFollow(Snapshot s)
        {
            var next=NextPostStepChoice(s);
            return next==PostStepChoiceKind.None||next==PostStepChoiceKind.Press;
        }

        private static bool AttackingFromActiveOverwatchZone(Snapshot s,string actor,string target)
            =>CampfireOverwatchProfile.IsSelected(s)?SourceOverwatchAttackTriggerUnavailable(s,actor,target)
                :s.SchemaVersion>=Snapshot.OverwatchExecutionSchema&&s.OverwatchDesignations.Any(z=>z.Status==OverwatchDesignationStatus.Active
                &&z.OwnerId!=actor&&z.OwnerId==target&&CurrentOverwatchInterval(s,z.OwnerId)?.LastRegularStart==z.LastRegularStart
                &&z.Contains(s.Actors.Single(a=>a.Id==actor).X,s.Actors.Single(a=>a.Id==actor).Y));

        private string QueueCompletedMovementOverwatch(Snapshot s)
        => QueueCompletedMovementOverwatchFailureV1(s)?.Code;

        private NativeResolutionFailureV1 QueueCompletedMovementOverwatchFailureV1(Snapshot s)
        {
            bool source=CampfireOverwatchProfile.IsSelected(s)&&sourceCampfireOverwatch;
            if(!readyActionEnabled&&(s.SchemaVersion<Snapshot.OverwatchExecutionSchema||!source&&overwatchExecution==null))return null;
            var completed=s.TacticalMoves.Where(x=>x.Status==TacticalMoveStatus.Completed&&x.ResolvedRevision==s.Revision+1)
                .OrderBy(x=>x.ResolvedRevision).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
            foreach(var move in completed) {
                foreach(var zone in s.OverwatchDesignations.Where(x=>(source||overwatchExecution!=null)&&s.SchemaVersion>=Snapshot.OverwatchExecutionSchema
                    &&x.Status==OverwatchDesignationStatus.Active&&x.OwnerId!=move.ActorId
                    &&CurrentOverwatchInterval(s,x.OwnerId)?.LastRegularStart==x.LastRegularStart)
                    .OrderBy(x=>x.CreatedRevision).ThenBy(x=>x.Id,StringComparer.Ordinal)) {
                    bool horizontal=move.ToY==zone.Y0+1&&move.ToX>=zone.X0&&move.ToX<=zone.X0+2;
                    bool vertical=move.ToX==zone.X0+1&&move.ToY>=zone.Y0&&move.ToY<=zone.Y0+2;
                    if(!(CampfireApproachProfile.IsSelected(s)?SourceApproachSpatial.Contains(s,zone,move.ActorId):zone.Contains(move.ToX,move.ToY))
                        ||(source?!SourceOverwatchShotSubject(s,zone.OwnerId,move.ActorId)
                        :move.ActorId!=rangedCombat?.TargetId||!horizontal&&!vertical))continue;
                    if(!source&&!overwatchExecution.TargetVisible||!TestOnlyClubAttackPolicy.CanSee(s,zone.OwnerId,move.ActorId))continue;
                    if(source?CurrentOverwatchInterval(s,zone.OwnerId)?.ShotStatus!=OverwatchShotStatus.Available
                        ||s.OverwatchOffers.Any(x=>x.DesignationId==zone.Id&&(x.MoveId==move.Id||x.Status==OverwatchOfferStatus.Pending))
                        :s.OverwatchOffers.Any(x=>x.DesignationId==zone.Id))continue; // Invalidated occurrences do not forfeit a future event.
                    if(s.OverwatchOffers.Length>=OverwatchExecutionValidation.MaxOffers)return NativeResolutionFailureV1.AtOrigin("OverwatchHistoryCapacityReached","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",87);
                    string id=OverwatchIdentity("offer|"+move.Id+"|"+zone.Id);
                    s.OverwatchOffers=s.OverwatchOffers.Concat(new[]{new OverwatchOfferRecord(id,move.Id,zone.OwnerId,move.ActorId,
                        zone.Id,s.Revision+1,zone.CreatedRevision)}).ToArray();
                    if(source)NormalizePendingOverwatchOffers(s);
                }
            }
            NativeResolutionFailureV1 readyError=QueueCompletedReadyOccurrencesFailureV1(s);if(readyError!=null)return readyError;
            NormalizePendingOverwatchOffers(s);
            NormalizePendingReadyOccurrences(s);
            return null;
        }

        private void NormalizePendingOverwatchOffers(Snapshot s)
        {
            foreach(var offer in s.OverwatchOffers.Where(x=>x.Status==OverwatchOfferStatus.Pending).ToArray())
                if(!TryBuildOverwatchShot(s,offer,out _))
                    s.OverwatchOffers=s.OverwatchOffers.Select(x=>x.Id==offer.Id?x.Resolve(OverwatchOfferStatus.Invalidated,s.Revision+1):x).ToArray();
        }

        private bool TryBuildOverwatchShot(Snapshot s,OverwatchOfferRecord offer,out OverwatchShotFacts facts)
        {
            facts=null;bool source=CampfireOverwatchProfile.IsSelected(s)&&sourceCampfireOverwatch;
            if(!source&&(overwatchExecution==null||rangedCombat==null)||s.SchemaVersion<Snapshot.OverwatchExecutionSchema||!s.InventoryCombat||s.Encounter==null
                ||!s.WorldSchedule.Order.Contains(offer.OwnerId)||!s.WorldSchedule.Order.Contains(offer.TargetId)
                ||(source?!SourceOverwatchShotSubject(s,offer.OwnerId,offer.TargetId):offer.OwnerId!=rangedCombat.ShooterId||offer.TargetId!=rangedCombat.TargetId))return false;
            var zone=s.OverwatchDesignations.SingleOrDefault(x=>x.Id==offer.DesignationId&&x.OwnerId==offer.OwnerId
                &&x.CreatedRevision==offer.SourceAppliedRevision&&x.Status==OverwatchDesignationStatus.Active
                &&CurrentOverwatchInterval(s,offer.OwnerId)?.LastRegularStart==x.LastRegularStart);
            if(zone==null)return false;
            // The source interval is the designation's regular-start ordinal, not its application revision.
            var entitlement=s.OverwatchIntervals.SingleOrDefault(x=>x.ActorId==offer.OwnerId&&x.LastRegularStart==zone.LastRegularStart);
            if(entitlement==null||entitlement.ShotStatus!=OverwatchShotStatus.Available
                ||!source&&s.OverwatchOffers.Any(x=>x.Id!=offer.Id&&x.DesignationId==zone.Id))return false;
            var shooter=s.Actors.Single(x=>x.Id==offer.OwnerId);var target=s.Actors.Single(x=>x.Id==offer.TargetId);
            bool horizontal=target.Y==zone.Y0+1&&target.X>=zone.X0&&target.X<=zone.X0+2&&shooter.Y==target.Y;
            bool vertical=target.X==zone.X0+1&&target.Y>=zone.Y0&&target.Y<=zone.Y0+2&&shooter.X==target.X;
            if(!SourceApproachSpatial.Contains(s,zone,offer.TargetId)||!source&&!horizontal&&!vertical)return false;
            var tactical=s.TacticalActors.SingleOrDefault(x=>x.ActorId==offer.OwnerId);
            var world=Interval(s,offer.OwnerId);
            var weapon=source?SourceOverwatchWeapon(s,offer.OwnerId):s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==RepeatingCrossbowFixture.WeaponId);
            var targetLife=s.Lives.SingleOrDefault(x=>x.ActorId==offer.TargetId);
            if(tactical==null||!tactical.ReactionAvailable||!world.ReactionAvailable||!Permissions(s,offer.OwnerId).Reaction
                ||source&&TestOnlyClubAttackPolicy.ActiveStance(s,offer.OwnerId)?.Kind==CombatStance.Focused
                ||!ActorLifeRules.CanAct(s,offer.OwnerId)||TestOnlyClubAttackPolicy.PhysicalAttackFailure(s,offer.OwnerId)!=null
                ||(source?!CampfireOverwatchProfile.Owns(s,offer.OwnerId):!s.CharacterFeatureGrants.Any(x=>x.ActorId==offer.OwnerId&&x.FeatureId==CharacterFeatureIds.Overwatch))
                ||weapon==null||weapon.HeldBy!=offer.OwnerId||weapon.CustodianId!=offer.OwnerId||weapon.LoadedBoltLots.Count==0
                ||(source?RepeatingCrossbowAttackHands(s,offer.OwnerId,weapon):AvailableHands(s,offer.OwnerId)+weapon.GripHands)<2||targetLife==null||targetLife.Dead
                ||(source?!SourceOverwatchShotCapacity(s,offer.OwnerId,offer.TargetId)
                    :s.RangedAttacks.Length>=128||s.SchemaVersion>=Snapshot.SoldierTacticalTechniquesSchema&&s.TacticalAttackAudits.Length>=SoldierTacticalFeatureValidation.MaxAttackAudits
                    ||s.OverwatchRiderChoices.Length>=OverwatchExecutionValidation.MaxRiderChoices
                    ||!TestOnlyClubAttackPolicy.DamageConditionCapacity(s,offer.TargetId)))return false;
            var ammunition=s.AmmunitionLots.SingleOrDefault(x=>x.Id==weapon.LoadedBoltLots[0]);
            var attacker=s.RangedCombatants.SingleOrDefault(x=>x.ActorId==offer.OwnerId);
            if(ammunition==null||attacker==null||ammunition.CustodianId!=offer.OwnerId
                ||source&&(ammunition.OwnerId!=offer.OwnerId||ammunition.Id!=CampfireOverwatchProfile.AmmoLotId
                    ||ammunition.ProfileId!=SoldierSniperShotRules.Standard))return false;
            if(ProjectileHitCapacity(s,ammunition.Id,offer.TargetId)!=null)return false;
            var attackerFacts=CharacterRuleFacts.ForActor(s,offer.OwnerId);
            var targetFacts=ActorNumericFacts.ForActor(s,offer.TargetId);
            long distance=SourceApproachSpatial.RequestDistanceFeet(s,shooter,target);
            if(distance>RepeatingCrossbowShotRules.MaximumRangeFeet||!source&&!overwatchExecution.TargetVisible
                ||!TestOnlyClubAttackPolicy.CanSee(s,offer.OwnerId,offer.TargetId)
                ||CampfireApproachProfile.IsSelected(s)&&(!ObservationRules.LocationKnown(s,offer.OwnerId,offer.TargetId)
                    ||!ObservationGeometry.LineOfEffectClear(s,offer.OwnerId,offer.TargetId)))return false;
            int targetDexterity=targetFacts.AbilityScore(CharacterAbility.Dexterity);
            int ac=EffectiveArmorClass(s,offer.TargetId,targetDexterity);
            bool closeHostile=s.WorldSchedule.Order.Where(id=>id!=offer.OwnerId&&!SoldierTacticalFeatures.IsAlly(s,offer.OwnerId,id)).Any(id=>{
                var other=s.Actors.Single(a=>a.Id==id);var otherLife=s.Lives.Single(l=>l.ActorId==id);
                bool incapacitated=otherLife.Dead||otherLife.Hp==0||TestOnlyClubAttackPolicy.ConditionsFor(s,id).View().Clauses.Incapacitated;
                return PlanarCombatGeometry.CloseHostileDisadvantage(SourceApproachSpatial.RequestDistanceFeet(s,shooter,other),true,incapacitated,TestOnlyClubAttackPolicy.CanSee(s,id,offer.OwnerId));
            });
            var incomingEffects=SoldierTacticalFeatures.ForAttack(s,offer.OwnerId,offer.TargetId);
            int flatAttack=checked((s.Lives.Single(x=>x.ActorId==offer.OwnerId).LinkedInjuries.Contains((int)Injury.OffensiveTrauma)?-1:0)
                -incomingEffects.CoveringFirePenalty+incomingEffects.TacticalAssessmentBonus
                +ExpeditionStrainRules.Current(s,offer.OwnerId).AttackModifier+ConsecrationRules.AttackModifier(s,offer.OwnerId)
                +(source?SourcePoisonRules.AttackPenalty(s,offer.OwnerId):0));
            bool attackerInvisibleKnown=!ObservationRules.Enabled(s)||ObservationRules.InvisibleRevealed(s,offer.TargetId,offer.OwnerId);
            bool targetInvisibleKnown=!ObservationRules.Enabled(s)||ObservationRules.InvisibleRevealed(s,offer.OwnerId,offer.TargetId);
            bool attackerUnseen=!TestOnlyClubAttackPolicy.CanSee(s,offer.TargetId,offer.OwnerId);
            bool attackerUnseenAdvantage=attackerUnseen&&!(ObservationRules.Enabled(s)&&attackerInvisibleKnown
                &&ObservationRules.InvisibleIsOnlySightBlocker(s,offer.TargetId,offer.OwnerId));
            var request=new RangedAttackRequest(distance,RepeatingCrossbowShotRules.NormalRangeFeet,RepeatingCrossbowShotRules.MaximumRangeFeet,ac,
                attackerFacts.AbilityModifier(CharacterAbility.Dexterity),attackerFacts.ProficiencyBonus,attacker.CrossbowProficient,flatAttack,
                source?CombatCover.None:overwatchExecution.TargetCover,source?(!ObservationRules.Enabled(s)||ObservationRules.LocationKnown(s,offer.OwnerId,offer.TargetId)):overwatchExecution.TargetLocationKnown,
                true,source?(!ObservationRules.Enabled(s)||ObservationGeometry.LineOfEffectClear(s,offer.OwnerId,offer.TargetId)):overwatchExecution.LineOfFireClear,
                attackerUnseen,closeHostile,
                TestOnlyClubAttackPolicy.CombatConditions(s,offer.OwnerId),TestOnlyClubAttackPolicy.CombatConditions(s,offer.TargetId),
                attackerInvisibleLocationKnown:attackerInvisibleKnown,targetInvisibleLocationKnown:targetInvisibleKnown,
                frightenedSourceVisible:source&&FrightenedRules.VisibleSource(s,offer.OwnerId),
                additionalDisadvantageSources:(incomingEffects.WarningShot?1:0)
                    +(TestOnlyClubAttackPolicy.DodgeEffective(s,offer.TargetId)&&TestOnlyClubAttackPolicy.CanSee(s,offer.TargetId,offer.OwnerId)?1:0),
                targetUnseenDisadvantage:false,attackerUnseenAdvantage:attackerUnseenAdvantage);
            if(!RangedAttackRules.CheckLegality(request).Legal)return false;
            // Source reads construct immutable facts only. The actual response owns the RNG draw.
            var attack=source?default(RangedAttackResolution):RangedAttackRules.Resolve(s.RandomState,request);
            facts=new OverwatchShotFacts{Zone=zone,Weapon=weapon,Ammunition=ammunition,Attacker=attackerFacts,Shooter=shooter,Target=target,
                TargetLife=targetLife,Attack=attack,Request=request};
            return true;
        }

        private string ResolveOverwatchResponse(Snapshot s,Command c)
        => ResolveOverwatchResponseFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveOverwatchResponseFailureV1(Snapshot s,Command c)
        {
            if(CampfireOverwatchProfile.IsSelected(s)) {var initial=SourceOverwatchCommandConstraintV1(s,c);if(initial!=null)return initial;}
            var offer=PendingOverwatchOffer(s);var request=c.Combat;
            if(offer==null)return NativeResolutionFailureV1.AtOrigin("NoPendingOverwatchChoice","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",179);
            if(NextPostStepChoice(s)!=PostStepChoiceKind.Overwatch)return NativeResolutionFailureV1.AtOrigin("EarlierPostStepChoicePending","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",180);
            if(request==null||c.Actor!=offer.OwnerId||c.Target!=offer.Id||request.TurnId!=s.Encounter.CurrentTurnId
                ||request.WeaponId!=""||request.Stance!=0||request.Knockout!=AttackKnockoutMode.OrdinaryOutcome
                ||request.PressInstruction!=PressHitInstruction.ArmOrReplace||c.X!=0||c.Y!=0)return NativeResolutionFailureV1.AtOrigin("InvalidOverwatchResponse","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",183);
            if(!TryBuildOverwatchShot(s,offer,out var facts)) {
                s.OverwatchOffers=s.OverwatchOffers.Select(x=>x.Id==offer.Id?x.Resolve(OverwatchOfferStatus.Invalidated,s.Revision+1):x).ToArray();
                return null;
            }
            if(!request.Choice) {
                s.OverwatchIntervals=s.OverwatchIntervals.Select(x=>x.ActorId==offer.OwnerId&&x.LastRegularStart==facts.Zone.LastRegularStart
                    ?x.WithStatus(OverwatchShotStatus.Forfeited):x).ToArray();
                s.OverwatchOffers=s.OverwatchOffers.Select(x=>x.Id==offer.Id?x.Resolve(OverwatchOfferStatus.Declined,s.Revision+1):x).ToArray();
                return null;
            }
            if(s.RangedAttacks.Length>=128||s.OverwatchRiderChoices.Length>=OverwatchExecutionValidation.MaxRiderChoices)return NativeResolutionFailureV1.AtOrigin("OverwatchHistoryCapacityReached","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",194);
            if(s.SchemaVersion>=Snapshot.SoldierTacticalTechniquesSchema&&s.TacticalAttackAudits.Length>=SoldierTacticalFeatureValidation.MaxAttackAudits)
                return NativeResolutionFailureV1.AtOrigin("TacticalAttackAuditCapacityReached","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",196);
            string attackId="ranged.ow."+N(s.Revision+1);
            RecordProjectileFiringEvidence(s,c);
            if(CampfireOverwatchProfile.IsSelected(s))SourcePoisonRules.ConsumeAttackPenalty(s,offer.OwnerId,attackId);
            s.TacticalActors=s.TacticalActors.Select(x=>x.ActorId==offer.OwnerId
                ?new ActorTacticalRecord(x.ActorId,x.LastRegularStart,false,x.MobileFeet,x.PressConsumed,x.DisengageTurn):x).ToArray();
            SetInterval(s,Interval(s,offer.OwnerId).WithReaction(false));
            NativeExecutionCaptureV1.Record(s,offer.OwnerId,NativeExecutionEventKindV1.Reaction,new RuleQuantity(1));
            s.OverwatchIntervals=s.OverwatchIntervals.Select(x=>x.ActorId==offer.OwnerId&&x.LastRegularStart==facts.Zone.LastRegularStart
                ?x.WithStatus(OverwatchShotStatus.Spent):x).ToArray();
            if(facts.Weapon.GripHands<2)s.RepeatingCrossbows=s.RepeatingCrossbows.Select(x=>x.Id==facts.Weapon.Id?x.WithGrip(2):x).ToArray();
            var magazine=facts.Weapon.LoadedBoltLots.ToArray();string ammunitionId=magazine[0];
            s.RepeatingCrossbows=s.RepeatingCrossbows.Select(x=>x.Id==facts.Weapon.Id?x.WithMagazine(magazine.Skip(1).ToArray()):x).ToArray();
            NativeResolutionFailureV1 captureFailure=SoldierTacticalFeatures.CaptureAndConsumeFailureV1(s,attackId,offer.OwnerId,offer.TargetId,"",out _);
            if(captureFailure!=null)return captureFailure.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
            uint before=s.RandomState;var shot=CampfireOverwatchProfile.IsSelected(s)?RangedAttackRules.Resolve(before,facts.Request):facts.Attack;uint next=shot.RandomStateAfter,effectStart=next;int[] dice=Array.Empty<int>();long diceWords=0,total=0,afterDefense=0;RolledDamage rolled=null;
            int ammoModifier=shot.Attack.Hit?ProjectileModifier(s,ammunitionId,offer.TargetId):0;
            int flatDamage=checked(ammoModifier+facts.Attacker.AbilityModifier(CharacterAbility.Dexterity)
                +(TestOnlyClubAttackPolicy.ActiveStance(s,offer.OwnerId)?.Kind==CombatStance.Aggressive?2:0));
            if(shot.Attack.Hit) {
                int count=shot.Critical?2:1;dice=new int[count];
                for(int i=0;i<count;i++){var die=DiceStream.Draw(next,8);dice[i]=die.Value+1;next=die.NextState;diceWords=checked(diceWords+die.WordsConsumed);}
                effectStart=next;
                total=Math.Max(0L,dice.Sum(x=>(long)x)+flatDamage);
                afterDefense=SharedTypedDamage.Resolve(s,attackId,offer.TargetId,"piercing",total).Effective;
                int con=checked(ActorNumericFacts.ForActor(s,offer.TargetId).AbilityModifier(CharacterAbility.Constitution)
                    +CharacterAdvancementRules.SaveProficiencyBonus(s,offer.TargetId,"CON")
                    +ExpeditionStrainRules.Current(s,offer.TargetId).SavingThrowModifier);
                rolled=AuraOfFaithRules.Damage(s,facts.TargetLife,CampfireOverwatchProfile.IsSelected(s)?attackId:c.Id,afterDefense,s.RuleClock,next,
                    constitutionSaveModifier:con,critical:shot.Critical,melee:false,knockout:KnockoutInstruction.OrdinaryOutcome);
                next=rolled.NextRandomState;
                TestOnlyClubAttackPolicy.ApplyLife(s,facts.TargetLife,rolled.Outcome.State);
            } else flatDamage=0;
            // New provenance separates damage dice from life-effect draws. Preserve the
            // historical profile's recorded seed exactly for supported saves and replay.
            long effectsWords=rolled?.WordsConsumed??0;uint effectsSeed=SoldierSniperContent.IsEnabled(s)?effectStart:shot.RandomStateAfter;
            int dex=shot.Attack.Hit?facts.Attacker.AbilityModifier(CharacterAbility.Dexterity):0;
            var amendment=SoldierSniperContent.IsEnabled(s)?new RangedDamageAmendment("overwatch",8,dex,ammoModifier,
                flatDamage-dex-ammoModifier,false,0,total):null;
            var damage=new RangedDamageRoll(dice,flatDamage,total,afterDefense,diceWords,effectsSeed,next,effectsWords,
                rolled?.WoundRoll?.Natural??0,rolled?.InjuryD6??0,rolled?.StableD4??0,amendment);
            var attackRecord=new CombatAttackRoll(shot.Roll.First,shot.Roll.Second??0,shot.Roll.Natural,shot.AttackModifier,
                shot.EffectiveArmorClass,shot.Attack.Hit,shot.Critical,before,shot.Roll.NextRandomState,shot.Roll.WordsConsumed);
            var record=new RangedAttackRecord(attackId,s.Revision+1,s.Encounter.TurnOrdinal,offer.OwnerId,offer.TargetId,
                facts.Weapon.Id,ammunitionId,s.RuleClock,attackRecord,damage);
            s.RangedAttacks=s.RangedAttacks.Concat(new[]{record}).ToArray();s.RandomState=next;
            ConsecrationRules.RecordAttack(s,attackId,offer.OwnerId,attackRecord.Modifier);
            SettleSpellDamage(s,offer.TargetId,offer.OwnerId,c.Id,afterDefense);
            SettleProjectileHit(s,c,ammunitionId,offer.TargetId,attackId,shot.Attack.Hit);
            s.OverwatchOffers=s.OverwatchOffers.Select(x=>x.Id==offer.Id?x.Resolve(OverwatchOfferStatus.Accepted,s.Revision+1,attackId):x).ToArray();
            var targetLife=s.Lives.Single(x=>x.ActorId==offer.TargetId);
            if(shot.Attack.Hit&&!targetLife.Dead) {
                string choiceId=OverwatchIdentity("choice|"+offer.Id+"|"+attackId);
                s.OverwatchRiderChoices=s.OverwatchRiderChoices.Concat(new[]{new OverwatchRiderChoiceRecord(choiceId,offer.Id,attackId,
                    offer.OwnerId,offer.TargetId,s.Revision+1)}).ToArray();
            }
            return null;
        }

        private string ResolveOverwatchRiderChoice(Snapshot s,Command c)
        => ResolveOverwatchRiderChoiceFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveOverwatchRiderChoiceFailureV1(Snapshot s,Command c)
        {
            if(CampfireOverwatchProfile.IsSelected(s)) {var initial=SourceOverwatchCommandConstraintV1(s,c);if(initial!=null)return initial;}
            var pending=s.OverwatchRiderChoices.SingleOrDefault(x=>x.Status==OverwatchRiderChoiceStatus.Pending);
            if(pending==null)return NativeResolutionFailureV1.AtOrigin("NoPendingOverwatchRiderChoice","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",247);
            if(c.Kind!=CommandKind.ResolveOverwatchRider||c.Actor!=pending.OwnerId||c.Target!=pending.Id||c.X!=0||c.Y!=0
                ||c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null)return NativeResolutionFailureV1.AtOrigin("InvalidOverwatchRiderChoice","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",249);
            var target=s.Actors.Single(x=>x.Id==pending.TargetId);var owner=s.Actors.Single(x=>x.Id==pending.OwnerId);
            int expires=-1,natural=0,modifier=0,dc=0;long total=0,words=0;bool success=false;uint randomBefore=s.RandomState,randomAfter=s.RandomState;
            int fromX=target.X,fromY=target.Y,toX=fromX,toY=fromY,moved=0;
            switch(c.OverwatchRider) {
                case OverwatchRider.Snare:
                    expires=checked((int)NextStartSlot(s,pending.TargetId));
                    if(expires<=s.Encounter.TurnOrdinal)return NativeResolutionFailureV1.AtOrigin("OverwatchSnareExpiryUnavailable","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",256);
                    break;
                case OverwatchRider.Bleed:
                    if(periodicRider==null||s.PeriodicRiders.Length>=PeriodicRiderValidation.MaxRiders
                        ||s.PeriodicRiderEvents.Length>=PeriodicRiderValidation.MaxEvents)return NativeResolutionFailureV1.AtOrigin("PeriodicRiderCapacityReached","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",260);
                    ApplyOverwatchBleed(s,pending);
                    break;
                case OverwatchRider.Push:
                    var hazardFailure=SourceHazardPushConstraint(s,pending);if(hazardFailure!=null)return hazardFailure;
                    BreakSanctuaryForHostileSave(s,pending.OwnerId,c.Id);
                    if(TestOnlyClubAttackPolicy.ConditionsFor(s,pending.TargetId).View().Clauses.Has(ConditionClause.Staggered))return NativeResolutionFailureV1.AtOrigin("UnsupportedStaggeredPush","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",265);
                    if(!CampfireOverwatchProfile.IsSelected(s)&&owner.X!=target.X&&owner.Y!=target.Y)return NativeResolutionFailureV1.AtOrigin("UnsupportedOverwatchPushGeometry","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",266);
                    var direction=CampfireApproachProfile.IsSelected(s)?SourceApproachSpatial.DirectionAway(s,owner.Id,target.Id)
                        :(Math.Sign(target.X-owner.X),Math.Sign(target.Y-owner.Y));
                    int directionX=direction.Item1,directionY=direction.Item2;
                    if((directionX!=0||directionY!=0)
                        &&PendingHuntingTrapEntryBlocksMove(s,pending.TargetId,target.X+directionX,target.Y+directionY))
                        return NativeResolutionFailureV1.AtOrigin("UnsupportedPendingTrapDisplacement","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",270);
                    if((directionX!=0||directionY!=0)
                        &&HuntingTrapValidation.BlocksGridMove(s,pending.TargetId,target.X+directionX,target.Y+directionY))
                        return NativeResolutionFailureV1.AtOrigin("HuntingTrapTetherPreventsPush","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",273);
                    if(CampfireOverwatchProfile.IsSelected(s))ResolveSourceOverwatchPushSave(s,c,pending,out natural,out modifier,out dc,out total,out success,out randomBefore,out randomAfter,out words);
                    else {
                    var targetFacts=ActorNumericFacts.ForActor(s,pending.TargetId);
                    var ownerFacts=CharacterRuleFacts.ForActor(s,pending.OwnerId);
                    dc=checked(8+ownerFacts.ProficiencyBonus+ownerFacts.AbilityModifier(CharacterAbility.Constitution));
                    modifier=checked(targetFacts.AbilityModifier(CharacterAbility.Strength)
                        +CharacterAdvancementRules.SaveProficiencyBonus(s,pending.TargetId,"STR")
                        +overwatchExecution.AdditionalStrengthSaveModifier
                        +ExpeditionStrainRules.Current(s,pending.TargetId).SavingThrowModifier);
                    int basis=modifier;var aura=AuraOfFaithRules.Qualify(s,pending.TargetId);modifier=AuraOfFaithRules.Modifier(aura,basis);
                    uint saveBefore=s.RandomState;
                    bool automaticFailure=AutomaticPushStrengthSaveFailure(s,pending.TargetId);
                    if(automaticFailure) {success=false;}
                    else {
                        var save=PlaytestDice.RollD20(s.RandomState);natural=save.Natural;randomAfter=save.NextRandomState;words=save.WordsConsumed;
                        var result=PlaytestRolls.SavingThrow(natural,modifier,dc);total=result.Total;success=result.Success;s.RandomState=randomAfter;
                    }
                    AuraOfFaithRules.RecordSave(s,aura,AuraSaveConsumer.Push,c.Id,basis,dc,natural,automaticFailure,success,saveBefore,randomAfter,words);
                    }
                    if(!success) {
                        toX=target.X+directionX;toY=target.Y+directionY;
                        if(CampfireOverwatchProfile.IsSelected(s)?SourceOverwatchPushDestinationClear(s,target.Id,fromX,fromY,directionX,directionY)
                            :(directionX!=0||directionY!=0)&&SharedDeclaredGeometry.SupportsAnchorAt(s,toX,toY,ObservationRules.Enabled(s))
                            &&!s.Actors.Any(x=>x.Id!=target.Id&&x.X==toX&&x.Y==toY)) {
                            target.X=toX;target.Y=toY;moved=5;
                            // Source ordinary held equipment is carrier-relative; retain its actual custody/readiness.
                            if(CampfireOverwatchProfile.IsSelected(s)&&ObservationRules.Enabled(s))ObservationRules.Refresh(s,s.RuleClock,s.Revision+1);
                            CharacterAdvancementRules.MarkMoved(s,target.Id);
                            s.Clubs=s.Clubs.Select(x=>x.HeldBy==target.Id?new ClubInstance(x.Id,x.ProfileId,x.OwnerId,x.CustodianId,x.HeldBy,toX,toY):x).ToArray();
                            s.RepeatingCrossbows=s.RepeatingCrossbows.Select(x=>x.HeldBy==target.Id
                                ?new RepeatingCrossbowRecord(x.Id,x.ProfileId,x.OwnerId,x.CustodianId,x.HeldBy,x.GripHands,toX,toY,x.LoadedBoltLots.ToArray()):x).ToArray();
                        } else {toX=fromX;toY=fromY;}
                    }
                    break;
                default:return NativeResolutionFailureV1.AtOrigin("InvalidOverwatchRiderChoice","engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs",302);
            }
            var resolved=pending.Resolve(c.OverwatchRider,s.Revision+1,expires,natural,modifier,dc,total,success,randomBefore,randomAfter,words,
                c.OverwatchRider==OverwatchRider.Push?fromX:0,c.OverwatchRider==OverwatchRider.Push?fromY:0,
                c.OverwatchRider==OverwatchRider.Push?toX:0,c.OverwatchRider==OverwatchRider.Push?toY:0,
                c.OverwatchRider==OverwatchRider.Push?moved:0);
            s.OverwatchRiderChoices=s.OverwatchRiderChoices.Select(x=>x.Id==pending.Id?resolved:x).ToArray();
            if(moved>0&&!CampfireHazardProfile.IsCell(fromX,fromY))SourceCampfireHazardRules.Apply(s,pending.TargetId,SourceCampfireHazardTrigger.ForcedMovement,pending.Id);
            return null;
        }

        private void ApplyOverwatchBleed(Snapshot s,OverwatchRiderChoiceRecord choice)
        {
            string eventId=EventIdentity("overwatch-bleed",choice.Id);uint random=s.RandomState;
            if(ImmuneToPeriodicFamily(s,choice.TargetId,PeriodicRiderFixture.FamilyId)) {
                AppendPeriodicEvent(s,new PeriodicRiderEventRecord(eventId,PeriodicRiderEventKind.Prevented,PeriodicRiderOutcome.Immune,
                    s.Revision+1,s.RuleClock,-1,choice.OwnerId,choice.TargetId,"",PeriodicRiderFixture.SourceId,true,0,0,0,0,0,0,random,random,0));return;
            }
            long marker=NextStartSlot(s,choice.TargetId);
            var prior=s.PeriodicRiders.SingleOrDefault(x=>x.Present&&x.OwnerId==choice.OwnerId&&x.TargetId==choice.TargetId
                &&x.SourceId==PeriodicRiderFixture.SourceId&&x.ProfileId==PeriodicRiderFixture.ProfileId);
            var character=CharacterRuleFacts.ForActor(s,choice.OwnerId);
            int dc=checked(8+character.ProficiencyBonus+character.AbilityModifier(CharacterAbility.Constitution));
            if(prior!=null) {
                s.PeriodicRiders=s.PeriodicRiders.Select(x=>x.Id==prior.Id?x.Refresh(marker):x).ToArray();
                AppendPeriodicEvent(s,new PeriodicRiderEventRecord(eventId,PeriodicRiderEventKind.Refreshed,PeriodicRiderOutcome.None,
                    s.Revision+1,s.RuleClock,-1,choice.OwnerId,choice.TargetId,prior.Id,PeriodicRiderFixture.SourceId,false,0,0,dc,0,0,0,random,random,0));
            } else {
                string riderId=OverwatchIdentity("bleed|"+choice.Id);
                s.PeriodicRiders=s.PeriodicRiders.Concat(new[]{new PeriodicRiderRecord(riderId,PeriodicRiderFixture.ProfileId,
                    PeriodicRiderFixture.FamilyId,choice.OwnerId,PeriodicRiderFixture.SourceId,choice.TargetId,eventId,"piercing",dc,
                    s.Revision+1,s.RuleClock,marker,1)}).ToArray();
                AppendPeriodicEvent(s,new PeriodicRiderEventRecord(eventId,PeriodicRiderEventKind.Applied,PeriodicRiderOutcome.None,
                    s.Revision+1,s.RuleClock,-1,choice.OwnerId,choice.TargetId,riderId,PeriodicRiderFixture.SourceId,false,0,0,dc,0,0,0,random,random,0));
            }
        }

        private static void ExpireOverwatchSnares(Snapshot s,string actor,int turnOrdinal,long revision)
        {
            s.OverwatchRiderChoices=s.OverwatchRiderChoices.Select(x=>x.Status==OverwatchRiderChoiceStatus.Resolved
                &&x.Choice==OverwatchRider.Snare&&x.TargetId==actor&&x.ExpiresAfterTurnOrdinal==turnOrdinal?x.Expire(revision):x).ToArray();
        }
    }
}
#endif
