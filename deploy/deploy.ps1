<#
.SYNOPSIS
  Ships the last commit to the server and updates it, in one command.

.EXAMPLE
  .\deploy\deploy.ps1 -Server khattab@192.168.88.198 -Internal -Frontend D:\aboSobhy\erp101\frontend

.NOTES
  - Only committed changes are shipped (git archive HEAD); the script stops if the working tree is not clean.
  - .env on the server is never touched: it is not in git, so it is not in the archive.
  - -Internal adds docker-compose.internal.yml (IP address, port 8443, Caddy's own certificate).
  - Uses ssh/scp: set up an SSH key first, or you will be asked for the password twice.
#>
param(
    [Parameter(Mandatory = $true)][string]$Server,
    [switch]$Internal,
    # Path of the front end repository (the folder with package.json): it is built here and shipped with the API.
    [string]$Frontend
)

$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

if (git status --porcelain) {
    throw 'There are uncommitted changes. Commit them first: only the last commit is deployed.'
}

$webArchive = $null
if ($Frontend) {
    Write-Host "==> Building the web app from $Frontend"
    Push-Location $Frontend
    try {
        npm ci
        if ($LASTEXITCODE) { throw 'npm ci failed.' }
        npx ng build
        if ($LASTEXITCODE) { throw 'The web app build failed.' }
        $webArchive = Join-Path $env:TEMP 'erp101-web.tar.gz'
        tar -czf $webArchive -C (Join-Path (Get-Location) 'dist/erp101/browser') .
    }
    finally {
        Pop-Location
    }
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

    if ($webArchive) {
        Write-Host '==> Copying the web app'
        scp $webArchive "${Server}:~/erp101-web.tar.gz"
        if ($LASTEXITCODE) { throw 'scp of the web app failed.' }
        ssh $Server "mkdir -p ~/erp101-backend/web && rm -rf ~/erp101-backend/web/* && tar -xzf ~/erp101-web.tar.gz -C ~/erp101-backend/web && rm ~/erp101-web.tar.gz"
        if ($LASTEXITCODE) { throw 'Unpacking the web app failed.' }
    }

    Write-Host '==> Updating the server'
    ssh $Server "mkdir -p ~/erp101-backend && tar -xzf ~/erp101.tar.gz -C ~/erp101-backend && rm ~/erp101.tar.gz && bash ~/erp101-backend/deploy/update.sh $mode $commit"
    if ($LASTEXITCODE) { throw 'The update failed on the server (see the output above).' }
}
finally {
    Remove-Item $archive -ErrorAction SilentlyContinue
    if ($webArchive) { Remove-Item $webArchive -ErrorAction SilentlyContinue }
}

Write-Host "==> Done: $commit is deployed to $Server"
