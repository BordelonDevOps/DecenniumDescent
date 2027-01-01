# PowerShell 7. Start a fresh process per package. No player or Unity launch.
# -Player accepts the player folder, its EXE or its CampfireAmbush_Data/Managed directory.
# -Scope Prior checks 24 each d1 m1 b1 r1 x1 plus two original rescues and 31 each Team, Flank, Shelter and Rampart saves.
# -Scope All adds 24 Bastion c2 saves plus seven held-opening and stall saves from seed 14.
# -Headless is explicitly for driver checks against a separate Test-Foundation run.
param(
    [Parameter(Mandatory,ParameterSetName='Player')][string]$Player,
    [Parameter(Mandatory,ParameterSetName='Headless')][string]$Headless,
    [ValidateSet('All','Prior','Legacy','Medic','Rescues','Final','Stall')][string]$Scope='All',
    [ValidatePattern('^[a-z][a-z0-9]*$')][string]$Profile='c2',
    [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Set='Unity',
    [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Name=('packaged-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
if($PSVersionTable.PSVersion.Major -lt 7){throw 'Use pwsh 7.'}
$out=(New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot $Name)).FullName
$Scope=@('All','Prior','Legacy','Medic','Rescues','Final','Stall') | Where-Object {$_ -eq $Scope}
$report=[ordered]@{
    status='FAIL';scope=$Scope;mode=$PSCmdlet.ParameterSetName;startedUtc=[DateTime]::UtcNow.ToString('o')
    host=[System.Runtime.InteropServices.RuntimeInformation]::FrameworkDescription
    driverSha256=(Get-FileHash -LiteralPath $PSCommandPath).Hash
    method='CampfireSourceSession fullReplay=true, original bytes compared with Save()'
    playerLaunched=$false
    priorRoot='../medic'
    bulwarkRoot='../bulwark/FreshCombat/Final'
    sentinelRoot='../sentinel/FreshCombat/Corrected'
    shadeRoot="../shade/FreshCombat/Release"
    candidatePath=("../bastion/validation/FreshCombat/$Set/$Profile-<seed>")
    stallPath=("../bastion/validation/FreshCombat/Stall/$Profile-14")
    alternatePath=("../bastion/validation/FreshCombat/Hold/$Profile-14")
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
    $shade=$false
    $team=$false
    $flank=$false
    $shelter=$false
    $bastion=$false
    $rampart=$false
    foreach($part in 'Core','Persistence','LabModel'){
        $file="Decennium.Foundation.$part.dll"
        $dll=(Get-Item -LiteralPath (Join-Path $managed $file)).FullName
        $hash=(Get-FileHash -LiteralPath $dll).Hash
        $assembly=[Reflection.Assembly]::LoadFrom($dll)
        if($assembly.Location -ne $dll -or $assembly.GetName().Name -ne "Decennium.Foundation.$part"){
            throw "Wrong assembly loaded for $file. Use a fresh pwsh process."
        }
        if($part -eq 'Core'){
            $medic=($null -ne $assembly.GetType('Decennium.Foundation.CampfireMedicProfile'))
            $bastion=($null -ne $assembly.GetType('Decennium.Foundation.CampfireBastionProfile'))
            $rampart=($null -ne $assembly.GetType('Decennium.Foundation.CampfireRampartProfile'))
            $shelter=($null -ne $assembly.GetType('Decennium.Foundation.CampfireShelterProfile'))
            $flank=($null -ne $assembly.GetType('Decennium.Foundation.CampfireFlankProfile'))
            $team=($null -ne $assembly.GetType('Decennium.Foundation.CampfireTeamProfile'))
            $shade=($null -ne $assembly.GetType('Decennium.Foundation.CampfireShadeProfile'))
        }
        $manifest[$file]=$hash
        $refs+=$dll
    }
    $manifest|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'dlls.json') -Encoding utf8
    $report.managedSha256=$manifest
    $report.medicSupported=$medic
    $report.shadeSupported=$shade
    $report.teamSupported=$team
    $report.flankSupported=$flank
    $report.shelterSupported=$shelter
    $report.bastionSupported=$bastion
    $report.rampartSupported=$rampart
    if(!$bastion -or !$rampart -or !$shelter -or !$flank -or !$team -or !$shade -or $Profile -cne 'c2'){throw 'Bastion qualification requires c2 and its selector.'}
    if(!$medic -and $Scope -ne 'Legacy'){throw 'These assemblies predate m1. Only -Scope Legacy is supported.'}
    $code=@'
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
public static class PackagedCampfireReplay
{
    public static readonly List<string> History = new List<string>{"Folder\tSave\tHeader\tRevision\tReceipts\tStarts\tSparse\tBytes\tStrictSha256"};
    static string Sha(byte[] value) => Convert.ToHexString(SHA256.HashData(value));
    static void Check(bool ok, string context) { if(!ok) throw new InvalidDataException(context); }

    static void Replay(StreamWriter log, string root, string group, string profile, uint seed, string stage)
    {
        bool rescue=stage=="rescued";
        string folder=Path.Combine(root,group);
        string name=stage=="stalled"?$"stall.{profile}.ddsave":rescue?"rescued.ddsave":$"seed{seed}.{stage}.ddsave";
        string key=group+"/"+name;
        var bytes=File.ReadAllBytes(Path.Combine(folder,name));
        var before=new SnapshotCodec().Decode(bytes);
        var game=new CampfireSourceSession(seed:seed,saved:bytes,fullReplay:true,ward:true);
        var s=game.Capture();
        var after=game.Save();
        var replayOutcome=game.BattleOutcome;
        Check(bytes.SequenceEqual(after),key+" strict byte mismatch");
        var envelope=bytes.Length>=4&&System.Text.Encoding.ASCII.GetString(bytes,0,4)=="DDJ1"?"DDJ1":"Other";
        History.Add($"{group}\t{name}\t{envelope}\t{s.Revision}\t{s.Receipts.Length}\t{s.Encounter?.StartRevisions.Count??0}\t{s.Encounter?.Sparse??false}\t{bytes.Length}\t{Sha(after)}");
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
            var line=File.ReadLines(trace).Single(t=>t.StartsWith("opening r",StringComparison.Ordinal));
            var match=Regex.Match(line,@"^opening r([0-9]+) hash [0-9A-F]{64} bytes [0-9]+$");
            Check(match.Success,key+" missing opening record");
            long opening=long.Parse(match.Groups[1].Value);
            Check(opening==124,key+" opening revision");
            if(stage=="genesis") Check(s.Revision==0 && s.RandomState==seed,key+" genesis");
            if(stage=="opening") Check(s.Revision==opening && File.ReadLines(trace).Contains(
                $"opening r{opening} hash {Sha(bytes)} bytes {bytes.Length}"),key+" opening");
            if(stage=="stalled"){
                const string soldier="camp.party.soldier";
                var who=s.Actors.Single(a=>a.Id==soldier);
                Check(seed==14 && s.Revision==764 && s.RandomState==3796435662u && who.X==9 && who.Y==0 &&
                    s.Lives.Single(a=>a.ActorId==soldier).Hp==1 &&
                    s.RepeatingCrossbows.Single(b=>b.OwnerId==soldier).LoadedBoltLots.Count==0 &&
                    !s.AmmunitionLots.Any(b=>b.OwnerId==soldier && b.AvailableQuantity>0), key+" stall precondition failed");
                string script=Path.Combine(root,"stall-input.tsv");
                Check(Sha(File.ReadAllBytes(script))=="4059958803CD8D5D9C914A32D0EC1D1B1BF333713F422FD65D91100745EB7A7F",key+" incorrect stall script");
                var expected=File.ReadLines(script).Skip(1).ToArray();
                Check(expected.Length==640,key+" incomplete replay");
                for(int i=0;i<640;i++){
                    var f=expected[i].Split('\t');
                    var r=receipts[i+124];
                    Check(r.Revision==long.Parse(f[0]) && r.Principal==f[1] && r.Id==f[2] && r.Fingerprint==f[3],key+" receipt r"+r.Revision);
                }
                var endBytes=File.ReadAllBytes(Path.Combine(folder,"seed14.terminal.ddsave"));
                var logScript=new SnapshotCodec().Decode(endBytes).Receipts.OrderBy(x=>x.Revision).ToArray();
                // The strict constructor above already replayed and byte-checked r0 through r764.
                // Continue via the actual player loader with its normal verified-prefix path.
                game=CampfireSourceSession.LoadPlayerSnapshot(s);
                Check(game.Save().SequenceEqual(bytes),key+" player loader disagreement");
                while(!game.BattleFinished){
                    var state=game.Capture();
                    Check(state.Revision<logScript.Length,key+" extra command");
                    var actor=state.Encounter.CurrentActor;
                    Command cmd=null;
                    if(!CampfireSourceSession.HasAutomaticDecision(state)){
                        if(CampfireSourceSession.HasPendingResponse(state)){
                            foreach(var a in CampfireSourceScenario.Party){
                                var ans=CampfirePartyGuide.CombatAction(state,a,game.Options(a));
                                if(ans!=null && CampfirePartyGuide.Response(ans)){cmd=ans;break;}
                            }
                            Check(cmd!=null,key+" missing response");
                        }else{
                            var opts=game.Options(actor);
                            cmd=CampfirePartyGuide.CombatAction(state,actor,opts)??opts.First(c=>c.Kind==CommandKind.EndRegularTurn);
                        }
                    }
                    if(state.Revision==764) Check(cmd!=null && cmd.Actor==soldier && cmd.Kind!=CommandKind.EndRegularTurn,key+" Soldier still stalls");
                    var outcome=cmd==null?game.StepEnemy():game.SubmitPlayer(cmd);
                    Check(outcome?.Outcome==Outcome.Committed,key+" noncommit");
                    var receipt=game.Capture().Receipts.Last();
                    var expectedReceipt=logScript[(int)state.Revision];
                    Check(receipt.Id==expectedReceipt.Id && receipt.Principal==expectedReceipt.Principal && receipt.Fingerprint==expectedReceipt.Fingerprint,key+" continuation r"+receipt.Revision);
                }
                Check(game.Save().SequenceEqual(endBytes),key+" continuation output mismatch");
            }
            if(stage=="terminal"){
                Check(File.ReadLines(trace).Contains($"terminal r{s.Revision} hash {Sha(bytes)} bytes {bytes.Length}")
                    && File.ReadLines(trace).Last()==$"{game.BattleOutcome} r{s.Revision} round {s.Encounter.Round}",
                    key+" terminal hash, outcome or round");
                var map=receipts.ToDictionary(q=>q.Revision);
                foreach(var row in File.ReadLines(trace).Where(t=>Regex.IsMatch(t,@"^\d+\t"))){
                    var f=row.Split('\t');
                    long revision=long.Parse(f[0]);
                    var c=CommandHistory.Read(map[revision]);
                    Check(revision==opening+1+checkedRows && c.Actor==f[2] && c.Kind.ToString()==f[3]
                        && (c.Target??"")==f[4],key+" trace r"+revision);
                    checkedRows++;
                }
                if(group=="FreshCombat/Hold/"+profile+"-14"){
                    var held=CommandHistory.Read(map[130]);
                    Check(held.Actor=="camp.party.thief" && held.Kind==CommandKind.EndRegularTurn && CommandHistory.Read(map[129]).Kind==CommandKind.AttackMeleeWeapon,key+" no post-strike hold");
                }
                Check(checkedRows>0 && checkedRows==s.Revision-opening && game.BattleOutcome!="In progress",key+" incomplete terminal");
            }
        }
        string uses="",charges="",d4="",hp="",rp="";
#if SHADE
        Check(CampfireBastionProfile.IsSelected(s)==(profile=="c2"),key+" wrong Bastion selection");
        Check(CampfireRampartProfile.IsSelected(s)==(profile=="b2" || profile=="c2"),key+" wrong Rampart selection");
        Check(CampfireShelterProfile.IsSelected(s)==(profile=="a2" || profile=="b2" || profile=="c2"),key+" wrong Shelter selection");
        Check(CampfireFlankProfile.IsSelected(s)==(profile=="z1" || profile=="a2" || profile=="b2" || profile=="c2"),key+" wrong Flank selection");
        Check(CampfireTeamProfile.IsSelected(s)==(profile=="y1" || profile=="z1" || profile=="a2" || profile=="b2" || profile=="c2"),key+" wrong Team selection");
        Check(CampfireShadeProfile.IsSelected(s)==(profile=="x1" || profile=="y1" || profile=="z1" || profile=="a2" || profile=="b2" || profile=="c2"),key+" wrong Shade selection");
        Check(CampfireSentinelProfile.IsSelected(s)==(profile=="r1" || profile=="x1" || profile=="y1" || profile=="z1" || profile=="a2" || profile=="b2" || profile=="c2"),key+" wrong Sentinel selection");
        Check(CampfireBulwarkProfile.IsSelected(s)==(profile=="b1" || profile=="r1" || profile=="x1" || profile=="y1" || profile=="z1" || profile=="a2" || profile=="b2" || profile=="c2"),key+" wrong Bulwark selection");
#endif
#if MEDIC
        Check(CampfireMedicProfile.IsSelected(s)==(profile!="d1"),key+" wrong Medic selection");
        if(profile!="d1"){
            uses=s.SourceTrauma.Length.ToString();
            charges=CampfireMedicProfile.Remaining(s).ToString();
            Check(CampfireMedicProfile.Remaining(s)==10-s.SourceTrauma.Length,key+" charge history");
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
        log.WriteLine($"{group}\t{name}\t{seed}\t{s.Revision}\t{receipts.Length}\t{s.RandomState}\t{checkedRows}\t{bytes.Length}\t{Sha(bytes)}\t{Sha(after)}\t{before.ContentFingerprint}\t{s.ContentFingerprint}\t{replayOutcome}\t{uses}\t{charges}\t{d4}\t{hp}\t{rp}");
    }

    public static void Run(string root,string output,string scope,string profile,string set)
    {
        using var log=new StreamWriter(Path.Combine(output,"strict.tsv")){AutoFlush=true};
        log.WriteLine("Folder\tSave\tSeed\tRevision\tReceipts\tRNG\tRowsChecked\tBytes\tBeforeSha256\tStrictSha256\tSourceProfile\tReplayedProfile\tOutcome\tTraumaUses\tChargesLeft\tRescueD4\tThiefHP\tClericRP");
        string prior=Path.GetFullPath(Path.Combine(root,"../medic"));
        if(scope=="All" || scope=="Prior" || scope=="Rescues")
            foreach(string group in new[]{"KitManualCamera","KitAuto01"}) Replay(log,prior,group,"m1",14,"rescued");
        void Matrix(string source,string prefix,string version){
            foreach(uint seed in new uint[]{1,2,3,4,9,14,19,816}){
                string group=prefix+"/"+version+"-"+seed;
                foreach(string stage in new[]{"genesis","opening","terminal"}) Replay(log,source,group,version,seed,stage);
            }
        }
        if(scope=="All" || scope=="Prior" || scope=="Legacy") Matrix(prior,"../roles/FreshCombat/Sight01","d1");
        if(scope=="All" || scope=="Prior" || scope=="Medic") Matrix(prior,"FreshCombat/Final","m1");
        if(scope=="All" || scope=="Prior") Matrix(Path.GetFullPath(Path.Combine(root,"../bulwark")),"FreshCombat/Final","b1");
        if(scope=="All" || scope=="Prior") Matrix(Path.GetFullPath(Path.Combine(root,"../sentinel")),"FreshCombat/Corrected","r1");
        if(scope=="All" || scope=="Prior") Matrix(Path.GetFullPath(Path.Combine(root,"../shade")),"FreshCombat/Release","x1");
        if(scope=="All" || scope=="Prior"){
            var previous=Path.GetFullPath(Path.Combine(root,"../team/validation"));
            Matrix(previous,"FreshCombat/Unity","y1");
            foreach(string stage in new[]{"genesis","opening","terminal"}) Replay(log,previous,"FreshCombat/Hold/y1-14","y1",14,stage);
            foreach(string stage in new[]{"genesis","opening","stalled","terminal"}) Replay(log,previous,"FreshCombat/Stall/y1-14","y1",14,stage);
        }
        if(scope=="All" || scope=="Prior"){
            var flank=Path.GetFullPath(Path.Combine(root,"../flank/validation"));
            Matrix(flank,"FreshCombat/Unity","z1");
            foreach(string stage in new[]{"genesis","opening","terminal"}) Replay(log,flank,"FreshCombat/Hold/z1-14","z1",14,stage);
            foreach(string stage in new[]{"genesis","opening","stalled","terminal"}) Replay(log,flank,"FreshCombat/Stall/z1-14","z1",14,stage);
        }
        if(scope=="All" || scope=="Prior"){
            var shelter=Path.GetFullPath(Path.Combine(root,"../shelter/validation"));
            Matrix(shelter,"FreshCombat/Unity","a2");
            foreach(string stage in new[]{"genesis","opening","terminal"}) Replay(log,shelter,"FreshCombat/Hold/a2-14","a2",14,stage);
            foreach(string stage in new[]{"genesis","opening","stalled","terminal"}) Replay(log,shelter,"FreshCombat/Stall/a2-14","a2",14,stage);
        }
        if(scope=="All" || scope=="Prior"){
            var rampart=Path.GetFullPath(Path.Combine(root,"../rampart/validation"));
            Matrix(rampart,"FreshCombat/Unity","b2");
            foreach(string stage in new[]{"genesis","opening","terminal"}) Replay(log,rampart,"FreshCombat/Hold/b2-14","b2",14,stage);
            foreach(string stage in new[]{"genesis","opening","stalled","terminal"}) Replay(log,rampart,"FreshCombat/Stall/b2-14","b2",14,stage);
        }
        if(scope=="All" || scope=="Final" || scope=="Stall"){
            var current=Path.GetFullPath(Path.Combine(root,"../bastion/validation"));
            if(scope!="Stall"){
                // The editor sessions run independently. Never open an in-progress save.
                var deadline=DateTime.UtcNow.AddMinutes(45);
                foreach(uint n in new uint[]{1,2,3,4,9,14,19,816}){
                    var seal=Path.Combine(current,"FreshCombat",set,profile+"-"+n,"sealed.json");
                    while(!File.Exists(seal)){
                        if(DateTime.UtcNow>deadline)throw new TimeoutException("Unsealed Unity trial "+n);
                        System.Threading.Thread.Sleep(2500);
                    }
                }
                Matrix(current,"FreshCombat/"+set,profile);
            }
            foreach(string stage in new[]{"genesis","opening","terminal"}) Replay(log,current,"FreshCombat/Hold/c2-14","c2",14,stage);
            foreach(string stage in new[]{"genesis","opening","stalled","terminal"}) Replay(log,current,"FreshCombat/Stall/c2-14","c2",14,stage);
        }
    }
}
'@
    if($medic){$code="#define MEDIC"+[Environment]::NewLine+$code}
    if($shade){$code="#define SHADE"+[Environment]::NewLine+$code}
    Add-Type -TypeDefinition $code -ReferencedAssemblies $refs -CompilerOptions '/langversion:9.0'
    [PackagedCampfireReplay]::Run($PSScriptRoot,$out,$Scope,$Profile,$Set)
    foreach($file in $manifest.Keys){
        if((Get-FileHash -LiteralPath (Join-Path $managed $file)).Hash -ne $manifest[$file]){throw "DLL changed during replay: $file"}
    }
    $rows=@(Import-Csv -LiteralPath (Join-Path $out 'strict.tsv') -Delimiter ([char]9))
    $report.expected=@{All=277;Prior=246;Legacy=24;Medic=24;Final=31;Rescues=2;Stall=7}[$Scope]
    if($Scope -in 'All','Prior'){
        $baseline=Join-Path $PSScriptRoot '../../..' | Join-Path -ChildPath 'docs/unity/evidence/2026-12-30-campfire-rampart/windows/replay/strict.tsv'
        $expectedDigest='E169FE35C54DD69D34A14C37AC44FCA8B8D1437163A09443C916DA3EC968ECDB'
        if($Scope -eq 'All'){
            $baseline=Join-Path $PSScriptRoot '../../../docs/unity/evidence/2026-12-30-campfire-bastion/windows/replay/strict.tsv'
            $expectedDigest='A1D630B5225FC98C244B73DBD38ACC5F21B77057F42DBDCCA4CE3D29BDE1C785'
        }
        $report.referenceSha256=(Get-FileHash -LiteralPath $baseline).Hash
        if($report.referenceSha256 -ne $expectedDigest){throw 'Unexpected prior replay evidence'}
        $prior=[IO.File]::ReadAllBytes($baseline)
        $total=[IO.File]::ReadAllBytes((Join-Path $out 'strict.tsv'))
        if($total.Length -lt $prior.Length -or [Convert]::ToBase64String($prior) -cne [Convert]::ToBase64String($total,0,$prior.Length)){
            throw 'Prior strict replay header and rows must match exactly including line endings.'
        }
        $report.priorBytesMatched=$prior.Length
        $report.priorRowsMatched=$report.expected
    }
    if($Scope -eq 'Final'){
        $path=Join-Path $out 'history.tsv'
        [IO.File]::WriteAllLines($path,[PackagedCampfireReplay]::History)
        $hist=@(Import-Csv -LiteralPath $path -Delimiter ([char]9))
        if($hist.Count -ne 31 -or @($hist|Where-Object Header -ne 'DDJ1').Count -gt 0){throw 'Incorrect journal fixture set'}
        $report.journalCount=$hist.Count
        $report.beyond256Starts=@($hist|Where-Object {[long]$_.Starts -gt 256}).Count
        $report.beyond1024Receipts=@($hist|Where-Object {[long]$_.Receipts -gt 1024}).Count
        $report.historySha256=(Get-FileHash -LiteralPath $path).Hash
    }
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
