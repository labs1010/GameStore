# Requires the SQL-only Compose instance prepared by Prepare-Lab02.ps1 -Existing.
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
$oldEncoding = $OutputEncoding
$oldConnection = $env:GAMESTORE_TEST_SQL
try {
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $keys = ConvertFrom-StringData (Get-Content .env -Raw)
    foreach ($file in 'db/p1/schema.sql','db/p1/procedures.sql','db/p1/seed.sql','scripts/orders-access.sql') {
        (Get-Content -Encoding utf8 $file -Raw).Replace('GameStoreOrders','GameStoreOrders_Lab02Test') |
            docker compose exec -T sql /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -f 65001
        if ($LASTEXITCODE -ne 0) { throw "Test database preparation failed: $file" }
    }
    $env:GAMESTORE_TEST_SQL = "Server=localhost,1433;Database=GameStoreOrders_Lab02Test;User ID=gs_orders;Password=$($keys.ORDERS_PASSWORD);Encrypt=True;TrustServerCertificate=True"
    Invoke-Checked dotnet @('test','Platform.slnx','--filter','FullyQualifiedName~SqlIntegrationTests')
    Invoke-SqlFile 'scripts/check-orders-rollback.sql'
} finally {
    $OutputEncoding = $oldEncoding
    $env:GAMESTORE_TEST_SQL = $oldConnection
    Pop-Location
}
