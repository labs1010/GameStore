param([switch]$ExternalCompose,[switch]$DisableMessaging,[switch]$DisableCache,[ValidateSet('grpc','http')][string]$Transport='grpc')
$ErrorActionPreference='Stop'
$old=$env:Lab08__MessagingEnabled
$env:Lab08__MessagingEnabled=if($DisableMessaging){'false'}else{'true'}
try { & "$PSScriptRoot/Start-Lab07.ps1" -ExternalCompose:$ExternalCompose -DisableCache:$DisableCache -Transport $Transport }
finally { $env:Lab08__MessagingEnabled=$old }
