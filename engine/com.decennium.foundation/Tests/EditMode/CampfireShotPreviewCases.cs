#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireShotPreviewCases(Dictionary<string,Action> cases)
        {
            cases.Add("campfire_shot_preview_math",()=>{
                foreach(int ac in new[]{11,13})
                foreach(bool advantage in new[]{false,true})
                foreach(bool disadvantage in new[]{false,true}) {
                    var request=Ranged(ac:ac,attackerUnseen:advantage,closeHostile:disadvantage);
                    int expected=advantage==disadvantage?20:400;
                    var faces=new HashSet<int>();
                    int hits=0;
                    // Exercise the actual resolver once per distinct face or ordered pair,
                    // counting each outcome equally regardless of seed frequency.
                    for(uint seed=1;seed<=50000&&faces.Count<expected;seed++) {
                        var resolved=RangedAttackRules.Resolve(seed,request);
                        var roll=resolved.Roll;
                        Require(roll.Second.HasValue==(expected==400),"Unexpected advantage cancellation.");
                        if(!faces.Add(21*roll.First+roll.Second.GetValueOrDefault()))continue;
                        int selected=expected==20?roll.First:advantage
                            ?Math.Max(roll.First,roll.Second.Value):Math.Min(roll.First,roll.Second.Value);
                        Require(roll.Natural==selected&&resolved.AttackModifier==5&&resolved.EffectiveArmorClass==ac
                            &&resolved.Attack.Hit==(selected+5>=ac),"Wrong selected die or target threshold.");
                        if(resolved.Attack.Hit)hits++;
                    }
                    Require(faces.Count==expected&&RangedAttackRules.HitBasisPoints(request)==10000*hits/expected,
                        "Forecast differs from exhaustive rolls at AC "+ac);
                }
                Require(RangedAttackRules.HitBasisPoints(Ranged(ac:0))==9500
                    &&RangedAttackRules.HitBasisPoints(Ranged(ac:100))==500
                    &&RangedAttackRules.HitBasisPoints(Ranged(distance:81,ac:13))==4225
                    &&RangedAttackRules.HitBasisPoints(Ranged(ac:13,cover:CombatCover.Half))==5500
                    &&RangedAttackRules.HitBasisPoints(Ranged(lineClear:false))==null
                    &&RangedAttackRules.HitBasisPoints(Ranged(distance:321))==null,
                    "Natural 1/20, ranged penalties or blocked shot forecast mismatch.");
            });
            cases.Add("campfire_shot_preview_native",CampfireShotPreviewNative);
        }

        private static void CampfireShotPreviewNative()
        {
            const string soldier=CampfireSourceRosterContent.Soldier,thief=CampfireSourceRosterContent.Thief;
            var foes=CampfireSourceScenario.Enemies;
            var session=new CampfireSourceSession(protective:true);
            Command Find(string actor,CommandKind kind,Func<Command,bool> test=null)
                =>session.Options(actor).First(c=>c.Kind==kind&&(test==null||test(c)));
            void Play(Command c)
            {
                Require(c!=null&&session.SubmitPlayer(c).Outcome==Outcome.Committed,"Failed command "+c?.Kind);
                Require(session.PreviewShot(c)==null,"Stale command retained a forecast.");
            }
            void Walk(string actor,int dx,int dy)
            {
                Play(Find(actor,CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==dx&&c.Y==dy));
                for(int i=0;i<8&&session.Capture().WorldTraversals.Length!=0;i++)Play(Find(actor,CommandKind.AdvanceClock));
            }
            void Verify(Command c,string target,bool threatened=false)
            {
                var before=session.Save();
                var preview=session.PreviewShot(c);
                Require(preview!=null&&preview.TargetId==target&&!preview.Advantage&&preview.Disadvantage==threatened
                    &&preview.HitBasisPoints==(threatened?5625:7500)&&preview.PercentText==(threatened?"56.25%":"75%")
                    &&preview.Reason==(threatened?"Enemy within 5 ft":""),"Unexpected shot prediction for "+c.Kind);
                Require(ReferenceEquals(preview,session.PreviewShot(c))&&before.SequenceEqual(session.Save()),
                    "Re-reading the shot changed RNG, command ownership or persisted state.");
            }
            bool reaction=false;
            void UntilSoldier()
            {
                for(int i=0;i<120;i++) {
                    var s=session.Capture();
                    if(s.SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                        Play(Find(CampfireSourceRosterContent.Paladin,CommandKind.ResolveCampfireInitiativeTie));
                    else if(CampfireSourceSession.HasAutomaticDecision(s))
                        Require(session.StepEnemy()?.Outcome==Outcome.Committed,"Enemy failed to act.");
                    else {
                        string actor=CampfireSourceSession.HasPendingResponse(s)
                            ?CampfireSourceScenario.Party.First(id=>session.Options(id).Any(CampfirePartyGuide.Response))
                            :s.Encounter.CurrentActor;
                        var options=session.Options(actor);
                        if(actor==soldier&&!CampfireSourceSession.HasPendingResponse(s)) {
                            var stance=options.FirstOrDefault(c=>c.Kind==CommandKind.SelectCombatStance&&c.Combat.Stance==(int)CombatStance.Aggressive);
                            if(stance==null)return;
                            Play(stance);
                            continue;
                        }
                        var action=CampfirePartyGuide.CombatAction(s,actor,options);
                        if(action?.Kind==CommandKind.RespondOverwatch) {
                            Require(session.PreviewShot(options.First(c=>c.Kind==action.Kind&&!c.Combat.Choice))==null,
                                "Hold fire supplied a shot forecast.");
                            Verify(action,foes[5]);
                            reaction=true;
                        }
                        Play(action);
                    }
                }
                throw new Exception("Could not reach the Soldier's turn.");
            }

            Play(Find(soldier,CommandKind.BeginCampfireApproach));
            Walk(thief,0,1);
            for(int step=0;step<9;step++)Walk(soldier,1,0);
            var declaration=Find(soldier,CommandKind.DeclareCampfireOpening,
                c=>c.Target==foes[0]&&c.CampfireOpening.Intent.Kind==CommandKind.SniperShot);
            Require(session.PreviewShot(declaration)==null&&session.PreviewShot(declaration.CampfireOpening.Intent)==null,
                "A queued intent predicted a future shot.");
            Play(declaration);
            UntilSoldier();
            var opening=Find(soldier,CommandKind.SniperShot,c=>c.Target==foes[0]);
            Verify(opening,foes[0]);
            session=new CampfireSourceSession(saved:session.Save());
            Verify(Find(soldier,opening.Kind,c=>c.Target==foes[0]),foes[0]);
            Require(session.PreviewShot(opening)==null,"A different session's option crossed a restore at the same revision.");
            Play(Find(soldier,CommandKind.DiscardCampfireOpening));
            foreach(var kind in new[]{CommandKind.WarningShot,CommandKind.CoveringFire,CommandKind.AttackRepeatingCrossbow})
                Verify(Find(soldier,kind,c=>c.Target==foes[0]),foes[0]);
            Play(Find(soldier,CommandKind.AttackRepeatingCrossbow,c=>c.Target==foes[0]));
            Play(Find(soldier,CommandKind.DesignateOverwatch,c=>c.X==8&&c.Y==6));
            Play(Find(soldier,CommandKind.EndRegularTurn));
            UntilSoldier();
            Require(reaction,"Expected the Soldier to fire Overwatch.");
            foreach(var cell in new[]{(11,3),(10,4),(10,5)})
                Play(Find(soldier,CommandKind.TacticalStep,c=>c.X==cell.Item1&&c.Y==cell.Item2));
            Verify(Find(soldier,CommandKind.AttackRepeatingCrossbow,c=>c.Target==foes[2]),foes[2],true);
            var sniper=Find(soldier,CommandKind.SniperShot,c=>c.Target==foes[2]);
            Verify(sniper,foes[2],true);
            Play(sniper);
            var result=session.Capture().RangedAttacks.Last().Attack;
            Require(result.First==2&&result.Second==3&&result.Selected==2&&result.Modifier==5
                &&result.ArmorClass==11&&!result.Hit,"Disadvantage preview did not match the executed shot.");
        }
    }
}
#endif
