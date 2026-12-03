#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Finite, fully exposed solo combat host. Selection is presentation state.
    /// All choices use the existing owning native assessment and command transaction.</summary>
    public sealed class CampfireAmbushSession
    {
        private readonly TestOnlySharedWorldPolicy policy;
        private readonly Simulation simulation;
        private readonly Authority player = CampfireAmbushScenario.PlayerAuthority();
        private readonly Authority enemies = CampfireAmbushScenario.EnemyAuthority();
        public CampfireAmbushSession(uint seed = 1, byte[] saved = null)
        {
            policy = CampfireAmbushScenario.CreatePolicy(seed);
            var initial = saved == null ? policy.Initial() : new SnapshotCodec().Decode(saved);
            if (saved != null) ValidateReceiptRoles(initial);
            simulation = new Simulation(policy, initial, ExecutionProfile.Laboratory);
            if (saved == null)
            {
                var result = simulation.Execute(player, new Command("camp.begin", CampfireAmbushScenario.Party[0], 0, CommandKind.BeginFixedEncounter));
                if (result.Outcome != Outcome.Committed) throw new InvalidOperationException("Camp entry: " + result.Code);
            }
        }
        public Snapshot Capture() => simulation.Capture();
        public byte[] Save() => new SnapshotCodec().Encode(simulation.Capture());
        private static bool PlayerCommand(CommandKind kind)
            => kind==CommandKind.SelectCombatStance||kind==CommandKind.TacticalStep||kind==CommandKind.AttackClub
                ||kind==CommandKind.EndRegularTurn||kind==CommandKind.ResolveKnockout
                ||kind==CommandKind.RespondOpportunityAttack||kind==CommandKind.RespondPress;
        private void ValidateReceiptRoles(Snapshot saved)
        {
            foreach(var receipt in saved.Receipts)
            {
                var command=CommandHistory.Read(receipt);
                var grant=receipt.Principal==player.Principal?player:receipt.Principal==enemies.Principal?enemies:null;
                bool opening=receipt.Revision==1&&command.Id=="camp.begin"&&command.Kind==CommandKind.BeginFixedEncounter
                    &&command.Actor==CampfireAmbushScenario.Party[0]&&receipt.Principal==player.Principal;
                if(grant==null||!grant.Controls(command.Actor)||(!opening&&!PlayerCommand(command.Kind)))
                    throw new ArgumentException("Camp save contains an invalid controller receipt.");
            }
        }
        public string BattleOutcome
        {
            get
            {
                var s = simulation.Capture();
                if (TestOnlySharedWorldPolicy.PendingCalendarChoice(s)) return "In progress";
                if (CampfireAmbushScenario.Enemies.All(id => s.Lives.Single(x => x.ActorId == id).Dead)) return "Victory";
                if (CampfireAmbushScenario.Party.All(id => s.Lives.Single(x => x.ActorId == id).Dead)) return "Defeat";
                return "In progress";
            }
        }
        public IReadOnlyList<Command> Options(string actor)
        {
            Authority grant = CampfireAmbushScenario.Party.Contains(actor) ? player : enemies;
            if (!grant.Controls(actor)) return Array.Empty<Command>();
            bool read = simulation.TryReadCurrentV1((Snapshot s, NativeReadContextV1 context,
                Func<Authority, Command, NativeCommandAssessmentV1> assess) =>
            {
                using var scope = ConditionResolutionScope.EnterRead(context, s);
                var available = new List<Command>();
                foreach (var command in Candidates(s, actor))
                {
                    var assessment = assess(grant, command);
                    if (assessment.Status == NativeAssessmentStatusV1.ProjectionUnavailable
                        || assessment.Status == NativeAssessmentStatusV1.VerificationUnavailable)
                        throw new InvalidOperationException("Camp command assessment unavailable.");
                    if (assessment.Status == NativeAssessmentStatusV1.Available) available.Add(command);
                }
                return available.ToArray();
            }, out Command[] result);
            if (!read) throw new InvalidOperationException("Camp command projection unavailable.");
            return Array.AsReadOnly(result);
        }
        public CommandResult SubmitPlayer(Command command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            if (!PlayerCommand(command.Kind)) throw new ArgumentException("Command is outside the camp combat controls.",nameof(command));
            return simulation.Execute(player, command);
        }
        public CommandResult StepEnemy()
        {
            var s = Capture();
            foreach (string actor in CampfireAmbushScenario.Enemies)
            {
                var command = Choose(s, actor, Options(actor));
                if (command != null) return simulation.Execute(enemies, command);
            }
            return null;
        }
        // Test driver and deterministic enemy strategy share selection, never resolution.
        public Command SuggestPlayer(string actor) => Choose(Capture(), actor, Options(actor));
        private static Command Choose(Snapshot s, string actor, IReadOnlyList<Command> options)
        {
            foreach (var kind in new[] { CommandKind.ResolveKnockout, CommandKind.RespondOpportunityAttack, CommandKind.RespondPress,
                CommandKind.SelectCombatStance, CommandKind.AttackClub })
            {
                var preferred = options.Where(c => c.Kind == kind)
                    .OrderByDescending(c => c.Combat?.Choice == true).ThenBy(c => c.Target, StringComparer.Ordinal).FirstOrDefault();
                if (preferred != null) return preferred;
            }
            var body = s.Actors.Single(x => x.Id == actor);
            var targets = s.Actors.Where(x => !SoldierTacticalFeatures.IsAlly(s,actor,x.Id)
                && !s.Lives.Single(l=>l.ActorId==x.Id).Dead).ToArray();
            long Distance(int x, int y) => targets.Length == 0 ? 0 : targets.Min(t => WorldSpatialQueries.DistanceInCells(x,y,t.X,t.Y));
            var move = options.Where(c=>c.Kind==CommandKind.TacticalStep && Distance(c.X,c.Y)<Distance(body.X,body.Y))
                .OrderBy(c=>Distance(c.X,c.Y)).ThenBy(c=>c.X).ThenBy(c=>c.Y).FirstOrDefault();
            return move ?? options.FirstOrDefault(c=>c.Kind==CommandKind.EndRegularTurn);
        }
        private static IEnumerable<Command> Candidates(Snapshot s, string actor)
        {
            if (s.Encounter == null) yield break;
            string turn = s.Encounter.CurrentTurnId; int index = 0;
            Command Make(CommandKind kind,string target="",int x=0,int y=0,CombatRequest combat=null)
                =>new Command("camp.option."+s.Revision+"."+actor+"."+(index++),actor,s.Revision,kind,target,x,y,combat:combat);
            var pending = s.MeleeAttacks.SingleOrDefault(a=>a.Pending);
            if (pending != null)
            {
                yield return Make(CommandKind.ResolveKnockout,pending.Id,combat:new CombatRequest(turn,knockout:AttackKnockoutMode.OrdinaryOutcome));
                yield break;
            }
            var movement = TestOnlyClubAttackPolicy.PendingMove(s);
            if (movement != null)
            {
                var club = s.Clubs.SingleOrDefault(c=>c.HeldBy==actor);
                yield return Make(CommandKind.RespondOpportunityAttack,movement.Id,combat:new CombatRequest(turn));
                if (club != null) yield return Make(CommandKind.RespondOpportunityAttack,movement.Id,combat:new CombatRequest(turn,club.Id,choice:true));
                yield break;
            }
            var press = TestOnlyClubAttackPolicy.CurrentPressOffer(s);
            if (press != null)
            {
                yield return Make(CommandKind.RespondPress,press.Id,combat:new CombatRequest(turn,choice:false));
                yield return Make(CommandKind.RespondPress,press.Id,combat:new CombatRequest(turn,choice:true));
                yield break;
            }
            if (actor != s.Encounter.CurrentActor) yield break;
            foreach (CombatStance stance in Enum.GetValues(typeof(CombatStance)))
                yield return Make(CommandKind.SelectCombatStance,combat:new CombatRequest(turn,stance:(int)stance));
            yield return Make(CommandKind.EndRegularTurn,turn);
            var body = s.Actors.Single(a=>a.Id==actor);
            for (int x=-1;x<=1;x++) for(int y=-1;y<=1;y++) if(x!=0||y!=0)
                yield return Make(CommandKind.TacticalStep,turn,body.X+x,body.Y+y);
            var weapon = s.Clubs.SingleOrDefault(c=>c.HeldBy==actor);
            if (weapon != null) foreach(var target in s.Actors.Where(t=>!SoldierTacticalFeatures.IsAlly(s,actor,t.Id)))
                yield return Make(CommandKind.AttackClub,target.Id,combat:new CombatRequest(turn,weapon.Id));
        }
    }
}
#endif
