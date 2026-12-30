# Development plan

This plan separates the actual technical foundation, school Stage 1, the upcoming initial working version, and future ideas. The sources are the two Word documents dated 16.11.2026 and the subsequent approved decisions Q1–Q7; the [specification](project-specification.md) incorporates them with acceptance criteria. A planned task does not authorize implementing the whole list.

## Actual state of the code

### Current implementation

Source baseline: main merge commit `282f534` (PR #18, Midnight Orange UI Redesign), including merged PR #17 (customer profile and saved addresses). PR #19 merged the cart at main commit `5b3e617`. PR #20 merged checkout at main commit `dbb8f49`. The customer-order slice follows it. This inventory does not establish applied migrations or records in a local database.

| Area | Implemented slice |
| --- | --- |
| Architecture | net10.0 Web/Core/Data and two test projects; concrete services/interfaces and plain DTOs |
| Authentication | Customer-only registration, login without confirmation, inactive sign-in refusal and POST logout |
| Profile/addresses | Existing Identity profile with validated names/optional phone, read-only email and password change; owned saved-address CRUD and catalog selection (PR #17) |
| UI | English Midnight Orange responsive Razor/HTML/CSS design and approved reference assets (PR #18) |
| Shopping cart | Persistent single-restaurant cart, quantities, removals, confirmed clear/replacement, live EUR totals and availability feedback; cart branch implementation |
| Applications/Admin | Restaurant submission/status, same-record rejected resubmission, Admin approval/rejection and atomic role/history changes; courier applications remain postponed |
| Owner management | Information, weekly schedule/day off, active delivery coverage, common fee and acceptance preference |
| Menu management | Category/dish operations, display order, activity/availability, protected deletion/deactivation and rowversions |
| Public browsing | Address-first home, manual active district, restaurant name search, coverage-based visibility and public menus |
| Browsing address | Server-side Session, 30-minute sliding idle timeout, manual or owned saved selection; live saved-data revalidation and logout/account-switch clearing |
| Persistence | 12 migrations; simplified 21 business + 7 Identity tables, 206 columns and 31 CHECKs |
| Tests/CI | HTTP/service/metadata and disposable SQL regressions; separate CI jobs; UnitTests remains empty |

The previous technical audit of PR #14 commit `8d72fb9eec64f8e382d0a91eb8e0519643376fd5` reported zero Release build warnings/errors, 284 passing integration tests with zero failed/skipped, no pending EF model changes and no confirmed P0 issue. These are historical audit results, not the result of the later profile/address verification. Current run results belong to the implementation report.

### Historical PR #2 baseline

The table below preserves the historical baseline at `4d46cd3` on main, merge of PR #2. It is not a current inventory; use the current implementation table above for implemented functionality.

| Area | Present in the repository | What does not follow from this |
| --- | --- | --- |
| Structure | One net10.0 solution, Web/Core/Data, and both test projects with current references | No services in Core; Services does not exist yet |
| Web | Home/Privacy/Error, Identity Register/Manage, traditional Program.Main | No restaurant/courier/admin business panels or checkout |
| Identity | ApplicationUser, standard roles, unique email, RequireConfirmedAccount=true | Register does not yet assign Customer; no Restaurant + Courier prohibition or complete IsActive/session blocking |
| Persistence | Broad model with staff, menus, variants/options, histories, reviews/support/notifications/audit | The new simplification has not been applied; entities/enums are not services |
| Schema | Two migrations, snapshot, idempotent SQL script, DB description, and ER diagrams | The application development database is unconfirmed without a separate check |
| Seeding | Explicit reference/demo seeder, ownership guard, and rollback tests | Still uses Демоград, staff, two restaurants per owner, and variants; not the new initial scope |
| Tests/CI | HTTP/Identity, metadata, and disposable SQL Server tests, separate CI jobs | UnitTests has no business tests; no coverage of future services |

The historical PR #2 inventory was a documentation-only review. The historical table above does not describe the current implementation; the dated audit summary is not a current successful run. The previous plan points to a historical [CI run for commit 45bdd38](https://github.com/IvoShomov2/DishDrop/actions/runs/43653724491); it does not prove a result for today's branch and has not been checked now.

## School Stage 1 — concept and technical foundation

This is not the initial working version with all roles and screens. The checklist follows the initial Word document:

| Material/action | Status |
| --- | --- |
| Concept, goal, tasks, expected results | The product specification is prepared; formal school formatting/confirmation are separate |
| Preliminary research | Not verified as completed here |
| Introduction in the school template | Not verified; Markdown documentation does not automatically replace it |
| Initial structure | Present in the code |
| Designed/created database | The model/migrations and historical SQL tests are present; the application database and VS/SSMS check await confirmation |
| GitHub repository | Remote/history are present; [repository](https://github.com/IvoShomov2/DishDrop) |
| Consultant access | Unconfirmed; not changed in this task |
| Links to code/documentation and a brief description of features | Navigation is prepared; submission is confirmed separately |
| Consultant approval | Not confirmed and not assumed |

The previous plan records school Stage 1 by 16.11.2026. This does not make the entire working version a requirement for that deadline. It also records 18.12.2026, 12.02.2027, 26.03.2027, and final submission by 19.04.2027, research into at least three applications, and 65% unit coverage for the final stage. These details are checked against the actual individual school assignment; the new Word documents do not replace it. No coverage threshold or deployment is added to CI in this task.

## Upcoming initial working version

Each task is assigned separately. The criteria below supplement REG/CUSTOMER/OWNER/CATALOG/CHECKOUT/STATUS/DELIVERY/PAYMENT-HISTORY/ADMIN/DELETE from the specification without expanding the product.

### Model preparation and change

**Historical sequence:** S1–S5 preserve the original dependencies and acceptance criteria. The current guarded schema/migration implementation is recorded in [database-change-plan.md](database-change-plan.md); these rows are not a pending instruction to repeat simplification or access the application database. Populated legacy transfers still require their own decisions. Automatic reference and new demonstration seeding remain postponed.

| Task | Dependency | Acceptance criterion |
| --- | --- | --- |
| S1. Decisions and authorized inventory | Before the new model | Apply approved Q1–Q7 and the [target model](database-target-model.md) with 21 business + 7 Identity tables; a specific database, backup/restore, and conflicts in owners/roles/variants/fees/areas/histories. No automatic deletion. Q1 permits ordering from one's own restaurant; Q2 prohibits self-delivery; Admin is separate under Q3. Fields follow Q4, allergens are text under Q5. Q6 accepts IsBlockPending/IsActive; technical design and legacy mappings are reviewed before the corresponding migration. |
| S2. Technical design and approval of legacy mappings | S1 | Verified 21 business/7 Identity tables according to the target model, exact column/FK/index/check changes, enum map, source→target map for each conflict, and retention policy; example names are not generated code. |
| S3. Preparatory expand/backfill | S2 and a separate assignment | Approved ownership, geography, catalogue/fee relationships without losing old data; conflicts stop processing with diagnostics. |
| S4. Cart, snapshots, statuses, and contract | Verified S3 | Approved cart policy; preserved account IDs, snapshots, amounts, collected money, and histories; new constraints checked with SQL; removal only after approved transfer/archive. |
| S5. Seeder, upgrade tests, and factual DB docs | S3/S4, coordinated with them | Sofia/24 officially verified areas, valid owner–restaurant demo model without Employee/variants; secrets outside Git; repeat/rollback/ownership and legacy upgrade checks; updated script and actual ER diagrams after application. |

Details are in [database-change-plan.md](database-change-plan.md). The approved list and historical technical-design assignment are in [database-target-model.md](database-target-model.md); it does not authorize migrations, DB connection, or code changes. S3–S5 may be divided into more small migration tasks, but partially inconsistent schema/service changes are not applied.

Before implementing F11, resolve the behavior described in the [specification](project-specification.md) for already submitted but unaccepted “Нови” orders when the restaurant is suspended or blocking of the owner is requested/finalized. Automatic cancellation or a new Admin permission is not assumed. This is separate from the already approved Q7 for finishing accepted/assigned operations.

### Business services and MVC interface

| Task | Dependency | Acceptance criterion |
| --- | --- | --- |
| F1. Registration and customer profile/addresses | Approved account/address model, Q4 | Authentication slice implemented: public Customer-only atomic registration, login without confirmation, inactive sign-in refusal, POST/antiforgery logout and explicit role provisioning. Profile and owned saved-address CRUD/selection are now implemented, with read-only email, Identity password change and browsing Session isolation. REG/CUSTOMER: Customer rights, unique email, deferred confirmation without EmailConfirmed=true; own data; FormModels separate from entities. |
| F2. Applications and administrative approvals | F1, ownership/courier model, Q3 | Restaurant application/Admin review is implemented; courier applications remain postponed. Same application after rejection; reason; rights only after approval; prohibited combinations and concurrency checked on application/approval. |
| F3. Own restaurant, schedule, and coverage | F2 and approved geography | Owner-management slice implemented at `/MyRestaurant`: information, weekly days off/intervals, soft-active coverage and acceptance preference, separate saves, ownership/eligibility and rowversion checks for versioned entity writes. Category/dish CRUD is implemented in F4; ordering remains separate. OWNER/CATALOG-EDIT: information/URL, one daily interval or day off, common non-negative EUR fee, temporary stop, no minimum; other owners' IDs are refused. |
| F4. Categories/dishes and deletion | F3, Q4/Q5 | Owner slice implemented at `/MyRestaurant/Menu`: categories and dishes with one price, free-text quantity, URL, separate activity/availability, owner eligibility, server validation and concurrency checks. Empty-category deletion, ordered-dish deactivation with unchanged history, and cart-reference physical-deletion refusal with explicit deactivation. No custom JavaScript or schema changes; public catalog remains F5. |
| F5. Public catalog | F3/F4 for real catalog data; address-selection slice below | Implemented with a 30-minute server-session browsing selection. HOME-ADDRESS/ADDRESS-SELECT/CATALOG-LOCATION and CATALOG-VIEW: address-first home, manual active district, visible changeable browsing location, active delivery coverage (not physical district), name search, public categories/dishes, truthful availability and empty states; no cuisine/rating filters. The cart and checkout are implemented in F6 and F7. |
| F6. Cart | F1/F4/F5 | Implemented: one persistent cart and restaurant per Customer, confirmed clearing/replacement, quantities 1..99, removal, fresh price/fee totals, ownership/eligibility, availability and district checks, atomic concurrency and responsive UI. Cart values are not reservations or final order prices. |
| F7. Checkout and snapshots | F6, approved Q1 | Implemented checkout and New order creation, merged in PR #20. My Orders adds customer-owned active/history lists, original snapshots, status history and atomic New cancellation. CHECKOUT: repeated server check, confirmed price/fee change, refusal for unavailable dish/another customer's address, no duplicates/partial records. |
| F8. Owner processes orders | F7 | Implemented. STATUS: acceptance/rejection with reason, sequential Preparing/Ready, own orders only; no editing submitted content. Existing rowversions prevent competing cancellation/acceptance; rejection atomically cancels the unpaid payment and unassigned delivery with both histories. |
| F9. Courier coverage, claiming, and release | F2/F8, approved Q2 | DELIVERY: personal data after claiming, only Ready/free/allowed area, one active assignment, atomic concurrency; release with reason only before pickup. |
| F10. Pickup, delivery, and cash payment | F9 | Order is “В доставка” at pickup; one action for Delivered/Paid and collector/time; repetition/partial failure does not damage history/money. |
| F11. Blocking, suspension, and problem cases | F2, approved model for Q7, resolved clarification for unaccepted “Нови” orders, and coordination with F7–F10 | ADMIN: When blocking is requested, new orders/acceptances/claims are prohibited immediately. The owner finishes only already accepted orders through “Готова за вземане”, and the courier finishes the already assigned delivery. After completion, the account is fully blocked and its active sessions are terminated; without current work, this happens immediately. Requested blocking and a finally blocked account are distinct states. IsBlockPending/IsActive are accepted in Q6; atomic checks and legacy transfer are specified in the technical design. Professional suspension alone preserves Customer rights and permitted completion with an active account and no blocking request: the owner finishes already accepted orders through “Готова за вземане”, and the assigned courier finishes the assigned delivery; an eligible courier may claim, pick up, and deliver an already accepted order from a suspended restaurant. New orders for a suspended restaurant and new claims by a suspended courier are refused. For an order not received after pickup, Admin sets “Неуспешна” through the panel with a mandatory reason and an account of whether money was collected, without erasing previously recorded collection. Only the assigned courier confirms “Доставена”; Admin has no such action. No automatic cancellation or deletion; no unconfirmed statuses, transitions, or permissions are added. |
| F12. Acceptance of the initial version | F1–F11 | Functional/authorization/concurrency/SQL and manual scenarios for all criteria; unauthorized access, duplicate ordering, delivery-claim races, amounts, and history checked; actual limitations/results documented. |

Each F task implements only its own services with interfaces in Core and the necessary MVC parts in Web. No advance generation of empty services/folders or general abstractions.

### Stage 2 address-first demonstration

Implemented sequence: **Home → select address/district → eligible restaurants → restaurant menu**, as specified in the [customer journey](project-specification.md#address-first-home-and-customer-journey) and [design guidance](design.md#4-phase-a--existing-screens). Browsing is anonymous and uses existing owner-managed records; it does not establish that ordering is implemented or that the application database contains catalog data.

- F2's restaurant application/Admin approval slice is implemented; courier applications remain future work. Keep the existing restaurant and Identity entry routes, and distinguish them from future courier functionality on the implemented home.
- F3 owner restaurant management is implemented and supplies real restaurant information, optional image URLs, weekly schedule, active district coverage, common fee, and acceptance preference. F4 category/dish CRUD is implemented and supplies real menu content. F5 now reads that data for the public catalog/menu; approved restaurant records alone do not prove that the application database is populated or ordering is available.
- The F5 home/address-selection slice is implemented: Sofia heading and primary action, “How DishDrop works”, authentication/partner entries, street/number plus a manually selected active district. The approved server-side Session has a 30-minute sliding idle timeout; anonymous selection creates no saved-address row and requires no schema expansion. There is no geocoding or location permission.
- Implemented F5 against F3/F4 data: visible/changeable selected location, coverage-based eligible restaurant cards with truthful availability/empty states, and anonymously browsable categories/dishes. Verify HOME-ADDRESS, ADDRESS-SELECT, CATALOG-LOCATION, and CATALOG-VIEW without invented business data. Eligible Customers can now choose an owned saved address or a different temporary address; anonymous manual selection remains available.
- The subsequent Stage 3 cart slice implements F6. F7 checkout and customer order history/cancellation are implemented. F8 owner order processing is implemented. F9–F11 delivery/administrative workflows remain separately assigned.

The approved temporary Session adds no database schema, API integration, courier form or product sector. The remaining unaccepted-order suspension/blocking clarification is unchanged and does not authorize an assumed operational transition.

### Remaining Stage 2 preparation

The demonstration target for 18 December 2026 remains **Home → select address/district → eligible restaurants → public restaurant menu**, with owner management and Admin review available as supporting workflows.

- Midnight Orange UI consistency and responsive redesign are merged through PR #18.
- Documentation synchronization and review against the code; this update does not establish that every preparation item is finished.
- Demonstration-data preparation using separately authorized existing/manual mechanisms; the actual local records are not checked here.
- Final build, regression and browser verification for the exact demonstration commit.
- Chapter 2 in the required school format; not confirmed complete by Markdown files.
- Demonstration rehearsal and consultant preparation, access and approval; not assumed complete.

### Stage 3 — functional shopping flow

F6 was merged in PR #19 following the Stage 2 profile and redesign merges. The supported journey is sign in → choose delivery district → browse an eligible restaurant → add dishes → manage the persistent cart. Acceptance CART is implemented with disposable SQL and HTTP regression coverage. F7 checkout/order creation was merged in PR #20. Customer order history and cancellation were merged in PR #21. F8 restaurant order processing is implemented; F9–F10 courier delivery and cash payment, F11 coordinated administrative operations and F12 initial-version acceptance remain pending. The cart does not create orders or reserve items or amounts.

### Explicitly postponed work

Profile-name validation, owned saved-address management and browsing Session clearing/revalidation are now implemented. Email editing/recovery remain outside this slice; automatic reference-data seeding, new demonstration-data seeding and navigation-query optimization remain postponed.

Courier applications/delivery and external map API integration with associated JavaScript remain separate assignments. Their approved requirements and dependencies are unchanged; postponement does not turn them into Stage 2 catalog defects or authorize implementation.

## Future enhancements and final submission

[future-improvements.md](future-improvements.md) contains deferred capabilities. They are not S/F criteria and are assigned separately after the main process. Allergens are described as text for the dish under resolved Q5, without separate tables; a more structured feature requires a new assignment.

Publishing, running on another computer, security/SQL Injection/XSS, browsers/devices, final materials, and school tests are planned according to the individual assignment. They are not declared completed or dropped through simplification. Prepared Markdown files are not consultant approval.
