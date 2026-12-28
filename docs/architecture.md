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

Paths are relative to `DishDrop/DishDrop.Core/`. The focused Services/Accounts folder contains IAccountService and AccountService; AccountRegistrationResultDto is in DTOs/Accounts. It validates public registration and atomically creates the Identity account with exactly Customer. It has no Web dependency and returns no passwords. Services/Restaurants also contains the existing restaurant application/approval service and the focused IRestaurantManagementService/RestaurantManagementService with necessary independent input/read DTOs in DTOs/Restaurants. Owner information, schedule, coverage and acceptance-preference saves check current account/ownership/approval/activity and use ordinary EF saves and rowversions on restaurant writes; child-only saves are independent. RestaurantMenuService/IRestaurantMenuService implement owner category/dish operations in Restaurants. PublicCatalogService/IPublicCatalogService and their DTOs are in Services/Catalog and DTOs/Catalog. CartService/ICartService and the necessary cart DTOs are in Services/Cart and DTOs/Cart. Checkout, order processing and courier workflows remain future work.

The current service/interface pairs are AccountService/IAccountService under Accounts; RestaurantApplicationService/IRestaurantApplicationService, RestaurantManagementService/IRestaurantManagementService and RestaurantMenuService/IRestaurantMenuService under Restaurants; PublicCatalogService/IPublicCatalogService under Catalog; and CartService/ICartService under Cart.

Necessary transfer classes live in Core/DTOs/Accounts, Core/DTOs/Restaurants or Core/DTOs/Catalog; each class and filename ends in Dto. They have plain properties and do not inherit application input models. Services and interfaces stay together in their existing feature folders. Web owns FormModels/ViewModels and MVC choices; Core never references Web models or SelectListItem. Use ordinary public classes, one named class/interface per file and explicit constructors; avoid unnecessary sealed classes, wrappers, execution frameworks and extra layers. Empty classes are not created in advance.

### General application readability conventions

These conventions apply to all current and future handwritten Web/Core code, including Identity Razor Page handlers. Keep one named ordinary class/interface per file, block namespaces, explicit constructor injection and plain independent models. Keep methods concrete and readable from top to bottom: find the record, check permissions/input, assign properties, save and return a useful result where those steps apply. Controllers retrieve/check the authenticated user ID, validate ModelState, map input, await a concrete service operation and return a View/redirect. Business queries and rules stay in Core; Identity remains Razor Pages. Preserve binding errors, submitted values, routes, antiforgery and response semantics.

Services/interfaces stay together in Core/Services/<Feature>; actual transfer classes belong in Core/DTOs/<Feature>, with matching Dto class/file suffixes. Accounts, Restaurants and Catalog are the existing features; do not create empty future folders or rename Web models/entities as DTOs. Core never depends on Web or MVC types. Use async/await for database/Identity work, useful error results, explicit assignments, ordinary if/foreach and simple LINQ. Keep purposeful private helpers for distinct/repeated tasks, without extracting every query or adding callback-based execution pipelines. Leave already-clear methods and stable Data infrastructure alone; do not rewrite generated migrations/snapshots, vendor assets or tests for cosmetic consistency. Correctness takes priority over cosmetic simplification.

Registration/login/profile FormModels are in Web/Models/Accounts; restaurant forms are in Web/Models/Restaurants. The management page contains four independent forms and typed Razor sections. Application submission, resubmission, approval and rejection each have a concrete public service method. Most code follows the straightforward conventions above; the necessary concurrency and multi-save transaction mechanisms below are focused exceptions, not patterns to copy into every future method.

The readability refactor uses an ordinary List for the seven submitted days, a direct district DTO projection, explicit service input checks, typed EF exception handling without provider-specific classifiers. Output DTOs no longer copy input-validation attributes. Account name limits reuse DataConstants. Existing small result DTOs, interfaces and useful eligibility/mapping helpers remain. Catalog visibility conditions are separated into readable Where clauses with the same filters and ordering. Handwritten compact Razor blocks are expanded without changing CSS, fields or routes. Program uses the default migrations assembly of ApplicationDbContext, which is already DishDrop.Data.

