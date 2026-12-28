#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void CheckCampfireChantPersistence()
        {
            const uint seed=210;
            const string soldier=CampfireSourceRosterContent.Soldier, cleric=CampfireSourceRosterContent.Cleric;
            var codec=new SnapshotCodec();
            var prior=new CampfireSourceSession(seed:seed,continuation:true);
            var priorBytes=prior.Save();
            Snapshot earlier=prior.Capture();
            Require(earlier.SourceChant==null&&!CampfireChantProfile.IsSelected(earlier),
                "Earlier continuation gained Chant.");
            earlier.SourceChant=new SourceChantState();
            Throws<ArgumentException>(()=>Validation.Snapshot(earlier));
            var restored=new CampfireSourceSession(seed:seed,saved:priorBytes,chant:true,fullReplay:true);
            Require(restored.Capture().SourceChant==null&&priorBytes.SequenceEqual(restored.Save()),
                "Loading a prior journal silently promoted it.");
            var forged=new Command("prior.chant",cleric,earlier.Revision,CommandKind.StartSacredChant,"prior.turn.0");
            Throws<ArgumentException>(()=>prior.SubmitPlayer(forged));
            Require(priorBytes.SequenceEqual(prior.Save()),"Historical session changed on an unsupported request.");

            foreach(bool healing in new[]{false,true}){
                var policy=CampfireSourceScenario.CreateChantPolicy(seed,healing);
                var sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                var fresh=new CampfireSourceSession(seed:seed,chant:true,healingChant:healing);
                var initial=sim.Capture();
                Require(CampfireContinuationProfile.IsSelected(initial)&&CampfireChantProfile.IsSelected(initial)
                    &&CampfireChantProfile.Healing(initial)==healing&&initial.SourceChant?.Active==false
                    &&Bytes(sim).SequenceEqual(fresh.Save()),"New Chant session mismatch.");
                initial.SourceChant=null;
                Throws<ArgumentException>(()=>Validation.Snapshot(initial));

                EntryBegin(policy,sim,soldier);
                EntryCommit(sim,EntryOptions(policy,sim,soldier).First(c=>c.Kind==CommandKind.DeclareCampfireOpening
                    &&c.Target==""&&c.CampfireOpening.Intent.Kind==CommandKind.AttackRepeatingCrossbow));
                if(sim.Capture().SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                    EntryCommit(sim,EntryOptions(policy,sim,CampfireSourceRosterContent.Paladin)
                        .First(c=>c.Kind==CommandKind.ResolveCampfireInitiativeTie));
                while(sim.Capture().Encounter.CurrentActor!=cleric){
                    Require(sim.Capture().Encounter.Round==1,"No opening Cleric turn.");
                    if(sim.Capture().Encounter.CurrentActor==soldier)
                        EntryCommit(sim,EntryOptions(policy,sim,soldier).Single(c=>c.Kind==CommandKind.DiscardCampfireOpening));
                    EntryAdvanceTurn(policy,sim);
                }
                EntryReady(policy,sim);
                var start=EntryOptions(policy,sim,cleric).Single(c=>c.Kind==CommandKind.StartSacredChant);
                EntryCommit(sim,start);
                var live=Bytes(sim);
                var owner=new CampfireSourceSession(seed:seed,saved:live,fullReplay:true,chant:true,healingChant:!healing);
                var state=owner.Capture();
                Require(CampfireChantProfile.Healing(state)==healing&&state.SourceChant.Active&&state.SourceChant.Pulse==1
                    &&state.SourceChant.LastTurn==state.Encounter.TurnOrdinal&&live.SequenceEqual(owner.Save()),
                    "Restore changed the chant or crossed profiles.");
                state.SourceChant.Pulse=2;
                Throws<ArgumentException>(()=>Validation.Snapshot(state));
                state=owner.Capture();
                state.SourceChant.LastTurn++;
                Throws<ArgumentException>(()=>Validation.Snapshot(state));
                state=owner.Capture();
                state.SourceChant.SaveRoll=8;
                Throws<ArgumentException>(()=>Validation.Snapshot(state));
                state=owner.Capture();
                state.ResonancePools=state.ResonancePools.Select(p=>p.ActorId==cleric?p.Pay(1):p).ToArray();
                Throws<ArgumentException>(()=>Validation.Snapshot(state));
                state=owner.Capture();
                state.CampfireResources=state.CampfireResources.Select(p=>p.ActorId==cleric&&p.ResourceId=="cleric.conviction"
                    ?p.Pay(1):p).ToArray();
                Throws<ArgumentException>(()=>Validation.Snapshot(state));
                state=owner.Capture();
                state.SourceChant=new SourceChantState();
                // A well-formed idle state with a new digest cannot replace a live paid chant.
                var invalid=codec.Encode(state);
                Throws<ArgumentException>(()=>new CampfireSourceSession(seed:seed,saved:invalid));
                Throws<InvalidDataException>(()=>codec.Decode(live.Take(live.Length-1).ToArray()));
                Require(owner.SubmitPlayer(start).Outcome==Outcome.Duplicate&&live.SequenceEqual(owner.Save())
                    &&live.SequenceEqual(Bytes(sim)),"Rejected edits or retry changed live owner or RP.");
            }
        }
    }
}
#endif
