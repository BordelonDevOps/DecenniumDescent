using System.Runtime.CompilerServices;

namespace Decennium.Foundation
{
    public static class CampfireChantCommands
    {
        public static bool Own(CommandKind kind)
            =>kind==CommandKind.StartSacredChant||kind==CommandKind.MaintainSacredChant||kind==CommandKind.EndSacredChant;

        public static bool ValidShape(Command c)
            =>Own(c.Kind)&&c.Actor==CampfireDivineSmiteProfile.OwnerId&&Validation.ValidId(c.Target)
                &&c.Fingerprint==new Command(c.Id,c.Actor,c.ExpectedRevision,c.Kind,c.Target).Fingerprint;

        private static NativeCommandConstraintV1 Denied(string reason,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(reason,"engine/com.decennium.foundation/Runtime/Core/CampfireChantCommands.cs",line);

        internal static NativeCommandConstraintV1 Preflight(Snapshot s,Command c,Authority grant)
        {
            if(!Own(c.Kind))return null;
            if(!CampfireChantProfile.IsSelected(s))return Denied("ChantProfileRequired");
            if(grant.Principal!="camp.player"||!grant.MayUseInventory(c.Actor))return Denied("NotAuthorized");
            return ValidShape(c)?null:Denied("InvalidChantPayload");
        }
    }
}