Use the Services/Interfaces/Controllers style of the local Web-Shop-Ozone reference for visible control flow, ordinary constructors and assignments. Do not copy its synchronous database access, silent failure results or weaker concurrency behavior. Prefer List/ICollection/IEnumerable, descriptive names and simple LINQ. Keep Data Annotations on entities and input models; concrete service checks independently enforce the same input rules when MVC is bypassed. Normalize before checking, never trim passwords, and preserve model-binding errors. Validation repetition between Web and Core is acceptable when it keeps both boundaries explicit. Do not add a generic validator, mapper, repository or execution wrapper.

### Required guarantees and approved simplifications

Business requirements remain authentication, current role/eligibility and ownership checks, server validation, unique/FK/value constraints, preserved history, and atomic account/role or approval/role/history writes. On this follow-up the user explicitly approved dropping cross-section synchronization, one mutation command per scope, general DB-save errors, and last-write-wins category editing. The prior technical tests were updated only for those approved behaviors; business/security assertions remain.

Ordinary restaurant CRUD uses LINQ and one SaveChangesAsync, whose implicit transaction covers its writes. No application SELECT SQL, UPDLOCK, HOLDLOCK, Serializable, ChangeTracker.Clear or ReloadAsync remains. Eligibility is checked before the write; it is no longer locked through commit. A separately implemented future blocking/role-change workflow must choose its own atomic coordination if its requirements need it.

Exactly three explicit transactions remain: AccountService.RegisterCustomerAsync (CreateAsync plus AddToRoleAsync), RestaurantApplicationService.ApproveApplicationAsync (Identity role plus status/history), and DatabaseSeeder.SeedAsync (multiple existing reference/demo saves). All use default isolation. Removing these would allow partial writes; no new transaction manager or seeding mechanism exists. Other application submit/resubmit/reject writes save the entity and history once.

| Remaining mechanism | Location | Reason |
| --- | --- | --- |
| Default-isolation explicit transaction | `DishDrop/DishDrop.Core/Services/Accounts/AccountService.cs`, `RegisterCustomerAsync` | Identity account and Customer membership must commit together |
| Default-isolation explicit transaction | `DishDrop/DishDrop.Core/Services/Restaurants/RestaurantApplicationService.cs`, `ApproveApplicationAsync` | Restaurant membership, approval status and history must commit together |
| Default-isolation explicit transaction | `DishDrop/DishDrop.Data/Seeding/DatabaseSeeder.cs`, `SeedAsync` | Existing multi-save seed command must remain atomic |
| EF OriginalValue and Base64 form token | Application resubmit/approve/reject; management information/acceptance; dish edit/delete/deactivate | Preserve stale-write rejection using the existing RowVersion columns and string form contracts |

Against the Git baseline, Core and the existing seeder contain 17 → 3 transaction starts, 16 → 0 Serializable uses, 5 → 0 FromSqlInterpolated calls, 23 → 0 tracker clears, 11 → 0 reloads and 11 → 0 forced parent updates. These are source occurrences, not runtime query counts. Generated migrations and SQL test infrastructure are excluded.

Entities with RowVersion use the submitted token as EF OriginalValue and catch DbUpdateConcurrencyException. Base64 only transports the bytes through existing string form/DTO contracts and decodes that token for EF; there are no manual string comparisons or MatchesRowVersion helpers. A command that produces no UPDATE can succeed without a version check, because it overwrites no persisted state. Missing/whitespace, malformed Base64 and decoded values other than the SQL Server rowversion length of eight bytes produce a controlled conflict, including on no-op requests. Schedule/coverage child-only saves and menu writes no longer force a parent UPDATE. Categories have no own version and use the explicitly approved last-write-wins policy; database name uniqueness and ownership remain. Unused version parameters and hidden fields have been removed from schedule, coverage and category commands, along with the obsolete RestaurantMenuDto parent version. Schedule/coverage rows have no independent RowVersion: stale forms can replace child values; concurrent inserts can be refused by existing unique constraints. This follows the approved removal of parent-version synchronization. Dish creation renders no version field; versioned edits/destructive commands retain their tokens.

There is one mutation per service scope. After success or failure, a further mutation uses a new scope. Normal controller reads may follow a failed mutation using AsNoTracking, but callers must not try to flush the failed tracked state. Tests obtain a fresh scope per command; no production context factory/tracking framework was introduced.

