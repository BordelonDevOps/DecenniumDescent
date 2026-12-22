#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed class CampfireCunningPreview
    {
        public readonly IReadOnlyList<(int X,int Y)> Route;
        public readonly long Cost,Budget;
        public readonly bool Fire,Uneven;

        internal CampfireCunningPreview(List<(int X,int Y)> route,long cost,long budget,bool fire,bool uneven)
        {Route=route.AsReadOnly();Cost=cost;Budget=budget;Fire=fire;Uneven=uneven;}
    }

    public sealed partial class TestOnlyClubAttackPolicy
    {
        internal CampfireCunningPreview PreviewCunning(Snapshot s,Command option)
        {
            var path=CunningPath(s,option.X,option.Y);
            if(path==null)return null;
            long cost=path.Sum(p=>StepCost(s,option.Actor,p.X,p.Y));
            return new CampfireCunningPreview(path,cost,SourceThiefRules.CunningBudget(s),
                path.Any(p=>CampfireHazardProfile.IsCell(s,p.X,p.Y)),
                path.Any(p=>SharedDeclaredGeometry.TerrainAt(s,tactical,p.X,p.Y)!=TerrainCost.Normal));
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal CampfireCunningPreview PreviewCunning(Snapshot s,Command option)=>bodies.PreviewCunning(s,option);
    }

    public sealed partial class CampfireSourceSession
    {
        /// <summary>Only the live actor's admitted endpoint can expose its paid route.
        /// No actor identifiers, enemy occupancy or observer facts are projected.</summary>
        public CampfireCunningPreview PreviewCunning(Command command)
        {
            lock(gate){
                if(command==null||command.Kind!=CommandKind.UseCunningMovement||!player.Controls(command.Actor)
                    ||!cachedOptions.TryGetValue(command.Actor,out var options)
                    ||!options.Any(c=>ReferenceEquals(c,command)))return null;
                bool read=simulation.TryReadCurrentV1((Snapshot s,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=>{
                    if(s.Revision!=command.ExpectedRevision||!CampfireCoordinatedProfile.IsSelected(s))return null;
                    using var scope=ConditionResolutionScope.EnterRead(context,s);
                    return policy.PreviewCunning(s,command);
                },out CampfireCunningPreview preview);
                return read?preview:null;
            }
        }
    }
}
#endif
