param([Parameter(Mandatory)][string]$AssemblyRoot,[Parameter(Mandatory)][string]$SavePath,[Parameter(Mandatory)][string]$OutputPath)
$ErrorActionPreference='Stop'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $AssemblyRoot "Decennium.Foundation.$part.dll")}
$type=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]
$flags=[Reflection.BindingFlags]'NonPublic,Static'
$authority=$type.GetField('PlayerGrant',$flags).GetValue($null)
$store=[Decennium.Foundation.FileSaveStore]::new()
$state=$store.Load($SavePath)
$original=$state.Receipts | Where-Object Id -EQ 'public-food'
$c=[Decennium.Foundation.CommandHistory]::Read($original)
$job=$state.Intakes | Where-Object ActorId -EQ $c.Actor | Select-Object -First 1
$missing=$state.Copy();$missing.Intakes=[Decennium.Foundation.IntakeRecord[]]@()
$narrow=[Decennium.Foundation.Authority]::new($authority.Principal,[string[]]@($type::Hero,$type::Companion))
$stop=[Decennium.Foundation.Command]::new('missing-intake-probe',$c.Actor,$state.Revision,[Decennium.Foundation.CommandKind]::InterruptIntake,$job.Id)
$method=$type.GetMethod('ProjectTacticalAssessmentFactsV1',$flags)
$rows=@()
foreach($probe in @(@{name='authorized-fresh-start';s=$state;c=$c;a=$authority;r=$null},@{name='narrow-fresh-start';s=$state;c=$c;a=$narrow;r=$null},@{name='committed-start-missing-job';s=$missing;c=$c;a=$authority;r=$original},@{name='private-intake-present';s=$state;c=$stop;a=$narrow;r=$null},@{name='private-intake-missing';s=$missing;c=$stop;a=$narrow;r=$null})){
 $facts=$method.Invoke($null,[object[]]@($probe.s,$probe.c,$probe.a,$authority,$(if($null -eq $probe.r){$null}else{$probe.r.PSObject.BaseObject}),$false,$false,'',[Decennium.Foundation.Laboratory.ExpeditionDecisionKind]::None,''))
 $rows+=@{name=$probe.name;facts=@($facts | Select-Object Key,@{n='availability';e={$_.Availability.ToString()}})}
}
@{scope='Isolated missing-record/narrowed-grant projection over genuine saved intake; not new public authority, submitted synthetic state or reachable leak proof';saveSha256=(Get-FileHash -LiteralPath $SavePath -Algorithm SHA256).Hash.ToLowerInvariant();rows=$rows;assemblyHashes=@(Get-ChildItem -LiteralPath $AssemblyRoot -Filter '*.dll' | ForEach-Object {@{name=$_.Name;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}})} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $OutputPath -Encoding utf8
$rows | ForEach-Object { "$($_.name): $($_.facts.availability -join ',')" }
