param([Parameter(Mandatory)][string]$Out,[Parameter(Mandatory)][string]$Scratch)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass=[Diagnostics.ProcessPriorityClass]::BelowNormal
$dst=(New-Item -ItemType Directory -Path $Out).FullName
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
$options=@('/langversion:9.0','/warnaserror','/define:DECENNIUM_TEST_ONLY,HEADLESS_TESTS')
foreach($part in "Core","Persistence","LabModel"){
    $lib="Decennium.Foundation.$part.dll"
    $path=if($part -eq "LabModel"){"Laboratory/Model"}else{"Runtime/$part"}
    $files=@(Get-ChildItem "com.decennium.foundation/$path/*.cs" -File|ForEach-Object{
        $file=$_.FullName
        if($Scratch -and (Test-Path -LiteralPath "$Scratch/$($_.Name)")){$file=(Resolve-Path "$Scratch/$($_.Name)").Path}
        $file
    })
    & tools/Invoke-NamedCSharp.ps1 -Sources $files -References $refs -CompilerOptions $options -OutputAssembly "$dst/$lib"
    $refs+="$dst/$lib"
}
