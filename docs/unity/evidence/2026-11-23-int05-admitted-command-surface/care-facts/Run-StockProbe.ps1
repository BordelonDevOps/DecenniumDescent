param([Parameter(Mandatory)][string]$AssemblyRoot,[Parameter(Mandatory)][string]$OutputPath)
$ErrorActionPreference='Stop'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $AssemblyRoot "Decennium.Foundation.$part.dll")}
$type=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]
$session=$type::StartWithWoundTreatment()
$flags=[Reflection.BindingFlags]'NonPublic,Instance'
$state=$type.GetField('simulation',$flags).GetValue($session).Capture()
$hero=$type::Hero;$patient=$type::Companion
$authority=[Decennium.Foundation.Authority]::new('TEST_ONLY.host',[string[]]@($hero,$patient))
$c=[Decennium.Foundation.Command]::new('care.fresh.stock.probe',$hero,$state.Revision,[Decennium.Foundation.CommandKind]::StartWoundTreatment,$patient)
$method=$type.GetMethod('ProjectTacticalAssessmentFactsV1',[Reflection.BindingFlags]'NonPublic,Static')
$facts=$method.Invoke($null,[object[]]@($state,$c,$authority,$authority,$null,$false,$false,'',[Decennium.Foundation.Laboratory.ExpeditionDecisionKind]::None,''))
$rows=@($facts | Where-Object Key -Like 'care.wound.stock.*' | Select-Object Key,@{n='Availability';e={$_.Availability.ToString()}})
$report=@{scope='Isolated narrowed projection authority over genuine genesis; no submission or saved synthetic state';assemblyRoot=$AssemblyRoot;rows=$rows;assemblyHashes=@(Get-ChildItem -LiteralPath $AssemblyRoot -Filter '*.dll' | ForEach-Object {@{name=$_.Name;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}})}
$report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $OutputPath -Encoding utf8
$rows | Format-Table
