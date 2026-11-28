#requires -Version 7.0
param([switch]$StaticOnly,[switch]$Live,[switch]$GenerateIdentityServerMigrations,[ValidateSet('Debug','Release')][string]$Configuration='Debug')
. "$PSScriptRoot/Common.ps1"
& "$PSScriptRoot/Check-Environment.ps1" -Profile $(if($StaticOnly){'Static'}else{'Build'})
Push-Location $Root
try{
 Invoke-Checked python @('scripts/Run-StaticChecks.py')
 if(!$StaticOnly){
  & "$PSScriptRoot/Build-All.ps1" -Configuration $Configuration -GenerateIdentityServerMigrations:$GenerateIdentityServerMigrations
  & "$PSScriptRoot/Test-All.ps1" -Configuration $Configuration -Live:$Live
 }
 Write-Host 'Requested checks finished. University grading and actual deployments are separate.'
}finally{Pop-Location}
