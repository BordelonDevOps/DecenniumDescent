# Invoke in a fresh PowerShell 7 process. No private field writes or changes to a live session.
param(
    [Parameter(Mandatory)][string]$CompiledRun,
    [Parameter(Mandatory)][string]$Candidate
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$output=Join-Path $root ('artifacts/campfire-perf/command-isolation-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')+'.json')
function Get-Digest([string]$Path) { (Get-FileHash -LiteralPath $Path).Hash.ToLowerInvariant() }
$metadata=Get-Content -LiteralPath (Join-Path $Candidate 'inputs.json') -Raw | ConvertFrom-Json
$refs=@(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll' | ForEach-Object FullName)
foreach ($name in 'Core','Persistence') {
    $file=Join-Path $CompiledRun "Decennium.Foundation.$name.dll"
    if ((Get-Digest $file) -cne ($metadata.assemblies | Where-Object name -eq $name).sha256) { throw "Different $name assembly" }
    Add-Type -Path $file
    $refs+=$file
}
$source=Join-Path $Candidate 'r564.ddsave'
if ((Get-Digest $source) -cne 'fd7d40c3eec68190ba04e31a7b554cd82ba015a9db455a6d67b08e77daba3410') { throw 'Unexpected terminal save' }
Add-Type -ReferencedAssemblies $refs -CompilerOptions '/warnaserror' -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Decennium.Foundation;

public static class CommandIsolation
{
    const BindingFlags Private = BindingFlags.Instance|BindingFlags.NonPublic;
    const BindingFlags Instance = Private|BindingFlags.Public|BindingFlags.DeclaredOnly;
    static readonly Type Reader = typeof(Validation).GetNestedType("ReceiptReader", BindingFlags.NonPublic);
    static readonly PropertyInfo Fingerprint = typeof(Command).GetProperty("Fingerprint",Private);
    static object NewReader(Snapshot s) => Reader.GetConstructor(Private,null,new[]{typeof(Snapshot)},null).Invoke(new object[]{s});
    static Command Read(object reader, CommandReceipt row) => (Command)Reader.GetMethod("Read",Private).Invoke(reader,new object[]{row});
    static void Check(bool ok,string why) { if (!ok) throw new InvalidOperationException(why); }

    public static string Run(byte[] bytes)
    {
        var codec=new SnapshotCodec();
        var s=codec.Decode(bytes);
        Check(s.WireSchemaVersion==134 && s.Receipts.Length==564,"Wrong input");
        var types=new SortedDictionary<string,object>(StringComparer.Ordinal);
        var exposed=new HashSet<string>();
        int fields=0;
        void Inspect(Type t)
        {
            if(t.IsPrimitive||t.IsEnum||t==typeof(string))return;
            if(t.IsArray){Inspect(t.GetElementType());return;}
            if(t.IsGenericType)
            {
                var outer=t.GetGenericTypeDefinition();
                Check(outer==typeof(Nullable<>)||outer==typeof(IReadOnlyList<>)||outer==typeof(ReadOnlyCollection<>),"Unexpected container "+t);
                Inspect(t.GetGenericArguments().Single());
                return;
            }
            if(types.ContainsKey(t.Name))return;
            Check(t.Assembly==typeof(Command).Assembly && t.IsSealed && (t.IsValueType||t.BaseType==typeof(object)),"Unreviewed type "+t);
            var members=t.GetFields(Instance);
            var properties=t.GetProperties(Instance);
            Check(members.All(f=>f.IsInitOnly&&f.IsPrivate),"Writable or exposed field on "+t);
            Check(properties.All(p=>!p.CanWrite&&!p.PropertyType.IsByRef),"Setter or ref return on "+t);
            var methods=t.GetMethods(Instance).Where(m=>m.IsPublic&&!m.IsSpecialName).ToArray();
            Check(methods.All(m=>!m.ReturnType.IsByRef&&!m.ReturnType.IsArray),"Unreviewed method return on "+t);
            foreach(var p in properties.Where(p=>p.PropertyType.IsArray||typeof(System.Collections.IEnumerable).IsAssignableFrom(p.PropertyType)&&p.PropertyType!=typeof(string)))
                exposed.Add(t.Name+"."+p.Name);
            fields+=members.Length;
            types.Add(t.Name,new {privateReadonlyFields=members.Length, getterOnlyProperties=properties.Length,
                publicMethods=methods.Select(m=>m.Name).Distinct().ToArray()});
            foreach(var f in members)Inspect(f.FieldType);
            foreach(var p in properties)Inspect(p.PropertyType);
        }
        Inspect(typeof(Command));

        // Strictly parse detached shape samples. These are never gameplay submissions.
        var probes=new SortedDictionary<string,string>(StringComparer.Ordinal);
        var syncRoots=new SortedDictionary<string,string>(StringComparer.Ordinal);
        void Probe<T>(string name,Command input,T[] original,Func<Command,IReadOnlyList<T>> view,T replacement)
        {
            var row=new CommandReceipt{Id=input.Id,Principal="camp.player",Revision=1,Fingerprint=(string)Fingerprint.GetValue(input)};
            var reader=NewReader(s);
            var parsed=Read(reader,row);
            var seen=view(parsed);
            bool Equal(IReadOnlyList<T> a,IReadOnlyList<T> b)=>JsonSerializer.Serialize(a)==JsonSerializer.Serialize(b);
            Check(seen.Count>0&&Equal(seen,original),"Unexpected parsed selection "+name);
            var expected=seen.ToArray();
            original[0]=replacement;
            Check(Equal(view(input),expected)&&input.MatchesReceipt(row),"Input alias "+name);
            if(seen is T[] array)
            {
                array[0]=replacement;
                Check(!ReferenceEquals(array,view(parsed)),"Getter leaked array "+name);
                probes.Add(name,"defensive array copy");
            }
            else
            {
                Check(seen.GetType()==typeof(ReadOnlyCollection<T>),"Unexpected collection "+name);
                // A read-only API does not guarantee deep immutability to arbitrary code.
                // Record the non-generic synchronization object without writing to it.
                var root=((System.Collections.ICollection)seen).SyncRoot;
                syncRoots.Add(name,root.GetType().FullName);
                try { ((IList<T>)seen)[0]=replacement; throw new InvalidOperationException("Collection write "+name); }
                catch(NotSupportedException) {}
                probes.Add(name,"read-only wrapper rejected IList write");
            }
            var again=Read(reader,row.Copy());
            Check(ReferenceEquals(parsed,again)&&again.MatchesReceipt(row)&&view(again).SequenceEqual(expected),"Cache mutation "+name);
        }
        const string id="probe",actor="camp.party.cleric";
        string[] values;
        var ability=new[]{CharacterAbility.Wisdom};
        var advancement=new Command(id,actor,0,CommandKind.AdvanceCharacterLevel,
            advancement:new CharacterAdvancementRequest(values=new[]{"feature"},ability));
        Probe("CharacterAdvancementRequest.FeatureIds",advancement,values,c=>c.Advancement.FeatureIds,"changed");
        Probe("CharacterAdvancementRequest.AsiAbilityIncreases",advancement,ability,c=>c.Advancement.AsiAbilityIncreases,CharacterAbility.Strength);
        Probe("SuppressionFireRequest.TargetIds",new Command(id,actor,0,CommandKind.SuppressionFire,
            suppressionFire:new SuppressionFireRequest("turn","item",values=new[]{"target"})),values,c=>c.SuppressionFire.TargetIds,"changed");
        Probe("DefensiveFormationRequest.RecipientIds",new Command(id,actor,0,CommandKind.ActivateDefensiveFormation,
            defensiveFormation:new DefensiveFormationRequest("turn",values=new[]{"target"})),values,c=>c.DefensiveFormation.RecipientIds,"changed");
        Probe("HarvestSelectionRequest.CategoryIds",new Command(id,actor,0,CommandKind.StartHarvest,
            harvestSelection:new HarvestSelectionRequest("manifest",values=new[]{"category"})),values,c=>c.HarvestSelection.CategoryIds,"changed");
        Probe("MiningSelectionRequest.CategoryIds",new Command(id,actor,0,CommandKind.StartMining,
            miningSelection:new MiningSelectionRequest("deposit",values=new[]{"category"})),values,c=>c.MiningSelection.CategoryIds,"changed");
        Probe("RouteMappingWorkRequest.AssistantIds",new Command(id,actor,0,CommandKind.StartRouteMappingWork,
            routeMappingWork:new RouteMappingWorkRequest(values=new[]{"assistant"})),values,c=>c.RouteMappingWork.AssistantIds,"changed");
        Probe("IntimidatingPresenceRequest.TargetIds",new Command(id,actor,0,CommandKind.UseIntimidatingPresence,
            intimidatingPresence:new IntimidatingPresenceRequest(values=new[]{"target"})),values,c=>c.IntimidatingPresence.TargetIds,"changed");
        Probe("MercySelectionRequest.BeneficiaryIds",new Command(id,actor,0,CommandKind.SelectMercyBeneficiaries,
            mercySelection:new MercySelectionRequest(values=new[]{"target"})),values,c=>c.MercySelection.BeneficiaryIds,"changed");
        Probe("DivineInvocationRequest.TargetIds",new Command(id,actor,0,CommandKind.UseDivineInvocation,
            divineInvocation:new DivineInvocationRequest(values=new[]{"target"})),values,c=>c.DivineInvocation.TargetIds,"changed");
        var points=new[]{new SmiteHealingAllocation("target",1)};
        Probe("SmiteHealingRequest.Allocations",new Command(id,actor,0,CommandKind.AllocateMercifulSmiteHealing,
            smiteHealing:new SmiteHealingRequest(points)),points,c=>c.SmiteHealing.Allocations,new SmiteHealingAllocation("other",2));
        Probe("CampfireInitiativeTieRequest.ActorOrder",new Command(id,actor,0,CommandKind.ResolveCampfireInitiativeTie,
            campfireInitiativeTie:new CampfireInitiativeTieRequest(values=CampfireApproachProfile.Party.ToArray())),values,c=>c.CampfireInitiativeTie.ActorOrder,"changed");
        Check(exposed.SetEquals(probes.Keys),"Untested collection surface "+string.Join(",",exposed.Except(probes.Keys)));

        var nested=new Command(id,actor,0,CommandKind.DeclareCampfireOpening,
            campfireOpening:new CampfireOpeningRequest(new Command("intent",actor,0,CommandKind.AttackMeleeWeapon,"target")));
        var opening=CommandHistory.Read(new CommandReceipt{Id=id,Principal="camp.player",Revision=1,Fingerprint=(string)Fingerprint.GetValue(nested)});
        var rebound=opening.CampfireOpening.Rebind(2,"turn");
        Check(rebound.ExpectedRevision==2&&opening.CampfireOpening.Intent.ExpectedRevision==0&&!ReferenceEquals(rebound,opening.CampfireOpening.Intent),"Nested intent changed");

        // Run each consumer on the same detached snapshot and warmed reader.
        var shared=NewReader(s);
        var prior=s.Receipts.Select(row=>Read(shared,row)).ToArray();
        var consumers=typeof(Command).Assembly.GetTypes().Where(t=>t.GetMethod("Validate",BindingFlags.NonPublic|BindingFlags.Static,
            null,new[]{typeof(Snapshot),Reader},null)!=null).Select(t=>t.Name).OrderBy(n=>n,StringComparer.Ordinal).ToArray();
        Check(consumers.Length==11,"Review reader consumers");
        foreach(string name in consumers)
        {
            var validator=typeof(Command).Assembly.GetType("Decennium.Foundation."+name);
            validator.GetMethod("Validate",BindingFlags.NonPublic|BindingFlags.Static,null,new[]{typeof(Snapshot),Reader},null).Invoke(null,new[]{s,shared});
            Check(s.Receipts.Select((row,i)=>ReferenceEquals(Read(shared,row),prior[i])&&prior[i].MatchesReceipt(row)).All(x=>x),"Changed command in "+name);
        }
        Check(codec.Encode(s).SequenceEqual(bytes),"Validator mutated detached save");
        return JsonSerializer.Serialize(new {typeCount=types.Count,privateReadonlyFields=fields,types,probes,syncRoots,
            nestedOpeningRebind="separate command, retained intent unchanged",consumers,receipts=s.Receipts.Length,
            afterEachConsumer="same parsed references and canonical receipt fingerprints",finalSave="byte identical"});
    }
}
'@
$result=[CommandIsolation]::Run([IO.File]::ReadAllBytes($source)) | ConvertFrom-Json
$qualification=Get-Content -LiteralPath (Join-Path $CompiledRun 'results.json') -Raw | ConvertFrom-Json
$guard='\b(SyncRoot|ICollection|IList|Unsafe|unsafe|Reflection|Marshal|GetType|GetField|GetMethod)\b'
$reviewed=foreach ($name in $result.consumers) {
    $relative="com.decennium.foundation/Runtime/Core/$name.cs"
    $file=Join-Path $root $relative
    $hash=Get-Digest $file
    $record=$qualification.sourceHashes | Where-Object { $_.path.Replace('\','/') -ceq $relative }
    if ($hash -cne $record.sha256) { throw "Validator source differs from qualification: $name" }
    if (Select-String -LiteralPath $file -Pattern $guard -CaseSensitive -Quiet) { throw "Review collection handling in $name" }
    [ordered]@{path=$relative;sha256=$hash}
}
[ordered]@{
    status='PASS'
    utc=[DateTime]::UtcNow.ToString('o')
    scope='Headless Core command graph, synthetic parser-only collection probes, and all eleven source134 validators on detached r564. No gameplay admission implied. Checked getter and IList behavior and private validator use only.'
    limitation='ReadOnlyCollection can expose backing arrays via non-generic ICollection.SyncRoot in this runtime. The private reader must remain restricted to read-only consumers. No general deep immutability claim. Direct source term scan is not transitive data flow analysis.'
    excludedDirectSourceTerms=$guard
    validatorSources=$reviewed
    runtime=[Environment]::Version.ToString()
    scriptSha256=Get-Digest $PSCommandPath
    assemblies=@($metadata.assemblies | Where-Object name -in 'Core','Persistence')
    saveSha256=Get-Digest $source
    evidence=$result
} | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $output -Encoding utf8NoBOM
Write-Output $output
Write-Output ("PASS $($result.typeCount) types, $($result.privateReadonlyFields) fields, $($result.consumers.Count) consumers, $($result.receipts) receipts")
