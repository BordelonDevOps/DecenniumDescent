param([Parameter(Mandatory)][string]$Control,[Parameter(Mandatory)][string]$Candidate,[Parameter(Mandatory)][string]$Base,[Parameter(Mandatory)][string]$Opening,[Parameter(Mandatory)][string]$Terminal,[string]$Label="test",[int]$Repeats=4)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
foreach($entry in @('late', 'mid', 'early')){
  $from=if($entry -eq 'late'){609}elseif($entry -eq 'mid'){512}else{0}
  $to=if($entry -eq 'late'){622}elseif($entry -eq 'mid'){518}else{10}
  $initial=if($from){$Opening}else{"$Base/start/start.ddsave"}
  $order=if($entry -eq 'mid'){@('B','A')}else{@('A','B')}
  foreach($letter in $order){
    $build=if($letter -eq 'A'){$Control}else{$Candidate}
    if($letter -eq $order[1]){$initial="$Base/$Label$($order[0])-$entry/start.ddsave"}
    Get-Date -Format o
    pwsh -NoProfile -File "$PSScriptRoot/run.ps1" -Build $build -Initial $initial -Terminal $Terminal -Out "$Base/$Label$letter-$entry" -Start $from -End $to -Repeats $Repeats
    if($LASTEXITCODE){throw "Pass $letter failed."}
  }
  python "$PSScriptRoot/compare.py" "$($Label)A" "$($Label)B" $entry
  if($LASTEXITCODE){throw "Comparison failed."}
}
Get-Date -Format o
