#requires -Version 7.0
param([ValidateSet('Static','Build','Aspire','Keycloak','Kubernetes','Aspirate')][string]$Profile='Build')
. "$PSScriptRoot/Common.ps1"
$required=@('python')
if($Profile -ne 'Static'){$required+= 'dotnet'}
if($Profile -in 'Aspire','Keycloak','Kubernetes','Aspirate'){$required+= 'docker'}
if($Profile -eq 'Keycloak'){$required+= 'pulumi'}
if($Profile -in 'Kubernetes','Aspirate'){$required+= 'kubectl'}
if($Profile -eq 'Aspirate'){$required+= 'aspirate'}
$missing=@()
foreach($name in 'git','python','dotnet','docker','kubectl','pulumi','aspirate'){
 $cmd=Get-Command $name -ErrorAction SilentlyContinue
 if($cmd){Write-Host "$name : $($cmd.Source)"}else{Write-Warning "$name : unavailable";if($name -in $required){$missing+=$name}}
}
if($missing.Count){throw "Missing tools for $Profile : $($missing -join ', ')"}
Push-Location $Root
try{
 Invoke-Checked python @('--version')
 Invoke-Checked python @('-c','import yaml; print("PyYAML", yaml.__version__)')
 if($Profile -ne 'Static'){Invoke-Checked dotnet @('--info');Invoke-Checked dotnet @('--version')}
 if('docker' -in $required){Invoke-Checked docker @('info','--format','{{.ServerVersion}}')}
 if('kubectl' -in $required){Invoke-Checked kubectl @('version','--client');Invoke-Checked kubectl @('--context','docker-desktop','get','nodes')}
 if('pulumi' -in $required){Invoke-Checked pulumi @('version')}
 if('aspirate' -in $required){Invoke-Checked aspirate @('--version')}
 $drive=(Get-Item $Root).PSDrive
 if($null -ne $drive.Free){Write-Host ('Free disk: {0:N1} GiB' -f ($drive.Free/1GB));if($drive.Free -lt 10GB){Write-Warning 'Low disk space; restore and container images may fail. No data removed.'}}
}finally{Pop-Location}
