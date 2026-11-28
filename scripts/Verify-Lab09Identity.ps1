param([string]$Gateway='https://localhost:5001',[string]$Auth='https://localhost:5090')
. "$PSScriptRoot/Lab09.Common.ps1"
$secrets=Get-Lab09Secrets;$header=@{'X-CSRF-Protection'='1'}
$session=New-Object Microsoft.PowerShell.Commands.WebRequestSession
$name='lab09-'+[Guid]::NewGuid().ToString('N').Substring(0,12);$email="$name@example.test";$password='Gs!9'+[Guid]::NewGuid().ToString('N')
function Post($path,$data,$headers=$header){Invoke-RestMethod -Uri "$Gateway$path" -Method Post -ContentType 'application/json' -Body ($data|ConvertTo-Json -Compress) -Headers $headers -WebSession $session}
function Expect($label,$expected,[scriptblock]$action){$status=200;try{$null=& $action}catch{if(-not $_.Exception.Response){throw};$status=[int]$_.Exception.Response.StatusCode};if($status -ne $expected){throw "$label expected $expected got $status"};Write-Host "$label : $status"}
$registered=Post '/auth/register' @{username=$name;email=$email;password=$password};Write-Host 'Registration returned user id'
Expect 'Unconfirmed login' 401 {Post '/auth/login' @{username=$name;password=$password}}
$verify=Invoke-RestMethod -Uri "$Auth/auth/development-mail?email=$email&purpose=verify" -Headers @{'X-Demo-Mail-Key'=$secrets['Parameters:lab09-mail']}
$null=Post '/auth/verify-email' @{email=$email;token=$verify.token}
$login=Post '/auth/login' @{username=$name;password=$password};$claims=Decode-Token $login.accessToken
if($claims.exp-$claims.nbf -notin (899..901)){throw 'Unexpected access lifetime'}
$oldCookie=$session.Cookies.GetCookies([uri]"$Gateway/auth")["gs_refresh"].Value
$refreshed=Post '/auth/refresh-token' @{}
$newCookie=$session.Cookies.GetCookies([uri]"$Gateway/auth")["gs_refresh"].Value
if($oldCookie -eq $newCookie){throw 'Refresh rotation failed'}
$headers=@{'X-CSRF-Protection'='1';Authorization="Bearer $($refreshed.accessToken)"}
Expect 'User admin endpoint' 403 {Invoke-RestMethod -Uri "$Gateway/users" -Headers $headers}
Expect 'Missing JWT' 401 {Invoke-RestMethod -Uri "$Gateway/orders"}
$null=Post '/auth/logout' @{} $headers
Expect 'Refresh after logout' 401 {Post '/auth/refresh-token' @{}}
Write-Host 'Checked registration, email, login, rotation, 401, 403, logout. Other cases require integration suite.'
