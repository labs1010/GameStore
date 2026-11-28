param([switch]$ExternalCompose,[switch]$DisableCache,[switch]$EnableFaults,[switch]$WaitForRedis,[switch]$SkipWaitForRedis,[ValidateSet('grpc','http')][string]$Transport='grpc')
$ErrorActionPreference='Stop'
$env:Lab07__EnableFaults=([string][bool]$EnableFaults).ToLowerInvariant()
if($WaitForRedis -and $SkipWaitForRedis){throw "Choose only one Redis startup option"}
$env:Lab07__WaitForRedis=([string](-not $SkipWaitForRedis)).ToLowerInvariant()
try { & "$PSScriptRoot/Start-Lab06.ps1" -ExternalCompose:$ExternalCompose -DisableCache:$DisableCache -Transport $Transport }
finally { Remove-Item Env:Lab07__EnableFaults,Env:Lab07__WaitForRedis -ErrorAction SilentlyContinue }
