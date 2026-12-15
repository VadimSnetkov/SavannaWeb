param([switch]$Development)
$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path $PSScriptRoot -Parent
Set-Location $repositoryRoot

# Summary:
# Creates a random hexadecimal secret suitable for .env and PostgreSQL connection strings.
function New-LocalSecret {
    $bytes = New-Object byte[] 32
    $generator = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $generator.GetBytes($bytes) } finally { $generator.Dispose() }
    return ([BitConverter]::ToString($bytes)).Replace('-', '').ToLowerInvariant()
}

# Summary:
# Runs Docker and stops immediately if a prerequisite or startup operation fails.
function Invoke-Docker {
    & docker @args
    if ($LASTEXITCODE -ne 0) { throw "Docker command failed. Open Docker Desktop and check the output above." }
}

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Install Docker Desktop on your personal laptop, start it with Linux containers, then run this script again.'
}
Invoke-Docker info --format '{{.ServerVersion}}'
Invoke-Docker compose version
if (-not (Test-Path '.env')) {
    $existingVolumes = & docker volume ls --format '{{.Name}}' --filter 'label=com.docker.compose.project=savanna'
    if ($LASTEXITCODE -ne 0) { throw 'Could not inspect existing database volumes.' }
    if ($existingVolumes) { throw 'Existing Savanna database volumes were found. Restore the original .env file before starting, so the existing passwords are preserved.' }
    @("AUTH_DB_PASSWORD=$(New-LocalSecret)", "SAVES_DB_PASSWORD=$(New-LocalSecret)", "JWT_SIGNING_KEY=$(New-LocalSecret)") |
        Set-Content '.env' -Encoding ASCII
    Write-Host 'Generated local settings. Keep .env private and retain it between restarts.'
}
$settings = @{}
Get-Content '.env' | ForEach-Object {
    if ($_ -match '^([A-Z_]+)=([a-f0-9]{64})$') { $settings[$matches[1]] = $matches[2] }
}
foreach ($key in @('AUTH_DB_PASSWORD', 'SAVES_DB_PASSWORD', 'JWT_SIGNING_KEY')) {
    if (-not $settings.ContainsKey($key)) { throw "Missing or invalid $key in .env. The script expects 64 hexadecimal characters." }
}

if ($Development) {
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Development mode needs the .NET 10 SDK.' }
    if (-not (Get-Command npm.cmd -ErrorAction SilentlyContinue)) { throw 'Development mode needs Node.js and npm.' }
    Invoke-Docker compose stop web auth simulation saved-games
    Invoke-Docker compose up -d --wait auth-db saves-db
    $common = @{ Jwt = @{ SigningKey = $settings['JWT_SIGNING_KEY'] }; Database = @{ ApplyMigrations = $true } }
    foreach ($project in @('Savanna.Auth.Api', 'Savanna.Simulation.Api', 'Savanna.SavedGames.Api')) {
        $local = $common.Clone()
        if ($project -eq 'Savanna.Auth.Api') {
            $local.ConnectionStrings = @{ AuthDatabase = "Host=localhost;Port=5433;Database=savanna_auth;Username=savanna_auth;Password=$($settings['AUTH_DB_PASSWORD'])" }
        }
        if ($project -eq 'Savanna.SavedGames.Api') {
            $local.ConnectionStrings = @{ SavedGamesDatabase = "Host=localhost;Port=5434;Database=savanna_saves;Username=savanna_saves;Password=$($settings['SAVES_DB_PASSWORD'])" }
        }
        $local | ConvertTo-Json -Depth 5 | Set-Content "$project/appsettings.Local.json" -Encoding UTF8
    }
    & dotnet build SavannaWeb.sln
    if ($LASTEXITCODE -ne 0) { throw 'Build failed; services have not been started.' }
    Push-Location 'Savanna.Web'
    try { & npm.cmd install; if ($LASTEXITCODE -ne 0) { throw 'npm install failed.' } } finally { Pop-Location }
    foreach ($project in @('Savanna.Auth.Api', 'Savanna.Simulation.Api', 'Savanna.SavedGames.Api')) {
        $command = "dotnet run --no-build --project $project"
        Start-Process powershell.exe -WorkingDirectory $repositoryRoot -ArgumentList '-NoExit', '-Command', $command
    }
    Start-Process powershell.exe -WorkingDirectory (Join-Path $repositoryRoot 'Savanna.Web') -ArgumentList '-NoExit', '-Command', 'npm.cmd run dev'
    Write-Host 'Open http://localhost:5173 after the four terminals are ready. Keep them open while developing.'
} else {
    Invoke-Docker compose up -d --build --wait
    $ready = $false
    for ($attempt = 0; $attempt -lt 60; $attempt++) {
        try {
            foreach ($service in @('auth', 'simulation', 'saves')) {
                Invoke-WebRequest "http://localhost:8080/health/$service" -UseBasicParsing -TimeoutSec 3 | Out-Null
            }
            $ready = $true
            break
        } catch { Start-Sleep -Seconds 2 }
    }
    if (-not $ready) { throw 'Services did not become ready. Run docker compose logs --tail 80 to inspect startup.' }
    Write-Host 'Savanna is ready: http://localhost:8080. Register your own account to begin.'
    Start-Process 'http://localhost:8080'
}
