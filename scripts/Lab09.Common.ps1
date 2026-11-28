. "$PSScriptRoot/Common.ps1"
function Get-Lab09Secrets {
    $existing=@{}
    $lines = @(dotnet user-secrets list --project "$Root/Platform.AppHost" 2>$null)
    foreach($line in $lines){if($line -match '^([^=]+?)\s*=\s*(.*)$'){$existing[$Matches[1].Trim()]=$Matches[2]}}
    $changed=@{}
    foreach($name in 'jwt-signing','lab09-admin','lab09-user','lab09-mail','oauth-aggregator','oauth-postman','keycloak-admin','lab09-idp-sql-admin','keycloak-user','pulumi-passphrase'){
       $key="Parameters:$name"
       if(-not $existing[$key]){ $bytes=New-Object byte[] 32; $rng=[Security.Cryptography.RandomNumberGenerator]::Create();try{$rng.GetBytes($bytes)}finally{$rng.Dispose()}; $existing[$key]='Gs9a!'+[BitConverter]::ToString($bytes).Replace('-',''); $changed[$key]=$existing[$key] }
    }
    if($changed.Count){$changed | ConvertTo-Json -Compress | dotnet user-secrets set --project "$Root/Platform.AppHost" | Out-Null;if($LASTEXITCODE){throw 'Cannot save Lab09 user secrets'}}
    return $existing
}
function Read-Token([string]$Prompt){$secure=Read-Host $Prompt -AsSecureString;$ptr=[Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure);try{[Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)}finally{[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)}}
function Decode-Token([string]$Token){$part=$Token.Split('.')[1].Replace('-','+').Replace('_','/');$part+='='*((4-$part.Length%4)%4);[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($part))|ConvertFrom-Json}
function Get-Rpt([string]$AccessToken,[string]$Resource){
  Invoke-RestMethod -Method Post -Uri 'http://localhost:8080/realms/DevRealmDrivers/protocol/openid-connect/token' -Headers @{Authorization="Bearer $AccessToken"} -Body @{grant_type='urn:ietf:params:oauth:grant-type:uma-ticket';audience=$Resource;response_include_resource_name='true'}
}
function Set-Lab09Owner([string]$Token,[long]$CustomerId){
 $claims=Decode-Token $Token
 if(-not $claims.iss -or -not $claims.sub -or $CustomerId -lt 1){throw 'Invalid mapping'}
 $sha=[Security.Cryptography.SHA256]::Create();try{$key=[BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes("$($claims.iss)`n$($claims.sub)"))).Replace('-','')}finally{$sha.Dispose()}
 # Operator must independently verify subject and customer identity. Never call from an API.
 dotnet user-secrets set "Ownership:$key" "$CustomerId" --project "$Root/Platform.AppHost"|Out-Null
 if($LASTEXITCODE){throw 'Could not save ownership mapping'}
}
