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
        private static void AddCampfireTacticalCoverCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_tactical_cover",()=>{
                const uint seed=16;
                const string soldier=CampfireSourceRosterContent.Soldier,thief=CampfireSourceRosterContent.Thief;
                var foes=CampfireSourceScenario.Enemies;
                var map=CampfireSourceScenario.CreateTacticalPolicy(seed).Initial();
                Require(CampfireTacticalProfile.IsSelected(map)&&CampfireEquippedTouchProfile.IsSelected(map)
                    &&CampfirePincerProfile.IsSelected(map)&&map.WireSchemaVersion==134
                    &&!CampfireTacticalProfile.IsSelected(CampfireSourceScenario.CreateTenShotPolicy(seed).Initial()),
                    "Tactical cover must inherit equipped touch without upgrading the earlier ten-shot profile.");
                CombatCover Grade(int x,int y,int tx,int ty)=>CampfireTacticalProfile.Cover(map,x,y,tx,ty);
                RuleQuantity Q(long n,long d=1)=>new RuleQuantity(n,d);
                CombatCover Edge(RuleQuantity x)=>CampfireTacticalProfile.Cover(map,x,Q(3),x,Q(5));
                for(int x=0;x<CampfireApproachProfile.Width;x++)for(int y=0;y<CampfireApproachProfile.Height;y++)
                    Require((Grade(x,y,x,y)==CombatCover.Total)==CampfireApproachProfile.Opaque(x,y),
                        "Cover changed the solid terrain at "+x+","+y);
                Require(Edge(Q(17,2))==CombatCover.Total&&Edge(Q(35,4))==CombatCover.ThreeQuarters
                    &&Edge(Q(8751,1000))==CombatCover.Half&&Edge(Q(9))==CombatCover.None
                    &&Grade(9,4,8,5)==CombatCover.Total&&Grade(8,5,9,4)==CombatCover.Total
                    &&Grade(6,10,6,12)==CombatCover.Total&&Grade(8,10,8,12)==CombatCover.None,
                    "Opaque corner, slate lip or northern passage boundary changed.");
                Require(Grade(9,4,8,7)==CombatCover.Half&&Grade(9,4,6,8)==CombatCover.ThreeQuarters
                    &&Grade(9,4,10,7)==CombatCover.None&&Grade(9,3,6,8)==CombatCover.Total
                    &&Grade(9,5,8,7)==CombatCover.None&&Grade(9,5,6,8)==CombatCover.None,
                    "The east opening did not expose the expected lanes.");
                // Detached geometry control only. Compare representative sightlines
                // across every open destination with the independent effect gate.
                var geometry=map.Copy();
                var origin=geometry.Actors.Single(a=>a.Id==soldier);
                var destination=geometry.Actors.Single(a=>a.Id==thief);
                foreach(var point in new[]{(9,4),(3,9),(7,10),(2,3)}){
                    origin.X=point.Item1;origin.Y=point.Item2;
                    for(int x=0;x<CampfireApproachProfile.Width;x++)for(int y=0;y<CampfireApproachProfile.Height;y++){
                        if(!CampfireApproachProfile.SupportsAnchor(x,y))continue;
                        destination.X=x;destination.Y=y;
                        Require(ObservationGeometry.LineOfEffectClear(geometry,soldier,thief)==
                            (Grade(origin.X,origin.Y,x,y)!=CombatCover.Total),"Cover changed an original line of effect.");
                    }
                }
                // One exact segment grazes the south ledge then the west ledge.
                Require(CampfireTacticalProfile.Cover(map,Q(0),Q(17,4),Q(5,2),Q(19,4))==CombatCover.ThreeQuarters
                    &&CampfireTacticalProfile.Cover(map,Q(5,2),Q(19,4),Q(5),Q(21,4))==CombatCover.Half
                    &&CampfireTacticalProfile.Cover(map,Q(0),Q(17,4),Q(5),Q(21,4))==CombatCover.ThreeQuarters
                    &&CampfireTacticalProfile.Cover(map,Q(5),Q(21,4),Q(0),Q(17,4))==CombatCover.ThreeQuarters,
                    "Intervening cover must select the strongest grade in either direction.");
                void Reject(Snapshot invalid)
                {
                    try{new SnapshotCodec().Encode(invalid);}
                    catch(ArgumentException){return;}
                    throw new Exception("Accepted a mismatched paid cover observation.");
                }
                void Observe(bool tactical)
                {
                    var session=new CampfireSourceSession(seed:seed,equippedTouch:!tactical,tactical:tactical);
                    Command Find(string actor,CommandKind kind,Func<Command,bool> match=null)
                    {
                        var c=session.Options(actor).FirstOrDefault(x=>x.Kind==kind&&(match==null||match(x)));
                        Require(c!=null,"Missing "+kind+" at "+session.Capture().Revision);
                        return c;
                    }
                    void Play(Command c)
                    {
                        var result=session.SubmitPlayer(c);
                        Require(result.Outcome==Outcome.Committed,c.Kind+" failed at "+c.ExpectedRevision+" with "+result.Code);
                    }
                    void Walk(string actor,string steps)
                    {
                        foreach(char step in steps){
                            int dx=step=='E'?1:0,dy=step=='N'?1:0;
                            Play(Find(actor,CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==dx&&c.Y==dy));
                            while(session.Capture().WorldTraversals.Length!=0)Play(Find(actor,CommandKind.AdvanceClock));
                        }
                    }
                    Play(Find(thief,CommandKind.BeginCampfireApproach));
                    Walk(thief,"N");Walk(soldier,"EEEEEENN");
                    Play(Find(soldier,CommandKind.AdvanceClock));
                    Play(Find(soldier,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackRepeatingCrossbow
                        &&c.CampfireOpening.Intent.Target==foes[0]));
                    Play(Find(soldier,CommandKind.DiscardCampfireOpening));
                    Play(Find(soldier,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded));
                    var assess=Find(soldier,CommandKind.TacticalAssessment,c=>c.Target==foes[0]&&c.Combat.WeaponId==thief);
                    var before=session.Capture();var checkpoint=session.Save();
                    var unpaid=session.ReadAssessment(assess,before.Revision);
                    Require(unpaid.SourceContext==null&&unpaid.HasCover==null&&checkpoint.SequenceEqual(session.Save())
                        &&ObservationRules.CanSee(before,soldier,foes[0])&&ObservationGeometry.LineOfEffectClear(before,soldier,foes[0]),
                        "Partial cover altered sight, or a read disclosed an unpaid assessment.");
                    var replay=new CampfireSourceSession(seed:seed,saved:checkpoint,fullReplay:true,tactical:!tactical);
                    Play(assess);
                    var paid=session.Capture();
                    var record=paid.TacticalAssessments.Single();
                    var context=record.SourceContext;
                    var expected=tactical?CombatCover.Half:CombatCover.None;
                    Require(CampfireTacticalProfile.Cover(paid,soldier,foes[0])==expected&&record.HasCover==tactical
                        &&context.Cover==expected&&context.SourceX==Q(9)&&context.SourceY==Q(4)
                        &&context.GeometryBinding==(tactical?CampfireTacticalProfile.GeometryBinding:CampfireCommanderProfile.GeometryBinding)
                        &&replay.SubmitPlayer(assess).Outcome==Outcome.Committed&&session.Save().SequenceEqual(replay.Save()),
                        "Paid observation lost the selected geometry, raw cover or original coordinates.");
                    var mismatch=paid.Copy();
                    mismatch.TacticalAssessments=new[]{new TacticalAssessmentRecord(record.Id,record.SourceActorId,record.AllyActorId,
                        record.EnemyActorId,record.AppliedRevision,record.AppliedAt,record.ExpirySlot,record.ArmorCategory,!record.HasCover,context)};
                    Reject(mismatch);
                    var foreign=paid.Copy();
                    foreign.TacticalAssessments=new[]{record.WithSourceContext(new TacticalAssessmentSourceContext(
                        context.SourceX,context.SourceY,context.EnemyX,context.EnemyY,
                        tactical?CampfireCommanderProfile.GeometryBinding:CampfireTacticalProfile.GeometryBinding))};
                    Reject(foreign);
                    Play(Find(soldier,CommandKind.TacticalStep,c=>c.X==9&&c.Y==5));
                    var moved=session.Capture();var bytes=session.Save();
                    var restored=new CampfireSourceSession(seed:seed,saved:bytes,fullReplay:true,tactical:!tactical);
                    var read=restored.ReadAssessment(assess,moved.Revision);
                    Require(CampfireTacticalProfile.Cover(moved,soldier,foes[0])==CombatCover.None
                        &&CampfireTacticalProfile.IsSelected(restored.Capture())==tactical
                        &&read.Status==TacticalAssessmentReadStatusV1.Available&&read.SourceContext.SameAs(context)
                        &&read.SourceContext.Cover==expected&&read.HasCover==tactical&&bytes.SequenceEqual(restored.Save()),
                        "A later exposed angle or restore rewrote the paid assessment.");
                    new FileSaveStore().Save(Path.Combine(directory,(tactical?"tactical":"equipped")+"-observed-cover.ddsave"),moved);
                }
                Observe(false);Observe(true);
            });
        }
    }
}
#endif
