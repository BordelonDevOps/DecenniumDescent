#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Playable presentation host over the accepted source128 encounter. The
    /// native Simulation owns every actor, roll, resource, choice and saved fact. Enemy
    /// strategy chooses admitted commands; it never resolves or edits gameplay state.</summary>
    public sealed class CampfireSourceSession
    {
        private readonly TestOnlySharedWorldPolicy policy;
        private readonly Simulation simulation;
        private readonly Authority player=CampfireSourceScenario.PlayerAuthority();
        private readonly Authority enemies=CampfireSourceScenario.EnemyAuthority();
        private readonly object gate=new object();
        private readonly Dictionary<string,IReadOnlyList<Command>> cachedOptions=new Dictionary<string,IReadOnlyList<Command>>(StringComparer.Ordinal);
        private readonly Dictionary<string,IReadOnlyList<CampfireActionCard>> cachedCards=new Dictionary<string,IReadOnlyList<CampfireActionCard>>(StringComparer.Ordinal);
        private long optionsRevision=-1;

        public CampfireSourceSession(uint seed=1,byte[] saved=null,bool fireHazard=false,bool divineSmite=false)
        {
            // Existing callers and saved encounters retain their exact profile. The
            // scene opts into a successor only for a genuinely new encounter.
            var restored=saved==null?null:new SnapshotCodec().Decode(saved);
            bool withSmite=restored==null?divineSmite:CampfireDivineSmiteProfile.IsSelected(restored);
            bool withFire=restored==null?fireHazard:CampfireHazardProfile.IsSelected(restored);
            policy=withSmite?CampfireSourceScenario.CreateDivineSmitePolicy(seed)
                :withFire?CampfireSourceScenario.CreateHazardPolicy(seed):CampfireSourceScenario.CreateRepositionPolicy(seed);
            var initial=restored??policy.Initial();
            simulation=new Simulation(policy,initial,ExecutionProfile.Laboratory);
            if(saved==null) {
                var command=new Command("camp.scene.begin",CampfireSourceRosterContent.Paladin,initial.Revision,CommandKind.BeginFixedEncounter);
                var result=simulation.Execute(player,command);
                if(result.Outcome!=Outcome.Committed)throw new InvalidOperationException("Campfire entry: "+result.Code);
            }
        }

        public Snapshot Capture(){lock(gate)return simulation.Capture();}
        public byte[] Save(){lock(gate)return new SnapshotCodec().Encode(simulation.Capture());}
        public string BattleOutcome
        {
            get {
                lock(gate) {
                    var s=simulation.Capture();
                    if(TestOnlySharedWorldPolicy.PendingCalendarChoice(s))return "In progress";
                    return DescribeBattleState(
                        s.Lives.Where(x=>CampfireSourceScenario.Party.Contains(x.ActorId)),
                        s.Lives.Where(x=>CampfireSourceScenario.Enemies.Contains(x.ActorId)));
                }
            }
        }

        /// <summary>Pure presentation classification; never admits commands or closes an encounter.</summary>
        public static string DescribeBattleState(IEnumerable<ActorLifeRecord> party,IEnumerable<ActorLifeRecord> enemies)
        {
            if(party==null)throw new ArgumentNullException(nameof(party));
            if(enemies==null)throw new ArgumentNullException(nameof(enemies));
            var allies=party.ToArray();var foes=enemies.ToArray();
            bool partyDead=allies.Length>0&&allies.All(x=>x.Dead);
            bool enemiesDead=foes.Length>0&&foes.All(x=>x.Dead);
            if(partyDead&&enemiesDead)return "Both sides dead · encounter active";
            if(enemiesDead)return "All enemies dead · encounter active";
            if(partyDead)return "Party dead · encounter active";
            bool partyDown=allies.Length>0&&allies.All(x=>x.Hp==0);
            bool enemiesDown=foes.Length>0&&foes.All(x=>x.Hp==0);
            if(partyDown&&enemiesDown)return "Both sides downed · encounter active";
            if(partyDown)return "Party downed · encounter active";
            if(enemiesDown)return "Enemies downed · encounter active";
            return "In progress";
        }

        public IReadOnlyList<Command> Options(string actor)
        {
            lock(gate) {
                if(actor==null)return Array.Empty<Command>();
                Authority grant=CampfireSourceScenario.Party.Contains(actor)?player:enemies;
                if(!grant.Controls(actor))return Array.Empty<Command>();
                long revision=simulation.Capture().Revision;
                if(optionsRevision!=revision){cachedOptions.Clear();cachedCards.Clear();optionsRevision=revision;}
                if(cachedOptions.TryGetValue(actor,out var known))return known;
                bool read=simulation.TryReadCurrentV1((Snapshot s,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    using var scope=ConditionResolutionScope.EnterRead(context,s);
                    var available=new List<Command>();
                    var refusals=new Dictionary<CommandKind,string>();
                    foreach(var command in policy.DiscoverCommands(s,grant,actor)) {
                        var admission=assess(grant,command);
                        if(admission.Status==NativeAssessmentStatusV1.ProjectionUnavailable
                            ||admission.Status==NativeAssessmentStatusV1.VerificationUnavailable)
                            throw new InvalidOperationException("Campfire command assessment unavailable.");
                        if(admission.Status==NativeAssessmentStatusV1.Available)available.Add(command);
                        else if(admission.Constraint!=null&&!refusals.ContainsKey(command.Kind))
                            refusals.Add(command.Kind,admission.Constraint.NativeCode);
                    }
                    var commands=available.ToArray();
                    return new CampfireActionPresentationCatalog.Projection(commands,
                        CampfireActionPresentationCatalog.Build(s,actor,commands,refusals));
                },out CampfireActionPresentationCatalog.Projection result);
                if(!read)throw new InvalidOperationException("Campfire command projection unavailable.");
                var options=Array.AsReadOnly(result.Commands);cachedOptions.Add(actor,options);
                cachedCards.Add(actor,result.Cards);return options;
            }
        }

        public IReadOnlyList<CampfireActionCard> ActionCards(string actor)
        {
            lock(gate) {
                if(actor==null||!player.Controls(actor))return Array.Empty<CampfireActionCard>();
                Options(actor);
                return cachedCards.TryGetValue(actor,out var cards)?cards:Array.Empty<CampfireActionCard>();
            }
        }

        public CommandResult SubmitPlayer(Command command)
        {
            if(command==null)throw new ArgumentNullException(nameof(command));
            lock(gate) {
                if(!player.Controls(command.Actor)||!policy.SupportsCommand(command.Kind))
                    throw new ArgumentException("Command is outside the party controls.",nameof(command));
                return simulation.Execute(player,command);
            }
        }

        public CommandResult StepEnemy()
        {
            lock(gate) {
                // A presentation label cannot stop native calendar/life continuation.
                var s=simulation.Capture();string actor=DecisionActor(s);
                if(actor==null||!enemies.Controls(actor))return null;
                var command=Choose(s,actor,Options(actor));
                return command==null?null:simulation.Execute(enemies,command);
            }
        }

        public Command SuggestPlayer(string actor)
        {lock(gate)return player.Controls(actor)?Choose(simulation.Capture(),actor,Options(actor)):null;}

        private static string DecisionActor(Snapshot s)
        {
            var knockout=s.MeleeAttacks.SingleOrDefault(x=>x.Pending);
            if(knockout!=null)return knockout.AttackerId;
            var movement=TestOnlyClubAttackPolicy.PendingMove(s);
            if(movement!=null&&movement.ResponseIndex<movement.Reactors.Count)return movement.Reactors[movement.ResponseIndex];
            var press=TestOnlyClubAttackPolicy.CurrentPressOffer(s);if(press!=null)return press.ActorId;
            // Remaining mandatory source choices belong to a player character. The UI
            // must resolve them explicitly before any autonomous enemy command.
            if(TestOnlySharedWorldPolicy.PendingCalendarChoice(s))return null;
            return s.Encounter?.CurrentActor;
        }

        private static Command Choose(Snapshot s,string actor,IReadOnlyList<Command> options)
        {
            foreach(var kind in new[]{CommandKind.ResolveKnockout,CommandKind.RespondOpportunityAttack,CommandKind.RespondPress,
                CommandKind.SelectMercyBeneficiaries,CommandKind.ResolveMercifulSmite,CommandKind.AllocateMercifulSmiteHealing,
                CommandKind.RespondOverwatch,CommandKind.ResolveOverwatchRider,CommandKind.RespondCommandStep}) {
                var responses=options.Where(x=>x.Kind==kind);
                if(kind==CommandKind.RespondOpportunityAttack)responses=responses.OrderByDescending(x=>x.Combat?.Choice==true);
                var response=responses.FirstOrDefault();if(response!=null)return response;
            }
            var stance=options.FirstOrDefault(x=>x.Kind==CommandKind.SelectCombatStance&&x.Combat.Stance==(int)CombatStance.Aggressive);
            if(stance!=null)return stance;
            var stand=options.FirstOrDefault(x=>x.Kind==CommandKind.StandFromProne);if(stand!=null)return stand;
            foreach(var kind in new[]{CommandKind.AttackCreatureFeature,CommandKind.AttackMeleeWeapon,CommandKind.AttackRepeatingCrossbow}) {
                var attack=options.Where(x=>x.Kind==kind&&(x.Combat==null||x.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome))
                    .OrderBy(x=>s.Lives.Single(l=>l.ActorId==x.Target).Hp==0)
                    .ThenBy(x=>s.Lives.Single(l=>l.ActorId==x.Target).Hp).ThenBy(x=>x.Target,StringComparer.Ordinal).FirstOrDefault();
                if(attack!=null)return attack;
            }
            var body=s.Actors.Single(x=>x.Id==actor);
            var targets=s.Actors.Where(x=>!SoldierTacticalFeatures.IsAlly(s,actor,x.Id)
                &&s.Lives.Any(l=>l.ActorId==x.Id&&!l.Dead&&l.Hp>0)).ToArray();
            long Distance(int x,int y)=>targets.Length==0?0:targets.Min(t=>WorldSpatialQueries.DistanceInCells(x,y,t.X,t.Y));
            long TieDistance(int x,int y)=>targets.Length==0?0:targets.Min(t=>Math.Abs((long)x-t.X)+Math.Abs((long)y-t.Y));
            var move=options.Where(x=>x.Kind==CommandKind.TacticalStep&&(Distance(x.X,x.Y)<Distance(body.X,body.Y)
                ||Distance(x.X,x.Y)==Distance(body.X,body.Y)&&TieDistance(x.X,x.Y)<TieDistance(body.X,body.Y)))
                .OrderBy(x=>Distance(x.X,x.Y)).ThenBy(x=>TieDistance(x.X,x.Y)).ThenBy(x=>x.X).ThenBy(x=>x.Y).FirstOrDefault();
            return move??options.FirstOrDefault(x=>x.Kind==CommandKind.EndRegularTurn);
        }
    }
}
#endif
