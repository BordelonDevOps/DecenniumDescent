param([Parameter(Mandatory)][string]$CompiledRun,[Parameter(Mandatory)][string]$Terminal)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $CompiledRun).Path
foreach($n in "Core","Persistence"){Add-Type -Path (Join-Path $root "Decennium.Foundation.$n.dll")}
$refs=@((Get-ChildItem "$PSHOME/ref/*.dll").FullName + "$root/Decennium.Foundation.Core.dll")
Add-Type -ReferencedAssemblies $refs -TypeDefinition @'
using System;
using System.Linq;
using System.Reflection;
using Decennium.Foundation;
public static class LatencyEquivalence {
    static readonly Func<string,bool> Printable=(Func<string,bool>)typeof(Validation).GetMethod("PrintableFingerprint", BindingFlags.NonPublic | BindingFlags.Static).CreateDelegate(typeof(Func<string,bool>));
    static readonly Func<string,PortableEquipmentRecord, PortableEquipmentRecord[], bool> PathContained=(Func<string,PortableEquipmentRecord, PortableEquipmentRecord[], bool>)typeof(PortableEquipmentValidation).GetMethod("EntirePathContained", BindingFlags.NonPublic | BindingFlags.Static).CreateDelegate(typeof(Func<string,PortableEquipmentRecord, PortableEquipmentRecord[], bool>));
    static bool WasId(string value) {
        if (string.IsNullOrEmpty(value) || value.Length > 96) return false;
        return value.All(c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')
            || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.');
    }
    static bool Inside(string parent,string child,PortableEquipmentRecord[] items) {
        var current=items.SingleOrDefault(x=>x.Id==child);var seen=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        while(current!=null&&current.ParentId!="") {if(current.ParentId==parent)return true;if(!seen.Add(current.ParentId))return false;current=items.SingleOrDefault(x=>x.Id==current.ParentId);}return false;
    }
    static long ids,fp,forests,pairs;
    static void Characters(string x) {
        if (WasId(x)!=Validation.ValidId(x)) throw new Exception("ID mismatch");
        ids++;
        if(x==null) return;
        if(x.Any(c=>c<32||c>126)==Printable(x))throw new Exception("Fingerprint mismatch");
        fp++;
    }
    static PortableEquipmentRecord Item(int i, int k) {
        return new PortableEquipmentRecord("test."+i,"backpack","camp.party.soldier","camp.party.soldier",k==0?"":"test."+((k-1)/2),
          k==0?PortablePlacement.Carried:k%2==1?PortablePlacement.Attached:PortablePlacement.Contained,PortableLinkKind.None,"", PortableMassBasis.Unmodeled,
          null,null,capacityPounds:new RuleQuantity(1), capacityCubicFeet:new RuleQuantity(1));
    }
    static void Forest(PortableEquipmentRecord[] items,int i) {
        if(i<items.Length) {
            for(int k=0;k<=2*i;k++) { items[i]=Item(i,k); Forest(items,i+1); }
            return;
        }
        for(int order=0;order<=1;order++){
            forests++;
            foreach(var parent in items) {
                var oldPlaced=items.Where(x=>Inside(parent.Id,x.Id,items)).ToArray().Where(x=>Inside(parent.Id,x.Id,items)).ToArray().Where(x=>PathContained(parent.Id,x,items)).ToArray();
                var newPlaced=items.Where(x=>PathContained(parent.Id,x,items)).ToArray();
                if(!oldPlaced.SequenceEqual(newPlaced)) throw new Exception("Containment mismatch");
                pairs+=items.Length;
            }
            Array.Reverse(items);
        }
    }
    public static string Check(Snapshot snapshot) {
        for(int i=0;i<=65535;i++){
            var c=(char)i;
            Characters(c.ToString()); Characters("a"+c+".3"); Characters("id._-"+c); Characters(c+"Z");
        }
        Characters(null);Characters("");Characters(new string('a',96));Characters(new string('Z',97));Characters(new string(' ',512));Characters(new string('~',513));
        Forest(new PortableEquipmentRecord[6],0);
        var bad=new[]{new[]{Item(0,0),Item(0,0)},new[]{Item(0,3)},new[]{Item(0,3),Item(1,2)},new[]{Item(0,2)}};
        var expected=new[]{"Duplicate or future portable", "Invalid portable containment", "Portable containment cycle","Portable containment cycle"};
        for(int i=0;i<bad.Length;i++){
            snapshot.PortableEquipment=bad[i];
            try { PortableEquipmentValidation.Validate(snapshot); throw new Exception("Should reject malformed containment");}
            catch(ArgumentException e){ if(!e.Message.StartsWith(expected[i])) throw; }
        }
        return "IDs "+ids+", printable fingerprints "+fp+", ordered forests "+forests+", child/container pairs "+pairs+", malformed "+bad.Length;
    }
}
'@
$terminalBytes=[IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Terminal))
[LatencyEquivalence]::Check([Decennium.Foundation.SnapshotCodec]::new().Decode($terminalBytes))
