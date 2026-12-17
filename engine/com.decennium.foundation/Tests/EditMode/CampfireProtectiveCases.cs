#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;
using static Decennium.Foundation.CampfireProtectiveProfile;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void ProtectivePayment(Simulation sim, Command use)
        {
            const string p = OwnerId;
            var prior = sim.Capture();
            var player = CampfireSourceScenario.PlayerAuthority();
            var q = sim.QueryCommand(player, use);
            var legacy = new CampfireSourceSession(guardian:true);
            Require(!CampfireProtectiveProfile.IsSelected(new CampfireSourceSession(saved:legacy.Save(),protective:true).Capture()),
                "Loading a Guardian save silently granted Protective Stance.");
            Require(q.Admissible && q.Costs.Any(x=>x.Kind=="bonus-action" && x.Amount==1)
                && q.Costs.Any(x=>x.Kind=="short-rest-use" && x.Amount==1)
                && SourceProtectiveRules.ArmorClass(prior)==20, "Incorrect Protective Stance preview.");
            ApproachReject(sim, use, CampfireSourceScenario.EnemyAuthority());
            ApproachReject(sim, new Command("wrong.target",p,prior.Revision,use.Kind,p));
            EntryCommit(sim,use);
            ApproachDuplicate(sim,use);
            var s = sim.Capture();
            Require(SourceProtectiveRules.Available(s) && SourceProtectiveRules.ArmorClass(s)==21
                && s.CampfireResources.Single(x=>x.ActorId==p && x.ResourceId==FeatureId).Current==0
                && !s.BonusActions.Single(x=>x.ActorId==p).Available && !s.WorldIntervals.Single(x=>x.ActorId==p).ActionSpent
                && s.ResonancePools.Select(x=>x.Current).SequenceEqual(prior.ResonancePools.Select(x=>x.Current))
                && prior.RandomState==s.RandomState && prior.RuleClock==s.RuleClock, "Wrong payment or action economy.");
            ApproachReject(sim,new Command("twice",p,s.Revision,use.Kind));
            var armor = typeof(SourceProtectiveRules).GetMethod("ArmorBonus", BindingFlags.Static|BindingFlags.NonPublic);
            int AC(bool active,bool profile) => 19+(int)armor.Invoke(null,new object[]{1,0,2,active,profile});
            Require(AC(true,true)==22 && AC(false,true)==22 && AC(false,false)==21,
                "Flat class AC bonuses stacked or an earlier profile changed.");
        }

        // Disposable copies of the actual suspended OA. No invented gear, saves, or spell grants in gameplay.
        private static void ProtectiveSettlementControls(Simulation sim)
        {
            const string p = OwnerId;
            const BindingFlags hidden = BindingFlags.Static|BindingFlags.NonPublic;
            var s = sim.Capture();
            var offer = s.SourceProtective.Pending;
            string ally = offer.TargetId;
            ActorLifeRecord Life(Snapshot state,string actor) => state.Lives.Single(x=>x.ActorId==actor);
            Command Answer(string id,int x) => new Command("control.answer",p,s.Revision,CommandKind.RespondInterpose,id,x);
            var yes = Answer(offer.AttackId,1);
            ApproachReject(sim,yes,CampfireSourceScenario.EnemyAuthority());
            ApproachReject(sim,Answer("attack.1",1));
            ApproachReject(sim,Answer(offer.AttackId,2));
            ApproachReject(sim,new Command("invalid.owner",ally,s.Revision,yes.Kind,yes.Target,1));
            ApproachReject(sim,new Command("wrong.turn",ally,s.Revision,CommandKind.EndRegularTurn));
            ApproachReject(sim,new Command("wrong.step",ally,s.Revision,CommandKind.TacticalStep,"",8,5));
            ApproachReject(sim,new Command("wrong.clock",ally,s.Revision,CommandKind.AdvanceClock),CampfireSourceScenario.ApproachClockAuthority());
            var eligible = typeof(SourceProtectiveRules).GetMethod("CanProtect",hidden);
            bool Can(Snapshot state,string target) => (bool)eligible.Invoke(null,new object[]{state,offer.AttackerId,target});
            Require(Can(s,ally) && !Can(s,p),"Diagonal ally or self eligibility wrong.");
            var blind = sim.Capture();
            GuardianLimitSight(blind,p);
            Require(!Can(blind,ally), "Unseen hit offered.");
            var far = sim.Capture();
            far.Actors.Single(a=>a.Id==ally).X+=4;
            Require(!Can(far,ally),"Remote protection.");
            var unavailable = sim.Capture();
            unavailable.TacticalActors=unavailable.TacticalActors.Select(x=>x.ActorId==p
                ? new ActorTacticalRecord(p,x.LastRegularStart,false,x.MobileFeet,x.PressConsumed,x.DisengageTurn) : x).ToArray();
            Require(!Can(unavailable,ally) && SourceProtectiveRules.Active(unavailable),"Spent Reaction still usable.");
            ActorLifeRecord Low(ActorLifeRecord x, long hp) =>
                new ActorLifeRecord(x.ActorId,x.MaximumHp,hp,4,x.LinkedInjuries,false,false,true,0,0,null,x.LastDeathTurn,true,x.HeldItems);
            var down = sim.Capture();
            down.Lives=down.Lives.Select(x=>x.ActorId==ally?Low(x,0):x).ToArray();
            Require(Can(down,ally),"Living downed ally incorrectly excluded.");
            down.Lives=down.Lives.Select(x=>x.ActorId==ally?GuardianLife(x,0,true):x).ToArray();
            Require(!Can(down,ally),"Dead ally offered.");

            var cap = typeof(SourceProtectiveRules).GetMethod("Redirect",hidden);
            int Amount(long damage) => (int)cap.Invoke(null,new object[]{s,damage});
            var resistant = new TypedDamageRecord("test.hit",s.Revision,s.RuleClock,ally,"slashing",7,5,false,"test.resist","",false);
            var immune = new TypedDamageRecord("test.hit",s.Revision,s.RuleClock,ally,"slashing",7,5,false,"","test.immune",false);
            Require(Amount(immune.Effective)==0 && resistant.Effective==2 && Amount(resistant.Effective)==2
                && Amount(1)==1 && Amount(3)==3 && Amount(10)==3, "Wrong order of immunity, resistance, mitigation or cap.");

            var resolve = typeof(TestOnlyClubAttackPolicy).GetMethod("ResolveInterpose",hidden);
            var shielded = sim.Capture();
            shielded.Lives=shielded.Lives.Select(x=>x.ActorId==p || x.ActorId==ally?GuardianLife(x,4):x).ToArray();
            shielded.ConnectedClericCasting=true; // This roster does not normally use connected casting.
            shielded.SpellEffects = new[]{new SpellEffectRecord("effect.test","cast.test",1,"guidance",p,p,
                shielded.RuleClock,new RuleTime(36000),SpellExpiryKind.Absolute,null,true)};
            resolve.Invoke(null,new object[]{shielded,yes});
            Require(Life(shielded,ally).Hp==Life(s,ally).Hp && Life(shielded,ally).TemporaryHp==2
                && Life(shielded,p).Hp==Life(s,p).Hp-3 && Life(shielded,p).TemporaryHp==4
                && shielded.SpellSaves.Last().Damage==3 && shielded.SpellSaves.Last().Kind==SpellSaveKind.ConcentrationConstitution
                && shielded.MeleeAttacks.Length==s.MeleeAttacks.Length,"Buffer, direct HP, or concentration used the wrong damage.");
            // Exercise the native optional knockout branch on a copy. The regular dwarf AI never asks.
            var ko = sim.Capture();
            ko.Lives=ko.Lives.Select(x=>x.ActorId==ally?GuardianLife(Low(x,1),0):x).ToArray();
            var a=ko.MeleeAttacks.Single(x=>x.Pending);
            ko.MeleeAttacks=ko.MeleeAttacks.Select(x=>x==a ? new MeleeAttackRecord(a.Id,a.Revision,0,a.TurnOrdinal,
                a.AttackerId,a.TargetId,a.WeaponId,a.At,AttackKnockoutMode.AskIfEligible,a.Attack,a.Damage,a.Opportunity,a.PressInstruction):x).ToArray();
            resolve.Invoke(null,new object[]{ko,yes});
            Require(ko.MeleeAttacks.Single(x=>x.Pending).Damage.Total==2 && Life(ko,p).Hp==Life(s,p).Hp
                && Life(ko,ally).Hp==1 && ko.SourceProtective.Last.Transferred==3, "Transfer preceded knockout.");
            ko.Revision++;
            var finish=new Command("control.finish",a.AttackerId,ko.Revision,CommandKind.ResolveKnockout,a.Id,
                combat:new CombatRequest(ko.Encounter.CurrentTurnId));
            var error=typeof(TestOnlyClubAttackPolicy).GetMethod("CompleteFailureV1",hidden)
                .Invoke(null,new object[]{ko,finish,ko.MeleeAttacks.Single(x=>x.Pending)});
            Require(error==null && !ko.MeleeAttacks.Any(x=>x.Pending) && Life(ko,p).Hp==Life(s,p).Hp-3
                && Life(ko,ally).Hp==0 && ko.MeleeAttacks.Length==s.MeleeAttacks.Length, "Knockout lost or duplicated transfer.");
            var depleted = sim.Capture();
            depleted.Lives=depleted.Lives.Select(x=>x.ActorId==p?Low(x,2):x).ToArray();
            resolve.Invoke(null,new object[]{depleted,yes});
            Require(Life(depleted,p).Hp==0 && Life(depleted,p).TemporaryHp==4 && !Life(depleted,p).Dead
                && depleted.RandomState!=s.RandomState && depleted.SourceProtective.EndedRevision==s.Revision+1
                && !SourceProtectiveRules.Active(depleted), "Zero-HP wound check or immediate stance termination lost.");
            depleted.Lives=s.Lives;
            Require(!SourceProtectiveRules.Active(depleted),"Recovery revived a terminated stance.");
        }
    }
}
#endif
