param([Parameter(Mandatory)][string]$CompiledRun,[string]$Name='replay04',[switch]$Candidate)
$ErrorActionPreference='Stop'
$dir=(New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot $Name)).FullName
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
$manifest=[ordered]@{}
foreach($part in 'Core','Persistence','LabModel'){
 $dll=Join-Path (Resolve-Path -LiteralPath $CompiledRun) "Decennium.Foundation.$part.dll"
 Add-Type -Path $dll
 $refs+=$dll
 $manifest[$part]=(Get-FileHash -LiteralPath $dll).Hash
}
$manifest|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $dir 'dlls.json')
$code=@'
using System;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using System.Security.Cryptography;
public static class FinalWardReplay {
    public static void Run(string root,string output,string[] dirs){
        using var log=new StreamWriter(Path.Combine(output,"strict.tsv")){AutoFlush=true};
        log.WriteLine("Folder\tSave\tSeed\tRevision\tChant\tHealing\tRNG\tRowsChecked\tBeforeSha256\tStrictSha256\tWard\tSourceProfile\tReplayedProfile\tOutcome");
        foreach(var folder in dirs){
            if(folder.Contains("/Sight01/")){var t=DateTime.UtcNow; while(!File.Exists(Path.Combine(root,folder,"sealed.json"))){if((DateTime.UtcNow-t).TotalMinutes>20)throw new TimeoutException(folder);System.Threading.Thread.Sleep(3500);}} string expected = folder=="../chant/control01"?"k1":folder.Contains("d1-")?"d1":"k2";
            var saves=Directory.EnumerateFiles(Path.Combine(root,folder),"*.ddsave").OrderBy(p=>p).ToArray();
            if(saves.Length < 1 || (folder!="../chant/exercise01" && saves.Count(p=>p.EndsWith(".terminal.ddsave"))!=1))
                throw new Exception("Missing saves "+folder);
            foreach(var path in saves){
                var name=Path.GetFileName(path);
                var seed=uint.Parse(Regex.Match(name,@"^(?:seed|challenge-)(\d+)").Groups[1].Value);
                var bytes=File.ReadAllBytes(path);
                var before=new SnapshotCodec().Decode(bytes);
                var game=new CampfireSourceSession(seed:seed,saved:bytes,fullReplay:true,ward:true);
                var s=game.Capture();
                var outBytes=game.Save();
                if(!bytes.SequenceEqual(outBytes))throw new Exception(name+" replay mismatch");
                bool ward=CampfireWardProfile.IsSelected(s);
                if (s.ContentFingerprint!=before.ContentFingerprint ||
                    !s.ContentFingerprint.StartsWith("TEST_ONLY.campfire-finish-v1-"+expected+"-",StringComparison.Ordinal)
                    || !CampfireChantProfile.IsSelected(s) || CampfireChantProfile.Healing(s)!=(expected!="k1")
                    || ward!=(expected=="d1") || (s.SourceWard!=null)!=ward)
                    throw new Exception("Wrong profile "+folder+"/"+name);
                int n=0;
                if(name.EndsWith(".terminal.ddsave")){
                    var map=s.Receipts.ToDictionary(q=>q.Revision);
                    int skipped=folder.StartsWith("../chant/")?127:124;
                    var trace=Path.Combine(root,folder,"seed"+seed+".tsv");
                    if(File.ReadLines(trace).First()!=s.ContentFingerprint)throw new Exception("Trace profile mismatch "+name);
                    var lines=File.ReadLines(trace).Where(line=>Regex.IsMatch(line,@"^\d+\t"));
                    foreach(string row in lines){
                        var f=row.Split('\t');
                        var c=CommandHistory.Read(map[long.Parse(f[0])]);
                        if(long.Parse(f[0])!=skipped+n+1 || c.Actor!=f[2]||c.Kind.ToString()!=f[3]||(c.Target??"")!=f[4])
                            throw new Exception("Trace mismatch "+name+" r"+f[0]);
                        n++;
                    }
                    if(n!=s.Revision-skipped)throw new Exception("Incomplete trace "+name);
                }
                log.WriteLine($"{folder}\t{name}\t{seed}\t{s.Revision}\t{CampfireChantProfile.IsSelected(s)}\t{CampfireChantProfile.Healing(s)}\t{s.RandomState}\t{n}\t{Convert.ToHexString(SHA256.HashData(bytes))}\t{Convert.ToHexString(SHA256.HashData(outBytes))}\t{ward}\t{before.ContentFingerprint}\t{s.ContentFingerprint}\t{game.BattleOutcome}");
            }
        }
    }
}
'@
Add-Type -TypeDefinition $code -ReferencedAssemblies $refs -CompilerOptions '/langversion:9.0'
$groups=foreach($seed in 1,9,19,14,816,2,3,4){
   "FreshCombat/Corrected/d1-$seed"
   "FreshCombat/Sight01/d1-$seed"
}
[FinalWardReplay]::Run($PSScriptRoot,$dir,[string[]]$groups)
Get-Content -LiteralPath (Join-Path $dir 'strict.tsv') -Tail 1
