# DishDrop

A food-delivery diploma project using ASP.NET Core MVC, EF Core, and SQL Server.
Roles: Customer, Restaurant (owner), Courier, and Admin. The permitted initial combinations are described in the specification; the current Identity model does not yet restrict them.

Current status: a layered structure and initial business schema with migrations,
an explicit seeder, and SQL Server integration tests. There is an MVC template and Identity UI;
Customer registration/login/logout use a focused Core account service; restaurant CRUD, checkout and courier workflows are not implemented.

## Current and upcoming

The newly agreed scope from the two Word documents (16.11.2026) is a simple initial working version: Sofia and 24 areas, one owner/one restaurant, categories/dishes with one price, a common restaurant fee, cash payment, and the necessary history. Simplification has not yet been applied. The code and commands below continue to use the current broader schema and old demo catalog.

| Document | What it defines |
| --- | --- |
| [AGENTS.md](AGENTS.md) | Rules for working on one assigned task and boundaries for Codex |
| [Architecture](docs/architecture.md) | Actual folders, dependencies, style, and clearly marked future examples |
| [Specification](docs/project-specification.md) | Agreed initial working version, permissions, criteria, and open questions |
| [Development plan](docs/development-plan.md) | Factual foundation, school Stage 1, and small dependent tasks |
| [Database plan](docs/database-change-plan.md) | Plan for safe schema/data transformation; not an executed migration |
| [Approved target model](docs/database-target-model.md) | 21 business + 7 Identity tables; upcoming structure and a specific preparatory task |
| [Current database](docs/database.md) and [ER diagrams](docs/database-diagram.md) | The actual current model, not the future simplified schema |
| [Future enhancements](docs/future-improvements.md) | Deferred ideas, each only after a separate assignment |

School Stage 1 (concept and technical foundation) is distinct from the initial working version. Prepared documents do not mean consultant approval, provided access, or a finished product.

## Structure

One solution: DishDrop/DishDrop.slnx. All projects are net10.0.

| Project | Responsibility |
| --- | --- |
| DishDrop.Web | MVC, Identity Razor Pages, startup/DI, and explicit seed commands |
| DishDrop.Data | ApplicationUser, entities/enums with attributes, DataConstants, Fluent API in DbContext, migrations, and seeder |
| DishDrop.Core | Account creation service and interface under Services/Accounts; depends on Data |
| DishDrop.UnitTests | xUnit project without business tests at this stage |
| DishDrop.IntegrationTests | HTTP smoke/Identity checks and isolated SQL Server schema tests |

## Requirements and startup

- .NET 10 SDK and access to NuGet.
- Visual Studio with .NET 10/.slnx support and the ASP.NET and web development workload.
- SQL Server 2019+ or Windows LocalDB; a separate SQL Server is configured for Linux tests.
- Docker is an alternative for disposable SQL Server; it is not needed with LocalDB.

The commands below run from the Git repository root (the folder containing README):

~~~powershell
dotnet restore DishDrop/DishDrop.slnx
dotnet build DishDrop/DishDrop.slnx --configuration Release --no-restore
dotnet run --project DishDrop/DishDrop.Web --launch-profile https
~~~

In Visual Studio, open DishDrop/DishDrop.slnx, set DishDrop.Web as
Startup Project, select https, and press F5. Trust the development HTTPS certificate if needed.

## Configuration and safe creation/upgrade of a local database

On DishDrop.Web → Manage User Secrets. Example with a fictitious name for a new database:

~~~json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=DishDropDevelopment;Trusted_Connection=True;MultipleActiveResultSets=true"
  }
}
~~~

Do not overwrite other secrets. For an existing database, first make a backup and
check the server/name. Web UserSecretsId is preserved; DefaultConnection is not stored in appsettings.json and is explicitly supplied through User Secrets or the environment.
Production configuration is supplied separately, for example through environment
ConnectionStrings__DefaultConnection. Passwords/keys are not stored in Git.

Install the local tool only if it is still missing (the .tools folder is ignored):

