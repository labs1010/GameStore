param([switch]$Automatic)
. "$PSScriptRoot/Lab10-Common.ps1"
Assert-Context
if($Automatic){$Namespace=$AutoNamespace}
# Safe default: suspend workloads only. No deletion of namespace, PVC, Secret, or Docker images.
$deps=& kubectl --context docker-desktop -n $Namespace get deployment -o name
if($LASTEXITCODE -ne 0){throw 'Deployment lookup failed'}
foreach($d in $deps){K @('scale',$d,'--replicas=0')}
K @('get','pvc')
Write-Host 'Workloads suspended; storage retained.'
