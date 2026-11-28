#requires -Version 7.0
param([switch]$Live,[switch]$GenerateIdentityServerMigrations,[ValidateSet('Debug','Release')][string]$Configuration='Debug')
. "$PSScriptRoot/Common.ps1"
& "$PSScriptRoot/Check-Environment.ps1" -Profile Build
Push-Location $Root
try{
 & "$PSScriptRoot/Build-All.ps1" -Configuration $Configuration -GenerateIdentityServerMigrations:$GenerateIdentityServerMigrations
 & "$PSScriptRoot/Test-All.ps1" -Configuration $Configuration -Live:$Live
 Write-Host 'Requested build and tests finished. University grading and actual deployments are separate.'
}finally{Pop-Location}
