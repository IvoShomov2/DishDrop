# Architecture and code organization

The architecture remains ASP.NET Core MVC with Razor, EF Core, and SQL Server, organized into Web/Core/Data and two test projects. The new product scope is in the [specification](project-specification.md). The example paths below are not an assignment to generate code.

## Solution and dependencies

One solution: `DishDrop/DishDrop.slnx`. All current projects are `net10.0`.

| Project | Dependencies | Responsibility |
| --- | --- | --- |
| DishDrop.Web | Core, Data | HTTP, MVC/Identity UI, startup/DI, and explicit seed commands |
| DishDrop.Core | Data | Business services, interfaces, and service models where needed |
| DishDrop.Data | No project references | DB entities, enums, constants, context, migrations, and seeding |
| DishDrop.UnitTests | Core | Business-rule tests; no such tests exist yet |
| DishDrop.IntegrationTests | Web, Data | HTTP/Identity, EF metadata, and isolated SQL Server checks |

Core does not depend on Web. There are no circular dependencies. The direct Web → Data reference remains for Identity and DI; it does not authorize business controllers to execute queries against DbContext.

## Web

Paths are relative to `DishDrop/DishDrop.Web/`.

| Folder/file | Use | Actual state |
| --- | --- | --- |
| Controllers/ | HTTP requests, ModelState, service calls, and selection of a response/view | Home, RestaurantApplications, MyRestaurant, RestaurantMenu and RestaurantCatalog controllers, plus Admin/RestaurantApplications; business queries remain in Core |
| Models/ | MVC ViewModels and FormModels, separate from entities | ErrorViewModel plus account, restaurant application/management/menu and public catalog FormModels/ViewModels |
| Views/ | Displaying supplied models; no business queries | Home/Shared, restaurant application, owner management/menu and public catalog views; Admin review views are in Areas/Admin |
| Areas/ | Identity Razor Pages and areas when specifically assigned | Adapted Register, Login, POST Logout and basic Manage/Index, plus Admin review; remaining Identity UI comes from the library |
| ViewComponents/ | Reusable UI components when specifically needed | OwnerMenuNavigation checks live owner eligibility through the existing restaurant service |
| wwwroot/ | CSS, JavaScript, images, and other static assets | Exists |
| Program.cs | DishDrop.Web.Program.Main, DI, middleware, routes, explicit seeding | Traditional async Main |

The registration, login and profile Razor PageModels use separate FormModel classes in Web/Models/Accounts. These are separate from DB entities. MVC FormModels/ViewModels remain in Web/Models and are not moved to Data.

The controller handles HTTP and calls a service. Business rules, ownership/activity checks, and queries to ApplicationDbContext belong in the service. Views render models and do not perform business changes. This separation is used by the implemented business screens and remains the convention for future work.

## Core

Paths are relative to `DishDrop/DishDrop.Core/`. The focused Services/Accounts folder contains IAccountService and AccountService; AccountRegistrationResultDto is in DTOs/Accounts. It validates public registration and atomically creates the Identity account with exactly Customer. It has no Web dependency and returns no passwords. Services/Restaurants also contains the existing restaurant application/approval service and the focused IRestaurantManagementService/RestaurantManagementService with necessary independent input/read DTOs in DTOs/Restaurants. Owner information, schedule, coverage and acceptance-preference saves check current account/ownership/approval/activity and use serializable transactions plus the Restaurant rowversion, including child-only saves. RestaurantMenuService/IRestaurantMenuService implement owner category/dish operations in Restaurants. PublicCatalogService/IPublicCatalogService and their DTOs are in Services/Catalog and DTOs/Catalog. Cart, checkout, order processing and courier workflows remain future work.

The current service/interface pairs are AccountService/IAccountService under Accounts; RestaurantApplicationService/IRestaurantApplicationService, RestaurantManagementService/IRestaurantManagementService and RestaurantMenuService/IRestaurantMenuService under Restaurants; and PublicCatalogService/IPublicCatalogService under Catalog.

Necessary transfer classes live in Core/DTOs/Accounts, Core/DTOs/Restaurants or Core/DTOs/Catalog; each class and filename ends in Dto. They have plain properties and do not inherit application input models. Services and interfaces stay together in their existing feature folders. Web owns FormModels/ViewModels and MVC choices; Core never references Web models or SelectListItem. Use ordinary public classes, one named class/interface per file and explicit constructors; avoid unnecessary sealed classes, wrappers, execution frameworks and extra layers. Empty classes are not created in advance.

### General application readability conventions

