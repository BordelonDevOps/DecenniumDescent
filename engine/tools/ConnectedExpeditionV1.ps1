# Versioned console transport only. Native constructors and public session APIs
# own validation, authority, rule execution and disclosure. No type comes from JSON.
$script:ConsolePayloadsV1 = @{
    Command = @('Id','Actor','ExpectedRevision','Kind','Target','X','Y','Inventory','Combat','Advancement','Ranged','OverwatchRider','SuppressionFire','DefensiveFormation','ExpeditionAssignment','HarvestSelection','MiningSelection','ProspectingExposure','RouteMappingWork','IntimidatingPresence','HealingRite','SpellCast','Guidance','SanctuaryResponse','DivineInvocation','Consecrate')
    RuleQuantity = @('Numerator','Denominator')
    InventoryRequest = @('Amount','Destination','Handling')
    CombatRequest = @('TurnId','WeaponId','Stance','Knockout','Choice','PressInstruction','FeatureId')
    RangedRequest = @('TurnId','WeaponId','AmmoLotId','Amount')
    SuppressionFireRequest = @('TurnId','WeaponId','TargetIds')
    DefensiveFormationRequest = @('TurnId','RecipientIds')
    ExpeditionAssignmentRequest = @('Procedure','TargetId','DestinationId','MiningSelection')
    HarvestSelectionRequest = @('ManifestVersionId','CategoryIds','FailureVictimPreference','CriticalRecoveryPreference')
    MiningSelectionRequest = @('DepositVersionId','CategoryIds','Ability','Hurried','FailureVictimPreference','CriticalRecoveryPreference','AssistantId')
    ProspectingExposureRequest = @('ExposureId','CauseId')
    RouteMappingWorkRequest = @('AssistantIds')
    IntimidatingPresenceRequest = @('TargetIds')
    HealingRiteRequest = @('CurePreference')
    SpellCastRequest = @('SpellId','FocusItemId','WillingTarget','ElectFocusedDc')
    GuidanceChoice = @('EffectId')
    SanctuaryResponseRequest = @('Kind','TargetId')
    DivineInvocationRequest = @('TargetIds','CureTargetId','CurePreference')
    ConsecrateRequest = @('X','Y')
}

function Assert-ConsoleKeysV1($value, [string[]]$required, [string[]]$optional = @()) {
    if ($value -isnot [System.Collections.IDictionary]) { throw 'An explicit object is required.' }
    foreach ($key in $required) { if (!$value.Contains($key)) { throw 'Missing explicit field.' } }
    foreach ($key in $value.Keys) { if ($key -cnotin $required -and $key -cnotin $optional) { throw 'Unknown field.' } }
}

function Read-ConsoleValueV1($value, [type]$type) {
    if ($null -eq $value) {
        if ($type.IsValueType) { throw 'A value is required.' }
        return $null
    }
    if ($type -eq [string]) {
        if ($value -isnot [string]) { throw 'A string is required.' }
        return $value
    }
    if ($type -eq [bool]) {
        if ($value -isnot [bool]) { throw 'A boolean is required.' }
        return $value
    }
    if ($type -eq [int] -or $type -eq [long]) {
        if ($value -isnot [int] -and $value -isnot [long]) { throw 'An exact integer is required.' }
        return [System.Convert]::ChangeType($value,$type,[Globalization.CultureInfo]::InvariantCulture)
    }
    if ($type.IsEnum) {
        if ($value -isnot [string] -or ![Enum]::IsDefined($type,$value)) { throw 'A named enum value is required.' }
        return [Enum]::Parse($type,$value,$false)
    }
    if ($type.IsArray -or ($type.IsGenericType -and $type.GetGenericTypeDefinition().FullName -ceq 'System.Collections.Generic.IEnumerable`1')) {
        if ($value -isnot [array]) { throw 'An explicit array is required.' }
        $elementType = if ($type.IsArray) { $type.GetElementType() } else { $type.GetGenericArguments()[0] }
        $values = [Array]::CreateInstance($elementType,$value.Length)
        for ($i=0; $i -lt $value.Length; $i++) { $values.SetValue((Read-ConsoleValueV1 $value[$i] $elementType),$i) }
        return ,$values
    }
    if ($type -eq [Decennium.Foundation.CharacterAdvancementRequest]) {
        $forms = @{
            LegacyPair = @('FeatureOne','FeatureTwo')
            Features = @('FeatureIds')
            AsiFeat = @('FeatureIds','AsiAbilityIncreases','FeatId')
            ClericSettlement = @('FeatureIds','InvocationPath','EarnedSpell')
        }
        if ($value -isnot [System.Collections.IDictionary] -or $value.ReceiptForm -cnotin $forms.Keys) { throw 'An advancement receipt form is required.' }
        $fields = $forms[$value.ReceiptForm]
        Assert-ConsoleKeysV1 $value (@('ReceiptForm') + $fields)
        $ctors = @($type.GetConstructors() | Where-Object { $_.GetParameters().Count -eq $fields.Count })
        if ($fields.Count -eq 3) {
            $secondType = if ($value.ReceiptForm -ceq 'AsiFeat') { [Decennium.Foundation.CharacterAbility[]] } else { [string] }
            $ctors = @($ctors | Where-Object { $_.GetParameters()[1].ParameterType -eq $secondType })
        }
    } else {
        if ($type.Namespace -cne 'Decennium.Foundation' -or !$script:ConsolePayloadsV1.ContainsKey($type.Name)) { throw 'Unsupported input type.' }
        $fields = $script:ConsolePayloadsV1[$type.Name]
        Assert-ConsoleKeysV1 $value $fields
        $ctors = @($type.GetConstructors() | Where-Object { $_.GetParameters().Count -eq $fields.Count })
    }
    if ($ctors.Count -ne 1) { throw 'Ambiguous native constructor.' }
    $parameters = $ctors[0].GetParameters()
    $arguments = [object[]]::new($fields.Count)
    for ($i=0; $i -lt $fields.Count; $i++) {
        $arguments[$i] = Read-ConsoleValueV1 $value[$fields[$i]] $parameters[$i].ParameterType
    }
    return $ctors[0].Invoke($arguments)
}

