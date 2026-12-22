#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireCommander;

        internal TestOnlySharedWorldPolicy EnableCampfireCommander()
        {
            if(initializationStarted||!sourceCampfireProtective||sourceCampfireCommander
                ||!ContentFingerprint.StartsWith(CampfireProtectiveProfile.Prefix,StringComparison.Ordinal))
                throw new InvalidOperationException("Commander requires fresh Protective Stance content.");
            sourceCampfireCommander=true;
            ContentFingerprint=CampfireCommanderProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|"+CampfireCommanderProfile.Binding+"|"+CampfireCommanderProfile.GeometryBinding);
            return this;
        }

        // This is the complete authoritative source inventory, not a player equipment
        // projection. Every original physical row remains represented after handling.
        // Missing rows and unclassified worn equipment cannot prove absence of armor.
        private static bool SourceAssessmentArmor(Snapshot s,string enemy,out string category)
        {
            category="";
            var declarations=s.CampfireGenesis.Allocations.Where(x=>x.Kind=="PhysicalItem").ToArray();
            if(declarations.Where(x=>x.ActorId==enemy).Any(x=>!s.PortableEquipment.Any(p=>p.Id==x.ParentId
                &&p.ProfileId==x.ProfileId&&p.OwnerId==x.ActorId)))return false;
            var worn=s.PortableEquipment.Where(x=>x.CustodianId==enemy&&x.Placement==PortablePlacement.Worn).ToArray();
            int armor=0;
            foreach(var item in worn) {
                if(item.ParentId!=""||!item.Wearable||!declarations.Any(x=>x.ParentId==item.Id
                    &&x.ProfileId==item.ProfileId&&x.ActorId==item.OwnerId))return false;
                if(item.ProfileId=="armor-and-shields.shield")continue;
                if(item.ProfileId=="armor-and-shields.chain-mail") {armor++;continue;}
                if(item.ProfileId=="adventuring-gear.clothes-common"||item.ProfileId=="holy-symbols.amulet"
                    ||item.ProfileId=="adventuring-gear.backpack"||item.ProfileId=="new.hooded-cloak")continue;
                return false;
            }
            if(armor>1)return false;
            category=armor==0?"unarmored":"heavy";
            return true;
        }

        private NativeCommandConstraintV1 AssessSourceTacticalAssessment(Snapshot s,Command c,out TacticalAssessmentFacts facts)
        {
            facts=null;
            NativeCommandConstraintV1 Denied(string code)=>new NativeCommandConstraintV1(code,
                "engine/com.decennium.foundation/Laboratory/Model/SourceCampfireCommander.cs",52);
            // The observation failure deliberately does not disclose which protected
            // equipment, category or geometry prerequisite was unavailable.
            NativeCommandConstraintV1 ObservationUnavailable()=>Denied("AssessmentObservationUnavailable");
            var payload=CampfireCommanderProfile.PayloadConstraintV1(s,c);if(payload!=null)return payload;
            if(!CampfireCommanderProfile.Owns(s,c.Actor,c.Kind))return Denied("FeatureNotOwned");
            if(!s.InventoryCombat||s.Encounter==null)return Denied("TacticalAssessmentRequiresEncounter");
            if(PendingCalendarChoice(s))return Denied("TacticalChoicePending");
            if(c.Actor!=s.Encounter.CurrentActor||c.Combat.TurnId!=s.Encounter.CurrentTurnId)return Denied("WrongRegularTurn");
            if(!CampfireSourceScenario.Enemies.Contains(c.Target)||!s.WorldSchedule.Order.Contains(c.Target)
                ||SoldierTacticalFeatures.IsAlly(s,c.Actor,c.Target))return Denied("TargetMustBeEnemy");
            var runtime=s.CharacterFeatureRuntime.SingleOrDefault(x=>x.ActorId==c.Actor);
            if(runtime==null)return Denied("FeatureRuntimeUnavailable");
            if(runtime.TacticalAssessmentRechargeRemaining>0)return Denied("TacticalAssessmentRecharging");
            if(!CharacterAdvancementRules.BonusActionAvailable(s,c.Actor))return Denied("BonusActionUnavailable");
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).BonusAction)return Denied("ConditionPreventsBonusAction");
            var ally=c.Combat.WeaponId;
            if(!CampfireSourceScenario.Party.Contains(ally)||ally==c.Actor||!s.WorldSchedule.Order.Contains(ally)||!SoldierTacticalFeatures.IsAlly(s,c.Actor,ally))
                return Denied("InvalidAssessmentAlly");
            if(!SourceCommanderTarget(s,c.Actor,c.Target))return ObservationUnavailable();
            if(SourceApproachSpatial.DistanceFeet(s,c.Actor,c.Target)>new RuleQuantity(60))return ObservationUnavailable();
            if(s.TacticalAssessments.Length>=CampfireContinuationProfile.Limit(s,SoldierTacticalFeatureValidation.MaxAssessments))return Denied("TacticalAssessmentHistoryCapacityReached");
            if(!SourceAssessmentArmor(s,c.Target,out string category))return ObservationUnavailable();
            var source=WorldPositionResolver.Position(s,c.Actor);
            var enemy=WorldPositionResolver.Position(s,c.Target);
            var context=new TacticalAssessmentSourceContext(source.X,source.Y,enemy.X,enemy.Y,CampfireCommanderProfile.GeometryBindingFor(s));
            facts=new TacticalAssessmentFacts {AllyId=ally,ArmorCategory=category,HasCover=context.Cover!=CombatCover.None,
                SourceContext=context};
            return null;
        }

        private static bool SourceCommanderTarget(Snapshot s,string owner,string target)
            =>CampfireSourceScenario.Enemies.Contains(target)&&s.Encounter.Order.Contains(target)
                &&s.Lives.Any(x=>x.ActorId==target&&!x.Dead)
                &&CampfirePoisonProfile.IsLocal(s,owner)&&CampfirePoisonProfile.IsLocal(s,target)
                &&!SoldierTacticalFeatures.IsAlly(s,owner,target)
                &&ObservationRules.LocationKnown(s,owner,target)&&TestOnlyClubAttackPolicy.CanSee(s,owner,target)
                &&ObservationGeometry.LineOfEffectClear(s,owner,target)
                &&CampfireTacticalProfile.Cover(s,owner,target)!=CombatCover.Total;

        private static bool SuppressionArea(Snapshot s,int x,int y)
        {
            if(!SourceOverwatchZoneSupported(s,x-1,y-1))return false;
            var shooter=s.Actors.Single(a=>a.Id==CampfireCommanderProfile.OwnerId);
            for(int dx=-1;dx<=1;dx+=2)for(int dy=-1;dy<=1;dy+=2)
                if(!SourceApproachSpatial.WithinCell(s,shooter,x+dx,y+dy,RepeatingCrossbowShotRules.MaximumRangeFeet))return false;
            return true;
        }

        private static bool SuppressionContains(Snapshot s,string target,int x,int y)
        {
            var point=WorldPositionResolver.Position(s,target);
            return SourceApproachSpatial.ContainsPoint(x-1,y-1,point.X,point.Y);
        }

        private static NativeCommandConstraintV1 AssessCommanderVolley(Snapshot s,Command c,RepeatingCrossbowRecord weapon,
            WorldIntervalRecord interval,out SuppressionFireAssessment facts)
        {
            facts=null;
            NativeCommandConstraintV1 Denied(string code)=>new NativeCommandConstraintV1(code,
                "engine/com.decennium.foundation/Laboratory/Model/SourceCampfireCommander.cs",101);
            if(weapon.OwnerId!=c.Actor||weapon.ProfileId!=CampfireTenShotProfile.WeaponProfileId
                ||!CampfirePoisonProfile.IsLocal(s,c.Actor))return Denied("CrossbowUnavailable");
            var lots=weapon.LoadedBoltLots.Take(3).ToArray();
            if(lots.Any(id=>id!=CampfireOverwatchProfile.AmmoLotId)
                ||!s.AmmunitionLots.Any(x=>x.Id==CampfireOverwatchProfile.AmmoLotId
                    &&x.ProfileId=="ammunition.bolt.standard.v1"&&x.OwnerId==c.Actor))
                return Denied("AmmunitionInaccessible");
            if(!SuppressionArea(s,c.X,c.Y))return Denied("SuppressionZoneUnavailable");
            var targets=c.SuppressionFire.TargetIds;
            if(s.SuppressionSlows.Length+targets.Length>SoldierTacticalFeatureValidation.MaxSuppressionSlows)
                return Denied("SuppressionSlowCapacityReached");
            foreach(string target in targets) {
                if(!SourceCommanderTarget(s,c.Actor,target)||!SuppressionContains(s,target,c.X,c.Y))
                    return Denied("SuppressionTargetUnavailable");
                if(!TestOnlyClubAttackPolicy.DamageConditionCapacity(s,target))
                    return Denied("ConditionHistoryCapacityReached");
            }
            var character=CharacterRuleFacts.ForActor(s,c.Actor);
            int level=character.Source.Levels.Count(l=>l.ClassName=="Soldier");
            if(level!=4)return Denied("UnsupportedSuppressionLevel");
            int dc=checked(8+character.ProficiencyBonus+character.AbilityModifier(CharacterAbility.Constitution));
            facts=new SuppressionFireAssessment{Interval=interval,Weapon=weapon,AmmunitionLots=lots,
                TargetIds=targets,ClassLevel=level,SaveDc=dc};
            return null;
        }

        private IEnumerable<Command> DiscoverCommander(Snapshot s,string actor)
        {
            string turn=s.Encounter.CurrentTurnId;
            string stem="camp.commander."+s.Revision.ToString(CultureInfo.InvariantCulture)+".";
            int index=0;
            var runtime=s.CharacterFeatureRuntime.Single(r=>r.ActorId==actor);
            if(CampfireCommanderProfile.Owns(s,actor,CommandKind.TacticalAssessment)) {
                bool paid=runtime.TacticalAssessmentRechargeRemaining>0||!CharacterAdvancementRules.BonusActionAvailable(s,actor);
                foreach(string enemy in CampfireSourceScenario.Enemies.Take(paid?1:CampfireSourceScenario.Enemies.Count))
                    foreach(string ally in CampfireSourceScenario.Party.Where(x=>x!=actor).Take(paid?1:CampfireSourceScenario.Party.Count))
                        yield return new Command(stem+"assessment."+(index++).ToString(CultureInfo.InvariantCulture),
                            actor,s.Revision,CommandKind.TacticalAssessment,enemy,combat:new CombatRequest(turn,ally));
            }
            if(!CampfireCommanderProfile.Owns(s,actor,CommandKind.SuppressionFire))yield break;
            // Only project centers that include a legal visible subject. The submit
            // path independently rechecks every cell, subject, grant and resource.
            var eligible=CampfireSourceScenario.Enemies.Where(id=>SourceCommanderTarget(s,actor,id))
                .Select(id=>new {Id=id,Point=WorldPositionResolver.Position(s,id)}).ToArray();
            if(eligible.Length==0)yield break;
            bool unavailable=Interval(s,actor).ActionSpent||runtime.SuppressionFireRechargeRemaining>0
                ||(SourceOverwatchWeapon(s,actor)?.LoadedBoltLots.Count??0)<3||!TestOnlyClubAttackPolicy.HasStance(s);
            index=0;
            for(int x=1;x<CampfireApproachProfile.Width-1;x++)for(int y=1;y<CampfireApproachProfile.Height-1;y++) {
                var group=eligible.Where(e=>SourceApproachSpatial.ContainsPoint(x-1,y-1,e.Point.X,e.Point.Y))
                    .Select(e=>e.Id).ToArray();
                if(group.Length==0||!SuppressionArea(s,x,y))continue;
                for(int bits=1;bits<(1<<group.Length);bits++) {
                    string[] targets=group.Where((id,i)=>(bits&(1<<i))!=0).ToArray();
                    if(targets.Length>3)continue;
                    yield return new Command(stem+"volley."+(index++).ToString(CultureInfo.InvariantCulture),
                        actor,s.Revision,CommandKind.SuppressionFire,x:x,y:y,
                        suppressionFire:new SuppressionFireRequest(turn,CampfireOverwatchProfile.WeaponId,targets));
                    // A single current refusal is sufficient to explain a shared cost.
                    if(unavailable)yield break;
                }
            }
        }
    }
}
#endif
