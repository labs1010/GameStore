. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
    . "$PSScriptRoot/Prepare-Lab04.ps1"
    $oldMode=$env:Authentication__Mode
    $env:Authentication__Mode='Development'
    try { Invoke-Checked dotnet @('run','--project','Services/Reviews/Reviews.WebApi','--launch-profile','http') } finally { $env:Authentication__Mode=$oldMode }
} finally { Remove-Item Env:MongoDb__ConnectionString -ErrorAction SilentlyContinue; Pop-Location }
