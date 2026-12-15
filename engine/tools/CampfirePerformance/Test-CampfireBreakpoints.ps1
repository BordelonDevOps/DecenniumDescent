# Headless geometry differential. Use a fresh pwsh process per compilation.
param([Parameter(Mandatory)][string]$CompiledRun)
$ErrorActionPreference='Stop'
$refs=@(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll' | ForEach-Object FullName)
$assemblies=[ordered]@{}
foreach($kind in 'Core','Persistence','LabModel'){
    $name="Decennium.Foundation.$kind.dll"
    $file=(Resolve-Path -LiteralPath (Join-Path $CompiledRun $name)).Path
    $refs+=$file
    $assemblies[$name]=(Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant()
    Add-Type -Path $file
}
Add-Type -ReferencedAssemblies $refs -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;

public static class CampfireBreakpointComparison
{
    public static object Run()
    {
        var old=CampfireSourceScenario.CreateApproachPolicy(1).Initial();
        var next=CampfireSourceScenario.CreateCompletionPolicy(1).Initial();
        if(old.WireSchemaVersion!=133 || next.WireSchemaVersion!=134 ||
            old.ObservationCells.Length!=next.ObservationCells.Length ||
            !old.ObservationCells.Zip(next.ObservationCells,(a,b)=>a.SameAs(b)).All(ok=>ok))
            throw new InvalidOperationException("Expected matching source133 and source134 maps.");

        var geometry=typeof(ObservationGeometry);
        var point=geometry.Assembly.GetType("Decennium.Foundation.Laboratory.ObservationPoint",true);
        var q=typeof(RuleQuantity);
        var ctor=point.GetConstructor(BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{q,q},null);
        var i=typeof(int);
        var call=geometry.GetMethod("VisibilityBreakpoints",BindingFlags.NonPublic|BindingFlags.Static,
            null,new[]{typeof(Snapshot),point,i,i,i,i,typeof(long)},null);
        const int w=CampfireApproachProfile.Width,h=CampfireApproachProfile.Height;
        var ranges=new long[]{0,1,4,5,6,9,10,11,29,30,31,60,70,71};
        int edges=0,observers=0,controls=0,knots=0,interior=0;
        using var bytes=new MemoryStream();
        using var writer=new BinaryWriter(bytes);
        void Compare(RuleQuantity x,RuleQuantity y,int ax,int ay,int bx,int by,long range)
        {
            var anchor=ctor.Invoke(new object[]{x,y});
            IReadOnlyList<RuleQuantity> Read(Snapshot s)=>(IReadOnlyList<RuleQuantity>)
                call.Invoke(null,new object[]{s,anchor,ax,ay,bx,by,range});
            var a=Read(old);var b=Read(next);
            if(a.Count<2 || a[0]!=default || a[a.Count-1]!=new RuleQuantity(1) || !a.SequenceEqual(b))
                throw new Exception($"Breakpoints differ at {x},{y}, {ax},{ay} to {bx},{by}, range {range}");
            writer.Write(x.Numerator);writer.Write(x.Denominator);writer.Write(y.Numerator);writer.Write(y.Denominator);
            writer.Write(ax);writer.Write(ay);writer.Write(bx);writer.Write(by);writer.Write(range);writer.Write(a.Count);
            knots+=a.Count;
            for(int k=0;k<a.Count;k++){
                if(k>0 && a[k-1]>=a[k])throw new Exception("Unordered breakpoints");
                writer.Write(a[k].Numerator);writer.Write(a[k].Denominator);
                if(k>0 && k<a.Count-1)interior++;
            }
        }
        // Every directed unit step in the authored rectangle, including blocked cells.
        foreach(var p in new[]{(0,0),(w-1,h-1),(7,6),(9,2)})
        for(int x=0;x<w;x++)for(int y=0;y<h;y++)
        for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){
            int tx=x+dx,ty=y+dy;
            if(dx==0 && dy==0 || tx<0 || tx>=w || ty<0 || ty>=h)continue;
            Compare(new RuleQuantity(p.Item1),new RuleQuantity(p.Item2),x,y,tx,ty,ranges[edges%ranges.Length]);
            edges++;
        }
        for(int x=0;x<w;x++)for(int y=0;y<h;y++)
        foreach(var e in new[]{(0,0,1,0),(14,12,13,11),(7,6,8,7),(8,7,7,6),(3,9,3,8),(9,2,8,3),(12,7,11,7),(0,12,14,0)}){
            Compare(new RuleQuantity(x),new RuleQuantity(y),e.Item1,e.Item2,e.Item3,e.Item4,30);
            observers++;
        }
        foreach(long range in ranges)
        foreach(var p in new[]{(new RuleQuantity(15,2),new RuleQuantity(19,3)),(new RuleQuantity(8),new RuleQuantity(2))})
        foreach(var e in new[]{(8,2,8,2),(8,2,9,2),(7,6,8,7),(7,6,7,5),(14,12,15,12),(0,0,14,12)}){
            Compare(p.Item1,p.Item2,e.Item1,e.Item2,e.Item3,e.Item4,range);
            controls++;
        }
        if(interior==0)throw new Exception("No interior breakpoints exercised");
        writer.Flush();
        return new {count=edges+observers+controls,edges,observers,controls,ranges,knots,interior,
            blockers=old.ObservationCells.Count(c=>c.BlocksSight),
            transcriptSha256=Convert.ToHexString(SHA256.HashData(bytes.ToArray())).ToLowerInvariant()};
    }
}
'@
$result=[CampfireBreakpointComparison]::Run()
$folder=Join-Path $PSScriptRoot '../../artifacts/campfire-soldier'
[IO.Directory]::CreateDirectory($folder) | Out-Null
$path=Join-Path $folder ('breakpoints-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')+'.json')
[ordered]@{
    status='PASS';utc=[DateTime]::UtcNow.ToString('o');assemblies=$assemblies
    scriptSha256=(Get-FileHash -LiteralPath $PSCommandPath).Hash.ToLowerInvariant()
    scope='Ordered exact VisibilityBreakpoints, source133 versus source134, same blocker map. All steps for four observers, representative edges for each anchor, range boundaries, fractional observer, stationary and out-of-bounds edges. Geometry controls only.'
    result=$result
} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $path -Encoding utf8NoBOM
Write-Output $path