Save errors use DbUpdateConcurrencyException for concurrency and a general message for DbUpdateException. Preliminary duplicate/reference checks still give specific business messages when detected before save. Wrapped provider exceptions outside DbUpdateException reach the standard error handler; this approved change can produce HTTP 500 for a concurrent registration loser, with account/membership atomicity still enforced. No SQL numbers, SqlClient dependency or InnerException traversal remains in Core. Unexpected programming errors are not swallowed.

PublicCatalogService uses DateTimeOffset.UtcNow plus Europe/Sofia conversion. Its optional constructor timestamp supports deterministic tests without TimeProvider, a new clock interface or extra framework. The test cache clock retains only its required ISystemClock contract.

### Verification boundaries

The refactor started at a59a9a245bc371f2031c337485c4877fdf5c324d. The baseline Release build had zero warnings/errors; 284 integration cases passed, including 29 non-database cases, with none failed/skipped. UnitTests contains no implemented cases. These results are a baseline, not a result for later edits.

Focused regressions cover direct service validation without MVC/database access, unknown failure propagation, schedule list edge cases, maximum-length normalized information and failed-menu-save rollback and retry (historically in the same scope; the approved follow-up now uses a fresh scope). The model check compares EF's design model with the existing migration snapshot without opening a connection. Existing SQL metadata/schema, migration, ownership, concurrency, atomicity and seeding assertions remain. The final Release build also completed with zero warnings/errors; 57 non-database and 258 isolated SQL cases passed (315 total, zero failed/skipped), including 31 added regression cases. A browser smoke check of Home/Login/Register used a temporary local published Testing build with a dummy unreachable SQL connection; no application database or account changes were involved. This is not a full screenshot comparison of all owner/admin screens. Use only SqlTestDatabase's generated disposable databases; never run destructive verification against the application's Development database. Record actual final build/test results separately from historical results.

The approved simplification follow-up was verified on 2026-12-16: the full Release solution build succeeded with zero warnings/errors; all 315 integration cases passed, with zero failed/skipped. After the final no-op assertion was added, the final Release build was clean again, all 57 non-database cases passed, and the focused HTTP edit/no-op regression passed (1/1). The full run includes 258 isolated SQL cases. UnitTests still has no implemented cases. The no-op regression verifies both a successful redirect and an unchanged Dish.RowVersion. No migrations, entity mappings, DataConstants, project/package files or database schema were changed. Git diff --check passed. There was no additional browser/design comparison in this follow-up; the earlier smoke check remains limited to the pages described above.
The final review on 2026-12-16 removed the unused child/category version contracts and the menu parent token, rejects invalid decoded token lengths even on no-ops, removes duplicate application-review loads, and handles a missing admin read model safely. Four focused regression cases were added; existing failed-save tests now also read persisted state in the same scope before any fresh-scope retry. The final source Release build had zero warnings/errors and the complete suite passed 319/319 (57 non-database, 262 isolated SQL; no failures/skips). The IDE0005 unused-import verification and git diff --check passed. Historical 315-case results above describe the earlier stage. The existing profile-name limit mismatch and stable infrastructure style (including the sealed DatabaseSeeder) remain outside this refactoring review.

### Forms without custom JavaScript

Registration, login, restaurant applications/review and the four owner-management forms submit without custom JavaScript or jQuery/unobtrusive validation scripts. Native HTML checks are convenience checks; Razor summaries/field errors after POST and server validation remain authoritative. Names/email are trimmed on the server; passwords are never trimmed or repopulated. Successful application/management saves retain TempData messages. There is no scripted error-focus movement or dynamically linked error summary.

The weekly form uses CSS to hide times when its day-off checkbox is checked. It uses novalidate so hidden controls cannot block submission; the controller ignores day-off time values/binding errors and validates required working-day times, minute precision (the existing 60-second UI step), and opening before closing. Core independently retains schedule/business checks and ownership; schedule saves are independent child writes covered by the implicit SaveChanges transaction. The HTML step remains, but no numeric jQuery step rule is loaded. Other forms retain ordinary HTML required/length/type/range attributes.

Restaurant images use the existing server URL rules and a Razor fallback for absent/invalid URLs. A valid but unreachable external URL may remain broken; there is no automatic replacement, remote fetch or proxy. Shared Bootstrap/jQuery libraries remain available to other pages.

### Owner category and dish management

