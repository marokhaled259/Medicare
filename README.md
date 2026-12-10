# MediCare — Clinic Management & Appointment System

MediCare is an ASP.NET Core MVC application for a clinic's patients, clinicians and administrators. The integrated application uses a layered architecture, SQL Server persistence, and role-based access.

## Features

| Role | Main workflows |
| --- | --- |
| Visitor | Browse specialties, search doctors, view doctor details and clinic branches |
| Patient | Register, manage profile, book/reschedule/cancel visits, review medical history and prescriptions, manage notifications |
| Doctor | Dashboard, appointment status management, calendar, profile, working hours, vacations, certificates, medical records and prescriptions |
| Admin | Dashboard and analytics, doctor approvals, user management, appointments, clinic settings, branches, revenue reports and exports |

The solution includes Chart.js, FullCalendar and a SignalR notification hub. Email and SMS delivery require external provider configuration. Completed visit fees are reported as revenue; the application does not establish proof of payment.

## Technology and architecture

- .NET 10 / ASP.NET Core MVC and Razor, Bootstrap, JavaScript
- Entity Framework Core, SQL Server, ASP.NET Core Identity
- Repository and Unit of Work patterns, service layer and DTOs
- SignalR, Chart.js, FullCalendar, QuestPDF and xUnit

| Project | Responsibility |
| --- | --- |
| MediCare.Data | Entities, EF Core mappings, migrations, repositories and seed data |
| MediCare.Services | Business rules, authorization checks, DTOs, reporting and notification services |
| MediCare.Web | MVC controllers/views, API endpoints, static assets and application configuration |
| MediCare.Tests | Unit and SQL Server integration tests |

## Run locally

Requirements: .NET 10 SDK, a compatible Visual Studio installation (or dotnet CLI), SQL Server and a local SQL login with permission to create/update development databases. Run the following from the repository root. The commands use PowerShell; substitute your own local values.

```powershell
dotnet restore
dotnet user-secrets init --project MediCare.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=MediCareDB;Trusted_Connection=True;TrustServerCertificate=True;" --project MediCare.Web
dotnet user-secrets set "AdminSettings:Email" "local-admin@example.test" --project MediCare.Web
```

If the project already has a UserSecretsId, keep it. Do not commit local credentials or share the secrets file. Use a different admin bootstrap email from the reserved demo accounts below.

Back up an existing database first. In Visual Studio Package Manager Console:

```powershell
Update-Database -Project MediCare.Data -StartupProject MediCare.Web
```

Use the existing migrations; do not create duplicate migrations. Set MediCare.Web as the startup project and run the HTTPS launch profile (F5), or:

```powershell
dotnet run --project MediCare.Web --launch-profile https
```

Open the HTTPS URL printed in the console (the checked-in profile uses https://localhost:7190). The application home is /; Swagger is not a required startup route.

### Optional fictional demo data

Use a separate local development database containing no real patient data. Set an original strong password (uppercase, lowercase, digits and a special character) using User Secrets:

```powershell
dotnet user-secrets set "DemoData:Password" "<YOUR_LOCAL_DEMO_PASSWORD>" --project MediCare.Web
```

Restart the app in Development. The seeder creates six fictional doctors, one patient, one admin, historical demo visits and an illustrative branch. The accounts are:

- admin@medicare-demo.test
- patient@medicare-demo.test
- doctor1@medicare-demo.test through doctor6@medicare-demo.test

All newly seeded accounts use the supplied password. Re-running the seed does not reset existing passwords. The ordinary AdminSettings bootstrap creates an inactive, unconfirmed admin without a password; it is not a usable login until securely provisioned. Do not activate demo accounts or demo data in production. Removing the configuration stops future demo seeding; it does not delete existing demo data.

```powershell
dotnet user-secrets remove "DemoData:Password" --project MediCare.Web
```

### Tests

SQL integration tests use localhost / MediCareTestDB, separate from the application database. Existing fixtures must be present (including the legacy test doctor and patient, roles, clinic settings and schedules). A fresh schema alone does not create these fixtures; automated provisioning is not included in this release.

Apply the migrations to the test database using Package Manager Console:

```powershell
Update-Database -Project MediCare.Data -StartupProject MediCare.Web -Connection "Server=localhost;Database=MediCareTestDB;Trusted_Connection=True;TrustServerCertificate=True;"
```

Then run Test > Run All Tests or:

```powershell
dotnet test MediCare.Tests
```

The developer reported 46/46 tests passing on the integrated local setup on 2026-12-10. A previous run encountered a transient database save failure; if it recurs, investigate the SQL inner exception and test isolation rather than skipping assertions.

## Local verification and handoff

The developer subsequently reported **39/39 HTTP smoke checks passing**, with no failures, on the merged local demo setup. See [local verification](docs/LOCAL_VERIFICATION.md), [user manual](docs/USER_MANUAL.md), and [team handoff](docs/TEAM_HANDOFF.md). The 46 automated tests and 39 HTTP checks are separate suites, not proof of complete end-to-end coverage.

## Configuration and deployment

Production configuration must be supplied through environment variables or an approved secret store, not source control. See [release and smoke-test checklist](docs/RELEASE_CHECKLIST.md) for configuration keys and outstanding verification. Cloud deployment, production security review and external provider end-to-end testing are separate from the local demo.

Integrated code: PR [#6](https://github.com/marokhaled259/Medicare/pull/6), merged into develop.

### Notification setup

Local Development with the optional demo password now defaults to enabling the in-app reminder worker when no explicit override is supplied. The worker runs only while the application is running, starts after 30 seconds, and checks every 15 minutes; it selects confirmed visits within the configured reminder window (default 24 hours). New demo users have external delivery disabled. Use only an isolated fictional local database; never enable live providers for demo accounts. An explicit `Notifications:EnableBackgroundReminders=false` still disables the worker. Production and ordinary development remain opt-in. See [notification setup and verification](docs/NOTIFICATION_SETUP.md) for provider prerequisites and safe testing.
