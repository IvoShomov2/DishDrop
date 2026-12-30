# DishDrop

DishDrop is a high-school diploma project for restaurant food delivery in Sofia, built with ASP.NET Core MVC, ASP.NET Core Identity, EF Core and SQL Server.

## Current implementation

The Stage 2 demonstration is **Home → select address/district → eligible restaurants → public restaurant menu**, using actual owner-managed records. PR #17 merged profile and saved-address management; PR #18 merged the English Midnight Orange redesign. PR #19 merged the shopping cart. PR #20 merged checkout and order creation. My Orders displays active and past orders and allows eligible customers to cancel New orders. An empty database does not produce invented catalog data.

Implemented features:

- Public Customer registration, login and POST/antiforgery logout.
- Profile editing (trimmed 2–50-character names and optional validated phone), read-only email and Identity password change.
- Owned saved-address CRUD with active districts, confirmed deletion and selection for public browsing.
- Restaurant applications, correction/resubmission of a rejected application, and Admin approval/rejection with history.
- Owner restaurant information, weekly schedules, delivery coverage, common delivery fee and acceptance preference, with independent saves and concurrency protection.
- Category/dish management, activity/availability and protected deletion/deactivation.
- Address-first English home, manual active Sofia district selection, restaurant name search and public restaurant menus.
- Temporary server-side browsing selection with a 30-minute sliding Session idle timeout. Manual browsing creates no saved address. Eligible Customers may select an owned saved address instead; current saved data is re-read on catalog requests. Browsing keys clear on logout and successful login/registration, and an account mismatch invalidates the selection. Saved database addresses survive logout.
- Persistent single-restaurant shopping cart: menu additions, quantities 1–99, individual removal, confirmed clear/replacement, navigation count and current server-calculated EUR totals. The cart survives logout and delivery-location changes. Unavailable items remain visible and removable.

Public visibility requires approval, administrative activity and active delivery coverage for the selected active district. Physical district is separate from coverage. Closed/voluntarily paused restaurants remain browsable; inactive categories/dishes are excluded and temporarily unavailable active dishes remain visible. Availability uses Europe/Sofia time, opening inclusive and closing exclusive.

The implemented forms use MVC/Razor, HTML/CSS and server validation without custom JavaScript. The approved Midnight Orange design uses English interface text and preserves real user-entered content. Checkout creates a New order, cash-on-delivery payment, delivery placeholder and initial histories atomically. My Orders displays original snapshots and order history, with eligible New cancellation. Restaurant owners can review New orders, reject with a reason or progress accepted orders through preparation and Ready. Courier and delivery operations remain future work.

### Roles and current capabilities

| Role | Current capabilities |
| --- | --- |
| Anonymous visitor | Browse, select a temporary location, search restaurants and view eligible menus; register or sign in |
| Customer | Public registration assigns exactly Customer; eligible accounts manage profile, saved addresses and their own cart, submit a restaurant application and see its status |
| Customer + Restaurant | An approved eligible owner manages only their own restaurant/menu while retaining Customer rights, including shopping from their own restaurant |
| Admin | Standalone role with separate application-review navigation; approve/reject eligible pending applications with a reason/history |
| Customer + Courier | Retains eligible Customer rights including the cart; courier applications and operational delivery screens are not implemented |

A pending application grants no Restaurant role. Current services enforce account flags, incompatible roles/profiles and ownership independently of navigation. Existing accounts are not automatically promoted. Full blocking/session-revocation workflows remain separate work.

Registration trims names/email and validates names at 2–50 characters, unique email up to 254, and passwords at 8–100 with uppercase, lowercase and a digit. Passwords are never trimmed; a symbol is not mandatory. RequireConfirmedAccount and RequireConfirmedEmail are false; public registration does not set EmailConfirmed=true or send email. Login rejects inactive accounts and retains lockout protections. Return URLs must be local.

## Technology and solution structure

One solution: `DishDrop/DishDrop.slnx`. All five projects target `net10.0`.

| Project | Responsibility and dependencies |
| --- | --- |
| DishDrop.Web | Controllers, Identity Razor Pages, FormModels/ViewModels, views, Session, DI/middleware; references Core and Data |
| DishDrop.Core | Account, restaurant application/approval, restaurant management, menu management, public catalog and shopping cart services; references Data |
| DishDrop.Data | Entities, enums, DataConstants, ApplicationDbContext, migrations and existing explicit seeder; no project references |
| DishDrop.UnitTests | xUnit project referencing Core; no unit tests currently implemented |
| DishDrop.IntegrationTests | HTTP/service, metadata, migration, SQL constraint, concurrency and seeder regressions; references Web and Data |

Controllers handle HTTP, validation, explicit mapping and responses. Services/interfaces stay together under `Core/Services/<Feature>`; transfer classes live under `Core/DTOs/<Feature>` with matching `Dto` suffixes. Core does not reference Web models or MVC types. See the [architecture and readability conventions](docs/architecture.md).

## Current database model

