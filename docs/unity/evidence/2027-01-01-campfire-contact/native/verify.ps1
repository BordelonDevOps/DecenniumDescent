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
using System.IO;
using System.Reflection;
using System.Text.Json;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
public static class CheckLagNative {
    static void Need(bool value,string message){if(!value)throw new Exception(message);}
    static bool Original(string value){
        if(string.IsNullOrEmpty(value)||value.Length>96)return false;
        foreach(char c in value)
            if(!(c>='a'&&c<='z') && !(c>='A'&&c<='Z') && !(c>='0'&&c<='9') && c!='_' && c!='-' && c!='.')return false;
        return true;
    }
    public static void Run(string input,string output){
        int count=0,invalid=0,errors=0,validCodeUnits=0;
        void Test(string text){
            bool actual=false;
            try {actual=Validation.ValidId(text);}catch(Exception){errors++;throw;}
            Need(Original(text)==actual,"ValidId differed at case "+count);
            if(!actual)invalid++;
            count++;
        }
        string block=new string('a',95);
        for(int i=0;i<=65535;i++){
            var text=((char)i).ToString();
            if(Validation.ValidId(text))validCodeUnits++;
            Test(text);
            Test(text+block);
            Test("A._0-"+text+"z");
            Test(block+text);
            Test(text+block+"A");
        }
        var edges=new string[]{null,"","a","Z","._-","a\n","a\r","a\r\n","A\u0085","a\u2028","a\u2029","a\u0000"," a","a ","a|b","Thief","Thief\u0301","\u00e9","\uff41","\u0391","\U0001f600",block,block+"a",block+"aa",block+"\u00e9",block+"\n",block+"\r\n",block.Substring(1)+"\U0001f600",block+"\U0001f600",new string('z',4096)};
        Test(edges[0]);foreach(var edge in edges.Skip(1))Test(edge);
        var codec=new SnapshotCodec();
        var original=File.ReadAllBytes(input);
        var s=codec.Decode(original);
        var policy=CampfireSourceScenario.CreateInfiltrationPolicy(1);
        policy.Initial();
        var check=policy.GetType().GetMethod("ValidateSourceCampfire",BindingFlags.NonPublic|BindingFlags.Instance);
        var results=new Dictionary<string,string>();
        string Inspect(Action body){try{body();return "accepted";}catch(Exception ex){return ex.GetType().Name+":"+ex.Message;}}
        void BadRow(string name,Action<Snapshot> change){
            var copy=s.Copy();change(copy);
            string outcome=Inspect(()=>codec.Encode(copy));
            Need(outcome!="accepted",name+" unexpectedly accepted");
            results.Add(name,outcome);
        }
        BadRow("duplicate",q=>{q.Receipts[1].Principal=q.Receipts[0].Principal;q.Receipts[1].Id=q.Receipts[0].Id;});
        BadRow("delimiter",q=>q.Receipts[0].Id+="|bad");
        BadRow("nullPrincipal",q=>q.Receipts[0].Principal=null);
        BadRow("negativeRevision",q=>q.Receipts[0].Revision=-1);
        BadRow("lineBreak",q=>q.Receipts[1].Principal+="\r\n");
        BadRow("badFingerprint",q=>q.Receipts[4].Fingerprint+="\n");
        foreach(var pair in new[]{("camp.player","camp.enemies"),("camp.enemies","camp.player"),("camp.approach-clock","camp.preparation-clock"),("camp.player","camp.unknown"),("camp.player","camp.approach-clock")}){
            var copy=s.Copy(); var row=copy.Receipts.First(x=>x.Principal==pair.Item1&&(pair.Item1!="camp.approach-clock"||CommandHistory.Read(x).Actor!=CampfirePoisonProfile.OwnerId));row.Principal=pair.Item2;
            bool ran=false;
            var code=(string)check.Invoke(policy,new object[]{copy,(Func<string>)(()=>{ran=true;return null;})});
            Need(!ran&&code=="InvalidSourceCampfireAuthorityHistory","accepted false principal "+pair.Item1+" -> "+pair.Item2);
            results.Add(pair.Item1+" -> "+pair.Item2,code);
        }
        bool genuine=false;
        Need(check.Invoke(policy,new object[]{s,(Func<string>)(()=>{genuine=true;return null;})})==null&&genuine,"genuine history callback skipped");
        var restored=new CampfireSourceSession(seed:1,saved:original,fullReplay:true);
        Need(original.SequenceEqual(restored.Save())&&original.SequenceEqual(codec.Encode(s)),"replay bytes changed");
        Need(validCodeUnits==65&&errors==0,"identifier invariants");
        File.WriteAllText(output,JsonSerializer.Serialize(new{count,invalid,validCodeUnits,errors,boundaryCases=edges.Length,checkedUTF16=65536,results,orderedHistory=s.Receipts.Length,overwatch=s.OverwatchRiderChoices.Length,fullReplay=true},new JsonSerializerOptions{WriteIndented=true}));
    }
}
'@
Add-Type -ReferencedAssemblies $refs -TypeDefinition $code
[CheckLagNative]::Run((Resolve-Path $Save).Path,[IO.Path]::GetFullPath($Output))

