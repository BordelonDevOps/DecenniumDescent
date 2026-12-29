# PowerShell 7. Start a fresh process per package. No player or Unity launch.
# -Player accepts the player folder, its EXE or its CampfireAmbush_Data/Managed directory.
# -Headless is explicitly for driver checks against a separate Test-Foundation run.
param(
    [Parameter(Mandatory,ParameterSetName='Player')][string]$Player,
    [Parameter(Mandatory,ParameterSetName='Headless')][string]$Headless,
    [ValidateSet('All','Legacy','Rescues','Final')][string]$Scope='All',
    [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Name=('packaged-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
if($PSVersionTable.PSVersion.Major -lt 7){throw 'Use pwsh 7.'}
$out=(New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot $Name)).FullName
$report=[ordered]@{
    status='FAIL';scope=$Scope;mode=$PSCmdlet.ParameterSetName;startedUtc=[DateTime]::UtcNow.ToString('o')
    host=[System.Runtime.InteropServices.RuntimeInformation]::FrameworkDescription
    driverSha256=(Get-FileHash -LiteralPath $PSCommandPath).Hash
    method='CampfireSourceSession fullReplay=true, original bytes compared with Save()'
    playerLaunched=$false
}
try {
    if($Player){
        $root=(Get-Item -LiteralPath $Player).FullName
        if((Split-Path -Leaf $root) -eq 'CampfireAmbush.exe'){$root=Split-Path -Parent $root}
        if((Split-Path -Leaf $root) -eq 'Managed'){$root=Split-Path -Parent (Split-Path -Parent $root)}
        $managed=Join-Path $root 'CampfireAmbush_Data/Managed'
        $report.player=(Split-Path -Leaf $root)
        $report.exeSha256=(Get-FileHash -LiteralPath (Join-Path $root 'CampfireAmbush.exe')).Hash
        $report.unityLaboratorySha256=(Get-FileHash -LiteralPath (Join-Path $managed 'Decennium.Foundation.UnityLaboratory.dll')).Hash
    }else{
        $managed=(Get-Item -LiteralPath $Headless).FullName
        $report.run=(Split-Path -Leaf $managed)
    }
    $refs=@(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)
    $manifest=[ordered]@{}
    $medic=$false
    foreach($part in 'Core','Persistence','LabModel'){
        $file="Decennium.Foundation.$part.dll"
        $dll=(Get-Item -LiteralPath (Join-Path $managed $file)).FullName
        $hash=(Get-FileHash -LiteralPath $dll).Hash
        $assembly=[Reflection.Assembly]::LoadFrom($dll)
        if($assembly.Location -ne $dll -or $assembly.GetName().Name -ne "Decennium.Foundation.$part"){
            throw "Wrong assembly loaded for $file. Use a fresh pwsh process."
        }
        if($part -eq 'Core'){$medic=($null -ne $assembly.GetType('Decennium.Foundation.CampfireMedicProfile'))}
        $manifest[$file]=$hash
        $refs+=$dll
    }
    $manifest|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'dlls.json') -Encoding utf8
    $report.managedSha256=$manifest
    $report.medicSupported=$medic
    if(!$medic -and $Scope -ne 'Legacy'){throw 'These assemblies predate m1. Only -Scope Legacy is supported.'}
    $code=@'
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
public static class PackagedCampfireReplay
{
    static string Sha(byte[] value) => Convert.ToHexString(SHA256.HashData(value));
    static void Check(bool ok, string context) { if(!ok) throw new InvalidDataException(context); }

    static void Replay(StreamWriter log, string root, string group, string profile, uint seed, string stage)
    {
        bool rescue=stage=="rescued";
        string folder=Path.Combine(root,group);
        string name=rescue?"rescued.ddsave":$"seed{seed}.{stage}.ddsave";
        string key=group+"/"+name;
        var bytes=File.ReadAllBytes(Path.Combine(folder,name));
        var before=new SnapshotCodec().Decode(bytes);
        var game=new CampfireSourceSession(seed:seed,saved:bytes,fullReplay:true,ward:true);
        var s=game.Capture();
        var after=game.Save();
        Check(bytes.SequenceEqual(after),key+" strict byte mismatch");
        Check(s.ContentFingerprint==before.ContentFingerprint
            && s.ContentFingerprint.StartsWith("TEST_ONLY.campfire-finish-v1-"+profile+"-",StringComparison.Ordinal)
            && CampfireChantProfile.IsSelected(s) && CampfireChantProfile.Healing(s)
            && CampfireWardProfile.IsSelected(s) && s.SourceWard!=null,key+" profile mismatch");
        var receipts=s.Receipts.OrderBy(x=>x.Revision).ToArray();
        Check(receipts.Length==before.Receipts.Length && receipts.Length==s.Revision
            && receipts.Select((r,i)=>r.Revision==i+1).All(v=>v),key+" receipt count or continuity");
        int checkedRows=0;
        if(!rescue){
            string trace=Path.Combine(folder,"seed"+seed+".tsv");
            Check(File.ReadLines(trace).First()==s.ContentFingerprint,key+" trace profile");
            if(stage=="genesis") Check(s.Revision==0 && s.RandomState==seed,key+" genesis");
            if(stage=="opening") Check(s.Revision==124 && File.ReadLines(trace).Contains(
                $"opening r124 hash {Sha(bytes)} bytes {bytes.Length}"),key+" opening");
            if(stage=="terminal"){
                var map=receipts.ToDictionary(q=>q.Revision);
                foreach(var row in File.ReadLines(trace).Where(t=>Regex.IsMatch(t,@"^\d+\t"))){
                    var f=row.Split('\t');
                    long revision=long.Parse(f[0]);
                    var c=CommandHistory.Read(map[revision]);
                    Check(revision==125+checkedRows && c.Actor==f[2] && c.Kind.ToString()==f[3]
                        && (c.Target??"")==f[4],key+" trace r"+revision);
                    checkedRows++;
                }
                Check(checkedRows>0 && checkedRows==s.Revision-124 && game.BattleOutcome!="In progress",key+" incomplete terminal");
            }
        }
        string uses="",charges="",d4="",hp="",rp="";
#if MEDIC
        Check(CampfireMedicProfile.IsSelected(s)==(profile=="m1"),key+" wrong Medic selection");
        if(profile=="m1"){
            uses=s.SourceTrauma.Length.ToString();
            charges=CampfireMedicProfile.Remaining(s).ToString();
        }
        if(rescue){
            bool auto=group=="KitAuto01";
            var use=s.SourceTrauma.Single();
            var receipt=receipts.Last();
            var command=CommandHistory.Read(receipt);
            var life=s.Lives.Single(l=>l.ActorId=="camp.party.thief");
            var pool=s.ResonancePools.Single(r=>r.ActorId=="camp.party.cleric");
            Check(seed==14 && s.Revision==(auto?183:144) && use.Revision==s.Revision
                && use.CommandId==receipt.Id && command.Kind==CommandKind.UseTraumaResponse
                && command.Actor=="camp.party.cleric" && command.Target==life.ActorId && use.TargetId==life.ActorId
                && use.StableD4==(auto?2:4) && use.ActualGain==1 && charges=="9"
                && life.Hp==1 && !life.Stable && !life.Dead && life.Prone && life.LinkedInjuries.Count==2
                && pool.Current==(auto?1:9),key+" unexpected rescue state");
            d4=use.StableD4.ToString(); hp=life.Hp.ToString(); rp=pool.Current.ToString();
        }
#endif
        log.WriteLine($"{group}\t{name}\t{seed}\t{s.Revision}\t{receipts.Length}\t{s.RandomState}\t{checkedRows}\t{bytes.Length}\t{Sha(bytes)}\t{Sha(after)}\t{before.ContentFingerprint}\t{s.ContentFingerprint}\t{game.BattleOutcome}\t{uses}\t{charges}\t{d4}\t{hp}\t{rp}");
    }

    public static void Run(string root,string output,string scope)
    {
        using var log=new StreamWriter(Path.Combine(output,"strict.tsv")){AutoFlush=true};
        log.WriteLine("Folder\tSave\tSeed\tRevision\tReceipts\tRNG\tRowsChecked\tBytes\tBeforeSha256\tStrictSha256\tSourceProfile\tReplayedProfile\tOutcome\tTraumaUses\tChargesLeft\tRescueD4\tThiefHP\tClericRP");
        if(scope=="All" || scope=="Rescues")
            foreach(string group in new[]{"KitManualCamera","KitAuto01"}) Replay(log,root,group,"m1",14,"rescued");
        foreach(string profile in new[]{"d1","m1"}){
            if(scope!="All" && scope!=(profile=="d1"?"Legacy":"Final")) continue;
            foreach(uint seed in new uint[]{1,2,3,4,9,14,19,816}){
                string group=(profile=="d1"?"../roles/FreshCombat/Sight01/d1-":"FreshCombat/Final/m1-")+seed;
                foreach(string stage in new[]{"genesis","opening","terminal"}) Replay(log,root,group,profile,seed,stage);
            }
        }
    }
}
'@
    if($medic){$code="#define MEDIC"+[Environment]::NewLine+$code}
    Add-Type -TypeDefinition $code -ReferencedAssemblies $refs -CompilerOptions '/langversion:9.0'
    [PackagedCampfireReplay]::Run($PSScriptRoot,$out,$Scope)
    foreach($file in $manifest.Keys){
        if((Get-FileHash -LiteralPath (Join-Path $managed $file)).Hash -ne $manifest[$file]){throw "DLL changed during replay: $file"}
    }
    $rows=@(Import-Csv -LiteralPath (Join-Path $out 'strict.tsv') -Delimiter ([char]9))
    $report.expected=@{All=50;Legacy=24;Final=24;Rescues=2}[$Scope]
    $report.saves=$rows.Count
    $report.receipts=($rows|Measure-Object -Property Receipts -Sum).Sum
    $report.rowsChecked=($rows|Measure-Object -Property RowsChecked -Sum).Sum
    $report.strictSha256=(Get-FileHash -LiteralPath (Join-Path $out 'strict.tsv')).Hash
    if($rows.Count -ne $report.expected){throw 'Incomplete requested save set.'}
    $report.status='PASS'
}catch{
    $report.error=$_.Exception.ToString()
    throw
}finally{
    $report.finishedUtc=[DateTime]::UtcNow.ToString('o')
    $report|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $out 'summary.json') -Encoding utf8
    Write-Host "$($report.status) $Scope $out"
}
