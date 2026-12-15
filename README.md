# Savanna Web

A React + TypeScript frontend with three .NET 10 services: authentication, simulation and saved games. The existing console app and animal plugins remain available.

## Start on your personal Windows laptop

Install and open **Docker Desktop**, using Linux containers. In PowerShell, from the folder containing `compose.yaml`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Start-Savanna.ps1
```

The first run downloads/builds images, generates private local credentials, starts two PostgreSQL databases, applies migrations and starts all services. It opens **http://localhost:8080** when ready. Register an account; there is no default login. Use a password with at least 10 characters, uppercase/lowercase letters, a number and a symbol.

Create a game, add animals, play or step. **Pause → enter a save name → Save game.** The saved-games panel shows each save's round and living animals per species. Load restores a paused game. Each save creates a new entry.

Stop without deleting saved data:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Stop-Savanna.ps1
```

For everyday restarts, run the start script again. Keep the generated `.env` file: it contains the passwords for the existing database volumes. Do not commit it. The script retains existing credentials and never deletes volumes.

## Develop in Visual Studio

Install .NET SDK 10 and Node.js 26 with npm. Open `SavannaWeb.sln`. Run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Start-Savanna.ps1 -Development
```

This mode starts only PostgreSQL in Docker, writes ignored `appsettings.Local.json` files, builds the solution, installs frontend dependencies and opens four terminals for the APIs and Vite. Open **http://localhost:5173** after they are ready. Keep those terminals open. Press Ctrl+C in each to stop them before starting another development session or switching modes.

| Component | Development address | Responsibility |
| --- | --- | --- |
| React/Vite | http://localhost:5173 | Login, field, animal details, save/load UI |
| Simulation API | http://localhost:5050 | Owns active sessions and runs `Savanna.Core` |
| Authentication API | http://localhost:5051 | ASP.NET Core Identity, password hashes, login tokens |
| Saved-games API | http://localhost:5052 | Owns stored game snapshots and metadata |
| Authentication PostgreSQL | localhost:5433 | `savanna_auth` database; `savanna_auth` user |
| Saved-games PostgreSQL | localhost:5434 | `savanna_saves` database; `savanna_saves` user |

Database passwords are generated in `.env`, under `AUTH_DB_PASSWORD` and `SAVES_DB_PASSWORD`. You can use those with your database viewer. Data lives in Docker named volumes `savanna_auth-data` and `savanna_saves-data` on your personal laptop. Normal stops/restarts retain it. Database contents and credentials are not transferred through Git.

For manual development startup after the setup script has created local settings:

```powershell
docker compose up -d --wait auth-db saves-db
dotnet run --project Savanna.Auth.Api
# Separate terminal:
dotnet run --project Savanna.Simulation.Api
# Separate terminal:
dotnet run --project Savanna.SavedGames.Api
# Separate terminal:
cd Savanna.Web
npm.cmd run dev
```

## Project responsibilities

- `Savanna.Core`: engine models, movement, health, births, plugins and checkpoint capture/restore.
- `Savanna.Console`: the existing letter-based console frontend.
- `Savanna.Animals.Zebra`: independently built animal plugin, copied automatically on build/publish.
- `Savanna.Simulation.Api`: authenticated in-memory games, ownership checks, commands and snapshot import/export.
- `Savanna.Auth.Api`: registration/login, Identity persistence and committed EF Core migrations.
- `Savanna.SavedGames.Api`: its own PostgreSQL persistence, migrations and HTTP client for simulation.
- `Savanna.Contracts`: small API DTOs. The engine state is opaque JSON to the saved-games service.
- `Savanna.ServiceDefaults`: authentication validation, HTTP error handling, logging and Swagger configuration; no game logic or database contexts.
- `Savanna.Web`: React UI, authenticated requests, saved-game list and unsaved-progress tracking.
- `Savanna.Tests`: engine, plugin, checkpoint, authentication and HTTP regression tests.
- `scripts`: Windows startup/shutdown automation; `compose.yaml` and Dockerfiles connect the local stack.

The saved-games service does **not** reference `Savanna.Core`. To save, it calls the simulation API using the user's bearer token. Simulation checks ownership and exports a paused checkpoint. To load, the saved-games service reads an owned snapshot and sends it to simulation, which validates it and creates a new paused session. Every query for a save includes its owner ID; knowing another user's game ID grants no access.

The frontend reaches all APIs through Vite in development or Nginx in Docker. There are no browser calls directly to PostgreSQL.

## Persistence and session behavior

Only an explicit successful save writes a game to PostgreSQL. Active sessions remain in memory. Refreshing or closing a tab loses unsaved progress; reopening requires login and an explicit load. Abandoned sessions expire after `Sessions:IdleTimeoutMinutes`. Restarting simulation removes all active sessions but does not remove saves.

A checkpoint preserves the round, animal IDs, positions, health, birth rounds, offspring counts, movement settings and consecutive nearby-round birth counters. Loading does not reset progress toward a birth. Future movement remains random: RNG state is not persisted, so loading does not promise identical future random moves.

Supported built-in and Zebra behaviors derive their decisions from engine state. Private fields inside arbitrary future plugin implementations are not serialized. Such plugins would need an explicit persistence contract. A changed field size, species catalog or animal settings rejects an incompatible save with 409; return to its original configuration before loading. Snapshot schema version is checked.

Successful saves/loads clear the unsaved marker. Further movement or spawning marks progress unsaved. A failed save keeps the marker. Browsers control the standard close-tab warning, including whether it is displayed; it cannot guarantee recovery after browser crashes or mobile app termination.

Tokens remain only in page memory. Refreshing asks for login again. Tokens last 60 minutes by default. If a request detects expiration, the login overlay keeps the current game mounted so the same user can sign in and continue before its idle timeout. Explicit sign-out discards the active game; saved games remain.

## Configuration and API testing

Non-secret settings are in each service's `appsettings.json`. Docker supplies secrets through environment variables; local development supplies ignored `appsettings.Local.json` files. Environment variables take precedence.

Simulation settings and plugins remain in `Savanna.Simulation.Api/appsettings.json`. The console keeps its own configuration. Changing rules can make older saves incompatible. Add compatible, trusted plugin DLLs plus matching animal settings, then restart simulation.

With development mode running, visit each API's `/swagger`. Register/login at the authentication service, copy `accessToken`, then use **Authorize** in the simulation/saved-games Swagger UI. Paste the token without a `Bearer ` prefix.

Expected statuses: 401 unauthenticated, 403 invalid player identity, 404 missing/unowned resource, 409 game conflict or incompatible snapshot, 422 invalid input, 429 login throttling, 503 simulation temporarily unavailable. Malformed JSON is 400; unexpected failures are logged and return a safe 500.

## Validation

```powershell
dotnet build SavannaWeb.sln
dotnet test SavannaWeb.sln
dotnet run --project Savanna.Console
```

Press Escape to leave the console. From `Savanna.Web`:

```powershell
npm.cmd run build
npm.cmd run test:unit
```

The frontend unit suite exercises HTTP errors and mounts the actual React app in a DOM implementation to check saved/unsaved state. It does not require Chromium or running APIs.

For full browser tests, start all three APIs in development mode, then:

```powershell
npx.cmd playwright install chromium
npm.cmd run test:e2e
```

The runner starts Vite if needed. Browser tests create disposable accounts and cover simulation, save/load, warning behavior and a small viewport. Many repeated test runs may hit the configured login request limit; wait a minute or use a separate test environment with a higher `Authentication:RequestsPerMinute`.

Database schema changes use the committed migrations. Startup applies them only when `Database:ApplyMigrations` is enabled. Both startup modes enable this for the local laptop. Production should apply migrations as a separate deployment step.

## Scope

This is a local internship implementation, bound to localhost. It uses a shared signing secret between trusted services and a simple Identity login endpoint. A public deployment would use HTTPS, a standard OIDC/OAuth provider and a planned token/session lifecycle. Email verification, password recovery, token revocation and distributed simulation sessions are not implemented. Run one simulation instance.

`package-lock.json` remains ignored following the mentor's convention. `bin`, `obj`, `node_modules`, generated settings and build outputs are recreated locally. Feature branches and mentor approval remain the merge workflow.
