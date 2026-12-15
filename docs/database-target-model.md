# Approved database target model — Q6

## Status and boundaries

The user approved the structure below after decisions Q1–Q5 and Q7. The simplified structure is implemented in the repository through PR #14. This document preserves the approved model and historical design boundaries; it does not prove the schema/data of a particular local database or authorize applying migrations. Operational cart/order/delivery/blocking rules below remain requirements for separately assigned services.

**21 business + 7 standard Identity tables = 28 application tables.** The infrastructure table `__EFMigrationsHistory` is additional. The current repository model has these 28 application tables. A populated legacy database still requires verified transfer/retention decisions; this count is not permission for immediate DROP.

The current schema is in [database.md](database.md) and [database-diagram.md](database-diagram.md). For conflicts, data, and sequence, see [database-change-plan.md](database-change-plan.md); product rules and Q4 are in [project-specification.md](project-specification.md).

## Identity and accounts

`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens` are preserved. Standard Identity keys, password hashes, stamps, and relationships are preserved; no separate Customer/Admin tables.

`ApplicationUser` retains `FirstName`, `LastName`, `PhoneNumber`, `CreatedAtUtc`, `IsActive` and includes `IsBlockPending`. Approved input rules are Q4. Legacy constraints are changed only after diagnostics; for example, a historical name over 50 characters is not automatically truncated.

- `IsActive=true, IsBlockPending=false`: no blocking has been requested.
- `IsActive=true, IsBlockPending=true`: new work and protected customer actions are prohibited; only the agreed completion of already accepted orders/the assigned delivery is permitted. This state does not retain Customer rights.
- Final blocking: `IsActive=false`, ended pending state, and terminated active sessions. It occurs immediately if there is no current work.
- For an owner, we wait for all already accepted orders to reach “Готова за вземане”; for a courier, completion of the assigned delivery. Requesting and finalizing blocking are coordinated with concurrent checkout/accept/claim actions; an enum/flag alone does not enforce the process.
- Admin has only Admin. The standard role relationship remains; valid combinations are enforced on the server as well. No bulk reassignment of legacy roles.

No new product transitions are added for blocking. The already agreed administrative failure for an order not received after pickup remains applicable; Admin is not granted the right to set “Доставена”.

## Business tables and target fields

The table describes the approved structure now implemented in the EF model. Exact current SQL types, nullability, constraints and migration details are in [database.md](database.md). Its presence does not mean every business workflow is implemented.

