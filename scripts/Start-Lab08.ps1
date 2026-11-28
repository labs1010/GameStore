param([switch]$ExternalCompose,[switch]$ReplicaSet,[switch]$DisableMessaging,[switch]$DisableCache,[ValidateSet('grpc','http')][string]$Transport='grpc')
$ErrorActionPreference='Stop'
$old=$env:Lab08__MessagingEnabled
$oldCompose=$env:COMPOSE_FILE
$oldTransactions=$env:Lab08__RequireMongoTransactions
if($ReplicaSet){
  $ExternalCompose=$true
  $root=Split-Path $PSScriptRoot -Parent
  $env:COMPOSE_FILE=(Join-Path $root "compose.yaml")+[IO.Path]::PathSeparator+(Join-Path $root "compose.replica.yaml")
  $env:Lab08__RequireMongoTransactions="true"
}
$env:Lab08__MessagingEnabled=if($DisableMessaging){'false'}else{'true'}
try { & "$PSScriptRoot/Start-Lab07.ps1" -ExternalCompose:$ExternalCompose -DisableCache:$DisableCache -Transport $Transport }
finally { $env:Lab08__MessagingEnabled=$old; $env:COMPOSE_FILE=$oldCompose; $env:Lab08__RequireMongoTransactions=$oldTransactions }
