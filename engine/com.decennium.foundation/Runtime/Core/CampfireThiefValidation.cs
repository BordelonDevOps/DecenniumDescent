using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>The selected cards consume their existing source grant, resource,
    /// condition journal and tactical move history. No extra save trailer is needed.</summary>
    public static class CampfireThiefValidation
    {
        public const string Owner=CampfireFeintProfile.OwnerId;
        public const string Vanish="thief.arch.vanish", Cunning="thief.base.cunning-movement";
        private static readonly string VanishReceipt=((int)CommandKind.UseVanish).ToString(CultureInfo.InvariantCulture)+"|";
        private static readonly string CunningReceipt=((int)CommandKind.UseCunningMovement).ToString(CultureInfo.InvariantCulture)+"|";
        private static readonly string HideReceipt=((int)CommandKind.Hide).ToString(CultureInfo.InvariantCulture)+"|";

        public static bool Owns(Snapshot s,string feature)
            =>CampfireCoordinatedProfile.IsSelected(s)&&s.CharacterFeatureGrants.Any(g=>
                g.ActorId==Owner&&g.FeatureId==feature&&g.ClassName=="Thief"
                &&g.ClassLevel==(feature==Cunning?4:3)&&g.Origin==CharacterFeatureGrantOrigin.SourceBuildSelection
                &&CampfireGenesisProfile.ValidGrant(s,g));

        public static bool Shape(Command c)
            =>c.Actor==Owner&&CampfireFeintProfile.NoExtraPayload(c)
                &&(c.Kind==CommandKind.UseCunningMovement?CampfireApproachProfile.SupportsAnchor(c.X,c.Y)
                    :(c.Kind==CommandKind.UseVanish||c.Kind==CommandKind.Hide)&&c.X==0&&c.Y==0);

        public static string Episode(long revision)=>"vanish."+revision.ToString(CultureInfo.InvariantCulture);

        internal static void Validate(Snapshot s)
        {
            bool selected=CampfireCoordinatedProfile.IsSelected(s);
            var moves=s.TacticalMoves.Where(x=>x.Kind==TacticalMoveKind.CunningMovement).ToArray();
            if(!selected){
                if(moves.Length!=0)throw new ArgumentException("Cunning Movement needs the coordinated profile.");
                return;
            }
            if(!Owns(s,Cunning)||!Owns(s,Vanish))throw new ArgumentException("Missing selected Thief class card.");
            var journal=s.Conditions.Single(x=>x.Target==Owner);
            var applications=journal.Operations.Where(x=>x.Application?.Source==Vanish).ToArray();
            int spent=0,steps=0,previous=-1;
            foreach(var receipt in s.Receipts){
                if(!receipt.Fingerprint.StartsWith(CunningReceipt,StringComparison.Ordinal)
                    &&!receipt.Fingerprint.StartsWith(VanishReceipt,StringComparison.Ordinal)
                    &&!(s.SourceApproach?.Entry!=null&&receipt.Revision>s.SourceApproach.Entry.Revision
                        &&receipt.Fingerprint.StartsWith(HideReceipt,StringComparison.Ordinal)))continue;
                var command=CommandHistory.Read(receipt);
                var encounter=EncounterHistory.AtRevision(s,receipt.Revision);
                int i=(encounter?.StartRevisions.Count??0)-1;
                while(i>=0&&encounter.StartRevisions[i]>receipt.Revision)i--;
                if(i<0||receipt.Principal!="camp.player"||!Shape(command)||encounter.StartRevisions[i]>=receipt.Revision)
                    throw new ArgumentException("Invalid coordinated Thief command.");
                int turn=encounter.ObservedOrdinals[i];
                if(encounter.ActorAt(turn)!=Owner||command.Target!=encounter.Id+".turn."+turn.ToString(CultureInfo.InvariantCulture))
                    throw new ArgumentException("Thief command not paid on its own turn.");
                if(command.Kind==CommandKind.Hide){
                    if(!s.ObservationActions.Any(x=>x.ActorId==Owner&&x.Kind==ObservationActionKind.Hide
                        &&x.Revision==receipt.Revision&&x.Outcome==ObservationActionOutcome.HideAttempted))
                        throw new ArgumentException("Combat Hide lost its Stealth attempt.");
                    continue;
                }
                if(command.Kind==CommandKind.UseVanish){
                    var op=applications.SingleOrDefault(x=>x.Application.Id==Episode(receipt.Revision));
                    var until=encounter.StartAt(checked(turn+encounter.OrderAt(turn).Count+1));
                    if(++spent>1||op==null||op.Application.Owner!=Owner||op.Application.Kind!="Invisible"
                        ||op.At.Time!=encounter.StartAt(turn)||op.Application.Expires?.Time!=until)
                        throw new ArgumentException("Vanish journal disagrees with activation.");
                    continue;
                }
                if(previous>=0&&encounter.ObservedOrdinals.Count(t=>t>previous&&t<=turn&&encounter.ActorAt(t)==Owner)<2)
                    throw new ArgumentException("Cunning Movement used before its second subsequent start.");
                var path=moves.Where(m=>m.Revision==receipt.Revision).ToArray();
                if(path.Length==0||path.Last().ToX!=command.X||path.Last().ToY!=command.Y)
                    throw new ArgumentException("Cunning Movement ended outside its command.");
                for(int n=0;n<path.Length;n++){
                    var m=path[n];
                    if(m.ActorId!=Owner||m.ResolvedRevision!=receipt.Revision||m.TurnOrdinal!=turn
                        ||m.Status!=TacticalMoveStatus.Completed||m.Reactors.Count!=0||m.CostPaid<=0
                        ||Math.Max(Math.Abs((long)m.ToX-m.FromX),Math.Abs((long)m.ToY-m.FromY))!=1
                        ||!CampfireApproachProfile.SupportsAnchor(m.ToX,m.ToY)
                        ||n!=0&&(m.FromX!=path[n-1].ToX||m.FromY!=path[n-1].ToY))
                        throw new ArgumentException("Invalid Cunning Movement step.");
                }
                previous=turn;steps+=path.Length;
            }
            var pool=s.CampfireResources.SingleOrDefault(x=>x.ActorId==Owner&&x.ResourceId==Vanish);
            if(pool==null||pool.Maximum!=1||pool.InitialAmount!=1||pool.Current!=1-spent
                ||applications.Length!=spent||steps!=moves.Length)
                throw new ArgumentException("Unmatched Thief movement or Vanish payment.");
            // Strict replay checks historical Speed, terrain, occupancy, visibility,
            // early expiry and action payments against the actual simulated turn.
        }
    }
}
