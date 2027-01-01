param([string]$Name='p1',[int]$Repeats=3,[switch]$SkipCompile)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
$base=$PSScriptRoot
$prior="$base/../lagNative"
$k="$base/../strideTests/l3fight"
$control=(Get-ChildItem "$base/../footwork/tests" -Directory -Filter "run-*"|Select-Object -First 1).FullName
$candidate="$base/$Name-dll"
if(!$SkipCompile){
  $dst=(New-Item -ItemType Directory -Path $candidate).FullName
  $refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
  $options=@('/langversion:9.0','/warnaserror','/define:DECENNIUM_TEST_ONLY,HEADLESS_TESTS')
  foreach($part in 'Core','Persistence','LabModel'){
    $lib="Decennium.Foundation.$part.dll"
    $relative=if($part -eq 'LabModel'){'Laboratory/Model'}else{"Runtime/$part"}
    $replace=@(Get-ChildItem "com.decennium.foundation/$relative/*.cs" -File|Where-Object {Test-Path -LiteralPath "$base/$Name/$($_.Name)"})
    if(!$replace){
       Copy-Item -LiteralPath "$control/$lib" -Destination "$dst/$lib"
    }else{
       $files=@(Get-ChildItem "com.decennium.foundation/$relative/*.cs" -File|ForEach-Object {
          $override="$base/$Name/$($_.Name)"
          if(Test-Path -LiteralPath $override){$override}else{$_.FullName}
       })
       & tools/Invoke-NamedCSharp.ps1 -Sources $files -References $refs -CompilerOptions $options -OutputAssembly "$dst/$lib"
    }
    $refs+="$dst/$lib"
  }
}
Get-Date -Format o
foreach($step in @('late','staging')){
 $start=if($step -eq 'late'){518}else{0}
 $end=if($step -eq 'late'){534}else{14}
 $order=if($step -eq 'late'){@('A','B')}else{@('B','A')}
 foreach($arm in $order){
    $dll=if($arm -eq 'A'){$control}else{$candidate}
    pwsh -NoProfile -File "$base/run.ps1" -Build $dll -Initial "$base/diag-$step/start.ddsave" -Terminal "$k/terminal.ddsave" -Out "$base/$Name$arm-$step" -Start $start -End $end -Repeats $Repeats
    if($LASTEXITCODE){throw "Failed $step $arm"}
 }
 python "$base/compare.py" "$($Name)A" "$($Name)B" $step
 if($LASTEXITCODE){throw "Failed comparison $step"}
 Get-Date -Format o
}
foreach($arm in 'A','B'){
   $dll=if($arm -eq 'A'){$control}else{$candidate}
   pwsh -NoProfile -File "$base/codec.ps1" -Build $dll -Out "$base/$Name$arm-codec" -Saves "$k/terminal.ddsave,$k/opening.ddsave" -Repeats 8
   if($LASTEXITCODE){throw "Failed codec $arm"}
   Get-Date -Format o
}

