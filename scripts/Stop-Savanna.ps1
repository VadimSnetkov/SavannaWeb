$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
# Stops containers while preserving both database volumes and local credentials.
& docker compose stop
if ($LASTEXITCODE -ne 0) { throw 'Could not stop Savanna. Check Docker Desktop.' }
Write-Host 'Containers stopped. Saved games and accounts are retained. For development terminals, press Ctrl+C in each.'
