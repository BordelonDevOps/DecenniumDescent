#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddInterposeOpportunityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_personal_shield",CheckCampfirePersonalShield);
            cases.Add("campfire_protective_opportunity",()=>InterposeDeparture(directory,false));
            cases.Add("campfire_protective_native",()=>InterposeDeparture(directory,true));
        }

        private static void InterposeDeparture(string directory,bool controls)
        {
            const string paladin=CampfireSourceRosterContent.Paladin, thief=CampfireSourceRosterContent.Thief;
            string dwarf=CampfireSourceScenario.Enemies[0];
            var policy=CampfireSourceScenario.CreateProtectivePolicy(1);
            var sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
            Command Find(string actor,CommandKind kind,Func<Command,bool> match=null) {
                var grant=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority():
                    CampfireSourceScenario.Enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
                return policy.DiscoverCommands(sim.Capture(),grant,actor)
                    .FirstOrDefault(c=>c.Kind==kind&&(match==null||match(c))&&sim.QueryCommand(grant,c).Admissible);
            }
            void Play(Command c) {
                Require(c!=null,"Missing opportunity setup command at r"+sim.Capture().Revision);
                var result=sim.Execute(EntryGrant(c),c);
                Require(result.Outcome==Outcome.Committed,"Opportunity setup "+c.Kind+" failed: "+result.Code);
            }
            void Walk(string actor,string route) {
                foreach(char ch in route) {
                    int x=ch=='E'?1:ch=='W'?-1:0, y=ch=='N'?1:0;
                    Play(Find(actor,CommandKind.BeginWorldStep,c=>c.X==x&&c.Y==y&&c.Target=="walk"));
                    while(sim.Capture().WorldTraversals.Length!=0)Play(Find(actor,CommandKind.AdvanceClock));
                }
            }
            long Hp(Snapshot s,string id)=>s.Lives.Single(l=>l.ActorId==id).Hp;
            bool Reaction(Snapshot s,string id)=>s.WorldIntervals.Single(i=>i.ActorId==id).ReactionAvailable;
            bool At(Snapshot s,string id,int x,int y)=>s.Actors.Any(a=>a.Id==id&&a.X==x&&a.Y==y);
            void Save(string name) {
                EntrySave(sim,Path.Combine(directory,"interpose-oa-"+name+".ddsave"));
                var bytes=Bytes(sim);
                var strict=new CampfireSourceSession(seed:1,saved:bytes,fullReplay:true);
                Require(bytes.SequenceEqual(strict.Save()),"Opportunity restore changed "+name);
            }

            // Walk the eastern path. The departing Thief is adjacent to the
            // Paladin and only one dwarf. Every actor holds the first round.
            Play(Find(thief,CommandKind.BeginCampfireApproach));
            Walk(thief,"EEEEENNNNW");
            Walk(paladin,"WNNEEEEEEENNWW");
            Play(Find(thief,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon
                &&c.CampfireOpening.Intent.Target==""));
            Play(Find(thief,CommandKind.DiscardCampfireOpening));
            for(int i=0;i<=10;i++){
                string actor=sim.Capture().Encounter.CurrentActor;
                if(actor==paladin)Play(Find(actor,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0));
                var stance=Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded);
                if(stance!=null)Play(stance);
                if(actor==paladin){
                    var use=Find(actor,CommandKind.UseProtectiveStance);
                    if(controls)ProtectivePayment(sim,use);
                    else Play(use);
                }
                if(i<10)Play(Find(actor,CommandKind.EndRegularTurn));
            }
            var before=sim.Capture();
            Require(before.Encounter.CurrentActor==thief&&At(before,thief,8,6)&&At(before,paladin,7,5)&&At(before,dwarf,8,7)
                &&SourceProtectiveRules.Available(before)&&Reaction(before,dwarf),"Missing real departure geometry or Reaction.");
            if(controls) {
                Save("before");
                var branch=new Simulation(CampfireSourceScenario.CreateProtectivePolicy(1),sim.Capture(),
                    ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                for(int i=0;i<10&&branch.Capture().Encounter.CurrentActor!=paladin;i++){
                    string id=branch.Capture().Encounter.CurrentActor;
                    var choice=EntryOptions(policy,branch,id).FirstOrDefault(c=>c.Kind==CommandKind.SelectCombatStance);
                    if(choice!=null)EntryCommit(branch,choice);
                    EntryCommit(branch,EntryOptions(policy,branch,id).First(c=>c.Kind==CommandKind.EndRegularTurn));
                }
                var expired=branch.Capture();
                Require(expired.Encounter.CurrentActor==paladin&&!SourceProtectiveRules.Active(expired)
                    &&expired.SourceProtective.EndedRevision==expired.Revision,"Wrong stance expiry.");
                Require(Bytes(branch).SequenceEqual(new CampfireSourceSession(seed:1,saved:Bytes(branch),fullReplay:true).Save()),
                    "Expired stance changed on strict restore.");
            }
            Play(Find(thief,CommandKind.TacticalStep,c=>c.X==8&&c.Y==5));
            var move=TestOnlyClubAttackPolicy.PendingMove(sim.Capture());
            Require(move!=null&&move.Reactors.Single()==dwarf&&move.CostPaid==0,"Expected one genuine departure reaction.");
            var swing=Find(dwarf,CommandKind.RespondOpportunityAttack,c=>c.Target==move.Id&&c.Combat.Choice);
            Play(swing);
            var pending=sim.Capture();
            var offer=pending.SourceProtective.Pending;
            var paused=TestOnlyClubAttackPolicy.PendingMove(pending);
            Require(offer!=null&&offer.Opportunity&&offer.AttackerId==dwarf&&offer.TargetId==thief&&offer.Damage==5
                &&offer.Amount==3&&pending.MeleeAttacks.Single(a=>a.Id==offer.AttackId).Pending
                &&paused?.Id==move.Id&&paused.ResponseIndex==1&&paused.CostPaid==0&&At(pending,thief,8,6)
                &&!Reaction(pending,dwarf)&&Reaction(pending,paladin)&&Hp(pending,thief)==Hp(before,thief)
                &&Hp(pending,paladin)==Hp(before,paladin),"Opportunity did not suspend the paid attack before damage and movement.");
            if(controls){
                ProtectiveSettlementControls(sim);
                return;
            }
            Save("pending");
            var frozen=Bytes(sim);
            foreach(bool accept in new[]{true,false}){
                policy=CampfireSourceScenario.CreateProtectivePolicy(1);
                sim=new Simulation(policy,new SnapshotCodec().Decode(frozen),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                var answer=Find(paladin,CommandKind.RespondInterpose,c=>c.Target==offer.AttackId&&c.X==(accept?1:0));
                var q=sim.QueryCommand(EntryGrant(answer),answer);
                Require(q.Admissible&&q.Costs.Any(x=>x.Kind=="reaction"&&x.Amount==1)==accept,
                    "Inaccurate Interpose reaction cost.");
                Play(answer);
                var after=sim.Capture();
                var settled=after.MeleeAttacks.Single(a=>a.Id==offer.AttackId);
                var step=after.TacticalMoves.Single(m=>m.Id==move.Id);
                int transfer=accept?3:0;
                Require(!settled.Pending&&settled.Opportunity&&settled.Revision==pending.Revision&&settled.ResolvedRevision==after.Revision
                    &&settled.Damage.Provenance.RawDamage==pending.MeleeAttacks.Single(x=>x.Pending).Damage.Provenance.RawDamage
                    &&after.SourceProtective.Last.Offer.Damage==5&&after.SourceProtective.Last.Transferred==transfer
                    &&settled.Damage.Total==5-transfer&&after.SourceProtective.Pending==null&&after.SourceProtective.Last.Accepted==accept
                    &&Hp(after,thief)==Hp(before,thief)-5+transfer&&Hp(after,paladin)==Hp(before,paladin)-transfer
                    &&Reaction(after,paladin)!=accept&&after.TacticalActors.Single(x=>x.ActorId==paladin).ReactionAvailable!=accept
                    &&!Reaction(after,dwarf)&&At(after,thief,8,5)
                    &&!step.Pending&&step.CostPaid==5&&step.ResolvedRevision==after.Revision&&step.ResponseIndex==1,
                    "Opportunity resolution changed the hit, Reaction or movement payment.");
                Require(SourceProtectiveRules.Active(after)&&SourceProtectiveRules.Available(after)!=accept
                    &&SourceProtectiveRules.ArmorClass(after)==21,"Reaction changed the stance or allowance.");
                ApproachReject(sim,new Command("late.answer",paladin,after.Revision,CommandKind.RespondInterpose,offer.AttackId,1));
                var bytes=Bytes(sim);
                Require(sim.Execute(EntryGrant(swing),swing).Outcome==Outcome.Duplicate
                    &&sim.Execute(EntryGrant(answer),answer).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(sim)),
                    "An exact opportunity retry repeated movement or damage.");
                Save(accept?"accepted":"declined");
            }
        }
    }
}
#endif
