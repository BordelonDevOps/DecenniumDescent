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
        private void OnNavigationCancelled()=>Cancel(Active?"Movement cancelled.":"");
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
            if(s==null||(s.WireSchemaVersion!=128&&s.WireSchemaVersion!=Snapshot.CampfireHazardSchema&&!CampfireDivineSmiteProfile.IsSelected(s))||s.Encounter==null){Cancel("Routing is unavailable for this encounter.");return false;}
            string selected=view.SelectedActor;
            if(!CampfireSourceScenario.Party.Contains(selected)||s.Encounter.CurrentActor!=selected){Cancel("Select the companion whose turn it is.");return false;}
            var life=s.Lives.Single(x=>x.ActorId==selected);
            if(life.Dead||life.Hp==0){Cancel("This companion cannot move right now.");return false;}
            if(HasResponse(s)){Cancel("Finish the pending response before choosing a route.");return false;}
            actor=selected;turnId=s.Encounter.CurrentTurnId;earliestStep=Time.unscaledTime;
            return true;
        }
        public void MoveToCell(int x,int y)
        {
            if(!Begin())return;
            var s=view.Snapshot;var body=s.Actors.Single(a=>a.Id==actor);
            destination=new Vector2Int(x,y);
            if(body.X==x&&body.Y==y){Cancel("Already at that location.");return;}
            if(!Floor(s,x,y)||WorldSpatialQueries.Occupied(s,actor,x,y)){Cancel("That destination is blocked or occupied.");return;}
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
            if(WorldSpatialQueries.DistanceInCells(body.X,body.Y,foe.X,foe.Y)==1){OpenAttacks();return;}
            StartRoute(s);
        }
        private void StartRoute(Snapshot s)
        {
            if(!Plan(s)){Cancel(NoRouteMessage());return;}
            Active=true;Hint(target==null?"Moving to the selected location. Escape cancels.":"Approaching the target. Choose an attack when in range.");
        }
        private string NoRouteMessage()=>view.AvailableOptions.Any(c=>c.Kind==CommandKind.TacticalStep)
            ?"No route to that destination is currently available."
            :"No movement step is available. Check your stance, responses and remaining movement.";
        private static bool Floor(Snapshot s,int x,int y)=>x>=0&&x<5&&y>=0&&y<5&&SharedDeclaredGeometry.SupportsAnchorAt(s,x,y);
        private bool HasTargetAttack()=>target!=null&&view.AvailableOptions.Any(c=>c.Actor==actor&&c.Target==target
            &&(c.Kind==CommandKind.AttackMeleeWeapon||c.Kind==CommandKind.AttackRepeatingCrossbow||c.Kind==CommandKind.SniperShot
                ||c.Kind==CommandKind.CoveringFire||c.Kind==CommandKind.WarningShot));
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
        {
            planned.Clear();
            var body=s.Actors.Single(a=>a.Id==actor);var start=new Vector2Int(body.X,body.Y);
            var foe=target==null?null:s.Actors.SingleOrDefault(a=>a.Id==target);
            if(target!=null&&foe==null)return false;
            bool Goal(Vector2Int cell)=>foe==null?cell==destination:WorldSpatialQueries.DistanceInCells(cell.x,cell.y,foe.X,foe.Y)==1;
            var first=view.AvailableOptions.Where(c=>c.Actor==actor&&c.Kind==CommandKind.TacticalStep)
                .Select(c=>new Vector2Int(c.X,c.Y)).ToArray();
            var queue=new Queue<Vector2Int>();var previous=new Dictionary<Vector2Int,Vector2Int>();
            queue.Enqueue(start);previous.Add(start,start);
            while(queue.Count>0){
                var here=queue.Dequeue();
                if(here!=start&&Goal(here)){
                    for(var step=here;step!=start;step=previous[step])planned.Add(step);
                    planned.Reverse();return true;
                }
                var neighbors=new List<Vector2Int>();
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)if(dx!=0||dy!=0)neighbors.Add(new Vector2Int(here.x+dx,here.y+dy));
                int goalX=foe==null?destination.x:foe.X,goalY=foe==null?destination.y:foe.Y;
                foreach(var next in neighbors.OrderBy(p=>WorldSpatialQueries.CardinalDistance(p.x,p.y,goalX,goalY)).ThenBy(p=>p.x).ThenBy(p=>p.y)){
                    if(previous.ContainsKey(next)||here==start&&!first.Contains(next))continue;
                    if(WorldSpatialQueries.Step(s,actor,here.x,here.y,next.x,next.y,true,true,(x,y)=>Floor(s,x,y))!=SpatialStepFailure.None)continue;
                    previous.Add(next,here);queue.Enqueue(next);
                }
            }
            return false;
        }
        private void Update()
        {
            if(!Active||view==null)return;
            var s=view.Snapshot;
            if(s?.Encounter==null||s.Encounter.CurrentTurnId!=turnId||s.Encounter.CurrentActor!=actor){Cancel("Movement stopped: the turn changed.");return;}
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
            if(target!=null){
                var foe=s.Actors.Single(a=>a.Id==target);
                if(s.Lives.Single(x=>x.ActorId==target).Dead){Cancel("That creature has fallen.");return;}
                if(HasTargetAttack()||WorldSpatialQueries.DistanceInCells(body.X,body.Y,foe.X,foe.Y)==1){OpenAttacks();return;}
            } else if(body.X==destination.x&&body.Y==destination.y){Cancel("Destination reached.");return;}
            if(!Plan(s)){Cancel(NoRouteMessage());return;}
            var next=planned[0];
            var command=view.AvailableOptions.FirstOrDefault(c=>c.Actor==actor&&c.Kind==CommandKind.TacticalStep&&c.X==next.x&&c.Y==next.y);
            if(command==null){Cancel("Movement stopped: that step is no longer available.");return;}
            long revision=s.Revision;
            // No recursive submission from a commit event and no command retained between frames.
            view.ExecuteRouteStep(command);
            var after=view.Snapshot;
            if(after.Revision!=revision+1){Cancel("Movement stopped: the native step did not commit.");return;}
            var submitted=after.TacticalMoves.SingleOrDefault(x=>x.ActorId==actor&&x.Revision==after.Revision&&x.Kind==TacticalMoveKind.Ordinary);
            if(submitted==null){Cancel("Movement stopped: no native movement receipt was produced.");return;}
            waitingMove=submitted.Id;SubmittedSteps++;earliestStep=Time.unscaledTime+.25f;
        }
    }
}
#endif
