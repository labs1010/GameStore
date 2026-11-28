. "$PSScriptRoot/Lab10-Common.ps1"
Assert-Context
Assert-OtherProfileStopped $Namespace
$Namespace = $AutoNamespace
if (!(Test-Path "$Root/Platform.AppHost/aspirate-output/kustomization.yaml")) { throw 'Generate actual manifests first.' }
# Isolate resources using a separate context derived from the Docker Desktop context.
$source = (& kubectl config view -o json | ConvertFrom-Json).contexts | Where-Object {$_.name -eq 'docker-desktop'}
if(!$source){throw 'docker-desktop context missing'}
Run kubectl @('--context','docker-desktop','create','namespace',$Namespace,'--dry-run=client','-o','name')
$nsObj = @{apiVersion='v1';kind='Namespace';metadata=@{name=$Namespace}} | ConvertTo-Json -Compress
$nsObj | & kubectl --context docker-desktop apply -f - | Out-Null
if($LASTEXITCODE -ne 0){throw 'namespace creation failed'}
Run kubectl @('config','set-context','gamestore-lab10-auto','--cluster',$source.context.cluster,'--user',$source.context.user,'--namespace',$Namespace)
Write-Host 'Inspect rendered manifest for explicit namespace overrides and unexpected cluster-scoped resources. Use ONLY gamestore-lab10-auto in Aspirate.'
if((Read-Host 'Type gamestore-lab10-auto to confirm reviewed manifests') -ne $Namespace){throw 'Cancelled'}
Push-Location "$Root/Platform.AppHost"
try {
 Run kubectl @('config','use-context','gamestore-lab10-auto')
 Run aspirate @('apply')
} finally { Run kubectl @('config','use-context','docker-desktop'); Pop-Location }
K @('get','pods,services')
K @('get','deployments,pvc,jobs')
