$ErrorActionPreference='Stop'
$build='/tmp/int05-verification/knockout/run-20261130T220850617Z-f9f11d8a'
$assemblies=@('Core','Persistence','LabModel','HeadlessTests')|ForEach-Object {Join-Path $build ('Decennium.Foundation.'+$_.ToString()+'.dll')}
foreach($a in $assemblies){Add-Type -Path $a}
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+$assemblies
Add-Type -Path /tmp/int05-unarmed-probe.cs -ReferencedAssemblies $refs -CompilerOptions '/langversion:9.0'
[Int05UnarmedProbe]::Run('/tmp/int05-verification/knockout/unarmed-probe')|Tee-Object /tmp/int05-verification/knockout/unarmed-probe.txt
