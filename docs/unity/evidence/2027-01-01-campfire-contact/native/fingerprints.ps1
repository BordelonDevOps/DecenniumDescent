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
using System.IO;
using System.Globalization;
using System.Text.Json;
using System.Reflection;
using System.Collections.Generic;
using System.Security.Cryptography;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
public static class FingerprintCases {
 static void Need(bool ok,string message){ if(!ok)throw new Exception(message); }
 static string Hash(byte[] b)=>Convert.ToHexString(SHA256.HashData(b));
 public static void Run(string path,string output){
    byte[] bytes=File.ReadAllBytes(path);
    var codec=new SnapshotCodec();
    Snapshot s=codec.Decode(bytes);
    var fp=typeof(Command).GetProperty("Fingerprint",BindingFlags.Instance|BindingFlags.NonPublic);
    string Print(Command c)=>(string)fp.GetValue(c);
    var ctor=typeof(Command).GetConstructors().Single();
    var p=ctor.GetParameters();
    var ids=new[]{"b","a"};
    var mining=new MiningSelectionRequest("ore",ids);
    var rider=Enum.GetValues<OverwatchRider>().First(x=>x!=OverwatchRider.None);
    var opener=new Command("opener","attacker",0,CommandKind.AttackMeleeWeapon,"target",combat:new CombatRequest("turn","weapon"));
    object[] tests={
        new InventoryRequest(new RuleQuantity(1),"storage"),new CombatRequest("turn"),
        new CharacterAdvancementRequest("one","two"),new RangedRequest("turn","weapon","ammo",2),rider,
        new SuppressionFireRequest("turn","weapon",ids),new DefensiveFormationRequest("turn",ids),
        new ExpeditionAssignmentRequest(ExpeditionWorkProcedure.ToolRepair,"tool"),new HarvestSelectionRequest("manifest",ids),
        mining,new ProspectingExposureRequest("wall","cause"),new RouteMappingWorkRequest(ids),
        new IntimidatingPresenceRequest(ids),new HealingRiteRequest(),new SpellCastRequest("spell","focus",true,true),
        new GuidanceChoice("effect"),new SanctuaryResponseRequest(SanctuaryResponseKind.Forgo),
        new DivineInvocationRequest(ids),new ConsecrateRequest(-123,456),new MercySelectionRequest(ids),
        new LayOnHandsRequest(LayOnHandsMode.Heal,4),new MercifulSmiteRequest(2),
        new SmiteHealingRequest(new[]{new SmiteHealingAllocation("a",1),new SmiteHealingAllocation("b",2)}),
        new SourcePoisonApplyRequest("dose"),new CampfireOpeningRequest(opener),
        new CampfireInitiativeTieRequest(CampfireApproachProfile.Party.Reverse())};
    int n=tests.Length;
    Need(n==26 && p.Length==n+7,"Command payload count");
    for(int i=0;i<n;i++)Need(p[7+i].ParameterType==tests[i].GetType(),"argument "+i);
    Command Build(int bits,object variant=null){
        var args=new object[p.Length];
        args[0]="probe";args[1]="actor";args[2]=7L;args[3]=CommandKind.AttackMeleeWeapon;
        args[4]="target";args[5]=-130;args[6]=207;
        for(int i=0;i<n;i++)args[i+7]=(bits&(1<<i))==0?p[7+i].DefaultValue:
            variant!=null&&variant.GetType()==tests[i].GetType()?variant:tests[i];
        return (Command)ctor.Invoke(args);
    }
    var trace=new List<object>();
    int unmatched=0,readOK=0,readRejected=0;
    void Try(Command c,string label,string marker=null){
        var text=Print(c);
        if(marker!=null)Need(text.Contains("|"+marker+"|"),marker);
        var row=new CommandReceipt{Id=c.Id,Principal="control",Revision=unchecked(c.ExpectedRevision+1),Fingerprint=text};
        Need(c.MatchesReceipt(row)==(c.ExpectedRevision>=0 && c.ExpectedRevision<long.MaxValue),label+" direct match");
        Need(!c.MatchesReceipt(null),label+" null");
        var altered=row.Copy();altered.Fingerprint+=" ";Need(!c.MatchesReceipt(altered),label+" fp");
        altered=row.Copy();altered.Id+="x";Need(!c.MatchesReceipt(altered),label+" id");
        altered=row.Copy();altered.Revision=unchecked(row.Revision+1);Need(!c.MatchesReceipt(altered),label+" revision");
        unmatched+=4;
        string disposition;
        try{var parsed=CommandHistory.Read(row);
            disposition=parsed==null?"null":Print(parsed);
            readOK++;}
        catch(Exception ex){disposition=ex.GetType().Name;readRejected++;}
        trace.Add(new{label,text,disposition});
    }
    const int all=(1<<26)-1;
    Try(Build(0),"absent");Try(Build(all),"all");
    for(int i=0;i<n;i++){
        Try(Build(1<<i),"single"+i);
        Try(Build(all^(1<<i)),"except"+i);
        for(int j=0;j<i;j++)Try(Build((1<<i)|(1<<j)),"pair"+i+"-"+j);
    }
    var extra=new Dictionary<string,object>{
      {"combat-v1",new CombatRequest("turn")},{"combat-v2",new CombatRequest("turn",pressInstruction:PressHitInstruction.KeepExisting)},
      {"combat-v3",new CombatRequest("turn",featureId:"feature")},
      {"combat-v4",new CombatRequest("turn","weapon",weaponAbility:CharacterAbility.Dexterity,weaponGripHands:1)},
      {"character-level-v1",new CharacterAdvancementRequest("first","second")},
      {"character-level-v2",new CharacterAdvancementRequest(ids)},
      {"character-level-v3",new CharacterAdvancementRequest(ids,new[]{CharacterAbility.Dexterity})},
      {"character-level-v4",new CharacterAdvancementRequest(ids,"path","spell")},
      {"mining-selection-v1",mining},{"mining-selection-v2",new MiningSelectionRequest("ore",ids,assistantId:"helper")},
      {"expedition-assignment-v1",new ExpeditionAssignmentRequest(ExpeditionWorkProcedure.ToolRepair,"axe")},
      {"expedition-mining-assignment-v1",new ExpeditionAssignmentRequest(ExpeditionWorkProcedure.MiningExtraction,"site",miningSelection:mining)}};
    foreach(var v in extra){
        int bit=1<<Array.FindIndex(tests,x=>x.GetType()==v.Value.GetType());
        Try(Build(bit,v.Value),"only "+v.Key,v.Key);Try(Build(all,v.Value),"joined "+v.Key,v.Key);
    }
    Try(Build(all,new CharacterAdvancementRequest(ids,Array.Empty<CharacterAbility>(),"feat")),"feat","character-level-v3");
    int kinds=0;
    foreach(var kind in Enum.GetValues<CommandKind>()){
        Try(new Command("probe","actor",3,kind,"target",-1,2),"kind "+(int)kind);
        kinds++;
    }
    var current=CultureInfo.CurrentCulture;
    try{
        CultureInfo.CurrentCulture=new CultureInfo("ar-SA");
        Try(Build(all),"all Arabic culture");
        foreach(var r in new[]{long.MinValue,-1L,0L,long.MaxValue-1L,long.MaxValue}){
            Try(new Command("probe",null,r,(CommandKind)int.MinValue,null,int.MinValue,int.MaxValue),"null "+r);
            Try(new Command("probe","ä|☀",r,(CommandKind)int.MaxValue,"\n\0",int.MaxValue,int.MinValue),"unicode "+r);
        }
    }finally{CultureInfo.CurrentCulture=current;}
    foreach(var receipt in s.Receipts){
        Command c=CommandHistory.Read(receipt);
        Need(c.MatchesReceipt(receipt)&&Print(c)==receipt.Fingerprint,"real receipt "+receipt.Revision);
        Try(c,"receipt "+receipt.Revision);
    }
    Need(bytes.SequenceEqual(codec.Encode(s)),"immutable");
    var data=JsonSerializer.SerializeToUtf8Bytes(trace);
    File.WriteAllBytes(output+".trace",data);
    File.WriteAllText(output,JsonSerializer.Serialize(new{payloads=p.Skip(7).Select(x=>x.Name).ToArray(),single=26,pairs=325,
        allButOne=26,all=true,versions=extra.Keys.ToArray(),enumKinds=kinds,receiptCount=s.Receipts.Length,
        comparisons=trace.Count,mismatchGuards=unmatched,structuralReadReturned=readOK,structuralReadRejected=readRejected,
        snapshotUnchanged=true,save=Hash(bytes),traceBytes=data.Length,traceSHA256=Hash(data)},new JsonSerializerOptions{WriteIndented=true}));
 }
}
'@
Add-Type -ReferencedAssemblies $refs -TypeDefinition $code
[FingerprintCases]::Run((Resolve-Path $Save).Path,[IO.Path]::GetFullPath($Output))

