$ErrorActionPreference = 'Stop'
$Root = Split-Path $PSScriptRoot -Parent
function Invoke-Checked {
    param([string]$Program, [string[]]$Arguments)
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program failed (exit $LASTEXITCODE)" }
}
function Initialize-Secrets {
    $path = Join-Path $Root '.env'
    if (!(Test-Path $path)) {
        $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
        try {
            $lines = foreach ($key in 'MSSQL_SA_PASSWORD','MONGO_ROOT_PASSWORD','ORDERS_PASSWORD','CATALOG_PASSWORD','REVIEWS_PASSWORD') {
                $bytes = New-Object byte[] 24
                $rng.GetBytes($bytes)
                $key + '=Gs9a' + [BitConverter]::ToString($bytes).Replace('-','')
            }
            [IO.File]::WriteAllLines($path, [string[]]$lines)
        } finally { $rng.Dispose() }
    }
}
function Invoke-SqlFile([string]$Path) {
    if ($Native) {
        Invoke-Checked sqlcmd @('-S',$SqlServer,'-E','-C','-b','-f','65001','-i',$Path)
    } else {
        Invoke-Checked docker @('compose','exec','-T','sql','/opt/mssql-tools18/bin/sqlcmd','-S','localhost','-U','sa','-C','-b','-i',$Path)
    }
}
function Invoke-MongoFile([string]$Path) {
    if ($Native) {
        Invoke-Checked mongosh @($MongoUri,'--quiet','--file',$Path)
    } else {
        Invoke-Checked docker @('compose','exec','-T','mongo','sh','scripts/mongo-run.sh',$Path)
    }
}
