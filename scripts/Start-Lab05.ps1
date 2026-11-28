param([switch]$ExternalCompose)
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
    Invoke-Checked dotnet @('--info')
    Invoke-Checked docker @('info','--format','{{.ServerVersion}}')
    Initialize-Secrets
    $keys = ConvertFrom-StringData (Get-Content .env -Raw)
    foreach ($name in 'MSSQL_SA_PASSWORD','MONGO_ROOT_PASSWORD','ORDERS_PASSWORD','CATALOG_PASSWORD','REVIEWS_PASSWORD') {
        if ($keys[$name] -notmatch '^[a-zA-Z0-9]{16,128}$') { throw "Invalid $name in .env" }
    }
    $oldAspire = @(docker ps --filter 'volume=gamestore-lab02-sql' --format '{{.Names}}')
    if ($oldAspire.Count -gt 0) { throw 'Stop the prior Lab02–04 AppHost before using Lab05.' }
    if ($ExternalCompose) {
        # Existing Lab01–04 databases; no Aspire-owned database containers.
        $running = @(docker ps --filter 'volume=gamestore-lab05-sql' --format '{{.Names}}') + @(docker ps --filter 'volume=gamestore-lab05-mongo' --format '{{.Names}}')
        if ($running.Count -gt 0) { throw 'Stop Lab05 AppHost before using Compose.' }
        . "$PSScriptRoot/Prepare-Lab02.ps1" -Existing
        . "$PSScriptRoot/Prepare-Lab03.ps1" -SkipDocker
        . "$PSScriptRoot/Prepare-Lab04.ps1"
        $env:ConnectionStrings__ReviewsDb = $env:MongoDb__ConnectionString
    } else {
        # Stop (do not remove) prior Compose database containers to avoid duplicates.
        Invoke-Checked docker @('compose','stop','sql','mongo')
        foreach ($name in 'ConnectionStrings__OrdersDb','ConnectionStrings__CatalogDb','ConnectionStrings__ReviewsDb','ConnectionStrings__ReviewsMongo','MongoDb__ConnectionString') { Remove-Item "Env:$name" -ErrorAction SilentlyContinue }
        $settings = @{
            'Parameters:sql-admin' = $keys.MSSQL_SA_PASSWORD
            'Parameters:orders-password' = $keys.ORDERS_PASSWORD
            'Parameters:catalog-password' = $keys.CATALOG_PASSWORD
            'Parameters:mongo-admin' = $keys.MONGO_ROOT_PASSWORD
            'Parameters:reviews-password' = $keys.REVIEWS_PASSWORD
        }
        $settings | ConvertTo-Json -Compress | dotnet user-secrets set --project Platform.AppHost | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'Could not save AppHost secrets.' }
    }
    $oldMode=$env:Authentication__Mode
    if (-not $oldMode) { $env:Authentication__Mode = 'Development' }
    try { Invoke-Checked dotnet @('run','--project','Platform.AppHost') } finally { $env:Authentication__Mode=$oldMode }
} finally { Pop-Location }
