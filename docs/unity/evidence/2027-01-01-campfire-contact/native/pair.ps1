param(
 [Parameter(Mandatory)][string]$Control,
 [Parameter(Mandatory)][string]$Candidate,
 [Parameter(Mandatory)][string]$Terminal,
 [Parameter(Mandatory)][string]$Opening,
 [Parameter(Mandatory)][string]$Out,
 [string]$RecordedControls='',
 [switch]$UseExisting,
 [switch]$SkipReplay
)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
$env:DOTNET_PROCESSOR_COUNT='1'
$base=$PSScriptRoot
if($UseExisting){$Out=(Resolve-Path -LiteralPath $Out).Path}
else{$Out=(New-Item -ItemType Directory -Path $Out).FullName}
function Invoke-Check([string]$ScriptName,[string[]]$Arguments){
    $exe="$base/$ScriptName"
    if(!(Test-Path -LiteralPath $exe)){$exe="$base/../lagNative/$ScriptName"}
    & pwsh -NoProfile -File $exe @Arguments
    if($LASTEXITCODE){throw "Failed $ScriptName $Arguments"}
}
function Assert-EqualFile([string]$FileA,[string]$FileB){
    if((Get-FileHash -LiteralPath $FileA).Hash -ne (Get-FileHash -LiteralPath $FileB).Hash){throw "Different $FileA and $FileB"}
}
$fixtureHash=(Get-FileHash -LiteralPath $Terminal).Hash
$openingHash=(Get-FileHash -LiteralPath $Opening).Hash
if($fixtureHash -ne '2560E5763F6AF994246E77D792BAD7A6C22FA253F01BF9D3D9646CE759C34896' -or
   $openingHash -ne 'FDA358BF4ADE92B7CDABF65F5ED9A14C0FFBA47F5703DE7835ED1F583DF1CEDB'){throw "Unexpected K2/L3 fixture."}
$manifest=[ordered]@{terminal=$fixtureHash;opening=$openingHash}
foreach($arm in 'A','B'){
    $dll=if($arm -eq 'A'){$Control}else{$Candidate}
    $manifest[$arm]=[ordered]@{}
    foreach($part in 'Core','Persistence','LabModel'){
        $manifest[$arm][$part]=(Get-FileHash -LiteralPath "$dll/Decennium.Foundation.$part.dll").Hash
    }
}
$manifest|ConvertTo-Json -Depth 4|Set-Content -LiteralPath "$Out/assemblies.json"
foreach($probe in 'sight','fingerprints','burden','verify'){
    if($SkipReplay -and $probe -eq 'verify'){continue}
    foreach($arm in 'A','B'){
        if($UseExisting -and (Test-Path -LiteralPath "$Out/$probe-$arm.json")){continue}
        Get-Date -Format o
        $dll=if($arm -eq 'A'){$Control}else{$Candidate}
        Invoke-Check "$probe.ps1" @('-Build',$dll,'-Save',$Terminal,'-Output',"$Out/$probe-$arm.json")
    }
    if($probe -eq 'sight'){
        Assert-EqualFile "$Out/sight-A.json.trace" "$Out/sight-B.json.trace"
        foreach($x in 'A','B'){
            $r=Get-Content -Raw "$Out/sight-$x.json"|ConvertFrom-Json
            $t=$r.times|Where-Object {$_.r -gt 0}
            $m=$t|Measure-Object -Property allocated -Average
            $u=$t|Measure-Object -Property us -Average
            Write-Output "$x $($r.tests) sight controls, mean $($m.Average) bytes, $($u.Average) us."
        }
    }elseif($probe -eq 'burden'){
        $a=Get-Content -Raw "$Out/burden-A.json"|ConvertFrom-Json
        $b=Get-Content -Raw "$Out/burden-B.json"|ConvertFrom-Json
        foreach($k in 'cases','actual','immutable'){
            if(($a.$k|ConvertTo-Json -Depth 12) -cne ($b.$k|ConvertTo-Json -Depth 12)){throw "Burden mismatch $k"}
        }
    }else{
        Assert-EqualFile "$Out/$probe-A.json" "$Out/$probe-B.json"
        if($probe -eq 'fingerprints'){Assert-EqualFile "$Out/$probe-A.json.trace" "$Out/$probe-B.json.trace"}
    }
}
foreach($step in 'late','staging'){
    if($UseExisting -and (Test-Path -LiteralPath "$Out/B-$step/times.tsv")){
        Assert-EqualFile "$Out/A-$step/details.jsonl" "$Out/B-$step/details.jsonl"
        Assert-EqualFile "$Out/A-$step/start.ddsave" "$Out/B-$step/start.ddsave"
        continue
    }
    $first=if($step -eq 'late'){518}else{0}
    $last=if($step -eq 'late'){534}else{14}
    if($RecordedControls){
        $source="$RecordedControls/p1A-$step"
        $initial="$source/start.ddsave"
        $aDir=(New-Item -ItemType Directory -Path "$Out/A-$step").FullName
        foreach($name in 'details.jsonl','start.ddsave','times.tsv'){Copy-Item -LiteralPath "$source/$name" -Destination "$aDir/$name"}
    }else{
        if($step -eq 'staging'){
            Invoke-Check 'prefix.ps1' @('-Build',$Control,'-Out',"$Out/initial")
            $initial="$Out/initial/start.ddsave"
        }else{$initial=$Opening}
        Invoke-Check 'run.ps1' @('-Build',$Control,'-Initial',$initial,'-Terminal',$Terminal,'-Out',"$Out/A-$step",'-Start',$first,'-End',$last,'-Repeats',3)
        $initial="$Out/A-$step/start.ddsave"
    }
    Get-Date -Format o
    Invoke-Check 'run.ps1' @('-Build',$Candidate,'-Initial',$initial,'-Terminal',$Terminal,'-Out',"$Out/B-$step",'-Start',$first,'-End',$last,'-Repeats',3)
    Assert-EqualFile "$Out/A-$step/details.jsonl" "$Out/B-$step/details.jsonl"
    Assert-EqualFile "$Out/A-$step/start.ddsave" "$Out/B-$step/start.ddsave"
}
Copy-Item -LiteralPath "$base/compare.py" -Destination "$Out/compare.py"
python "$Out/compare.py" A B late staging
if($LASTEXITCODE){throw 'Comparison failed.'}
Get-Date -Format o
