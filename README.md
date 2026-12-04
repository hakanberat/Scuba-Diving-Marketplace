# Scuba Diving Marketplace

![CI](https://github.com/hakanberat/Scuba-Diving-Marketplace/actions/workflows/ci.yml/badge.svg)
![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![C%23](https://img.shields.io/badge/C%23-ASP.NET_Core-239120)
![Database](https://img.shields.io/badge/Database-SQL_Server-CC2927)
![Docker](https://img.shields.io/badge/Docker-Enabled-2496ED)
![CI/CD](https://img.shields.io/badge/CI%2FCD-Enabled-2EA44F)
![Platform](https://img.shields.io/badge/Platform-Linux-FCC624)

A full-stack scuba diving marketplace built with **C#, .NET 10, ASP.NET Core MVC, Dapper and Microsoft SQL Server**, connecting divers with diving centers through activity discovery, reservation management and centralized administration.

The project incorporates application security, automated testing, containerized infrastructure, continuous integration and deployment, cryptographic image provenance verification, automated database backups and application rollback mechanisms.

Developed by Hakan Berat Demircan, combining software engineering with professional experience in scuba diving and dive center management.

---

## Features

### Visitors

- Browse diving activities and diving centers.
- Filter and discover available activities.
- View activity descriptions, prices and diving center profiles.
- Explore instructor profiles, photo galleries and map locations.

### Customers

- Register and manage personal accounts.
- Browse activities and submit reservation requests.
- Specify reservation contact preferences.
- Track reservation status.
- Cancel eligible reservations.
- Receive application notifications.

### Diving Centers

- Submit diving center applications.
- Manage authorized diving center profiles.
- Manage instructors and activity listings.
- Upload and manage photo galleries.
- Process customer reservation requests.
- Manage reservation statuses and notifications.

### Administrators

- Review and approve diving center applications.
- Manage user accounts and permissions.
- Assign diving center access.
- Manage approved activity categories.
- Control listing visibility.
- Monitor administrative and security-related operations.

## Technology Stack

| Category | Technologies |
|---|---|
| Programming Language | C# |
| Framework | .NET 10, ASP.NET Core MVC |
| Frontend | Razor Views, HTML5, CSS3, JavaScript, Bootstrap |
| Database | Microsoft SQL Server |
| Data Access | Dapper, Microsoft.Data.SqlClient |
| Authentication | ASP.NET Core Cookie Authentication |
| Authorization | Role-Based Access Control |
| Password Security | ASP.NET Core PasswordHasher |
| Testing | xUnit, Unit Tests, SQL Server Integration Tests, HTTP Smoke Tests |
| Containerization | Docker, Docker Compose |
| Operating System | Windows, Ubuntu Linux |
| Reverse Proxy | Caddy |
| Secure Networking | Tailscale, UFW |
| Continuous Integration | GitHub Actions |
| Container Registry | GitHub Container Registry (GHCR) |
| Continuous Deployment | Automated Pull-Based Deployment |
| Supply Chain Security | GitHub Artifact Attestations, SHA-256 Image Digests |
| Vulnerability Scanning | Trivy, NuGet Security Auditing |
| Automation | Bash, PowerShell, Systemd |
| Version Control | Git, GitHub |

## System Architecture

The application follows a service-based ASP.NET Core MVC architecture with dedicated controllers, services, data access components, models and view models.

```mermaid
flowchart TD
    Client[Web Browser]
    Proxy[Caddy / Tailscale Serve]
    Web[ASP.NET Core MVC]
    Controllers[Controllers]
    Services[Application Services]
    Data[Dapper Data Access]
    SQL[(SQL Server)]
    Storage[(Persistent Docker Storage)]
    Backup[Automated Database Backups]

    Client -->|HTTPS| Proxy
    Proxy --> Web
    Web --> Controllers
    Controllers --> Services
    Services --> Data
    Data -->|Encrypted SQL Connection| SQL
    SQL --> Storage
    SQL --> Backup
```

The web application and SQL Server operate in separate containers. Database communication takes place through a private Docker network using encrypted connections and certificate validation.

## Project Structure

```text
Scuba-Diving-Marketplace/
|
|-- .github/
|   `-- workflows/
|       `-- ci.yml
|
|-- Configuration/
|-- Controllers/
|-- Data/
|-- Database/
|   |-- Admin/
|   |-- Migrations/
|   |-- ReferenceData/
|   |-- 000_CreateDatabase.sql
|   |-- Install-Database.ps1
|   |-- Backup-Database.ps1
|   |-- Restore-Database.ps1
|   |-- Reset-Database.ps1
|   `-- VerifyDatabase.sql
|
|-- Models/
|-- Properties/
|-- Services/
|-- Tests/
|   |-- Integration/
|   |-- Unit/
|   |-- Run-Tests.ps1
|   `-- Run-BackupRestoreTest.ps1
|
|-- ViewModels/
|-- Views/
|-- wwwroot/
|-- .dockerignore
|-- .env.example
|-- .gitattributes
|-- .gitignore
|-- appsettings.json
|-- appsettings.Development.json
|-- appsettings.Production.json
|-- appsettings.Testing.json
|-- compose.yaml
|-- DiveMarketplace.csproj
|-- Dockerfile
|-- global.json
|-- packages.lock.json
|-- Program.cs
`-- README.md
```

## Application Security

The application implements multiple security controls at the authentication, authorization, application, database and infrastructure levels.

### Authentication and Authorization

- Cookie-based authentication.
- Secure password hashing.
- Role-based access control.
- Account lockout and login rate limiting.
- Antiforgery token validation.
- Server-side resource ownership validation.
- Cross-center access restrictions.
- Administrator privilege management.
- Account deactivation and session validation.
- Explicit first-administrator promotion.

### Application and Database Security

- Parameterized SQL queries through Dapper.
- Server-side input validation.
- Server-side reservation price calculation.
- Reservation ownership verification.
- Controlled reservation state transitions.
- Concurrent reservation validation.
- Image upload signature and file size validation.
- Restricted database runtime permissions.
- Separate database administration credentials.
- SQL Server TLS encryption and certificate validation.

### Infrastructure Security

- HTTPS access.
- HSTS in production.
- UFW firewall.
- Private Tailscale networking.
- Non-root application containers.
- Read-only application container filesystem.
- Private Docker database network.
- Persistent Data Protection keys with restricted filesystem permissions.
- Environment-based production secrets.
- SHA-256 container image identification.
- Cryptographic container image provenance verification.
- Dependency and container vulnerability scanning.

## Database Architecture

Microsoft SQL Server provides persistent storage for application data, user accounts, diving centers, activities, reservations, notifications and uploaded gallery content.

Database installation is managed through versioned SQL scripts rather than Entity Framework migrations.

| Component | Responsibility |
|---|---|
| Create Database | Creates the required database |
| Install Database | Applies schema and reference data |
| Migrations | Version-controlled schema changes |
| Reference Data | Approved activity categories |
| Verify Database | Validates database structure |
| Promote User | Explicit administrator authorization |
| Backup Database | Creates and verifies database backups |
| Restore Database | Controlled database recovery |
| Reset Database | Explicit database reset operations |

The initial database installation contains:

- 12 application and infrastructure tables.
- Versioned schema migration history.
- 14 approved activity categories.
- No predefined administrator accounts.
- No sample users or operational records.
- No default passwords.

Database migrations are performed separately from application deployment to prevent uncontrolled production schema changes.

## Getting Started

### Prerequisites

- .NET SDK 10.0.300 or a compatible patch version accepted by `global.json`.
- Microsoft SQL Server 2019 or later.
- SQL Server Express for local development.
- Microsoft `sqlcmd` with ODBC Driver 18 support.
- PowerShell 7 or Windows PowerShell 5.1.
- Git.
- Docker and Docker Compose for containerized deployment.

### 1. Clone the Repository

```bash
git clone https://github.com/hakanberat/Scuba-Diving-Marketplace.git
cd Scuba-Diving-Marketplace
```

### 2. Restore Dependencies

```powershell
dotnet restore .\Tests\DiveMarketplace.Tests.csproj --locked-mode
```

Dependency lock files provide reproducible NuGet package restoration.

### 3. Install the Database

Run the database installation script against a local SQL Server Express instance:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Database\Install-Database.ps1 `
  -ServerInstance 'localhost\SQLEXPRESS' `
  -DatabaseName 'DiveMarketplaceDb' `
  -TrustServerCertificate
```

The installer creates the required database schema and approved reference categories without creating operational records or administrator accounts.

`TrustServerCertificate` is intended for local development environments. Production connections must validate the SQL Server certificate.

### 4. Configure the Database Connection

The development environment supports Windows Authentication.

To override the development connection string using .NET User Secrets:

```powershell
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' `
  'Server=localhost\SQLEXPRESS;Database=DiveMarketplaceDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
```

Production credentials must not be committed to the repository.

### 5. Run the Application

```powershell
dotnet run --project .\DiveMarketplace.csproj --launch-profile https
```

Development endpoints:

```text
HTTPS: https://localhost:7135
HTTP:  http://localhost:5258
```

## Initial Administrator Setup

The application does not ship with a predefined administrator account or password.

Register a standard account through the application. Stop the application and explicitly promote the registered account using the administrator SQL script:

```powershell
sqlcmd -S 'localhost\SQLEXPRESS' -d DiveMarketplaceDb -E -C -I -b `
  -v DatabaseName=DiveMarketplaceDb AdminEmail='registered@example.com' `
  -i .\Database\Admin\PromoteUserToAdmin.sql
```

Restart the application and sign in with the promoted account.

Administrator promotion and database administration scripts must be restricted to authorized operators.

## Testing and Quality Assurance

The project includes automated unit tests, SQL Server integration tests and HTTP application smoke tests.

### Test Coverage Areas

- Database installation and migration consistency.
- Database target isolation.
- Authentication and account lockout.
- Rate limiting and antiforgery protection.
- Administrator authorization.
- Cross-center access restrictions.
- Account deactivation.
- Reservation ownership.
- Reservation state transitions.
- Concurrent reservation validation.
- Participant limits.
- Notification recipient validation.
- Currency-separated financial calculations.
- Gallery upload validation and ownership.
- Local media policies.

The automated test suite uses dedicated temporary test databases and never targets the operational `DiveMarketplaceDb` database.

### Run Automated Tests

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Tests\Run-Tests.ps1 `
  -AdminConnectionString 'Server=localhost\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
```

The test runner creates an isolated database, installs the schema, executes the test suite and removes only the temporary database during teardown.

Test results and coverage reports are stored locally under:

```text
TestResults/Runs/<run-id>/
```

Generated test artifacts are excluded from Git.

### Validation Results

| Validation | Result |
|---|---|
| Automated Test Suite | 31 tests passed |
| Line Coverage | 34.63% |
| Release Build | Successful |
| Independent Source Installation | Successful |
| Database Installation | Successful |
| Database Backup and Restore | Successful |
| Docker Image Build | Successful |
| GitHub Actions CI | Successful |
| GHCR Image Publication | Successful |
| Image Provenance Verification | Successful |
| Automated Production Deployment | Successful |
| End-to-End CI/CD Validation | Successful |

These results represent completed validation runs and may change as the project evolves.

## Build and Publish

Build the application and test project in Release mode:

```powershell
dotnet build .\Tests\DiveMarketplace.Tests.csproj -c Release --no-restore
```

Publish the application:

```powershell
dotnet publish .\DiveMarketplace.csproj -c Release --no-restore `
  -o .\artifacts\publish -p:UseAppHost=false
```

The published application includes the required versioned SQL resources while excluding test source files, test results, local secrets and operational PowerShell scripts.

## Docker Deployment

The project includes a multi-stage Dockerfile and a production-oriented Docker Compose configuration.

### Container Features

- Multi-stage build.
- Official Microsoft .NET SDK and ASP.NET Core runtime images.
- Non-root execution.
- Read-only root filesystem.
- Persistent Data Protection storage.
- Environment-based configuration.
- Built-in container health checks.
- Private database connectivity.
- Restricted host port binding.

### Run with Docker Compose

Create a local environment file:

```powershell
Copy-Item .env.example .env
```

Configure the environment variables, database connection and allowed hosts before starting the containers.

```powershell
docker compose --env-file .env config --quiet

docker compose --env-file .env build --pull

docker compose --env-file .env up -d

docker compose --env-file .env ps
```

The Compose configuration expects a separately provisioned SQL Server instance with a trusted TLS certificate and a restricted application login.

The SQL Server port should not be publicly exposed.

## Production Configuration

Production settings are supplied through environment variables and protected host configuration.

| Environment Variable | Purpose |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | Application environment |
| `ASPNETCORE_HTTP_PORTS` | Internal application port |
| `ConnectionStrings__DefaultConnection` | Encrypted SQL Server connection |
| `AllowedHosts` | Explicitly permitted hostnames |
| `DataProtection__KeysPath` | Persistent Data Protection storage |
| `ForwardedHeaders__Enabled` | Reverse proxy support |
| `ForwardedHeaders__KnownProxies__0` | Trusted reverse proxy address |
| `Business__TimeZoneId` | Application business timezone |

Production database connections use encryption and certificate validation:

```text
Server=<sql-host>,1433;
Database=DiveMarketplaceDb;
User ID=<application-user>;
Password=<secret>;
Encrypt=True;
TrustServerCertificate=False;
```

The application uses a restricted database runtime account instead of the SQL Server system administrator account.

Production startup validates critical configuration settings. Database migrations require a separate authorized operation.

Data Protection keys are persisted in a restricted volume. The hosting environment is responsible for additional encryption-at-rest protection where required.

## Continuous Integration and Deployment

The project implements an automated CI/CD pipeline using GitHub Actions, GitHub Container Registry and an Ubuntu Linux deployment host.

```mermaid
flowchart TD
    Dev[Development Environment]
    Git[GitHub Repository]
    CI[GitHub Actions CI]
    Test{Build and Tests}
    Build[Docker Image Build]
    Registry[GitHub Container Registry]
    Attest[Image Provenance Attestation]
    Server[Ubuntu Deployment Host]
    Verify{Verify Image Provenance}
    Deploy[Deploy New Container]
    Health{Health Checks}
    Success[New Version Running]
    Rollback[Restore Previous Version]

    Dev -->|Git Push| Git
    Git --> CI
    CI --> Test
    Test -->|Passed| Build
    Test -->|Failed| Stop[Stop Pipeline]
    Build --> Registry
    Registry --> Attest
    Attest --> Server
    Server --> Verify
    Verify -->|Valid| Deploy
    Verify -->|Invalid| Reject[Reject Deployment]
    Deploy --> Health
    Health -->|Healthy| Success
    Health -->|Unhealthy| Rollback
```

### Continuous Integration

GitHub Actions automatically executes the following operations for pull requests and pushes to the main branch:

1. Source code checkout.
2. .NET SDK configuration.
3. Locked NuGet dependency restoration.
4. Release build.
5. Isolated SQL Server test environment.
6. Automated unit and integration tests.
7. Code coverage collection.
8. Application publishing.
9. Docker image build verification.
10. Test artifact publication.

Failed CI jobs prevent the subsequent container publication job from running.

### GitHub Container Registry

Successful pushes to the main branch trigger the container publication workflow.

The published container images are available through:

[GitHub Container Registry — Scuba Diving Marketplace](https://github.com/hakanberat/Scuba-Diving-Marketplace/pkgs/container/scuba-diving-marketplace)

```text
ghcr.io/hakanberat/scuba-diving-marketplace
```

Images are tagged using the corresponding Git commit SHA and deployed using immutable SHA-256 digests.

### Container Image Provenance

The publication workflow generates cryptographically signed build provenance attestations.

The deployment host verifies:

- Expected GitHub repository.
- Expected workflow identity.
- Main branch source reference.
- Exact source commit.
- Container image digest.
- GitHub-hosted runner environment.
- Cryptographic attestation signature.

Images that fail verification are not deployed.

### Continuous Deployment

The Ubuntu deployment host uses a pull-based deployment mechanism.

A Systemd timer checks for eligible application updates every five minutes.

The deployment process:

1. Checks the current main branch commit.
2. Confirms successful CI and image publication.
3. Resolves the container image digest.
4. Verifies the image provenance.
5. Pulls the verified container image.
6. Configures the trusted SQL Server CA certificate.
7. Retains the previous application container.
8. Starts the new application container.
9. Validates application and database health.
10. Restores the previous application version if deployment health checks fail.

The deployment host does not run a GitHub self-hosted runner.

Production credentials, server configuration, deployment scripts and private infrastructure details remain outside the public repository.

## Production Infrastructure

The application has been deployed and validated on a dedicated Ubuntu Linux host.

| Infrastructure Component | Implementation |
|---|---|
| Operating System | Ubuntu Linux |
| Container Runtime | Docker Engine |
| Application Hosting | ASP.NET Core Container |
| Database Hosting | SQL Server Container |
| Reverse Proxy | Caddy |
| Secure Remote Access | Tailscale |
| Host Firewall | UFW |
| Database Communication | Private Docker Network and TLS |
| Persistent Storage | Docker Volumes |
| Deployment Automation | Bash and Systemd |
| Database Backups | Scheduled Systemd Service |
| Application Monitoring | Scheduled Health Checks |
| Container Security Scanning | Trivy |
| Container Distribution | GHCR |

The application and database containers operate independently, allowing application updates without replacing the database or its persistent storage.

## Health Checks and Monitoring

The application exposes dedicated health endpoints:

| Endpoint | Purpose |
|---|---|
| `/health/live` | Application process availability |
| `/health/ready` | Application and database readiness |

Docker uses the liveness endpoint to monitor the running application container.

The production host executes scheduled readiness checks every five minutes.

Health checks are also integrated into the deployment process to validate newly deployed application versions.

Application and deployment logs are available through Docker and Systemd Journal.

## Vulnerability Management

The project incorporates dependency auditing and container image vulnerability scanning.

Security scanning covers:

- NuGet package dependencies.
- Application container images.
- SQL Server container images.
- Caddy reverse proxy images.
- Operating system packages.
- Supported runtime and library components.

Trivy is used to identify known high and critical severity vulnerabilities in container images.

Identified infrastructure findings are evaluated against available upstream image updates. Security scanning complements application testing and does not replace ongoing security maintenance.

## Automated Database Backups

The production environment performs automated SQL Server database backups every day at 03:00, using the Europe/Istanbul timezone.

The backup process includes:

- SQL Server `COPY_ONLY` backups.
- Backup checksums.
- `RESTORE VERIFYONLY` validation.
- SHA-256 file integrity verification.
- Timestamped backup filenames.
- Restricted backup file permissions.
- Storage outside the public repository.
- Temporary backup file cleanup.

Database backups are independent of application deployment.

### Manual Database Backup

For a local Windows SQL Server installation:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Database\Backup-Database.ps1 `
  -ServerInstance 'localhost\SQLEXPRESS' `
  -DatabaseName DiveMarketplaceDb `
  -BackupPath 'C:\DatabaseBackups\DiveMarketplaceDb-before-release.bak' `
  -TrustServerCertificate
```

## Disaster Recovery and Rollback

The project includes controlled database restoration and application rollback mechanisms.

### Database Recovery

A production database backup has been restored successfully into an isolated SQL Server container.

Recovery validation includes:

- Successful SQL Server database restoration.
- `DBCC CHECKDB` integrity verification.
- Database table verification.
- Migration history verification.
- Reference data verification.

The restore validation environment operates independently of the production database.

### Local Backup and Restore Regression Test

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Tests\Run-BackupRestoreTest.ps1 `
  -ServerInstance 'localhost\SQLEXPRESS' `
  -BackupDirectory 'C:\Program Files\Microsoft SQL Server\MSSQL17.SQLEXPRESS\MSSQL\Backup' `
  -TrustServerCertificate
```

The test creates a temporary database and backup, performs a real restore and removes the temporary resources.

### Controlled Database Restore

Restoring an existing operational database is a destructive operation and requires explicit confirmation.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Database\Restore-Database.ps1 `
  -ServerInstance 'localhost\SQLEXPRESS' `
  -DatabaseName DiveMarketplaceDb `
  -ConfirmDatabaseName DiveMarketplaceDb `
  -BackupPath 'C:\DatabaseBackups\DiveMarketplaceDb-before-release.bak' `
  -TrustServerCertificate -Confirm
```

### Application Rollback

The automated deployment mechanism retains the previous application version and attempts to restore it when deployment health checks fail.

Application rollback preserves the existing SQL Server container, database storage and persistent Data Protection keys.

Database schema changes are managed independently. Application rollback does not automatically reverse database migrations.

## Repository Security and Release Management

The repository contains application source code, database installation resources, automated tests and build configuration.

The following resources are excluded from version control:

- Database backups and operational database files.
- Production credentials.
- GitHub access tokens.
- Environment secret files.
- Private certificates and encryption keys.
- Data Protection key files.
- Generated build output.
- Local test results and coverage reports.
- Production customer and operational data.

NuGet dependency lock files are included to support reproducible builds.

Versioned releases are available through:

[GitHub Releases](https://github.com/hakanberat/Scuba-Diving-Marketplace/releases)

## Current Scope

The platform focuses on diving activity discovery, reservation requests, diving center management and administrative operations.

Reservation participant limits apply to individual requests rather than a shared real-time seat inventory.

Online payments and password-reset email delivery are outside the current application scope.

Google Maps, external partner websites and WhatsApp navigation are intentional external integrations. Standard application interface assets are bundled locally.

The deployed environment uses private network access. Public internet exposure is not required for application deployment or remote administration.

## Engineering Highlights

This project demonstrates practical implementation of:

- Full-stack web application development.
- ASP.NET Core MVC architecture.
- Relational database design and SQL programming.
- Secure authentication and authorization.
- Concurrent business operation validation.
- Automated software testing.
- Version-controlled database installation.
- Reproducible application builds.
- Docker containerization.
- Linux server administration.
- Secure database networking.
- Continuous integration and deployment.
- Container supply chain verification.
- Automated database backup and recovery.
- Application health monitoring.
- Deployment rollback mechanisms.

## Author

**Hakan Berat Demircan**

Software Developer | IT Specialist | PhD in Tourism Management | PADI IDC Staff Instructor

[GitHub Profile](https://github.com/hakanberat)

[Portfolio](https://hakanberat.github.io)
