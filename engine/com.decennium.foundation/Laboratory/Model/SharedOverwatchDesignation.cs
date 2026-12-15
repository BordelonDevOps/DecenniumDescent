#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Explicit dynamic shot-lane and Strength-save facts for the first complete
    /// Overwatch execution fixture. The authored lane is cardinal and the target remains fixed.</summary>
    public sealed class OverwatchExecutionFixture
    {
        public bool TargetLocationKnown { get; }
        public bool TargetVisible { get; }
        public bool LineOfFireClear { get; }
        public CombatCover TargetCover { get; }
        public int AdditionalStrengthSaveModifier { get; }
        public OverwatchExecutionFixture(bool targetLocationKnown=true,bool targetVisible=true,bool lineOfFireClear=true,
            CombatCover targetCover=CombatCover.None,int additionalStrengthSaveModifier=0)
        {
            if(!Enum.IsDefined(typeof(CombatCover),targetCover)||additionalStrengthSaveModifier< -100||additionalStrengthSaveModifier>100)
                throw new ArgumentException("Invalid authored Overwatch shot/save facts.");
            TargetLocationKnown=targetLocationKnown;TargetVisible=targetVisible;LineOfFireClear=lineOfFireClear;
            TargetCover=targetCover;AdditionalStrengthSaveModifier=additionalStrengthSaveModifier;
        }
        internal string Key=>"overwatch-execution-schema26-v1|known="+(TargetLocationKnown?"1":"0")+"|visible="+(TargetVisible?"1":"0")
            +"|line="+(LineOfFireClear?"1":"0")+"|cover="+(int)TargetCover+"|str-save="+AdditionalStrengthSaveModifier.ToString(CultureInfo.InvariantCulture)
            +"|supported-cells=designation-center-row-or-column-only|triggers=post-completed-enter-or-inside-move|source="+OverwatchFoundationFixture.SoldierSourceRevision
            +"|decision=Engine:docs/unity/OVERWATCH_RULE_DECISIONS.md@1e8cf03e0dde25978aba83d251cfe74266b2687a#sha256=972a722c1fd68f0ad4a7fcef894d06b1d940e75cd9bf2d4293f9b734512b2a43";
        internal string BindFingerprint(string prior)
        {
            using(var sha=SHA256.Create())return "TEST_ONLY.ow-execution-v1-"+string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(prior+"|"+Key))
                .Select(b=>b.ToString("x2",CultureInfo.InvariantCulture)));
        }
    }

    /// <summary>Explicit visibility fact and first authored fixed footprint for the bounded
    /// Overwatch designation fixture. It is not a general visibility or placement provider.</summary>
    public sealed class OverwatchDesignationFixture
    {
        public int X0 { get; }
        public int Y0 { get; }
        public bool EntireZoneVisible { get; }
        public OverwatchDesignationFixture(int x0=1,int y0=-1,bool entireZoneVisible=true)
        {if(x0>int.MaxValue-2||y0>int.MaxValue-2)throw new ArgumentOutOfRangeException(nameof(x0));X0=x0;Y0=y0;EntireZoneVisible=entireZoneVisible;}
        internal string Key=>"overwatch-designation-schema25-v1|zone="+X0.ToString(CultureInfo.InvariantCulture)+","+Y0.ToString(CultureInfo.InvariantCulture)
            +"|visible="+(EntireZoneVisible?"1":"0")+"|footprint=3x3-five-foot|placement=explicit-full-visible-and-normal-range|source="+OverwatchFoundationFixture.SoldierSourceRevision
            +"|decision=Engine:docs/unity/OVERWATCH_RULE_DECISIONS.md@1e8cf03e0dde25978aba83d251cfe74266b2687a#sha256=972a722c1fd68f0ad4a7fcef894d06b1d940e75cd9bf2d4293f9b734512b2a43";
        internal string BindFingerprint(string prior)
        {
            using(var sha=SHA256.Create())return "TEST_ONLY.ow-zone-v1-"+string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(prior+"|"+Key))
                .Select(b=>b.ToString("x2",CultureInfo.InvariantCulture)));
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private OverwatchDesignationFixture overwatchRuntime;
        private OverwatchExecutionFixture overwatchExecution;

        public TestOnlySharedWorldPolicy(OverwatchDesignationFixture runtime,OverwatchFoundationFixture foundation,PeriodicRiderFixture periodic,
            RepeatingCrossbowFixture crossbow,CharacterAdvancementFixture advancement,SharedCombatFixture combat,
            int walkingSpeed=30,ConditionCombatFixture conditions=null,params TacticalTerrainCell[] terrain)
            :this(foundation,periodic,advancement,combat,walkingSpeed,conditions,terrain)
        {
            overwatchRuntime=runtime??throw new ArgumentNullException(nameof(runtime));
            if(crossbow==null)throw new ArgumentNullException(nameof(crossbow));
            rangedCombat=crossbow;
            ContentFingerprint=RepeatingCrossbowFixture.BindFingerprint(ContentFingerprint,crossbow);
            ContentFingerprint=overwatchRuntime.BindFingerprint(ContentFingerprint);
        }

        public TestOnlySharedWorldPolicy(OverwatchExecutionFixture execution,OverwatchDesignationFixture runtime,OverwatchFoundationFixture foundation,
            PeriodicRiderFixture periodic,RepeatingCrossbowFixture crossbow,CharacterAdvancementFixture advancement,SharedCombatFixture combat,
            int walkingSpeed=30,ConditionCombatFixture conditions=null,params TacticalTerrainCell[] terrain)
            :this(runtime,foundation,periodic,crossbow,advancement,combat,walkingSpeed,conditions,terrain)
        {
            overwatchExecution=execution??throw new ArgumentNullException(nameof(execution));
            ContentFingerprint=overwatchExecution.BindFingerprint(ContentFingerprint);
        }

        private void InitializeOverwatchRuntime(Snapshot s)
        {
            if(overwatchRuntime==null)return;
            bool trapLayeredSchema=huntingTrapFixture!=null&&s.SchemaVersion==Snapshot.HuntingTrapSchema;
            bool dodgeLayeredSchema=dodgeActionEnabled&&s.SchemaVersion==Snapshot.DodgeSchema;
            bool readyLayeredSchema=readyActionEnabled&&s.SchemaVersion==Snapshot.ReadyActionSchema;
            bool executionSchema=s.SchemaVersion==Snapshot.OverwatchExecutionSchema||trapLayeredSchema||dodgeLayeredSchema||readyLayeredSchema
                ||SoldierOverwatchRuntimeSchema(s);
            if((s.SchemaVersion!=Snapshot.OverwatchSchema&&!executionSchema)
                ||executionSchema!=(overwatchExecution!=null)
                ||overwatchFoundation==null||periodicRider==null||rangedCombat==null
                ||rangedCombat.ShooterId!=TestOnlyPolicy.ActorId)
                throw new ArgumentException("The TEST_ONLY Overwatch designation fixture is incomplete or out of scope.");
            int start=checked((int)s.WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).LastStart);
            s.OverwatchIntervals=new[]{new OverwatchIntervalRecord(TestOnlyPolicy.ActorId,start)};
        }

        private static bool ZoneWithinWeaponRange(Snapshot s,string actor,int x0,int y0)
        {
            var body=s.Actors.Single(x=>x.Id==actor);
            // Chebyshev reach bounds each coordinate independently. These two cell
            // centres include both extrema on both axes, even for fractional poses.
            if(CampfireCompletionProfile.IsSelected(s))
                return SourceApproachSpatial.WithinCell(s,body,x0,y0,RepeatingCrossbowShotRules.NormalRangeFeet)
                    &&SourceApproachSpatial.WithinCell(s,body,checked(x0+2),checked(y0+2),RepeatingCrossbowShotRules.NormalRangeFeet);
            for(int x=0;x<3;x++)for(int y=0;y<3;y++)
                if(!SourceApproachSpatial.WithinCell(s,body,checked(x0+x),checked(y0+y),RepeatingCrossbowShotRules.NormalRangeFeet))return false;
            return true;
        }

        private static OverwatchIntervalRecord CurrentOverwatchInterval(Snapshot s,string actor)
            =>s.OverwatchIntervals.Where(x=>x.ActorId==actor).OrderByDescending(x=>x.LastRegularStart).FirstOrDefault();

        internal static void OverwatchRegularStart(Snapshot s,string actor,int ordinal,long revision)
        {
            if(s.SchemaVersion<Snapshot.OverwatchSchema)return;
            var before=CurrentOverwatchInterval(s,actor);
            if(before==null&&CampfireOverwatchProfile.Owns(s,actor)&&ordinal>=0) {
                s.OverwatchIntervals=s.OverwatchIntervals.Append(new OverwatchIntervalRecord(actor,ordinal)).ToArray();return;
            }
            if(before==null||ordinal<=before.LastRegularStart)return;
            s.OverwatchDesignations=s.OverwatchDesignations.Select(x=>x.OwnerId==actor&&x.Status==OverwatchDesignationStatus.Active
                ?x.End(OverwatchDesignationStatus.Expired,revision):x).ToArray();
            s.OverwatchIntervals=s.OverwatchIntervals.Concat(new[]{new OverwatchIntervalRecord(actor,ordinal)}).ToArray();
            int oldestRetained=before.LastRegularStart;
            s.OverwatchDesignations=s.OverwatchDesignations.Where(x=>x.OwnerId!=actor||x.LastRegularStart>=oldestRetained).ToArray();
            s.OverwatchIntervals=s.OverwatchIntervals.Where(x=>x.ActorId!=actor||x.LastRegularStart>=oldestRetained).ToArray();
            if(s.SchemaVersion>=Snapshot.OverwatchExecutionSchema) {
                var retained=s.OverwatchDesignations.Where(x=>x.OwnerId==actor).Select(x=>x.Id).ToHashSet(StringComparer.Ordinal);
                var removed=s.OverwatchOffers.Where(x=>x.OwnerId==actor&&!retained.Contains(x.DesignationId)).Select(x=>x.Id).ToHashSet(StringComparer.Ordinal);
                s.OverwatchOffers=s.OverwatchOffers.Where(x=>!removed.Contains(x.Id)).ToArray();
                s.OverwatchRiderChoices=s.OverwatchRiderChoices.Where(x=>!removed.Contains(x.OfferId)).ToArray();
            }
        }

        private static OverwatchDesignationRecord ActiveOverwatchZone(Snapshot s,string actor,int interval)
            =>s.OverwatchDesignations.SingleOrDefault(x=>x.OwnerId==actor&&x.LastRegularStart==interval&&x.Status==OverwatchDesignationStatus.Active);

        private NativeCommandConstraintV1 AssessOverwatchDesignationConstraintV1(Snapshot s,Command c,out OverwatchIntervalRecord interval)
        {
            interval=null;
            bool source=CampfireOverwatchProfile.IsSelected(s)&&sourceCampfireOverwatch;
            if(!source&&overwatchRuntime==null||s.SchemaVersion<Snapshot.OverwatchSchema)return new NativeCommandConstraintV1("OverwatchDesignationNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 135);
            if(!s.InventoryCombat||s.Encounter==null)return new NativeCommandConstraintV1("OverwatchRequiresTacticalCombat", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 136);
            if(c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null||c.Target!=s.Encounter.CurrentTurnId)return new NativeCommandConstraintV1("InvalidOverwatchDesignation", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 137);
            if(c.Actor!=s.Encounter.CurrentActor)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 138);
            if(TestOnlySharedWorldPolicy.PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 139);
            if(s.ManufacturingAdvance!=null)return new NativeCommandConstraintV1("ManufacturingChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 140);
            if(!ActorLifeRules.CanAct(s,c.Actor))return new NativeCommandConstraintV1("ActorCannotAct", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 141);
            if(source?!CampfireOverwatchProfile.Owns(s,c.Actor):!s.CharacterFeatureGrants.Any(x=>x.ActorId==c.Actor&&x.FeatureId==CharacterFeatureIds.Overwatch))return new NativeCommandConstraintV1("FeatureNotOwned", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 142);
            var life=s.Lives.Single(x=>x.ActorId==c.Actor);
            if(!View(s,c.Actor).PermissionsForLife(ActorLifeRules.Read(life)).BonusAction)return new NativeCommandConstraintV1("ConditionPreventsBonusAction", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 144);
            interval=CurrentOverwatchInterval(s,c.Actor);
            if(interval==null||interval.LastRegularStart!=s.Encounter.TurnOrdinal)return new NativeCommandConstraintV1("OverwatchIntervalUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 146);
            if(source?!SourceOverwatchZoneSupported(s,c.X,c.Y):c.X!=overwatchRuntime.X0||c.Y!=overwatchRuntime.Y0)return new NativeCommandConstraintV1("UnsupportedOverwatchPlacement", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 147);
            if(!ZoneWithinWeaponRange(s,c.Actor,c.X,c.Y))return new NativeCommandConstraintV1("OverwatchZoneOutOfRange", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 148);
            // The private source134 visibility query relies on both preceding checks.
            if(source?!SourceOverwatchZoneVisible(s,c.Actor,c.X,c.Y):!overwatchRuntime.EntireZoneVisible)return new NativeCommandConstraintV1("OverwatchZoneNotVisible", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 149);
            var weapon=source?SourceOverwatchWeapon(s,c.Actor):s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==RepeatingCrossbowFixture.WeaponId);
            if(weapon==null||weapon.HeldBy!=c.Actor||weapon.CustodianId!=c.Actor)return new NativeCommandConstraintV1("OverwatchWeaponUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 151);
            if(s.OverwatchDesignations.Length>=OverwatchValidation.MaxDesignations)return new NativeCommandConstraintV1("OverwatchHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 152);
            if(!CharacterAdvancementRules.BonusActionAvailable(s,c.Actor))return new NativeCommandConstraintV1("BonusActionUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedOverwatchDesignation.cs", 153);

            return null;
        }

        private string ResolveOverwatchDesignation(Snapshot s,Command c)
        => ResolveOverwatchDesignationFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveOverwatchDesignationFailureV1(Snapshot s,Command c)
        {
            if(CampfireOverwatchProfile.IsSelected(s)) {var shape=SourceOverwatchCommandConstraintV1(s,c);if(shape!=null)return shape;}
            var failure=AssessOverwatchDesignationConstraintV1(s,c,out var interval);if(failure!=null)return failure;
            // All source, resource and fixture checks precede spending. A second zone replaces
            // the first while the interval-owned shot status remains untouched.
            if(!CharacterAdvancementRules.SpendBonusAction(s,c.Actor))return "BonusActionUnavailable";
            var current=ActiveOverwatchZone(s,c.Actor,interval.LastRegularStart);
            if(current!=null)s.OverwatchDesignations=s.OverwatchDesignations.Select(x=>x.Id==current.Id
                ?x.End(OverwatchDesignationStatus.Replaced,s.Revision+1):x).ToArray();
            string id="overwatch.zone."+s.Revision.ToString(CultureInfo.InvariantCulture);
            s.OverwatchDesignations=s.OverwatchDesignations.Concat(new[]{new OverwatchDesignationRecord(id,c.Actor,interval.LastRegularStart,c.X,c.Y,s.Revision+1)}).ToArray();
            return null;
        }
    }
}
#endif
