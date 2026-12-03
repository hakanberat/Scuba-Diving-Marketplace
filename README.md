# DiveMarketplace

DiveMarketplace is an ASP.NET Core MVC marketplace where customers discover diving activities and request reservations, dive-center teams manage listings and requests, and administrators review center applications and access.

## Features and roles

| Role | Capabilities |
| --- | --- |
| Visitor | Browse paginated activities and dive centers, filter activities, view center teams, galleries and maps. |
| Customer | Register, manage a profile, request a reservation with contact preferences, and track or cancel requests. |
| Dive center | Apply to join, manage authorized centers, instructors, activities and local gallery uploads, and process reservations. |
| Administrator | Review applications, manage accounts and approved reference categories, assign center access and control listing visibility. |

Authorization, ownership checks and reservation price calculation run on the server. Uploaded gallery images are validated by signature and size, stored in SQL Server and served from the application. Ordinary UI assets are bundled locally. Google Maps embeds, partner website links and WhatsApp links are intentional external dependencies.

## Technology

- .NET 10 / ASP.NET Core MVC and Razor
- SQL Server with Dapper and Microsoft.Data.SqlClient
- Cookie authentication, ASP.NET Core password hashing, account lockout, rate limiting and antiforgery validation
- xUnit unit, SQL Server integration and in-process HTTP smoke tests
- Optional Docker packaging and a GitHub Actions CI workflow

## Prerequisites

For a Windows development installation:

- .NET SDK 10.0.300, or a later 10.0.3xx patch accepted by `global.json`
- SQL Server 2019 or later (SQL Server Express is suitable for local development)
- Microsoft `sqlcmd` with ODBC Driver 18 support
- PowerShell 7 or Windows PowerShell 5.1

Docker is optional. The production Compose definition expects a separately managed SQL Server with a trusted TLS certificate and a least-privilege runtime login.

## Clean local installation

1. Obtain a clean source copy and restore locked dependencies.

```powershell
cd 'C:\path\to\Dive Hub Marketplace'
dotnet restore .\Tests\DiveMarketplace.Tests.csproj --locked-mode
```

2. Create the schema and the 14 approved activity categories. No user, administrator, center, activity, reservation, photo or test record is seeded.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Database\Install-Database.ps1 `
  -ServerInstance 'localhost\SQLEXPRESS' `
  -DatabaseName 'DiveMarketplaceDb' `
  -TrustServerCertificate
```

`-TrustServerCertificate` is for a local SQL Express development certificate only. Production connections must validate the SQL Server certificate.

3. Configure the development connection without committing credentials. Windows authentication is already represented in `appsettings.Development.json`. To override it:

```powershell
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' `
  'Server=localhost\SQLEXPRESS;Database=DiveMarketplaceDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
```

4. Start the application.

```powershell
dotnet run --project .\DiveMarketplace.csproj --launch-profile https
```

Open `https://localhost:7135`. The HTTP profile uses `http://localhost:5258`.

## Secure first administrator

The normal installer never creates or promotes a privileged account. Register an ordinary account in the application, stop the application, then run the explicit administrator procedure with that registered email:

```powershell
sqlcmd -S 'localhost\SQLEXPRESS' -d DiveMarketplaceDb -E -C -I -b `
  -v DatabaseName=DiveMarketplaceDb AdminEmail='registered@example.com' `
  -i .\Database\Admin\PromoteUserToAdmin.sql
```

Sign out and sign in again so the authentication cookie receives the new role. Restrict access to this script and to migration credentials.

## Tests

Tests never target `DiveMarketplaceDb`. The runner creates a unique `DiveMarketplaceTest_<run-id>` database, installs and verifies the schema, runs the suite, and drops only that database during teardown.

The suite covers database-target isolation, clean and idempotent installation, authentication lockout, CSRF and rate limiting, administrator and cross-center authorization, account deactivation, reservation ownership and state transitions, per-request participant limits under concurrency, notification recipients, currency-separated revenue, and gallery upload/delete ownership.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Tests\Run-Tests.ps1 `
  -AdminConnectionString 'Server=localhost\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
```

Results and coverage are written to `TestResults/Runs/<run-id>/` and are ignored by Git. A missing, ambiguous or operational test target fails closed.

Run the destructive-path backup/restore regression only against a named local SQL Server instance. It creates a unique `DiveMarketplaceRestore_<run-id>` database and temporary backup, verifies a real restore, then removes both in `finally` cleanup:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Tests\Run-BackupRestoreTest.ps1 `
  -ServerInstance 'localhost\SQLEXPRESS' `
  -BackupDirectory 'C:\Program Files\Microsoft SQL Server\MSSQL17.SQLEXPRESS\MSSQL\Backup' `
  -TrustServerCertificate
```

`-TrustServerCertificate` is limited to this explicitly local disposable test. Encryption remains enabled; Production must validate its SQL Server certificate.

## Build and publish

