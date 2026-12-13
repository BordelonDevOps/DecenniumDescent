#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireApproachGeometryCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_approach_complete_overwatch_footprint_geometry",()=>{
                var policy=CampfireSourceScenario.CreateApproachPolicy();var genuine=World(policy).Capture();
                var codec=new SnapshotCodec();var original=codec.Encode(genuine);
                var assembly=typeof(TestOnlySharedWorldPolicy).Assembly;
                var geometry=assembly.GetType("Decennium.Foundation.Laboratory.ObservationGeometry");
                var pointType=assembly.GetType("Decennium.Foundation.Laboratory.ObservationPoint");
                object Point(RuleQuantity x,RuleQuantity y)=>Activator.CreateInstance(pointType,
                    BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new object[]{x,y},null);
                var sight=geometry.GetMethod("GeometricSight",BindingFlags.Static|BindingFlags.NonPublic);
                var entire=geometry.GetMethod("EntireThreeCellFootprintVisible",BindingFlags.Static|BindingFlags.NonPublic);
                Require(sight!=null&&entire!=null,"Actual source geometry helpers are unavailable.");
                string owner=CampfireSourceRosterContent.Soldier;var actor=genuine.Actors.Single(x=>x.Id==owner);
                Require(actor.X==3&&actor.Y==2,"Footprint counterexample no longer matches the authored Soldier start.");
                var origin=Point(new RuleQuantity(actor.X),new RuleQuantity(actor.Y));
                bool Visible(RuleQuantity x,RuleQuantity y)=>(bool)sight.Invoke(null,new object[]{genuine,owner,origin,Point(x,y)});
                for(int x=11;x<=13;x++)for(int y=2;y<=4;y++)
                    Require(CampfireApproachProfile.SupportsAnchor(x,y)&&Visible(new RuleQuantity(x),new RuleQuantity(y)),
                        "The actual-map regression requires all nine zone centers visible.");
                Require(!Visible(new RuleQuantity(43,4),new RuleQuantity(17,4)),
                    "The actual-map interior counterexample no longer intersects opaque stone.");
                Require(!(bool)entire.Invoke(null,new object[]{genuine,owner,11,2}),
                    "Nine visible centers incorrectly admitted a partly occluded complete Overwatch footprint.");
                Require((bool)entire.Invoke(null,new object[]{genuine,owner,0,0}),
                    "An actually unobstructed complete footprint was rejected.");
                Require(original.SequenceEqual(codec.Encode(genuine)),"Pure footprint geometry changed source state/RNG.");
                File.WriteAllText(Path.Combine(directory,"approach-complete-footprint-geometry.txt"),
                    "ACTUAL AUTHORED MAP, PURE GEOMETRY: Soldier(3,2), zone centers(11..13,2..4) all visible; interior(43/4,17/4) blocked; full footprint refused. Unobstructed zone(0,0) accepted. No paid designation or played-history claim.\n");
            });
            cases.Add("campfire_approach_blocked_endpoint_limit_mechanical_control",()=>{
                var policy=CampfireSourceScenario.CreateApproachPolicy();var genuine=World(policy).Capture();
                var codec=new SnapshotCodec();var original=codec.Encode(genuine);
                var bound=typeof(TestOnlySharedWorldPolicy).GetMethod("BoundSourceApproachSight",BindingFlags.Instance|BindingFlags.NonPublic);
                Require(bound!=null,"Source sight-entry boundary provider is unavailable.");
                string mover=CampfireSourceRosterContent.Thief,observer=CampfireApproachProfile.Enemies[0];
                Snapshot Arrange(int fromX,int toX) {
                    var s=genuine.Copy();s.SourceApproach=s.SourceApproach.WithBegin("mechanical.endpoint.begin",1,s.RuleClock);
                    var a=s.Actors.Single(x=>x.Id==mover);a.X=fromX;a.Y=10;
                    s.WorldTraversals=new[]{new WorldTraversalRecord(mover,1,fromX,10,toX,10,default(RuleQuantity),false,WorldTraversalStatus.Moving)};
                    // Isolate one real authored observer. This detached component input
                    // is not a generated campaign, supported save or legal receipt history.
                    s.ObservationProfiles=s.ObservationProfiles.Select(x=>CampfireApproachProfile.Enemies.Contains(x.ActorId)&&x.ActorId!=observer
                        ?new ObservationProfileRecord(x.ActorId,0,0):x).ToArray();return s;
                }
                Array Due(Snapshot s) {var args=new object[]{s,new RuleTime(6),null};bound.Invoke(policy,args);return (Array)args[2];}
                var blocked=Arrange(0,1);Require(Due(blocked).Length==0,
                    "A fully blocked edge endpoint gained sight-entry awareness from an uncommitted next direction.");
                var next=Arrange(1,2);var limits=Due(next);
                Require(limits.Length>0,"The separately committed outgoing edge did not expose its real right-limit interval.");
                var row=limits.Cast<object>().Single(x=>(string)x.GetType().GetField("Observer",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(x)==observer);
                object Field(string name)=>row.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(row);
                Require((bool)Field("EntryLimit")&&(RuleQuantity)Field("Parameter")==default(RuleQuantity)
                    &&(RuleTime)Field("At")==next.RuleClock,
                    "The actual outgoing-edge right-limit moved past its exact boundary or became direct sight.");
                Require(original.SequenceEqual(codec.Encode(genuine)),"Detached endpoint controls mutated genuine source state/RNG.");
                File.WriteAllText(Path.Combine(directory,"approach-blocked-endpoint-mechanical.txt"),
                    "DETACHED MECHANICAL HELPER ONLY: actual opaque map and enemy01(8,7); arranged Thief edge(0,10)->(1,10) stays blocked through parameter1, no limit event. A separate committed edge(1,10)->(2,10) yields a threat-only limit at parameter0/time0. Other observer ranges set0 solely to isolate this predicate. No arranged-save or played-history claim.\n");
            });
        }
    }
}
#endif
