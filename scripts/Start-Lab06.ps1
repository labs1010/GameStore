param([switch]$ExternalCompose,[switch]$DisableCache,[ValidateSet('grpc','http')][string]$Transport='grpc')
$ErrorActionPreference='Stop'
$env:Lab06__CacheEnabled=if($DisableCache){'false'}else{'true'}
$env:Lab06__Transport=$Transport
try { & "$PSScriptRoot/Start-Lab05.ps1" -ExternalCompose:$ExternalCompose }
finally { Remove-Item Env:Lab06__CacheEnabled,Env:Lab06__Transport -ErrorAction SilentlyContinue }