~~~powershell
dotnet tool install dotnet-ef --version 10.0.14 --tool-path .tools
$env:ASPNETCORE_ENVIRONMENT = "Development"
./.tools/dotnet-ef migrations list --project DishDrop/DishDrop.Data --startup-project DishDrop/DishDrop.Web --configuration Release --no-build --no-connect
./.tools/dotnet-ef migrations script --idempotent --project DishDrop/DishDrop.Data --startup-project DishDrop/DishDrop.Web --configuration Release --no-build --output docs/sql/initial-business-schema.sql
~~~

Review the [supplied SQL](docs/sql/initial-business-schema.sql) and
[migration description](docs/database.md) before applying it. For a new local
database, EF creates it with both migrations. For a database with the original Identity schema,
it applies only the new one, according to __EFMigrationsHistory:

~~~powershell
./.tools/dotnet-ef database update --project DishDrop/DishDrop.Data --startup-project DishDrop/DishDrop.Web --configuration Release --no-build
~~~

Do not use EnsureCreated, database drop, or migration deletion as setup.
There are no automatic migrations at startup. The existing Identity migration and
data are preserved. Old names are empty/unknown; CreatedAtUtc on upgrade
is the upgrade time, not a historical date. A duplicate non-empty NormalizedEmail
stops the migration with error 51000; do not delete/merge accounts automatically.
Resolve conflicts before applying again. The SQL script has no credentials
or USE and must run against the correct database selected in advance.

In Visual Studio Package Manager Console, with Web as Startup Project:

~~~powershell
Get-Migration -Project DishDrop.Data -StartupProject DishDrop.Web -NoConnect
Script-Migration -Idempotent -Project DishDrop.Data -StartupProject DishDrop.Web -Output docs/sql/initial-business-schema.sql
Update-Database -Project DishDrop.Data -StartupProject DishDrop.Web
~~~

Check PMC's current directory when using the relative Output path.
Identity uses ApplicationUser, standard roles and RequireUniqueEmail=true. Public registration creates only Customer and atomically saves the account/membership. Names are trimmed (2–50), email is trimmed/unique (up to 254), passwords are never trimmed (8–100, uppercase/lowercase/digit; no mandatory symbol). Confirmation must match. Duplicate email/index conflicts and SQL deadlock victims receive controlled validation responses.

RequireConfirmedAccount=false and RequireConfirmedEmail=false; registration does not set EmailConfirmed=true, generate confirmation tokens or send email. Login rejects inactive accounts and keeps Identity lockout protections. Return URLs must be local; logout is POST with antiforgery. Registration/Login are styled, accessible Bulgarian Identity pages without social-login or recovery links.

### Provision roles before manual authentication testing

The schema must already be migrated. After explicitly checking that the configured Development connection is the intended local database, run from the repository root:

~~~powershell
dotnet run --project DishDrop/DishDrop.Web --launch-profile https -- --seed-roles
~~~

This explicit, idempotent command uses the existing role seeder and creates only the four role definitions (including Customer); it does not create users, assign roles to existing accounts, seed districts/demo data or start an HTTP server. Ordinary startup and registration never provision roles. Missing Customer makes registration temporarily unavailable without creating an account. No provisioning command was run against the application database while implementing this task.

Existing accounts keep their roles/passwords/confirmation/flags/profile. Pending-block action eligibility and termination of existing sessions remain separate work: the new sign-in check uses IsActive only and does not invent an IsBlockPending login/completion policy. Existing 2FA pages remain inherited for already configured accounts; no recovery/email-sending functionality is added.

## Explicit seeding

After migrations, with the correct DefaultConnection and Development environment:

~~~powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project DishDrop/DishDrop.Web --no-launch-profile -- --seed-reference
~~~

Reference mode in the current code creates the roles, Демоград, three areas, cuisines, and 14 allergens. It is not yet the new Sofia/24-area seeding and must not be presented as such.
Demo mode requires a password from user-secrets (replace the placeholder locally):

~~~powershell
dotnet user-secrets set "Seed:DemoPassword" "<your-demo-password>" --project DishDrop/DishDrop.Web
dotnet run --project DishDrop/DishDrop.Web --no-launch-profile -- --seed-demo
~~~

You may use environment Seed__DemoPassword instead of secrets, without
storing it in scripts/Git or printing it. The password must satisfy
the standard Identity password policy. Without a value, demo users are not created.
Demo mode is refused outside Development/Testing; nothing is seeded during normal startup.

