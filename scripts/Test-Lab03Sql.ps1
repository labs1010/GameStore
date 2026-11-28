# Creates and cleans only unique GameStoreCatalog_Lab03Test_* databases.
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
$old=$env:GAMESTORE_CATALOG_TEST_SQL
try {
    Initialize-Secrets
    $keys=ConvertFrom-StringData (Get-Content .env -Raw)
    Invoke-Checked docker @('compose','up','-d','--wait','sql')
    $env:GAMESTORE_CATALOG_TEST_SQL="Server=localhost,1433;Database=master;User ID=sa;Password=$($keys.MSSQL_SA_PASSWORD);Encrypt=True;TrustServerCertificate=True"
    Invoke-Checked dotnet @('test','Services/Catalog/Catalog.Tests','--filter','FullyQualifiedName~SqlIntegrationTests')
} finally { $env:GAMESTORE_CATALOG_TEST_SQL=$old; Pop-Location }
