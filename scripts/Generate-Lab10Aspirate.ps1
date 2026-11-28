param([switch]$SkipInit)
. "$PSScriptRoot/Lab10-Common.ps1"
foreach($c in 'dotnet','docker','aspirate'){if(!(Get-Command $c -ErrorAction SilentlyContinue)){throw "Missing $c. Install aspirate: dotnet tool install -g aspirate --version 9.1.0"}}
Run dotnet @('--info')
Run aspirate @('--version')
$old = $env:Lab10__Kubernetes
$env:Lab10__Kubernetes = 'true'
Push-Location "$Root/Platform.AppHost"
try {
 if(!$SkipInit){Run aspirate @('init')}
 # Keep secret management enabled. Choose local image names/tag and no external registry where supported.
 Run aspirate @('generate')
 Write-Host 'Review generated images, service ports, volume claims, probes, secret references and namespace before apply. Never commit aspirate-secrets.json.'
} finally { Pop-Location; $env:Lab10__Kubernetes=$old }
