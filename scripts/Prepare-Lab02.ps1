param([switch]$Existing)
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
    Initialize-Secrets
    $keys = ConvertFrom-StringData (Get-Content .env -Raw)
    foreach ($key in 'MSSQL_SA_PASSWORD','ORDERS_PASSWORD') {
        if ($keys[$key] -notmatch '^[a-zA-Z0-9]{16,128}$') { throw "Invalid $key" }
    }
    if ($Existing) {
        Invoke-Checked docker @('compose','up','-d','--wait','sql')
        foreach ($file in 'db/p1/schema.sql','db/p1/procedures.sql','db/p1/seed.sql','scripts/orders-access.sql') { Invoke-SqlFile $file }
        $env:ConnectionStrings__OrdersDb = "Server=localhost,1433;Database=GameStoreOrders;User ID=gs_orders;Password=$($keys.ORDERS_PASSWORD);Encrypt=True;TrustServerCertificate=True"
    } else {
        Remove-Item Env:ConnectionStrings__OrdersDb -ErrorAction SilentlyContinue
        $settings = @{
            'Parameters:sql-admin'=$keys.MSSQL_SA_PASSWORD
            'Parameters:orders-password'=$keys.ORDERS_PASSWORD
        }
        $settings | ConvertTo-Json | dotnet user-secrets set --project Platform.AppHost
        if ($LASTEXITCODE -ne 0) { throw 'Could not save local configuration.' }
    }
} finally { Pop-Location }
