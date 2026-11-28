param([switch]$RunTests,[long]$OrderId=0,[ValidateSet('Healthy','Degraded','Unhealthy','Any')][string]$Expected='Any',[string]$ServiceUrl='http://localhost:5082')
$ErrorActionPreference='Stop'
if($RunTests){Push-Location (Join-Path $PSScriptRoot '..');try{foreach($argsList in @(@('--info'),@('tool','restore'),@('restore','Platform.slnx'),@('build','Platform.slnx','--no-restore'),@('test','Platform.slnx','--no-build'))){& dotnet @argsList;if($LASTEXITCODE -ne 0){throw "dotnet failed: $argsList"}}}finally{Pop-Location}}
$live=Invoke-WebRequest "$ServiceUrl/health/live" -UseBasicParsing -TimeoutSec 10
if($live.StatusCode -ne 200){throw 'Liveness failed'}
try{$ready=Invoke-WebRequest "$ServiceUrl/health/ready" -UseBasicParsing -TimeoutSec 10;$code=[int]$ready.StatusCode;$body=$ready.Content|ConvertFrom-Json}
catch{if(!$_.Exception.Response){throw};$code=[int]$_.Exception.Response.StatusCode;$body=$_.ErrorDetails.Message|ConvertFrom-Json}
$body|ConvertTo-Json -Depth 8
if($Expected -ne 'Any' -and $body.status -ne $Expected){throw "Expected $Expected, got $($body.status)"}
if(($body.status -eq 'Unhealthy' -and $code -ne 503) -or ($body.status -ne 'Unhealthy' -and $code -ne 200)){throw 'Wrong readiness HTTP status'}
if($OrderId -gt 0){& "$PSScriptRoot/Verify-Lab06.ps1" -OrderId $OrderId}