These conventions apply to all current and future handwritten Web/Core code, including Identity Razor Page handlers. Keep one named ordinary class/interface per file, block namespaces, explicit constructor injection and plain independent models. Keep methods concrete and readable from top to bottom: find the record, check permissions/input, assign properties, save and return a useful result where those steps apply. Controllers retrieve/check the authenticated user ID, validate ModelState, map input, await a concrete service operation and return a View/redirect. Business queries and rules stay in Core; Identity remains Razor Pages. Preserve binding errors, submitted values, routes, antiforgery and response semantics.

Services/interfaces stay together in Core/Services/<Feature>; actual transfer classes belong in Core/DTOs/<Feature>, with matching Dto class/file suffixes. Accounts, Restaurants and Catalog are the existing features; do not create empty future folders or rename Web models/entities as DTOs. Core never depends on Web or MVC types. Use async/await for database/Identity work, useful error results, explicit assignments, ordinary if/foreach and simple LINQ. Keep purposeful private helpers for distinct/repeated tasks, without extracting every query or adding callback-based execution pipelines. Leave already-clear methods and stable Data infrastructure alone; do not rewrite generated migrations/snapshots, vendor assets or tests for cosmetic consistency. Correctness takes priority over cosmetic simplification.

The existing account/restaurant slices follow these conventions. Registration/login/profile FormModels are in Web/Models/Accounts; restaurant forms are in Web/Models/Restaurants. The management page contains four independent forms and typed Razor sections. Application submission, resubmission, approval and rejection each have a concrete public service method. Serializable restaurant transactions and UPDLOCK protect concurrent ownership/role/profile checks; redundant HOLDLOCK hints are omitted. Registration retains its atomic account/membership transaction and controlled duplicate-email/deadlock handling. Child-only management saves deliberately UPDATE the parent to advance Restaurant.RowVersion. Keep these protections localized with useful comments; do not remove atomicity, eligibility or concurrency guarantees to shorten methods.

### Forms without custom JavaScript

Registration, login, restaurant applications/review and the four owner-management forms submit without custom JavaScript or jQuery/unobtrusive validation scripts. Native HTML checks are convenience checks; Razor summaries/field errors after POST and server validation remain authoritative. Names/email are trimmed on the server; passwords are never trimmed or repopulated. Successful application/management saves retain TempData messages. There is no scripted error-focus movement or dynamically linked error summary.

The weekly form uses CSS to hide times when its day-off checkbox is checked. It uses novalidate so hidden controls cannot block submission; the controller ignores day-off time values/binding errors and validates required working-day times, minute precision (the existing 60-second UI step), and opening before closing. Core independently retains schedule/business checks, ownership, transactions and rowversion protection. The HTML step remains, but no numeric jQuery step rule is loaded. Other forms retain ordinary HTML required/length/type/range attributes.

Restaurant images use the existing server URL rules and a Razor fallback for absent/invalid URLs. A valid but unreachable external URL may remain broken; there is no automatic replacement, remote fetch or proxy. Shared Bootstrap/jQuery libraries remain available to other pages.

### Owner category and dish management

The owner menu at `/MyRestaurant/Menu` uses RestaurantMenuController, separate category/dish FormModels, a page ViewModel and ordinary Razor views. RestaurantMenuService/IRestaurantMenuService and the necessary plain DTOs stay in Core's existing Restaurants folders. The navigation component reuses live owner eligibility from the restaurant service; every menu service read/write independently enforces current ownership, Customer + Restaurant membership, account flags, approval and incompatible-role/profile restrictions. Suspended restaurants retain a read-only overview and dish details. Forms use POST/antiforgery, server-rendered errors, safe input preservation and TempData success messages, without custom JavaScript or jQuery Validation. Creation does not require an existing Dish.RowVersion; edits and destructive dish commands check the submitted version.

Concrete create/edit/delete/deactivate methods use the existing owner-then-restaurant UPDLOCK order in Serializable transactions. Categories use Restaurant.RowVersion and the existing normalized-name unique index; dishes use Dish.RowVersion. Menu writes also advance the parent aggregate version. Deletion counts active and inactive dishes for categories and holds order/cart reference locks until commit. Ordered dishes are deactivated without rewriting snapshots; a cart reference refuses physical deletion and offers explicit deactivation. No cart rows are removed. A syntactically valid but unreachable image is not automatically replaced. No Data model or migration changes are required. The separately implemented public catalog is described below; cart and ordering workflows remain future work.

### Public catalog and temporary browsing location

PublicCatalogService/IPublicCatalogService and plain DTOs are in Core/Services/Catalog and Core/DTOs/Catalog. RestaurantCatalogController owns the explicit location GET/POST, list GET and menu GET; Web FormModels/ViewModels and Session stay in Web. Core receives district IDs and search text, never HttpContext. Reads are untracked and filter approval, administrative activity and active delivery coverage of an active district, independently of physical district. Active categories/dishes use DisplayOrder, name and ID ordering; temporary unavailability remains visible.

