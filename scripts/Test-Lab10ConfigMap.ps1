. "$PSScriptRoot/Lab10-Common.ps1"
Assert-Context
# Non-sensitive marker; only actual Pod environment is printed.
$marker = 'lab10-' + [Guid]::NewGuid().ToString('N')
$patch = @{data=@{LAB10_CONFIG_REVISION=$marker}} | ConvertTo-Json -Compress
# Use kubectl set env? No: modify ConfigMap and restart deployment.
$tmp = [IO.Path]::GetTempFileName()
try {
 [IO.File]::WriteAllText($tmp,$patch)
 K @('patch','configmap','gateway-config','--type=merge','--patch-file',$tmp)
 K @('rollout','restart','deployment/gateway')
 K @('rollout','status','deployment/gateway','--timeout=300s')
 $pods=(& kubectl --context docker-desktop -n $Namespace get pods -l app=gateway -o json | ConvertFrom-Json).items
 foreach($pod in $pods){
  $got=& kubectl --context docker-desktop -n $Namespace exec $pod.metadata.name -- printenv LAB10_CONFIG_REVISION
  if($LASTEXITCODE -ne 0 -or $got -ne $marker){throw 'ConfigMap marker not propagated'}
  Write-Host "$($pod.metadata.name): $got"
 }
} finally {Remove-Item $tmp -ErrorAction SilentlyContinue}