Demo accounts: customer@example.com, restaurant@example.com, employee@example.com,
courier@example.com, and admin@example.com. All are fictitious, confirmed, and use
the supplied demo password. Both restaurants have an owner/employee, schedule, area,
fee, and menus with variants/options/allergens. There are no demo orders.
Repeated execution does not duplicate records or change existing passwords.
A reserved email belonging to another account causes refusal, not role assignment.
An occupied restaurant demo slug requires proven demo ownership and seed creation history;
suspicious matches abort and roll back the entire operation without changes to the other restaurant.

## Tests and CI

Without a database:

~~~powershell
dotnet test DishDrop/DishDrop.slnx --configuration Release --no-build --filter "Category!=Database"
~~~

All tests on Windows LocalDB (the tests create unique disposable databases themselves):

~~~powershell
sqllocaldb start MSSQLLocalDB
dotnet test DishDrop/DishDrop.slnx --configuration Release --no-build
~~~

SQL Server tests only:

~~~powershell
dotnet test DishDrop/DishDrop.IntegrationTests --configuration Release --no-build --filter "Category=Database"
~~~

For another isolated SQL Server, set DISHDROP_TEST_SQL in the test process environment
through local secret configuration. Example without real credentials:

~~~powershell
$env:DISHDROP_TEST_SQL = "Server=localhost,1433;User ID=<test-login>;Password=<test-password>;TrustServerCertificate=True"
dotnet test DishDrop/DishDrop.IntegrationTests --configuration Release --no-build --filter "Category=Database"
~~~

Do not point tests at production/another party's server. CREATE/DROP DATABASE permissions are required.
The tests ignore the database name in the setting, create DishDropTests_<guid>, and
clean up only their own newly created databases. They do not touch the application database or
other containers/volumes. If SQL Server is unavailable, DB tests fail explicitly.

No build or tests have been run in this documentation task. For a current result, use the commands above or CI for the specific commit; old counts/reports are not current attestation.

HTTP/Identity, metadata, migration/constraint, rowversion, snapshot, and seeder safety checks exist. UnitTests does not yet have business tests; there is no claim of coverage for future services. SQL tests use disposable databases, not EF InMemory.

CI has a restore/build/test job without a database and a separate SQL Server 2022 integration job. The temporary container password is generated/masked; the job checks that DB tests are discovered and not skipped. There is no deployment or coverage threshold. Today's CI status and the application development database have not been checked.

## Manual check in SSMS

Connect to the correct local database and review:
- __EFMigrationsHistory: the original migration and AddInitialBusinessSchema;
- AspNetUsers: preserved IDs/accounts, new columns; standard Identity roles;
- keys, FK with NO ACTION, CHECK constraints, and rowversion columns;
- unique filtered indexes for the default address, active courier, open assignment, and email;
- reference/demo data after explicit seeding and the absence of duplicates on repetition.

Do not directly edit order/payment history for a functional demonstration.
Check Home/Privacy, Register/Login, and Manage in Visual Studio.
HTTP test host checks do not replace a manual browser check.

## Documentation and remaining work

- [Architecture](docs/architecture.md)
- [Database, all fields and constraints](docs/database.md)
- [ER diagrams by area](docs/database-diagram.md)
- [Specification](docs/project-specification.md)
- [Plan](docs/development-plan.md)
- [Database change plan](docs/database-change-plan.md)
- [Deferred capabilities](docs/future-improvements.md)

Separately approved model simplification, initial account/approval/ownership services, catalog, cart, checkout, delivery/payment, administration, and the corresponding MVC screens/tests are upcoming. SQL constraints do not implement these processes. Moderation, support, notifications, variants/options, and other future enhancements are not mandatory for the initial version.

WebApplicationFactory tests use a shared TestApplicationFactory. It supplies
ConnectionStrings:DefaultConnection through host configuration before Program
reads the value and always uses Testing, without local User Secrets.
HTTP tests receive dummy configuration and an interceptor that refuses
DB connection. The registration test receives a connection string only for its own
disposable SQL database. There are no global environment changes between tests.
DefaultConnection is not needed in appsettings to run these tests;
the normal application continues to require its own explicit configuration.
