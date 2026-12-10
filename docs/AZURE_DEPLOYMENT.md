# Azure staging deployment guide

The repository is not deployed automatically. Use a team-owned, authorized Azure subscription. Review costs and quotas with the subscription owner before creating resources. The steps below are for a private staging instance using only synthetic test data; production access and real clinical data require separate approval and review.

## Build and package

From the repository root with .NET 10 installed:
```powershell
dotnet restore MediCare.Web/MediCare.Web.csproj
dotnet publish MediCare.Web/MediCare.Web.csproj -c Release -o ./artifacts/medicare
```

Review the published files for sensitive configuration. Never package secrets files, SQL backups or local patient documents.

## Azure resources

1. In the Azure portal, create an approved resource group, App Service (.NET 10 on Windows or Linux), and a separate Azure SQL database. Restrict access to the staging app and database. Do not expose a local SQL Server to the internet.
2. Configure encrypted database connectivity, ideally using an approved managed identity or securely managed connection string. Use a privileged migration identity only for schema changes; the running app should have least-privilege access.
3. In App Service environment variables set ASPNETCORE_ENVIRONMENT=Production, ConnectionStrings__DefaultConnection, and AdminSettings__Email. Use secret-store references where available. Keep DemoData__Password unset.
4. Configure private durable FileStorage__RootPath, HTTPS, WebSockets/SignalR support, logging and backups. Review email/SMS settings separately. Keep background reminders disabled until validated.
5. Apply the three existing EF Core migrations to the new Azure SQL database using an authorized migration process before starting the app. Review generated SQL first:
```powershell
# Visual Studio Package Manager Console (generates a script; does not apply it)
Script-Migration -Idempotent -Project MediCare.Data -StartupProject MediCare.Web -Output ./medicare-migrations.sql
```
6. Publish using Visual Studio's Azure App Service publish target or the approved GitHub Deployment Center workflow. Use the authorized Azure identity; do not commit publish profiles or credentials.
7. Verify application startup, then securely provision a staging administrator. The ordinary bootstrap admin is inactive, unconfirmed and has no password. There is no automated production-admin activation procedure in this version. Do not expose the app for general access until the provisioning, access-control and smoke-test requirements are satisfied.
8. Verify the release checklist. Record the deployed URL, commit SHA, database migration status and rollback plan.

## CI scope

The MediCare CI workflow builds the application, runs an explicit subset of isolated tests and checks publishing. It does not run the SQL integration suite or deploy to Azure. Run the complete 46-test suite against the separately provisioned local MediCareTestDB. A CI run is successful only after GitHub Actions reports success.

## Official references

- https://learn.microsoft.com/azure/app-service/tutorial-dotnetcore-sqldb-app
- https://learn.microsoft.com/azure/app-service/deploy-github-actions
- https://learn.microsoft.com/azure/app-service/configure-common
