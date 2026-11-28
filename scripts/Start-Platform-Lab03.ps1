# Use the same Compose SQL instance for both APIs; no second SQL container.
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
    . "$PSScriptRoot/Prepare-Lab02.ps1" -Existing
    . "$PSScriptRoot/Prepare-Lab03.ps1" -SkipDocker
    $oldMode=$env:Authentication__Mode
    $env:Authentication__Mode='Development'
    try { Invoke-Checked dotnet @('run','--project','Platform.AppHost') } finally { $env:Authentication__Mode=$oldMode }
} finally { Pop-Location }
