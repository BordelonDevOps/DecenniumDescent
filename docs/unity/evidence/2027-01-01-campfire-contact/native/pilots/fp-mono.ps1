param([string]$UnityData='C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Data',[string]$Build12='artifacts/strideTests/P/Library/ScriptAssemblies',[string]$Suite='fp-mono',[string]$Profile='fp',[switch]$SkipCompile,[string]$Schedule='history:ACCA,late:ACCA')
$ErrorActionPreference='Stop'
$proc=[Diagnostics.Process]::GetCurrentProcess()
$proc.PriorityClass='BelowNormal'
if($IsWindows -and [Environment]::ProcessorCount -gt 1){$proc.ProcessorAffinity=[IntPtr]2}
$env:DOTNET_PROCESSOR_COUNT='1'
$base=$PSScriptRoot
$k="$base/../strideTests/l3fight"
$work="$base/$Suite"
$dotnet="$UnityData/NetCoreRuntime/dotnet.exe"
$csc="$UnityData/DotNetSdkRoslyn/csc.dll"
$runner="$UnityData/MonoBleedingEdge/bin/mono.exe"
$p="Decennium.Foundation"
function Compile-Driver([string]$folder,[string]$target,[string[]]$refs,[string[]]$src){
   $output="$folder/$target"
   $kind=if($target.EndsWith('.exe')){"exe"}else{"library"}
   $lines=@('/nostdlib+','/nologo','/optimize+','/langversion:9','/define:DECENNIUM_TEST_ONLY,UNITY_EDITOR',"/target:$kind",('/out:"'+$output+'"'),('/reference:"'+$UnityData+'/NetStandard/ref/2.1.0/netstandard.dll"'))
   foreach($ref in $refs){$lines+='/reference:"'+$folder+'/'+$p+'.'+$ref+'.dll"'}
   foreach($s in $src){$lines+='"'+$s+'"'}
   $lines | Set-Content "$output.rsp" -Encoding utf8
   & $dotnet $csc '/noconfig' "@$output.rsp" > "$output.log"
   if($LASTEXITCODE){Get-Content "$output.log" -First 4;throw "Compile $target failed."}
}
Get-Date -Format o
if(!$SkipCompile){
   foreach($letter in 'A','C'){
      $folder=(New-Item -ItemType Directory -Path "$work/$letter").FullName
      $src=@(Get-ChildItem "com.decennium.foundation/Runtime/Core/*.cs" -File|ForEach-Object{
         $candidate="$base/$Profile/$($_.Name)"
         if($letter -eq 'C' -and (Test-Path -LiteralPath $candidate)){$candidate}else{$_.FullName}
      })
      Compile-Driver $folder "Decennium.Foundation.Core.dll" @() $src
      foreach($part in 'Persistence','LabModel'){
        $lib="$p.$part.dll"
        Copy-Item -LiteralPath "$base/mono/B/$lib" -Destination "$folder/$lib"
      }
      if($letter -eq 'A'){Compile-Driver $folder 'MonoBench.exe' @('Core','Persistence','LabModel') @("$base/MonoBench.cs.txt")}
      else{Copy-Item -LiteralPath "$work/A/MonoBench.exe" -Destination "$folder/MonoBench.exe"}
      Get-Date -Format o
   }
}
foreach($group in $Schedule.Split(',')){
  $task,$order=$group.Split(':')
  $step=if($task -eq 'early'){'staging'}else{'late'}
  $n=if($task -eq 'late'){12}elseif($task -eq 'early'){8}else{7}
  $pass=0
  foreach($char in $order.ToCharArray()){
      $pass++
      $dest="$work/$task-$pass-$char.tsv"
      Get-Date -Format o
      & $runner "$work/$char/MonoBench.exe" "$base/diag-$step/start.ddsave" "$k/terminal.ddsave" $dest $task $n
      if($LASTEXITCODE){throw "Mono $task $char failed."}
  }
}
Get-Date -Format o
