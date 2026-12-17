#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private sealed class SourceApproachSightBoundary
        {
            internal string Observer,Target,MovingActor;
            internal long EdgeRevision;
            internal RuleQuantity Parameter,RightSample;
            internal RuleTime At;
            internal bool EntryLimit;
        }
        private static bool SourceApproachSightAt(Snapshot s,WorldTraversalRecord edge,string observer,string target,RuleQuantity parameter)
        {
            var moving=ObservationGeometry.AtEdge(edge.FromX,edge.FromY,edge.ToX,edge.ToY,parameter);
            return ObservationRules.DirectSightAt(s,observer,target,
                observer==edge.ActorId?moving:ObservationGeometry.Position(s,observer),
                target==edge.ActorId?moving:ObservationGeometry.Position(s,target));
        }
        // The right-limit convention is explicitly bound by GPT a390e4e5. It supplies
        // threat awareness only; it does not write visual knowledge or clear Hidden.
        private RuleTime BoundSourceApproachSight(Snapshot s,RuleTime maximum,out SourceApproachSightBoundary[] due)
        {
            due=Array.Empty<SourceApproachSightBoundary>();
            if(!CampfireApproachProfile.IsSelected(s)||s.SourceApproach.Phase!=CampfireApproachPhase.Approach
                ||CampfireScoutedProfile.Staging(s))return maximum;
            var edge=s.WorldTraversals.SingleOrDefault(x=>x.Status==WorldTraversalStatus.Moving);
            if(edge==null||!Permissions(s,edge.ActorId).VoluntarySpeed)return maximum;
            long speed=Speed(s,edge.ActorId);
            if(speed<=0)return maximum;
            var from=edge.DistanceFeet.Scale(1,5);long multiplier=CostPerFoot(s,edge);
            var found=new List<SourceApproachSightBoundary>();
            // The authored party already knows the hostile-camp threat. This bounded
            // handoff is defender detection of a committed party approach, not a new
            // general sensory channel or an ordinary NPC patrol producer.
            foreach(string observer in CampfireApproachProfile.Enemies)
                foreach(string target in CampfireApproachProfile.Party) {
                    if(observer==target||(observer!=edge.ActorId&&target!=edge.ActorId)
                        ||SoldierTacticalFeatures.IsAlly(s,observer,target)
                        ||!CampfireApproachProfile.IsLocal(s,observer)||!CampfireApproachProfile.IsLocal(s,target))continue;
                    var stationary=ObservationGeometry.Position(s,observer==edge.ActorId?target:observer);
                    long range=s.ObservationProfiles.Single(x=>x.ActorId==observer).SightRangeFeet;
                    var breaks=ObservationGeometry.VisibilityBreakpoints(s,stationary,edge.FromX,edge.FromY,edge.ToX,edge.ToY,range)
                        .Where(x=>x>=from).Append(from).Distinct().OrderBy(x=>x).ToArray();
                    for(int n=0;n<breaks.Length;n++) {
                        var parameter=breaks[n];
                        var distance=(parameter-from).Scale(5);
                        var duration=distance.Scale(checked(6*multiplier),checked((sourceCampfireCompletion?speed:Speed(s,edge.ActorId))*(edge.Running?2:1)));
                        var at=CampGreens.Add(s.RuleClock,new RuleTime(duration.Numerator,duration.Denominator));
                        if(at>maximum)break;
                        bool direct=SourceApproachSightAt(s,edge,observer,target,parameter);
                        var right=n+1<breaks.Length?(parameter+breaks[n+1]).Scale(1,2):parameter;
                        bool limit=!direct&&parameter<new RuleQuantity(1)&&right>parameter
                            &&SourceApproachSightAt(s,edge,observer,target,right);
                        if(!direct&&!limit)continue;
                        found.Add(new SourceApproachSightBoundary{Observer=observer,Target=target,MovingActor=edge.ActorId,
                            EdgeRevision=edge.StartedRevision,Parameter=parameter,RightSample=right,At=at,EntryLimit=limit});
                        break;
                    }
                }
            if(found.Count==0)return maximum;
            var earliest=found.Min(x=>x.At);due=found.Where(x=>x.At==earliest).ToArray();return earliest;
        }
        private bool ProcessSourceApproachSightBoundary(Snapshot s,Command cause,SourceApproachSightBoundary[] due)
        {
            if(cause==null||!CampfireApproachProfile.IsSelected(s)||s.SourceApproach.Phase!=CampfireApproachPhase.Approach)return false;
            // Clock consumers and condition boundaries run before this revalidation.
            var awareness=s.SourceApproach.Awareness.ToList();
            foreach(var item in due??Array.Empty<SourceApproachSightBoundary>()) {
                if(!item.EntryLimit||item.At!=s.RuleClock||awareness.Any(x=>x.ObserverId==item.Observer&&x.ThreatId==item.Target))continue;
                var edge=s.WorldTraversals.SingleOrDefault(x=>x.ActorId==item.MovingActor&&x.StartedRevision==item.EdgeRevision);
                if(edge==null||edge.Status!=WorldTraversalStatus.Moving||edge.DistanceFeet.Scale(1,5)!=item.Parameter
                    ||item.Parameter>=new RuleQuantity(1)||Remaining(s,edge.ActorId)==default(RuleQuantity)
                    ||!Permissions(s,edge.ActorId).VoluntarySpeed||Speed(s,edge.ActorId)<=0
                    ||!SourceApproachSightAt(s,edge,item.Observer,item.Target,item.RightSample))continue;
                awareness.Add(new SourceThreatAwarenessRecord(item.Observer,item.Target,cause.Id,s.Revision+1,s.RuleClock,
                    SourceThreatEvidenceKind.SightEntryLimit));
            }
            s.SourceApproach=s.SourceApproach.WithAwareness(awareness);
            RefreshSourceApproachAwareness(s,cause);
            if(!SourceApproachEnemyAware(s))return false;
            StartSourceApproachInitiative(s,cause);return true;
        }
        private void ProcessSourceApproachImmediateSight(Snapshot s,Command c)
        {
            if(!CampfireApproachProfile.IsSelected(s)||s.SourceApproach.Phase!=CampfireApproachPhase.Approach)return;
            ObservationRules.Refresh(s,s.RuleClock,s.Revision+1);
            BoundSourceApproachSight(s,s.RuleClock,out var due);
            ProcessSourceApproachSightBoundary(s,c,due);
        }
    }
}
#endif
