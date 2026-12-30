#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    // A player-side selector. The only return values are a currently offered
    // command or null (hand control back). The caller owns pacing and dispatch.
    public static partial class CampfirePartyGuide
    {
        public static bool Response(Command c)
            =>CampfireWardProfile.IsResponse(c.Kind)||c.Kind==CommandKind.RespondCommandStep||c.Kind==CommandKind.RespondOpportunityAttack
            ||c.Kind==CommandKind.RespondPress||c.Kind==CommandKind.ResolveKnockout
            ||c.Kind==CommandKind.ResolveMercifulSmite||c.Kind==CommandKind.AllocateMercifulSmiteHealing
            ||c.Kind==CommandKind.SelectMercyBeneficiaries||c.Kind==CommandKind.RespondOverwatch
            ||c.Kind==CommandKind.ResolveOverwatchRider||c.Kind==CommandKind.RespondInterpose;

        // Coordinate only against a visible, still-planned target. Never inspect
        // the Thief's Hide result or predict whether the strike will succeed.
        public static string SoldierBackstabMark(Snapshot s)
        {
            if(s?.Encounter==null||!CampfireWardProfile.IsSelected(s))return null;
            var plan=CampfireCoordination.BackstabPlan(s);
            return plan!=null&&CampfireApproachProfile.IsLocal(s,plan.Target)
                &&ObservationRules.CanSee(s,CampfireSourceRosterContent.Soldier,plan.Target)?plan.Target:null;
        }

        // Protect an ally's declared weapon target only while the first-turn
        // window is open. This is a warning about intent, never a forecast of
        // surprise, stealth, eligibility or a hit.
        public static string SoldierOpeningMark(Snapshot s)=>AlliedOpeningMark(s,CampfireSourceRosterContent.Soldier);

        private static string AlliedOpeningMark(Snapshot s,string observer)
        {
            if(s?.Encounter==null||!CampfireWardProfile.IsSelected(s))return null;
            var opening=s.SourceApproach?.Opening;
            if(opening?.Status!=SourceOpeningIntentStatus.Pending||s.SourceApproach.Entry==null)return null;
            var attack=opening.Intent;
            if(attack.Actor==observer||!CampfireSourceScenario.Party.Contains(attack.Actor)
                ||attack.Kind!=CommandKind.AttackMeleeWeapon&&attack.Kind!=CommandKind.AttackRepeatingCrossbow
                    &&attack.Kind!=CommandKind.SniperShot
                ||!CampfireSourceScenario.Enemies.Contains(attack.Target)
                ||!CampfireApproachProfile.IsLocal(s,attack.Target)||!ObservationRules.CanSee(s,observer,attack.Target))
                return null;
            var order=s.SourceApproach.Entry.Actors;
            var opener=order.Single(a=>a.ActorId==attack.Actor);
            var defender=order.Single(a=>a.ActorId==attack.Target);
            if(opener.FirstEndRevision!=0||defender.FirstEndRevision!=0
                ||defender.FirstTurnOrdinal<opener.FirstTurnOrdinal)return null;
            return CampfirePreparedOpening.Undisturbed(s,attack,opening.Revision)?attack.Target:null;
        }

        public static Command CombatAction(Snapshot s,string actor,IReadOnlyList<Command> offered)
        {
            if(s?.Encounter==null||!CampfireCompletionProfile.IsSelected(s)
                ||!CampfireSourceScenario.Party.Contains(actor)||offered==null)return null;
            var seen=new HashSet<string>(CampfireSourceScenario.Enemies.Where(id=>
                CampfireApproachProfile.IsLocal(s,id)&&ObservationRules.CanSee(s,actor,id)),StringComparer.Ordinal);
            var choices=offered.Where(c=>c.Actor==actor&&c.ExpectedRevision==s.Revision
                &&(!CampfireSourceScenario.Enemies.Contains(c.Target)||seen.Contains(c.Target))).ToArray();
            // A miss or a saved volley still spoils the strike. Retain the only
            // shot if there is no viable alternative. A reaction can be declined.
            Command safeVolley=null;
            void Protect(string mark)
            {
                if(mark==null)return;
                var clear=choices.Where(c=>c.Kind==CommandKind.SuppressionFire?!c.SuppressionFire.TargetIds.Contains(mark)
                    :!CampfireShotPreview.IsShot(c)||(c.Kind==CommandKind.RespondOverwatch
                        ?!s.OverwatchOffers.Any(o=>o.Id==c.Target&&o.OwnerId==actor
                            &&o.Status==OverwatchOfferStatus.Pending&&o.TargetId==mark)
                        :c.Target!=mark)).ToArray();
                // Volleys carry a recipient set, not a single Command.Target.
                // Keep a usable fallback even below the usual group-size threshold.
                if(clear.Length<choices.Length){
                    bool otherShot=clear.Any(c=>c.Kind==CommandKind.RespondOverwatch&&!c.Combat.Choice
                        ||CampfireShotPreview.IsShot(c)&&s.Lives.Any(l=>l.ActorId==c.Target&&l.Hp>0));
                    var fallback=otherShot?null:clear.Where(c=>c.Kind==CommandKind.SuppressionFire
                            &&c.SuppressionFire.TargetIds.All(id=>seen.Contains(id)&&s.Lives.Any(l=>l.ActorId==id&&l.Hp>0)))
                        .OrderByDescending(c=>c.SuppressionFire.TargetIds.Length).FirstOrDefault();
                    if(otherShot||fallback!=null){choices=clear;safeVolley=fallback;}
                }
            }
            if(actor==CampfireSourceRosterContent.Soldier){
                // Prefer preserving both. When they conflict keep the Backstab
                // and its previously selected fallback ahead of the opening.
                Protect(SoldierBackstabMark(s));
                Protect(SoldierOpeningMark(s));
            }
            // Preserve all support choices and the only usable Smite. Never
            // substitute the Soldier's field of view for the Cleric's own.
            else if(actor==CampfireSourceRosterContent.Cleric&&choices.Any(c=>c.Kind==CommandKind.UseDivineSmite)
                &&AlliedOpeningMark(s,actor) is string reserved
                &&choices.Any(c=>c.Kind==CommandKind.UseDivineSmite&&c.Target!=reserved&&seen.Contains(c.Target)
                    &&s.Lives.Any(l=>l.ActorId==c.Target&&!l.Dead&&l.Hp>0)))
                choices=choices.Where(c=>c.Kind!=CommandKind.UseDivineSmite||c.Target!=reserved).ToArray();
            if(choices.Length==0)return null;
            bool coordinated=CampfireCoordinatedProfile.IsSelected(s);
            Command First(CommandKind kind)=>choices.FirstOrDefault(c=>c.Kind==kind);
            if(choices.Any(Response)){
                var answers=choices.Where(Response).ToArray();
                if(CampfireSentinelProfile.IsSelected(s)){
                    var shift=SentinelStepResponse(s,actor,answers,seen);
                    if(shift!=null)return shift;
                }
                if(s.SourceWard?.ShieldPending==true){
                    var ward=First(CommandKind.CastShield);
                    if(ward!=null){
                        var life=s.Lives.Single(l=>l.ActorId==ward.Target);
                        int balance=s.ResonancePools.Single(p=>p.ActorId==actor).Current-TestOnlySharedWorldPolicy.WardCost(s,ward.Kind);
                        // Decide before the roll. Keep healing in reserve except at imminent collapse.
                        if(life.Hp>0&&life.Hp<=10&&balance>=0&&ExistingArmorBonus(s,ward.Target)<5
                            &&(balance>=HealingReserve(s)||life.Hp<=5))
                            return ward;
                    }
                    return First(CommandKind.DeclineShield);
                }
                if(coordinated&&actor==CampfireSourceRosterContent.Thief&&(CampfireCoordination.BackstabPlan(s)!=null
                    ||CampfireShadeProfile.IsSelected(s)&&(SourceThiefRules.Vanished(s)||SourceThiefRules.AttemptedHide(s)))){
                    // An optional swing before the planned strike is substantive.
                    var wait=answers.FirstOrDefault(c=>c.Kind==CommandKind.RespondOpportunityAttack&&!c.Combat.Choice);
                    if(wait!=null)return wait;
                }
                if(CampfireProtectiveProfile.IsSelected(s)&&actor==CampfireSourceRosterContent.Paladin){
                    var offer=s.SourceProtective?.Pending;
                    if(offer!=null){
                        // Interpose once while the transfer leaves the Paladin standing.
                        var protect=s.Lives.Single(l=>l.ActorId==actor).Hp>offer.Amount;
                        return answers.FirstOrDefault(c=>c.Kind==CommandKind.RespondInterpose
                            &&c.Target==offer.AttackId&&c.X==(protect?1:0));
                    }
                    // Reserve this Reaction for a hit on an adjacent companion.
                    if(SourceProtectiveRules.Available(s)&&(!coordinated||CampfireSourceScenario.Party.Any(id=>
                        id!=actor&&ActorLifeRules.CanAct(s,id)&&SourceApproachSpatial.DistanceFeet(s,actor,id)<=new RuleQuantity(5)))){
                        var reserve=answers.FirstOrDefault(c=>c.Kind==CommandKind.RespondOpportunityAttack&&!c.Combat.Choice);
                        if(reserve!=null)return reserve;
                    }
                }
                var divine=DivineAction(s,actor,answers);
                if(divine!=null)return divine;
                var movement=TestOnlyClubAttackPolicy.PendingMove(s);
                bool exposed=movement!=null&&seen.Contains(movement.ActorId);
                var reactions=answers.Where(c=>c.Kind==CommandKind.RespondOpportunityAttack||c.Kind==CommandKind.RespondOverwatch);
                var reaction=reactions.Where(c=>!c.Combat.Choice
                    ||(c.Kind==CommandKind.RespondOpportunityAttack?exposed:s.OverwatchOffers.Any(o=>
                        o.Id==c.Target&&o.OwnerId==actor&&o.Status==OverwatchOfferStatus.Pending&&seen.Contains(o.TargetId))))
                    .OrderByDescending(c=>c.Combat.Choice)
                    .ThenByDescending(c=>c.Combat.WeaponAbility==CharacterAbility.Dexterity&&actor==CampfireSourceRosterContent.Thief)
                    .ThenByDescending(c=>c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome).FirstOrDefault();
                if(reaction!=null)return reaction;
                if(coordinated&&actor==CampfireSourceRosterContent.Soldier){
                    var hit=s.OverwatchRiderChoices.FirstOrDefault(r=>r.OwnerId==actor
                        &&r.Status==OverwatchRiderChoiceStatus.Pending&&seen.Contains(r.TargetId));
                    if(hit!=null){
                        var control=SourceApproachSpatial.DistanceFeet(s,actor,hit.TargetId)<=new RuleQuantity(5)?
                            OverwatchRider.Push:OverwatchRider.Snare;
                        var selected=answers.FirstOrDefault(c=>c.Kind==CommandKind.ResolveOverwatchRider&&c.OverwatchRider==control);
                        if(selected!=null)return selected;
                    }
                }
                return answers.FirstOrDefault(c=>c.Kind==CommandKind.ResolveOverwatchRider&&c.OverwatchRider==OverwatchRider.Bleed)
                    ??First(CommandKind.ResolveOverwatchRider)
                    ??answers.FirstOrDefault(c=>(c.Kind==CommandKind.RespondPress||c.Kind==CommandKind.RespondCommandStep
                        ||c.Kind==CommandKind.ResolveKnockout)&&!c.Combat.Choice);
            }
            var finish=First(CommandKind.EndFixedEncounter);
            if(finish!=null)return finish;
            if(actor!=s.Encounter.CurrentActor||CampfireSourceSession.HasPendingResponse(s))return null;
            var me=s.Lives.Single(l=>l.ActorId==actor);
            var end=First(CommandKind.EndRegularTurn);
            if(me.Dead||me.Hp<=0)return end;
            var stances=choices.Where(c=>c.Kind==CommandKind.SelectCombatStance).ToArray();
            if(stances.Length>0){
                var stance=actor==CampfireSourceRosterContent.Thief&&me.Hp*2>me.MaximumHp?CombatStance.Aggressive:CombatStance.Guarded;
                // Focused blocks the very reaction the Soldier prepared.
                if(!coordinated&&CampfireScoutedProfile.IsSelected(s)&&actor==CampfireSourceRosterContent.Soldier
                    &&seen.Count>0)stance=CombatStance.Focused;
                if(coordinated&&!CampfireSentinelProfile.IsSelected(s)&&actor==CampfireSourceRosterContent.Soldier&&seen.Count>0&&me.Hp*2>me.MaximumHp
                    &&seen.All(id=>SourceApproachSpatial.DistanceFeet(s,actor,id)>new RuleQuantity(15)))
                    stance=CombatStance.Aggressive;
                return stances.FirstOrDefault(c=>c.Combat.Stance==(int)stance)??stances[0];
            }
            var stand=First(CommandKind.StandFromProne);
            if(stand!=null)return stand;
            // A revived companion may have dropped their own weapon. Use
            // only a legal pickup, leaving stowed gear and shields alone.
            if(CampfireContinuationProfile.IsSelected(s)){
                var pickup=choices.FirstOrDefault(c=>c.Kind==CommandKind.HandleMeleeWeapon
                    &&c.Inventory?.Handling==HandlingKind.Pickup&&s.PortableEquipment.Any(i=>i.OwnerId==actor&&i.Id==c.Target));
                if(pickup!=null)return pickup;
            }
            var opening=s.SourceApproach.Opening;
            if(opening?.Status==SourceOpeningIntentStatus.Pending&&opening.Intent.Actor==actor)return null;
            if(coordinated){
                if(actor==CampfireSourceRosterContent.Thief&&CampfireShadeProfile.IsSelected(s))
                    return ShadeAction(s,choices,seen)??end;
                if(actor==CampfireSourceRosterContent.Soldier&&CampfireTeamProfile.IsSelected(s)&&OutOfBolts(s))
                    return SidearmAction(s,choices,seen)??end;
                var positioning=actor==CampfireSourceRosterContent.Soldier&&CampfireSentinelProfile.IsSelected(s)
                    ?SentinelPosition(s,actor,choices):CoordinatedAction(s,actor,choices,seen);
                if(positioning!=null)return positioning;
            }
            if(actor==CampfireSourceRosterContent.Soldier&&CampfireSentinelProfile.IsSelected(s)){
                var order=SentinelSupport(s,choices,seen)??MartialAction(s,actor,choices)??safeVolley;
                if(order!=null)return order;
                // Never walk into a visible melee as a substitute for shooting.
                // With no contacts, retain the ordinary search and end-turn path.
                if(seen.Any(id=>ActorLifeRules.CanAct(s,id)))
                    return First(CommandKind.ReloadRepeatingCrossbow)??end;
            }
            var role=DivineAction(s,actor,choices)??MartialAction(s,actor,choices);
            if(actor==CampfireSourceRosterContent.Paladin && role?.Kind==CommandKind.UseLayOnHands
                && role.Target==actor && CampfireRampartProfile.IsSelected(s)
                && First(CommandKind.TakeGuard) is Command guardAction && HoldShieldLine(s,seen))
                return guardAction;
            if(role!=null)return ImproveFiringLane(s,role,choices);
            if(safeVolley!=null)return safeVolley;
            if(actor==CampfireSourceRosterContent.Cleric&&CampfireMedicProfile.IsSelected(s)&&end!=null){
                var supportStep=SupportStep(s,actor,choices,seen);
                if(supportStep!=null)return supportStep;
            }
            // Hold the back line while the armored screen is up. If the front
            // collapses, close the gap or help finish the encounter as usual.
            if(CampfireScoutedProfile.IsSelected(s)&&actor==CampfireSourceRosterContent.Cleric&&end!=null
                &&s.Lives.Any(l=>l.ActorId==CampfireSourceRosterContent.Paladin&&!l.Dead&&l.Hp>0)){
                var guard=s.Actors.Single(x=>x.Id==CampfireSourceRosterContent.Paladin);
                var healer=s.Actors.Single(x=>x.Id==actor);
                long Gap(int x,int y)=>WorldSpatialQueries.DistanceInCells(x,y,guard.X,guard.Y);
                if(Gap(healer.X,healer.Y)>4&&(!coordinated||!seen.Any(id=>SourceApproachSpatial.DistanceFeet(s,actor,id)<=new RuleQuantity(5)))){
                    var follow=choices.Where(c=>c.Kind==CommandKind.TacticalStep&&!CampfireHazardProfile.IsCell(s,c.X,c.Y)
                        &&Gap(c.X,c.Y)<Gap(healer.X,healer.Y)&&!s.Actors.Any(a=>seen.Contains(a.Id)
                            &&WorldSpatialQueries.DistanceInCells(c.X,c.Y,a.X,a.Y)<=1))
                        .OrderBy(c=>Gap(c.X,c.Y)).ThenBy(c=>c.X).ThenBy(c=>c.Y).FirstOrDefault();
                    if(follow!=null)return follow;
                }
                if(!choices.Any(c=>c.Kind==CommandKind.AttackMeleeWeapon&&seen.Contains(c.Target)))return end;
            }
            var strike=choices.Where(c=>c.Kind==CommandKind.AttackMeleeWeapon&&seen.Contains(c.Target)
                    &&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome)
                .OrderByDescending(c=>c.Combat.WeaponAbility==CharacterAbility.Dexterity&&actor==CampfireSourceRosterContent.Thief)
                .ThenBy(c=>s.Lives.Single(l=>l.ActorId==c.Target).Hp==0)
                .ThenBy(c=>s.Lives.Single(l=>l.ActorId==c.Target).Hp)
                .ThenBy(c=>c.Target,StringComparer.Ordinal).FirstOrDefault();
            if(actor==CampfireSourceRosterContent.Paladin&&CampfireBulwarkProfile.IsSelected(s)
                &&SourceProtectiveRules.ShieldBonus(s)>0){
                var defense=BulwarkAction(s,choices,seen,strike,end);
                if(defense!=null)return defense;
            }
            if(strike!=null)return ImproveFiringLane(s,strike,choices);
            if(actor==CampfireSourceRosterContent.Cleric&&(!CampfireWardProfile.IsSelected(s)
                ||!s.WorldIntervals.Single(i=>i.ActorId==actor).ActionSpent)){
                var draw=choices.FirstOrDefault(c=>c.Kind==CommandKind.HandleMeleeWeapon&&c.Inventory.Handling==HandlingKind.Retrieve);
                if(draw!=null)return draw;
            }
            var step=NextStep(s,actor,choices,seen);
            if(step!=null)return step;
            if(actor==CampfireSourceRosterContent.Soldier&&CampfireContinuationProfile.IsSelected(s))
                return First(CommandKind.ReloadRepeatingCrossbow)??end;
            return end;
        }

        // After urgent support and attacks, take at most one safer step. Do not
        // abandon an adjacent enemy, a protected ally or a current Chant listener.
        private static Command SupportStep(Snapshot s,string actor,Command[] choices,HashSet<string> seen)
        {
            if(s.TacticalMoves.Any(m=>m.ActorId==actor&&m.TurnOrdinal==s.Encounter.TurnOrdinal))return null;
            var enemies=s.Actors.Where(a=>seen.Contains(a.Id)&&ActorLifeRules.CanAct(s,a.Id)).ToArray();
            var me=s.Actors.Single(a=>a.Id==actor);
            bool Near(ActorState a,int x,int y,int feet)=>SourceApproachSpatial.WithinCell(s,a,x,y,feet);
            if(enemies.Any(e=>Near(e,me.X,me.Y,5)))return null;
            var allies=s.Actors.Where(a=>a.Id!=actor&&CampfireSourceScenario.Party.Contains(a.Id)
                &&s.Lives.Any(l=>l.ActorId==a.Id&&!l.Dead)).ToArray();
            var tank=allies.FirstOrDefault(a=>a.Id==CampfireSourceRosterContent.Paladin);
            if(tank==null||!ActorLifeRules.CanAct(s,tank.Id))return null;
            int Exposure(int x,int y)=>enemies.Count(e=>Near(e,x,y,10));
            bool Covers(ActorState a,int x,int y)=>Near(a,x,y,15)&&ObservationGeometry.LineOfEffectClearFromCell(s,x,y,a.Id);
            int pressure=Exposure(me.X,me.Y);
            bool inReach=Covers(tank,me.X,me.Y);
            if(pressure==0&&inReach)return null;
            var keep=allies.Where(a=>Covers(a,me.X,me.Y)
                &&(a==tank||SourceChantRules.Recipient(s,a.Id)||s.Lives.Any(l=>l.ActorId==a.Id&&l.Hp<l.MaximumHp))).ToArray();
            return choices.Where(c=>c.Kind==CommandKind.TacticalStep&&!CampfireHazardProfile.IsCell(s,c.X,c.Y)
                    &&!enemies.Any(e=>Near(e,c.X,c.Y,5))&&Covers(tank,c.X,c.Y)
                    &&keep.All(a=>Covers(a,c.X,c.Y))
                    &&(Near(tank,c.X,c.Y,10)||!Near(tank,me.X,me.Y,10))
                    &&(inReach?Exposure(c.X,c.Y)<pressure:Exposure(c.X,c.Y)<=pressure))
                .OrderBy(c=>Exposure(c.X,c.Y)).ThenByDescending(c=>allies.Count(a=>Covers(a,c.X,c.Y)))
                .ThenBy(c=>c.X).ThenBy(c=>c.Y).FirstOrDefault();
        }

        // One optional paid step to improve an already admitted attack. Never
        // chase an unseen contact, give up an opening or leave an engaged foe.
        // The next decision must rediscover both target and attack from scratch.
        internal static Command ImproveFiringLane(Snapshot s,Command attack,Command[] choices)
        {
            if(!CampfireTacticalProfile.IsSelected(s)||attack==null||attack.ExpectedRevision!=s.Revision
                ||s.Encounter?.CurrentActor!=attack.Actor||!choices.Contains(attack))return attack;
            bool shot=CampfireShotPreview.IsShot(attack),spell=attack.Kind==CommandKind.UseDivineSmite;
            if(!shot&&!spell&&attack.Kind!=CommandKind.AttackMeleeWeapon)return attack;
            string actor=attack.Actor,target=attack.Target;
            if(s.SourceApproach.Opening?.Status==SourceOpeningIntentStatus.Pending&&s.SourceApproach.Opening.Intent.Actor==actor
                ||s.TacticalMoves.Any(m=>m.ActorId==actor&&m.TurnOrdinal==s.Encounter.TurnOrdinal)
                ||!ObservationRules.CanSee(s,actor,target)||!ActorLifeRules.CanAct(s,target))return attack;
            // Keep an available Interpose and take the admitted sword attack in place.
            // A paid step for a better flank can put the protected ally out of reach.
            if(actor==CampfireProtectiveProfile.OwnerId&&CampfireWardProfile.IsSelected(s)
                &&CampfireSourceScenario.Party.Any(id=>SourceProtectiveRules.CanProtect(s,target,id)))return attack;
            var origin=ObservationGeometry.Position(s,actor);
            var foe=ObservationGeometry.Position(s,target);
            int Merit(CombatCover grade,bool coordinated)
            {
                if(grade==CombatCover.Total)return int.MinValue;
                if(shot&&grade==CombatCover.Half&&CampfireWeaponPosition.HasSteadyAim(s,actor))grade=CombatCover.None;
                return (coordinated?2:0)-new CoverResult(grade).DefenseBonus.Value;
            }
            var current=CampfireTacticalProfile.Cover(s,origin.X,origin.Y,foe.X,foe.Y);
            int best=Merit(current,!spell&&CampfirePositionRules.Pincer(s,actor,target,shot));
            if(best==(spell?0:2))return attack;
            var nearby=s.Actors.Where(a=>CampfireSourceScenario.Enemies.Contains(a.Id)
                &&ObservationRules.CanSee(s,actor,a.Id)&&ActorLifeRules.CanAct(s,a.Id)).ToArray();
            var self=s.Actors.Single(a=>a.Id==actor);
            var held=nearby.Where(a=>SourceApproachSpatial.Within(s,self,a,5)).ToArray();
            if((shot||spell)&&held.Length>0)return attack;
            Command choice=attack;
            foreach(var step in choices.Where(c=>c.Kind==CommandKind.TacticalStep&&c.Actor==actor
                &&c.ExpectedRevision==s.Revision&&!CampfireHazardProfile.IsCell(s,c.X,c.Y)).OrderBy(c=>c.X).ThenBy(c=>c.Y)){
                bool InReach(ActorState enemy)=>SourceApproachSpatial.WithinCell(s,enemy,step.X,step.Y,5);
                if(held.Any(e=>!InReach(e))||nearby.Any(e=>InReach(e)&&!held.Contains(e)))continue;
                var candidate=new ObservationPoint(new RuleQuantity(step.X),new RuleQuantity(step.Y));
                if(!ObservationRules.DirectSightAt(s,actor,target,candidate,foe)
                    ||!ObservationGeometry.LineOfEffectClearFromCell(s,step.X,step.Y,target)
                    ||spell&&!SourceApproachSpatial.WithinCell(s,s.Actors.Single(a=>a.Id==target),step.X,step.Y,60))continue;
                var grade=CampfireTacticalProfile.Cover(s,candidate.X,candidate.Y,foe.X,foe.Y);
                int value=Merit(grade,!spell&&CampfirePositionRules.Potential(s,actor,target,shot,step.X,step.Y));
                if(value<=best)continue;
                best=value;choice=step;
            }
            return choice;
        }

        // Route to an adjacent square using known terrain and visible occupancy.
        // Without sight, regroup with an isolated ally or approach the
        // public landmark. Never seek an unseen actor.
        private static Command NextStep(Snapshot s,string actor,Command[] choices,HashSet<string> seen)
        {
            var steps=choices.Where(c=>c.Kind==CommandKind.TacticalStep&&!CampfireHazardProfile.IsCell(s,c.X,c.Y)).ToArray();
            if(steps.Length==0)return null;
            var me=s.Actors.Single(a=>a.Id==actor);
            var known=s.Actors.Where(a=>seen.Contains(a.Id)||CampfireSourceScenario.Party.Contains(a.Id)).ToArray();
            var occupied=new HashSet<(int,int)>(known.Where(a=>a.Id!=actor).Select(a=>(a.X,a.Y)));
            var targets=known.Where(a=>seen.Contains(a.Id)&&s.Lives.Any(l=>l.ActorId==a.Id&&!l.Dead&&l.Hp>0))
                .Select(a=>(x:a.X,y:a.Y)).ToArray();
            if(CampfireContinuationProfile.IsSelected(s)){
                steps=steps.Where(c=>!ReturningToCell(s,actor,c)).ToArray();
                if(targets.Length==0){
                    var rally=known.Where(a=>a.Id!=actor&&CampfireSourceScenario.Party.Contains(a.Id)&&ActorLifeRules.CanAct(s,a.Id))
                        .OrderBy(a=>WorldSpatialQueries.DistanceInCells(me.X,me.Y,a.X,a.Y)).ThenBy(a=>a.Id,StringComparer.Ordinal).FirstOrDefault();
                    if(rally!=null&&WorldSpatialQueries.DistanceInCells(me.X,me.Y,rally.X,rally.Y)>3)
                        targets=new[]{(rally.X,rally.Y)};
                }
            }
            if(targets.Length==0)targets=new[]{(CampfireApproachProfile.FireX(s),CampfireApproachProfile.FireY(s))};
            bool Adjacent(int x,int y)=>targets.Any(t=>WorldSpatialQueries.DistanceInCells(x,y,t.x,t.y)<=1);
            if(Adjacent(me.X,me.Y))return null;
            long Distance(int x,int y)=>targets.Min(t=>WorldSpatialQueries.CardinalDistance(x,y,t.x,t.y));
            var queue=new Queue<(int x,int y,Command first)>();
            var reached=new HashSet<(int,int)>{(me.X,me.Y)};
            foreach(var c in steps.OrderBy(c=>Distance(c.X,c.Y)).ThenBy(c=>c.X).ThenBy(c=>c.Y))
                if(reached.Add((c.X,c.Y)))queue.Enqueue((c.X,c.Y,c));
            while(queue.Count>0){
                var cell=queue.Dequeue();
                if(Adjacent(cell.x,cell.y))return cell.first;
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){
                    int x=cell.x+dx,y=cell.y+dy;
                    if(!CampfireApproachProfile.SupportsAnchor(x,y)||CampfireHazardProfile.IsCell(s,x,y)
                        ||occupied.Contains((x,y))||reached.Contains((x,y)))continue;
                    if(!PlanarCombatGeometry.NeighborPassesCornerRule(new CombatCell(cell.x,cell.y),new CombatCell(x,y),
                        !CampfireApproachProfile.SupportsAnchor(x,cell.y),!CampfireApproachProfile.SupportsAnchor(cell.x,y)))continue;
                    reached.Add((x,y));queue.Enqueue((x,y,cell.first));
                }
            }
            return null;
        }
    }
}
#endif
