param([switch]$Automatic,[int]$ServicePort=80,[int]$LocalPort=8080)
. "$PSScriptRoot/Lab10-Common.ps1"
Assert-Context
if($Automatic){$Namespace=$AutoNamespace}
K @('get','pods,services')
K @('get','deployments,pvc,jobs')
K @('get','secret')
$p=Start-Forward 'service/gateway' $LocalPort $ServicePort
try {
 $url="http://127.0.0.1:$LocalPort"
 if((Get-HttpStatus "$url/health/live") -ne 200){throw 'Gateway liveness failed'}
 if((Get-HttpStatus "$url/health/ready") -ne 200){throw 'Gateway readiness failed'}
 if((Get-HttpStatus "$url/api/products") -ne 401){throw 'Expected 401 without bearer token'}
 if($Automatic){$pass=Read-Host 'Aspirate admin password' -AsSecureString; $plain=[Net.NetworkCredential]::new('', $pass).Password}
 else{$plain=Get-SecretValue 'lab10-credentials' 'admin'}
 $login=Invoke-RestMethod -Method Post -Uri "$url/auth/login" -Headers @{'X-CSRF-Protection'='1'} -ContentType 'application/json' -Body (@{username='admin';password=$plain}|ConvertTo-Json -Compress)
 $plain=$null
 if(!$login.accessToken){throw 'No access token returned'}
 $response=Invoke-WebRequest -Uri "$url/api/products" -Headers @{Authorization="Bearer $($login.accessToken)"} -UseBasicParsing
 if($response.StatusCode -ne 200){throw 'Catalog request failed'}
 $data=$response.Content|ConvertFrom-Json
 if(!$data.items -and !$data.data -and !($data -is [array] -and $data.Count -gt 0)){throw 'Catalog payload empty or unexpected; inspect response'}
 Write-Host "GET /api/products HTTP $($response.StatusCode)"
 $response.Content
} finally { if(!$p.HasExited){Stop-Process -Id $p.Id} }
