# Лише MongoDB; зберігає наявний .env та volumes. Виконує C# bootstrap окремим процесом.
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
$oldEnvironment = $env:ASPNETCORE_ENVIRONMENT
$replicaOptions = if($env:Lab08__RequireMongoTransactions -eq "true"){"&replicaSet=rs0&directConnection=true"}else{""}
try {
    Initialize-Secrets
    $keys = ConvertFrom-StringData (Get-Content .env -Raw)
    if (!$keys.REVIEWS_INIT_PASSWORD) {
        $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
        try { $bytes = New-Object byte[] 24; $rng.GetBytes($bytes); $password = 'Gs9a' + [BitConverter]::ToString($bytes).Replace('-','') } finally { $rng.Dispose() }
        Add-Content -Path .env -Value "REVIEWS_INIT_PASSWORD=$password" -Encoding ascii
        $keys = ConvertFrom-StringData (Get-Content .env -Raw)
    }
    foreach ($key in 'MONGO_ROOT_PASSWORD','REVIEWS_PASSWORD','REVIEWS_INIT_PASSWORD') {
        if ($keys[$key] -notmatch '^[a-zA-Z0-9]{16,128}$') { throw "Invalid $key" }
    }
    Invoke-Checked docker @('compose','up','-d','--wait','--wait-timeout','240','mongo')
    Invoke-MongoFile 'scripts/access.js'
    Invoke-Checked docker @('compose','exec','-T','-e',"REVIEWS_INIT_PASSWORD=$($keys.REVIEWS_INIT_PASSWORD)",'mongo','sh','scripts/mongo-run.sh','scripts/reviews-init-access.js')
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:MongoDb__DatabaseName = 'GameStoreReviews'
    $env:MongoDb__Initialize = 'true'
    $env:MongoDb__ConnectionString = "mongodb://gs_reviews_init:$($keys.REVIEWS_INIT_PASSWORD)@127.0.0.1:27017/GameStoreReviews?authSource=GameStoreReviews&maxPoolSize=50&serverSelectionTimeoutMS=5000$replicaOptions"
    Invoke-Checked dotnet @('run','--project','Services/Reviews/Reviews.WebApi','--no-launch-profile','--','--initialize-only')
} finally {
    $env:ASPNETCORE_ENVIRONMENT = $oldEnvironment
    Remove-Item Env:MongoDb__ConnectionString -ErrorAction SilentlyContinue
    $env:MongoDb__Initialize = 'false'
    Pop-Location
}
$env:MongoDb__ConnectionString = "mongodb://gs_reviews:$($keys.REVIEWS_PASSWORD)@127.0.0.1:27017/GameStoreReviews?authSource=GameStoreReviews&maxPoolSize=50&serverSelectionTimeoutMS=5000$replicaOptions"
Write-Host 'Reviews database prepared. Runtime uses CRUD-only account.'
