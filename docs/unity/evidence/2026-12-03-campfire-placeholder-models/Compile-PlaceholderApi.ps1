param(
    [string]$SourceRoot='C:/Users/cbord/Documents/ChatGPT/Decennium Descent/campfire-models-c9654d2f/Decennium_Campfire_Placeholders/Assets/DecenniumPlaceholders',
    [string]$UnityData='C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Data',
    [string]$CompilerHelper='C:/Users/cbord/Documents/ChatGPT/Decennium Descent/github-delivery/engine/tools/Invoke-IsolatedCSharp.ps1'
)
$ErrorActionPreference='Stop'
$started=[DateTime]::UtcNow.ToString('o')
$runRoot=Join-Path $PSScriptRoot ('run-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
[void](New-Item -ItemType Directory -Path $runRoot)
function File-Evidence([string]$Path) {
    $file=Get-Item -LiteralPath $Path
    return [ordered]@{path=$file.FullName;bytes=$file.Length;sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}
}
$compiler=Join-Path $UnityData 'DotNetSdkRoslyn/csc.dll'
$hostPath=Join-Path $UnityData 'NetCoreRuntime/dotnet.exe'
$report=[ordered]@{schemaVersion=1;purpose='Isolated C# API compatibility compilation against installed Unity 6000.3.28f1 managed assemblies';
    startedUtc=$started;status='FAIL';harnessExitCode=1;unityEditorImport='NOT RUN';unityEditorCompilation='NOT RUN';
    importerMenu='NOT RUN';playMode='NOT RUN';playerBuild='NOT RUN';generatedAssembliesExecuted=$false;
    projectModified=$false;stagedSourceModified=$false;sourceRoot=$SourceRoot;outputRoot=$runRoot;
    limits=@('Only C# syntax and referenced managed API compatibility are checked.','No Unity project open/import, asset generation, GLB import, menu execution, runtime behavior or platform build is qualified.','No analyzers, generators or supplied scripts are executed; supplied .cs files are compiler inputs only.');
    harness=(File-Evidence $PSCommandPath);helper=(File-Evidence $CompilerHelper);compiler=$null;compilerHost=$null;stages=@()}
try {
    $report.compiler=File-Evidence $compiler
    $report.compilerHost=File-Evidence $hostPath
    $framework=@((Join-Path $UnityData 'NetStandard/ref/2.1.0/netstandard.dll'))+
        @(Get-ChildItem -LiteralPath (Join-Path $UnityData 'NetStandard/compat/2.1.0/shims/netfx') -Filter '*.dll' | ForEach-Object FullName)
    $engine=@(Get-ChildItem -LiteralPath (Join-Path $UnityData 'Managed/UnityEngine') -Filter 'UnityEngine*.dll' | ForEach-Object FullName)
    $editor=@(Get-ChildItem -LiteralPath (Join-Path $UnityData 'Managed/UnityEngine') -Filter 'UnityEditor*.dll' | ForEach-Object FullName)+
        @(Get-ChildItem -LiteralPath (Join-Path $UnityData 'Managed') -Filter 'UnityEditor*.dll' | ForEach-Object FullName)
    $runtimeSources=@(Get-ChildItem -LiteralPath (Join-Path $SourceRoot 'Runtime') -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
    $editorSources=@(Get-ChildItem -LiteralPath (Join-Path $SourceRoot 'Editor') -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
    if($runtimeSources.Count -ne 4 -or $editorSources.Count -ne 1){throw 'Expected exactly four Runtime and one Editor source files.'}
    $runtimeDll=Join-Path $runRoot 'Decennium.Placeholders.Runtime.ApiCheck.dll'
    $plans=@(
        @{name='runtime';sources=$runtimeSources;references=@($framework+$engine | Sort-Object -Unique);output=$runtimeDll;defines='UNITY_6000_3_OR_NEWER,UNITY_STANDALONE_WIN'},
        @{name='editor';sources=$editorSources;references=@($framework+$engine+$editor+$runtimeDll | Sort-Object -Unique);output=(Join-Path $runRoot 'Decennium.Placeholders.Editor.ApiCheck.dll');defines='UNITY_EDITOR,UNITY_EDITOR_WIN,UNITY_6000_3_OR_NEWER,UNITY_STANDALONE_WIN'}
    )
    foreach($plan in $plans) {
        $stage=[ordered]@{name=$plan.name;status='FAIL';compilerExitCode=$null;startedUtc=[DateTime]::UtcNow.ToString('o');
            sourceHashes=@($plan.sources | ForEach-Object {File-Evidence $_});referenceHashes=@($plan.references | ForEach-Object {File-Evidence $_});
            compilerOptions=@('/langversion:9.0','/nostdlib+','/deterministic+','/warn:4',('/define:'+$plan.defines));output=$null;log=$null;responseFile=$null;error=$null}
        try {
            & $CompilerHelper -Sources $plan.sources -References $plan.references -CompilerOptions $stage.compilerOptions -OutputAssembly $plan.output -CompilerPath $compiler -DotNetHost $hostPath
            $stage.compilerExitCode=$LASTEXITCODE
            if($stage.compilerExitCode -ne 0){throw ('Compiler exit '+$stage.compilerExitCode)}
            $stage.output=File-Evidence $plan.output
            $stage.status='PASS'
        } catch {
            $stage.compilerExitCode=$LASTEXITCODE
            $stage.error=$_.Exception.Message
        } finally {
            foreach($pair in @(@{key='log';suffix='.compile.log'},@{key='responseFile';suffix='.rsp'})){
                if(Test-Path -LiteralPath ($plan.output+$pair.suffix)){$stage[$pair.key]=File-Evidence ($plan.output+$pair.suffix)}
            }
            $stage.finishedUtc=[DateTime]::UtcNow.ToString('o')
            $report.stages+=@($stage)
        }
        if($stage.status -ne 'PASS'){throw ($plan.name+' API compilation failed: '+$stage.error)}
    }
    $report.status='PASS';$report.harnessExitCode=0
} catch {$report.error=$_.Exception.Message}
finally {
    $report.finishedUtc=[DateTime]::UtcNow.ToString('o')
    $reportPath=Join-Path $runRoot 'API_COMPILATION_REPORT.json'
    $report | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $reportPath -Encoding utf8
    Write-Output ('API_COMPILATION_REPORT='+$reportPath)
    Write-Output ('STATUS='+$report.status)
    foreach($stage in $report.stages){Write-Output ($stage.name+': '+$stage.status+'; actual compiler exit='+$stage.compilerExitCode);if($stage.error){Write-Output $stage.error}}
}
exit $report.harnessExitCode
