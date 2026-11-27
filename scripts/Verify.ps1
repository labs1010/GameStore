param([switch]$Native, [string]$SqlServer='localhost', [string]$MongoUri=$env:GAMESTORE_MONGO_URI)
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
    if ($Native -and !$MongoUri) { throw 'Set GAMESTORE_MONGO_URI.' }
    Invoke-SqlFile 'db/p1/verify.sql'
    Invoke-SqlFile 'db/p2/verify.sql'
    Invoke-MongoFile 'db/p3/verify.js'
    Write-Host 'PASS GameStore'
} finally { Pop-Location }
