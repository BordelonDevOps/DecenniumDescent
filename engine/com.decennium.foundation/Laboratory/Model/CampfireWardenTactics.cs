#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using static Decennium.Foundation.CampfireApproachProfile;
using static Decennium.Foundation.Laboratory.WorldSpatialQueries;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Campfire-only decisions over the current warden's admitted commands.
    /// No group knowledge, reserved destinations, authored hits or changes to legality.</summary>
    public static class CampfireWardenTactics
    {
        // The named duties and six posts come from the waystation encounter.
        // A post is a navigation reference only. There is no loot, cover or lair grant.
        private static readonly string[] Duty={"Watch leader","Main watch","Side watch",
            "Provision keeper","Relief watch","Cargo watch"};

        private sealed class Contact
        {
            public string Id;
            public int X,Y;
            public bool Down,Control,Penalty,Visible,Pincer,Guarded,Covering,Engaged,ThreatensAlly;
            public ObservationPoint Position;
        }

        private static bool ControlsMovement(Snapshot s,string observer,string target) =>
            s.SuppressionSlows.Any(x=>x.TargetActorId==observer&&x.SourceActorId==target
                &&x.Status==SuppressionSlowStatus.Active&&s.WorldSchedule.ProcessedSlot<=x.ExpirySlot)
            ||s.OverwatchRiderChoices.Any(x=>x.TargetId==observer&&x.OwnerId==target
                &&x.Choice==OverwatchRider.Snare&&x.Status==OverwatchRiderChoiceStatus.Resolved
                &&s.Encounter.TurnOrdinal<=x.ExpiresAfterTurnOrdinal);

        public static Command Choose(Snapshot s,string actor,IReadOnlyList<Command> options,out string reason)
        {
            reason="No warden decision";
            if(!CampfirePincerProfile.IsSelected(s)||s.Encounter?.CurrentActor!=actor||!Enemies.Contains(actor))return null;
            var legal=options.Where(c=>c.Actor==actor&&c.ExpectedRevision==s.Revision).ToArray();
            int role=0;
            while(Enemies[role]!=actor)role++;
            string duty=Duty[role]+" · ";
            var self=s.Actors.Single(a=>a.Id==actor);
            var stances=legal.Where(c=>c.Kind==CommandKind.SelectCombatStance).ToArray();
            if(stances.Length!=0) {
                bool immediate=s.Actors.Any(b=>Party.Contains(b.Id)&&ObservationRules.CanSee(s,actor,b.Id)
                    &&SourceApproachSpatial.Within(s,self,b,5)
                    &&s.Lives.Any(l=>l.ActorId==b.Id&&!l.Dead&&!l.Prone)&&!ActorLifeRules.ZeroHpUnconscious(s,b.Id));
                var preferred=immediate?CombatStance.Aggressive:CombatStance.Guarded;
                var stance=stances.OrderByDescending(c=>c.Combat.Stance==(int)preferred)
                    .ThenBy(c=>c.Combat.Stance).ThenBy(c=>c.Id,StringComparer.Ordinal).First();
                reason=duty+((CombatStance)stance.Combat.Stance)+(immediate?" · immediate contact":" · defend approach");
                return stance;
            }
            var stand=legal.FirstOrDefault(c=>c.Kind==CommandKind.StandFromProne);
            if(stand!=null){reason=duty+"stand";return stand;}
            var end=legal.FirstOrDefault(c=>c.Kind==CommandKind.EndRegularTurn);
            if(TestOnlyClubAttackPolicy.ActionSpent(s)){reason=duty+"hold after action";return end;}
            var attacks=legal.Where(c=>c.Kind==CommandKind.AttackCreatureFeature
                &&c.Combat?.Knockout==AttackKnockoutMode.OrdinaryOutcome).ToArray();
            var steps=legal.Where(c=>c.Kind==CommandKind.TacticalStep
                &&(c.X!=FireX(s)||c.Y!=FireY(s))).ToArray();
            if(steps.Length==0&&attacks.Length==0){reason=duty+"no strike or safe step";return end;}

            bool tactical=CampfireTacticalProfile.IsSelected(s);
            const string paladin=CampfireSourceRosterContent.Paladin;
            bool seesPaladin=tactical&&ObservationRules.CanSee(s,actor,paladin);
            var contacts=new List<Contact>();
            var occupied=new bool[Width,Height];
            foreach(var body in s.Actors) {
                if(body.Id==actor)continue;
                bool visible=ObservationRules.CanSee(s,actor,body.Id);
                if(!visible&&!ObservationRules.LocationKnown(s,actor,body.Id))continue;
                occupied[body.X,body.Y]=true;
                if(!Party.Contains(body.Id))continue;
                // Life and control evidence require current sight. A known location
                // alone does not disclose whether someone fell or inflicted a slow.
                if(visible&&s.Lives.Any(l=>l.ActorId==body.Id&&l.Dead))continue;
                contacts.Add(new Contact{Id=body.Id,X=body.X,Y=body.Y,Visible=visible,
                    Position=tactical?ObservationGeometry.Position(s,body.Id):default,
                    Down=visible&&ActorLifeRules.ZeroHpUnconscious(s,body.Id),
                    Control=visible&&ControlsMovement(s,actor,body.Id),
                    Penalty=(!tactical||seesPaladin)&&SourceGuardianRules.Disadvantage(s,actor,body.Id)});
            }

            bool coordinated=CampfireCoordinatedProfile.IsSelected(s);
            if(coordinated){
                // Read only a visible drawn weapon and visible nearby bodies.
                // Never check a hero's remaining Reaction or hidden ability use.
                var allies=s.Actors.Where(a=>a.Id!=actor&&Enemies.Contains(a.Id)
                    &&ObservationRules.CanSee(s,actor,a.Id)&&!ActorLifeRules.ZeroHpUnconscious(s,a.Id)
                    &&!s.Lives.Single(l=>l.ActorId==a.Id).Dead).ToArray();
                foreach(var t in contacts.Where(x=>x.Visible&&!x.Down)){
                    var body=s.Actors.Single(a=>a.Id==t.Id);
                    var life=s.Lives.Single(l=>l.ActorId==t.Id);
                    if(life.Prone||!s.MeleeWeaponReadiness.Any(w=>w.Kind==WeaponReadinessKind.Held
                        &&life.HeldItems.Contains(w.ItemId)))continue;
                    bool InReach(ActorState a)=>SourceApproachSpatial.Within(s,a,body,5)
                        &&ObservationGeometry.LineOfEffectClear(s,a.Id,t.Id)
                        &&CampfireTacticalProfile.Cover(s,a.Id,t.Id)!=CombatCover.Total;
                    t.Engaged=InReach(self);
                    t.ThreatensAlly=allies.Any(InReach);
                }
            }

            if(tactical&&attacks.Length!=0){
                bool stance=seesPaladin&&SourceProtectiveRules.Active(s);
                bool seesSoldier=contacts.Any(t=>t.Id==CampfireSourceRosterContent.Soldier&&t.Visible);
                foreach(var t in contacts){
                    if(!t.Visible||!attacks.Any(a=>a.Target==t.Id))continue;
                    // Estimate interference from visible stance and proximity.
                    // Do not query the protector's unspent reaction or private choices.
                    t.Guarded=stance&&t.Id!=paladin&&SourceApproachSpatial.DistanceFeet(s,paladin,t.Id)<=new RuleQuantity(5)
                        &&ObservationGeometry.LineOfEffectClear(s,paladin,t.Id);
                    t.Covering=seesSoldier&&SoldierTacticalFeatures.ForAttack(s,actor,t.Id).CoveringFirePenalty>0;
                    t.Pincer=CampfirePositionRules.Pincer(s,actor,t.Id,false);
                }
            }
            int homeX=StartX(actor),homeY=StartY(actor);
            long AtPost(Contact t)=>CardinalDistance(homeX,homeY,t.X,t.Y);
            var strike=(from c in attacks join t in contacts on c.Target equals t.Id
                select new {Action=c,Target=t})
                .OrderBy(x=>x.Target.Down).ThenBy(x=>x.Target.Penalty)
                .ThenBy(x=>x.Target.Covering).ThenByDescending(x=>x.Target.Pincer).ThenBy(x=>x.Target.Guarded)
                .ThenByDescending(x=>coordinated&&x.Target.Visible).ThenByDescending(x=>x.Target.Engaged)
                .ThenByDescending(x=>x.Target.ThreatensAlly)
                .ThenByDescending(x=>x.Target.Control).ThenBy(x=>AtPost(x.Target))
                .ThenBy(x=>x.Target.Id,StringComparer.Ordinal).ThenBy(x=>x.Action.Id,StringComparer.Ordinal).FirstOrDefault();
            if(strike!=null) {
                var t=strike.Target;
                reason=duty+(t.Control?"strike movement controller":t.Penalty?"strike despite Challenge":
                    (!tactical||seesPaladin)&&SourceGuardianRules.Challenged(s,actor)&&t.Id==paladin?
                    "strike challenger":"strike local threat")+" · "+t.Id+(t.Pincer?" · coordinated pincer":"");
                if(!t.Penalty&&contacts.Any(a=>a.Penalty&&attacks.Any(c=>c.Target==a.Id))&&tactical)reason+=" · heed Challenge";
                if(!t.Guarded&&contacts.Any(a=>a.Guarded))reason+=" · avoid Protective Stance";
                if(!t.Covering&&contacts.Any(a=>a.Covering))reason+=" · avoid Covering Fire penalty";
                if(t.Engaged)reason+=" · engaged in melee";
                if(t.ThreatensAlly)reason+=" · protect nearby guard";
                return strike.Action;
            }

            // Do not abandon contact and draw an opportunity attack in order
            // to pursue a different front after spending the attack.
            bool upright=contacts.Any(t=>!t.Down);
            var targets=contacts.Where(t=>!upright||!t.Down).ToArray();
            long Range(Contact t)=>DistanceInCells(self.X,self.Y,t.X,t.Y);
            if(steps.Length==0||targets.Any(t=>coordinated?t.Engaged:
                tactical?t.Visible&&SourceApproachSpatial.DistanceFeet(s,actor,t.Id)<=new RuleQuantity(5):Range(t)<=1)){
                reason=duty+"hold contact";return end;
            }

            // Watch and stores stay oriented toward their post's side of the
            // fire. The leader covers the central approach. Relief closes the
            // nearest breach. A guard without a local contact can reinforce.
            bool OwnSide(Contact t)=>Math.Sign(homeX-FireX(s))==Math.Sign(t.X-FireX(s));
            // The provision and cargo keepers guard objectives. A sighting
            // across camp is not a breach. Intercept at the supplies, or help
            // the neighboring passage when a contact can reach its post in
            // melee. Never leave an immediate fight to run back to supplies.
            bool keeper=role==3||role==5;
            string passage=role==3?Enemies[2]:Enemies[1];
            bool Threatens(Contact t,int x,int y)=>DistanceInCells(x,y,t.X,t.Y)<=1;
            bool AtStores(Contact t)=>Threatens(t,homeX,homeY);
            if(keeper)
                targets=targets.Where(t=>!t.Down&&(AtStores(t)||
                    Threatens(t,StartX(passage),StartY(passage)))).ToArray();
            var focus=targets.OrderByDescending(t=>keeper&&AtStores(t))
                .ThenBy(t=>tactical&&t.Penalty)
                .ThenByDescending(t=>coordinated&&t.Visible)
                .ThenByDescending(t=>t.ThreatensAlly&&(role==4||Range(t)<=2))
                .ThenByDescending(t=>role!=4&&OwnSide(t))
                .ThenByDescending(t=>t.Control).ThenBy(t=>role==4?Range(t):AtPost(t))
                .ThenBy(Range).ThenBy(t=>t.Id,StringComparer.Ordinal);
            // Visible equipment or a spell actually aimed at this warden.
            // No ammunition, spell slots, class grants or companion sight.
            var threats=tactical?contacts.Where(t=>t.Visible&&!t.Down&&
                (s.RepeatingCrossbows.Any(w=>w.HeldBy==t.Id)
                    ||s.SourceDivineSmite.Uses.Any(u=>u.ActorId==t.Id&&u.TargetId==actor))).ToArray():null;
            foreach(var t in focus) {
                var step=Approach(s,self,t,occupied,steps,threats,out var tactic);
                if(step==null)continue;
                reason=duty+(keeper?(AtStores(t)?"intercept at stores":"support breached passage"):
                    role==4?"relieve threatened approach":OwnSide(t)?"defend local approach":"reinforce known approach")+" · "+t.Id+tactic;
                return step;
            }
            if(targets.Length==0) {
                if(keeper&&tactical&&threats.Length!=0&&DistanceInCells(homeX,homeY,self.X,self.Y)<=1){
                    // Keep the post in reach and keep sight of the approach. Do
                    // not duck behind a wall and then walk straight back out.
                    var here=Shelter(s,threats,self.X,self.Y);
                    if(here.strong>0){reason=duty+"guard post · hold three-quarter cover";return end;}
                    if(self.X==homeX&&self.Y==homeY&&!s.TacticalMoves.Any(m=>m.ActorId==actor&&m.TurnOrdinal==s.Encounter.TurnOrdinal)){
                        var shelter=steps.Select(c=>new {Step=c,Grade=Shelter(s,threats,c.X,c.Y)})
                            .Where(x=>x.Grade.blocked==0&&x.Grade.strong>0)
                            .OrderByDescending(x=>x.Grade).ThenBy(x=>CardinalDistance(homeX,homeY,x.Step.X,x.Step.Y))
                            .ThenBy(x=>x.Step.X).ThenBy(x=>x.Step.Y).FirstOrDefault();
                        if(shelter!=null){reason=duty+"guard post · take three-quarter cover";return shelter.Step;}
                    }
                }
                var home=Approach(s,self,new Contact{X=homeX,Y=homeY},occupied,steps,null,out _);
                if(home!=null){reason=duty+"return to post";return home;}
            }
            reason=duty+(targets.Length==0?"guard post":"no clear approach");
            return end;
        }

        private static CombatCover Lane(Snapshot s,Contact t,int x,int y) =>
            CampfireTacticalProfile.Cover(s,t.Position.X,t.Position.Y,new RuleQuantity(x),new RuleQuantity(y));

        private static (int blocked,int strong,int half) Shelter(Snapshot s,Contact[] threats,int x,int y)
        {
            int blocked=0,strong=0,half=0;
            foreach(var t in threats){
                switch(Lane(s,t,x,y)){
                    case CombatCover.Total:blocked++;break;
                    case CombatCover.ThreeQuarters:strong++;break;
                    case CombatCover.Half:half++;break;
                }
            }
            return (blocked,strong,half);
        }

        // Reverse search over the small fixed floor. Only known occupants block
        // planning. Only an actual admitted first step can be submitted.
        private static Command Approach(Snapshot s,ActorState self,Contact target,bool[,] occupied,Command[] steps,
            Contact[] threats,out string tactic)
        {
            tactic="";
            bool Floor(int x,int y)=>SupportsAnchor(x,y);
            int fireX=FireX(s),fireY=FireY(s);
            var distance=new int[Width,Height];
            var queue=new Queue<(int x,int y)>();
            queue.Enqueue((target.X,target.Y));
            distance[target.X,target.Y]=1;
            while(queue.Count>0) {
                var p=queue.Dequeue();
                if(p.x==self.X&&p.y==self.Y)break;
                for(int x=p.x-1;x<=p.x+1;x++)for(int y=p.y-1;y<=p.y+1;y++) {
                    if(!Floor(x,y)||occupied[x,y]||distance[x,y]!=0||x==fireX&&y==fireY)continue;
                    if(!PlanarCombatGeometry.NeighborPassesCornerRule(new CombatCell(p.x,p.y),new CombatCell(x,y),
                        !Floor(x,p.y),!Floor(p.x,y)))continue;
                    // An adjacent walkable corner is not necessarily a valid
                    // attack lane. Seed the search from actual contact cells.
                    if(threats!=null&&distance[p.x,p.y]==1
                        &&(Lane(s,target,x,y)==CombatCover.Total
                            ||!SourceApproachSpatial.WithinCell(s,s.Actors.Single(a=>a.Id==target.Id),x,y,5)))continue;
                    distance[x,y]=distance[p.x,p.y]+1;
                    queue.Enqueue((x,y));
                }
            }
            int here=distance[self.X,self.Y];
            var closer=steps.Where(c=>distance[c.X,c.Y]>0&&(here==0||distance[c.X,c.Y]<here))
                .OrderBy(c=>distance[c.X,c.Y]).ThenBy(c=>CardinalDistance(c.X,c.Y,target.X,target.Y))
                .ThenBy(c=>c.X).ThenBy(c=>c.Y);
            if(threats==null)return closer.FirstOrDefault();
            // Reorder only equally short legal advances. Never delay a strike,
            // sacrifice a turn to circle, or step away from a live contact.
            var best=closer.Select(c=>new {
                Step=c,Distance=distance[c.X,c.Y],
                Pincer=target.Visible&&distance[c.X,c.Y]==2&&CampfirePositionRules.Potential(s,self.Id,target.Id,false,c.X,c.Y),
                Blind=target.Visible&&Lane(s,target,c.X,c.Y)==CombatCover.Total,
                Grade=Shelter(s,threats,c.X,c.Y)
            }).OrderBy(x=>x.Distance).ThenByDescending(x=>x.Pincer).ThenBy(x=>x.Blind)
                .ThenByDescending(x=>x.Grade).FirstOrDefault();
            if(best==null)return null;
            if(best.Pincer)tactic=" · set up pincer";
            tactic+=best.Grade.blocked>0?" · total cover":best.Grade.strong>0?" · three-quarter cover":
                best.Grade.half>0?" · half cover":"";
            return best.Step;
        }
    }
}
#endif
