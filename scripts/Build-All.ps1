#requires -Version 7.0
param([ValidateSet('Debug','Release')][string]$Configuration='Debug',[switch]$GenerateIdentityServerMigrations)
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try{
 Invoke-Checked dotnet @('--info')
 Invoke-Checked dotnet @('tool','restore')
 Invoke-Checked dotnet @('restore','Platform.slnx')
 if($GenerateIdentityServerMigrations){& "$PSScriptRoot/Initialize-Lab09Migrations.ps1" -Mode IdentityServer}
 Invoke-Checked dotnet @('build','Platform.slnx','--no-restore','-c',$Configuration,'-m:2')
}finally{Pop-Location}
