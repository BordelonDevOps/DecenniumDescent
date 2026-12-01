param([string]$BuildDirectory,[string]$EvidenceDirectory,[string]$OutputFile)
$ErrorActionPreference='Stop'
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')) { Add-Type -Path (Join-Path $BuildDirectory ('Decennium.Foundation.'+$name+'.dll')) }
$inputReport=Get-Content -Raw (Join-Path $EvidenceDirectory 'focused.json')|ConvertFrom-Json
$results=@(foreach($name in $inputReport.requestedCaseNames){
  $r=[Decennium.Foundation.Tests.FoundationCases]::Run($name,(Join-Path (Split-Path $OutputFile) ('saves/'+$name)))
  Write-Host ($name+': '+$r.Passed)
  $r
})
$report=@{cases=$results;passed=@($results|Where-Object Passed).Count;failed=@($results|Where-Object {-not $_.Passed}).Count;build=$BuildDirectory;assemblies=@(Get-ChildItem $BuildDirectory -Filter '*.dll'|ForEach-Object{@{name=$_.Name;sha256=(Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}})}
$report|ConvertTo-Json -Depth 10|Set-Content $OutputFile
if($report.failed -gt 0){exit 1}
