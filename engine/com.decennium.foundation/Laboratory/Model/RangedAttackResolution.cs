#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;

namespace Decennium.Foundation.Laboratory
{
    public enum RangedAttackFailure
    {
        None,
        UnknownTargetLocation,
        BlockedLineOfFire,
        TotalCover,
        OutOfRange
    }

    /// <summary>Caller-supplied, already-authored facts for resolving one ranged attack roll.
    /// This query does not validate a weapon, hands, ammunition, Action/Reaction authority, creature
    /// state, or geometry; those remain with the command and spatial policies.</summary>
    public readonly struct RangedAttackRequest
    {
        public long DistanceFeet { get; }
        public long NormalRangeFeet { get; }
        public long MaximumRangeFeet { get; }
        public int TargetArmorClass { get; }
        public int DexterityModifier { get; }
        public int ProficiencyBonus { get; }
        public bool Proficient { get; }
        public int FlatAttackModifier { get; }
        public CombatCover TargetCover { get; }
        public bool TargetLocationKnown { get; }
        public bool TargetVisible { get; }
        public bool LineOfFireClear { get; }
        public bool AttackerUnseen { get; }
        public bool CloseHostileEligible { get; }
        public ConditionClauses AttackerConditions { get; }
        public ConditionClauses TargetConditions { get; }
        public int AttackerExhaustion { get; }
        public bool AttackerInvisibleLocationKnown { get; }
        public bool TargetInvisibleLocationKnown { get; }
        public bool TargetSeesInvisibleAttacker { get; }
        public bool AttackerSeesInvisibleTarget { get; }
        public bool FrightenedSourceVisible { get; }
        public int AdditionalAdvantageSources { get; }
        public int AdditionalDisadvantageSources { get; }
        public bool TargetUnseenDisadvantage { get; }
        public bool AttackerUnseenAdvantage { get; }

        public RangedAttackRequest(long distanceFeet,long normalRangeFeet,long maximumRangeFeet,int targetArmorClass,
            int dexterityModifier,int proficiencyBonus,bool proficient,int flatAttackModifier,CombatCover targetCover,
            bool targetLocationKnown,bool targetVisible,bool lineOfFireClear,bool attackerUnseen,bool closeHostileEligible,
            ConditionClauses attackerConditions,ConditionClauses targetConditions,int attackerExhaustion=0,
            bool attackerInvisibleLocationKnown=false,bool targetInvisibleLocationKnown=false,
            bool targetSeesInvisibleAttacker=false,bool attackerSeesInvisibleTarget=false,bool frightenedSourceVisible=false,
            int additionalAdvantageSources=0,int additionalDisadvantageSources=0,
            bool? targetUnseenDisadvantage=null,bool? attackerUnseenAdvantage=null)
        {
            DistanceFeet=distanceFeet;NormalRangeFeet=normalRangeFeet;MaximumRangeFeet=maximumRangeFeet;
            TargetArmorClass=targetArmorClass;DexterityModifier=dexterityModifier;ProficiencyBonus=proficiencyBonus;
            Proficient=proficient;FlatAttackModifier=flatAttackModifier;TargetCover=targetCover;
            TargetLocationKnown=targetLocationKnown;TargetVisible=targetVisible;LineOfFireClear=lineOfFireClear;
            AttackerUnseen=attackerUnseen;CloseHostileEligible=closeHostileEligible;
            AttackerConditions=attackerConditions;TargetConditions=targetConditions;AttackerExhaustion=attackerExhaustion;
            AttackerInvisibleLocationKnown=attackerInvisibleLocationKnown;TargetInvisibleLocationKnown=targetInvisibleLocationKnown;
            TargetSeesInvisibleAttacker=targetSeesInvisibleAttacker;AttackerSeesInvisibleTarget=attackerSeesInvisibleTarget;
            FrightenedSourceVisible=frightenedSourceVisible;AdditionalAdvantageSources=additionalAdvantageSources;
            AdditionalDisadvantageSources=additionalDisadvantageSources;
            TargetUnseenDisadvantage=targetUnseenDisadvantage??!targetVisible;
            AttackerUnseenAdvantage=attackerUnseenAdvantage??attackerUnseen;
        }
    }

    public sealed class RangedAttackResolution
    {
        public bool Legal=>Failure==RangedAttackFailure.None;
        public RangedAttackFailure Failure { get; }
        public bool RangeDisadvantage { get; }
        public int AttackModifier { get; }
        public int EffectiveArmorClass { get; }
        public D20Roll Roll { get; }
        public AttackRollResult Attack { get; }
        public bool Critical { get; }
        public uint RandomStateAfter { get; }

        internal RangedAttackResolution(RangedAttackFailure failure,uint initialState)
        {Failure=failure;RandomStateAfter=initialState;}
        internal RangedAttackResolution(bool rangeDisadvantage,int modifier,int armorClass,D20Roll roll,AttackRollResult attack,bool critical)
        {Failure=RangedAttackFailure.None;RangeDisadvantage=rangeDisadvantage;AttackModifier=modifier;EffectiveArmorClass=armorClass;
            Roll=roll;Attack=attack;Critical=critical;RandomStateAfter=roll.NextRandomState;}
    }

    public sealed class RangedAttackLegality
    {
        public bool Legal=>Failure==RangedAttackFailure.None;
        public RangedAttackFailure Failure { get; }
        internal RangedAttackLegality(RangedAttackFailure failure) { Failure=failure; }
    }

