using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>Current concentration and last resolved save. The receipt stream owns
    /// prior chants, payments and maintenance, including the third pulse.</summary>
    public sealed class SourceChantState
    {
        public bool Active;
        public int Pulse;
        public long LastTurn;
        public long SaveRevision, SaveDamage;
        public int SaveRoll, SaveModifier, SaveDc;
        public bool SavePassed;

        public SourceChantState Copy()=>(SourceChantState)MemberwiseClone();
    }

    /// <summary>TEST_ONLY Sacred Chant profiles. Original j1 journals retain
    /// their command set, execution policy and content fingerprint.</summary>
    public static partial class CampfireChantProfile
    {
        public const string Prefix=CampfireCompletionProfile.Prefix+"k1-";
        public const string HealingPrefix=CampfireCompletionProfile.Prefix+"k2-";
        public const byte Marker=0xDD;
        private const string Cleric=CampfireDivineSmiteProfile.OwnerId;
        private const string Feature="cleric.base.sacred-chant";
        private const string Sermon="cleric.arch.sermon-of-purpose";
        // SHA-256 of docs/unity/CAMPFIRE_SACRED_CHANT.md, shared by the control and trial.
        public const string SourceRevision="1b7d7b50ca8dcfd35bdf22adcfe4c4636f27a4897eb72228f82e36b93608adc0";
        public static string Binding(bool healing)=>"CAMPFIRE_CHANT_V1|"+SourceRevision+"|"+Feature+"|"+Sermon
            +(healing?"|healing":"|conviction-only");

        internal static bool SelectedFingerprint(string value)=>value!=null
            &&(value.StartsWith(Prefix,StringComparison.Ordinal)||value.StartsWith(HealingPrefix,StringComparison.Ordinal)
                ||value.StartsWith(CampfireWardProfile.Prefix,StringComparison.Ordinal)
                ||value.StartsWith(CampfireFlankProfile.Prefix,StringComparison.Ordinal)
                ||value.StartsWith(CampfireShelterProfile.Prefix,StringComparison.Ordinal)
                ||value.StartsWith(CampfireRampartProfile.Prefix,StringComparison.Ordinal)
                ||value.StartsWith(CampfireBastionProfile.Prefix,StringComparison.Ordinal)
                ||value.StartsWith(CampfireInfiltrationProfile.Prefix,StringComparison.Ordinal)
                ||value.StartsWith(CampfireTeamProfile.Prefix,StringComparison.Ordinal)
                ||value.StartsWith(CampfireShadeProfile.Prefix,StringComparison.Ordinal)
                ||value.StartsWith(CampfireSentinelProfile.Prefix,StringComparison.Ordinal)
                ||value.StartsWith(CampfireBulwarkProfile.Prefix,StringComparison.Ordinal)
                ||value.StartsWith(CampfireMedicProfile.Prefix,StringComparison.Ordinal));
        public static bool IsSelected(Snapshot s)=>CampfireCompletionProfile.IsSelected(s)
            &&SelectedFingerprint(s.ContentFingerprint);
        public static bool Healing(Snapshot s)=>IsSelected(s)&&(s.ContentFingerprint.StartsWith(HealingPrefix,StringComparison.Ordinal)||CampfireWardProfile.IsSelected(s));

        private static readonly string StartReceipt=((int)CommandKind.StartSacredChant).ToString(CultureInfo.InvariantCulture)+"|";
        private static readonly string MaintainReceipt=((int)CommandKind.MaintainSacredChant).ToString(CultureInfo.InvariantCulture)+"|";
        private static readonly string EndReceipt=((int)CommandKind.EndSacredChant).ToString(CultureInfo.InvariantCulture)+"|";
        private static bool ChantReceipt(CommandReceipt r)=>r.Fingerprint.StartsWith(StartReceipt,StringComparison.Ordinal)
            ||r.Fingerprint.StartsWith(MaintainReceipt,StringComparison.Ordinal)
            ||r.Fingerprint.StartsWith(EndReceipt,StringComparison.Ordinal);
        internal static int RpPaidBefore(Snapshot s,string actor,long revision)=>actor!=Cleric||!IsSelected(s)?0
            :s.Receipts.Count(r=>r.Revision<revision&&r.Fingerprint.StartsWith(StartReceipt,StringComparison.Ordinal));

        private static bool SelectedGrant(Snapshot s,string id,int level)=>s.CharacterFeatureGrants.Any(
            g=>g.ActorId==Cleric&&g.FeatureId==id&&g.ClassName=="Cleric"&&g.ClassLevel==level
                &&g.Origin==CharacterFeatureGrantOrigin.SourceBuildSelection&&CampfireGenesisProfile.ValidGrant(s,g));

        // Return the exact second-pulse revisions so both Smite and Invocation
        // validate against the same ordered, capped Conviction balance.
        internal static long[] ValidateState(Snapshot s,Validation.ReceiptReader reader)
        {
            bool selected=IsSelected(s);
            var state=s.SourceChant;
            if((state!=null)!=selected||SelectedFingerprint(s.ContentFingerprint)!=selected)
                throw new ArgumentException("Sacred Chant envelope mismatch.");
            if(!selected) {
                if(s.Receipts.Any(ChantReceipt))throw new ArgumentException("Sacred Chant receipt outside a chant profile.");
                return Array.Empty<long>();
            }
            if(!SelectedGrant(s,Feature,2)||!SelectedGrant(s,Sermon,4))
                throw new ArgumentException("Missing selected Bishop grants.");

            var grants=new List<long>();
            FixedEncounterRecord latest=null;
            long startRevision=0,pulseRevision=0;
            int startedTurn=-1,last=-1,pulse=0;
            foreach(var receipt in s.Receipts.Where(ChantReceipt).OrderBy(r=>r.Revision)) {
                var c=reader.Read(receipt);
                var e=EncounterHistory.AtRevision(s,receipt.Revision);
                int index=(e?.StartRevisions.Count??0)-1;
                while(index>=0&&e.StartRevisions[index]>receipt.Revision)index--;
                if(receipt.Principal!="camp.player"||!CampfireChantCommands.ValidShape(c)
                    ||index<0||e.StartRevisions[index]>=receipt.Revision)
                    throw new ArgumentException("Invalid Sacred Chant receipt.");
                int turn=e.ObservedOrdinals[index];
                if(e.ActorAt(turn)!=Cleric||c.Target!=e.Id+".turn."+turn.ToString(CultureInfo.InvariantCulture))
                    throw new ArgumentException("Sacred Chant must use the Cleric's current turn.");
                if(c.Kind==CommandKind.EndSacredChant) {
                    if(e!=latest||pulse<1||pulse>=3||turn>(long)last+e.OrderAt(last).Count)
                        throw new ArgumentException("No active Sacred Chant to release.");
                    pulse=0;
                    continue;
                }
                if(c.Kind==CommandKind.StartSacredChant) {
                    if(e==latest&&startedTurn==turn)throw new ArgumentException("Repeated Sacred Chant start.");
                    startedTurn=turn;
                    startRevision=receipt.Revision;
                    pulse=1;
                } else {
                    if(e!=latest||pulse<1||pulse>=3||turn!=(long)last+e.OrderAt(last).Count)
                        throw new ArgumentException("Sacred Chant maintenance skipped or duplicated a pulse.");
                    if(++pulse==2)grants.Add(receipt.Revision);
                }
                pulseRevision=receipt.Revision;
                last=turn;
                latest=e;
            }
            if(state.Active) {
                if(!s.InventoryCombat||latest==null||latest!=s.Encounter||pulse<1||pulse>2
                    ||state.Pulse!=pulse||state.LastTurn!=last||latest.TurnOrdinal>(long)last+latest.OrderAt(last).Count
                    ||!s.Lives.Any(l=>l.ActorId==Cleric&&!l.Dead&&l.Hp>0))
                    throw new ArgumentException("Sacred Chant concentration has no live pulse.");
            } else if(state.Pulse!=0||state.LastTurn!=0)
                throw new ArgumentException("Inactive Sacred Chant retained a pulse.");
            if(state.SaveRevision==0) {
                if(state.SaveRoll!=0||state.SaveDamage!=0||state.SaveModifier!=0||state.SaveDc!=0||state.SavePassed)
                    throw new ArgumentException("Sacred Chant has unbound concentration data.");
            } else if(startRevision==0||state.SaveRevision<=startRevision||state.SaveRevision>s.Revision
                ||!s.Receipts.Any(r=>r.Revision==state.SaveRevision&&!ChantReceipt(r))
                ||pulse==3&&state.SaveRevision>=pulseRevision
                ||!state.SavePassed&&(state.Active||state.SaveRevision<=pulseRevision)
                ||state.SaveRoll<1||state.SaveRoll>20||state.SaveModifier< -100||state.SaveModifier>100
                ||state.SaveDamage<=0||state.SaveDc!=Math.Max(10L,state.SaveDamage/2)
                ||state.SavePassed!=(state.SaveRoll+state.SaveModifier>=state.SaveDc))
                throw new ArgumentException("Invalid Sacred Chant concentration save.");
            // Native replay verifies interruption, the latest damage packet,
            // actual draw and modifiers, payments and recipient HP at each pulse.
            return grants.ToArray();
        }
    }
}
