. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
    . "$PSScriptRoot/Prepare-Lab04.ps1"
    Invoke-Checked dotnet @('run','--project','Services/Reviews/Reviews.WebApi','--launch-profile','http')
} finally { Remove-Item Env:MongoDb__ConnectionString -ErrorAction SilentlyContinue; Pop-Location }
