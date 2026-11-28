# Use the same Compose SQL instance for both APIs; no second SQL container.
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
    . "$PSScriptRoot/Prepare-Lab02.ps1" -Existing
    . "$PSScriptRoot/Prepare-Lab03.ps1" -SkipDocker
    Invoke-Checked dotnet @('run','--project','Platform.AppHost')
} finally { Pop-Location }
