using System;
using System.Globalization;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation
{
    /// <summary>The actual positions and selected geometry at one paid observation. This is
    /// part of its existing assessment record, never a refreshed view or second effect ledger.</summary>
    public sealed class TacticalAssessmentSourceContext
    {
        public RuleQuantity SourceX { get; }
        public RuleQuantity SourceY { get; }
        public RuleQuantity EnemyX { get; }
        public RuleQuantity EnemyY { get; }
        public string GeometryBinding { get; }
        public CombatCover Cover { get; }
        public TacticalAssessmentSourceContext(RuleQuantity sourceX,RuleQuantity sourceY,RuleQuantity enemyX,RuleQuantity enemyY)
            :this(sourceX,sourceY,enemyX,enemyY,CampfireCommanderProfile.GeometryBinding){}
        public TacticalAssessmentSourceContext(RuleQuantity sourceX,RuleQuantity sourceY,RuleQuantity enemyX,RuleQuantity enemyY,string geometryBinding)
        {
            if(geometryBinding!=CampfireCommanderProfile.GeometryBinding&&geometryBinding!=CampfireTacticalProfile.GeometryBinding)
                throw new ArgumentException("Unknown assessment geometry.",nameof(geometryBinding));
            SourceX=sourceX;SourceY=sourceY;EnemyX=enemyX;EnemyY=enemyY;GeometryBinding=geometryBinding;
            // Retain raw cover at the paid positions. Attacker-specific exceptions
            // and later movement cannot alter this historical observation.
            Cover=geometryBinding==CampfireTacticalProfile.GeometryBinding
                ?CampfireTacticalProfile.At(sourceX,sourceY,enemyX,enemyY):CombatCover.None;
        }
        public bool SameAs(TacticalAssessmentSourceContext x)=>x!=null&&SourceX==x.SourceX&&SourceY==x.SourceY
            &&EnemyX==x.EnemyX&&EnemyY==x.EnemyY&&GeometryBinding==x.GeometryBinding;
    }
    /// <summary>Source-built paid Tactical Assessment, retaining the existing effect and
    /// Recharge3 records. Canonical policy replay owns historical physical observation facts.</summary>
    public static class CampfireCommanderProfile
    {
        public const string Prefix=CampfireCompletionProfile.Prefix+"c1-";
        public const string Binding="commander-v1|source-level4-soldier|selected-assessment60-bonus-plus1|paid-armor-cover-position|"
            +"suppression-action-3-standard-15ft-centered-up-to3-perceived-clear|tier1-shared-1d6-save-dex-half|"
            +"fail-speed-minus10-next-own-end|independent-recharge3|wire134";
        public const byte Marker=0xDC;
        public const string GeometryBinding=CampfireApproachProfile.MapBinding+".no-partial-cover";
        public static string GeometryBindingFor(Snapshot s)=>CampfireTacticalProfile.IsSelected(s)?CampfireTacticalProfile.GeometryBinding:GeometryBinding;
        public const string OwnerId=CampfireRepositionProfile.OwnerId;
        // Pincer and Equipped Touch reuse the Commander wire records. Keep all tags the same
        // length so the full manifest digest still fits a 96-character ID.
        public const string PincerPrefix=CampfireCompletionProfile.Prefix+"w1-";
        public const string EquippedTouchPrefix=CampfireCompletionProfile.Prefix+"h1-";
        public static bool SelectedFingerprint(string value)=>value!=null&&
            (value.StartsWith(Prefix,StringComparison.Ordinal)||value.StartsWith(PincerPrefix,StringComparison.Ordinal)
                ||value.StartsWith(EquippedTouchPrefix,StringComparison.Ordinal)||CampfireTacticalProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool IsCommand(CommandKind kind)=>kind==CommandKind.TacticalAssessment||kind==CommandKind.SuppressionFire;
        // Suppression is an area save, so its wound belongs to the volley target
        // rather than a melee or ranged attack record. Validate both RNG segments.
        internal static bool ValidVolleyWound(Snapshot s,SourceAuraOfFaithSaveRecord save)
        {
            if(!IsSelected(s)||save.Consumer!=AuraSaveConsumer.Wound||save.AutomaticFailure||save.Dc!=10
                ||save.OtherTemporaryBonus!=0)return false;
            var volley=s.SuppressionFireVolleys.FirstOrDefault(v=>v.Id==save.CauseId&&v.Revision==save.Revision
                &&v.At==save.At&&v.SourceActorId==OwnerId);
            var target=volley?.Targets.FirstOrDefault(t=>t.TargetActorId==save.Qualification.TargetId);
            if(target==null||target.AfterDefense<=0||target.LifeWords<=0||target.LifeRandomBefore!=save.RandomBefore)return false;
            var wound=DiceStream.Draw(save.RandomBefore,20);
            if(save.Natural!=wound.Value+1||save.RandomAfter!=wound.NextState||save.WordsConsumed!=wound.WordsConsumed)return false;
            if(target.LifeWords==save.WordsConsumed)return target.LifeRandomAfter==save.RandomAfter;
            if(save.Dc-save.Total<5)return false;
            var injury=DiceStream.Draw(save.RandomAfter,6);
            return target.LifeRandomAfter==injury.NextState&&target.LifeWords==save.WordsConsumed+injury.WordsConsumed;
        }
        public static bool PaidVolley(Snapshot s,Command action)=>action.Kind==CommandKind.SuppressionFire&&IsSelected(s)
            &&s.SuppressionFireVolleys.Any(x=>x.Id==action.Id&&x.SourceActorId==action.Actor&&x.Revision==action.ExpectedRevision+1);
        public static bool Owns(Snapshot s,string actor,CommandKind kind)=>IsSelected(s)&&IsCommand(kind)&&actor==OwnerId
            &&s.CharacterFeatureGrants.Any(g=>g.ActorId==actor&&g.FeatureId==(kind==CommandKind.TacticalAssessment?CharacterFeatureIds.TacticalAssessment:CharacterFeatureIds.SuppressionFire)
                &&g.ClassName=="Soldier"&&g.ClassLevel==3&&g.Origin==CharacterFeatureGrantOrigin.SourceBuildSelection
                &&CampfireGenesisProfile.ValidGrant(s,g));
        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s,Command c)
        {
            if(!IsSelected(s)||!IsCommand(c.Kind))return null;
            var r=c.Combat;
            bool valid=c.Kind==CommandKind.TacticalAssessment
                ? r!=null&&Validation.ValidId(r.TurnId)&&Validation.ValidId(r.WeaponId)&&Validation.ValidId(c.Target)
                    &&r.Stance==0&&!r.Choice&&r.Knockout==AttackKnockoutMode.OrdinaryOutcome&&r.PressInstruction==PressHitInstruction.ArmOrReplace
                    &&r.FeatureId==""&&!r.WeaponAbility.HasValue&&r.WeaponGripHands==0&&c.X==0&&c.Y==0&&c.SuppressionFire==null
                : r==null&&c.Target==""&&c.SuppressionFire?.WeaponId==CampfireOverwatchProfile.WeaponId
                    &&c.X>=1&&c.X<CampfireApproachProfile.Width-1&&c.Y>=1&&c.Y<CampfireApproachProfile.Height-1;
            if(c.Actor!=OwnerId||!valid||c.CampfireOpening!=null||c.CampfireInitiativeTie!=null
                ||c.Inventory!=null||c.Advancement!=null||c.Ranged!=null
                ||c.OverwatchRider!=OverwatchRider.None||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null
                ||c.HarvestSelection!=null||c.MiningSelection!=null||c.ProspectingExposure!=null||c.RouteMappingWork!=null
                ||c.IntimidatingPresence!=null||c.HealingRite!=null||c.SpellCast!=null||c.Guidance!=null||c.SanctuaryResponse!=null
                ||c.DivineInvocation!=null||c.GetConsecrateRequest()!=null||c.MercySelection!=null||c.LayOnHands!=null
                ||c.MercifulSmite!=null||c.SmiteHealing!=null||c.PoisonApply!=null)
                return new NativeCommandConstraintV1("UnexpectedSourceCommanderPayload","engine/com.decennium.foundation/Runtime/Core/CampfireCommanderProfile.cs",36);
            return null;
        }
        // Source Smite validates this actual unmatched rolled-hit checkpoint earlier in
        // Snapshot validation. It is the same attack identity later completed in MeleeAttacks.
        internal static SourceSmiteOfferRecord PendingSmiteAttempt(Snapshot s)
        {
            var pending=IsSelected(s)?s.SourceSmite?.PendingHit:null;
            if(pending!=null&&s.MeleeAttacks.Any(x=>x.Id==pending.AttackId))
                throw new ArgumentException("Source Assessment pending attack was also completed.");
            return pending;
        }
        private static bool WithinTwelveCells(RuleQuantity source,RuleQuantity enemy,int size) =>
            source<=new RuleQuantity(size-1)&&enemy<=new RuleQuantity(size-1)
                &&(source>enemy?source-enemy:enemy-source)<=new RuleQuantity(12);
        private static void Check(bool valid,string message){if(!valid)throw new ArgumentException(message);}
        internal static void Validate(Snapshot s,Validation.ReceiptReader reader)
        {
            bool selected=IsSelected(s);
            Check(!SelectedFingerprint(s.ContentFingerprint)||selected,"Source Assessment requires source genesis.");
            if(!selected) {
                Check(!s.TacticalAssessments.Any(x=>x.SourceContext!=null),"Source Assessment context requires its own profile.");
                Check(!CampfireGenesisProfile.IsSelected(s)||s.TacticalAssessments.Length+s.SuppressionFireVolleys.Length==0,
                    "Campfire Commander history requires its own profile.");
                return;
            }
            Check(s.TestOnly&&s.SchemaVersion==Snapshot.SharedCharacterAdvancementSchema&&s.WorldSchedule!=null&&Owns(s,OwnerId,CommandKind.TacticalAssessment)&&Owns(s,OwnerId,CommandKind.SuppressionFire),
                "Source Assessment lost its actual level3 selection.");
            var commands=s.Receipts.Select(x=>new {Row=x,Command=reader.Read(x)}).ToArray();
            int TurnAt(long revision) {
                var encounter=EncounterHistory.AtRevision(s,revision);
                Check(encounter!=null,"Source Assessment has no actual encounter.");
                int index=-1;for(int i=0;i<encounter.StartRevisions.Count;i++)if(encounter.StartRevisions[i]<=revision)index=i;
                Check(index>=0,"Source Assessment precedes its actual encounter Start.");return encounter.ObservedOrdinals[index];
            }
            var paid=commands.Where(x=>x.Command.Kind==CommandKind.TacticalAssessment).OrderBy(x=>x.Row.Revision)
                .Select(x=>new {x.Row,x.Command,Turn=TurnAt(x.Row.Revision)}).ToArray();
            Check(paid.Length==s.TacticalAssessments.Length,"Source Assessment paid receipts and observations differ.");
            foreach(var use in paid) {
                var c=use.Command;var record=s.TacticalAssessments.SingleOrDefault(x=>x.Id==c.Id&&x.AppliedRevision==use.Row.Revision);
                var encounter=EncounterHistory.AtRevision(s,use.Row.Revision);
                Check(use.Row.Principal=="camp.player"&&record!=null&&PayloadConstraintV1(s,c)==null&&record.SourceActorId==OwnerId&&record.EnemyActorId==c.Target
                    &&record.AllyActorId==c.Combat.WeaponId&&record.AllyActorId!=OwnerId&&s.Characters.Any(x=>x.ActorId==record.AllyActorId)
                    &&CampfireOverwatchProfile.IsTarget(s,record.EnemyActorId)&&EncounterHistory.MatchesTurn(encounter,use.Turn,OwnerId)
                    &&c.Combat.TurnId==encounter.Id+".turn."+use.Turn.ToString(CultureInfo.InvariantCulture)
                    &&s.WorldSchedule.SlotAt(record.AppliedAt)==use.Turn&&record.SourceContext!=null,
                    "Source Assessment lost its actual paid owner, ally, enemy, turn or observation context.");
                var context=record.SourceContext;
                Check(context.GeometryBinding==GeometryBindingFor(s)&&context.Cover!=CombatCover.Total
                    &&record.HasCover==(context.Cover!=CombatCover.None),"Source Assessment lost its observed cover.");
                Check(WithinTwelveCells(context.SourceX,context.EnemyX,CampfireApproachProfile.Width)
                    &&WithinTwelveCells(context.SourceY,context.EnemyY,CampfireApproachProfile.Height),
                    "Source Assessment context is outside its selected geometry or range.");
                Check(!commands.Any(x=>x.Command.Actor==OwnerId&&(x.Command.Kind==CommandKind.SniperShot||x.Command.Kind==CommandKind.DesignateOverwatch
                    ||x.Command.Kind==CommandKind.ActivateTacticalReposition)&&TurnAt(x.Row.Revision)==use.Turn),
                    "Source Assessment reused another paid Bonus Action.");
            }
            var runtime=s.CharacterFeatureRuntime.Single(x=>x.ActorId==OwnerId);int count=s.WorldSchedule.Order.Count;
            for(int i=1;i<paid.Length;i++)Check((long)paid[i].Turn-paid[i-1].Turn>=3L*count,"Source Assessment preceded independent Recharge3.");
            int remaining=paid.Length==0?0:(int)Math.Max(0L,3-(runtime.LastRegularStart-(long)paid.Last().Turn)/count);
            Check(runtime.TacticalAssessmentRechargeRemaining==remaining,"Source Assessment recharge differs from actual paid uses and owner Starts.");
            if(paid.Length>0&&runtime.LastRegularStart==paid.Last().Turn)
                Check(!runtime.BonusActionAvailable&&!s.BonusActions.Single(x=>x.ActorId==OwnerId).Available,"Source Assessment lost its paid shared Bonus Action.");
            var volleys=commands.Where(x=>x.Command.Kind==CommandKind.SuppressionFire).OrderBy(x=>x.Row.Revision).ToArray();
            Check(volleys.Length==s.SuppressionFireVolleys.Length,"Suppression Fire receipt count mismatch.");
            int previous=-1;
            foreach(var use in volleys) {
                var c=use.Command;
                var volley=s.SuppressionFireVolleys.SingleOrDefault(x=>x.Id==c.Id&&x.Revision==use.Row.Revision);
                var encounter=EncounterHistory.AtRevision(s,use.Row.Revision);
                int turn=TurnAt(use.Row.Revision);
                Check(use.Row.Principal=="camp.player"&&PayloadConstraintV1(s,c)==null&&volley!=null
                    &&volley.SourceActorId==OwnerId&&volley.TurnOrdinal==turn&&EncounterHistory.MatchesTurn(encounter,turn,OwnerId)
                    &&c.SuppressionFire.TurnId==encounter.Id+".turn."+turn.ToString(CultureInfo.InvariantCulture)
                    &&s.WorldSchedule.SlotAt(volley.At)==turn&&volley.SaveDc==13
                    &&volley.AmmunitionLotIds.All(x=>x==CampfireOverwatchProfile.AmmoLotId)
                    &&(previous<0||turn-previous>=3L*count),"Invalid Suppression Fire owner, ammunition, turn, DC or cooldown.");
                previous=turn;
                foreach(var target in volley.Targets)
                    Check(CampfireOverwatchProfile.IsTarget(s,target.TargetActorId)
                        &&s.SourceAuraSaves.Count(x=>x.Revision==volley.Revision&&x.CauseId==volley.Id
                            &&x.Qualification.TargetId==target.TargetActorId&&ValidVolleyWound(s,x))==(target.LifeWords>0?1:0)
                        &&s.SuppressionSlows.Count(x=>x.VolleyId==volley.Id&&x.TargetActorId==target.TargetActorId)==(target.SaveSucceeded?0:1),
                        "Invalid Suppression Fire target or slow.");
            }
            int suppressionRemaining=previous<0?0:(int)Math.Max(0L,3-(runtime.LastRegularStart-(long)previous)/count);
            Check(runtime.SuppressionFireRechargeRemaining==suppressionRemaining,"Suppression Fire recharge differs from actual owner Starts.");
            if(previous>=0&&runtime.LastRegularStart==previous&&s.InventoryCombat)
                Check(s.WorldIntervals.Single(x=>x.ActorId==OwnerId).ActionSpent,"Suppression Fire lost its paid action.");
            if(paid.Length==0)return;
            var pending=PendingSmiteAttempt(s);
            var attacks=s.RangedAttacks.Select(x=>new {x.Id,x.Revision,x.AttackerId,x.TargetId,x.At})
                .Concat(s.MeleeAttacks.Select(x=>new {x.Id,x.Revision,x.AttackerId,x.TargetId,x.At}))
                .Concat((s.SourceDivineSmite?.Uses??Array.Empty<SourceDivineSmiteUse>()).Select(x=>new {Id=x.AttackId,x.Revision,AttackerId=x.ActorId,x.TargetId,x.At}))
                .Concat((pending==null?Array.Empty<SourceSmiteOfferRecord>():new[]{pending})
                    .Select(x=>new {Id=x.AttackId,x.Revision,AttackerId=x.ActorId,x.TargetId,x.At}));
            foreach(var attack in attacks) {
                var expected=s.TacticalAssessments.Where(x=>x.AllyActorId==attack.AttackerId&&x.EnemyActorId==attack.TargetId
                    &&x.AppliedRevision<attack.Revision&&(x.Status==TacticalAssessmentStatus.Active||x.ResolvedRevision>=attack.Revision)
                    &&attack.At<s.WorldSchedule.Start(checked(x.ExpirySlot+1))).Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
                var audit=s.TacticalAttackAudits.Single(x=>x.AttackId==attack.Id);
                var actual=audit.ConsumedEffectIds.Where(id=>s.TacticalAssessments.Any(x=>x.Id==id)).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
                Check(expected.SequenceEqual(actual),"Source Assessment lost its first actual qualifying attack capture.");
            }
            // The existing canonical selected-policy replay reconstructs the paid original
            // coordinates, equipment category and geometry; current equipment is not history.
        }
    }
}