function ConvertTo-ConsoleValueV1($value) {
    if ($null -eq $value) { return $null }
    $type = $value.GetType()
    if ($type.IsEnum) { return $value.ToString() }
    if ($value -is [string] -or $type.IsPrimitive -or $value -is [decimal]) { return $value }
    if ($value -is [System.Collections.IEnumerable]) {
        $items = [Collections.Generic.List[object]]::new()
        foreach ($item in $value) { $items.Add((ConvertTo-ConsoleValueV1 $item)) }
        return ,$items.ToArray()
    }
    $result = [ordered]@{}
    if ($value -is [Decennium.Foundation.CharacterAdvancementRequest]) {
        if ($value.UsesClericSettlementReceipt) { $result.ReceiptForm='ClericSettlement'; $fields=@('FeatureIds','InvocationPath','EarnedSpell') }
        elseif ($value.UsesLegacyPairReceipt) { $result.ReceiptForm='LegacyPair'; $fields=@('FeatureOne','FeatureTwo') }
        elseif ($value.AsiAbilityIncreases.Count -ne 0 -or $value.FeatId -ne '') { $result.ReceiptForm='AsiFeat'; $fields=@('FeatureIds','AsiAbilityIncreases','FeatId') }
        else { $result.ReceiptForm='Features'; $fields=@('FeatureIds') }
    } elseif ($type.Namespace -ceq 'Decennium.Foundation' -and $script:ConsolePayloadsV1.ContainsKey($type.Name)) {
        $fields = $script:ConsolePayloadsV1[$type.Name]
    } else {
        # Only already disclosed public DTO properties are emitted. No private fields,
        # fingerprints, receipt payloads, simulation state or host grants are reflected.
        if ($type.Namespace -cne 'Decennium.Foundation.Laboratory' -and $type.Namespace -cne 'Decennium.Foundation') { throw 'Unsupported output type.' }
        $fields = @($type.GetProperties() | Where-Object { $_.CanRead -and $_.GetIndexParameters().Count -eq 0 } | ForEach-Object Name)
    }
    foreach ($field in $fields) {
        $item = $value.$field
        if ($value -is [Decennium.Foundation.Command] -and $field -ceq 'Consecrate') { $item = $value.GetConsecrateRequest() }
        $result[$field] = ConvertTo-ConsoleValueV1 $item
    }
    return $result
}

