param([Parameter(Mandatory=$true)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
foreach($name in @('Core','Persistence','LabModel')) {Add-Type -Path (Join-Path $build ('Decennium.Foundation.'+$name+'.dll'))}
# Detached candidate construction is diagnostic only. It is not a committed gameplay witness.
$policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreatePoisonPolicy(1)
$candidate=$policy.Initial()
$command=[Decennium.Foundation.Command]::new('diagnostic.poison.prepare','camp.party.thief',0,[Decennium.Foundation.CommandKind]::BeginPoisonPreparation,[Decennium.Foundation.CampfirePoisonProfile]::SiteId)
$resolution=$policy.Resolve($candidate,$command)
if($null -ne $resolution){throw ('Native resolution failed: '+$resolution)}
$receipt=[Decennium.Foundation.CommandReceipt]::new()
$receipt.Id=$command.Id;$receipt.Revision=1;$receipt.Principal='camp.player'
$flags=[Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::NonPublic
$receipt.Fingerprint=$command.GetType().GetProperty('Fingerprint',$flags).GetValue($command)
$candidate.Revision=1;$candidate.Receipts=[Decennium.Foundation.CommandReceipt[]]@($receipt)
try {
    [Decennium.Foundation.Validation]::Snapshot($candidate)
    $result=[ordered]@{status='SHAPE_PASS';diagnosticOnly=$true;policyValidation=$policy.ValidateState($candidate)}
} catch {
    $result=[ordered]@{status='SHAPE_FAILURE';diagnosticOnly=$true;error=$_.Exception.ToString()}
}
$result | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $build 'preparation-diagnostic.json') -Encoding utf8
$result | ConvertTo-Json -Depth 5
