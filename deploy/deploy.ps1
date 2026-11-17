<#
.SYNOPSIS
  Ships the last commit to the server and updates it, in one command.

.EXAMPLE
  .\deploy\deploy.ps1 -Server khattab@192.168.88.198 -Internal

.NOTES
  - Only committed changes are shipped (git archive HEAD); the script stops if the working tree is not clean.
  - .env on the server is never touched: it is not in git, so it is not in the archive.
  - -Internal adds docker-compose.internal.yml (IP address, port 8443, Caddy's own certificate).
  - Uses ssh/scp: set up an SSH key first, or you will be asked for the password twice.
#>
param(
    [Parameter(Mandatory = $true)][string]$Server,
    [switch]$Internal
)

$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

if (git status --porcelain) {
    throw 'There are uncommitted changes. Commit them first: only the last commit is deployed.'
}

$commit = (git rev-parse --short HEAD).Trim()
$mode = if ($Internal) { 'internal' } else { 'public' }
$archive = Join-Path $env:TEMP "erp101-$commit.tar.gz"

Write-Host "==> Packing commit $commit"
git archive --format=tar.gz -o $archive HEAD
if ($LASTEXITCODE) { throw 'git archive failed.' }

try {
    Write-Host "==> Copying to $Server"
    scp $archive "${Server}:~/erp101.tar.gz"
    if ($LASTEXITCODE) { throw 'scp failed.' }

    Write-Host '==> Updating the server'
    ssh $Server "mkdir -p ~/erp101-backend && tar -xzf ~/erp101.tar.gz -C ~/erp101-backend && rm ~/erp101.tar.gz && bash ~/erp101-backend/deploy/update.sh $mode $commit"
    if ($LASTEXITCODE) { throw 'The update failed on the server (see the output above).' }
}
finally {
    Remove-Item $archive -ErrorAction SilentlyContinue
}

Write-Host "==> Done: $commit is deployed to $Server"
