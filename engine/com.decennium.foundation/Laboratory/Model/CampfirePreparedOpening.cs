#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Entitlement only. The caller checks the actual weapon attack and combines
    /// positional benefits. This read never consults Hide or changes the opening.</summary>
    internal static class CampfirePreparedOpening
    {
        internal static bool Qualifies(Snapshot s,Command c)
        {
            if(c==null||!CampfireTacticalProfile.IsSelected(s)||!s.InventoryCombat||s.Encounter==null
                ||s.Encounter.CurrentActor!=c.Actor||c.ExpectedRevision!=s.Revision
                ||(c.Kind!=CommandKind.AttackMeleeWeapon&&c.Kind!=CommandKind.AttackRepeatingCrossbow
                    &&c.Kind!=CommandKind.SniperShot))return false;
            var approach=s.SourceApproach;
            var opening=approach?.Opening;
            if(opening?.Status!=SourceOpeningIntentStatus.Pending||approach.Entry==null
                ||approach.Phase!=CampfireApproachPhase.Combat||approach.Initiative?.CommandId!=opening.CommandId
                ||approach.Initiative.Revision!=opening.Revision||opening.Revision<=approach.BeginRevision
                ||opening.Intent.Id!=c.Id||opening.Intent.Actor!=c.Actor||opening.Intent.Kind!=c.Kind
                ||opening.Intent.Target==""||opening.Intent.Target!=c.Target)return false;

            // The validated declaration owns the target, weapon, handling choices
            // and attack. Only the current paid turn and revision can be rebound.
            var expected=new CampfireOpeningRequest(opening.Intent).Rebind(s.Revision,s.Encounter.CurrentTurnId);
            if(expected.Fingerprint!=c.Fingerprint)return false;
            var attacker=approach.Entry.Actors.Single(x=>x.ActorId==c.Actor);
            var defender=approach.Entry.Actors.Single(x=>x.ActorId==c.Target);
            if(attacker.FirstEndRevision!=0||attacker.FirstTurnOrdinal!=s.Encounter.TurnOrdinal
                ||!defender.Surprised||defender.FirstEndRevision!=0)return false;

            return Undisturbed(s,c,opening.Revision);
        }

        internal static bool Undisturbed(Snapshot s,Command c,long declared)
        {
            // History distinguishes returning to the same cell from never moving.
            // A forced Overwatch push does not create an ordinary tactical step.
            if(s.TacticalMoves.Any(m=>m.ResolvedRevision>declared&&m.Status==TacticalMoveStatus.Completed
                    &&(m.ActorId==c.Actor||m.ActorId==c.Target))
                ||s.OverwatchRiderChoices.Any(p=>p.ResolvedRevision>declared&&p.Choice==OverwatchRider.Push
                    &&p.MovedFeet>0&&(p.TargetId==c.Actor||p.TargetId==c.Target)))return false;

            // Native attack records include opportunity and Overwatch attacks.
            // A miss, a saved volley or a hostile damage tick disturbs the target.
            // Terrain fire is environmental. Non-damaging marks are not attacks.
            if(s.MeleeAttacks.Any(x=>x.Revision>declared&&x.TargetId==c.Target)
                ||s.RangedAttacks.Any(x=>x.Revision>declared&&x.TargetId==c.Target)
                ||s.SourceDivineSmite.Uses.Any(x=>x.Revision>declared&&x.TargetId==c.Target)
                ||s.SuppressionFireVolleys.Any(x=>x.Revision>declared&&x.Targets.Any(t=>t.TargetActorId==c.Target))
                ||s.PeriodicRiderEvents.Any(x=>x.Revision>declared&&x.TargetId==c.Target
                    &&x.Kind==PeriodicRiderEventKind.Tick&&x.Outcome==PeriodicRiderOutcome.Damage
                    &&CampfireSourceScenario.Party.Contains(x.ActorId)))return false;

            foreach(var receipt in s.Receipts.Where(x=>x.Revision>declared)){
                var prior=CommandHistory.Read(receipt);
                if(CampfireCoordinatedProfile.IsSelected(s)&&prior.Kind==CommandKind.UseRighteousChallenge&&prior.Target==c.Target)return false;
                if(prior.Actor!=c.Actor||prior.Kind==CommandKind.ResolveCampfireInitiativeTie
                    ||prior.Kind==CommandKind.SelectCombatStance||prior.Kind==CommandKind.SelectMercyBeneficiaries
                    ||prior.Kind==CommandKind.AdvanceClock)continue;
                // Declining an optional reaction spends neither action nor movement.
                if(prior.Kind==CommandKind.RespondInterpose&&prior.X==0)continue;
                if((prior.Kind==CommandKind.RespondOpportunityAttack||prior.Kind==CommandKind.RespondOverwatch
                    ||prior.Kind==CommandKind.RespondCommandStep||prior.Kind==CommandKind.RespondPress)
                    &&prior.Combat?.Choice==false)continue;
                return false;
            }
            return true;
        }
    }
}
#endif
