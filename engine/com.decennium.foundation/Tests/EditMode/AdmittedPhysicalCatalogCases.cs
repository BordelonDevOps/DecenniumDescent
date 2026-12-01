#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;
namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static ExpeditionCommandDescriptionV1 PhysicalDescription(ConnectedExpeditionSession session,string actor,string variant)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);var s=sim.Capture();
            var catalog=session.DescribeCommandsV1(ExpeditionSeat.Player,actor,s.Revision);
            Require(catalog.Disposition==ExpeditionCatalogDispositionV1.ProjectionUnavailable,"Incomplete Player catalog claimed completion.");
            Require(before.SequenceEqual(Bytes(sim)),"Physical catalog changed state.");
            var description=catalog.Operations.Single(d=>d.VariantKey==variant);
            foreach(var e in description.Examples)Require(e.Assessment.Disposition!=ExpeditionAssessmentDispositionV1.ProjectionUnavailable,
                "Physical example projection failed: "+variant+"/"+e.Command.Target+"/"+sim.QueryCommand(CastingAuthority(),e.Command).Code);
            for(int i=1;i<description.Examples.Count;i++)Require(CommandCanonicalOrderV1.Compare(description.Examples[i-1].Command,description.Examples[i].Command)<0,
                "Physical examples not canonical and distinct.");
            return description;
        }
        private static void PhysicalExecute(ConnectedExpeditionSession session,Func<ConnectedExpeditionSession> factory,string directory,
            string actor,string variant,string target,string destination="")
        {
            var d=PhysicalDescription(session,actor,variant);var e=d.Examples.Single(x=>x.Command.Target==target&&(x.Command.Inventory?.Destination??"")==destination);
            var before=CastingSimulation(session).Capture();
            string path=Path.Combine(directory,"physical-"+before.Revision+"-"+variant+".ddsave");session.Save(path);
            var restored=factory();restored.Restore(path);
            ExecuteCatalogPair(session,restored,ExpeditionSeat.Player,e);
            var after=CastingSimulation(session).Capture();
            Require(after.RuleClock==before.RuleClock.AddSeconds(1),"Ordinary physical command lost its one-second native payment.");
            Require(d.KnownCosts.Single().Kind==ExpeditionCostKindV1.HandlingElapsedTime&&d.KnownCosts.Single().Amount.Time==new RuleTime(1),
                "Ordinary description cost disagrees with native one-second handling.");
            Require(after.RandomState==before.RandomState,"Safe handling consumed RNG.");
        }
        private static void AddAdmittedPhysicalCatalogCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_physical_catalog_independent_disclosure_and_denied_candidates",()=>{
                const string hero=ConnectedExpeditionSession.Hero,actor=ConnectedExpeditionSession.Companion;
                var session=NewCastingExpedition();var sim=CastingSimulation(session);var before=Bytes(sim);
                var far=PhysicalDescription(session,hero,"flask.pickup").Examples.Single().Assessment;
                Require(!far.Admissible&&far.Diagnostic.Code==ExpeditionConstraintCodeV1.RequestUnavailable
                    &&far.Diagnostic.Stage==null&&far.InitialEligibility==null&&far.CommitFeasibility==null,
                    "Fixed Flask identity disclosed hidden reach or native progress.");
                var unavailable=PhysicalDescription(session,actor,"portable.retrieve").Examples.Single(e=>e.Command.Target==SpellCastingProfile.FocusId).Assessment;
                Require(!unavailable.Admissible&&unavailable.Diagnostic.Code==ExpeditionConstraintCodeV1.OperationNotSelected,
                    "Selected focus storage restriction lost independent explanation.");
                var open=PhysicalDescription(session,actor,"container.open").Examples.Single(e=>e.Command.Target==SpellCastingProfile.FocusId).Assessment;
                Require(!open.Admissible&&open.Diagnostic.Code==ExpeditionConstraintCodeV1.RequestUnavailable&&open.Diagnostic.Stage==null
                    &&open.InitialEligibility==null&&open.CommitFeasibility==null,"Container alternatives disclosed private capacity.");
                var close=PhysicalDescription(session,actor,"container.close").Examples.Single(e=>e.Command.Target==SpellCastingProfile.FocusId).Assessment;
                Require(!close.Admissible&&close.Diagnostic.Code==ExpeditionConstraintCodeV1.InventoryAccessUnavailable,
                    "Independently public closed state lost its explanation.");
                var stale=session.DescribeCommandsV1(ExpeditionSeat.Player,actor,sim.Capture().Revision+1);
                var denied=session.DescribeCommandsV1(ExpeditionSeat.FirstOpponent,actor,sim.Capture().Revision);
                Require(stale.Operations.Count==0&&denied.Operations.Count==0&&before.SequenceEqual(Bytes(sim)),
                    "Stale/unauthorized descriptions exposed items or changed state.");
            });
            cases.Add("int05_physical_catalog_focus_and_club_generated_restore",()=>{
                const string actor=ConnectedExpeditionSession.Companion,hero=ConnectedExpeditionSession.Hero;
                var club=NewCastingExpedition();
                PhysicalExecute(club,NewCastingExpedition,directory,actor,"cleric.club-pickup",SpellCastingProfile.CompanionClubId);
                Require(CastingSimulation(club).Capture().Clubs.Single(c=>c.Id==SpellCastingProfile.CompanionClubId).HeldBy==actor,
                    "Generated Club adapter did not acquire the actual Club.");
                var session=NewCastingExpedition();var initial=CastingSimulation(session).Capture();
                PhysicalExecute(session,NewCastingExpedition,directory,actor,"focus.remove",SpellCastingProfile.FocusId);
                PhysicalExecute(session,NewCastingExpedition,directory,actor,"portable.drop",SpellCastingProfile.FocusId);
                PhysicalExecute(session,NewCastingExpedition,directory,actor,"portable.pickup",SpellCastingProfile.FocusId);
                foreach(var step in new[]{(-1,0),(-1,0),(0,-1),(-1,0),(0,-1)}) {
                    ClericCommit(session,actor,CommandKind.BeginWorldStep,"walk",step.Item1,step.Item2);
                    ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
                }
                PhysicalExecute(session,NewCastingExpedition,directory,actor,"focus.handover",SpellCastingProfile.FocusId,hero);
                var handed=CastingSimulation(session).Capture().PortableEquipment.Single(x=>x.Id==SpellCastingProfile.FocusId);
                Require(handed.OwnerId==actor&&handed.CustodianId==hero,"Handover changed title or failed custody.");
                PhysicalExecute(session,NewCastingExpedition,directory,hero,"focus.handover",SpellCastingProfile.FocusId,actor);
                ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
                PhysicalExecute(session,NewCastingExpedition,directory,actor,"focus.wear",SpellCastingProfile.FocusId);
                var final=CastingSimulation(session).Capture();
                Require(final.RuleClock==initial.RuleClock.AddSeconds(42)&&final.PortableHandling.Length==6
                    &&final.PortableEquipment.Single(x=>x.Id==SpellCastingProfile.FocusId).Placement==PortablePlacement.Worn,
                    "Generated handling route lost actual cost/identity/placement.");
                session.Save(Path.Combine(directory,"physical-focus-completed.ddsave"));
            });
            cases.Add("int05_physical_catalog_flask_handling_and_storage_denials",()=>{
                const string actor=ConnectedExpeditionSession.Companion,hero=ConnectedExpeditionSession.Hero;
                var session=NewCastingExpedition();var initial=CastingSimulation(session).Capture();
                PhysicalExecute(session,NewCastingExpedition,directory,actor,"flask.pickup",TestOnlyFillingPolicy.FlaskId);
                foreach(var variant in new[]{"flask.retrieve","flask.stow"}) {
                    var denied=PhysicalDescription(session,actor,variant);
                    Require(denied.Support==ExpeditionOperationSupportV1.NativeUnavailable&&denied.KnownCosts.Count==0
                        &&denied.Examples.Count==1&&!denied.Examples.Single().Assessment.Admissible
                        &&denied.Examples.Single().Assessment.Diagnostic.Code==ExpeditionConstraintCodeV1.OperationNotSelected,
                        "Unsupported Flask storage acquired a cost, permission or incorrect explanation.");
                }
                PhysicalExecute(session,NewCastingExpedition,directory,actor,"flask.drop",TestOnlyFillingPolicy.FlaskId);
                PhysicalExecute(session,NewCastingExpedition,directory,actor,"flask.pickup",TestOnlyFillingPolicy.FlaskId);
                foreach(var step in new[]{(-1,0),(-1,0),(0,-1),(-1,0),(0,-1)}) {
                    ClericCommit(session,actor,CommandKind.BeginWorldStep,"walk",step.Item1,step.Item2);
                    ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
                }
                PhysicalExecute(session,NewCastingExpedition,directory,actor,"flask.handover",TestOnlyFillingPolicy.FlaskId,hero);
                var final=CastingSimulation(session).Capture();var flask=final.Vessels.Single(x=>x.Id==TestOnlyFillingPolicy.FlaskId);
                Require(flask.OwnerId==actor&&flask.CustodianId==hero&&flask.LocationId==hero
                    &&final.RuleClock==initial.RuleClock.AddSeconds(34),"Generated Flask handling lost title/custody or actual time.");
                Require(initial.Work.Lots.All(l=>final.Work.Lots.Single(x=>x.Id==l.Id).Amount==l.Amount),"Intact Flask handling changed stock.");
                session.Save(Path.Combine(directory,"physical-flask-completed.ddsave"));
            });
            cases.Add("int05_physical_catalog_vial_containers_generated_restore",()=>{
                const string hero=ConnectedExpeditionSession.Hero;const string pack=ConnectedVialRules.PackId;
                var session=StartVialScenario(stow:true);VialWalk(session,"catalog.vial.approach",108,1);
                var initial=CastingSimulation(session).Capture();
                PhysicalExecute(session,ConnectedExpeditionSession.StartWithStowedVial,directory,hero,"portable.pickup",VialId);
                PhysicalExecute(session,ConnectedExpeditionSession.StartWithStowedVial,directory,hero,"vial.stow",VialId,pack);
                PhysicalExecute(session,ConnectedExpeditionSession.StartWithStowedVial,directory,hero,"container.close",pack);
                var closed=PhysicalDescription(session,hero,"portable.retrieve");
                Require(!closed.Examples.Single(x=>x.Command.Target==VialId).Assessment.Admissible,"Closed pack allowed retrieval.");
                PhysicalExecute(session,ConnectedExpeditionSession.StartWithStowedVial,directory,hero,"container.open",pack);
                PhysicalExecute(session,ConnectedExpeditionSession.StartWithStowedVial,directory,hero,"portable.retrieve",VialId);
                var final=CastingSimulation(session).Capture();var item=final.PortableEquipment.Single(x=>x.Id==VialId);
                Require(item.Placement==PortablePlacement.Carried&&item.ParentId==""&&item.HeldHands==1
                    &&final.AlchemyDoses.Single(x=>x.Id==VialId).OwnerId==ConnectedExpeditionSession.Companion
                    &&final.RuleClock==initial.RuleClock.AddSeconds(5),"Generated vial path lost identity, title, hand or time.");
                session.Save(Path.Combine(directory,"physical-vial-completed.ddsave"));
            });
        }
    }
}
#endif