```powershell
dotnet build .\Tests\DiveMarketplace.Tests.csproj -c Release --no-restore
dotnet publish .\DiveMarketplace.csproj -c Release --no-restore `
  -o .\artifacts\publish -p:UseAppHost=false
```

The publish output includes versioned SQL installation resources but excludes PowerShell operational scripts, test source, test results and local secrets.

## Production configuration

Set these values through the host's secret/configuration system:

- `ConnectionStrings__DefaultConnection`: TLS-valid, least-privilege SQL login; do not use `sa` or `TrustServerCertificate=True`.
- `AllowedHosts`: explicit semicolon-separated host names. Docker deployments must include `localhost` for the built-in container health check as well as the real public host name.
- `DataProtection__KeysPath`: durable restricted storage shared by relevant replicas.
- `ForwardedHeaders__Enabled` and `ForwardedHeaders__KnownProxies__0...`: enable only behind explicitly trusted proxies.
- `Business__TimeZoneId`: the reservation business date zone; the default is `Europe/Istanbul`.

Production startup rejects missing/unsafe database configuration, wildcard hosts and missing Data Protection key storage. Apply database migrations as a separate authorized step; the web process does not auto-create or auto-migrate the database.

### Docker

Copy `.env.example` to the untracked `.env`, replace every placeholder, and provide a SQL connection whose certificate validates inside the container.

The Docker build is pinned to SDK 10.0.300 to match `global.json`. The configuration was locally verified with Docker Engine 29.9.3, Docker Desktop 4.100.1 and Docker Compose 5.7.1.

```powershell
docker compose --env-file .env config --quiet
docker compose --env-file .env build --pull
docker compose --env-file .env up -d
docker compose --env-file .env ps
```

The container runs as a non-root user, has a read-only root filesystem, persists Data Protection keys, binds the application port to loopback by default and exposes liveness/readiness endpoints at `/health/live` and `/health/ready`. Keep `localhost` in `DIVEMARKETPLACE_ALLOWED_HOSTS`; the image health check requests `http://localhost:8080/health/live`.

The Compose volume provides key persistence but does not configure a Data Protection XML encryptor. Restrict and encrypt that volume at the hosting layer, or add certificate/key-vault-backed key protection appropriate to the target platform before production deployment.

Compose does not provision SQL Server. The configured SQL Server must be reachable from the container through a private network, and its CA must be trusted by the container. Keep `Encrypt=True` and `TrustServerCertificate=False`; do not publish the SQL port to a public interface. The runtime login needs only application data permissions, while installation and migrations use a separate privileged credential.

Create the runtime SQL login through the deployment platform or DBA process, grant only the required data permissions, and use a separate privileged credential for installation and upgrades. Do not pass production passwords through SQLCMD variables or command-line arguments.

## Backup, restore and rollback

Backups must be outside the repository and accessible to the SQL Server service account.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Database\Backup-Database.ps1 `
  -ServerInstance 'localhost\SQLEXPRESS' -DatabaseName DiveMarketplaceDb `
  -BackupPath 'C:\DatabaseBackups\DiveMarketplaceDb-before-release.bak' `
  -TrustServerCertificate
```

The backup script uses `COPY_ONLY` and `CHECKSUM`, then performs `RESTORE VERIFYONLY`. To rehearse a restore, use disposable infrastructure. Restoring the development database is destructive and requires an exact confirmation:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Database\Restore-Database.ps1 `
  -ServerInstance 'localhost\SQLEXPRESS' -DatabaseName DiveMarketplaceDb `
  -ConfirmDatabaseName DiveMarketplaceDb `
  -BackupPath 'C:\DatabaseBackups\DiveMarketplaceDb-before-release.bak' `
  -TrustServerCertificate -Confirm
```

Before deployment, take and verify a backup, apply migrations, verify `/health/ready`, and retain the previous application image/package. Code rollback does not reverse schema changes; for an incompatible database change, restore the verified backup only after stopping writes and accepting loss of post-backup changes.

## Repository and release hygiene

- `.env`, secrets, database files, backups, Data Protection keys, build output and test artifacts are ignored.
- `packages.lock.json` files make package restore reproducible.
- `.github/workflows/ci.yml` performs locked restore, Release build, isolated SQL tests, publish and container build. After publication, it runs automatically for pull requests and pushes to `main`; keeping the file only in the local repository triggers nothing.
- The initial release database contains only schema migration history and approved reference categories.
- Do not commit operational users, password hashes, customer media, reservations or exported database content.

## Known product limitations

This first release does not include online payment, password-reset email delivery, external monitoring, legal-policy customization or automated off-host backup scheduling. `MaxParticipants` is the maximum party size for one reservation request; it is not a shared seat-inventory or availability calendar. Google Maps, external partner websites and WhatsApp navigation require network access and are governed by those providers. Capacity, real proxy/TLS configuration and restore timing must still be validated in the intended hosting environment.
