param([switch]$SkipDocker)
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
$old = $env:ConnectionStrings__CatalogDb
$oldEnvironment = $env:ASPNETCORE_ENVIRONMENT
$oldSeed = $env:Catalog__SeedDemo
try {
    Initialize-Secrets
    $keys = ConvertFrom-StringData (Get-Content .env -Raw)
    foreach ($key in 'MSSQL_SA_PASSWORD','CATALOG_PASSWORD','ORDERS_PASSWORD') {
        if ($keys[$key] -notmatch '^[a-zA-Z0-9]{16,128}$') { throw "Invalid $key" }
    }
    if (!$SkipDocker) { Invoke-Checked docker @('compose','up','-d','--wait','--wait-timeout','240','sql') }
    $env:ConnectionStrings__CatalogDb = "Server=localhost,1433;Database=GameStoreCatalog;User ID=sa;Password=$($keys.MSSQL_SA_PASSWORD);Encrypt=True;TrustServerCertificate=True;Connect Timeout=30"
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:Catalog__SeedDemo = 'true'
    Invoke-Checked dotnet @('run','--project','Services/Catalog/Catalog.Api','--no-launch-profile','--','--initialize-only')
    Invoke-SqlFile 'scripts/catalog-access.sql'
} finally {
    $env:ConnectionStrings__CatalogDb = $old
    $env:ASPNETCORE_ENVIRONMENT = $oldEnvironment
    $env:Catalog__SeedDemo = $oldSeed
    Pop-Location
}
$env:ConnectionStrings__CatalogDb = "Server=localhost,1433;Database=GameStoreCatalog;User ID=gs_catalog;Password=$($keys.CATALOG_PASSWORD);Encrypt=True;TrustServerCertificate=True"
$env:Catalog__ApplyMigrations = 'false'
Write-Host 'Catalog DB prepared. Run Start-Lab03.ps1 in this terminal.'
