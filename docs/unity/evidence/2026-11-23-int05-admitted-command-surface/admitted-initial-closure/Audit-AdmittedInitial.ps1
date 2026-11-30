param([Parameter(Mandatory)][string]$AssemblyRoot,[Parameter(Mandatory)][string]$OutputPath)
$ErrorActionPreference='Stop'
foreach($part in 'Core','Persistence','LabModel') { Add-Type -Path (Join-Path $AssemblyRoot "Decennium.Foundation.$part.dll") }
$inventoryPath='docs/unity/evidence/2026-11-23-int05-admitted-command-surface/OPERATION_INVENTORY.json'
$inventory=Get-Content -LiteralPath $inventoryPath -Raw | ConvertFrom-Json
$kinds=@($inventory.operations.kind)+@($inventory.operatorKinds)
if($kinds.Count -ne 80 -or @($kinds|Select-Object -Unique).Count -ne 80){throw 'Accepted finite inventory differs.'}
$session=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::StartWithClericCasting(
    [Decennium.Foundation.Laboratory.ClericInitialSelection]::AuthoredExample(),
    [Decennium.Foundation.Laboratory.ClericRepertoireSelection]::AuthoredExample(),
    [Decennium.Foundation.ClericMilestoneDeclaration]::AuthoredExample())
$policy=$session.GetType().GetField('policy',[Reflection.BindingFlags]'Instance,NonPublic').GetValue($session)
$supports=[Decennium.Foundation.ICommandAssessmentFactsPolicyV1].GetMethod('SupportsAssessment')
$rows=@(foreach($name in $kinds){
    $kind=[Enum]::Parse([Decennium.Foundation.CommandKind],$name)
    @{kind=$name;hasNativeAssessmentDispatch=[bool]$supports.Invoke($policy,@($kind))}
})
$extras=@(foreach($kind in [Enum]::GetValues([Decennium.Foundation.CommandKind])){
    if($kinds -notcontains $kind.ToString() -and $supports.Invoke($policy,@($kind))){$kind.ToString()}
})
$report=[ordered]@{
    status=if(@($rows|Where-Object {-not $_.hasNativeAssessmentDispatch}).Count -eq 0){'PASS_DECLARATION_INVENTORY_ONLY'}else{'MISSING_DISPATCH'}
    scope='Exact accepted78 seat candidates plus2 operators, using current compiled SupportsAssessment and an original admitted casting factory. This is dispatch presence only, not operation admissibility, native guard correctness, complete profile/branch coverage, feasibility, public projection or qualification.'
    selectedFactory='StartWithClericCasting(AuthoredExample,AuthoredExample,AuthoredExample)'
    inventory=@{path=$inventoryPath;sha256=(Get-FileHash -LiteralPath $inventoryPath -Algorithm SHA256).Hash.ToLowerInvariant()}
    assemblyHashes=@(Get-ChildItem -LiteralPath $AssemblyRoot -Filter '*.dll' | ForEach-Object {@{name=$_.Name;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}})
    required=$rows
    extraNativeKindsOutsideAcceptedInventory=$extras
    readyIsNotAnAddedRequirement=($kinds -notcontains 'Ready' -and $kinds -notcontains 'RespondReady')
}
$report|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $OutputPath -Encoding utf8
Write-Output ($report.status+': '+$rows.Count+' required kinds; '+$extras.Count+' extra native kinds explicitly outside the accepted inventory.')
if($report.status -ne 'PASS_DECLARATION_INVENTORY_ONLY'){exit 1}
