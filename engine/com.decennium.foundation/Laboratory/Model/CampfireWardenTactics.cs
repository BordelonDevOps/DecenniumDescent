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
            public bool Down,Control,Penalty;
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
                contacts.Add(new Contact{Id=body.Id,X=body.X,Y=body.Y,
                    Down=visible&&ActorLifeRules.ZeroHpUnconscious(s,body.Id),
                    Control=visible&&ControlsMovement(s,actor,body.Id),
                    Penalty=SourceGuardianRules.Disadvantage(s,actor,body.Id)});
            }

            int homeX=StartX(actor),homeY=StartY(actor);
            long AtPost(Contact t)=>CardinalDistance(homeX,homeY,t.X,t.Y);
            var strike=(from c in attacks join t in contacts on c.Target equals t.Id
                select new {Action=c,Target=t})
                .OrderBy(x=>x.Target.Down).ThenBy(x=>x.Target.Penalty)
                .ThenByDescending(x=>x.Target.Control).ThenBy(x=>AtPost(x.Target))
                .ThenBy(x=>x.Target.Id,StringComparer.Ordinal).ThenBy(x=>x.Action.Id,StringComparer.Ordinal).FirstOrDefault();
            if(strike!=null) {
                var t=strike.Target;
                reason=duty+(t.Control?"strike movement controller":t.Penalty?"strike despite Challenge":
                    SourceGuardianRules.Challenged(s,actor)&&t.Id==CampfireSourceRosterContent.Paladin?
                    "strike challenger":"strike local threat")+" · "+t.Id;
                return strike.Action;
            }

            // Do not abandon contact and draw an opportunity attack in order
            // to pursue a different front after spending the attack.
            bool upright=contacts.Any(t=>!t.Down);
            var targets=contacts.Where(t=>!upright||!t.Down).ToArray();
            long Range(Contact t)=>DistanceInCells(self.X,self.Y,t.X,t.Y);
            if(steps.Length==0||targets.Any(t=>Range(t)<=1)){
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
                .ThenByDescending(t=>role!=4&&OwnSide(t))
                .ThenByDescending(t=>t.Control).ThenBy(t=>role==4?Range(t):AtPost(t))
                .ThenBy(Range).ThenBy(t=>t.Id,StringComparer.Ordinal);
            foreach(var t in focus) {
                var step=Approach(s,self,t,occupied,steps);
                if(step==null)continue;
                reason=duty+(keeper?(AtStores(t)?"intercept at stores":"support breached passage"):
                    role==4?"relieve threatened approach":OwnSide(t)?"defend local approach":"reinforce known approach")+" · "+t.Id;
                return step;
            }
            if(targets.Length==0) {
                var home=Approach(s,self,new Contact{X=homeX,Y=homeY},occupied,steps);
                if(home!=null){reason=duty+"return to post";return home;}
            }
            reason=duty+(targets.Length==0?"guard post":"no clear approach");
            return end;
        }

        // Reverse search over the small fixed floor. Only known occupants block
        // planning. Only an actual admitted first step can be submitted.
        private static Command Approach(Snapshot s,ActorState self,Contact target,bool[,] occupied,Command[] steps)
        {
            bool Floor(int x,int y)=>SupportsAnchor(x,y);
            var distance=new int[Width,Height];
            var queue=new Queue<(int x,int y)>();
            queue.Enqueue((target.X,target.Y));
            distance[target.X,target.Y]=1;
            while(queue.Count>0) {
                var p=queue.Dequeue();
                if(p.x==self.X&&p.y==self.Y)break;
                for(int x=p.x-1;x<=p.x+1;x++)for(int y=p.y-1;y<=p.y+1;y++) {
                    if(!Floor(x,y)||occupied[x,y]||distance[x,y]!=0||x==FireX(s)&&y==FireY(s))continue;
                    if(!PlanarCombatGeometry.NeighborPassesCornerRule(new CombatCell(p.x,p.y),new CombatCell(x,y),
                        !Floor(x,p.y),!Floor(p.x,y)))continue;
                    distance[x,y]=distance[p.x,p.y]+1;
                    queue.Enqueue((x,y));
                }
            }
            int here=distance[self.X,self.Y];
            return steps.Where(c=>distance[c.X,c.Y]>0&&(here==0||distance[c.X,c.Y]<here))
                .OrderBy(c=>distance[c.X,c.Y]).ThenBy(c=>CardinalDistance(c.X,c.Y,target.X,target.Y))
                .ThenBy(c=>c.X).ThenBy(c=>c.Y).FirstOrDefault();
        }
    }
}
#endif
