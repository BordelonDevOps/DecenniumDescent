#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Source-owned fixed terrain. Neither its lifetime nor its Ground benefit
    /// follows the creator's position, consciousness or life state.</summary>
    internal static class SourceConsecrationRules
    {
        internal static bool Owns(Snapshot s,string actor,string feature)
            =>CampfireConsecrationProfile.IsSelected(s)&&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor
                &&x.FeatureId==feature&&CampfireGenesisProfile.ValidGrant(s,x));

        internal static bool PerceivesCenter(Snapshot s,string actor,int x,int y)
        {
            if(!CampfireConsecrationProfile.IsSelected(s)||!SharedDeclaredGeometry.SupportsAnchorAt(s,x,y)
                ||!s.Actors.Any(a=>a.Id==actor))return false;
            var view=TestOnlyClubAttackPolicy.ConditionsFor(s,actor).View();
            return !view.Unaware&&!view.BlocksSight&&(!ObservationRules.Enabled(s)
                ||ObservationGeometry.GeometricSight(s,actor,ObservationGeometry.Position(s,actor),
                    new ObservationPoint(new RuleQuantity(x),new RuleQuantity(y))));
        }

        internal static bool Contains(Snapshot s,SourceConsecrationZone zone,string actor)
        {
            if(!CampfireConsecrationProfile.IsSelected(s)||zone==null||!zone.Present(s.RuleClock)
                ||!s.Actors.Any(x=>x.Id==actor))return false;
            var point=ObservationGeometry.Position(s,actor);
            var centerX=new RuleQuantity(zone.X);var centerY=new RuleQuantity(zone.Y);
            var dx=point.X>=centerX?point.X-centerX:centerX-point.X;
            var dy=point.Y>=centerY?point.Y-centerY:centerY-point.Y;
            return dx<=new RuleQuantity(3)&&dy<=new RuleQuantity(3)
                &&(!ObservationRules.Enabled(s)||ObservationGeometry.LineOfEffectClearFromCell(s,zone.X,zone.Y,actor));
        }

        private static bool IsUndead(Snapshot s,string actor)
        {
            var creature=s.Creatures.SingleOrDefault(x=>x.ActorId==actor);
            if(creature!=null) {
                if(!creature.ClassificationKnown)
                    throw new InvalidOperationException("Source Consecration attacker classification is unknown.");
                return creature.Types.Contains("Undead");
            }
            // The four exact source builds are living humanoids. A generic ActorState
            // or a missing classification is never treated as evidence of that type.
            if(CampfireGenesisProfile.Character(s,actor)!=null)return false;
            throw new InvalidOperationException("Source Consecration attacker has no qualified type origin.");
        }

        internal static int AttackModifier(Snapshot s,string actor)
        {
            if(!CampfireConsecrationProfile.IsSelected(s))return 0;
            bool undead=IsUndead(s,actor);
            return undead&&s.SourceConsecration!=null&&s.SourceConsecration.Zones.Any(x=>Contains(s,x,actor))?-1:0;
        }

        internal static void RecordAttack(Snapshot s,string attackId,string actor,int totalModifier)
        {
            // Actual attack records already retain their source and final modifier.
            // Do not construct a Ferry-roster audit for this different source profile.
            _=AttackModifier(s,actor);
        }

        internal static void HealAfterRite(Snapshot s,Command c,HealingRiteRecord rite)
        {
            if(rite==null)throw new ArgumentNullException(nameof(rite));
            if(rite.ActualGain<=0||!Owns(s,c.Actor,ConsecrationProfile.Ground)||s.SourceConsecration==null)return;
            var creature=s.Creatures.SingleOrDefault(x=>x.ActorId==c.Target);
            if(creature!=null&&creature.LivingRecipient!=LivingRecipientQualification.Living)return;
            if(creature==null&&CampfireGenesisProfile.Character(s,c.Target)==null)
                throw new InvalidOperationException("Ground recipient has no qualified living source.");
            var zone=s.SourceConsecration.Zones.SingleOrDefault(x=>x.OwnerId==c.Actor&&Contains(s,x,c.Target));
            if(zone==null)return;
            ValidatePaidTrigger(s,c,rite);
            if(s.SourceConsecration.Healing.Count>=CampfireConsecrationProfile.MaxHealing
                ||s.SourceConsecration.Healing.Any(x=>x.RiteCommandId==c.Id))
                throw new InvalidOperationException("Source Ground healing history unavailable.");
            var before=s.Lives.Single(x=>x.ActorId==c.Target);
            long potential=TestOnlyClubAttackPolicy.ConditionsFor(s,c.Target).View().HealingPotential(1);
            var healed=PlaytestLife.Heal(ActorLifeRules.ReadForResolution(s,before),potential);
            var point=ObservationGeometry.Position(s,c.Target);
            var record=new SourceConsecratedGroundHealing(c.Id,zone.CommandId,s.Revision+1,s.RuleClock,c.Actor,c.Target,
                point.X,point.Y,before.Hp,potential,healed.Hp);
            TestOnlyClubAttackPolicy.ApplyLife(s,before,healed);
            s.SourceConsecration=s.SourceConsecration.WithHealing(s.SourceConsecration.Healing.Append(record));
        }

        private static void ValidatePaidTrigger(Snapshot s,Command c,HealingRiteRecord rite)
        {
            if(c.Kind!=CommandKind.UseHealingRite||c.ExpectedRevision!=s.Revision
                ||!s.HealingRites.Contains(rite)||rite.CommandId!=c.Id||rite.Revision!=s.Revision+1
                ||rite.ActorId!=c.Actor||rite.TargetId!=c.Target||rite.At!=s.RuleClock
                ||rite.SourceId!=ClericRpProfile.HealingRite||rite.SourceRevision!=SourceHealingClassRules.ClericSourceRevision(s)
                ||rite.RpPaid!=2||rite.ActualGain<=0||s.RandomState!=rite.RandomAfter
                ||s.ResonancePools.Single(x=>x.ActorId==c.Actor).Current!=rite.RpAfter
                ||!s.WorldIntervals.Single(x=>x.ActorId==c.Actor).ActionSpent
                ||s.Lives.Single(x=>x.ActorId==c.Target).Dead||s.Lives.Single(x=>x.ActorId==c.Target).Hp!=rite.HpAfter
                ||!Owns(s,c.Actor,ClericRpProfile.HealingRite)
                ||rite.Modifier!=Math.Max(1,CharacterRuleFacts.ForActor(s,c.Actor).AbilityModifier(CharacterAbility.Wisdom)))
                throw new ArgumentException("Source Ground requires its actual staged paid Rite producer.");
            var draw=DiceStream.Draw(rite.RandomBefore,8);
            if(draw.Value+1!=rite.Die||draw.NextState!=rite.RandomAfter||draw.WordsConsumed!=rite.WordsConsumed)
                throw new ArgumentException("Source Ground Rite draw differs from its paid trigger.");
        }

        internal static RuleTime? NextBoundary(Snapshot s)
            =>s.SourceConsecration?.Zones.Where(x=>x.End==ConsecrationEnd.Active).Select(x=>(RuleTime?)x.ExpiresAt).Min();

        internal static void Expire(Snapshot s)
        {
            if(s.SourceConsecration==null||!s.SourceConsecration.Zones.Any(x=>x.End==ConsecrationEnd.Active&&x.ExpiresAt<=s.RuleClock))return;
            s.SourceConsecration=s.SourceConsecration.WithZones(s.SourceConsecration.Zones.Select(x=>
                x.End==ConsecrationEnd.Active&&x.ExpiresAt<=s.RuleClock?x.Finish(ConsecrationEnd.Expiry,s.Revision+1,x.ExpiresAt):x));
        }
    }
}
#endif
