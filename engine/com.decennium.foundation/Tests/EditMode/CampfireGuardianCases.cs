#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;
using static Decennium.Foundation.CampfireGuardianProfile;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireGuardianCases(Dictionary<string,Action> cases, string directory)
        {
            cases.Add("campfire_guardian_native", () => {
                const string p = CampfireSourceRosterContent.Paladin, cleric = CampfireSourceRosterContent.Cleric;
                const string thief = CampfireSourceRosterContent.Thief;
                const CommandKind mark = CommandKind.UseRighteousChallenge, rally = CommandKind.UseBolsteringPresence;
                var player = CampfireSourceScenario.PlayerAuthority();
                var enemies = CampfireSourceScenario.Enemies;
                var policy = CampfireSourceScenario.CreateGuardianPolicy();
                Simulation sim = null;
                uint seed = 1;
                Command Find(string actor, CommandKind kind, Func<Command,bool> test = null) {
                    var grant = kind == CommandKind.AdvanceClock ? CampfireSourceScenario.ApproachClockAuthority()
                        : enemies.Contains(actor) ? CampfireSourceScenario.EnemyAuthority() : player;
                    return policy.DiscoverCommands(sim.Capture(),grant,actor)
                        .FirstOrDefault(c=>c.Kind==kind && (test==null || test(c)) && sim.QueryCommand(grant,c).Admissible);
                }
                void Play(Command c) {
                    var s = sim.Capture();
                    Require(c!=null,"Missing guardian option at r"+s.Revision+" for "+s.Encounter?.CurrentActor);
                    var result=sim.Execute(EntryGrant(c),c);
                    Require(result.Outcome==Outcome.Committed,"r"+s.Revision+" "+c.Kind+" "+result.Code);
                }
                void Hold() {
                    string id=sim.Capture().Encounter.CurrentActor;
                    if(sim.Capture().MercyPending!=null)Play(Find(p,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0));
                    var stance=Find(id,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded);
                    if(stance!=null)Play(stance);
                }
                void End() { Hold(); Play(Find(sim.Capture().Encounter.CurrentActor,CommandKind.EndRegularTurn)); }
                void Save(string name) {
                    byte[] before=Bytes(sim);
                    EntrySave(sim,Path.Combine(directory,"guardian-"+name+".ddsave"));
                    var strict=new CampfireSourceSession(seed:seed,saved:before,fullReplay:true);
                    Require(before.SequenceEqual(strict.Save()),"Guardian restore changed "+name);
                }
                Command Request(CommandKind kind,string target="",int mask=0) =>
                    new Command("guardian.test."+sim.Capture().Revision,p,sim.Capture().Revision,kind,target,mask);
                void Stage(uint value, bool forward) {
                    seed=value;
                    policy=CampfireSourceScenario.CreateGuardianPolicy(seed);
                    sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    Require(CampfireGuardianProfile.IsSelected(sim.Capture())&&CampfireFeintProfile.IsSelected(sim.Capture())
                        &&Bytes(sim).SequenceEqual(new CampfireSourceSession(seed:seed,guardian:true).Save()),"Wrong guardian genesis.");
                    ApproachReject(sim,Request(mark,enemies[0]));
                    ApproachReject(sim,Request(rally,mask:1));
                    Play(Find(thief,CommandKind.BeginCampfireApproach));
                    if(forward)foreach(char step in "WWNNNNEEEEENN") {
                        int x=step=='W'?-1:step=='E'?1:0, y=step=='N'?1:0;
                        Play(Find(p,CommandKind.BeginWorldStep,c=>c.X==x&&c.Y==y));
                        while(sim.Capture().WorldTraversals.Length!=0)Play(Find(p,CommandKind.AdvanceClock));
                    }
                    Play(Find(thief,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon
                        &&c.CampfireOpening.Intent.Target==""));
                    if(sim.Capture().SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                        Play(Find(p,CommandKind.ResolveCampfireInitiativeTie));
                    for(int i=0;i<11;i++){
                        string current=sim.Capture().Encounter.CurrentActor;
                        var discard=Find(current,CommandKind.DiscardCampfireOpening);
                        if(discard!=null)Play(discard);
                        if(current==p){ Hold(); return; }
                        End();
                    }
                    throw new Exception("No regular Paladin turn.");
                }
                void Pay(Command c) {
                    var before=sim.Capture();var bytes=Bytes(sim);
                    Require(c!=null,"Unavailable guardian ability.");
                    var query=sim.QueryCommand(player,c);
                    Require(query.Admissible&&query.Costs.Any(x=>x.Kind=="bonus-action"&&x.Amount==1)
                        &&query.Costs.Any(x=>x.Kind==(c.Kind==mark?"encounter-use":"short-rest-use")&&x.Amount==1)
                        &&bytes.SequenceEqual(Bytes(sim)),"Missing Bonus Action cost or mutating preview.");
                    ApproachReject(sim,c,CampfireSourceScenario.EnemyAuthority());
                    Play(c);ApproachDuplicate(sim,c);
                    var after=sim.Capture();
                    Require(!after.BonusActions.Single(x=>x.ActorId==p).Available
                        &&!after.WorldIntervals.Single(x=>x.ActorId==p).ActionSpent&&before.RuleClock==after.RuleClock
                        &&after.ResonancePools.Select(x=>x.Current).SequenceEqual(before.ResonancePools.Select(x=>x.Current))
                        &&after.Lives.Select(x=>x.Hp).SequenceEqual(before.Lives.Select(x=>x.Hp))
                        &&Find(p,mark)==null&&Find(p,rally)==null,"Guardian payment, HP, or action conflict.");
                }

                var legacy=CampfireSourceScenario.CreateFeintPolicy();
                sim=new Simulation(legacy,legacy.Initial(),ExecutionProfile.Laboratory);
                ApproachReject(sim,Request(mark,enemies[0]));ApproachReject(sim,Request(rally,mask:1));
                Require(!CampfireGuardianProfile.IsSelected(new CampfireSourceSession(saved:Bytes(sim),guardian:true).Capture()),
                    "Legacy save upgraded on load.");
                Stage(1,false);
                foreach(int invalid in new[]{-1,0,15,16,17})ApproachReject(sim,Request(rally,mask:invalid));
                ApproachReject(sim,Request(rally,p,1));ApproachReject(sim,Request(mark,p));
                ApproachReject(sim,Request(mark,enemies[0],1));
                Require(Find(p,rally,c=>c.X==Mask(p))!=null,"Self-only Presence missing.");
                int three=Mask(p)|Mask(cleric)|Mask(thief);
                var offer=Find(p,rally,c=>c.X==three);
                var before=sim.Capture();
                Pay(offer);Save("bolstered");
                var active=sim.Capture();
                Require(active.SourceBolstering.Mask==three&&active.SourceBolstering.OwnedMask==three
                    &&active.SourceBolstering.SaveMask==three&&active.SourceBolstering.Amount==2
                    &&active.CampfireResources.Single(x=>x.ResourceId==Bolstering).Current==0
                    &&active.RandomState==before.RandomState&&active.Lives.All(x=>x.TemporaryHp==((Mask(x.ActorId)&three)==0?0:2)),
                    "Wrong funding, selection or life projection.");
                GuardianIsolatedControls(policy,before,offer,sim.Capture());
                do { End(); } while(sim.Capture().Encounter.CurrentActor!=p);
                Hold();
                var expired=sim.Capture();
                Require(expired.SourceBolstering.SaveMask==0&&expired.SourceBolstering.OwnedMask==0
                    &&expired.Lives.All(x=>x.TemporaryHp==0)&&Find(p,rally)==null,"Expiry or short-rest payment lost.");
                Save("expired");

                bool saved=false,failed=false;
                for(uint trial=1;trial<=10&&!(saved&&failed);trial++) {
                    Stage(trial,true);
                    ApproachReject(sim,Request(rally,mask:Mask(p)|Mask(cleric)));
                    var c=Find(p,mark,x=>x.Target==enemies[2]);
                    var pre=sim.Capture();var expected=RuleDice.RollD20(pre.RandomState);
                    // One-way sight controls are on a detached snapshot. Challenge only needs outgoing sight.
                    var blind=sim.Capture();
                    GuardianLimitSight(blind,c.Target);
                    Require(!ObservationRules.CanSee(blind,c.Target,p)&&ObservationRules.CanSee(blind,p,c.Target)
                        &&GuardianTargetControl(blind,c.Target,true),"Challenge incorrectly required mutual sight.");
                    Pay(c);
                    var after=sim.Capture();var r=after.SourceChallenge;
                    Require(r.Dc==12&&r.Modifier==1&&r.Natural==expected.Natural&&r.Success==(expected.Natural>=11)
                        &&after.RandomState==expected.NextRandomState&&SourceGuardianRules.Challenged(after,c.Target)!=r.Success
                        &&after.CampfireResources.Single(x=>x.ResourceId==Bolstering).Current==1,"Wrong Wisdom save.");
                    if(r.Success){saved=true;Save("resisted-"+trial);End();}
                    else {
                        failed=true;Save("challenged-"+trial);
                        Require(SourceGuardianRules.Disadvantage(after,c.Target,thief)
                            &&!SourceGuardianRules.Disadvantage(after,c.Target,p)
                            &&!SourceGuardianRules.Disadvantage(after,enemies[0],thief),"Challenge attacked the wrong side.");
                        var body=after.Actors.Single(x=>x.Id==p);
                        int ox=body.X,oy=body.Y;body.X=3;body.Y=8;
                        Require(!SourceGuardianRules.Disadvantage(after,c.Target,thief),"Challenge ignored a wall.");
                        body.X=ox;body.Y=oy;
                        Require(SourceGuardianRules.Disadvantage(after,c.Target,thief)
                            &&RuleDice.SelectD20(1,1)==RuleD20Selection.Normal,"Reacquisition or cancellation failed.");
                        after.Lives=after.Lives.Select(x=>x.ActorId==p?GuardianLife(x,0,true):x).ToArray();
                        Require(!SourceGuardianRules.Challenged(after,c.Target),"Dead Paladin kept Challenge.");
                        do { End(); } while(sim.Capture().Encounter.CurrentActor!=c.Target);
                        Require(SourceGuardianRules.Challenged(sim.Capture(),c.Target),"Challenge expired before target End.");
                        End();
                        Require(!SourceGuardianRules.Challenged(sim.Capture(),c.Target),"Challenge survived target End.");
                        Save("target-end-"+trial);
                    }
                    while(sim.Capture().Encounter.CurrentActor!=p)End();
                    Hold();
                    Require(Find(p,mark)==null&&Find(p,rally)!=null,"Encounter payment or next-turn bonus diverged.");
                }
                Require(saved&&failed,"Need both real save outcomes.");
            });
        }

        private static bool GuardianTargetControl(Snapshot s,string actor,bool challenge) =>
            (bool)typeof(TestOnlySharedWorldPolicy).GetMethod("GuardianTarget",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{s,actor,challenge});

        private static void GuardianLimitSight(Snapshot s,string actor)
        {
            s.ObservationProfiles=s.ObservationProfiles.Select(x=>x.ActorId==actor
                ?new ObservationProfileRecord(actor,0,x.SearchRangeFeet):x).ToArray();
        }

        private static ActorLifeRecord GuardianLife(ActorLifeRecord x,long temp,bool dead=false) =>
            new ActorLifeRecord(x.ActorId,x.MaximumHp,dead?0:x.Hp,temp,x.LinkedInjuries,x.Stable,dead,x.UsesDeathSaves,
                x.DeathSuccesses,x.DeathFailures,x.StableUntil,x.LastDeathTurn,x.Prone,x.HeldItems);

        // Isolated controls on disposable copies. No synthetic action enters the scenario, its AI or its saves.
        private static void GuardianIsolatedControls(TestOnlySharedWorldPolicy policy,Snapshot prior,Command offer,Snapshot active)
        {
            const string p=CampfireSourceRosterContent.Paladin, cleric=CampfireSourceRosterContent.Cleric, thief=CampfireSourceRosterContent.Thief;
            const BindingFlags hidden=BindingFlags.NonPublic|BindingFlags.Static;
            var shared=typeof(TestOnlySharedWorldPolicy);
            var expire=shared.GetMethod("ExpireSourceBolstering",hidden);
            var profiles=prior.ObservationProfiles;
            foreach(string observer in new[]{p,cleric}) {
                GuardianLimitSight(prior,observer);
                Require(ObservationRules.CanSee(prior,p,cleric)==(observer!=p)
                    &&ObservationRules.CanSee(prior,cleric,p)==(observer!=cleric)
                    &&!GuardianTargetControl(prior,cleric,false)&&GuardianTargetControl(prior,p,false),
                    "Presence bypassed one-way sight or lost its self exception.");
                prior.ObservationProfiles=profiles;
            }
            prior.Lives=prior.Lives.Select(x=>x.ActorId==p?GuardianLife(x,1):x.ActorId==cleric?GuardianLife(x,2)
                :x.ActorId==thief?GuardianLife(x,5):x).ToArray();
            var result=shared.GetMethod("ResolveSourceGuardianFailureV1",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(policy,new object[]{prior,offer});
            Require(result==null&&prior.SourceBolstering.OwnedMask==Mask(p)&&prior.SourceBolstering.SaveMask==offer.X,
                "Temporary HP precedence lost the independent save bonus.");
            var shield=prior.Lives.Single(x=>x.ActorId==p);
            var partial=PlaytestLife.Damage(ActorLifeRules.Read(shield),1).State;
            shared.GetMethod("ReconcileTemporaryHpLoss",hidden).Invoke(null,new object[]{prior,shield,partial});
            prior.Lives=prior.Lives.Select(x=>x.ActorId==p?GuardianLife(x,partial.TemporaryHp):x).ToArray();
            Require(shield.TemporaryHp==2&&partial.TemporaryHp==1&&partial.Hp==shield.Hp
                &&prior.SourceBolstering.OwnedMask==Mask(p)&&SourceGuardianRules.Bolstered(prior,p),
                "Partial absorption detached the remaining temporary HP.");
            expire.Invoke(null,new object[]{prior,p,prior.Encounter.TurnOrdinal+10});
            Require(prior.Lives.Single(x=>x.ActorId==p).TemporaryHp==0&&prior.Lives.Single(x=>x.ActorId==cleric).TemporaryHp==2
                &&prior.Lives.Single(x=>x.ActorId==thief).TemporaryHp==5,"Expiry removed another grant or restored a displaced grant.");

            var life=active.Lives.Single(x=>x.ActorId==p);
            var loss=PlaytestLife.Damage(ActorLifeRules.Read(life),2).State;
            shared.GetMethod("ReconcileTemporaryHpLoss",hidden).Invoke(null,new object[]{active,life,loss});
            active.Lives=active.Lives.Select(x=>x.ActorId==p?GuardianLife(x,loss.TemporaryHp):x).ToArray();
            Require(loss.Hp==life.Hp&&loss.TemporaryHp==0&&(active.SourceBolstering.OwnedMask&Mask(p))==0
                &&SourceGuardianRules.Bolstered(active,p),"Absorption consumed the save bonus.");
            var use=new FrightenedUseRecord("control.fear","control.cast",active.Revision+1,"control.source",
                "control.fear","control.v1",active.WorldSchedule.Id,0,active.RuleClock,50,new[]{p,cleric});
            FrightenedSaveRecord Fear(string target)=>(FrightenedSaveRecord)shared.GetMethod("RollFrightenedSave",hidden)
                .Invoke(null,new object[]{active,use,target,false,""});
            var first=Fear(p);
            Require(!first.Success&&first.Modifier==Fear(p).Modifier+2&&!SourceGuardianRules.Bolstered(active,p)
                &&SourceGuardianRules.Bolstered(active,cleric),"Actual fear save did not consume exactly once per recipient.");
            var consume=typeof(SourceGuardianRules).GetMethod("ConsumeSave",hidden);
            int Bonus(GuardianSavePurpose kind)=>(int)consume.Invoke(null,new object[]{active,cleric,kind});
            Require(Bonus(GuardianSavePurpose.Other)==0&&Bonus(GuardianSavePurpose.Charmed)==2
                &&Bonus(GuardianSavePurpose.Frightened)==0&&active.Lives.Single(x=>x.ActorId==cleric).TemporaryHp==2
                &&SourceGuardianRules.Bolstered(active,thief),"Untyped or duplicate save consumed independent protection.");
        }
    }
}
#endif
