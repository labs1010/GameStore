param([switch]$RunTests,[switch]$SkipRuntime)
$ErrorActionPreference='Stop'
if($RunTests){Push-Location (Join-Path $PSScriptRoot '..');try{foreach($argsList in @(@('--info'),@('tool','restore'),@('restore','Platform.slnx'),@('build','Platform.slnx','--no-restore'),@('test','Platform.slnx','--no-build'))){& dotnet @argsList;if($LASTEXITCODE -ne 0){throw "dotnet failed: $argsList"}}}finally{Pop-Location}}
if(!$SkipRuntime){foreach($port in 5082,5083,5084){$health=Invoke-RestMethod "http://localhost:$port/health/ready" -TimeoutSec 15;if($health.status -eq 'Unhealthy' -or $health.checks.'RabbitMQ.Client'.status -ne 'Healthy'){throw "Messaging readiness failed on $port"};$health|ConvertTo-Json -Depth 6}}
