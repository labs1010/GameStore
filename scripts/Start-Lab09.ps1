param([ValidateSet('Identity','IdentityServer','Keycloak','Development')][string]$Mode='Keycloak',[switch]$ExternalCompose,[switch]$ReplicaSet,[switch]$Standalone)
. "$PSScriptRoot/Lab09.Common.ps1"
Push-Location $Root
$old=$env:Authentication__Mode
try {
 foreach($tool in 'dotnet','docker'){if(-not(Get-Command $tool -ErrorAction SilentlyContinue)){throw "$tool is required"}}
 if($Mode -eq 'Keycloak' -and -not(Get-Command pulumi -ErrorAction SilentlyContinue)){throw 'Install Pulumi CLI before the Keycloak demonstration'}
 Invoke-Checked dotnet @('--info');Invoke-Checked docker @('info','--format','{{.ServerVersion}}')
 $null=Get-Lab09Secrets
 if($Mode -in 'Identity','IdentityServer'){Invoke-Checked dotnet @('dev-certs','https','--trust');& "$PSScriptRoot/Initialize-Lab09Migrations.ps1" -Mode $Mode}
 else {Invoke-Checked dotnet @('dev-certs','https')}
 $env:Authentication__Mode=$Mode
 & "$PSScriptRoot/Start-Lab08.ps1" -ExternalCompose:$ExternalCompose -ReplicaSet:$ReplicaSet -Standalone:$Standalone
}finally{$env:Authentication__Mode=$old;Pop-Location}
