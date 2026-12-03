# Additive Soldier transport. The trusted host supplies the already-created native
# surface and current authority; neither authority nor type names come from JSON.
# Existing INT-05 transport, operation counts and historical envelopes are unchanged.
. (Join-Path $PSScriptRoot 'ConnectedExpeditionV1.ps1')

function Read-SniperShotRequestV1($value) {
    Assert-ConsoleKeysV1 $value @('Id','Actor','ExpectedRevision','Target','TurnId','WeaponId')
    return [Decennium.Foundation.Laboratory.SniperShotRequestV1]::new(
        (Read-ConsoleValueV1 $value.Id ([string])),
        (Read-ConsoleValueV1 $value.Actor ([string])),
        (Read-ConsoleValueV1 $value.ExpectedRevision ([long])),
        (Read-ConsoleValueV1 $value.Target ([string])),
        (Read-ConsoleValueV1 $value.TurnId ([string])),
        (Read-ConsoleValueV1 $value.WeaponId ([string])))
}

function Invoke-SoldierSniperConsoleV1(
    [Decennium.Foundation.Laboratory.SoldierSniperCommandsV1]$surface,
    [Decennium.Foundation.Authority]$authority,
    $request) {
    if ($null -eq $surface) { throw 'An existing Soldier command surface is required.' }
    if ($request -isnot [System.Collections.IDictionary] -or !$request.Contains('Operation')) {
        throw 'An explicit Soldier operation envelope is required.'
    }
    $operation = Read-ConsoleValueV1 $request.Operation ([string])
    if ($operation -ceq 'describe-sniper-v1' -or $operation -ceq 'discover-sniper-v1') {
        Assert-ConsoleKeysV1 $request @('Operation','Actor','ExpectedObservationRevision')
        $actor = Read-ConsoleValueV1 $request.Actor ([string])
        $revision = Read-ConsoleValueV1 $request.ExpectedObservationRevision ([long])
        $response = if ($operation -ceq 'describe-sniper-v1') {
            $surface.Describe($authority, $actor, $revision)
        } else { $surface.Discover($authority, $actor, $revision) }
    } elseif ($operation -ceq 'assess-sniper-v1' -or $operation -ceq 'explain-sniper-v1') {
        Assert-ConsoleKeysV1 $request @('Operation','Request','ExpectedObservationRevision')
        $shot = Read-SniperShotRequestV1 $request.Request
        $revision = Read-ConsoleValueV1 $request.ExpectedObservationRevision ([long])
        $response = if ($operation -ceq 'assess-sniper-v1') {
            $surface.Assess($authority, $shot, $revision)
        } else { $surface.Explain($authority, $shot, $revision) }
    } elseif ($operation -ceq 'execute-sniper-v1') {
        Assert-ConsoleKeysV1 $request @('Operation','Request')
        $shot = Read-SniperShotRequestV1 $request.Request
        $response = $surface.Execute($authority, $shot)
    } else { throw 'Unsupported Soldier operation.' }
    return ,(ConvertTo-ConsoleValueV1 $response)
}