    /// <summary>Source-bound calculation for the ranged-attack roll only. Target selection, perception,
    /// line-of-fire facts, weapon legality, resource spending and hit damage are resolved by other layers.</summary>
    public static class RangedAttackRules
    {
        public static RangedAttackLegality CheckLegality(RangedAttackRequest request)
        {
            if(request.DistanceFeet<0||request.NormalRangeFeet<0||request.MaximumRangeFeet<request.NormalRangeFeet
                ||request.TargetArmorClass<0||request.ProficiencyBonus<0||request.AttackerExhaustion<0||request.AttackerExhaustion>6
                ||request.AdditionalAdvantageSources<0||request.AdditionalDisadvantageSources<0
                ||request.AttackerConditions==null||request.TargetConditions==null
                ||!Enum.IsDefined(typeof(CombatCover),request.TargetCover))throw new ArgumentException("Invalid ranged-attack facts.",nameof(request));

            if(!request.TargetLocationKnown)return new RangedAttackLegality(RangedAttackFailure.UnknownTargetLocation);
            if(!request.LineOfFireClear)return new RangedAttackLegality(RangedAttackFailure.BlockedLineOfFire);
            var cover=PlanarCombatGeometry.BestCover(new[]{request.TargetCover});
            if(!cover.DirectTargetLegal)return new RangedAttackLegality(RangedAttackFailure.TotalCover);
            var range=PlanarCombatGeometry.RangedRange(request.DistanceFeet,request.NormalRangeFeet,request.MaximumRangeFeet);
            if(!range.WithinMaximum)return new RangedAttackLegality(RangedAttackFailure.OutOfRange);
            return new RangedAttackLegality(RangedAttackFailure.None);
        }

        // Input is a legal request. Both prediction and resolution use these exact facts.
        internal readonly struct RollFacts
        {
            internal readonly int Modifier, ArmorClass;
            internal readonly bool RangeDisadvantage, Advantage, Disadvantage, CriticalIfHit;
            internal D20Selection Selection=>PlaytestDice.Selection(Advantage?1:0,Disadvantage?1:0);

            internal RollFacts(RangedAttackRequest request)
            {
                var cover=PlanarCombatGeometry.BestCover(new[]{request.TargetCover});
                RangeDisadvantage=PlanarCombatGeometry.RangedRange(request.DistanceFeet,request.NormalRangeFeet,request.MaximumRangeFeet).RangeDisadvantage;
                Modifier=checked(request.DexterityModifier+(request.Proficient?request.ProficiencyBonus:0)+request.FlatAttackModifier);
                ArmorClass=checked(request.TargetArmorClass+cover.DefenseBonus.GetValueOrDefault());
                var conditions=PlaytestConditions.Attack(request.AttackerConditions,request.TargetConditions,request.DistanceFeet,
                    ConditionAttackKind.Ranged,request.AttackerExhaustion,request.AttackerInvisibleLocationKnown,
                    request.TargetInvisibleLocationKnown,request.TargetSeesInvisibleAttacker,request.AttackerSeesInvisibleTarget,
                    request.FrightenedSourceVisible);
                Advantage=conditions.AdvantagePresent||request.AttackerUnseenAdvantage||request.AdditionalAdvantageSources>0;
                Disadvantage=conditions.DisadvantagePresent||request.TargetUnseenDisadvantage||RangeDisadvantage
                    ||request.CloseHostileEligible||request.AdditionalDisadvantageSources>0;
                CriticalIfHit=conditions.CriticalIfHit;
            }

            internal int HitBasisPoints()
                =>HitBasisPoints(Modifier,ArmorClass,Selection);

            internal static int HitBasisPoints(int modifier,int armorClass,D20Selection selection)
            {
                // Count natural faces using the actual auto-hit and auto-miss rules.
                // Advantage misses only if both dice miss. Disadvantage needs two hits.
                int hits=0;
                for(int natural=1;natural<=20;natural++)
                    if(PlaytestRolls.AttackRoll(natural,modifier,armorClass).Hit)hits++;
                switch(selection) {
                    case D20Selection.Advantage:return 10000-25*(20-hits)*(20-hits);
                    case D20Selection.Disadvantage:return 25*hits*hits;
                    default:return 500*hits;
                }
            }
        }

        /// <summary>Exact hit probability in ten-thousandths for caller-supplied facts.
        /// Illegal requests have no forecast. This never examines or advances the dice stream.</summary>
        public static int? HitBasisPoints(RangedAttackRequest request)
            =>CheckLegality(request).Legal?new RollFacts(request).HitBasisPoints():(int?)null;

        public static RangedAttackResolution Resolve(uint initialRandomState,RangedAttackRequest request)
        {
            var legality=CheckLegality(request);
            if(!legality.Legal)return new RangedAttackResolution(legality.Failure,initialRandomState);
            var facts=new RollFacts(request);
            var roll=PlaytestDice.RollD20(initialRandomState,facts.Advantage?1:0,facts.Disadvantage?1:0);
            var attack=PlaytestRolls.AttackRoll(roll.Natural,facts.Modifier,facts.ArmorClass);
            return new RangedAttackResolution(facts.RangeDisadvantage,facts.Modifier,facts.ArmorClass,roll,attack,
                attack.Hit&&(attack.Critical||facts.CriticalIfHit));
        }
    }
}
#endif
