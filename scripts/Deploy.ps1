param([switch]$Native, [switch]$LegacyCatalog, [string]$SqlServer='localhost', [string]$MongoUri=$env:GAMESTORE_MONGO_URI)
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
    Initialize-Secrets
    if ($Native) {
        if (!$MongoUri) { throw 'Set GAMESTORE_MONGO_URI to the local administrator connection URI.' }
        foreach ($line in Get-Content .env) {
            if ($line -match '^(ORDERS_PASSWORD|CATALOG_PASSWORD|REVIEWS_PASSWORD)=([a-zA-Z0-9]{16,128})$') {
                $name = @{ORDERS_PASSWORD='OrdersPassword';CATALOG_PASSWORD='CatalogPassword';REVIEWS_PASSWORD='REVIEWS_PASSWORD'}[$Matches[1]]
                [Environment]::SetEnvironmentVariable($name,$Matches[2],'Process')
            }
        }
        if (!$env:OrdersPassword -or !$env:CatalogPassword -or !$env:REVIEWS_PASSWORD) { throw 'Invalid .env' }
    } else {
        Invoke-Checked docker @('compose','up','-d','--wait','--wait-timeout','240')
    }
    if ($LegacyCatalog -or $Native) {
        Invoke-SqlFile 'scripts/check-legacy-catalog.sql'
        foreach ($file in 'db/p2/schema.sql','db/p2/seed.sql') { Invoke-SqlFile $file }
    } else {
        . "$PSScriptRoot/Prepare-Lab03.ps1" -SkipDocker
    }
    foreach ($file in 'db/p1/schema.sql','db/p1/procedures.sql','db/p1/seed.sql','scripts/access.sql') { Invoke-SqlFile $file }
    foreach ($file in 'db/p3/collections.js','db/p3/seed.js','scripts/access.js') { Invoke-MongoFile $file }
    Write-Host 'PASS Deploy'
} finally { Pop-Location }
