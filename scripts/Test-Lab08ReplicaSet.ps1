# Запускати з іншого термінала під час роботи профілю -ReplicaSet.
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
    $old=$env:COMPOSE_FILE
    $env:COMPOSE_FILE=(Join-Path $Root 'compose.yaml')+[IO.Path]::PathSeparator+(Join-Path $Root 'compose.replica.yaml')
    Invoke-Checked docker @('compose','exec','-T','mongo','bash','scripts/mongo-replica-health.sh')
    & "$PSScriptRoot/Test-Lab08Events.ps1"
} finally { $env:COMPOSE_FILE=$old; Pop-Location }