The simplified EF model and migration history are implemented: **21 business + 7 Identity tables, 206 columns and 31 CHECK constraints**. The infrastructure table `__EFMigrationsHistory` is additional; unrelated `sysdiagrams` is not mapped.

There are **12 migrations**, from CreateIdentitySchema through SimplifyDatabaseContract. The model has one owner per restaurant, direct categories/dishes, one price/portion per dish, a common delivery fee and separate physical district/coverage. Historical snapshots, money, FK restrictions and rowversions remain. The current Cart and CartItem tables support the implemented persistent cart. Checkout creates Order, Payment and Delivery records with snapshots and initial histories. Later processing uses the same tables.

See the [exact schema/migration sequence](docs/database.md), [ER diagrams](docs/database-diagram.md), [approved model](docs/database-target-model.md) and [implementation history/data-preservation gates](docs/database-change-plan.md). Repository migrations do not prove the applied history or contents of an individual local database.

## Local setup

Run commands from the repository root containing this README.

### Requirements

- .NET 10 SDK and a patched .NET/ASP.NET Core 10 runtime; current EF Core/Identity EF references are 10.0.16. An SDK for another major version alone does not supply the target shared runtime.
- Visual Studio with .NET 10/.slnx support and the ASP.NET and web development workload, or the .NET CLI.
- SQL Server 2019+ or Windows LocalDB, and NuGet access. Linux SQL tests require a separately configured disposable SQL Server.

### Configure the connection locally

Use DishDrop.Web → Manage User Secrets in Visual Studio, preserving other values. This fictitious new-database example is valid JSON:

~~~json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=DishDropDevelopment;Trusted_Connection=True;MultipleActiveResultSets=true"
  }
}
~~~

The Web `UserSecretsId` already exists. `DefaultConnection` is deliberately absent from `appsettings.json`; missing/empty configuration stops startup. Development loads User Secrets. Other environments can supply `ConnectionStrings__DefaultConnection` through local environment/secret configuration. Never commit credentials or overwrite unrelated secrets.

### Restore, build and explicitly migrate

~~~powershell
dotnet restore DishDrop/DishDrop.slnx
dotnet build DishDrop/DishDrop.slnx --configuration Release --no-restore
~~~

Use EF CLI 10.0.16 to match the current EF references. If the ignored .tools directory does not already contain the tool:

~~~powershell
dotnet tool install dotnet-ef --version 10.0.16 --tool-path .tools
~~~

If already installed, check its version and use a matching installation rather than installing over it. Inspect the migration list without connecting:

~~~powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
./.tools/dotnet-ef migrations list --project DishDrop/DishDrop.Data --startup-project DishDrop/DishDrop.Web --configuration Release --no-build --no-connect
~~~

Before updating, verify the intended server/database and review the [migration guards and reversal limitations](docs/database.md). The contract migration refuses populated legacy business tables with error 51020 rather than selecting owners/prices, discarding data or guessing mappings. Duplicate legacy emails and overlength names also have explicit guards. Resolve a blocked transfer through a separately approved data-preservation decision; do not delete data to bypass a guard.

For a new configured database, this applies all 12 migrations; for an existing database, EF uses `__EFMigrationsHistory` to apply only missing migrations:

~~~powershell
./.tools/dotnet-ef database update --project DishDrop/DishDrop.Data --startup-project DishDrop/DishDrop.Web --configuration Release --no-build
~~~

Visual Studio Package Manager Console equivalents, with Web as Startup Project:

~~~powershell
Get-Migration -Project DishDrop.Data -StartupProject DishDrop.Web -NoConnect
Update-Database -Project DishDrop.Data -StartupProject DishDrop.Web
~~~

There are no automatic startup migrations. Do not use EnsureCreated, EnsureDeleted, database reset or migration deletion as setup. Historical SQL scripts remain versioned artifacts, not instructions to overwrite them or assume the original two-migration script represents the current schema.

### Existing reference-data prerequisite

Migrations do not populate roles, districts, accounts or restaurant records. After migrating and verifying the configured local Development database, the existing explicit command creates missing role definitions and the 24 Sofia districts:

~~~powershell
dotnet run --project DishDrop/DishDrop.Web --launch-profile https -- --seed-reference
~~~

It is idempotent and exits without starting HTTP. The existing --seed-roles alternative provisions only the four role definitions. Ordinary startup and registration do not provision them; missing Customer prevents registration without a partial account. Missing districts produce an honest unavailable/empty selection state.

Automatic reference seeding and new demonstration-data seeding are postponed. No account credentials or new demo workflow are supplied here. Prepare an explicitly selected standalone Admin separately; do not promote an arbitrary account. Eligible Customers apply through the form, Admin approves, and the owner supplies restaurant/menu data through implemented pages.

### Start over HTTPS

~~~powershell
dotnet run --project DishDrop/DishDrop.Web --launch-profile https
~~~

In Visual Studio, open the solution, set DishDrop.Web as Startup Project and select https. Trust the local development certificate if necessary. The current profile uses `https://localhost:7098`; HTTPS is required for the browsing Session cookie outside isolated Testing.