The owner menu at `/MyRestaurant/Menu` uses RestaurantMenuController, separate category/dish FormModels, a page ViewModel and ordinary Razor views. RestaurantMenuService/IRestaurantMenuService and the necessary plain DTOs stay in Core's existing Restaurants folders. The navigation component reuses live owner eligibility from the restaurant service; every menu service read/write independently enforces current ownership, Customer + Restaurant membership, account flags, approval and incompatible-role/profile restrictions. Suspended restaurants retain a read-only overview and dish details. Forms use POST/antiforgery, server-rendered errors, safe input preservation and TempData success messages, without custom JavaScript or jQuery Validation. Creation does not require an existing Dish.RowVersion; edits and destructive dish commands check the submitted version.

Concrete create/edit/delete/deactivate methods use ordinary LINQ queries and SaveChangesAsync. Categories use last-write-wins editing and the existing normalized-name unique index; dishes retain EF Dish.RowVersion protection. Menu writes do not advance the parent version. Deletion counts active and inactive dishes for categories. Foreign keys refuse deletion if a cart/order reference appears after the preliminary check; the related rows remain intact. Ordered dishes are deactivated without rewriting snapshots; a cart reference refuses physical deletion and offers explicit deactivation. No cart rows are removed. A syntactically valid but unreachable image is not automatically replaced. No Data model or migration changes are required. The public catalog and cart are described below; ordering remains future work.

### Public catalog and temporary browsing location

PublicCatalogService/IPublicCatalogService and plain DTOs are in Core/Services/Catalog and Core/DTOs/Catalog. RestaurantCatalogController owns the explicit location GET/POST, list GET and menu GET; Web FormModels/ViewModels and Session stay in Web. Core receives district IDs and search text, never HttpContext. Reads are untracked and filter approval, administrative activity and active delivery coverage of an active district, independently of physical district. Active categories/dishes use DisplayOrder, name and ID ordering; temporary unavailability remains visible.

Availability uses DateTimeOffset.UtcNow and Europe/Sofia conversion, with the Windows FLE Standard Time fallback. Tests can pass a fixed UTC instant to the constructor. The same-day opening boundary is inclusive and closing is exclusive; no row means day off. It is display information, not an implemented checkout guarantee.

ASP.NET Core Session uses the framework distributed memory cache and an explicit 30-minute sliding idle timeout. Street/number, district ID, the associated account ID and an optional selected saved-address ID stay server-side. The protected session-ID cookie is HttpOnly, SameSite=Lax and IsEssential=false; no consent middleware currently exists and no consent bypass was added. SecurePolicy is Always in Development/Production, with SameAsRequest only in isolated Testing to support its HTTP visual host. Real local manual testing therefore uses HTTPS. Session is process-local: restart/cache eviction loses the selection; deployment across multiple instances would need a separately chosen shared provider. The browsing keys clear on logout and successful login/registration. Manual selections are associated with the current account (or anonymous browser); mismatches clear the selection. A saved selection stores its ID and is re-read through the ownership/eligibility service on each catalog/menu request. Edits refresh street/district; deletion, invalid districts or lost eligibility invalidate it. Logout never deletes saved database addresses. The Web BrowsingLocationService shares the existing location revalidation between catalog/menu and cart requests. Catalog/menu requests redirect invalid or missing context to address selection without address-bearing URLs. Cart reads, decreases, removals and clearing remain possible without a valid browsing location. Public responses are no-store; browsing alone creates no saved address, cart or order. The server-rendered pages and navigation need no custom JavaScript, and no jQuery validation is loaded for their forms.

### Shopping cart

CartController exposes explicit GET/POST actions, with Customer authorization, authenticated user IDs, form validation, antiforgery and live account eligibility. Core rechecks eligibility independently using AccountService. CartNavigationViewComponent shows the total quantity only to eligible Customers. The public menu receives the current cart DTO and offers available dishes; cart pages and confirmations render plain models and use the shared Midnight Orange styles.

