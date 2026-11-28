. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try { Invoke-MongoFile 'db/p3/show-indexes.js' } finally { Pop-Location }
