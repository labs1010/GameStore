param([switch]$ExternalCompose,[switch]$DisableCache,[switch]$EnableFaults,[switch]$WaitForRedis,[ValidateSet('grpc','http')][string]$Transport='grpc')
$ErrorActionPreference='Stop'
$env:Lab07__EnableFaults=([string][bool]$EnableFaults).ToLowerInvariant()
$env:Lab07__WaitForRedis=([string][bool]$WaitForRedis).ToLowerInvariant()
try { & "$PSScriptRoot/Start-Lab06.ps1" -ExternalCompose:$ExternalCompose -DisableCache:$DisableCache -Transport $Transport }
finally { Remove-Item Env:Lab07__EnableFaults,Env:Lab07__WaitForRedis -ErrorAction SilentlyContinue }