CartService uses the existing Cart and CartItem entities. The unique Cart.UserId index prevents concurrent duplicate carts. Every mutation loads the owned cart with its items, checks eligibility, and updates the existing cart's UpdatedAtUtc in the same SaveChangesAsync as the line changes. The deliberate parent UPDATE advances Cart.RowVersion to serialize competing changes, including new lines without a database composite unique index. EF's atomic save rolls back all item changes on a concurrency/FK failure. Competing commands may return a controlled conflict; successful repeated additions increase a single line and respect the 1–99 boundary. Quantity, removal, replacement and clear forms carry the current cart version so stale commands cannot overwrite newer contents. Replacement and clear use explicit confirmation pages. No SQL locking, schema change or separate execution framework is needed.

Additions and increases use the current browsing district and existing catalog service for approval, administrative activity, active coverage, Sofia schedule, acceptance preference, and dish/category activity and availability. Cart contents remain when a location, price or availability changes. Decreases and removal remain available for unavailable items. Prices and the common fee come from current database records; no submitted amount is accepted. These checks do not reserve food or prices and checkout still needs independent validation and snapshots. No order or payment writes occur.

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

Handwritten application namespaces are block-scoped; constructors are traditional; properties use get/set with blank lines. Required strings/reference navigations use `null!`, optional fields are nullable, and collections are `ICollection<T>` with `new List<T>()`. Using static for nested DataConstants classes is used without ambiguity. Other initializers/defaults are not changed merely for formatting. Generated migrations/snapshots, third-party assets and stable test infrastructure retain their existing style. Entity properties, persisted enum numbers, Fluent API, DataConstants and all existing migrations remain unchanged by the readability refactor; the remaining short Data enum/role declarations only adopt block namespaces.

## Current code and upcoming changes

The simplified model is implemented in the entities, context, 12 migrations and snapshot: 21 business + 7 Identity tables, 206 columns and 31 CHECK constraints. It has direct owner/category/dish links and a common delivery fee. The code schema is in [database.md](database.md) and the [ER diagrams](database-diagram.md); the [change plan](database-change-plan.md) preserves implementation history and legacy-data guards. These artifacts do not establish which migrations or records exist in a particular local database.

Stage 2 authentication disables RequireConfirmedAccount/RequireConfirmedEmail, keeps unique email and lockout, and enforces the approved password rules. Registration assigns only Customer in one SQL transaction. ActiveAccountSignInManager rejects inactive accounts; full blocking/session termination and pending-block eligibility remain separate tasks. Role definitions are provisioned only through the explicit --seed-roles/reference seeding paths; ordinary startup does not write roles. The real application database was not accessed by the implementation tests.

Web is the startup project for EF tooling and owns UserSecretsId. DefaultConnection comes from configuration; appsettings.json has no local connection string. There are no startup migrations or EnsureCreated. The seeder is opt-in; demo mode is only for Development/Testing.

SQL tests use their own disposable databases through SqlTestDatabase. HTTP tests use TestApplicationFactory with early host configuration and Testing without User Secrets. CI has separate jobs for tests without a database and SQL Server. An old result is not a current check. For the distinction between the technical foundation and future services, see the [plan](development-plan.md).

PR #17 merged profile and saved-address management; PR #18 merged the English Midnight Orange UI using the shared Razor/CSS design. Profile and saved-address management are implemented. AccountService owns profile reads/updates and live Customer eligibility; CustomerAddressService/ICustomerAddressService and plain DTOs stay under Accounts. CustomerAddressesController handles explicit GET/POST actions; existing Identity Manage/Index handles trimmed names (2–50), optional phone and read-only email. The individual ChangePassword page uses UserManager.ChangePasswordAsync and SignInManager.RefreshSignInAsync with existing hashing/security settings. Address operations use ordinary LINQ and one SaveChangesAsync, without SQL locks, extra transactions or schema changes. They verify current ownership and Customer eligibility independently of MVC; supported combinations are Customer, Customer + Restaurant and Customer + Courier, with no Admin, inactive or pending-block account. Address edits use last-write-wins; there is no new rowversion/default-address field. Automatic reference/new demonstration seeding and navigation-query optimization remain postponed. External map API integration and associated JavaScript remain outside the implemented catalog.


### Permanent readability reference

The actual local Web-Shop-Ozone source, especially CartService, OrderService, GameService, AdminGameService and AdminUserService with their interfaces, controllers, models/context and tests, is the permanent readability reference. Use its visible queries and explicit assignments; retain DishDrop async/await and independent Web/Core/Data boundaries. Do not copy blocking Identity waits, cart deletion to bypass references or weaker security policies. Ozone remains read-only.
