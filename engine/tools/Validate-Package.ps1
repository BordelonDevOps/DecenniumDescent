param([string]$ResultsRoot = (Join-Path $PSScriptRoot '../artifacts'))
$ErrorActionPreference = 'Stop'
$engineRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$packageRoot = Join-Path $engineRoot 'com.decennium.foundation'
$outputDirectory = Join-Path ([IO.Path]::GetFullPath($ResultsRoot)) ('static-' + [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $outputDirectory | Out-Null
$checks = [Collections.Generic.List[object]]::new()
function Check([bool]$condition, [string]$name) {
    $checks.Add(@{ name=$name; passed=$condition })
    if (-not $condition) { throw $name }
}
function Get-ContentManifestDigest($manifest) {
    $operationOrder = @{ PortableInteraction=0; PortableEquipment=1; ClubAttack=2; FormulaResearch=3; FormulaCopy=4; Manufacture=5; UseProducedItem=6; ToolRepair=7 }
    $authorityOrder = @{ CanonicalSource=0; ReviewedAuthoredPlaytest=1; PrototypeFixture=2 }
    $visibilityOrder = @{ Public=0; Internal=1 }
    $accessOrder = @{ VisibleWithoutGrant=0; RequiresExistingKnowledge=1; InternalOnly=2 }
    $valueOrder = @{ Value=0; Unknown=1; Null=2; NotApplicable=3; Unsupported=4 }
    $canonicalEntries = [Collections.Generic.List[string]]::new()
    foreach ($entry in $manifest.entries) {
        $handlers = @($entry.handlers | Sort-Object { [int]$operationOrder[$_.operation] } | ForEach-Object {
            [string]$operationOrder[$_.operation] + '@' + $_.id + '@' + $_.version.ToString([Globalization.CultureInfo]::InvariantCulture)
        }) -join ','
        $operations = @($entry.operations | ForEach-Object { [int]$operationOrder[$_] } | Sort-Object | ForEach-Object { $_.ToString([Globalization.CultureInfo]::InvariantCulture) }) -join ','
        $aliases = [string[]]@($entry.runtimeAliases); [Array]::Sort($aliases,[StringComparer]::Ordinal)
        $authority = [string[]]@($entry.authorityReferences); [Array]::Sort($authority,[StringComparer]::Ordinal)
        $sourceMass = [string]$valueOrder[$entry.sourceMass.state] + ':' + $entry.sourceMass.value
        $operationalMass = [string]$valueOrder[$entry.operationalMass.state] + ':' + $entry.operationalMass.value
        $testOnly = if ([bool]$entry.testOnly) { '1' } else { '0' }
        $fields = @($entry.domain,$entry.semanticId,$entry.sourceRevision,$entry.sourcePath,$entry.sourceBlobId,$entry.jsonPointer,
            ([string]$authorityOrder[$entry.authorityStatus]),([string]$visibilityOrder[$entry.visibility]),([string]$accessOrder[$entry.viewerAccess]),
            $sourceMass,$operationalMass,$handlers,$testOnly,$operations,($aliases -join ','),($authority -join ','))
        $canonicalEntries.Add(($fields -join '|'))
    }
    $canonicalArray = $canonicalEntries.ToArray(); [Array]::Sort($canonicalArray,[StringComparer]::Ordinal)
    $bytes = [Text.Encoding]::UTF8.GetBytes('content-manifest-v1|' + $manifest.schemaVersion + '|' + ($canonicalArray -join "`n"))
    $sha = [Security.Cryptography.SHA256]::Create()
    try { [Convert]::ToHexString($sha.ComputeHash($bytes)).ToLowerInvariant() } finally { $sha.Dispose() }
}
function Test-AuthorityReference([string]$reference, [string]$repositoryRoot) {
    $match = [regex]::Match($reference,'^(?<revision>[^:]+):(?<path>.+)@(?<blob>[0-9a-f]{40})(?:#.*)?$')
    if (-not $match.Success) { return $false }
    $spec = $match.Groups['revision'].Value + ':' + $match.Groups['path'].Value
    $actualLines = @(& git -C $repositoryRoot rev-parse $spec 2>$null)
    $gitExit = $LASTEXITCODE
    if ($gitExit -ne 0 -or $actualLines.Count -ne 1) { return $false }
    return ([string]$actualLines[0]).Trim() -ceq $match.Groups['blob'].Value
}
$report = [ordered]@{status='FAIL';scope='Static package structure only; not Unity import, compilation or release-build validation';checks=$checks}
try {
    $package = Get-Content -Raw -LiteralPath (Join-Path $packageRoot 'package.json') | ConvertFrom-Json
    Check ($package.name -eq 'com.decennium.foundation') 'Package identity parses and matches assembly paths'
    $items = @(Get-ChildItem -LiteralPath $packageRoot -Recurse -Force)
    $assets = @($items | Where-Object { $_.Extension -ne '.meta' })
    Check (@($assets | Where-Object { -not (Test-Path -LiteralPath ($_.FullName + '.meta') -PathType Leaf) }).Count -eq 0) 'Every package asset and subdirectory has metadata'
    $metas = @($items | Where-Object { -not $_.PSIsContainer -and $_.Extension -eq '.meta' })
    $guids = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($meta in $metas) {
        if (-not (Test-Path -LiteralPath $meta.FullName.Substring(0,$meta.FullName.Length-5))) { throw ('Orphan metadata: ' + $meta.FullName) }
        $match = [regex]::Match((Get-Content -Raw -LiteralPath $meta.FullName),'(?m)^guid: ([0-9a-f]{32})\s*$')
        if (-not $match.Success -or -not $guids.Add($match.Groups[1].Value)) { throw ('Invalid or duplicate GUID: ' + $meta.FullName) }
    }
    Check $true 'Metadata has unique valid GUIDs and no orphans'
    $assemblies = @{}
    foreach ($file in @($items | Where-Object Extension -eq '.asmdef')) {
        $definition = Get-Content -Raw -LiteralPath $file.FullName | ConvertFrom-Json
        if ($assemblies.ContainsKey($definition.name)) { throw 'Duplicate assembly name' }
        $assemblies[$definition.name] = $definition
    }
    Check ($assemblies.Count -eq 7) 'Seven distinct assembly definitions parse'
    # Only the Unity presentation and Editor builder may reference these installed
    # packages. Native assemblies must still resolve entirely within this package.
    $externalBoundaries = @{
        'Decennium.Foundation.UnityLaboratory' = @('Unity.InputSystem')
        'Decennium.Foundation.LabBuilder' = @('Unity.RenderPipelines.Core.Runtime','Unity.RenderPipelines.Universal.Runtime')
    }
    $externalPackages = @{
        'Unity.InputSystem' = @{ package='com.unity.inputsystem'; root='com.unity.inputsystem' }
        'Unity.RenderPipelines.Universal.Runtime' = @{ package='com.unity.render-pipelines.universal'; root='com.unity.render-pipelines.universal' }
        'Unity.RenderPipelines.Core.Runtime' = @{ package='com.unity.render-pipelines.core'; root='com.unity.render-pipelines.universal' }
    }
    $projectRoot = Join-Path $engineRoot 'UnityLaboratory'
    $manifestFile = Join-Path $projectRoot 'Packages/manifest.json'
    $lockFile = Join-Path $projectRoot 'Packages/packages-lock.json'
    $projectManifest = Get-Content -Raw -LiteralPath $manifestFile | ConvertFrom-Json
    $projectLock = Get-Content -Raw -LiteralPath $lockFile | ConvertFrom-Json
    $externalEvidence = [Collections.Generic.List[object]]::new()
    $report.externalReferences = $externalEvidence
    foreach ($assembly in $assemblies.Values) {
        foreach ($reference in $assembly.references) {
            if ($assemblies.ContainsKey($reference)) { continue }
            if (-not $externalBoundaries.ContainsKey($assembly.name) -or $externalBoundaries[$assembly.name] -cnotcontains $reference) {
                throw ('Unresolved or forbidden external assembly reference: ' + $assembly.name + ' -> ' + $reference)
            }
            $binding = $externalPackages[$reference]
            $packageName = $binding.package
            $locked = $projectLock.dependencies.$packageName
            $rootPackage = $binding.root
            $rootLock = $projectLock.dependencies.$rootPackage
            if ($null -eq $locked -or $locked.source -notin @('registry','builtin') -or
                [string]$locked.version -notmatch '^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$' -or
                $null -eq $rootLock -or $projectManifest.dependencies.$rootPackage -cne $rootLock.version -or
                ($packageName -cne $rootPackage -and $rootLock.dependencies.$packageName -cne $locked.version)) {
                throw ('External assembly lacks a pinned project dependency: ' + $reference)
            }
            $packageCandidates = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Library/PackageCache') -Directory |
                Where-Object { $_.Name.StartsWith($packageName + '@',[StringComparison]::Ordinal) } | ForEach-Object FullName)
            $embedded = Join-Path $projectRoot ('Packages/' + $packageName)
            if (Test-Path -LiteralPath $embedded -PathType Container) { $packageCandidates += $embedded }
            $matches = @()
            foreach ($candidate in $packageCandidates) {
                $metadataFile = Join-Path $candidate 'package.json'
                if (-not (Test-Path -LiteralPath $metadataFile -PathType Leaf)) { continue }
                $metadata = Get-Content -Raw -LiteralPath $metadataFile | ConvertFrom-Json
                if ($metadata.name -cne $packageName -or $metadata.version -cne $locked.version) { continue }
                foreach ($definitionFile in @(Get-ChildItem -LiteralPath $candidate -Recurse -File -Filter '*.asmdef')) {
                    $definition = Get-Content -Raw -LiteralPath $definitionFile.FullName | ConvertFrom-Json
                    if ($definition.name -ceq $reference) { $matches += @{ file=$definitionFile.FullName; metadata=$metadataFile } }
                }
            }
            if ($matches.Count -ne 1) { throw ('Pinned installed assembly must resolve exactly once: ' + $reference) }
            $externalEvidence.Add(@{ assembly=$assembly.name; reference=$reference; package=$packageName; version=$locked.version;
                dependencyRoot=$rootPackage; source=$locked.source;
                files=@($manifestFile,$lockFile,$matches[0].metadata,$matches[0].file | ForEach-Object {
                    @{ path=[IO.Path]::GetRelativePath($engineRoot,$_); sha256=(Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash.ToLowerInvariant() }
                }) })
        }
    }
    function Visit([string]$name, [string[]]$ancestors) {
        if ($ancestors -contains $name) { throw ('Assembly cycle: ' + $name) }
        foreach ($reference in $assemblies[$name].references) {
            if ($assemblies.ContainsKey($reference)) { Visit $reference ($ancestors + $name) }
        }
    }
    foreach ($name in $assemblies.Keys) { Visit $name @() }
    Check $true 'Assembly references resolve without cycles'
    Check $true 'Explicit Unity boundary references resolve to pinned installed package assemblies; external package graphs are not cycle-audited'
    Check ($assemblies['Decennium.Foundation.Core'].noEngineReferences -and $assemblies['Decennium.Foundation.Core'].references.Count -eq 0 -and
        $assemblies['Decennium.Foundation.Persistence'].noEngineReferences -and
        ($assemblies['Decennium.Foundation.Persistence'].references -join ',') -eq 'Decennium.Foundation.Core') 'Core and persistence enforce engine-free dependency boundaries'
    $pureSources = @(Get-ChildItem -LiteralPath (Join-Path $packageRoot 'Runtime') -Recurse -Filter '*.cs')
    $forbidden = @($pureSources | Select-String -Pattern 'UnityEngine|UnityEditor|DateTime|Stopwatch|System\.Random')
    Check ($forbidden.Count -eq 0) 'Authoritative code has no Unity, wall-clock or System.Random dependency'
    foreach ($name in @('Decennium.Foundation.LabModel','Decennium.Foundation.UnityLaboratory')) {
        $constraints = $assemblies[$name].defineConstraints
        if ($constraints -notcontains 'DECENNIUM_TEST_ONLY' -or $constraints -notcontains 'UNITY_EDITOR || DEVELOPMENT_BUILD') { throw ('Missing laboratory exclusion: ' + $name) }
    }
    foreach ($name in @('Decennium.Foundation.Editor','Decennium.Foundation.LabBuilder','Decennium.Foundation.Tests')) {
        if (($assemblies[$name].includePlatforms -join ',') -ne 'Editor') { throw ('Editor-only assembly escapes: ' + $name) }
    }
    Check $true 'Laboratory assemblies require opt-in and editor/development; editor and test assemblies are editor-only'
    $contentManifestPath = Join-Path $packageRoot 'Laboratory/Content/test-only-content-manifest.json'
    $contentManifest = Get-Content -Raw -LiteralPath $contentManifestPath | ConvertFrom-Json
    $resolverSource = Get-Content -Raw -LiteralPath (Join-Path $packageRoot 'Laboratory/Model/SourceContentResolution.cs')
    $trustedDigest = [regex]::Match($resolverSource,'TrustedDigest = "([0-9a-f]{64})"')
    Check ($trustedDigest.Success -and $contentManifest.manifestDigest -eq $trustedDigest.Groups[1].Value -and
        $contentManifest.schemaVersion -eq 1 -and $contentManifest.entries.Count -le 64) 'Finite source manifest matches trusted build digest'
    Check ((Get-ContentManifestDigest $contentManifest) -eq $contentManifest.manifestDigest) 'Serialized content bindings reproduce their immutable manifest digest'
    Check ($contentManifest.executionScope -eq 'TEST_ONLY' -and -not $contentManifest.releaseApproved -and
        -not $contentManifest.runtimeSelectionEnabled -and $contentManifest.playerKnowledgeGrants.Count -eq 0 -and
        $contentManifest.entries.Where({$_.domain -eq 'crafting-review'}).Count -eq 1 -and
        $contentManifest.entries.Where({$_.domain -eq 'recipe-result' -and $_.semanticId -eq '' -and $_.jsonPointer -eq '/recipes/3/resultItem'}).Count -eq 1) 'Manifest keeps test-only scope, internal visibility, result pointer and knowledge grants separate'
    $repositoryRoot = Split-Path -Parent $engineRoot
    $authorityReferences = @($contentManifest.entries | ForEach-Object { $_.authorityReferences } | Sort-Object -Unique)
    if ($authorityReferences.Count -eq 0) { throw 'Manifest has no pinned authority references' }
    foreach ($reference in $authorityReferences) {
        if (-not (Test-AuthorityReference ([string]$reference) $repositoryRoot)) { throw ('Manifest authority reference mismatch: ' + $reference) }
    }
    $firstReference = [string]$authorityReferences[0]
    $wrongBlob = if ($firstReference -match '@0{40}(?:#|$)') { 'f' * 40 } else { '0' * 40 }
    $mismatchedReference = [regex]::Replace($firstReference,'@[0-9a-f]{40}(?=#|$)','@' + $wrongBlob)
    Check (-not (Test-AuthorityReference $mismatchedReference $repositoryRoot)) 'Authority-reference verification rejects a mismatched pinned Git blob'
    Check $true 'Every authority-reference locator resolves to its pinned Git blob'
    $sourceGroups = @($contentManifest.entries | Group-Object sourceRevision,sourcePath,sourceBlobId)
    foreach ($group in $sourceGroups) {
        $entry = $group.Group[0]
        $actualBlobLines = @(& git -C $repositoryRoot rev-parse ($entry.sourceRevision + ':' + $entry.sourcePath) 2>$null)
        $gitExit = $LASTEXITCODE
        $actualBlob = if ($actualBlobLines.Count -eq 1) { [string]$actualBlobLines[0] } else { '' }
        if ($gitExit -ne 0 -or $actualBlob.Trim() -ne $entry.sourceBlobId) { throw ('Manifest source blob mismatch: ' + $entry.sourcePath) }
    }
    Check ($sourceGroups.Count -ge 4) 'Every source locator resolves to its pinned Git blob'
    $recipe14ManifestPath = Join-Path $packageRoot 'Laboratory/Content/test-only-content-manifest-recipe14.json'
    $recipe14Manifest = Get-Content -Raw -LiteralPath $recipe14ManifestPath | ConvertFrom-Json
    $recipe14TrustedDigest = [regex]::Match($resolverSource,'Recipe14TrustedDigest = "([0-9a-f]{64})"')
    Check ($recipe14TrustedDigest.Success -and $recipe14Manifest.manifestDigest -eq $recipe14TrustedDigest.Groups[1].Value -and
        $recipe14Manifest.schemaVersion -eq 1 -and $recipe14Manifest.entries.Count -le 64) 'Recipe-14 expansion manifest matches its separately trusted build digest'
    Check ((Get-ContentManifestDigest $recipe14Manifest) -eq $recipe14Manifest.manifestDigest) 'Serialized recipe-14 bindings reproduce their immutable manifest digest'
    Check ($recipe14Manifest.executionScope -eq 'TEST_ONLY' -and -not $recipe14Manifest.releaseApproved -and
        -not $recipe14Manifest.runtimeSelectionEnabled -and $recipe14Manifest.playerKnowledgeGrants.Count -eq 0 -and
        $recipe14Manifest.entries.Where({$_.domain -eq 'crafting' -and $_.semanticId -eq 'recipe-14'}).Count -eq 1 -and
        $recipe14Manifest.entries.Where({$_.domain -eq 'crafting-component' -and $_.semanticId -eq 'recipe-14.drop-black_blood_sample'}).Count -eq 1 -and
        $recipe14Manifest.entries.Where({$_.domain -eq 'recipe-result' -and $_.semanticId -eq 'recipe-14' -and $_.jsonPointer -eq '/cards/13/operational'}).Count -eq 1) 'Recipe-14 profile keeps recipe-scoped occurrence identity, output and TEST_ONLY boundaries'
    $recipe14AuthorityReferences = @($recipe14Manifest.entries | ForEach-Object { $_.authorityReferences } | Sort-Object -Unique)
    foreach ($reference in $recipe14AuthorityReferences) {
        if (-not (Test-AuthorityReference ([string]$reference) $repositoryRoot)) { throw ('Recipe-14 authority reference mismatch: ' + $reference) }
    }
    $recipe14SourceGroups = @($recipe14Manifest.entries | Group-Object sourceRevision,sourcePath,sourceBlobId)
    foreach ($group in $recipe14SourceGroups) {
        $entry = $group.Group[0]
        $actualBlobLines = @(& git -C $repositoryRoot rev-parse ($entry.sourceRevision + ':' + $entry.sourcePath) 2>$null)
        $gitExit = $LASTEXITCODE
        $actualBlob = if ($actualBlobLines.Count -eq 1) { [string]$actualBlobLines[0] } else { '' }
        if ($gitExit -ne 0 -or $actualBlob.Trim() -ne $entry.sourceBlobId) { throw ('Recipe-14 source blob mismatch: ' + $entry.sourcePath) }
    }
    Check ($recipe14SourceGroups.Count -ge 5 -and $recipe14AuthorityReferences.Count -gt 0) 'Recipe-14 source and authority references resolve to pinned Git blobs'
    $report.status = 'PASS'
    $report.packageAssets = $assets.Count
    $report.uniqueGuids = $guids.Count
    $report.sourceHashes = @($items | Where-Object { -not $_.PSIsContainer } | ForEach-Object {
        @{ path=[IO.Path]::GetRelativePath($engineRoot,$_.FullName); sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() }
    })
} catch { $report.error = $_.ToString() }
finally {
    $report.finishedUtc = [DateTime]::UtcNow.ToString('o')
    $resultFile = Join-Path $outputDirectory 'results.json'
    $report | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $resultFile -Encoding utf8
    Write-Output ($report.status + ': static package checks; ' + $resultFile)
}
if ($report.status -ne 'PASS') { Write-Error $report.error; exit 1 }