| № | Table | Target fields |
| --- | --- | --- |
| 1 | `DeliveryArea` | `Id`, `Name`, `NormalizedName`, `IsActive` |
| 2 | `CustomerAddress` | `Id`, `UserId`, `DeliveryAreaId`, `StreetAddress`, `Entrance`, `Floor`, `Apartment`, `DeliveryInstructions` |
| 3 | `Restaurant` | `Id`, `Name`, `Slug`, `Description`, `Address`, `PhoneNumber`, `ImagePath`, `ApprovalStatus`, `IsActive`, `IsAcceptingOrders`, `CreatedAtUtc`, `RowVersion`, `OwnerId`, `DeliveryAreaId`, `DeliveryFee` |
| 4 | `RestaurantWorkingPeriod` | `Id`, `RestaurantId`, `DayOfWeek`, `OpensAt`, `ClosesAt` |
| 5 | `RestaurantDeliveryArea` | `RestaurantId`, `DeliveryAreaId`, `IsActive` |
| 6 | `CourierProfile` | `UserId`, `ApprovalStatus`, `VehicleType`, `IsAvailable`, `CreatedAtUtc`, `ApprovedAtUtc`, `RowVersion`, `IsActive` |
| 7 | `CourierDeliveryArea` | `CourierId`, `DeliveryAreaId` |
| 8 | `RestaurantApprovalHistory` | `Id`, `RestaurantId`, `FromStatus`, `ToStatus`, `ChangedByUserId`, `ChangedAtUtc`, `Reason` |
| 9 | `CourierApprovalHistory` | `Id`, `CourierId`, `FromStatus`, `ToStatus`, `ChangedByUserId`, `ChangedAtUtc`, `Reason` |
| 10 | `MenuCategory` | `Id`, `Name`, `NormalizedName`, `IsActive`, `DisplayOrder`, `RestaurantId` |
| 11 | `Dish` | `Id`, `MenuCategoryId`, `Name`, `Description`, `ImagePath`, `IsActive`, `IsAvailable`, `DisplayOrder`, `CreatedAtUtc`, `RowVersion`, `Price`, `PortionText` |
| 12 | `Cart` | `Id`, `UserId`, `RestaurantId`, `UpdatedAtUtc`, `RowVersion` |
| 13 | `CartItem` | `Id`, `CartId`, `Quantity`, `DishId` |
| 14 | `Order` | `Id`, `OrderNumber`, `CustomerId`, `RestaurantId`, `Status`, `Subtotal`, `DeliveryFee`, `TotalAmount`, `CurrencyCode`, `CustomerNote`, `CreatedAtUtc`, `CheckoutToken`, `CheckoutRequestHash`, `RestaurantNameSnapshot`, `PickupCitySnapshot`, `PickupAddressSnapshot`, `PickupPhoneSnapshot`, `RowVersion` |
| 15 | `OrderDeliveryAddress` | `OrderId`, `DeliveryAreaId`, `RecipientName`, `PhoneNumber`, `CityName`, `AreaName`, `StreetAddress`, `Building`, `Entrance`, `Floor`, `Apartment`, `DeliveryInstructions` |
| 16 | `OrderItem` | `Id`, `OrderId`, `DishName`, `Quantity`, `LineTotal`, `DishId`, `UnitPrice` |
| 17 | `OrderStatusHistory` | `Id`, `OrderId`, `FromStatus`, `ToStatus`, `ChangedByUserId`, `ChangedAtUtc`, `Reason` |
| 18 | `Payment` | `Id`, `OrderId`, `Method`, `Status`, `Amount`, `CurrencyCode`, `CollectedAtUtc`, `CollectedByUserId`, `RowVersion` |
| 19 | `Delivery` | `Id`, `OrderId`, `CourierId`, `DeliveryAreaId`, `Status`, `CreatedAtUtc`, `AssignedAtUtc`, `PickedUpAtUtc`, `DeliveredAtUtc`, `RowVersion` |
| 20 | `DeliveryAssignmentHistory` | `Id`, `DeliveryId`, `CourierId`, `AssignedAtUtc`, `ReleasedAtUtc`, `ReleaseReason`, `AssignedByUserId`, `ReleasedByUserId` |
| 21 | `DeliveryStatusHistory` | `Id`, `DeliveryId`, `FromStatus`, `ToStatus`, `ChangedByUserId`, `ChangedAtUtc`, `Reason` |

`OrderDeliveryAddress.Building` and the other historical address fields are preserved for reading old snapshots, even though there is no separate Building field in the form/CustomerAddress. Submitted addresses are not changed when a customer address is removed.

`OrderItem.UnitPrice` is the portion price for new orders; `LineTotal = UnitPrice * Quantity`. No automatic conversion of historical variants/options to a new unit price. Old snapshots and texts are preserved through separately approved transfer, transitional reading, or archive.

`DeliveryAssignmentHistory` includes nullable `AssignedByUserId` and `ReleasedByUserId` actor FKs. Unknown legacy actors are not invented; release-actor consistency is constrained. CourierId is not assumed to be the actor of an administrative release. See the migration design for the preserved legacy-data boundary.

## Relationships and constraints

