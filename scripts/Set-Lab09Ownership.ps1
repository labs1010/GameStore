param([Parameter(Mandatory)][long]$CustomerId)
. "$PSScriptRoot/Lab09.Common.ps1"
$token=Read-Token 'Paste verified user access token'
Set-Lab09Owner $token $CustomerId
Write-Host 'Mapping saved. Restart AppHost. Only map a user to a customer independently verified by the operator.'
