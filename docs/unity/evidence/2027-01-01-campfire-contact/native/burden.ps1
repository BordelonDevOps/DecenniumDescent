param([Parameter(Mandatory)][string]$Build,[Parameter(Mandatory)][string]$Save,[Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
foreach($part in 'Core','Persistence','LabModel'){
    $dll=(Resolve-Path "$Build/Decennium.Foundation.$part.dll").Path
    Add-Type -Path $dll
    $refs+=$dll
}
$code=@'
using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
public static class CheckCarrying {
 static void Need(bool b,string name){if(!b)throw new Exception(name);}
 public static void Run(string save,string output){
    var method=typeof(PortableEquipmentRules).GetMethod("IsCarriedBy",BindingFlags.NonPublic|BindingFlags.Static)
        .CreateDelegate<Func<Snapshot,string,PortableEquipmentRecord,bool>>();
    var initial=File.ReadAllBytes(save);
    var codec=new SnapshotCodec();
    var source=codec.Decode(initial);
    var cases=new Dictionary<string,string>();
    PortableEquipmentRecord Item(string id, string parent="",string actor="test",bool ground=false)
        =>new PortableEquipmentRecord(id,"test.item","test",actor,parent,
            ground?PortablePlacement.Ground:parent==""?PortablePlacement.Carried:PortablePlacement.Contained,
            PortableLinkKind.None,"",PortableMassBasis.Fixed,new RuleQuantity(1),new RuleQuantity(1));
    void Case(string name,string wanted,PortableEquipmentRecord probe,params PortableEquipmentRecord[] rows){
        var s=new Snapshot{PortableEquipment=rows};
        string result;
        try{result=method(s,"test",probe).ToString();}
        catch(Exception ex){result=ex.GetType().Name;}
        Need(result==wanted,name+" "+result);
        cases.Add(name,result);
    }
    var root=Item("a");var b=Item("b","a");var c=Item("c","b");var d=Item("d","c");
    Case("root","True",root);
    Case("ground","False",Item("a",ground:true));
    Case("child","True",b,root,b);
    Case("indirect","True",d,b,c,root,d);
    Case("groundAncestor","False",d,b,c,Item("a",ground:true),d);
    Case("otherCarrier","False",d,c,b,Item("a",actor:"other"));
    Case("selfCycle","False",Item("a","a"),Item("a","a"));
    Case("pairCycle","False",b,b,Item("a","b"));
    Case("deepCycle","False",d,d,b,c,Item("a","c"));
    Case("missingFirst","InvalidOperationException",b,b);
    Case("missingAncestor","InvalidOperationException",d,d,b,c);
    Case("duplicateFirst","InvalidOperationException",b,b,root,root);
    Case("duplicateAncestor","InvalidOperationException",d,d,c,b,root,root);
    Case("unrelatedDuplicates","True",b,b,root,c,c);
    Case("nullInside","NullReferenceException",d,d,c,null,b,root);
    Case("nullArgument","NullReferenceException",null,root);
    var actual=source.Actors.Select(a=>{
        var burden=PortableEquipmentRules.CarriedBurden(source,a.Id);
        return new {actor=a.Id,items=source.PortableEquipment.Where(x=>method(source,a.Id,x)).Select(x=>x.Id).ToArray(),burden.Pounds,burden.Load};
    }).ToArray();
    var samples=new List<object>();
    for(int r=0;r<6;r++){
      int checks=0;
      long started=Stopwatch.GetTimestamp(),prior=GC.GetAllocatedBytesForCurrentThread();
      for(int i=0;i<50;i++)foreach(var row in actual){
        var b0=PortableEquipmentRules.CarriedBurden(source,row.actor);
        Need(b0.Pounds==row.Pounds&&b0.Load==row.Load,"changed burden");
        checks++;
      }
      long allocated=GC.GetAllocatedBytesForCurrentThread()-prior;
      long us=(Stopwatch.GetTimestamp()-started)*1000000/Stopwatch.Frequency;
      samples.Add(new{checks,us,allocated});
    }
    Need(initial.SequenceEqual(codec.Encode(source)),"changed snapshot");
    File.WriteAllText(output,JsonSerializer.Serialize(new{cases,actual,samples,immutable=true},new JsonSerializerOptions{WriteIndented=true}));
 }
}
'@
Add-Type -ReferencedAssemblies $refs -TypeDefinition $code
[CheckCarrying]::Run((Resolve-Path $Save).Path,[IO.Path]::GetFullPath($Output))