- `Restaurant.OwnerId → AspNetUsers.Id` with unique OwnerId: one owner/one restaurant. Current conflicts block transfer; the first owner is not selected.
- Sofia is the only city; `City` is removed. `DeliveryArea` contains 24 officially verified districts with a unique normalized name. `Restaurant.DeliveryAreaId` is the area of the physical address, while `RestaurantDeliveryArea` is delivery coverage.
- `CustomerAddress → User, DeliveryArea`; CustomerAddress has no Label/IsDefault/Building. Street and number are in StreetAddress; Entrance/Floor/Apartment/DeliveryInstructions are optional.
- `RestaurantWorkingPeriod` retains Id and has UNIQUE RestaurantId/DayOfWeek, day 0..6, and ClosesAt > OpensAt. A missing record means a day off. No overnight intervals.
- Area join tables retain their composite keys. NONCLUSTERED settings for long Identity keys are not mechanically removed.
- `MenuCategory.RestaurantId → Restaurant.Id`; unique NormalizedName within the restaurant. No separate Menu table.
- `Dish.MenuCategoryId → MenuCategory.Id`; Price and PortionText replace variants. The image is a URL; allergens are text in Description.
- `Cart.UserId` is unique; RestaurantId may be NULL for an empty cart. `CartItem → Cart, Dish`; integer Quantity 1..99. All line items must be from the cart's restaurant; enforcement belongs to the future cart/checkout service, not an implemented workflow.
- `Order → Customer, Restaurant`; OrderNumber and CheckoutToken are unique. Hash protection, snapshots, amounts, currency, and RowVersion are preserved.
- `OrderDeliveryAddress.OrderId` is PK/FK; retains recipient, area, and address as a snapshot. No FK to CustomerAddress.
- `OrderItem → Order, Dish`; retains a copy of the name and price. A used dish is deactivated rather than deleted.
- `Payment.OrderId` and `Delivery.OrderId` are unique. CashOnDelivery remains the only method.
- At most one active delivery per Courier and one open assignment per Delivery; concurrency and filtered-index protections are preserved with consistent enum values.
- Histories retain their links to order/delivery/application and actors. Reasons, times, and already collected money are not erased.
- Domain FK are NO ACTION; Identity cascade relationships remain standard. Historical records are not deleted through the application.

New input values follow approved Q4: first/last name 2–50, restaurant/dish names 2–100, category name 2–50, restaurant description 10–1000, dish description 5–1000, PortionText 1–50, Dish.Price 0,01–999,99 EUR, restaurant fee 0–99,99 EUR, and Quantity 1–99. Money uses decimal with two places. Existing financial snapshots do not mechanically receive new maxima.

## What is removed from the target model

City, RestaurantStaff, RestaurantScheduleException, RestaurantScheduleExceptionPeriod, CuisineType, RestaurantCuisineType, Menu, DishVariant, DishOptionGroup, DishOption, Allergen, DishAllergen, DishOptionAllergen, CartItemOption, OrderItemOption, Review, ReviewReply, SupportTicket, SupportTicketMessage, Notification, and AuditLog: 21 of the original 42 business tables in total. They are absent from the current EF model; migration guards still prevent unapproved loss of populated legacy data.

The minimum amount, fees by area, separate ETA fields, ClosesNextDay, customer Label/IsDefault/Building, and notes on individual cart/order items are removed for the new model. Removal of legacy columns/tables follows an approved retention plan, not this list alone.

## Remaining product clarification before implementation

There is no agreed handling for already submitted but unaccepted “Нова” orders with a suspended restaurant or requested/final blocking of the owner. Q7 permits completion only of already accepted orders. The clarification is in the [specification](project-specification.md); no automatic cancellation, status, or permissions are added by assumption. It does not change the approved table list but is resolved before the corresponding implementation.

## Specific next task for Codex — technical design, no DB changes

**Historical assignment:** the technical design and guarded migrations have since been implemented. The original instructions below are retained for traceability, not as the next pending task or authority to repeat them.

Work on a suitable separate branch and preserve user changes. Read AGENTS, the specification, this model, the current schema, and the migration plan.

1. Compare the target 21 business/7 Identity tables with the actual entities/context/migrations, seeder, tests, and SQL. Describe every column/FK/index/check change.
2. Prepare an exact schema design: new names/types/nullability/defaults, Q4 to DataConstants, IsBlockPending and courier IsActive, assignment actor fields, images/URL, and address snapshots. Do not invent constraints for unspecified fields.
3. Propose an explicit source→target enum mapping for Order/Delivery/Payment and histories without reordering old numbers or assuming successful delivery.
4. Prepare a list of conflicting legacy data for a separate authorized inventory: owner, variants/prices, fees, areas, schedules, roles, snapshots, and removed data. Do not connect to the application database or delete/merge records.
5. Divide implementation into expand, approved backfill, constraints, and contract, with criteria for SQL upgrade checks, atomicity, seeding, and history preservation.

The result is a Markdown technical design and a report on unresolved legacy mappings. Do not create migrations or code, edit SQL/config/secrets, or apply database changes in this next preparatory task. Implementation is assigned separately after review of the specific design.
