[CmdletBinding()]
param([string]$RepositoryUrl, [switch]$Publish, [switch]$AllBranches, [string]$BundlePath)
$ErrorActionPreference='Stop'
function Git-Checked {
    & git @args
    if ($LASTEXITCODE -ne 0) { throw "Git command failed (exit $LASTEXITCODE). No force push or reset was attempted." }
}
if (!(Get-Command git -ErrorAction SilentlyContinue)) { throw 'Git for Windows is required.' }
$root=Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    foreach($required in 'Platform.slnx','README.md','.gitignore','Platform.AppHost/Platform.AppHost.csproj') {
        if (!(Test-Path -LiteralPath $required -PathType Leaf)) { throw "Missing $required" }
    }
    if (!(Test-Path -LiteralPath '.git')) {
        if (!$BundlePath -and (Test-Path -LiteralPath 'GameStore-Clean.bundle')) { $BundlePath='GameStore-Clean.bundle' }
        if ($BundlePath) {
            if (!(Test-Path -LiteralPath $BundlePath -PathType Leaf)) { throw 'Missing Git bundle.' }
            $BundlePath=(Resolve-Path -LiteralPath $BundlePath).Path
            Git-Checked init
            Git-Checked bundle verify $BundlePath
            Git-Checked fetch $BundlePath 'refs/heads/*:refs/heads/*'
            Git-Checked symbolic-ref HEAD refs/heads/main
            Git-Checked read-tree HEAD
        } else {
            if ($AllBranches) { throw 'To preserve historical branches, supply the optional clean Git bundle with -BundlePath.' }
            Git-Checked init -b main
            Git-Checked add --all
            Git-Checked commit -m 'Import GameStore labs 1-10'
        }
    }
    $top=Git-Checked rev-parse --show-toplevel
    if ((Resolve-Path -LiteralPath $top).Path -ne (Resolve-Path -LiteralPath $root).Path) { throw 'Not the expected repository root.' }
    $dirty=@(Git-Checked status --porcelain --untracked-files=all)
    if ($dirty.Count) { throw 'Working tree is not clean. Review git status and commit your intended changes separately; nothing was deleted.' }
    Git-Checked diff --check
    Git-Checked diff --cached --check
    if ((Git-Checked branch --show-current) -ne 'main') { throw 'Run publication on the main branch.' }
    # Check all tracked files and branch histories; ignore local-only bundle archives.
    $paths=@(Git-Checked log --all --format= --name-only | Sort-Object -Unique)
    $forbidden='(?i)(^|/)(\.env($|\.(?!example$))|bin/|obj/|\.pulumi/|\.lab0?9/|\.lab10/|\.vs/|keys/|secrets\.json$|aspirate-secrets\.json$|aspirate-state\.json$|aspirate-settings\.json$|lab\d+-c\.html$|Pulumi\..+\.yaml$)|\.(pfx|pem|jwk|key|bundle|zip|mdf|ldf|bak)$'
    $bad=@($paths | Where-Object {$_ -match $forbidden})
    if ($bad.Count) { throw 'Potential confidential or generated paths in Git history. Review before publishing.' }
    $localFiles=@(Get-ChildItem -LiteralPath $root -Force -Recurse -File | Where-Object { $_.FullName -notmatch '[\\/]\.git[\\/]' -and ($_.FullName.Substring($root.Length+1).Replace('\','/') -match $forbidden) -and $_.Extension -notin '.bundle','.zip' })
    if ($localFiles.Count) { throw 'Local confidential or generated files are present. Move them outside this submission copy yourself, then retry.' }
    # Avoid printing possible secret values. This is a heuristic, not a complete security audit.
    $pattern='(-----BEGIN ([A-Z ]+ )?PRIVATE KEY-----|gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{30,}|AKIA[0-9A-Z]{16}|^[[:space:]]*kind:[[:space:]]*Secret[[:space:]]*$)'
    # Scan source/config, including all reachable commits; skip the scanner itself and documentation examples.
    foreach($ref in @(Git-Checked rev-list --all)) {
        & git grep -I -q -E $pattern $ref -- '*.cs' '*.json' '*.yaml' '*.yml' '*.xml' '*.config' '*.sql' '*.js' '*.sh'
        if ($LASTEXITCODE -eq 0) { throw "Potential secret in $ref. Review manually; values not printed." }
        if ($LASTEXITCODE -ne 1) { throw 'Secret scan failed.' }
    }
    Write-Host 'Repository structure, branch ancestry and basic secret checks passed.'
    if (!$Publish) { Write-Host 'Check-only mode. Use -Publish -RepositoryUrl <HTTPS URL> to push.'; return }
    if (!$RepositoryUrl -or $RepositoryUrl -notmatch '^https://github\.com/[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+/?$') { throw 'Specify your GitHub HTTPS repository URL without credentials.' }
    $remotes=@(Git-Checked remote)
    if ($remotes -contains 'origin') {
        $existing=Git-Checked remote get-url origin
        $pushUrl=Git-Checked remote get-url --push origin
        if ($existing -ne $RepositoryUrl -or $pushUrl -ne $RepositoryUrl) { throw 'Existing origin differs; no remote was changed.' }
    } else { Git-Checked remote add origin $RepositoryUrl }
    # Git rejects non-fast-forward updates. Never rewrite a remote branch.
    Git-Checked push -u origin main
    if ($AllBranches) { Git-Checked push --all origin }
    Write-Host 'Publication complete. Verify main and repository access in GitHub.'
} finally { Pop-Location }
