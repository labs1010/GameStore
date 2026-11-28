# Інтеграційний тест створює та видаляє лише випадкову окрему тестову БД.
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
    Initialize-Secrets
    $keys=ConvertFrom-StringData (Get-Content .env -Raw)
    Invoke-Checked docker @('compose','up','-d','--wait','mongo')
    $env:GAMESTORE_REVIEWS_TEST_URI="mongodb://root:$($keys.MONGO_ROOT_PASSWORD)@127.0.0.1:27017/?authSource=admin&maxPoolSize=20&serverSelectionTimeoutMS=5000"
    Invoke-Checked dotnet @('test','Services/Reviews/Reviews.Tests/Reviews.Tests.csproj')
} finally { Remove-Item Env:GAMESTORE_REVIEWS_TEST_URI -ErrorAction SilentlyContinue; Pop-Location }
