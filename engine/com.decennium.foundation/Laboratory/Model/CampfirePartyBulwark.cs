#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public static partial class CampfirePartyGuide
    {
        // Responses, the opening, rescue and the Paladin's limited support
        // actions have already had priority. Return only a currently offered
        // command and reassess on the next decision, including after a step.
        private static Command BulwarkAction(Snapshot s,Command[] choices,HashSet<string> seen,
            Command strike,Command end)
        {
            const string owner=CampfireSourceRosterContent.Paladin;
            var self=s.Actors.Single(a=>a.Id==owner);
            bool holding=SourceProtectiveRules.Available(s)&&s.Actors.Any(a=>a.Id!=owner
                &&CampfireSourceScenario.Party.Contains(a.Id)&&ActorLifeRules.CanAct(s,a.Id)
                &&SourceApproachSpatial.Within(s,self,a,5)&&ObservationGeometry.LineOfEffectClear(s,owner,a.Id));
            var visible=s.Actors.Where(a=>seen.Contains(a.Id)&&ActorLifeRules.CanAct(s,a.Id)).ToArray();
            if(visible.Length==0)return strike??(holding?end:null);
            // After spending the Action, hold the Cleric's line if the last
            // contact is near a healthy flanker. Join the fight
            // if any companion is already in melee.
            if(end!=null && visible.Length==1 && CampfireBastionProfile.IsSelected(s)
                && s.WorldIntervals.Single(i=>i.ActorId==owner).ActionSpent
                && s.Lives.Any(l=>l.ActorId==owner && l.Hp*2<=l.MaximumHp)
                && !SourceApproachSpatial.Within(s,self,visible[0],5)
                && s.Actors.Any(a=>a.Id==CampfireSourceRosterContent.Cleric && ActorLifeRules.CanAct(s,a.Id)
                    && SourceApproachSpatial.Within(s,self,a,5) && ObservationGeometry.LineOfEffectClear(s,owner,a.Id))
                && !s.Actors.Any(a=>a.Id!=owner && CampfireSourceScenario.Party.Contains(a.Id)
                    && s.Lives.Any(l=>l.ActorId==a.Id && !l.Dead) && SourceApproachSpatial.Within(s,a,visible[0],5))
                && s.Actors.Any(a=>a.Id!=owner && a.Id!=CampfireSourceRosterContent.Cleric
                    && CampfireSourceScenario.Party.Contains(a.Id) && ActorLifeRules.CanAct(s,a.Id)
                    && s.Lives.Any(l=>l.ActorId==a.Id && l.Hp*2>l.MaximumHp)
                    && SourceApproachSpatial.Within(s,a,visible[0],10)))return end;
            var engaged=visible.Where(a=>SourceApproachSpatial.Within(s,self,a,5)).ToArray();
            if(!s.TacticalMoves.Any(m=>m.ActorId==owner&&m.TurnOrdinal==s.Encounter.TurnOrdinal)){
                var step=BulwarkStep(s,choices,self,visible,engaged,strike);
                if(step!=null)return step;
            }
            // Stay on the line. A prospective offensive flank cannot justify
            // abandoning a companion or stepping into an opposing pincer.
            if(engaged.Length==0)return strike??(holding?end:null);
            var guard=choices.FirstOrDefault(c=>c.Kind==CommandKind.TakeGuard);
            if(guard==null)return strike??end;
            if(strike==null)return guard;
            var hp=s.Lives.Single(l=>l.ActorId==owner);
            if(engaged.Length<2||hp.Hp*2>hp.MaximumHp)return strike;
            // Don't trade a finishing swing or a Smite opportunity for Guard,
            // and never cycle Guard every turn in place of a real attack.
            if(s.SourceGuard!=null&&!s.Encounter.ObservedOrdinals.Any(i=>i>s.SourceGuard.TurnOrdinal
                &&i<s.Encounter.TurnOrdinal&&s.Encounter.ActorAt(i)==owner))return strike;
            if(TestOnlySharedWorldPolicy.SourceSmiteCanOffer(s,strike,false))return strike;
            return FinishingSwing(s,owner,strike)?strike:guard;
        }

        private static bool FinishingSwing(Snapshot s,string actor,Command strike)
        {
            if(strike==null)return false;
            var request=strike.Combat;
            return SourceMeleeWeaponRules.Resolve(s,actor,request.WeaponId,request.FeatureId,
                request.WeaponAbility,request.WeaponGripHands,out var weapon)!=null
                ||s.Lives.Single(l=>l.ActorId==strike.Target).Hp<=weapon.DieSides+weapon.DamageModifier;
        }

        // Judge exposure from the Paladin's known contacts. Opposed vectors
        // indicate a possible pincer, without querying either enemy's knowledge.
        private static Command BulwarkStep(Snapshot s,Command[] choices,ActorState self,
            ActorState[] visible,ActorState[] engaged,Command strike)
        {
            if(!visible.Any(a=>SourceApproachSpatial.Within(s,self,a,10)))return null;
            // A retained fractional entry pose is not the integer anchor.
            var origin=ObservationGeometry.Position(s,self.Id);
            if(origin.X!=new RuleQuantity(self.X)||origin.Y!=new RuleQuantity(self.Y))return null;
            bool Near(ActorState a,int x,int y,int feet=5)=>SourceApproachSpatial.WithinCell(s,a,x,y,feet);
            bool Adjacent(ActorState a,int x,int y)=>Near(a,x,y)&&ObservationGeometry.LineOfEffectClearFromCell(s,x,y,a.Id);
            var allies=s.Actors.Where(a=>a.Id!=self.Id&&CampfireSourceScenario.Party.Contains(a.Id)
                &&s.Lives.Any(l=>l.ActorId==a.Id&&!l.Dead)).ToArray();
            var keep=allies.Where(a=>SourceApproachSpatial.Within(s,self,a,5)
                &&ObservationGeometry.LineOfEffectClear(s,self.Id,a.Id)).ToArray();
            var healer=allies.FirstOrDefault(a=>a.Id==CampfireSourceRosterContent.Cleric
                &&ActorLifeRules.CanAct(s,a.Id)&&SourceApproachSpatial.Within(s,self,a,15)
                &&ObservationGeometry.LineOfEffectClear(s,self.Id,a.Id));
            var exposed=allies.Where(a=>a.Id==CampfireSourceRosterContent.Cleric
                ||s.Lives.Any(l=>l.ActorId==a.Id&&l.Hp*2<=l.MaximumHp)).ToArray();
            var points=visible.ToDictionary(a=>a.Id,a=>ObservationGeometry.Position(s,a.Id));
            (int pincers,int screen,int cover) Rank(int x,int y,ActorState[] close)
            {
                var tx=new RuleQuantity(x);var ty=new RuleQuantity(y);
                int pairs=0,cover=0;
                for(int i=0;i<close.Length;i++){
                    var from=points[close[i].Id];
                    var grade=CampfireTacticalProfile.Cover(s,from.X,from.Y,tx,ty);
                    cover+=new CoverResult(grade).DefenseBonus??0;
                    for(int j=0;j<i;j++){
                        var other=points[close[j].Id];
                        if(CampfirePositionRules.Opposed(from.X,from.Y,tx,ty,other.X,other.Y))pairs++;
                    }
                }
                // Screen an ally already under attack, or stand on the
                // approach between that ally and a visible enemy in reach.
                int guarded=exposed.Count(a=>{
                    if(!Adjacent(a,x,y))return false;
                    var ally=ObservationGeometry.Position(s,a.Id);
                    return close.Any(e=>SourceApproachSpatial.Within(s,e,a,5)
                        ||CampfirePositionRules.Opposed(points[e.Id].X,points[e.Id].Y,tx,ty,ally.X,ally.Y));
                });
                return (pairs,guarded,cover);
            }
            var here=Rank(self.X,self.Y,engaged);
            var best=here;
            // Break a four-way engagement near a Cleric who can still
            // afford a Rite. Rampart can do this slightly earlier if the
            // new square still holds at least two of those enemies. Pay
            // Disengage before leaving reach, then reassess the offered steps.
            bool flank=CampfireFlankProfile.IsSelected(s);
            var life=s.Lives.Single(l=>l.ActorId==self.Id);
            bool shifted=flank&&s.TacticalActors.Single(a=>a.ActorId==self.Id).DisengageTurn==s.Encounter.TurnOrdinal;
            var pay=choices.FirstOrDefault(c=>c.Kind==CommandKind.Disengage);
            bool early=life.Hp*2>life.MaximumHp;
            bool eligible=!early||CampfireRampartProfile.IsSelected(s)&&life.Hp*5<=life.MaximumHp*3;
            bool relief=flank&&here.pincers>0&&engaged.Length>=4&&healer!=null
                &&eligible&&(shifted||pay!=null&&!FinishingSwing(s,self.Id,strike))
                &&s.ResonancePools.Any(r=>r.ActorId==healer.Id&&r.Current>=2)
                &&!Adjacent(healer,self.X,self.Y);
            bool needPayment=false;
            Command selected=null;
            foreach(var step in choices.Where(c=>c.Kind==CommandKind.TacticalStep
                &&!CampfireHazardProfile.IsCell(s,c.X,c.Y)&&!ReturningToCell(s,self.Id,c)).OrderBy(c=>c.X).ThenBy(c=>c.Y)){
                int x=step.X,y=step.Y;
                // Leaving any visible enemy's reach could provoke an attack.
                bool leavesReach=engaged.Any(e=>!Near(e,x,y));
                if(leavesReach&&(!relief||!Adjacent(healer,x,y)))continue;
                if(keep.Any(a=>!Adjacent(a,x,y))
                    ||healer!=null&&(!Near(healer,x,y,15)||!ObservationGeometry.LineOfEffectClearFromCell(s,x,y,healer.Id)))continue;
                var close=visible.Where(e=>Adjacent(e,x,y)).ToArray();
                if(close.Length==0||engaged.Length!=0&&close.Any(e=>!engaged.Contains(e)))continue;
                if(!leavesReach&&strike!=null&&(!close.Any(e=>e.Id==strike.Target)
                    ||!ObservationRules.DirectSightAt(s,self.Id,strike.Target,
                        new ObservationPoint(new RuleQuantity(x),new RuleQuantity(y)),points[strike.Target])))continue;
                var next=Rank(x,y,close);
                if(leavesReach&&(next.pincers!=0||next.screen==0||early&&close.Length<2))continue;
                if(next.screen<here.screen||next.pincers>here.pincers)continue;
                if((engaged.Length==0&&selected==null)||next.pincers<best.pincers
                    ||next.pincers==best.pincers&&(next.screen>best.screen
                        ||next.screen==best.screen&&next.cover>best.cover)){
                    best=next;
                    selected=step;
                    needPayment=leavesReach&&!shifted;
                }
            }
            return needPayment?pay:selected;
        }
    }
}
#endif
