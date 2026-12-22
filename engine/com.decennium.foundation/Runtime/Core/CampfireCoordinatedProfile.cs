using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>Owner-approved class procedures. Only the coordinated TEST_ONLY
    /// successor opts into execution. Historical profiles keep their original calendar.</summary>
    public static class CampfireCoordinatedProfile
    {
        public const string Prefix=CampfireCompletionProfile.Prefix+"a9-";
        // SHA-256 of the four public class and shared combat file digests,
        // ordered by relative ReviewBible path in the qualification manifest.
        public const string SourceRevision="ae741eb090f195fc48914e41bdbd2113fb7aff52d4954cf4c930013ba7f33498";
        public const string Binding="COORDINATED_AMBUSH_V1|"+SourceRevision+"|prepared-watch-15-entry-first-bonus-second-start"
            +"|perceived-entry-move-attack-reveal|independent-finesse|stealth-action|cunning-half-recharge2|vanish-rest"
            +"|frontline-support-v1";
        internal static bool SelectedFingerprint(string value)=>value!=null&&(value.StartsWith(Prefix,StringComparison.Ordinal)
            ||value.StartsWith(CampfireContinuationProfile.Prefix,StringComparison.Ordinal));
        public static bool IsSelected(Snapshot s)=>CampfireCompletionProfile.IsSelected(s)&&SelectedFingerprint(s.ContentFingerprint);

        public static bool Watch(CommandKind k)=>k==CommandKind.PrepareOverwatch||k==CommandKind.CancelPreparedOverwatch;
        public static bool Backstab(CommandKind k)=>k==CommandKind.PrepareBackstab||k==CommandKind.CancelPreparedBackstab;
        public static bool ThiefAction(CommandKind k)=>k==CommandKind.UseCunningMovement||k==CommandKind.UseVanish;
        public static bool Own(CommandKind k)=>Watch(k)||Backstab(k)||ThiefAction(k);
        internal static bool ValidShape(Command c)
        {
            if(ThiefAction(c.Kind))return CampfireThiefValidation.Shape(c);
            if(c.Kind==CommandKind.PrepareBackstab)
                return c.Actor==CampfireFeintProfile.OwnerId&&c.CampfireOpening?.Intent.Kind==CommandKind.AttackMeleeWeapon
                    &&c.Target==c.CampfireOpening.Intent.Target&&c.Actor==c.CampfireOpening.Intent.Actor
                    &&CampfireApproachProfile.Enemies.Contains(c.Target)
                    &&c.Fingerprint==new Command(c.Id,c.Actor,c.ExpectedRevision,c.Kind,c.Target,campfireOpening:c.CampfireOpening).Fingerprint;
            if(!CampfireFeintProfile.NoExtraPayload(c))return false;
            if(c.Kind==CommandKind.CancelPreparedBackstab)
                return c.Actor==CampfireFeintProfile.OwnerId&&Validation.ValidId(c.Target)&&c.X==0&&c.Y==0;
            return c.Actor==CampfireOverwatchProfile.OwnerId&&c.Target==CampfireOverwatchProfile.WeaponId
                &&(c.Kind==CommandKind.CancelPreparedOverwatch?c.X==0&&c.Y==0:
                    c.X>=0&&c.Y>=0&&c.X<=CampfireApproachProfile.Width-3&&c.Y<=CampfireApproachProfile.Height-3);
        }

        internal static NativeCommandConstraintV1 Preflight(Snapshot s,Command c,Authority grant)
        {
            bool combatHide=c.Kind==CommandKind.Hide&&IsSelected(s)&&s.InventoryCombat&&c.ExpectedRevision==s.Revision;
            if(!Own(c.Kind)&&!combatHide)return null;
            const string site="engine/com.decennium.foundation/Runtime/Core/CampfireCoordinatedProfile.cs";
            if(!IsSelected(s))return new NativeCommandConstraintV1("CoordinatedProfileRequired",site,28);
            if(grant.Principal!="camp.player"||!grant.MayUseInventory(c.Actor))
                return new NativeCommandConstraintV1("NotAuthorized",site,30);
            if(combatHide?!CampfireThiefValidation.Shape(c):!ValidShape(c))return new NativeCommandConstraintV1("InvalidCoordinatedPayload",site,31);
            return null;
        }

        // Intent lives only in the canonical receipt stream. Full restore replays
        // every plan against the original stage, loadout and authority.
        internal static void Validate(Snapshot s)
        {
            if(SelectedFingerprint(s.ContentFingerprint)!=IsSelected(s))
                throw new ArgumentException("Invalid coordinated profile.");
            CampfireThiefValidation.Validate(s);
            foreach(var row in s.Receipts) {
                if(!Own(ReceiptKind(row)))continue;
                var c=CommandHistory.Read(row);
                if(!IsSelected(s)||row.Principal!="camp.player"||!ValidShape(c))
                    throw new ArgumentException("Invalid coordinated action receipt.");
            }
        }

        public static CommandKind ReceiptKind(CommandReceipt row)
        {
            var text=row.Fingerprint;
            var length=text.IndexOf('|');
            return length>0&&int.TryParse(text.AsSpan(0,length),NumberStyles.None,CultureInfo.InvariantCulture,out int value)
                ?(CommandKind)value:default;
        }
    }
}
