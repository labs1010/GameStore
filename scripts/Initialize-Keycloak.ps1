. "$PSScriptRoot/Lab09.Common.ps1"
if(-not(Get-Command pulumi -ErrorAction SilentlyContinue)){throw 'Pulumi CLI is required'}
$secrets=Get-Lab09Secrets
$old=$env:PULUMI_CONFIG_PASSPHRASE
$env:PULUMI_CONFIG_PASSPHRASE=$secrets['Parameters:pulumi-passphrase']
Push-Location "$Root/infra/keycloak"
try {
 New-Item -ItemType Directory -Force .pulumi|Out-Null
 Invoke-Checked pulumi @('login','--local')
 pulumi stack select dev 2>$null|Out-Null
 if($LASTEXITCODE){Invoke-Checked pulumi @('stack','init','dev')}
 foreach($entry in @(@('keycloak:url','http://localhost:8080'),@('keycloak:username','admin'),@('keycloak:clientId','admin-cli'),@('keycloak:realm','master'))){Invoke-Checked pulumi @('config','set',$entry[0],$entry[1])}
 foreach($entry in @(@('keycloak:password','keycloak-admin'),@('postmanSecret','oauth-postman'),@('aggregatorSecret','oauth-aggregator'),@('userPassword','keycloak-user'))){Invoke-Checked pulumi @('config','set',$entry[0],$secrets["Parameters:$($entry[1])"],'--secret')}
 Invoke-Checked pulumi @('preview');Invoke-Checked pulumi @('up');Invoke-Checked pulumi @('stack','output')
}finally{Pop-Location;$env:PULUMI_CONFIG_PASSPHRASE=$old}
