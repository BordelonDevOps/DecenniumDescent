#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void CheckCampfireChantNative()
        {
            const string cleric=CampfireSourceRosterContent.Cleric,soldier=CampfireSourceRosterContent.Soldier;
            const uint seed=210;
            var player=CampfireSourceScenario.PlayerAuthority();
            int Rp(Snapshot s)=>s.ResonancePools.Single(p=>p.ActorId==cleric).Current;
            int Faith(Snapshot s)=>s.CampfireResources.Single(p=>p.ActorId==cleric&&p.ResourceId=="cleric.conviction").Current;
            foreach(bool healing in new[]{false,true}){
                var policy=CampfireSourceScenario.CreateChantPolicy(seed,healing);
                var sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                void NextTurn(){
                    do{
                        string current=sim.Capture().Encounter.CurrentActor;
                        if(current==soldier){
                            var discard=EntryOptions(policy,sim,current).FirstOrDefault(c=>c.Kind==CommandKind.DiscardCampfireOpening);
                            if(discard!=null)EntryCommit(sim,discard);
                        }
                        EntryAdvanceTurn(policy,sim);
                    }while(sim.Capture().Encounter.CurrentActor!=cleric);
                    EntryReady(policy,sim);
                }
                Command Option(CommandKind kind)=>EntryOptions(policy,sim,cleric).Single(c=>c.Kind==kind);
                void Reject(Command c,Authority authority){
                    var before=Bytes(sim);
                    Require(!sim.QueryCommand(authority,c).Admissible&&sim.Execute(authority,c).Outcome!=Outcome.Committed
                        &&before.SequenceEqual(Bytes(sim)),"Chant rejection was not atomic: "+c.Kind);
                }
                EntryBegin(policy,sim,soldier);
                Require(!EntryOptions(policy,sim,cleric).Any(c=>CampfireChantCommands.Own(c.Kind)),"Precombat Chant.");
                EntryCommit(sim,EntryOptions(policy,sim,soldier).First(c=>c.Kind==CommandKind.DeclareCampfireOpening
                    &&c.Target==""&&c.CampfireOpening.Intent.Kind==CommandKind.AttackRepeatingCrossbow));
                if(sim.Capture().SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                    EntryCommit(sim,EntryOptions(policy,sim,CampfireSourceRosterContent.Paladin)
                        .First(c=>c.Kind==CommandKind.ResolveCampfireInitiativeTie));
                if(sim.Capture().Encounter.CurrentActor!=cleric)NextTurn();
                else EntryReady(policy,sim);
                var start=Option(CommandKind.StartSacredChant);
                var prior=sim.Capture();
                var query=sim.QueryCommand(player,start);
                Require(query.Costs.Count()==2&&query.Costs.Any(x=>x.Kind=="action"&&x.Amount==1)
                    &&query.Costs.Any(x=>x.Kind=="rp"&&x.ResourceId==cleric&&x.Amount==1),"Chant cost quote.");
                Reject(start,CampfireSourceScenario.EnemyAuthority());
                Reject(new Command("chant.payload",cleric,prior.Revision,start.Kind,start.Target,1),player);
                Reject(new Command("chant.premature",cleric,prior.Revision,CommandKind.MaintainSacredChant,start.Target),player);
                void EmptyPool(Snapshot s){
                    s.ResonancePools=s.ResonancePools.Select(x=>x.ActorId==cleric?x.Pay(x.Current):x).ToArray();
                }
                var broke=prior.Copy();EmptyPool(broke);
                Require(policy.Resolve(broke,start)!=null&&!broke.SourceChant.Active&&Rp(broke)==0,"Unpaid first pulse.");
                CheckChantPatients(policy,prior,start,healing);
                EntryCommit(sim,start);
                var begun=sim.Capture();
                Require(begun.SourceChant.Active&&begun.SourceChant.Pulse==1&&Rp(begun)==Rp(prior)-1
                    &&Faith(begun)==Faith(prior)&&begun.RandomState==prior.RandomState,"First pulse or payment.");
                Reject(new Command("chant.overlap",cleric,begun.Revision,start.Kind,start.Target),player);
                Reject(new Command("chant.extra",cleric,begun.Revision,CommandKind.MaintainSacredChant,start.Target),player);
                NextTurn();
                CheckChantInterruptions(begun);
                byte[] due=Bytes(sim);
                var stop=Option(CommandKind.EndSacredChant);
                var ongoing=sim.Capture();
                Require(!sim.QueryCommand(player,stop).Costs.Any(),"Voluntary release had a cost.");
                EntryCommit(sim,stop);
                var stopped=sim.Capture();
                Require(!stopped.SourceChant.Active&&Faith(stopped)==Faith(ongoing)&&Rp(stopped)==Rp(ongoing)
                    &&stopped.RandomState==ongoing.RandomState&&stopped.Lives.All(l=>l.Hp==ongoing.Lives.Single(o=>o.ActorId==l.ActorId).Hp)
                    &&EntryOptions(policy,sim,cleric).Any(c=>c.Kind==CommandKind.StartSacredChant)
                    &&stopped.BonusActions.Single(x=>x.ActorId==cleric).Available,"Voluntary release changed pulse, payment or action economy.");
                Reject(new Command("chant.off",cleric,stopped.Revision,CommandKind.EndSacredChant,stop.Target),player);
                var released=Bytes(sim);
                Require(new CampfireSourceSession(seed:seed,saved:released,fullReplay:true).Save().SequenceEqual(released),
                    "Voluntary release changed on replay.");
                sim=new Simulation(policy,new SnapshotCodec().Decode(due),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                NextTurn();
                Require(!sim.Capture().SourceChant.Active&&Rp(sim.Capture())==Rp(begun)
                    &&Faith(sim.Capture())==Faith(begun),"Skipped maintenance did not end without payment.");
                sim=new Simulation(policy,new SnapshotCodec().Decode(due),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                var maintain=Option(CommandKind.MaintainSacredChant);
                var empty=sim.Capture();EmptyPool(empty);
                Require(policy.Resolve(empty,maintain)==null&&empty.SourceChant.Pulse==2&&Rp(empty)==0,"Sustain required more RP.");
                var costs=sim.QueryCommand(player,maintain).Costs;
                Require(costs.Count()==1&&costs.Single().Kind=="bonus-action"&&costs.Single().Amount==1,"Sustain cost quote.");
                EntryCommit(sim,maintain);
                var second=sim.Capture();
                Require(second.SourceChant.Active&&second.SourceChant.Pulse==2&&Rp(second)==Rp(begun)
                    &&Faith(second)==5&&!second.BonusActions.Single(x=>x.ActorId==cleric).Available,
                    "Capped Sermon failed or Bonus Action still available.");
                Reject(new Command("chant.repeat",cleric,second.Revision,maintain.Kind,maintain.Target),player);
                var rite=EntryOptions(policy,sim,cleric).First(c=>c.Kind==CommandKind.UseHealingRite&&c.Target==cleric);
                EntryCommit(sim,rite);
                Require(Rp(sim.Capture())==Rp(second)-2&&sim.Capture().SourceChant.Active,"Sustain blocked or discounted Healing Rite.");
                NextTurn();
                var third=Option(CommandKind.MaintainSacredChant);
                EntryCommit(sim,third);
                Require(!sim.Capture().SourceChant.Active&&Faith(sim.Capture())==5
                    &&Rp(sim.Capture())==Rp(second)-2,"Third pulse failed to expire cleanly.");
                var save=Bytes(sim);
                Require(new CampfireSourceSession(seed:seed,saved:save,fullReplay:true).Save().SequenceEqual(save),
                    "Three-pulse replay changed the completed journal.");
            }
        }

        // Disposable copies isolate hearing, position, HP and condition rules.
        // The actual encounter and all saved histories above use only commands.
        private static void CheckChantInterruptions(Snapshot begun)
        {
            const string owner=CampfireSourceRosterContent.Cleric,id="chant.incap";
            const BindingFlags hidden=BindingFlags.Static|BindingFlags.NonPublic;
            var incapacitated=begun.Copy();
            var operation=ConditionOperation.Apply(id,new ConditionStamp(begun.RuleClock),
                new ConditionApplicationData(id,owner,"TEST_ONLY.chant","Incapacitated",new ConditionStamp(begun.RuleClock.AddSeconds(60)),"expiry",true));
            typeof(TestOnlyClubAttackPolicy).GetMethod("AppendCondition",hidden).Invoke(null,new object[]{incapacitated,owner,operation});
            Require(!incapacitated.SourceChant.Active&&incapacitated.RandomState==begun.RandomState,"Incapacity retained Chant or rolled a save.");

            var fire=begun.Copy();
            fire.Lives=fire.Lives.Select(l=>l.ActorId==owner?GuardianLife(l,10):l).ToArray();
            var actor=fire.Actors.Single(x=>x.Id==owner);
            actor.X=CampfireApproachProfile.FireX(fire);actor.Y=CampfireApproachProfile.FireY(fire);
            var die=DiceStream.Draw(fire.RandomState,4);
            var roll=PlaytestDice.RollD20(die.NextState);
            typeof(TestOnlySharedWorldPolicy).Assembly.GetType("Decennium.Foundation.Laboratory.SourceCampfireHazardRules")
                .GetMethod("Apply",hidden).Invoke(null,new object[]{fire,owner,SourceCampfireHazardTrigger.RegularStart,"chant.fire"});
            var after=fire.Lives.Single(l=>l.ActorId==owner);
            Require(after.Hp==begun.Lives.Single(l=>l.ActorId==owner).Hp&&after.TemporaryHp<10
                &&fire.SourceChant.SaveDamage==10-after.TemporaryHp&&fire.SourceChant.SaveRoll==roll.Natural
                &&fire.RandomState==roll.NextRandomState&&fire.SpellSaves.Length==begun.SpellSaves.Length,
                "Fire absorbed by temporary HP must cause one Chant save.");
        }

        private static void CheckChantPatients(TestOnlySharedWorldPolicy policy,Snapshot prior,Command start,bool healing)
        {
            const string owner=CampfireSourceRosterContent.Cleric,ally=CampfireSourceRosterContent.Paladin;
            void Injure(Snapshot s,string id,long hp){
                s.Lives=s.Lives.Select(x=>x.ActorId!=id?x:new ActorLifeRecord(x.ActorId,x.MaximumHp,hp,x.TemporaryHp,
                    x.LinkedInjuries,x.Stable,x.Dead,x.UsesDeathSaves,x.DeathSuccesses,x.DeathFailures,x.StableUntil,
                    x.LastDeathTurn,x.Prone,x.HeldItems)).ToArray();
            }
            var copy=prior.Copy();
            Injure(copy,owner,24);
            Injure(copy,ally,22);
            var caster=copy.Actors.Single(a=>a.Id==owner);
            var paladin=copy.Actors.Single(a=>a.Id==ally);
            paladin.X=caster.X+3;paladin.Y=caster.Y;
            Require(SourceChantRules.Recipient(copy,ally)==healing,"15-foot boundary excluded.");
            paladin.X++;
            Require(!SourceChantRules.Recipient(copy,ally),"20-foot ally reached.");
            paladin.X=caster.X+1;
            foreach(string condition in new[]{"Deafened","Corrupted"}){
                var affected=CampHealingMechanicalCondition(copy,ally,condition,"chant.component."+condition);
                Require(!SourceChantRules.Recipient(affected,ally),"Ineligible recipient "+condition);
            }
            var down=copy.Copy();Injure(down,ally,0);
            Require(!SourceChantRules.Recipient(down,ally)&&policy.Resolve(down,start)==null
                &&down.Lives.Single(l=>l.ActorId==ally).Hp==0,"Chant offered revival.");
            var full=copy.Copy();long max=full.Lives.Single(l=>l.ActorId==ally).MaximumHp;Injure(full,ally,max);
            Require(!SourceChantRules.Recipient(full,ally)&&policy.Resolve(full,start)==null
                &&full.Lives.Single(l=>l.ActorId==ally).Hp==max,"Chant exceeded the HP maximum.");
            Require(policy.Resolve(copy,start)==null,"Isolated pulse refused.");
            int delta=healing?1:0;
            Require(copy.Lives.Single(l=>l.ActorId==owner).Hp==24+delta&&copy.Lives.Single(l=>l.ActorId==ally).Hp==22+delta
                &&copy.HealingRites.Length==prior.HealingRites.Length&&copy.RandomState==prior.RandomState,
                "Pulse healed for the wrong amount, rolled dice or generated a Rite.");
        }
    }
}
#endif