| Entry | Route |
| --- | --- |
| Home | `/` |
| Delivery location | `/Restaurants/Location` |
| Restaurant list / public menu | `/Restaurants` / `/Restaurants/{id}` |
| Registration / login | `/Identity/Account/Register` / `/Identity/Account/Login` |
| Customer restaurant application | `/RestaurantApplications` |
| Admin application review | `/Admin` |
| Profile / password | `/Identity/Account/Manage` / `/Identity/Account/Manage/ChangePassword` |
| Saved addresses | `/CustomerAddresses` |
| Checkout | `/Checkout` (owned saved or one-time address, contact phone, review and place order) |
| My orders | `/CustomerOrders` (active/history, snapshot details and cancellation confirmation) |
| Restaurant orders | `/MyRestaurant/Orders` (new/active/history, snapshot details, accept, reject, prepare and mark ready) |
| Shopping cart | `/Cart` (add from `/Restaurants/{id}`; quantities, remove and clear/replace confirmation) |
| Owner restaurant management | `/MyRestaurant`, `/MyRestaurant/Information`, `/MyRestaurant/Schedule`, `/MyRestaurant/Coverage`, `/MyRestaurant/Acceptance` |
| Owner menu management | `/MyRestaurant/Menu` |

The public menu requires a valid browsing selection. A catalog demonstration needs approved active restaurants, active coverage for the selected district and active categories/dishes. For the cart, sign in as an eligible Customer, choose the delivery district, open a restaurant that is currently open and accepting orders and add an available dish. Open Cart, change quantities, remove an item or confirm clearing/replacement. Choose Proceed to checkout, select your own saved address or enter a one-time address, optionally saving it for future orders, enter a valid phone, review the cash-on-delivery total and place the order. A changed or missing browsing address does not delete the cart; select a valid district to add more items. Account memberships/business records live in the local database, not Git; cloning does not copy them. Sign out/in after an explicit role change to refresh role claims.

## Build, tests and CI

After the Release build above, run tests without SQL access:

~~~powershell
dotnet test DishDrop/DishDrop.slnx --configuration Release --no-build --filter "Category!=Database"
~~~

Complete suite on Windows LocalDB:

~~~powershell
sqllocaldb start MSSQLLocalDB
dotnet test DishDrop/DishDrop.slnx --configuration Release --no-build
~~~

SQL integration tests only:

~~~powershell
dotnet test DishDrop/DishDrop.IntegrationTests --configuration Release --no-build --filter "Category=Database"
~~~

For another isolated SQL Server, configure `DISHDROP_TEST_SQL` in the test process environment without credentials in Git/logs. CREATE/DROP DATABASE permissions are required. Tests generate unique `DishDropTests_<guid>` databases, ignore any configured database name and remove only their own databases. Use a disposable test server, never the application's Development database. Missing SQL Server fails DB tests explicitly rather than silently skipping them.

TestApplicationFactory uses Testing with early per-host connection configuration, without Development User Secrets. HTTP tests without SQL use a dummy connection and an interceptor refusing database access; database-backed tests supply only their own disposable database.

CI separates non-database tests from disposable SQL Server 2022 tests and checks discovery/no skipped database tests. UnitTests is currently empty; no coverage percentage is claimed.

**Previous audit, not a new verification run:** at commit 8d72fb9eec64f8e382d0a91eb8e0519643376fd5, the technical audit reported a Release build with zero warnings/errors, 284 passing integration tests with zero failed/skipped, no pending EF model changes and no confirmed P0 issue. This dated audit summary remains historical; the shopping-cart implementation report records its own verification.

## Remaining work and documentation

Stage 2 includes profile/saved addresses, the address-first demonstration and the merged Midnight Orange UI. Demonstration-data preparation, school-formatted Chapter 2 and consultant approval remain separate. Stage 3 cart is merged through PR #19. Checkout was merged in PR #20. Customer order history and cancellation were merged in PR #21. F8 restaurant order processing is implemented; courier workflows remain separate.

Profile/saved-address management and browsing Session isolation are implemented without schema changes. Email editing, account recovery/email sending, automatic reference/new demo seeding and navigation-query optimization are outside this slice. Courier applications/delivery and external map API integration with its associated JavaScript remain separately assigned work; no requirements or implementation order are changed here.

| Document | Purpose |
| --- | --- |
| [AGENTS.md](AGENTS.md) | Development rules and scope boundaries |
| [Specification](docs/project-specification.md) | Approved requirements, acceptance criteria and unresolved decisions |
| [Architecture](docs/architecture.md) | Current responsibilities, dependencies and simple coding conventions |
| [Design](docs/design.md) | Visual direction, implemented slices and future screen guidance |
| [Development plan](docs/development-plan.md) | Current inventory, historical baseline and remaining work |
| [Database](docs/database.md) and [ER diagrams](docs/database-diagram.md) | Implemented schema, constraints and migration guards |
| [Approved model](docs/database-target-model.md) and [change plan](docs/database-change-plan.md) | Approved structure, implementation history and legacy-data boundaries |
| [Future enhancements](docs/future-improvements.md) | Separately approved later enhancements |
