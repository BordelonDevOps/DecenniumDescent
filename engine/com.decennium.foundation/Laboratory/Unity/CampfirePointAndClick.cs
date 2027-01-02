#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Player decisions at the boundaries of a route. Movement alone
    /// authorizes neither entering a fire hazard nor spending an attack.</summary>
    public sealed partial class CampfireAmbushView
    {
        internal static bool CanPreviewArrival(Command current,Command forecast,string actor,string target,long revision)
            =>current!=null&&current.Kind==CommandKind.AttackMeleeWeapon&&ReferenceEquals(current,forecast)
                &&current.Actor==actor&&current.Target==target&&current.ExpectedRevision==revision;

        private void PreviewArrivalAttack(string target)
        {
            // The original click selected the approach, not a future paid attack.
            // RefreshTargeting and PreviewAbilityTarget have recomputed the live
            // variant, target and forecast after the final step and all reactions.
            // Only the world pointer can confirm this selection, after it has
            // actually shown the same forecast. Changing aim clears the selection.
            var current=ArmedShot;
            if(CanPreviewArrival(current,PointerForecastOption,selected,target,Revision)){
                MarkShotPreview(current);
                SetPresentationHint("In reach. Confirm the strike or press Esc.");
            }else{
                // Older profiles do not offer melee forecasts. Keep targeting
                // open without fabricating odds or committing a fallback attack.
                heldPreview=null;
                SetPresentationHint("In reach. Check your target before striking.");
            }
        }

        private VisualElement firePrompt;
        private int closedFireFrame=-1;
        internal bool FireOwnsInput=>firePrompt!=null||closedFireFrame==Time.frameCount;

        private void DismissFirePrompt()
        {
            if(firePrompt==null)return;
            firePrompt.RemoveFromHierarchy();firePrompt=null;closedFireFrame=Time.frameCount;
        }

        internal void ConfirmFireEntry(string mover,string intent,Action proceed)
        {
            if(firePrompt!=null||panel==null||InputBusy)return;
            var state=presentation;
            var actor=selected;
            var kind=targetingKind;
            var variant=targetVariant;
            var mask=firePrompt=Box(panel,"campfire-confirm-entry","fire-confirmation");
            mask.StretchToParentSize();mask.style.alignItems=Align.Center;
            mask.style.justifyContent=Justify.FlexEnd;mask.style.paddingBottom=Length.Percent(15);
            mask.style.backgroundColor=new Color(.02f,.025f,.035f,.28f);
            var card=Box(mask,"fire-decision","hud-surface");
            card.style.width=334;card.style.backgroundColor=new Color(.09f,.07f,.065f,.98f);
            card.style.borderTopWidth=2;card.style.borderTopColor=new Color(1f,.46f,.18f);
            Text(card,Name(mover)+"   /   "+intent,"party-setup-title");
            Text(card,"This route enters the campfire. Risk of 1d4 fire damage on entry or at turn start.","party-setup-copy");
            var row=Box(card,"fire-actions","preparation-playback-buttons");
            var cancel=AddButton(row,"Cancel   Esc",()=>{
                if(firePrompt!=mask)return;
                CancelNavigation();SetPresentationHint("Movement cancelled.");
            },"command-action");
            cancel.name="fire-cancel";cancel.style.flexGrow=1;cancel.style.marginRight=8;
            var confirm=AddButton(row,"Enter fire",()=>{
                // A detached control, including one from a same-revision restore,
                // must never approve a replacement route or submit a second time.
                if(firePrompt!=mask)return;
                DismissFirePrompt();
                if(InputBusy||presentation!=state||selected!=actor||targetingKind!=kind||targetVariant!=variant){
                    CancelNavigation();SetPresentationHint("Movement changed. Choose again.");return;
                }
                proceed();
            },"response-action");
            confirm.name="fire-confirm";confirm.style.flexGrow=1;
            cancel.style.unityTextAlign=confirm.style.unityTextAlign=TextAnchor.MiddleCenter;
            cancel.Focus();
        }

        // Listed steps, accepted Command Step responses, Reposition and Cunning
        // Movement can bypass point-and-click.
        private bool EntersFire(Command c)
        {
            if(!CampfireHazardProfile.IsSelected(presentation)||presentation.Encounter==null)return false;
            // CunningPath expressly forbids intermediate fire, so a stale or
            // unavailable Cunning preview cannot defeat the endpoint check.
            return (c.Kind==CommandKind.UseCunningMovement||c.Kind==CommandKind.TacticalStep||c.Kind==CommandKind.TacticalRepositionStep
                ||c.Kind==CommandKind.RespondCommandStep&&c.Combat?.Choice==true)
                &&CampfireHazardProfile.IsCell(presentation,c.X,c.Y);
        }
    }

    /// <summary>Presentation route intent over the accepted source128 grid. Prospective
    /// cells are geometry hints; every submitted step is a fresh, admitted native option.</summary>
    public sealed class CampfirePointAndClick : MonoBehaviour
    {
        private CampfireAmbushView view;
        private Func<string,bool> visualSettled;
        private string actor,turnId,target,waitingMove;
        private Vector2Int destination;
        private float earliestStep;
        private bool ordinary,stopAfterCommit;
        internal void StopAfterCurrentStep()
        {
            // Never cancel the worker, submit a second input or undo elapsed time.
            // Use the published snapshot to describe a partial traversal or reaction.
            if(Active&&view!=null&&view.InputBusy)stopAfterCommit=true;
        }
        private readonly List<Vector2Int> planned=new List<Vector2Int>();
        // Only the remaining cells of a deliberately approved route. No native
        // command, option or reaction is cached or reused by the path planner.
        private readonly List<Vector2Int> approvedFireRoute=new List<Vector2Int>();
        public bool Active { get; private set; }
        public string Status { get; private set; }="";
        public string MovingActor=>actor??"";
        public string TargetActor=>target??"";
        private IReadOnlyList<Vector2Int> plannedView;
        public IReadOnlyList<Vector2Int> PlannedCells=>plannedView??(plannedView=planned.AsReadOnly());
        public long SubmittedSteps { get; private set; }
        private long firstRequest=-1;
        private Snapshot firstClock;

        // An accepted ground click can shift the weight in place while
        // BeginWorldStep runs. It is never a destination or a paid step.
        internal bool StartingApproach(long revision)=>Active&&!stopAfterCommit&&ordinary
            &&target==null&&firstRequest==revision&&planned.Count>0;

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
            approvedFireRoute.Clear();
            Active=false;firstRequest=-1;firstClock=null;stopAfterCommit=false;actor=null;turnId=null;target=null;waitingMove=null;planned.Clear();
            if(!string.IsNullOrEmpty(reason)){view?.StopTargetedApproach();Hint(reason);}
        }
        private void Hint(string message)
        {
            Status=message;if(view!=null)view.SetPresentationHint(message);
        }
        private bool Begin()
        {
            if(view==null||!view.CanIssueWorldIntent)return false;
            Cancel();
            var s=view.Snapshot;
            if(s==null||view.BattleFinished||(s.WireSchemaVersion!=128&&s.WireSchemaVersion!=Snapshot.CampfireHazardSchema&&!CampfireDivineSmiteProfile.IsSelected(s)&&!CampfireApproachProfile.IsSelected(s))||s.Encounter==null&&!CampfireApproachProfile.IsSelected(s)){Cancel("Routing is unavailable for this encounter.");return false;}
            ordinary=CampfireApproachProfile.IsSelected(s)&&s.Encounter==null;
            string selected=view.SelectedActor;
            if(!CampfireSourceScenario.Party.Contains(selected)||!ordinary&&s.Encounter.CurrentActor!=selected){Cancel("Select the companion whose turn it is.");return false;}
            var life=s.Lives.Single(x=>x.ActorId==selected);
            if(life.Dead||life.Hp==0){Cancel("This companion cannot move right now.");return false;}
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
            if(!CampfireSourceScenario.Enemies.Contains(targetId)||!CampfireTacticalWorld.CanDisplayActor(view.Snapshot,targetId)){
                Cancel("Choose a visible opposing creature.");return;
            }
            target=targetId;
            if(view.Snapshot.Lives.Single(x=>x.ActorId==target).Dead){Cancel("That creature has fallen.");return;}
            if(HasTargetAttack()){OpenAttacks();return;}
            var s=view.Snapshot;
            if(WithinMeleeHint(s,actor,target)){OpenAttacks();return;}
            StartRoute(s);
        }
        private void StartRoute(Snapshot s)
        {
            if(!(ordinary&&s.WorldTraversals.Any(x=>x.ActorId==actor))&&!Plan(s)){Cancel(NoRouteMessage());return;}
            if(NeedsFireDecision(s))return;
            FollowRoute(s);
        }

        internal static bool EntersFire(Snapshot s,List<Vector2Int> cells,int allowance)
        {
            if(!CampfireHazardProfile.IsSelected(s)||s.Encounter==null)return false;
            for(int i=0;i<cells.Count&&i<allowance;i++)
                if(CampfireHazardProfile.IsCell(s,cells[i].x,cells[i].y))return true;
            return false;
        }

        private bool NeedsFireDecision(Snapshot s)
        {
            if(approvedFireRoute.Count!=0&&approvedFireRoute.SequenceEqual(planned))return false;
            approvedFireRoute.Clear();
            // A changed plan may add danger after an interruption. Ask again
            // before dispatching any step along the new hazardous route.
            if(!EntersFire(s,planned,Math.Max(1,PlannedAllowance)))return false;
            Active=false;
            var exact=planned.ToArray();
            string mover=actor,foe=target;
            string intent=target==null?"Move to "+destination.x+", "+destination.y:"Approach "+CampfireAmbushView.Name(target);
            view.ConfirmFireEntry(mover,intent,()=>{
                if(!isActiveAndEnabled||view.Snapshot!=s||actor!=mover||target!=foe
                    ||!view.CanIssueWorldIntent||!Plan(s)||!planned.SequenceEqual(exact)){
                    Cancel("Route changed. Choose again.");return;
                }
                approvedFireRoute.AddRange(exact);
                FollowRoute(s);
            });
            return true;
        }

        private void FollowRoute(Snapshot s)
        {
            Active=true;Hint(target==null?"Moving · Esc to stop":view.IsTargeting?"Approaching · confirm in reach · Esc to stop":"Approaching · choose an attack in reach");
            // Ground input already has a fresh, validated path. Dispatch through
            // the ordinary gates now, without a second search on the next frame.
            if(isActiveAndEnabled&&target==null&&CampfireScoutedProfile.IsSelected(s))
                Pump(s);
        }
        private string NoRouteMessage()=>view.AvailableOptions.Any(MovementCommand)
            ?"No route to that destination is currently available."
            :view.MovementBudgetHint();
        private static bool Floor(Snapshot s,int x,int y)=>CampfireApproachProfile.IsSelected(s)
            ?CampfireApproachProfile.SupportsAnchor(s,x,y)&&!(CampfireScoutedProfile.Staging(s)&&CampfireHazardProfile.IsCell(s,x,y))
                &&(s.SourceApproach.Phase!=CampfireApproachPhase.SecuredPreparation||x<=5&&y<=3)
            :x>=0&&x<5&&y>=0&&y<5&&SharedDeclaredGeometry.SupportsAnchorAt(s,x,y);
        // Future route hints use observed occupancy only. Every actual step is still
        // selected from the current native admissible commands at submission time.
        private static bool PreviewOccupied(Snapshot s,string mover,int x,int y)
            =>s.Actors.Any(a=>a.Id!=mover&&a.X==x&&a.Y==y&&(CampfireTacticalWorld.CanDisplayActor(s,a.Id)||CampfireScoutedProfile.Scouted(s,a.Id)))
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
        // The route is a hint. Only lean into a bend once the current edge is
        // paid and this exact next cell is offered on the published snapshot.
        // Never cache the command or bypass Update's re-plan and response checks.
        internal bool TryTurnAhead(string id,out Vector2Int direction)
        {
            direction=default;
            if(!Active||actor!=id||target!=null||stopAfterCommit||planned.Count<2||PlannedAllowance<2
                ||view==null||view.SelectedActor!=actor||!view.CanIssueWorldIntent||view.CombatLogOwnsInput)return false;
            var s=view.Snapshot;
            if(s==null||CampfireSourceSession.HasPendingResponse(s)
                ||(ordinary?s.Encounter!=null:s.Encounter?.CurrentTurnId!=turnId||s.Encounter?.CurrentActor!=actor))return false;
            var here=planned[0];var next=planned[1];
            if(!AtAnchor(s,actor,here.x,here.y))return false;
            var body=s.Actors.Single(a=>a.Id==actor);
            if(!view.AvailableOptions.Any(c=>c.Actor==actor&&c.ExpectedRevision==s.Revision&&MovementCommand(c)&&CommandCell(c,body)==next))return false;
            direction=next-here;
            return true;
        }

        private bool HasTargetAttack()=>target!=null&&(view.IsTargeting?view.HasSelectedTargetAttack(target):view.AvailableOptions.Select(CampfireActionPresentationCatalog.Intent).Any(c=>c.Actor==actor&&c.Target==target
            &&(c.Kind==CommandKind.AttackMeleeWeapon||c.Kind==CommandKind.AttackRepeatingCrossbow||c.Kind==CommandKind.SniperShot
                ||c.Kind==CommandKind.CoveringFire||c.Kind==CommandKind.WarningShot||c.Kind==CommandKind.UseDivineSmite)));
        private void OpenAttacks()
        {
            string selectedTarget=target;Cancel();
            view.ShowTargetActions(selectedTarget);
        }

        internal int PlannedAllowance { get; private set; }
        private bool Plan(Snapshot s)
        {
            if(!FindPath(s,actor,target,destination,ordinary,view.AvailableOptions,planned))return false;
            PlannedAllowance=planned.Count;
            if(!ordinary&&planned.Count>0){
                RouteHint(s,actor,planned,false,target!=null,out int steps);
                PlannedAllowance=steps;
            }
            return true;
        }

        public bool TryPreviewRoute(int x,int y,string targetId,List<Vector2Int> path,out string hint)
            =>PreviewSteps(x,y,targetId,path,out hint,out _);

        internal bool PreviewSteps(int x,int y,string targetId,List<Vector2Int> path,out string hint,out int budgetSteps)
        {
            budgetSteps=0;
            if(path==null)throw new ArgumentNullException(nameof(path));
            path.Clear();hint="";
            var s=view?.Snapshot;string mover=view?.SelectedActor;
            if(s==null||!view.CanIssueWorldIntent||!CampfireSourceScenario.Party.Contains(mover))return false;
            bool outside=CampfireApproachProfile.IsSelected(s)&&s.Encounter==null;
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
            hint=found?RouteHint(s,mover,path,outside,targetId!=null,out budgetSteps)
                :view.AvailableOptions.Any(c=>c.Kind==(outside?CommandKind.BeginWorldStep:CommandKind.TacticalStep))
                    ?"No route to this position":view.MovementBudgetHint();
            if(found&&EntersFire(s,path,budgetSteps))hint+="\nFire · 1d4 on contact";
            return found;
        }

        // A prospective path length, never a promise that every future step will be admitted.
        // The first combat step may complete or reverse a partially traversed approach edge.
        private static string RouteHint(Snapshot s,string actor,List<Vector2Int> path,bool outside,bool approach,out int budgetSteps)
        {
            string Feet(RuleQuantity q)=>((double)q.Numerator/q.Denominator).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+" ft";
            var first=path[0];
            var point=WorldPositionResolver.Position(s,actor);
            var x=new RuleQuantity(first.x);var y=new RuleQuantity(first.y);
            var dx=point.X>=x?point.X-x:x-point.X;var dy=point.Y>=y?point.Y-y:y-point.Y;
            var firstFeet=(dx>dy?dx:dy).Scale(5);
            var length=firstFeet+new RuleQuantity(5L*(path.Count-1));
            budgetSteps=path.Count;
            string title=(approach?"Approach":"Move")+" · "+Feet(length);
            var interval=s.WorldIntervals.SingleOrDefault(a=>a.ActorId==actor);
            if(interval==null)return title;
            var limit=new RuleQuantity(TestOnlyClubAttackPolicy.WalkingSpeed(s,actor)).Scale(interval.DashPaid?2:1);
            var left=limit>interval.MovementSpent?limit-interval.MovementSpent:default;
            // Ordinary travel may span clock intervals. Only tactical movement
            // stops on the current allowance, subject to native interruptions.
            if(outside)return length>left?title+"\n"+Feet(left)+" this interval":title;
            // Count only whole endpoints within the same displayed allowance.
            // Native step validation can still stop a route for a response.
            if(length>left)budgetSteps=ProjectedSteps(firstFeet,left,path.Count);
            return title+"\n"+(length>left?"Stops short · ":"")+Feet(left)+" available";
        }

        internal static int ProjectedSteps(RuleQuantity firstFeet,RuleQuantity left,int count)
        {
            int steps=0;
            for(var cost=firstFeet;steps<count&&cost<=left;cost+=new RuleQuantity(5))steps++;
            return steps;
        }

        private static bool FindPath(Snapshot s,string mover,string targetId,Vector2Int goal,bool outside,IReadOnlyList<Command> available,List<Vector2Int> path)
        {
            path.Clear();
            // Prefer a safe path, even if the shortest unsafe path is a step
            // shorter. A deliberate click on the fire remains a legal destination.
            bool avoid=!outside&&CampfireHazardProfile.IsSelected(s)
                &&(targetId!=null||!CampfireHazardProfile.IsCell(s,goal.x,goal.y));
            if(avoid&&Search(s,mover,targetId,goal,outside,available,path,true))return true;
            return Search(s,mover,targetId,goal,outside,available,path,false);
        }

        private static bool Search(Snapshot s,string mover,string targetId,Vector2Int goal,bool outside,IReadOnlyList<Command> available,List<Vector2Int> path,bool avoidFire)
        {
            var body=s.Actors.Single(a=>a.Id==mover);
            bool fractional=!outside&&s.WorldTraversals.Any(e=>e.ActorId==mover&&e.DistanceFeet>default(RuleQuantity)&&e.DistanceFeet<new RuleQuantity(5));
            var start=fractional?new Vector2Int(-1,-1):new Vector2Int(body.X,body.Y);
            var foe=targetId==null?null:s.Actors.SingleOrDefault(a=>a.Id==targetId);
            if(targetId!=null&&foe==null)return false;
            bool Goal(Vector2Int cell)=>foe==null?cell==goal:WorldSpatialQueries.DistanceInCells(cell.x,cell.y,foe.X,foe.Y)==1;
            var first=available.Where(c=>c.Actor==mover&&c.Kind==(outside?CommandKind.BeginWorldStep:CommandKind.TacticalStep))
                .Select(c=>outside?new Vector2Int(body.X+c.X,body.Y+c.Y):new Vector2Int(c.X,c.Y)).ToArray();
            var fire=avoidFire?new Vector2Int(CampfireApproachProfile.FireX(s),CampfireApproachProfile.FireY(s)):default;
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
                    if(avoidFire&&next==fire)continue;
                    if(!Floor(s,next.x,next.y)||PreviewOccupied(s,mover,next.x,next.y))continue;
                    if(!outside&&!(fractional&&here==start)&&!PlanarCombatGeometry.NeighborPassesCornerRule(new CombatCell(here.x,here.y),new CombatCell(next.x,next.y),!Floor(s,next.x,here.y),!Floor(s,here.x,next.y)))continue;
                    previous.Add(next,here);queue.Enqueue(next);
                }
            }
            return false;
        }
        private void Update()
        {
            firstClock=null;
            Pump(null);
        }

        // The HUD can finish publishing after this route's Update. Give
        // only a newly started ground traversal one chance to advance
        // before rendering. Cancellation and queued Auto Party have now
        // run. Never retain a command or submit inside a commit callback.
        private void LateUpdate()
        {
            var started=firstClock;
            firstClock=null;
            if(started==null||view==null||view.Snapshot!=started||view.InputBusy||view.AutoPartyEnabled
                ||!StartingApproach(started.Revision-1)||started.Encounter!=null||started.WorldTraversals.Length!=1)return;
            var edge=started.WorldTraversals[0];
            if(edge.ActorId!=actor||edge.StartedRevision!=started.Revision||edge.Status!=WorldTraversalStatus.Moving
                ||edge.ToX!=planned[0].x||edge.ToY!=planned[0].y)return;
            Pump(null);
        }
        private void Pump(Snapshot initialPlan)
        {
            if(!Active||view==null||view.CombatLogOwnsInput||view.ConsumeCancelInput()||view.InputBusy)return;
            if(stopAfterCommit){view.CancelNavigation();return;}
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
            if(CampfireSourceSession.HasPendingResponse(s)){Hint("Movement paused for the pending response.");return;}
            if(view.SelectedActor!=actor){Cancel("Movement stopped after selection changed.");return;}
            if(!view.CanIssueWorldIntent){Cancel("Movement stopped. Resolve the current choice.");return;}
            if(Time.unscaledTime<earliestStep||!visualSettled(actor))return;
            if(target!=null&&!CampfireTacticalWorld.CanDisplayActor(s,target)){Cancel("Target no longer visible.");return;}
            var body=s.Actors.Single(a=>a.Id==actor);
            if(ordinary&&s.WorldTraversals.Any(x=>x.ActorId==actor)){
                var progress=view.AvailableOptions.FirstOrDefault(c=>c.Kind==CommandKind.ResumeWorldStep)
                    ??view.AvailableOptions.FirstOrDefault(c=>c.Kind==CommandKind.AdvanceClock);
                if(progress==null){Cancel("Movement paused. Resolve the current preparation or initiative choice.");return;}
                long prior=s.Revision;
                view.ExecuteRouteStep(progress,()=>{
                    if(!Active)return;
                    if(view.Revision!=prior+1){Cancel("Movement stopped: time advancement did not commit.");return;}
                    earliestStep=Time.unscaledTime+(CampfireScoutedProfile.IsSelected(view.Snapshot)?0:.045f);
                });
                return;
            }
            if(target!=null){
                if(s.Lives.Single(x=>x.ActorId==target).Dead){Cancel("That creature has fallen.");return;}
                if(HasTargetAttack()||WithinMeleeHint(s,actor,target)){OpenAttacks();return;}
            } else if(AtAnchor(s,actor,destination.x,destination.y)){Cancel("Destination reached.");return;}
            if(s!=initialPlan||planned.Count==0){
                if(!Plan(s)){Cancel(NoRouteMessage());return;}
                if(NeedsFireDecision(s))return;
            }
            var next=planned[0];
            var command=view.AvailableOptions.FirstOrDefault(c=>c.Actor==actor&&MovementCommand(c)&&CommandCell(c,body)==next);
            if(command==null){Cancel("Movement stopped: that step is no longer available.");return;}
            long revision=s.Revision;
            // No recursive submission from a commit event and no command retained between frames.
            if(ordinary&&s==initialPlan&&command.Kind==CommandKind.BeginWorldStep)
                firstRequest=revision;
            view.ExecuteRouteStep(command,()=>FinishStep(revision));
        }

        private void FinishStep(long revision)
        {
            if(!Active)return;
            var after=view.Snapshot;
            if(after.Revision!=revision+1){Cancel("Movement stopped: the native step did not commit.");return;}
            if(ordinary){
                if(!after.WorldTraversals.Any(x=>x.ActorId==actor)&&after.Encounter==null){Cancel("Movement stopped: no native traversal was produced.");return;}
                if(StartingApproach(revision)&&CampfireScoutedProfile.Staging(after))firstClock=after;
                SubmittedSteps++;earliestStep=Time.unscaledTime+(CampfireScoutedProfile.IsSelected(after)?0:.045f);return;
            }
            var submitted=after.TacticalMoves.SingleOrDefault(x=>x.ActorId==actor&&x.Revision==after.Revision&&x.Kind==TacticalMoveKind.Ordinary);
            if(submitted==null){Cancel("Movement stopped: no native movement receipt was produced.");return;}
            if(approvedFireRoute.Count>0)approvedFireRoute.RemoveAt(0);
            waitingMove=submitted.Id;SubmittedSteps++;earliestStep=Time.unscaledTime+(CampfireScoutedProfile.IsSelected(after)?.08f:.25f);
        }
    }
}
#endif
