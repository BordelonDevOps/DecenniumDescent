param([Parameter(Mandatory)][string]$AssemblyRoot,[Parameter(Mandatory)][string]$Inputs,[Parameter(Mandatory)][string]$ResultsRoot)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $ResultsRoot){throw 'Use a fresh evidence directory.'}
$null=New-Item -ItemType Directory -Path $ResultsRoot
$empty=Join-Path $ResultsRoot 'empty.jsonl';[IO.File]::WriteAllText([IO.Path]::GetFullPath($empty),'')
. (Join-Path $PSScriptRoot 'Open-ConnectedExpedition.ps1') -AssemblyRoot $AssemblyRoot -InputPath $empty
. (Join-Path $PSScriptRoot 'AdmittedQualificationCommands.ps1')
$t=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]
$field=$t.GetField('simulation',[Reflection.BindingFlags]'NonPublic,Instance')
$codec=[Decennium.Foundation.SnapshotCodec]::new()
$auditType=[Decennium.Foundation.NativeReadInspectionV1].Assembly.GetType('Decennium.Foundation.NativeReadAuditV1',$true)
$begin=$auditType.GetMethod('Begin',[Reflection.BindingFlags]'NonPublic,Static')
$attempts=$auditType.GetMethod('Attempts',[Reflection.BindingFlags]'NonPublic,Instance')
$report=[ordered]@{status='RUNNING';contexts=0;reads=0;failures=@();sourceRun=$AssemblyRoot;inputSha256=(Get-FileHash $Inputs).Hash;
    assemblies=@(Get-ChildItem $AssemblyRoot -Filter '*.dll'|ForEach-Object{@{name=$_.Name;sha256=(Get-FileHash $_.FullName).Hash}});contextsChecked=@()}
try{
    $rows=Get-Content -LiteralPath $Inputs -Raw|ConvertFrom-Json -AsHashtable
    foreach($group in ($rows|Group-Object save)){
        $row=$group.Group[0];$session=New-QualificationSession $row.factory;$session.Restore($row.save)
        $sim=$field.GetValue($session);$state=$sim.Capture();$before=$codec.Encode($state);$report.contexts++
        $scope=$begin.Invoke($null,$null)
        try{
            $responses=[Collections.Generic.List[object]]::new()
            foreach($actor in 'TEST_ONLY.actor','TEST_ONLY.companion'){
                $responses.Add($session.DescribeCommandsV1('Player',$actor,$state.Revision))
                $responses.Add($session.DiscoverCommandsV1('Player',$actor,$state.Revision))
                $responses.Add($session.DescribeChoicesV1('Player',$actor,$state.Revision))
            }
            $responses.Add($session.DescribeSessionCommandsV1($state.Revision))
            $responses.Add($session.DescribeDefenderCommandsV1([Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority(),$state.Revision))
            $responses.Add($session.DescribeDefenderChoicesV1([Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority(),$state.Revision))
            foreach($response in $responses){
                $report.reads++;$json=ConvertTo-Json -Depth 64 -Compress -InputObject (ConvertTo-ConsoleValueV1 $response)
                if($json.Contains('ProjectionUnavailable')){
                    $file=Join-Path $ResultsRoot ('read'+$report.reads+'.json');[IO.File]::WriteAllText([IO.Path]::GetFullPath($file),$json)
                    $report.failures+=@{save=$row.save;factory=$row.factory;output=$file}
                }
            }
            $counts=$attempts.Invoke($scope,$null)
            if(@($counts|Where-Object{$_-ne0}).Count){throw 'Prohibited retained-state read work.'}
        }finally{$scope.Dispose()}
        if(![Linq.Enumerable]::SequenceEqual[byte]($before,$codec.Encode($sim.Capture()))){throw 'Retained-state reads mutated native state.'}
        $report.contextsChecked+=@{path=$row.save;sha256=(Get-FileHash $row.save).Hash;revision=$state.Revision;prohibitedAttempts=$counts}
        $report|ConvertTo-Json -Depth 12|Set-Content (Join-Path $ResultsRoot 'results.json') -Encoding utf8
        Write-Output "Read context $($report.contexts): $($row.factory) r$($state.Revision), cumulative failures $($report.failures.Count)"
    }
    if($report.contexts-eq0-or$report.failures.Count){throw "Retained diagnostic read failures: $($report.failures.Count)"}
    $report.status='PASS'
}catch{$report.status='FAIL';$report.error=$_.Exception.ToString()}
finally{$report|ConvertTo-Json -Depth 12|Set-Content (Join-Path $ResultsRoot 'results.json') -Encoding utf8}
if($report.status-ne'PASS'){throw $report.error}
