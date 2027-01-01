param([string]$UnityData='C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Data',[string]$Build12='artifacts/strideTests/P/Library/ScriptAssemblies',[string]$Suite='mono',[string]$Profile='p1',[switch]$SkipCompile,[string]$Schedule='codec:ACCA,equipment:ABBA,late:ABDC,early:DCBA')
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
   foreach($letter in 'A','B','C','D'){
      $folder=(New-Item -ItemType Directory -Path "$work/$letter").FullName
      foreach($part in 'Core','Persistence','LabModel'){
         $lib="$p.$part.dll"
         if($part -eq 'Core'){Copy-Item -LiteralPath "$Build12/$lib" -Destination "$folder/$lib";continue}
         $selected=if($part -eq 'LabModel'){$letter -in @('B','D')}else{$letter -in @('C','D')}
         $prior=if($selected){if($part -eq 'LabModel'){'B'}else{'C'}}else{'A'}
         if($prior -ne $letter){Copy-Item -LiteralPath "$work/$prior/$lib" -Destination "$folder/$lib";continue}
         $relative=if($part -eq 'LabModel'){'Laboratory/Model'}else{'Runtime/Persistence'}
         $src=@(Get-ChildItem "com.decennium.foundation/$relative/*.cs" -File|ForEach-Object{
            $candidate="$base/$Profile/$($_.Name)"
            if($selected -and (Test-Path -LiteralPath $candidate)){$candidate}else{$_.FullName}
         })
         $refs=if($part -eq 'LabModel'){@('Core','Persistence')}else{@('Core')}
         Compile-Driver $folder $lib $refs $src
         Get-Date -Format o
      }
      if($letter -eq 'A'){Compile-Driver $folder 'MonoBench.exe' @('Core','Persistence','LabModel') @("$base/MonoBench.cs.txt")}
      else{Copy-Item -LiteralPath "$work/A/MonoBench.exe" -Destination "$folder/MonoBench.exe"}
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
