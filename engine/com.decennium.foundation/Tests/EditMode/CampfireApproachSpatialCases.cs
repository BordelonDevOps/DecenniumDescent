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
        private static void AddCampfireApproachSpatialCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_approach_spatial_helper_mechanical_boundaries",()=>{
                // Allocated helper controls only: copied coordinates/traversals are not
                // a legal played history, a supported save or an entry acceptance witness.
                var current=World(CampfireSourceScenario.CreateApproachPolicy()).Capture();
                var legacy=World(CampfireSourceScenario.CreateDivineSmitePolicy()).Capture();
                var codec=new SnapshotCodec();var currentBytes=codec.Encode(current);var legacyBytes=codec.Encode(legacy);
                var helper=typeof(TestOnlySharedWorldPolicy).Assembly.GetType("Decennium.Foundation.Laboratory.SourceApproachSpatial");
                object Call(string method,params object[] args)=>helper.GetMethods(BindingFlags.Static|BindingFlags.NonPublic).Single(x=>x.Name==method&&x.GetParameters().Length==args.Length).Invoke(null,args);
                string actor=CampfireSourceRosterContent.Cleric,target=CampfireSourceRosterContent.Paladin;
                Snapshot Arranged(Snapshot baseline,int feet,int direction,RuleQuantity progress) {
                    var s=baseline.Copy();var a=s.Actors.Single(x=>x.Id==actor);var b=s.Actors.Single(x=>x.Id==target);
                    a.X=2;a.Y=2;b.X=2+feet/5;b.Y=2;
                    s.WorldTraversals=new[]{new WorldTraversalRecord(actor,1,2,2,2+direction,2,progress,false,WorldTraversalStatus.Suspended)};
                    return s;
                }
                var notes=new List<string>{"MECHANICAL HELPER ONLY. No entered-combat, gameplay receipt, legal traversal producer or supported arranged-save claim."};
                foreach(int feet in new[]{5,60})foreach(int direction in new[]{-1,1}) {
                    var arranged=Arranged(current,feet,direction,new RuleQuantity(1,3));
                    var a=arranged.Actors.Single(x=>x.Id==actor);var b=arranged.Actors.Single(x=>x.Id==target);
                    var exact=(RuleQuantity)Call("DistanceFeet",arranged,actor,target);
                    var expected=direction<0?new RuleQuantity(feet)+new RuleQuantity(1,3):new RuleQuantity(feet)-new RuleQuantity(1,3);
                    Require(exact==expected,"Fractional geometry lost exact one-third-foot offset.");
                    Require((bool)Call("Within",arranged,a,b,(long)feet)==(direction>0),"Actor reach/range used the integer anchor.");
                    Require((bool)Call("WithinCell",arranged,a,b.X,b.Y,(long)feet)==(direction>0),"Cell reach/range used the integer anchor.");
                    Require((long)Call("RequestDistanceFeet",arranged,a,b)==feet+(direction<0?1:0),"Whole-foot DTO changed integer threshold truth.");
                    var old=Arranged(legacy,feet,direction,new RuleQuantity(1,3));
                    var oldA=old.Actors.Single(x=>x.Id==actor);var oldB=old.Actors.Single(x=>x.Id==target);
                    Require((bool)Call("Within",old,oldA,oldB,(long)feet)
                        &&(bool)Call("WithinCell",old,oldA,oldB.X,oldB.Y,(long)feet)
                        &&(long)Call("RequestDistanceFeet",old,oldA,oldB)==feet,"Legacy anchor-based spatial contract changed.");
                    notes.Add("source133 threshold="+feet+"ft exact="+exact+" inside="+(direction>0)+"; source132 retains exact anchor threshold.");
                }
                foreach(int feet in new[]{5,60}) {
                    var boundary=Arranged(current,feet,1,default(RuleQuantity));
                    var a=boundary.Actors.Single(x=>x.Id==actor);var b=boundary.Actors.Single(x=>x.Id==target);
                    Require((bool)Call("Within",boundary,a,b,(long)feet)
                        &&(long)Call("RequestDistanceFeet",boundary,a,b)==feet,"Exact actor range boundary was excluded.");
                }
                var zone=new OverwatchDesignationRecord("test.spatial.zone",actor,0,2,3,1);
                bool Contains(RuleQuantity x,RuleQuantity y)=>(bool)Call("ContainsPoint",zone,x,y);
                var left=new RuleQuantity(3,2);var right=new RuleQuantity(9,2);var bottom=new RuleQuantity(5,2);var top=new RuleQuantity(11,2);
                var epsilon=new RuleQuantity(1,1000); // test probe distance, never a runtime geometry tolerance
                Require(Contains(left,bottom)&&Contains(left,top)&&Contains(right,bottom)&&Contains(right,top),"Closed authored half-cell faces were excluded.");
                Require(!Contains(left-epsilon,bottom)&&!Contains(right+epsilon,bottom)
                    &&!Contains(left,bottom-epsilon)&&!Contains(left,top+epsilon),"A point beyond an authored half-cell face was included.");
                var zeroZone=new OverwatchDesignationRecord("test.spatial.zero-zone",actor,0,0,0,1);
                Require((bool)Call("ContainsPoint",zeroZone,new RuleQuantity(0),new RuleQuantity(0))
                    &&(bool)Call("ContainsPoint",zeroZone,new RuleQuantity(5,2),new RuleQuantity(5,2))
                    &&!(bool)Call("ContainsPoint",zeroZone,new RuleQuantity(5,2)+epsilon,new RuleQuantity(0)),"Map-origin footprint overflowed or snapped its half-cell face.");
                foreach(bool outside in new[]{false,true}) {
                    var s=current.Copy();var a=s.Actors.Single(x=>x.Id==actor);a.X=2;a.Y=3;
                    var progress=new RuleQuantity(5,2)+(outside?new RuleQuantity(1,3):default(RuleQuantity));
                    s.WorldTraversals=new[]{new WorldTraversalRecord(actor,1,2,3,1,3,progress,false,WorldTraversalStatus.Suspended)};
                    Require((bool)Call("Contains",s,zone,actor)==!outside,"Overwatch actor membership used the entry anchor.");
                    var old=legacy.Copy();var oldA=old.Actors.Single(x=>x.Id==actor);oldA.X=2;oldA.Y=3;old.WorldTraversals=s.WorldTraversals;
                    Require((bool)Call("Contains",old,zone,actor),"Legacy Overwatch anchor membership changed.");
                }
                var directionState=Arranged(current,5,1,new RuleQuantity(1,3));
                var directionTarget=directionState.Actors.Single(x=>x.Id==target);directionTarget.X=2;directionTarget.Y=3;
                var away=((int X,int Y))Call("DirectionAway",directionState,actor,target);
                Require(away.X==-1&&away.Y==1,"Push sign ignored the actual fractional shooter position.");
                Require(currentBytes.SequenceEqual(codec.Encode(current))&&legacyBytes.SequenceEqual(codec.Encode(legacy)),"Mechanical controls mutated their genuine source genesis snapshots.");
                notes.Add("Overwatch closed half-cell corners included; exact points1/1000 cell beyond every face excluded; actor membership and Push sign use resolved positions.");
                File.WriteAllLines(Path.Combine(directory,"campfire-approach-spatial-helper-mechanical.txt"),notes);
            });
        }
    }
}
#endif
