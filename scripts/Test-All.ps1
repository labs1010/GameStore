#requires -Version 7.0
param([ValidateSet('Debug','Release')][string]$Configuration='Debug',[switch]$Live,[string]$Filter)
. "$PSScriptRoot/Common.ps1"
# Live tests opt in explicitly and use test-only databases/broker. No local database is deleted by this wrapper.
Push-Location $Root
$names=@(Get-ChildItem Env: | Where-Object Name -like 'GAMESTORE_*TEST*' | Select-Object -ExpandProperty Name)
$old=@{}
try{
 if(!$Live){foreach($n in $names){$old[$n]=[Environment]::GetEnvironmentVariable($n);Remove-Item "Env:$n"}}
 $testArgs=@('test','Platform.slnx','--no-build','--no-restore','-c',$Configuration,'-m:1','--logger','console;verbosity=normal')
 if($Filter){$testArgs+=@('--filter',$Filter)}
 Invoke-Checked dotnet $testArgs
}finally{foreach($n in $old.Keys){[Environment]::SetEnvironmentVariable($n,$old[$n])};Pop-Location}
