. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
    . "$PSScriptRoot/Prepare-Lab04.ps1"
    . "$PSScriptRoot/Prepare-Lab02.ps1" -Existing
    . "$PSScriptRoot/Prepare-Lab03.ps1" -SkipDocker
    Invoke-Checked dotnet @('run','--project','Platform.AppHost')
} finally { Remove-Item Env:MongoDb__ConnectionString -ErrorAction SilentlyContinue; Pop-Location }
