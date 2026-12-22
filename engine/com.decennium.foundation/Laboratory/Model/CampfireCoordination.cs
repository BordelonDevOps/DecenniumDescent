#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public static partial class CampfireCoordination
    {
        // The last qualifying plan before entry is a receipt, not an extra mutable
        // designation. Once in combat, only native Overwatch records govern firing.
        public static Command OverwatchPlan(Snapshot s)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s))return null;
            for(int i=s.Receipts.Length-1;i>=0;i--) {
                var row=s.Receipts[i];
                var kind=CampfireCoordinatedProfile.ReceiptKind(row);
                if(kind==CommandKind.CancelPreparedOverwatch)return null;
                if(kind==CommandKind.BeginWorldStep&&CommandHistory.Read(row).Actor==CampfireOverwatchProfile.OwnerId)
                    return null;
                if(kind==CommandKind.PrepareOverwatch)return CommandHistory.Read(row);
            }
            return null;
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static bool CoordinationPlan(CommandKind kind)=>CampfireCoordinatedProfile.Watch(kind)||CampfireCoordinatedProfile.Backstab(kind);

        private NativeCommandConstraintV1 CoordinationPlanConstraint(Snapshot s,Command c)
        {
            if(CampfireCoordinatedProfile.Backstab(c.Kind))return BackstabPlanConstraint(s,c);
            if(!CampfireCoordinatedProfile.IsSelected(s)||!CampfireScoutedProfile.Staging(s)
                ||s.SourceApproach.Phase!=CampfireApproachPhase.Approach||s.WorldTraversals.Length!=0)
                return ApproachConstraint("RequiresStationaryScoutedApproach");
            if(c.Kind==CommandKind.CancelPreparedOverwatch)
                return CampfireCoordination.OverwatchPlan(s)==null?ApproachConstraint("NoPreparedOverwatch"):null;
            string reason=PreparedOverwatchFailure(s,c.Actor,c.X,c.Y);
            return reason==null?null:ApproachConstraint(reason);
        }

        private IEnumerable<Command> DiscoverCoordinatedPlans(Snapshot s,string actor,string prefix)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s)||!CampfireScoutedProfile.Staging(s)
                ||s.WorldTraversals.Length!=0||s.SourceApproach.Phase!=CampfireApproachPhase.Approach)yield break;
            if(actor==CampfireSourceRosterContent.Thief)
                foreach(var plan in DiscoverBackstabPlans(s,actor))yield return plan;
            if(actor==CampfireOverwatchProfile.OwnerId) {
                if(CampfireCoordination.OverwatchPlan(s)!=null)
                    yield return new Command(prefix+".unwatch",actor,s.Revision,CommandKind.CancelPreparedOverwatch,CampfireOverwatchProfile.WeaponId);
                for(int x=0;x<=CampfireApproachProfile.Width-3;x++)
                    for(int y=0;y<=CampfireApproachProfile.Height-3;y++)
                        yield return new Command(prefix+".watch."+x.ToString(CultureInfo.InvariantCulture)+"."+y.ToString(CultureInfo.InvariantCulture),
                            actor,s.Revision,CommandKind.PrepareOverwatch,CampfireOverwatchProfile.WeaponId,x,y);
            }
        }
    }
}
#endif
