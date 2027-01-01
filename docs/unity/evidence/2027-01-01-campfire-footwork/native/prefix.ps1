param([Parameter(Mandatory)][string]$Build,[Parameter(Mandatory)][string]$Out)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
foreach($part in 'Core','Persistence','LabModel'){Add-Type -Path "$Build/Decennium.Foundation.$part.dll"}
$root=(New-Item -ItemType Directory -Path $Out).FullName
$policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateInfiltrationPolicy([uint32]1)
[IO.File]::WriteAllBytes("$root/start.ddsave",[Decennium.Foundation.SnapshotCodec]::new().Encode($policy.Initial()))

