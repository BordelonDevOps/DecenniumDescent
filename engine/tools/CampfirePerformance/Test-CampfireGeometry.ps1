# Compare geometry on detached map inputs only. Never submit edited state or write save files.
param([Parameter(Mandatory)][string]$CompiledRun, [Parameter(Mandatory)][string]$OutputPath)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
if (Test-Path -LiteralPath $OutputPath) { throw "Output exists: $OutputPath" }
$refs=@(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll' | ForEach-Object FullName)
$assemblies=foreach ($name in 'Core','Persistence','LabModel') {
    $file=Join-Path $CompiledRun "Decennium.Foundation.$name.dll"
    Add-Type -Path $file
    $refs+=$file
    [ordered]@{name=$name;sha256=(Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant()}
}
Add-Type -ReferencedAssemblies $refs -CompilerOptions '/warnaserror' -TypeDefinition @'
using System;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;

public static class CampfireGeometryComparison
{
    const int W=CampfireApproachProfile.Width, H=CampfireApproachProfile.Height;
    const string Observer=CampfireSourceRosterContent.Soldier, Target=CampfireSourceRosterContent.Paladin;
    static readonly Func<Snapshot,string,int,int,bool> VisibleZone = typeof(ObservationGeometry)
        .GetMethod("EntireThreeCellFootprintVisible",BindingFlags.Static|BindingFlags.NonPublic)
        .CreateDelegate<Func<Snapshot,string,int,int,bool>>();
    static readonly Func<Snapshot,string,int,int,bool> InReach = typeof(TestOnlySharedWorldPolicy)
        .GetMethod("ZoneWithinWeaponRange",BindingFlags.Static|BindingFlags.NonPublic)
        .CreateDelegate<Func<Snapshot,string,int,int,bool>>();

    public static string Run()
    {
        // Source133 retains the original exact rational segment and edge-breakpoint tests.
        var old=CampfireSourceScenario.CreateApproachPolicy(1).Initial().Copy();
        var current=CampfireSourceScenario.CreateCompletionPolicy(1).Initial().Copy();
        if(old.WireSchemaVersion!=133 || current.WireSchemaVersion!=134
            || CampfireCompletionProfile.IsSelected(old) || !CampfireCompletionProfile.IsSelected(current)
            || old.ObservationCells.Length!=current.ObservationCells.Length
            || old.ObservationCells.Where((cell,i)=>!cell.SameAs(current.ObservationCells[i])).Any()
            || old.ObservationProfiles.Single(x=>x.ActorId==Observer).SightRangeFeet
                !=current.ObservationProfiles.Single(x=>x.ActorId==Observer).SightRangeFeet)
            throw new Exception("Expected source133 and source134 with the same authored geometry");
        var pair=new[]{old,current};
        int rays=0,clear=0,zones=0,visible=0,fractionalRays=0,fractionalZones=0;
        int reachQueries=0;
        void Reach(int x,int y,bool? expected=null)
        {
            var a=InReach(old,Observer,x,y);
            var b=InReach(current,Observer,x,y);
            if(a!=b || (expected.HasValue && expected.Value!=b))throw new Exception("Reach mismatch at "+reachQueries+" ("+x+","+y+")");
            reachQueries++;
        }
        void Place(string actor,int x,int y)
        {
            foreach(var s in pair){var a=s.Actors.Single(z=>z.Id==actor);a.X=x;a.Y=y;}
        }
        void Range(long feet)
        {
            foreach(var s in pair)s.ObservationProfiles=s.ObservationProfiles.Select(p=>p.ActorId==Observer
                ? new ObservationProfileRecord(Observer,feet,p.SearchRangeFeet):p).ToArray();
        }
        void Ray(bool? expected=null)
        {
            var a=ObservationGeometry.CanSee(old,Observer,Target);
            var b=ObservationGeometry.CanSee(current,Observer,Target);
            if(a!=b || (expected.HasValue && expected.Value!=b))throw new Exception("Ray mismatch at "+rays);
            rays++; if(a)clear++; if(old.WorldTraversals.Length!=0)fractionalRays++;
        }
        void Zone(int x,int y,bool? expected=null)
        {
            Reach(x,y);
            var a=VisibleZone(old,Observer,x,y);
            var b=VisibleZone(current,Observer,x,y);
            if(a!=b || (expected.HasValue && expected.Value!=b))throw new Exception("Footprint mismatch at "+zones+" ("+x+","+y+")");
            zones++; if(a)visible++; if(old.WorldTraversals.Length!=0)fractionalZones++;
        }
        void AllTargets()
        {
            for(int x=0;x<W;x++)for(int y=0;y<H;y++) {
                Place(Target,x,y); Ray();
                if(x+3<=W && y+3<=H)Zone(x,y);
            }
        }
        // Include unsupported anchors, coincident points and all ordered pairs.
        for(int x=0;x<W;x++)for(int y=0;y<H;y++) { Place(Observer,x,y); AllTargets(); }
        var authored=new{orderedRays=rays,clear,footprints=zones,visible};
        if(clear==0||clear==rays||visible==0||visible==zones)throw new Exception("Trivial comparison");
        foreach(var distance in new[]{new RuleQuantity(1,3),new RuleQuantity(5,2),new RuleQuantity(99,20)})
        foreach(var delta in new[]{(1,0),(-1,0),(0,1),(0,-1)}) {
            Place(Observer,9,2);
            foreach(var s in pair)s.WorldTraversals=new[]{new WorldTraversalRecord(Observer,1,9,2,9+delta.Item1,2+delta.Item2,distance)};
            AllTargets();
        }
        // One corner-only intersection. Changing the obstacle to movement-only must unblock both queries.
        Place(Observer,0,0);Place(Target,1,1);
        foreach(var s in pair){
            s.WorldTraversals=Array.Empty<WorldTraversalRecord>();
            s.ObservationCells=new[]{new ObservationMapCellRecord(0,1,true,false,false,false)};
        }
        Ray(false);Zone(1,1,false);
        foreach(var s in pair)s.ObservationCells=new[]{new ObservationMapCellRecord(0,1,false,false,true,false)};
        Ray(true);Zone(1,1,true);
        Range(4);Ray(false);Range(5);Ray(true);
        Range(17);Zone(1,1,false);Range(18);Zone(1,1,true);
        // A blocker strictly between the corner rays still occludes the area.
        Range(100);Place(Observer,11,0);
        foreach(var s in pair)s.ObservationCells=new[]{new ObservationMapCellRecord(11,4,true,false,false,false)};
        Zone(10,5,false);
        Place(Observer,11,4);Zone(10,5,false);
        // A fractional observer exactly touching a closed blocker cannot see through it.
        Place(Observer,11,3);
        foreach(var s in pair)s.WorldTraversals=new[]{new WorldTraversalRecord(Observer,1,11,3,11,4,new RuleQuantity(5,2))};
        Zone(10,5,false);Ray(false);
        // The map is narrower than the 80-foot limit. Exercise the independent
        // distance predicate at and beyond that boundary on detached inputs.
        foreach(var s in pair)s.WorldTraversals=Array.Empty<WorldTraversalRecord>();
        Place(Observer,0,0);Reach(14,0,true);Reach(15,0,false);Reach(0,14,true);Reach(0,15,false);
        Place(Observer,16,16);Reach(0,0,true);
        foreach(var s in pair)s.WorldTraversals=new[]{new WorldTraversalRecord(Observer,1,16,16,17,16,new RuleQuantity(1,3))};
        Reach(0,0,false);Reach(1,0,true);
        return JsonSerializer.Serialize(new{reachQueries,interiorBlocker=true,boundaryObserver=true,authored,fractionalRays,fractionalZones,cornerTouch=true,
            movementOnly=true,rangeBoundaries=true,totalRays=rays,totalFootprints=zones});
    }
}
'@
$result=[CampfireGeometryComparison]::Run() | ConvertFrom-Json
[ordered]@{
    status='PASS'
    utc=[DateTime]::UtcNow.ToString('o')
    scope='Detached source133 and source134 geometry comparison. No save or command acceptance claim.'
    assemblies=$assemblies
    scriptSha256=(Get-FileHash -LiteralPath $PSCommandPath).Hash.ToLowerInvariant()
    evidence=$result
} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $OutputPath -Encoding utf8NoBOM
Write-Output $OutputPath
