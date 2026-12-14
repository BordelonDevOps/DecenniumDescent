#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Presentation route intent over the accepted source128 grid. Prospective
    /// cells are geometry hints; every submitted step is a fresh, admitted native option.</summary>
    public sealed class CampfirePointAndClick : MonoBehaviour
    {
        private CampfireAmbushView view;
        private Func<string,bool> visualSettled;
        private string actor,turnId,target,waitingMove;
        private Vector2Int destination;
        private float earliestStep;
        private bool ordinary;
        private readonly List<Vector2Int> planned=new List<Vector2Int>();
        public bool Active { get; private set; }
        public string Status { get; private set; }="";
        public string MovingActor=>actor??"";
        public string TargetActor=>target??"";
        public IReadOnlyList<Vector2Int> PlannedCells=>planned.AsReadOnly();
        public long SubmittedSteps { get; private set; }

        public void Configure(CampfireAmbushView source,Func<string,bool> isVisuallySettled)
        {
            if(source==null||isVisuallySettled==null)throw new ArgumentNullException();
            if(view!=null)view.NavigationCancelled-=OnNavigationCancelled;
            view=source;visualSettled=isVisuallySettled;
            view.NavigationCancelled+=OnNavigationCancelled;
            Cancel();
        }
        private void OnDestroy(){if(view!=null)view.NavigationCancelled-=OnNavigationCancelled;}
        private void OnDisable(){Cancel();}
        private void OnNavigationCancelled()
        {
            string reason="";
            if(Active){
                var s=view?.Snapshot;
                reason=s!=null&&s.TacticalMoves.Any(x=>x.ActorId==actor&&x.Pending)
                    ?"Route stopped. Resolve the pending movement response."
                    :s!=null&&s.WorldTraversals.Any(x=>x.ActorId==actor)
                        ?"Route stopped. The current step remains unfinished.":"Route canceled.";
            }
            Cancel(reason);
        }
        public void Cancel(string reason="")
        {
            Active=false;actor=null;turnId=null;target=null;waitingMove=null;planned.Clear();
            if(!string.IsNullOrEmpty(reason)){view?.StopTargetedApproach();Hint(reason);}
        }
        private void Hint(string message)
        {
            Status=message;if(view!=null)view.SetPresentationHint(message);
        }
        private bool Begin()
        {
            Cancel();
            var s=view?.Snapshot;
            if(s==null||view.BattleFinished||(s.WireSchemaVersion!=128&&s.WireSchemaVersion!=Snapshot.CampfireHazardSchema&&!CampfireDivineSmiteProfile.IsSelected(s)&&!CampfireApproachProfile.IsSelected(s))||s.Encounter==null&&!CampfireApproachProfile.IsSelected(s)){Cancel("Routing is unavailable for this encounter.");return false;}
            ordinary=CampfireApproachProfile.IsSelected(s)&&s.Encounter==null;
            string selected=view.SelectedActor;
            if(!CampfireSourceScenario.Party.Contains(selected)||!ordinary&&s.Encounter.CurrentActor!=selected){Cancel("Select the companion whose turn it is.");return false;}
            var life=s.Lives.Single(x=>x.ActorId==selected);
            if(life.Dead||life.Hp==0){Cancel("This companion cannot move right now.");return false;}
            if(HasResponse(s)){Cancel("Finish the pending response before choosing a route.");return false;}
            actor=selected;turnId=s.Encounter?.CurrentTurnId;earliestStep=Time.unscaledTime;
            return true;
        }
        public void MoveToCell(int x,int y)
        {
            if(!Begin())return;
            var s=view.Snapshot;var body=s.Actors.Single(a=>a.Id==actor);
            destination=new Vector2Int(x,y);
            if(AtAnchor(s,actor,x,y)){Cancel("Already at that location.");return;}
            if(!Floor(s,x,y)||PreviewOccupied(s,actor,x,y)){Cancel("That destination is blocked or occupied.");return;}
            StartRoute(s);
        }
        public void ApproachTarget(string targetId)
        {
            if(!Begin())return;
            if(!CampfireSourceScenario.Enemies.Contains(targetId)){Cancel("Choose an opposing creature.");return;}
            target=targetId;
            if(view.Snapshot.Lives.Single(x=>x.ActorId==target).Dead){Cancel("That creature has fallen.");return;}
            if(HasTargetAttack()){OpenAttacks();return;}
            var s=view.Snapshot;var body=s.Actors.Single(a=>a.Id==actor);var foe=s.Actors.Single(a=>a.Id==target);
            if(WithinMeleeHint(s,actor,target)){OpenAttacks();return;}
            StartRoute(s);
        }
        private void StartRoute(Snapshot s)
        {
            if(!(ordinary&&s.WorldTraversals.Any(x=>x.ActorId==actor))&&!Plan(s)){Cancel(NoRouteMessage());return;}
            Active=true;Hint(target==null?"Moving to the selected location. Escape cancels.":"Approaching the target. Choose an attack when in range.");
        }
        private string NoRouteMessage()=>view.AvailableOptions.Any(MovementCommand)
            ?"No route to that destination is currently available."
            :view.MovementBudgetHint();
        private static bool Floor(Snapshot s,int x,int y)=>CampfireApproachProfile.IsSelected(s)
            ?CampfireApproachProfile.SupportsAnchor(s,x,y)
                &&(s.SourceApproach.Phase!=CampfireApproachPhase.SecuredPreparation||x<=5&&y<=3)
            :x>=0&&x<5&&y>=0&&y<5&&SharedDeclaredGeometry.SupportsAnchorAt(s,x,y);
        // Future route hints use observed occupancy only. Every actual step is still
        // selected from the current native admissible commands at submission time.
        private static bool PreviewOccupied(Snapshot s,string mover,int x,int y)
            =>s.Actors.Any(a=>a.Id!=mover&&a.X==x&&a.Y==y&&CampfireTacticalWorld.CanDisplayActor(s,a.Id))
                ||s.WorldTraversals.Any(e=>e.ActorId!=mover&&e.ToX==x&&e.ToY==y&&CampfireTacticalWorld.CanDisplayActor(s,e.ActorId));
        private static bool AtAnchor(Snapshot s,string actor,int x,int y)
        {
            var point=WorldPositionResolver.Position(s,actor);return point.X==new RuleQuantity(x)&&point.Y==new RuleQuantity(y);
        }
        internal static bool WithinMeleeHint(Snapshot s,string actor,string target)
        {
            var a=WorldPositionResolver.Position(s,actor);var b=WorldPositionResolver.Position(s,target);
            var dx=a.X>=b.X?a.X-b.X:b.X-a.X;var dy=a.Y>=b.Y?a.Y-b.Y:b.Y-a.Y;
            return dx<=new RuleQuantity(1)&&dy<=new RuleQuantity(1);
        }
        private bool MovementCommand(Command c)=>c.Kind==(ordinary?CommandKind.BeginWorldStep:CommandKind.TacticalStep);
        private Vector2Int CommandCell(Command c,ActorState body)=>ordinary?new Vector2Int(body.X+c.X,body.Y+c.Y):new Vector2Int(c.X,c.Y);
        private bool HasTargetAttack()=>target!=null&&(view.IsTargeting?view.HasSelectedTargetAttack(target):view.AvailableOptions.Select(CampfireActionPresentationCatalog.Intent).Any(c=>c.Actor==actor&&c.Target==target
            &&(c.Kind==CommandKind.AttackMeleeWeapon||c.Kind==CommandKind.AttackRepeatingCrossbow||c.Kind==CommandKind.SniperShot
                ||c.Kind==CommandKind.CoveringFire||c.Kind==CommandKind.WarningShot||c.Kind==CommandKind.UseDivineSmite)));
        private void OpenAttacks()
        {
            string selectedTarget=target;Cancel();
            view.ShowTargetActions(selectedTarget);
        }
        private static bool HasResponse(Snapshot s)=>s.MercyPending!=null
            ||s.TacticalMoves.Any(x=>x.Pending)||s.MeleeAttacks.Any(x=>x.Pending)
            ||s.PressOffers.Any(x=>x.Status==PressOfferStatus.Pending)
            ||s.OverwatchOffers.Any(x=>x.Status==OverwatchOfferStatus.Pending)
            ||s.OverwatchRiderChoices.Any(x=>x.Status==OverwatchRiderChoiceStatus.Pending)
            ||s.CommandStepOffers.Any(x=>x.Pending)||s.SourceSmite?.PendingHit!=null;

        private bool Plan(Snapshot s)
            =>FindPath(s,actor,target,destination,ordinary,view.AvailableOptions,planned);

        public bool TryPreviewRoute(int x,int y,string targetId,List<Vector2Int> path,out string hint)
        {
            if(path==null)throw new ArgumentNullException(nameof(path));
            path.Clear();hint="";
            var s=view?.Snapshot;string mover=view?.SelectedActor;
            if(s==null||view.BattleFinished||!CampfireSourceScenario.Party.Contains(mover))return false;
            bool outside=CampfireApproachProfile.IsSelected(s)&&s.Encounter==null;
            if(!outside&&s.Encounter?.CurrentActor!=mover){hint="Select the companion whose turn it is.";return false;}
            if(HasResponse(s)){hint="Finish the pending response first.";return false;}
            var life=s.Lives.Single(a=>a.ActorId==mover);
            if(life.Dead||life.Hp==0){hint="This companion cannot move right now.";return false;}
            if(outside&&s.WorldTraversals.Any(a=>a.ActorId==mover))return false;
            if(targetId!=null){
                if(!CampfireSourceScenario.Enemies.Contains(targetId)||!CampfireTacticalWorld.CanDisplayActor(s,targetId)
                    ||s.Lives.Single(a=>a.ActorId==targetId).Dead)return false;
            }else{
                if(AtAnchor(s,mover,x,y))return false;
                if(outside&&s.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation&&(x>5||y>3)){
                    hint="Leave safety to approach the campsite";return false;
                }
                if(!Floor(s,x,y)||PreviewOccupied(s,mover,x,y)){hint="Destination blocked or occupied";return false;}
            }
            bool found=FindPath(s,mover,targetId,new Vector2Int(x,y),outside,view.AvailableOptions,path);
            hint=found?(targetId==null?"Move to position":"Approach target")+" · "+path.Count+" steps\nClick to move · stops at movement limit"
                :view.AvailableOptions.Any(c=>c.Kind==(outside?CommandKind.BeginWorldStep:CommandKind.TacticalStep))
                    ?"No route to this position":view.MovementBudgetHint();
            return found;
        }

        private static bool FindPath(Snapshot s,string mover,string targetId,Vector2Int goal,bool outside,IReadOnlyList<Command> available,List<Vector2Int> path)
        {
            path.Clear();
            var body=s.Actors.Single(a=>a.Id==mover);
            bool fractional=!outside&&s.WorldTraversals.Any(e=>e.ActorId==mover&&e.DistanceFeet>default(RuleQuantity)&&e.DistanceFeet<new RuleQuantity(5));
            var start=fractional?new Vector2Int(-1,-1):new Vector2Int(body.X,body.Y);
            var foe=targetId==null?null:s.Actors.SingleOrDefault(a=>a.Id==targetId);
            if(targetId!=null&&foe==null)return false;
            bool Goal(Vector2Int cell)=>foe==null?cell==goal:WorldSpatialQueries.DistanceInCells(cell.x,cell.y,foe.X,foe.Y)==1;
            var first=available.Where(c=>c.Actor==mover&&c.Kind==(outside?CommandKind.BeginWorldStep:CommandKind.TacticalStep))
                .Select(c=>outside?new Vector2Int(body.X+c.X,body.Y+c.Y):new Vector2Int(c.X,c.Y)).ToArray();
            var queue=new Queue<Vector2Int>();var previous=new Dictionary<Vector2Int,Vector2Int>();
            queue.Enqueue(start);previous.Add(start,start);
            while(queue.Count>0){
                var here=queue.Dequeue();
                if(here!=start&&Goal(here)){
                    for(var step=here;step!=start;step=previous[step])path.Add(step);
                    path.Reverse();return true;
                }
                var neighbors=new List<Vector2Int>();
                if(fractional&&here==start)neighbors.AddRange(first);
                else for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)if((dx!=0||dy!=0)&&(!outside||Math.Abs(dx)+Math.Abs(dy)==1))neighbors.Add(new Vector2Int(here.x+dx,here.y+dy));
                int goalX=foe==null?goal.x:foe.X,goalY=foe==null?goal.y:foe.Y;
                foreach(var next in neighbors.OrderBy(p=>WorldSpatialQueries.CardinalDistance(p.x,p.y,goalX,goalY)).ThenBy(p=>p.x).ThenBy(p=>p.y)){
                    if(previous.ContainsKey(next)||here==start&&!first.Contains(next))continue;
                    if(!Floor(s,next.x,next.y)||PreviewOccupied(s,mover,next.x,next.y))continue;
                    if(!outside&&!(fractional&&here==start)&&!PlanarCombatGeometry.NeighborPassesCornerRule(new CombatCell(here.x,here.y),new CombatCell(next.x,next.y),!Floor(s,next.x,here.y),!Floor(s,here.x,next.y)))continue;
                    previous.Add(next,here);queue.Enqueue(next);
                }
            }
            return false;
        }
        private void Update()
        {
            if(!Active||view==null)return;
            var s=view.Snapshot;
            if(s==null||ordinary&&s.Encounter!=null||!ordinary&&(s.Encounter==null||s.Encounter.CurrentTurnId!=turnId||s.Encounter.CurrentActor!=actor)){Cancel(ordinary?"Contact! Movement stopped for initiative.":"Movement stopped: the turn changed.");return;}
            var life=s.Lives.Single(x=>x.ActorId==actor);
            if(life.Dead||life.Hp==0){Cancel("Movement interrupted: the companion cannot continue.");return;}
            if(waitingMove!=null){
                var move=s.TacticalMoves.SingleOrDefault(x=>x.Id==waitingMove);
                if(move==null){Cancel("Movement continuation is no longer available.");return;}
                if(move.Pending){Hint("Movement paused for a reaction. Resolve the response to continue.");return;}
                if(move.Status!=TacticalMoveStatus.Completed){Cancel("Movement was interrupted.");return;}
                waitingMove=null;
            }
            if(HasResponse(s)){Hint("Movement paused for the pending response.");return;}
            if(view.SelectedActor!=actor){Cancel("Movement stopped after selection changed.");return;}
            if(Time.unscaledTime<earliestStep||!visualSettled(actor))return;
            var body=s.Actors.Single(a=>a.Id==actor);
            if(ordinary&&s.WorldTraversals.Any(x=>x.ActorId==actor)){
                var progress=view.AvailableOptions.FirstOrDefault(c=>c.Kind==CommandKind.ResumeWorldStep)
                    ??view.AvailableOptions.FirstOrDefault(c=>c.Kind==CommandKind.AdvanceClock);
                if(progress==null){Cancel("Movement paused. Resolve the current preparation or initiative choice.");return;}
                long prior=s.Revision;view.ExecuteRouteStep(progress);
                if(view.Revision!=prior+1){Cancel("Movement stopped: time advancement did not commit.");return;}
                earliestStep=Time.unscaledTime+.12f;return;
            }
            if(target!=null){
                var foe=s.Actors.Single(a=>a.Id==target);
                if(s.Lives.Single(x=>x.ActorId==target).Dead){Cancel("That creature has fallen.");return;}
                if(HasTargetAttack()||WithinMeleeHint(s,actor,target)){OpenAttacks();return;}
            } else if(AtAnchor(s,actor,destination.x,destination.y)){Cancel("Destination reached.");return;}
            if(!Plan(s)){Cancel(NoRouteMessage());return;}
            var next=planned[0];
            var command=view.AvailableOptions.FirstOrDefault(c=>c.Actor==actor&&MovementCommand(c)&&CommandCell(c,body)==next);
            if(command==null){Cancel("Movement stopped: that step is no longer available.");return;}
            long revision=s.Revision;
            // No recursive submission from a commit event and no command retained between frames.
            view.ExecuteRouteStep(command);
            var after=view.Snapshot;
            if(after.Revision!=revision+1){Cancel("Movement stopped: the native step did not commit.");return;}
            if(ordinary){
                if(!after.WorldTraversals.Any(x=>x.ActorId==actor)&&after.Encounter==null){Cancel("Movement stopped: no native traversal was produced.");return;}
                SubmittedSteps++;earliestStep=Time.unscaledTime+.12f;return;
            }
            var submitted=after.TacticalMoves.SingleOrDefault(x=>x.ActorId==actor&&x.Revision==after.Revision&&x.Kind==TacticalMoveKind.Ordinary);
            if(submitted==null){Cancel("Movement stopped: no native movement receipt was produced.");return;}
            waitingMove=submitted.Id;SubmittedSteps++;earliestStep=Time.unscaledTime+.25f;
        }
    }
}
#endif
