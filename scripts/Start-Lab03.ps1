param([switch]$Prepare)
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
    if ($Prepare) { . "$PSScriptRoot/Prepare-Lab03.ps1" }
    $keys = ConvertFrom-StringData (Get-Content .env -Raw)
    $env:ConnectionStrings__CatalogDb = "Server=localhost,1433;Database=GameStoreCatalog;User ID=gs_catalog;Password=$($keys.CATALOG_PASSWORD);Encrypt=True;TrustServerCertificate=True"
    $env:Catalog__ApplyMigrations = 'false'
    $oldMode=$env:Authentication__Mode
    $env:Authentication__Mode='Development'
    try { Invoke-Checked dotnet @('run','--project','Services/Catalog/Catalog.Api','--launch-profile','Catalog.Api') } finally { $env:Authentication__Mode=$oldMode }
} finally { Pop-Location }
