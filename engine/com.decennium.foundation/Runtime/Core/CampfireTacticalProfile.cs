using System;
using System.Numerics;
using Decennium.Foundation.Laboratory;

// Keep the established public type and numeric values. Both simulation and
// persisted observation validation now consume it from the engine-free Core.
namespace Decennium.Foundation.Laboratory
{
    public enum CombatCover { None, Half, ThreeQuarters, Total }
}

namespace Decennium.Foundation
{
    /// <summary>TEST_ONLY Campfire cover from committed map coordinates. Sight,
    /// knowledge, line of effect, movement and attack-specific exceptions are
    /// independent checks. This query does not grant permission to observe.</summary>
    public static class CampfireTacticalProfile
    {
        // t1 belongs to the earlier ten-shot profile.
        public const string Prefix=CampfireCompletionProfile.Prefix+"t2-";
        public const string GeometryBinding=CampfireApproachProfile.MapBinding+".slate-end-cover-v1";
        public const string Binding="tactical-v1|"+GeometryBinding
            +"|closed-opaque-rectangles|slate-tips-inner-quarter-closed-three-quarters-outer-half-open-half|strongest-only"
            +"|cover-ac-dex-2-5|steady-aim-half-ac-only|weapons-pincer-angle135-melee-threat"
            +"|scouted-targeted-first-undisturbed-surprise|position-cap2|warden-defence-v1";
        public static bool SelectedFingerprint(string value)=>value!=null&&(value.StartsWith(Prefix,StringComparison.Ordinal)
            ||CampfireCoordinatedProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s)=>CampfireCompletionProfile.IsSelected(s)&&SelectedFingerprint(s.ContentFingerprint);

        public static CombatCover Cover(Snapshot s,string from,string target)
        {
            if(!IsSelected(s))return CombatCover.None;
            var a=WorldPositionResolver.Position(s,from);
            var b=WorldPositionResolver.Position(s,target);
            return At(a.X,a.Y,b.X,b.Y);
        }
        public static CombatCover Cover(Snapshot s,int x,int y,int tx,int ty)
            =>IsSelected(s)?new Segment(4L*x,4L*y,4L*tx,4L*ty,1,1).Grade():CombatCover.None;
        public static CombatCover Cover(Snapshot s,RuleQuantity x,RuleQuantity y,RuleQuantity tx,RuleQuantity ty)
            =>IsSelected(s)?At(x,y,tx,ty):CombatCover.None;

        // Independent common denominators per axis preserve the exact trajectory
        // even for interrupted traversal poses. Integral anchors need no division.
        internal static CombatCover At(RuleQuantity x,RuleQuantity y,RuleQuantity tx,RuleQuantity ty)
            =>new Segment((BigInteger)x.Numerator*tx.Denominator*4,(BigInteger)y.Numerator*ty.Denominator*4,
                (BigInteger)tx.Numerator*x.Denominator*4,(BigInteger)ty.Numerator*y.Denominator*4,
                (BigInteger)x.Denominator*tx.Denominator,(BigInteger)y.Denominator*ty.Denominator).Grade();

        private readonly struct Segment
        {
            private readonly BigInteger x,y,tx,ty,sx,sy;
            internal Segment(BigInteger x,BigInteger y,BigInteger tx,BigInteger ty,BigInteger sx,BigInteger sy)
            {this.x=x;this.y=y;this.tx=tx;this.ty=ty;this.sx=sx;this.sy=sy;}

            // Exact separating-axis test. The rectangle axes and the segment's
            // normal suffice. Coordinates below are quarters of a five-foot cell.
            private bool Crosses(int left,int bottom,int right,int top,bool open=false)
            {
                var l=left*sx;var r=right*sx;var b=bottom*sy;var t=top*sy;
                if(open?(x<=l&&tx<=l||x>=r&&tx>=r||y<=b&&ty<=b||y>=t&&ty>=t)
                    :(x<l&&tx<l||x>r&&tx>r||y<b&&ty<b||y>t&&ty>t))return false;
                var dx=tx-x;var dy=ty-y;
                var offset=BigInteger.Abs(dx*(b+t-2*y)-dy*(l+r-2*x));
                var radius=BigInteger.Abs(dx)*(t-b)+BigInteger.Abs(dy)*(r-l);
                return open?offset<radius:offset<=radius;
            }
            internal CombatCover Grade()
            {
                // The four solid rectangles are exactly CampfireApproachProfile.Opaque:
                // south slate, west slate, and the two closed northern shelters.
                if(Crosses(6,14,34,18)||Crosses(14,22,18,34)
                    ||Crosses(22,42,30,46)||Crosses(34,42,42,46))return CombatCover.Total;
                // Only the slate ends have a low shelf. The stronger grade owns
                // the inner boundary. Tangency at the outside edge leaves the
                // adjacent lane clear. No shelf changes sight or walkability.
                if(Crosses(5,14,35,18)||Crosses(14,21,18,35))return CombatCover.ThreeQuarters;
                if(Crosses(4,14,36,18,true)||Crosses(14,20,18,36,true))return CombatCover.Half;
                return CombatCover.None;
            }
        }
    }
}
