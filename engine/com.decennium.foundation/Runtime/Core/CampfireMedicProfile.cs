using System;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation
{
    // Retain the stabilization die even if immediate recovery clears its timer.
    // The kit remains a real ledger lot. This is evidence, never a second pool.
    public sealed class SourceTraumaUse
    {
        public string CommandId { get; }
        public long Revision { get; }
        public string TargetId { get; }
        public uint RandomBefore { get; }
        public uint RandomAfter { get; }
        public int StableD4 { get; }
        public long ActualGain { get; }

        public SourceTraumaUse(string commandId,long revision,string targetId,uint randomBefore,uint randomAfter,
            int stableD4,long actualGain)
        {
            if(!Validation.ValidId(commandId)||revision<=0||!Validation.ValidId(targetId)||randomBefore==0
                ||randomAfter==0||stableD4<1||stableD4>4||actualGain<0||actualGain>1)
                throw new ArgumentException("Invalid Trauma Response use.");
            CommandId=commandId;Revision=revision;TargetId=targetId;RandomBefore=randomBefore;
            RandomAfter=randomAfter;StableD4=stableD4;ActualGain=actualGain;
        }
    }

    public static class CampfireMedicProfile
    {
        public const string Prefix=CampfireCompletionProfile.Prefix+"m1-";
        public const byte Marker=0xdf;
        public const string OwnerId=CampfireDivineSmiteProfile.OwnerId;
        public const string KitId=OwnerId+".healer-s-kit.1",LotId=OwnerId+".healer-kit.charges";
        public const int Charges=10;
        // EQUIPMENT_ITEM_PROCEDURES.md and ANCESTRY_BACKGROUND_PLAYTEST.md in ReviewBible.
        public const string Binding="CAMPFIRE_MEDIC_V1|ea0b6c89191160c9e56a97563d55e9f1022bd1b7b732c648fd0c3882aab2a050"
            +"|2bb46707d22caee6e669f6d5978db0ef30211d61049c7a88818f92cf7461e384"
            +"|trauma-response|adjacent-dying-ally|action|charge|stable-d4|direct-recovery-1";
        private static readonly string ReceiptPrefix=((int)CommandKind.UseTraumaResponse).ToString(CultureInfo.InvariantCulture)+"|";
        public static bool IsSelected(Snapshot s)=>CampfireCompletionProfile.IsSelected(s)
            &&(s.ContentFingerprint.StartsWith(Prefix,StringComparison.Ordinal)||CampfireBulwarkProfile.IsSelected(s));
        public static string ReservationId(long revision)=>"camp.medic.charge."+revision.ToString(CultureInfo.InvariantCulture);

        public static int Remaining(Snapshot s)
        {
            if(!IsSelected(s))return 0;
            var lot=s.Work?.Lots.SingleOrDefault(x=>x.Id==LotId);
            return lot!=null&&lot.UnitId=="healer-kit-charge"&&lot.Amount.Denominator==1&&lot.Amount.Numerator<=Charges
                ?(int)lot.Amount.Numerator:0;
        }

        public static bool ValidShape(Command c)=>c!=null&&c.Kind==CommandKind.UseTraumaResponse&&c.Actor==OwnerId
            &&c.Target!=OwnerId&&CampfireApproachProfile.Party.Contains(c.Target)
            &&c.Fingerprint==new Command(c.Id,c.Actor,c.ExpectedRevision,c.Kind,c.Target).Fingerprint;

        private static NativeCommandConstraintV1 Denied(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Runtime/Core/CampfireMedicProfile.cs",line);

        internal static NativeCommandConstraintV1 Preflight(Snapshot s,Command c,Authority grant)
        {
            if(c.Kind!=CommandKind.UseTraumaResponse)return null;
            if(!IsSelected(s))return Denied("TraumaResponseUnavailable");
            if(grant.Principal!="camp.player"||!grant.Controls(OwnerId)||!grant.MayUseInventory(OwnerId))
                return Denied("NotAuthorized");
            if(!ValidShape(c))return Denied("InvalidTraumaResponsePayload");
            return grant.Controls(c.Target)?null:Denied("NotAuthorized");
        }

        public static void Record(Snapshot s,Command c,uint randomBefore,int stableD4,long actualGain)
        {
            if(!IsSelected(s)||!ValidShape(c)||s.SourceTrauma.Length>=Charges)
                throw new ArgumentException("Unbound Trauma Response.");
            s.SourceTrauma=s.SourceTrauma.Append(new SourceTraumaUse(c.Id,s.Revision+1,c.Target,
                randomBefore,s.RandomState,stableD4,actualGain)).ToArray();
        }

        internal static void Validate(Snapshot s,Validation.ReceiptReader reader)
        {
            var uses=s.SourceTrauma;
            if(uses==null||uses.Length>Charges)throw new ArgumentException("Invalid Trauma Response history.");
            bool Trauma(CommandReceipt r)=>r.Fingerprint.StartsWith(ReceiptPrefix,StringComparison.Ordinal);
            if(!IsSelected(s)){
                if(uses.Length!=0||s.Receipts.Any(Trauma))
                    throw new ArgumentException("Unexpected Trauma Response history.");
                return;
            }
            var full=new RuleQuantity(Charges);
            if(CampfireGenesisProfile.Character(s,OwnerId)?.BackgroundId!="battlefield-medic"
                ||!s.CampfireGenesis.Allocations.Any(x=>x.ActorId==OwnerId&&x.Kind=="BackgroundCapability"&&x.ProfileId=="trauma-response")
                ||!s.CampfireGenesis.Allocations.Any(x=>x.ActorId==OwnerId&&x.Kind=="KitCharges"&&x.ProfileId=="adventuring-gear.healer-s-kit"
                    &&x.Quantity==full&&x.Unit=="charge")
                ||!s.PortableEquipment.Any(x=>x.Id==KitId&&x.OwnerId==OwnerId&&x.ProfileId=="adventuring-gear.healer-s-kit")
                ||!s.InventoryLots.Any(x=>x.LotId==LotId&&x.ParentId==""&&x.OwnerId==OwnerId&&x.CreatedAmount==full)
                ||!s.Work.Lots.Any(x=>x.Id==LotId&&x.UnitId=="healer-kit-charge"&&x.Amount==new RuleQuantity(Charges-uses.Length)))
                throw new ArgumentException("Medic allocation or remaining charges changed.");

            var claims=s.Work.Reservations.Where(x=>x.LotId==LotId).ToArray();
            var receipts=s.Receipts.Where(Trauma).OrderBy(r=>r.Revision).ToArray();
            if(claims.Length!=uses.Length||receipts.Length!=uses.Length)
                throw new ArgumentException("Unmatched Trauma Response charge.");
            for(int i=0;i<uses.Length;i++){
                var use=uses[i];var receipt=receipts[i];var command=reader.Read(receipt);
                if(use==null||receipt.Principal!="camp.player"||!ValidShape(command)||use.Revision!=receipt.Revision
                    ||use.CommandId!=receipt.Id||use.TargetId!=command.Target
                    ||!claims.Any(x=>x.Id==ReservationId(use.Revision)&&x.JobId==use.CommandId
                        &&x.Amount==new RuleQuantity(1)&&x.Status==ReservationStatus.Consumed))
                    throw new ArgumentException("Unbound Trauma Response charge.");
                // Replay verifies the state entering the draw and any recovery prohibition.
                var draw=DiceStream.Draw(use.RandomBefore,4);
                if(use.StableD4!=draw.Value+1||use.RandomAfter!=draw.NextState)
                    throw new ArgumentException("Invalid Trauma Response draw.");
            }
        }
    }
}