Availability uses the injected built-in TimeProvider and Europe/Sofia conversion, with the Windows FLE Standard Time fallback. The same-day opening boundary is inclusive and closing is exclusive; no row means day off. It is display information, not an implemented checkout guarantee.

ASP.NET Core Session uses the framework distributed memory cache and an explicit 30-minute sliding idle timeout. Only street/number and district ID are stored server-side. The protected session-ID cookie is HttpOnly, SameSite=Lax and IsEssential=false; no consent middleware currently exists and no consent bypass was added. SecurePolicy is Always in Development/Production, with SameAsRequest only in isolated Testing to support its HTTP visual host. Real local manual testing therefore uses HTTPS. Session is process-local: restart/cache eviction loses the selection; deployment across multiple instances would need a separately chosen shared provider. The temporary browsing keys currently survive logout/login and account changes in the same browser; changing this behavior is postponed. Each catalog/menu request revalidates the selection and active district. Invalid/expired context redirects to selection without address-bearing URLs. Public responses are no-store; no saved address, cart or order is created. The new pages/nav work with page scripts blocked, and no jQuery validation is loaded for their forms.

## Data

Actual paths relative to `DishDrop/DishDrop.Data/`:

- `Entities/` — the current DB model, including ApplicationUser.
- `Enums/` — persistence enums where needed; numeric values change only with a plan for existing records.
- `DataConstants.cs` — lengths, SQL types, CHECK/filter expressions by area/entity.
- `ApplicationDbContext.cs` — IdentityDbContext<ApplicationUser>, DbSet properties, and Fluent API directly in OnModelCreating.
- `Migrations/` — existing Identity and business migrations with snapshot/designer files.
- `Seeding/DatabaseSeeder.cs` — separate, explicitly run reference/demo seeding.
- `RoleNames.cs` — the technical names Customer, Restaurant, Courier, and Admin.

Entities use the applicable Required/MaxLength, Table/Key/ForeignKey, Column/Precision, and Timestamp attributes with DataConstants. Composite keys, relationships/delete behavior, defaults, unique/filtered indexes, and CHECK constraints are directly in OnModelCreating, grouped with short comments after `base.OnModelCreating(builder)`. There are no separate Configuration classes or assembly scanning. Range does not replace SQL CHECK.

Namespaces are block-scoped; constructors are traditional; properties use get/set with blank lines. Required strings/reference navigations use `null!`, optional fields are nullable, and collections are `ICollection<T>` with `new List<T>()`. Using static for nested DataConstants classes is used without ambiguity. Other initializers/defaults are not changed merely for formatting. Some inherited Web/test files still have a more compact style; this documentation task does not reformat them.

## Current code and upcoming changes

The simplified model is implemented in the entities, context, 12 migrations and snapshot: 21 business + 7 Identity tables, 206 columns and 31 CHECK constraints. It has direct owner/category/dish links and a common delivery fee. The code schema is in [database.md](database.md) and the [ER diagrams](database-diagram.md); the [change plan](database-change-plan.md) preserves implementation history and legacy-data guards. These artifacts do not establish which migrations or records exist in a particular local database.

Stage 2 authentication disables RequireConfirmedAccount/RequireConfirmedEmail, keeps unique email and lockout, and enforces the approved password rules. Registration assigns only Customer in one SQL transaction. ActiveAccountSignInManager rejects inactive accounts; full blocking/session termination and pending-block eligibility remain separate tasks. Role definitions are provisioned only through the explicit --seed-roles/reference seeding paths; ordinary startup does not write roles. The real application database was not accessed by the implementation tests.

Web is the startup project for EF tooling and owns UserSecretsId. DefaultConnection comes from configuration; appsettings.json has no local connection string. There are no startup migrations or EnsureCreated. The seeder is opt-in; demo mode is only for Development/Testing.

SQL tests use their own disposable databases through SqlTestDatabase. HTTP tests use TestApplicationFactory with early host configuration and Testing without User Secrets. CI has separate jobs for tests without a database and SQL Server. An old result is not a current check. For the distinction between the technical foundation and future services, see the [plan](development-plan.md).

Extended profile management and profile-name validation improvements, saved addresses, automatic reference/new demonstration seeding and navigation-query optimization are postponed. The basic Manage/Index page is not a completed profile slice; its known name-validation mismatch is not corrected here. External map API integration and associated JavaScript remain outside the implemented catalog.