function Invoke-ConsoleV1($request) {
    $readOps = @('describe-v1','describe-session-v1','describe-defender-v1','discover-v1','choices-v1','choices-defender-v1')
    $commandOps = @('assess-v1','assess-session-v1','assess-defender-v1','explain-v1','explain-session-v1','explain-defender-v1',
        'submit-v1','submit-session-v1','defender-presence-v1','defender-sanctuary-v1')
    $seatOps = @('describe-v1','discover-v1','choices-v1','assess-v1','explain-v1','submit-v1')
    $required = @('op')
    if ($request.op -cin $seatOps) { $required += 'seat' }
    if ($request.op -cin @('describe-v1','discover-v1','choices-v1')) { $required += 'actor' }
    if ($request.op -cin $readOps -or $request.op.StartsWith('assess-') -or $request.op.StartsWith('explain-')) { $required += 'expectedObservationRevision' }
    if ($request.op -cin $commandOps) { $required += 'command' }
    Assert-ConsoleKeysV1 $request $required
    if ($request.op -cin $seatOps) { $seat = Read-ConsoleValueV1 $request.seat ([Decennium.Foundation.Laboratory.ExpeditionSeat]) }
    if ($required -contains 'actor') { $actor = Read-ConsoleValueV1 $request.actor ([string]) }
    if ($required -contains 'expectedObservationRevision') { $revision = Read-ConsoleValueV1 $request.expectedObservationRevision ([long]) }
    if ($required -contains 'command') { $command = Read-ConsoleValueV1 $request.command ([Decennium.Foundation.Command]) }
    # The local trusted adapter owns this existing grant. JSON cannot create one.
    if ($request.op -cin @('describe-defender-v1','choices-defender-v1','assess-defender-v1','explain-defender-v1','defender-presence-v1','defender-sanctuary-v1')) {
        $grant = [Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority()
    }
    switch -CaseSensitive ($request.op) {
        'describe-v1' { return $session.DescribeCommandsV1($seat,$actor,$revision) }
        'describe-session-v1' { return $session.DescribeSessionCommandsV1($revision) }
        'describe-defender-v1' { return $session.DescribeDefenderCommandsV1($grant,$revision) }
        'discover-v1' { return $session.DiscoverCommandsV1($seat,$actor,$revision) }
        'choices-v1' { return $session.DescribeChoicesV1($seat,$actor,$revision) }
        'choices-defender-v1' { return $session.DescribeDefenderChoicesV1($grant,$revision) }
        'assess-v1' { return $session.AssessCommandV1($seat,$command,$revision) }
        'assess-session-v1' { return $session.AssessSessionCommandV1($command,$revision) }
        'assess-defender-v1' { return $session.AssessDefenderCommandV1($grant,$command,$revision) }
        'explain-v1' { return $session.ExplainResultV1($seat,$command,$revision) }
        'explain-session-v1' { return $session.ExplainSessionResultV1($command,$revision) }
        'explain-defender-v1' { return $session.ExplainDefenderResultV1($grant,$command,$revision) }
        'submit-v1' { return $session.SubmitCommandV1($seat,$command) }
        'submit-session-v1' { return $session.SubmitSessionCommandV1($command) }
        'defender-presence-v1' { return $session.SubmitDefenderIntimidatingPresenceV1($grant,$command) }
        'defender-sanctuary-v1' { return $session.SubmitDefenderSanctuaryV1($grant,$command) }
        'auto-v1' { return $session.AdvanceAutomaticDefenderV1() }
        default { throw 'Unknown versioned operation.' }
    }
}

function Get-ConsoleOutcomeV1($response) {
    $fallback = [ordered]@{ ApiVersion=1; Profile=$response.Profile; TestOnly=$true; Legacy=$response.Legacy;
            Disposition=$response.Disposition; BeforeObservationRevision=$response.BeforeObservationRevision;
            AfterObservationRevision=$response.AfterObservationRevision; CoreExecutionReached=$response.CoreExecutionReached;
            DetailAvailability='ProjectionUnavailable' }
    if ($response -is [Decennium.Foundation.Laboratory.ExpeditionSubmissionV1]) {
        $fallback.NativeResultRevision=$response.NativeResultRevision
        $fallback.MatchingReceiptRevision=$response.MatchingReceiptRevision
        $fallback.NativeClockSuspended=$response.NativeClockSuspended
    } else {
        $fallback.DispatchStatus=$response.DispatchStatus
        $fallback.TerminalCandidate=$response.TerminalCandidate
        $fallback.ExecutedCommand=$response.ExecutedCommand
        $fallback.ExecutedOperationId=$response.ExecutedOperationId
        $fallback.Admissions=$response.Admissions
        $fallback.Submission=$null
        if ($null -ne $response.Submission) { $fallback.Submission=Get-ConsoleOutcomeV1 $response.Submission }
    }
    return $fallback
}

function Write-ConsoleV1($request) {
    $response = Invoke-ConsoleV1 $request
    try {
        ConvertTo-Json -InputObject (ConvertTo-ConsoleValueV1 $response) -Depth 64 -Compress
    } catch {
        # A formatting defect must never turn an actual commit into rejection, or
        # cause another dispatch. Preserve the already captured public outcome.
        if ($response -isnot [Decennium.Foundation.Laboratory.ExpeditionSubmissionV1] -and
            $response -isnot [Decennium.Foundation.Laboratory.ExpeditionAutomaticSubmissionV1]) { throw }
        ConvertTo-Json -InputObject (Get-ConsoleOutcomeV1 $response) -Depth 16 -Compress -EnumsAsStrings
    }
}
