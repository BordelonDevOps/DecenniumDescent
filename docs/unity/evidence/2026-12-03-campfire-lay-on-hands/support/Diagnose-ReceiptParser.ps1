param([string]$Build='run-20261204T041228256Z-6f497bb9')
$ErrorActionPreference='Stop'
$buildPath=Join-Path $PSScriptRoot $Build
$core=Join-Path $buildPath 'Decennium.Foundation.Core.dll'
Add-Type -Path $core
function New-Defaults([type]$type,[hashtable]$values){
 $ctor=$type.GetConstructors()[0]
 $arguments=@($ctor.GetParameters()|ForEach-Object{if($values.ContainsKey($_.Name)){$values[$_.Name]}else{$_.DefaultValue}})
 $ctor.Invoke([object[]]$arguments)
}
$report=[ordered]@{
 schemaVersion=1;scope='Isolated frozen-Core receipt parser diagnostic. Command DTO and synthetic receipt test only; no gameplay setup, authority acceptance, compile or new qualification.'
 build=$Build;startedUtc=[DateTime]::UtcNow.ToString('o');status='DIAGNOSTIC_FAILED'
 coreSha256=(Get-FileHash -LiteralPath $core -Algorithm SHA256).Hash.ToLowerInvariant();cases=@()
}
foreach($pair in @(@('Heal',1),@('CurePoisoned',5),@('DiseaseSave',5))){
 $mode=[Enum]::Parse([Decennium.Foundation.LayOnHandsMode],$pair[0])
 $choice=[Decennium.Foundation.LayOnHandsRequest]::new($mode,[int]$pair[1])
 $command=New-Defaults ([Decennium.Foundation.Command]) @{id=('diagnostic.hands.'+$pair[0]);actor='camp.party.paladin';revision=[long]0;kind=[Decennium.Foundation.CommandKind]::UseLayOnHands;target='camp.party.cleric';layOnHands=$choice}
 $receipt=[Decennium.Foundation.CommandReceipt]::new()
 $receipt.Principal='diagnostic.principal';$receipt.Id=$command.Id;$receipt.Revision=1
 $receipt.Fingerprint=$command.GetType().GetProperty('Fingerprint',[Reflection.BindingFlags]'Instance,NonPublic').GetValue($command)
 $row=[ordered]@{mode=$pair[0];points=$pair[1];fingerprint=$receipt.Fingerprint;parserResult='UNEXPECTED_PASS'}
 try{[Decennium.Foundation.CommandHistory]::Read($receipt)|Out-Null}catch{$row.parserResult='REJECTED';$row.exception=$_.Exception.GetBaseException().ToString()}
 $report.cases+=@($row)
}
if(@($report.cases|Where-Object {$_.parserResult -eq 'REJECTED' -and $_.exception -match 'Invalid advancement receipt version or choices'}).Count -eq 3){$report.status='REPRODUCED_OLD_ADVANCEMENT_FALLTHROUGH'}
$report.finishedUtc=[DateTime]::UtcNow.ToString('o')
$report|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $buildPath 'LAY_ON_HANDS_RECEIPT_PARSER_DIAGNOSTIC.json') -Encoding utf8
$report|ConvertTo-Json -Depth 8
