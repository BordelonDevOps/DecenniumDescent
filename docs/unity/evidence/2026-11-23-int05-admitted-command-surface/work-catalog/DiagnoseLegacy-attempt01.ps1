$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/work-catalog/candidate02/run-20261201T115759288Z-0dada0ae'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$live=$t.GetMethod('NewWorkControlExpedition',$flags).Invoke($null,@());$route=$t.GetMethod('QualityWalkthrough',$flags).Invoke($null,@());$i=0;$mining=$null
foreach($c in $route){if($c.Kind-eq'StartMining'){$mining=$c.MiningSelection};if($i++-ge93){break};$null=$t.GetMethod('CommitVialRoute',$flags).Invoke($null,@($live,$c))}
$actor=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Companion;$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player
$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live));$s=$sim.Capture()
$ctor=[Decennium.Foundation.Command].GetConstructors()[0];$pars=$ctor.GetParameters();$argsNew=[object[]]::new($pars.Length)
for($n=0;$n-lt$pars.Length;$n++){$argsNew[$n]=$pars[$n].DefaultValue;switch($pars[$n].Name){'id'{$argsNew[$n]='diagnose.legacy'} 'actor'{$argsNew[$n]=$actor} 'expectedRevision'{$argsNew[$n]=$s.Revision} 'kind'{$argsNew[$n]=[Decennium.Foundation.CommandKind]::StartFormulaResearch} 'target'{$argsNew[$n]='research.guild-notes'} 'miningSelection'{$argsNew[$n]=$mining}}}
$c=$ctor.Invoke($argsNew)
$grant=$live.GetType().GetMethod('SeatCommandGrant',[Reflection.BindingFlags]'Static,NonPublic,Instance').Invoke($live,@($s,$seat,$c))
$assessment=$live.AssessCommandV1($seat,$c,$s.Revision)
$native=$sim.Execute($grant,$c)
@{initial=$assessment;actual=$native}|ConvertTo-Json -Depth 4|Set-Content 'engine/artifacts/admitted-command-surface/work-catalog/candidate02/legacy-execution-diagnostic.json'
$native|Format-List *
