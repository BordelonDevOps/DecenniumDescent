$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$replayPath=Join-Path $root 'engine/artifacts/campfire-fresh-fight/run-20261213/replay-20261213T143626379Z/REPLAY_RESULT.json'
$replay=Get-Content -LiteralPath $replayPath -Raw | ConvertFrom-Json
$bindings=@($replay.bindings.assemblies | Where-Object { $_.path -match 'Core.dll$|Persistence.dll$' })
foreach($binding in $bindings){if((Get-FileHash -LiteralPath $binding.path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $binding.sha256){throw 'Replay DLL changed'};[void][System.Reflection.Assembly]::LoadFrom($binding.path)}
$inputPath=$replay.latestCheckpoint
$bytes=[System.IO.File]::ReadAllBytes($inputPath)
$codec=New-Object Decennium.Foundation.SnapshotCodec
$s=$codec.Decode($bytes)
$encoded=$codec.Encode($s)
$sha=[System.Security.Cryptography.SHA256]::Create()
function Digest([byte[]]$b){([BitConverter]::ToString($sha.ComputeHash($b))).Replace('-','').ToLowerInvariant()}
$wanted=@(129,159,186,213,235)
$rows=@($s.RangedAttacks | Where-Object { $wanted -contains $_.Revision } | Sort-Object Revision | ForEach-Object {
    $attack=$_;$receipt=@($s.Receipts | Where-Object Revision -EQ $attack.Revision)[0];$command=[Decennium.Foundation.CommandHistory]::Read($receipt)
    [ordered]@{revision=$attack.Revision;commandId=$command.Id;commandKind=$command.Kind.ToString();actor=$command.Actor;target=$command.Target;attackId=$attack.Id;weapon=$attack.WeaponId;ammunitionLot=$attack.AmmunitionLotId;turn=$attack.TurnOrdinal;attack=$attack.Attack;damage=$attack.Damage;receiptFingerprint=$receipt.Fingerprint}
})
if($rows.Count -ne 5){throw 'Missing requested attack'}
if((Digest $bytes) -ne (Digest $encoded)){throw 'Codec roundtrip mismatch'}
$report=[ordered]@{status='PASS';scope='Read-only decode of actual final retained source133 live-run snapshot against the exact replay-bound Core/Persistence DLLs. No Simulation replay, gameplay commands, live Editor, snapshot installation or save-slot writes.';inputPath=$inputPath;inputSHA256=(Digest $bytes);encodedSHA256=(Digest $encoded);revision=$s.Revision;randomState=$s.RandomState;bindings=$bindings;rows=$rows;scriptSHA256=(Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant()}
$out=Join-Path $PSScriptRoot 'SOLDIER_ATTACK_RECORDS.json'
$report | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath $out -Encoding utf8
$rows | ForEach-Object { '{0}: {1} {2} => hit={3}, critical={4}, damage={5}, afterDefense={6}, dice={7}' -f $_.revision,$_.commandId,$_.commandKind,$_.attack.Hit,$_.attack.Critical,$_.damage.Total,$_.damage.AfterDefense,($_.damage.Dice -join ',') }
'PASS | '+$out