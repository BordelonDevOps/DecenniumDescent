$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/player-catalog/candidate01/run-20261201T064619821Z-ad5e83ca'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
public static class CatalogDiagnostics {
 public static List<string> Errors = new List<string>();
 public static void Attach() { AppDomain.CurrentDomain.FirstChanceException += Record; }
 public static void Detach() { AppDomain.CurrentDomain.FirstChanceException -= Record; }
 static void Record(object s, FirstChanceExceptionEventArgs e) { if(e.Exception.StackTrace != null && e.Exception.StackTrace.Contains("Decennium.Foundation")) Errors.Add(e.Exception.ToString()); }
}
"@
$run='engine/artifacts/admitted-command-surface/player-catalog/candidate01/diagnostic'
$null=New-Item -ItemType Directory -Force $run
[CatalogDiagnostics]::Attach()
$result=[Decennium.Foundation.Tests.FoundationCases]::Run('int05_player_catalog_genuine_combat_generated_commands_restore',[IO.Path]::GetFullPath($run))
[CatalogDiagnostics]::Detach()
[CatalogDiagnostics]::Errors | Set-Content (Join-Path $run 'first-chance.txt')
$result | ConvertTo-Json | Set-Content (Join-Path $run 'result.json')
[CatalogDiagnostics]::Errors | Select-Object -Last 5
