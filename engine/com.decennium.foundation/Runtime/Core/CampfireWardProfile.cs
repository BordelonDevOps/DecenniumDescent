using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation
{
    // The immutable attack is recovered from the declaring receipt. A pending
    // reaction never carries a precomputed attack roll or projected damage.
    public sealed class SourceWardState
    {
        public string WardTarget="",ShieldTarget="",SanctuaryTarget="",PendingAttacker="",PendingTarget="",SaveActor="";
        public long WardRevision,ShieldRevision,SanctuaryRevision,PendingRevision,SaveRevision,SaveDamage;
        public int SanctuaryDc,StableD4,SaveRoll,SaveModifier,SaveDc,RpPaid;
        public bool MagicThisTurn,ShieldPending,SavePassed;
        public RuleTime SanctuaryUntil;
        public CastingStrainRecord Strain=new CastingStrainRecord(CampfireDivineSmiteProfile.OwnerId);
        // One entry per point actually spent, including any ranked surcharge.
        public List<long> Paid=new List<long>();
        // At most one interval per actual attacker for the current Sanctuary.
        public Dictionary<string,long> Intervals=new Dictionary<string,long>(StringComparer.Ordinal);
        public HashSet<string> Blocked=new HashSet<string>(StringComparer.Ordinal);
        public SourceWardState Copy(){
            var copy=(SourceWardState)MemberwiseClone();
            copy.Paid=new List<long>(Paid);
            copy.Intervals=new Dictionary<string,long>(Intervals,StringComparer.Ordinal);
            copy.Blocked=new HashSet<string>(Blocked,StringComparer.Ordinal);
            return copy;
        }
        public void EndSanctuary(){
            SanctuaryTarget="";SanctuaryRevision=0;SanctuaryDc=0;SanctuaryUntil=default;
            Intervals.Clear();Blocked.Clear();
        }
        public void ClearAttack(){PendingAttacker=PendingTarget="";PendingRevision=0;ShieldPending=false;}
    }

    public static class CampfireWardProfile
    {
        public const string Prefix=CampfireCompletionProfile.Prefix+"d1-";
        public const string Binding="CAMPFIRE_CLERIC_WARD_V1|07679870804c972e2fa26ff3951537dd6ce5e12c94495429318c2c2fbb61bfc0";
        private const string Owner=CampfireDivineSmiteProfile.OwnerId;
        public static bool IsSelected(Snapshot s)=>CampfireCompletionProfile.IsSelected(s)
            &&(s.ContentFingerprint.StartsWith(Prefix,StringComparison.Ordinal)||CampfireMedicProfile.IsSelected(s));
        public static bool Own(CommandKind k)=>k==CommandKind.CastShield||k==CommandKind.DeclineShield||
            k==CommandKind.CastArcaneWard||k==CommandKind.CastSanctuary||k==CommandKind.CastSpareTheDying||k==CommandKind.EndSanctuary;
        public static bool IsResponse(CommandKind k)=>k==CommandKind.CastShield||k==CommandKind.DeclineShield;
        public static bool IsMagicAction(CommandKind k)=>k==CommandKind.UseDivineInvocation||k==CommandKind.UseDivineSmite
            ||k==CommandKind.UseHealingRite||k==CommandKind.UseConsecrate
            ||k==CommandKind.StartSacredChant||k==CommandKind.MaintainSacredChant;
        internal static bool ValidShape(Command c)=>Own(c.Kind)&&c.Actor==Owner&&Validation.ValidId(c.Target)
            &&(c.X==0||c.Kind==CommandKind.CastSanctuary&&c.X==1)
            &&c.Fingerprint==new Command(c.Id,c.Actor,c.ExpectedRevision,c.Kind,c.Target,c.X).Fingerprint;
        private static NativeCommandConstraintV1 Deny(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Runtime/Core/CampfireWardProfile.cs",line);
        internal static NativeCommandConstraintV1 Preflight(Snapshot s,Command c,Authority authority)
        {
            if(!Own(c.Kind))return null;
            if(!IsSelected(s))return Deny("ClericDefenseUnavailable");
            if(authority.Principal!="camp.player"||!authority.MayUseInventory(Owner))return Deny("NotAuthorized");
            return ValidShape(c)?null:Deny("InvalidWardPayload");
        }

        internal static int PaidBefore(Snapshot s,string actor,long revision)=>actor!=Owner||s.SourceWard==null
            ?0:s.SourceWard.Paid.Count(x=>x<revision);

        // Preserve legacy receipt decoding. Only look for the new discriminants
        // when the defense profile is absent.
        private static readonly string[] WardKinds=Enum.GetValues(typeof(CommandKind)).Cast<CommandKind>()
            .Where(Own).Select(k=>((int)k).ToString(System.Globalization.CultureInfo.InvariantCulture)+"|").ToArray();
        internal static void Validate(Snapshot s,Validation.ReceiptReader reader)
        {
            var w=s.SourceWard;
            if((w!=null)!=IsSelected(s))throw new ArgumentException("Invalid Cleric defense envelope.");
            if(w==null){
                foreach(var r in s.Receipts)
                    foreach(var prefix in WardKinds)
                        if(r?.Fingerprint?.StartsWith(prefix,StringComparison.Ordinal)==true)
                            throw new ArgumentException("Unexpected defense receipt.");
                return;
            }
            if(w.Paid==null||w.Strain==null||w.Strain.ActorId!=Owner||w.Paid.Count!=w.RpPaid
                ||w.StableD4<0||w.StableD4>4||w.Blocked.Any(x=>!w.Intervals.ContainsKey(x))
                ||w.Intervals.Keys.Any(x=>!CampfireApproachProfile.Enemies.Contains(x)))
                throw new ArgumentException("Invalid Cleric defense ledger.");
            void Target(string target,long revision,CommandKind kind){
                if(target==""&&revision==0)return;
                var receipt=s.Receipts.SingleOrDefault(r=>r.Revision==revision);
                if(!s.InventoryCombat||receipt==null||reader.Read(receipt).Kind!=kind||reader.Read(receipt).Target!=target)
                    throw new ArgumentException("Unbound ward.");
            }
            Target(w.WardTarget,w.WardRevision,CommandKind.CastArcaneWard);
            Target(w.ShieldTarget,w.ShieldRevision,CommandKind.CastShield);
            Target(w.SanctuaryTarget,w.SanctuaryRevision,CommandKind.CastSanctuary);
            if(w.SanctuaryTarget!=""?(s.SourceChant.Active||w.SanctuaryDc<14||w.SanctuaryDc>15||w.SanctuaryUntil<=s.RuleClock
                ||!s.Lives.Any(x=>x.ActorId==Owner&&x.Hp>0&&!x.Dead))
                :w.SanctuaryDc!=0||w.SanctuaryUntil!=default(RuleTime)||w.Intervals.Count!=0)
                throw new ArgumentException("Invalid Sanctuary concentration.");
            if(w.PendingRevision==0){
                if(w.ShieldPending||w.PendingAttacker!=""||w.PendingTarget!="")throw new ArgumentException("Stale Shield response.");
            }else{
                var source=s.Receipts.SingleOrDefault(r=>r.Revision==w.PendingRevision);
                if(!s.InventoryCombat||source==null||s.Revision!=w.PendingRevision+(w.ShieldPending?0:1)
                    ||!CampfireApproachProfile.Enemies.Contains(w.PendingAttacker)||!CampfireApproachProfile.Party.Contains(w.PendingTarget))
                    throw new ArgumentException("Stale Shield declaration.");
                var cmd=reader.Read(source);
                if(cmd.Actor!=w.PendingAttacker||!(cmd.Kind==CommandKind.AttackCreatureFeature&&cmd.Target==w.PendingTarget
                    ||cmd.Kind==CommandKind.RespondOpportunityAttack&&cmd.Combat?.Choice==true))
                    throw new ArgumentException("Invalid incoming attack.");
                if(!w.ShieldPending){
                    var answer=reader.Read(s.Receipts.Single(r=>r.Revision==s.Revision));
                    if(!IsResponse(answer.Kind)||answer.Target!=w.PendingTarget)throw new ArgumentException("Missing Shield response.");
                }
            }
            if(w.SaveRevision==0?w.SaveRoll!=0||w.SaveDamage!=0||w.SavePassed||w.SaveDc!=0||w.SaveModifier!=0||w.SaveActor!=""
                :w.SaveRevision<1||w.SaveRevision>s.Revision||w.SaveRoll<1||w.SaveRoll>20||w.SaveDamage<0
                    ||w.SavePassed!=((long)w.SaveRoll+w.SaveModifier>=w.SaveDc)
                    ||(w.SaveDamage>0?w.SaveActor!=Owner||w.SaveDc!=Math.Max(10,w.SaveDamage/2)
                       :!CampfireApproachProfile.Enemies.Contains(w.SaveActor)||w.SaveDc<14||w.SaveDc>15))
                throw new ArgumentException("Invalid Sanctuary roll.");

            // Reconstruct payments and spell cadence from native ordered receipts.
            // The sealed policy replay separately enforces hands, actual targets,
            // attack continuation, turn intervals, clocks and individual draws.
            var strain=new CastingStrainRecord(Owner);
            int paid=0;bool magic=false;
            foreach(var r in s.Receipts.OrderBy(x=>x.Revision)){
                var cmd=reader.Read(r);
                if(Own(cmd.Kind)&&(!ValidShape(cmd)||r.Principal!="camp.player"))throw new ArgumentException("Invalid defense command.");
                if(cmd.Actor!=Owner)continue;
                if(cmd.Kind==CommandKind.EndRegularTurn||cmd.Kind==CommandKind.EndFixedEncounter){
                    if(!magic)strain=strain.ReduceAtSettledEnd(1);
                    magic=false;
                }
                if(IsMagicAction(cmd.Kind))magic=true;
                if(cmd.Kind==CommandKind.UseDivineInvocation){
                    var use=s.SourceInvocation.Uses.Single(x=>x.Revision==r.Revision);
                    if(use.DissonanceBefore!=strain.Dissonance)throw new ArgumentException("Unbound Invocation vent.");
                    strain=strain.ReduceAtSettledEnd(1);
                }
                if(!Own(cmd.Kind)||cmd.Kind==CommandKind.DeclineShield||cmd.Kind==CommandKind.EndSanctuary)continue;
                string spell=cmd.Kind==CommandKind.CastShield?"shield":cmd.Kind==CommandKind.CastSanctuary?"sanctuary":
                    cmd.Kind==CommandKind.CastArcaneWard?"arcane-ward":"spare-the-dying";
                bool ranked=spell=="shield"||spell=="sanctuary";
                if(ranked){
                    if(strain.RankedBlocked(2,4))throw new ArgumentException("Ranked spell blocked.");
                    int cost=2+strain.RankedSurcharge(2,4);
                    for(int i=0;i<cost;i++)
                        if(paid>=w.Paid.Count||w.Paid[paid++]!=r.Revision)throw new ArgumentException("Missing spell payment.");
                }
                strain=strain.BeginAdmittedCast(spell,ranked?1:0,r.Revision);
                if(cmd.Kind!=CommandKind.CastShield)magic=true;
                else {
                    var encounter=EncounterHistory.AtRevision(s,r.Revision);
                    int index=encounter.StartRevisions.Count-1;
                    while(index>=0&&encounter.StartRevisions[index]>r.Revision)index--;
                    if(index>=0&&encounter.ActorAt(encounter.ObservedOrdinals[index])==Owner)magic=true;
                }
            }
            if(paid!=w.RpPaid||magic!=w.MagicThisTurn||strain.Dissonance!=w.Strain.Dissonance
                ||strain.LastSpellId!=w.Strain.LastSpellId||strain.Refrain!=w.Strain.Refrain||strain.LastCastRevision!=w.Strain.LastCastRevision)
                throw new ArgumentException("Cleric defense cadence drift.");
        }
    }
}
