param([string]$RepositoryRoot='C:/Users/cbord/Documents/ChatGPT/Decennium Descent/github-delivery')
$ErrorActionPreference='Stop'
$run=Join-Path $RepositoryRoot ('engine/artifacts/campfire-approach/core-compile-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
[IO.Directory]::CreateDirectory($run)|Out-Null
$report=[ordered]@{status='FAIL';scope='Isolated named Core/Persistence C# compilation only';tests='NOT_RUN';labCompilation='NOT_RUN';unity='NOT_RUN';startedUtc=[DateTime]::UtcNow.ToString('o');sources=@();assemblies=@()}
try {
 $groups=@('Core','Persistence');$frozen=@{}
 foreach($group in $groups){
  $folder=Join-Path $RepositoryRoot ('engine/com.decennium.foundation/Runtime/'+$group)
  $dest=Join-Path $run ('inputs/'+$group);[IO.Directory]::CreateDirectory($dest)|Out-Null
  $frozen[$group]=@()
  foreach($file in @(Get-ChildItem -LiteralPath $folder -Filter '*.cs' -File|Sort-Object Name)){
   $target=Join-Path $dest $file.Name;[IO.File]::WriteAllBytes($target,[IO.File]::ReadAllBytes($file.FullName))
   $hash=(Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant()
   $report.sources+=@{path=[IO.Path]::GetRelativePath($RepositoryRoot,$file.FullName).Replace('\','/');frozen=[IO.Path]::GetRelativePath($run,$target).Replace('\','/');bytes=(Get-Item -LiteralPath $target).Length;sha256=$hash}
   $frozen[$group]+=$target
  }
 }
 $report.inputCount=$report.sources.Count
 $report.sources|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $run 'INPUTS.json') -Encoding utf8
 $references=@(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)
 $options=@('/langversion:9.0','/warnaserror','/define:DECENNIUM_TEST_ONLY,HEADLESS_TESTS')
 $tool=Join-Path $RepositoryRoot 'engine/tools/Invoke-NamedCSharp.ps1'
 $report.compiler=@{path=$tool;sha256=(Get-FileHash -LiteralPath $tool -Algorithm SHA256).Hash.ToLowerInvariant();powershell=$PSVersionTable.PSVersion.ToString();runtime=[Runtime.InteropServices.RuntimeInformation]::FrameworkDescription}
 foreach($group in $groups){
  $output=Join-Path $run ('Decennium.Foundation.'+$group+'.dll')
  & $tool -Sources $frozen[$group] -References $references -CompilerOptions $options -OutputAssembly $output
  $report.assemblies+=@{name=$group;path=$output;bytes=(Get-Item -LiteralPath $output).Length;sha256=(Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant();compilation='PASS'}
  $references+=$output
 }
 $report.status='PASS'
}catch{$report.error=$_.ToString()}
finally{$report.finishedUtc=[DateTime]::UtcNow.ToString('o');$report|ConvertTo-Json -Depth 7|Set-Content -LiteralPath (Join-Path $run 'results.json') -Encoding utf8;Write-Output ($report.status+' '+$run+' inputs='+$report.sources.Count+' assemblies='+$report.assemblies.Count)}
if($report.status-ne'PASS'){Write-Output $report.error;exit 1}
