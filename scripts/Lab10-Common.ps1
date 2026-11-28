$ErrorActionPreference = 'Stop'
$Root = Split-Path $PSScriptRoot -Parent
$Namespace = 'gamestore-lab10'
$AutoNamespace = 'gamestore-lab10-auto'
function Run([string]$Program, [string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program failed ($LASTEXITCODE)" }
}
function Assert-Context {
    if (!(Get-Command kubectl -ErrorAction SilentlyContinue)) { throw 'Install kubectl.' }
    $ctx = & kubectl config current-context
    if ($LASTEXITCODE -ne 0 -or $ctx -ne 'docker-desktop') { throw 'Select docker-desktop context explicitly.' }
}
function K([string[]]$Arguments) { Run kubectl (@('--context','docker-desktop','-n',$Namespace) + $Arguments) }
function New-RandomSecret {
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $b = New-Object byte[] 24; $rng.GetBytes($b); return 'Gs9a' + [BitConverter]::ToString($b).Replace('-','') } finally { $rng.Dispose() }
}
function Get-SecretValue([string]$Name,[string]$Key) {
    $o = & kubectl --context docker-desktop -n $Namespace get secret $Name -o json
    if ($LASTEXITCODE -ne 0) { throw "Secret $Name missing" }
    $s = ($o | ConvertFrom-Json).data.PSObject.Properties[$Key].Value
    if (!$s) { throw "Secret key $Key missing" }
    return [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($s))
}
function Assert-OtherProfileStopped([string]$Other) {
    $items = & kubectl --context docker-desktop -n $Other get deployment -o json
    if ($LASTEXITCODE -ne 0) { throw 'Could not check other namespace.' }
    if (@(($items | ConvertFrom-Json).items | Where-Object { $_.spec.replicas -gt 0 }).Count -gt 0) { throw "Stop $Other before continuing." }
}
function Start-Forward([string]$Resource,[int]$Local,[int]$Remote) {
    $p = Start-Process -FilePath (Get-Command kubectl).Source -ArgumentList @('--context','docker-desktop','-n',$Namespace,'port-forward','--address','127.0.0.1',$Resource,"${Local}:$Remote") -PassThru -WindowStyle Hidden
    Start-Sleep -Seconds 3
    if ($p.HasExited) { throw 'port-forward failed; check whether port is busy.' }
    return $p
}
function Get-HttpStatus([string]$Url) {
    try { return [int](Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 20).StatusCode }
    catch { if ($_.Exception.Response) { return [int]$_.Exception.Response.StatusCode }; throw }
}
