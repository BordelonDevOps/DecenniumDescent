param([Parameter(Mandatory)][string]$Control,[Parameter(Mandatory)][string]$Candidate,
      [Parameter(Mandatory)][string]$Fixture,[Parameter(Mandatory)][string]$Out,[Parameter(Mandatory)][string]$Older)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass=[Diagnostics.ProcessPriorityClass]::BelowNormal
[Diagnostics.Process]::GetCurrentProcess().ProcessorAffinity=[IntPtr]8
$env:DOTNET_PROCESSOR_COUNT='1'
$dest=(New-Item -ItemType Directory -Path $Out).FullName
$stage=Get-Date -Format o
Write-Output "Starting at $stage"
$pass=[ordered]@{}
pwsh -NoProfile -File "$PSScriptRoot/long.ps1" -Build "$Candidate" -Out "$dest/long" 2>&1 | Tee-Object -FilePath "$dest/long.log"
$pass.extended=$LASTEXITCODE -eq 0
if($pass.extended){
    foreach($name in 'long.ddsave','next.ddsave'){
        $value=(Get-FileHash -LiteralPath "$dest/long/$name").Hash
        $pass[$name]=@{sha256=$value;exact=($value -eq (Get-FileHash -LiteralPath "$Older/$name").Hash)}
    }
}
$pass.longFinished=Get-Date -Format o
pwsh -NoProfile -File "$PSScriptRoot/claims.ps1" -Build "$Candidate" -Out "$dest/claims" 2>&1 | Tee-Object -FilePath "$dest/claims.log"
$pass.claims=$LASTEXITCODE -eq 0
foreach($name in 'control','candidate'){
    $dll=if($name -eq 'control'){$Control}else{$Candidate}
    pwsh -NoProfile -File "$PSScriptRoot/ledger.ps1" -Build "$dll" -Fixture "$Fixture" -Out "$dest/$name" 2>&1 | Tee-Object -FilePath "$dest/$name.log"
    $pass[$name]=$LASTEXITCODE -eq 0
}
if($pass.control -and $pass.candidate){
    $pass.ledgerSha=(Get-FileHash -LiteralPath "$dest/control/ledger.json").Hash
    $pass.equal=$pass.ledgerSha -eq (Get-FileHash -LiteralPath "$dest/candidate/ledger.json").Hash
}
$pass.started=$stage
$pass.finished=Get-Date -Format o
$pass|ConvertTo-Json|Tee-Object -FilePath "$dest/run.json"
if(!$pass.extended -or !$pass.claims -or !$pass.equal -or !$pass['long.ddsave'].exact -or !$pass['next.ddsave'].exact){throw 'Incomplete proof'}
