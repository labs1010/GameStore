. "$PSScriptRoot/Lab09.Common.ps1"
foreach($name in 'identity','client-credentials','keycloak-manager'){
 $raw=Read-Token "Paste $name JWT (input hidden)";if(-not $raw){continue}
 $claims=Decode-Token $raw
 # Only decoded claims, not signed bearer token; review/redact identity before sharing.
 $safe=[ordered]@{};foreach($key in 'iss','aud','sub','userId','unique_name','preferred_username','role','client_id','azp','scope','realm_access','authorization','exp','nbf','iat'){
  if($null -ne $claims.$key){$safe[$key]=$claims.$key}
 }
 $safe|ConvertTo-Json -Depth 20|Set-Content "$Root/docs/lab09/decoded-tokens/$name.actual.json" -Encoding utf8
}
