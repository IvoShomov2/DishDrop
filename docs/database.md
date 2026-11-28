# DishDrop database

> **Current schema, not the target simplified model.** Describes actual entities, mappings, and preserved migrations. Simplification under the Word documents dated 16.11.2026 is only planned and has not yet been applied: see [database-change-plan.md](database-change-plan.md). The current product agreement is in [project-specification.md](project-specification.md), and deferred capabilities are in [future-improvements.md](future-improvements.md). Historical checks below are not a new run or confirmation of the application database in this Markdown task.

## Status and general decisions

The model is implemented in Data with attributes in entities, DataConstants for lengths,
SQL types and CHECK/filter expressions, and additional Fluent API directly in
ApplicationDbContext.OnModelCreating, grouped by area without separate Configure methods.
Required/MaxLength, Table/Column, Key/ForeignKey, and Timestamp are in entities.
Precision preserves the original precision/scale facets together with the Column SQL type.
Nullable properties do not receive Required. SQL CHECK constraints remain
explicitly registered in DbContext, without replacement by Range.
Composite PK (including NONCLUSTERED), relationships with NO ACTION, indexes,
defaults, and standard Identity key lengths are also set there after base.OnModelCreating.
There are 42 new business tables and an extended AspNetUsers; standard
AspNetRoles, AspNetUserRoles, AspNetUserClaims, AspNetUserLogins, AspNetUserTokens, and
AspNetRoleClaims are preserved. ApplicationUser inherits IdentityUser with a string key.
Other keys are int IDENTITY, except composite PK and PK/FK records.
Composite PK for RestaurantStaff and CourierDeliveryArea are NONCLUSTERED:
nvarchar(450) + int may exceed the 900-byte clustered key limit. Thus
the original maximum Identity key length remains supported;
this was checked with a 450-character user ID on SQL Server.
Each FK has an explicit navigation property; no unexpected shadow FK.

Money is decimal(18,2); PortionQuantity is decimal(18,3). Initial currency EUR,
the code is exactly three uppercase ASCII letters. CheckoutToken is uniqueidentifier,
CheckoutRequestHash is 64 hex characters (future SHA-256 hash of a canonicalized request).
datetime2 fields with Utc are UTC by agreement; the SQL type does not retain a timezone.
Future services must supply UTC. Working hours use time and date,
local to Europe/Sofia; DayOfWeek is .NET Sunday=0 through Saturday=6.
No GPS/geocoding or automatic verification of a street against an area.

Each enum is stored as int with explicitly assigned numeric values that must not be reordered
and a domain CHECK. This checks the allowed value, not transitions.
DeliveryStatus: AwaitingCourier=0, Assigned=1, PickedUp=2, Delivered=3, Failed=4,
Cancelled=5. The CourierId index uses the SQL Server predicate
`[Status] IN (1, 2)`; it has been applied and proven on LocalDB SQL Server.

## Deletion and concurrency

All business-model FK, including those to ApplicationUser, are NO ACTION.
Physical deletion of a used catalog/account/order is refused by SQL Server.
This avoids multiple cascade paths and erasure of financial/delivery/admin histories.
The original internal Identity cascade relationships are unchanged.
Deactivate used catalog records. Deleting a whole aggregate, if
needed for an empty cart, requires an explicit operation for dependencies.

RowVersion is SQL Server rowversion (8-byte concurrency token) on Restaurant,
CourierProfile, Dish, Cart, Order, Payment, Delivery, Review, and SupportTicket.
EF refuses a stale update with DbUpdateConcurrencyException. This does not replace
transactional coordination between aggregates. No mechanical IsDeleted/timestamps
or rowversion on join tables. Existing Identity ConcurrencyStamp remains.

## Identity and migrations

RequireUniqueEmail=true and a filtered unique EmailIndex for non-empty NormalizedEmail.
NULL/empty legacy values remain permitted. Names are NOT NULL with max 100.
For old users, FirstName/LastName receive an empty string (unknown),
IsActive=true, CreatedAtUtc=upgrade time, not a fabricated historical date.
Register requires names; Manage allows them to be filled in. New names are not
derived from email. RequireConfirmedAccount=true is preserved. Roles are standard
Identity roles, many-to-many; RoleNames contains the four central names.
Registration does not grant privileged roles; future provisioning/authorization
must use separate operations. IsActive is a model field; the administrative
blocking/session-revocation process is not yet implemented.

00000000000000_CreateIdentitySchema is preserved. The new migration is
20261114175432_AddInitialBusinessSchema. Up has no DropTable/DropColumn and only
replaces EmailIndex with a unique index, adds four user columns, and adds business tables.
Before changes, duplicate nonempty NormalizedEmail values are checked and a SQL
error 51000 is thrown with diagnostics; no automatic merging/deletion.
Down is a destructive rollback of the new schema and is not a way to repair data.

The supplied idempotent script is [sql/initial-business-schema.sql](sql/initial-business-schema.sql).
It contains both migrations and checks against __EFMigrationsHistory, without credentials,
passwords, demo accounts, or a connection string. Running it twice has been tested.
It runs in a database selected in advance; no USE/CREATE DATABASE.
Startup has no EnsureCreated or automatic migrations.

## Table catalog

Below, ? means nullable. Other fields are NOT NULL; int PK is IDENTITY,
except PK/FK. sN means nvarchar(N), byte[] RowVersion is rowversion.
All FK below are NO ACTION. EF also creates standard FK indexes if they are not
covered by a PK/another index. Listed additional indexes are those explicitly defined in configurations.
Only new fields are listed for AspNetUsers; standard Identity fields
(Id, UserName, Email, hashes, stamps, lockout, etc.) remain without loss.

### ApplicationUser → AspNetUsers

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| FirstName | s100 |  |
| LastName | s100 |  |
| CreatedAtUtc | DateTime |  |
| IsActive | bool |  |

UNIQUE EmailIndex WHERE NormalizedEmail IS NOT NULL AND NormalizedEmail <> N''.

### City

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| Name | s100 |  |
| NormalizedName | s100 |  |
| IsActive | bool |  |

Indexes: UNIQUE NormalizedName.

### DeliveryArea

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| CityId | int | City (City) |
| Name | s100 |  |
| NormalizedName | s100 |  |
| IsActive | bool |  |

Indexes: UNIQUE CityId,NormalizedName.

### CustomerAddress

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| UserId | s450 | ApplicationUser (User) |
| DeliveryAreaId | int | DeliveryArea (DeliveryArea) |
| Label | s100 |  |
| StreetAddress | s300 |  |
| Building | s30? |  |
| Entrance | s30? |  |
| Floor | s30? |  |
| Apartment | s30? |  |
| DeliveryInstructions | s1000? |  |
| IsDefault | bool |  |

Indexes: UNIQUE UserId WHERE [IsDefault] = 1.

### Restaurant

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| CityId | int | City (City) |
| Name | s150 |  |
| Slug | s180 |  |
| Description | s2000 |  |
| Address | s300 |  |
| PhoneNumber | s30 |  |
| ImagePath | s500? |  |
| ApprovalStatus | ApprovalStatus |  |
| IsActive | bool |  |
| IsAcceptingOrders | bool |  |
| MinimumOrderAmount | decimal |  |
| EstimatedPreparationMinutes | int |  |
| CreatedAtUtc | DateTime |  |
| RowVersion | byte[] |  |

Indexes: UNIQUE Slug.

CHECK rules:

- MinimumOrder: `[MinimumOrderAmount] >= 0`
- Preparation: `[EstimatedPreparationMinutes] > 0`
- ApprovalStatus: `[ApprovalStatus] BETWEEN 0 AND 2`

### RestaurantStaff

PK: RestaurantId, UserId.

| Field | Type | Relationship |
| --- | --- | --- |
| RestaurantId | int | Restaurant (Restaurant) |
| UserId | s450 | ApplicationUser (User) |
| StaffRole | StaffRole |  |
| IsActive | bool |  |
| CreatedAtUtc | DateTime |  |

CHECK rules:

- StaffRole: `[StaffRole] BETWEEN 0 AND 1`

### RestaurantWorkingPeriod

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| RestaurantId | int | Restaurant (Restaurant) |
| DayOfWeek | DayOfWeek |  |
| OpensAt | TimeOnly |  |
| ClosesAt | TimeOnly |  |
| ClosesNextDay | bool |  |

Indexes: RestaurantId,DayOfWeek.

CHECK rules:

- Period: `([ClosesNextDay] = 0 AND [ClosesAt] > [OpensAt]) OR ([ClosesNextDay] = 1 AND [ClosesAt] < [OpensAt])`
- DayOfWeek: `[DayOfWeek] BETWEEN 0 AND 6`

### RestaurantScheduleException

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| RestaurantId | int | Restaurant (Restaurant) |
| Date | DateOnly |  |
| IsClosed | bool |  |

Indexes: UNIQUE RestaurantId,Date.

### RestaurantScheduleExceptionPeriod

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| RestaurantScheduleExceptionId | int | RestaurantScheduleException (RestaurantScheduleException) |
| OpensAt | TimeOnly |  |
| ClosesAt | TimeOnly |  |
| ClosesNextDay | bool |  |

CHECK rules:

- Period: `([ClosesNextDay] = 0 AND [ClosesAt] > [OpensAt]) OR ([ClosesNextDay] = 1 AND [ClosesAt] < [OpensAt])`

### RestaurantDeliveryArea

PK: RestaurantId, DeliveryAreaId.

| Field | Type | Relationship |
| --- | --- | --- |
| RestaurantId | int | Restaurant (Restaurant) |
| DeliveryAreaId | int | DeliveryArea (DeliveryArea) |
| DeliveryFee | decimal |  |
| IsActive | bool |  |

CHECK rules:

- Fee: `[DeliveryFee] >= 0`

### CuisineType

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| Name | s100 |  |
| NormalizedName | s100 |  |
| IsActive | bool |  |

Indexes: UNIQUE NormalizedName.

### RestaurantCuisineType

PK: RestaurantId, CuisineTypeId.

| Field | Type | Relationship |
| --- | --- | --- |
| RestaurantId | int | Restaurant (Restaurant) |
| CuisineTypeId | int | CuisineType (CuisineType) |

### CourierProfile

PK: UserId.

| Field | Type | Relationship |
| --- | --- | --- |
| UserId | s450 | ApplicationUser (User) |
| ApprovalStatus | ApprovalStatus |  |
| VehicleType | VehicleType |  |
| IsAvailable | bool |  |
| CreatedAtUtc | DateTime |  |
| ApprovedAtUtc | DateTime? |  |
| RowVersion | byte[] |  |

CHECK rules:

- ApprovalStatus: `[ApprovalStatus] BETWEEN 0 AND 2`
- VehicleType: `[VehicleType] BETWEEN 0 AND 2`

### CourierDeliveryArea

PK: CourierId, DeliveryAreaId.

| Field | Type | Relationship |
| --- | --- | --- |
| CourierId | s450 | CourierProfile (Courier) |
| DeliveryAreaId | int | DeliveryArea (DeliveryArea) |

### RestaurantApprovalHistory

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| RestaurantId | int | Restaurant (Restaurant) |
| FromStatus | ApprovalStatus? |  |
| ToStatus | ApprovalStatus |  |
| ChangedByUserId | s450 | ApplicationUser (ChangedByUser) |
| ChangedAtUtc | DateTime |  |
| Reason | s1000 |  |

Indexes: RestaurantId,ChangedAtUtc.

CHECK rules:

- FromStatus: `[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 2`
- ToStatus: `[ToStatus] BETWEEN 0 AND 2`

### CourierApprovalHistory

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| CourierId | s450 | CourierProfile (Courier) |
| FromStatus | ApprovalStatus? |  |
| ToStatus | ApprovalStatus |  |
| ChangedByUserId | s450 | ApplicationUser (ChangedByUser) |
| ChangedAtUtc | DateTime |  |
| Reason | s1000 |  |

Indexes: CourierId,ChangedAtUtc.

CHECK rules:

- FromStatus: `[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 2`
- ToStatus: `[ToStatus] BETWEEN 0 AND 2`

### Menu

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| RestaurantId | int | Restaurant (Restaurant) |
| Name | s150 |  |
| Description | s1000? |  |
| IsActive | bool |  |
| DisplayOrder | int |  |

Indexes: RestaurantId,DisplayOrder.

### MenuCategory

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| MenuId | int | Menu (Menu) |
| Name | s150 |  |
| NormalizedName | s150 |  |
| IsActive | bool |  |
| DisplayOrder | int |  |

Indexes: UNIQUE MenuId,NormalizedName.

### Dish

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| MenuCategoryId | int | MenuCategory (MenuCategory) |
| Name | s150 |  |
| Description | s2000 |  |
| ImagePath | s500? |  |
| IsActive | bool |  |
| IsAvailable | bool |  |
| DisplayOrder | int |  |
| CreatedAtUtc | DateTime |  |
| RowVersion | byte[] |  |

Indexes: MenuCategoryId,DisplayOrder.

### DishVariant

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| DishId | int | Dish (Dish) |
| Name | s100 |  |
| NormalizedName | s100 |  |
| Price | decimal |  |
| PortionQuantity | decimal? |  |
| PortionUnit | PortionUnit? |  |
| IsActive | bool |  |
| IsAvailable | bool |  |
| DisplayOrder | int |  |

Indexes: UNIQUE DishId,NormalizedName.

CHECK rules:

- Price: `[Price] > 0`
- Portion: `([PortionQuantity] IS NULL AND [PortionUnit] IS NULL) OR ([PortionQuantity] IS NOT NULL AND [PortionUnit] IS NOT NULL AND [PortionQuantity] > 0)`
- PortionUnit: `[PortionUnit] IS NULL OR [PortionUnit] BETWEEN 0 AND 2`

### DishOptionGroup

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| DishId | int | Dish (Dish) |
| Name | s150 |  |
| MinSelections | int |  |
| MaxSelections | int |  |
| IsActive | bool |  |
| DisplayOrder | int |  |

CHECK rules:

- Selections: `[MinSelections] >= 0 AND [MinSelections] <= [MaxSelections] AND [MaxSelections] > 0`

### DishOption

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| DishOptionGroupId | int | DishOptionGroup (DishOptionGroup) |
| Name | s150 |  |
| AdditionalPrice | decimal |  |
| IsActive | bool |  |
| IsAvailable | bool |  |
| DisplayOrder | int |  |

CHECK rules:

- Price: `[AdditionalPrice] >= 0`

### Allergen

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| Code | s30 |  |
| Name | s150 |  |

Indexes: UNIQUE Code.

### DishAllergen

PK: DishId, AllergenId.

| Field | Type | Relationship |
| --- | --- | --- |
| DishId | int | Dish (Dish) |
| AllergenId | int | Allergen (Allergen) |

### DishOptionAllergen

PK: DishOptionId, AllergenId.

| Field | Type | Relationship |
| --- | --- | --- |
| DishOptionId | int | DishOption (DishOption) |
| AllergenId | int | Allergen (Allergen) |

### Cart

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| UserId | s450 | ApplicationUser (User) |
| RestaurantId | int? | Restaurant (Restaurant) |
| UpdatedAtUtc | DateTime |  |
| RowVersion | byte[] |  |

Indexes: UNIQUE UserId.

### CartItem

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| CartId | int | Cart (Cart) |
| DishVariantId | int | DishVariant (DishVariant) |
| Quantity | int |  |
| SpecialInstructions | s1000? |  |

CHECK rules:

- Quantity: `[Quantity] BETWEEN 1 AND 99`

### CartItemOption

PK: CartItemId, DishOptionId.

| Field | Type | Relationship |
| --- | --- | --- |
| CartItemId | int | CartItem (CartItem) |
| DishOptionId | int | DishOption (DishOption) |

### Order

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| OrderNumber | s40 |  |
| CustomerId | s450 | ApplicationUser (Customer) |
| RestaurantId | int | Restaurant (Restaurant) |
| Status | OrderStatus |  |
| Subtotal | decimal |  |
| DeliveryFee | decimal |  |
| TotalAmount | decimal |  |
| CurrencyCode | s3 |  |
| CustomerNote | s1000? |  |
| CreatedAtUtc | DateTime |  |
| EstimatedReadyAtUtc | DateTime? |  |
| CheckoutToken | Guid |  |
| CheckoutRequestHash | s64 |  |
| RestaurantNameSnapshot | s150 |  |
| PickupCitySnapshot | s100 |  |
| PickupAddressSnapshot | s300 |  |
| PickupPhoneSnapshot | s30 |  |
| RowVersion | byte[] |  |

Indexes: UNIQUE OrderNumber; UNIQUE CheckoutToken; CustomerId,CreatedAtUtc; RestaurantId,Status,CreatedAtUtc.

CHECK rules:

- Amounts: `[Subtotal] >= 0 AND [DeliveryFee] >= 0 AND [TotalAmount] = [Subtotal] + [DeliveryFee]`
- Currency: `LEN([CurrencyCode]) = 3 AND [CurrencyCode] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^A-Z]%'`
- Hash: `LEN([CheckoutRequestHash]) = 64 AND [CheckoutRequestHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-Fa-f]%'`
- Status: `[Status] BETWEEN 0 AND 8`

### OrderDeliveryAddress

PK: OrderId.

| Field | Type | Relationship |
| --- | --- | --- |
| OrderId | int | Order (Order) |
| DeliveryAreaId | int | DeliveryArea (DeliveryArea) |
| RecipientName | s200 |  |
| PhoneNumber | s30 |  |
| CityName | s100 |  |
| AreaName | s100 |  |
| StreetAddress | s300 |  |
| Building | s30? |  |
| Entrance | s30? |  |
| Floor | s30? |  |
| Apartment | s30? |  |
| DeliveryInstructions | s1000? |  |

### OrderItem

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| OrderId | int | Order (Order) |
| DishVariantId | int | DishVariant (DishVariant) |
| DishName | s150 |  |
| VariantName | s100 |  |
| BaseUnitPrice | decimal |  |
| OptionsUnitPrice | decimal |  |
| Quantity | int |  |
| LineTotal | decimal |  |
| SpecialInstructions | s1000? |  |

CHECK rules:

- Amounts: `[BaseUnitPrice] > 0 AND [OptionsUnitPrice] >= 0 AND [LineTotal] = ([BaseUnitPrice] + [OptionsUnitPrice]) * [Quantity]`
- Quantity: `[Quantity] BETWEEN 1 AND 99`

### OrderItemOption

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| OrderItemId | int | OrderItem (OrderItem) |
| DishOptionId | int | DishOption (DishOption) |
| NameSnapshot | s150 |  |
| AdditionalPrice | decimal |  |

Indexes: UNIQUE OrderItemId,DishOptionId.

CHECK rules:

- Price: `[AdditionalPrice] >= 0`

### OrderStatusHistory

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| OrderId | int | Order (Order) |
| FromStatus | OrderStatus? |  |
| ToStatus | OrderStatus |  |
| ChangedByUserId | s450? | ApplicationUser (ChangedByUser) |
| ChangedAtUtc | DateTime |  |
| Reason | s1000 |  |

Indexes: OrderId,ChangedAtUtc.

CHECK rules:

- FromStatus: `[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 8`
- ToStatus: `[ToStatus] BETWEEN 0 AND 8`

### Payment

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| OrderId | int | Order (Order) |
| Method | PaymentMethod |  |
| Status | PaymentStatus |  |
| Amount | decimal |  |
| CurrencyCode | s3 |  |
| CollectedAtUtc | DateTime? |  |
| CollectedByUserId | s450? | ApplicationUser (CollectedByUser) |
| RowVersion | byte[] |  |

Indexes: UNIQUE OrderId.

CHECK rules:

- Amount: `[Amount] >= 0`
- Currency: `LEN([CurrencyCode]) = 3 AND [CurrencyCode] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^A-Z]%'`
- Method: `[Method] BETWEEN 0 AND 0`
- Status: `[Status] BETWEEN 0 AND 3`

### Delivery

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| OrderId | int | Order (Order) |
| CourierId | s450? | CourierProfile (Courier) |
| DeliveryAreaId | int | DeliveryArea (DeliveryArea) |
| Status | DeliveryStatus |  |
| CreatedAtUtc | DateTime |  |
| AssignedAtUtc | DateTime? |  |
| PickedUpAtUtc | DateTime? |  |
| DeliveredAtUtc | DateTime? |  |
| RowVersion | byte[] |  |

Indexes: UNIQUE OrderId; UNIQUE CourierId WHERE [Status] IN (1, 2).

CHECK rules:

- Courier: `([Status] = 0 AND [CourierId] IS NULL) OR ([Status] IN (1, 2, 3, 4) AND [CourierId] IS NOT NULL) OR [Status] = 5`
- Status: `[Status] BETWEEN 0 AND 5`

### DeliveryAssignmentHistory

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| DeliveryId | int | Delivery (Delivery) |
| CourierId | s450 | CourierProfile (Courier) |
| AssignedAtUtc | DateTime |  |
| ReleasedAtUtc | DateTime? |  |
| ReleaseReason | s1000? |  |

Indexes: UNIQUE DeliveryId WHERE [ReleasedAtUtc] IS NULL.

CHECK rules:

- Release: `[ReleasedAtUtc] IS NULL OR [ReleasedAtUtc] >= [AssignedAtUtc]`

### DeliveryStatusHistory

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| DeliveryId | int | Delivery (Delivery) |
| FromStatus | DeliveryStatus? |  |
| ToStatus | DeliveryStatus |  |
| ChangedByUserId | s450? | ApplicationUser (ChangedByUser) |
| ChangedAtUtc | DateTime |  |
| Reason | s1000 |  |

Indexes: DeliveryId,ChangedAtUtc.

CHECK rules:

- FromStatus: `[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 5`
- ToStatus: `[ToStatus] BETWEEN 0 AND 5`

### Review

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| OrderId | int | Order (Order) |
| RestaurantRating | int |  |
| DeliveryRating | int? |  |
| Comment | s2000? |  |
| CreatedAtUtc | DateTime |  |
| UpdatedAtUtc | DateTime? |  |
| ModerationStatus | ModerationStatus |  |
| RowVersion | byte[] |  |

Indexes: UNIQUE OrderId.

CHECK rules:

- Ratings: `[RestaurantRating] BETWEEN 1 AND 5 AND ([DeliveryRating] IS NULL OR [DeliveryRating] BETWEEN 1 AND 5)`
- ModerationStatus: `[ModerationStatus] BETWEEN 0 AND 1`

### ReviewReply

PK: ReviewId.

| Field | Type | Relationship |
| --- | --- | --- |
| ReviewId | int | Review (Review) |
| AuthorUserId | s450 | ApplicationUser (AuthorUser) |
| Text | s2000 |  |
| CreatedAtUtc | DateTime |  |
| UpdatedAtUtc | DateTime? |  |
| ModerationStatus | ModerationStatus |  |

CHECK rules:

- ModerationStatus: `[ModerationStatus] BETWEEN 0 AND 1`

### SupportTicket

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| CreatedByUserId | s450 | ApplicationUser (CreatedByUser) |
| OrderId | int? | Order (Order) |
| Category | SupportCategory |  |
| Subject | s200 |  |
| Status | SupportStatus |  |
| AssignedAdminId | s450? | ApplicationUser (AssignedAdmin) |
| CreatedAtUtc | DateTime |  |
| UpdatedAtUtc | DateTime |  |
| RowVersion | byte[] |  |

Indexes: CreatedByUserId,CreatedAtUtc; Status,UpdatedAtUtc.

CHECK rules:

- Category: `[Category] BETWEEN 0 AND 3`
- Status: `[Status] BETWEEN 0 AND 3`

### SupportTicketMessage

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| SupportTicketId | int | SupportTicket (SupportTicket) |
| AuthorUserId | s450 | ApplicationUser (AuthorUser) |
| Text | s4000 |  |
| CreatedAtUtc | DateTime |  |

Indexes: SupportTicketId,CreatedAtUtc.

### Notification

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| RecipientUserId | s450 | ApplicationUser (RecipientUser) |
| Type | NotificationType |  |
| Title | s200 |  |
| Message | s2000 |  |
| OrderId | int? | Order (Order) |
| SupportTicketId | int? | SupportTicket (SupportTicket) |
| CreatedAtUtc | DateTime |  |
| ReadAtUtc | DateTime? |  |

Indexes: RecipientUserId,CreatedAtUtc; RecipientUserId,CreatedAtUtc WHERE [ReadAtUtc] IS NULL.

CHECK rules:

- Type: `[Type] BETWEEN 0 AND 4`

### AuditLog

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| ActorUserId | s450? | ApplicationUser (ActorUser) |
| Action | s100 |  |
| EntityType | s100 |  |
| EntityId | s450 |  |
| CreatedAtUtc | DateTime |  |
| Reason | s1000? |  |
| CorrelationId | s100? |  |

Indexes: EntityType,EntityId,CreatedAtUtc; ActorUserId,CreatedAtUtc.

## Rules of the broad model and limits of DB guarantees

The following points describe the old broad model and rules that the schema itself
does not enforce. They are not a current task list for the initial working version.
Staff, variants/options, minimum order, reviews/support/notifications, and other
deferred areas are not implemented under this section; the new specification takes precedence.

- The global Restaurant role does not grant access to all restaurants: active
  RestaurantStaff membership with an appropriate StaffRole is required. Profile ownership
  and activity are checked similarly. Rejected means approval was refused,
  not blocking an already approved participant.
- RestaurantDeliveryArea must be in the same city as Restaurant. The address city
  is derived from DeliveryArea; CustomerAddress has no duplicate CityId.
- ScheduleException replaces the weekly schedule for the date; a closed day has no
  intervals, and periods do not overlap. CHECK verifies only a positive
  interval under 24 hours, including overnight.
- A published dish has at least one active variant; without sizes,
  “Стандартен” is used. The number of available options must allow min/max selections.
  An option is selected once per portion; its price is the same for all variants.
- The cart is for one restaurant; an empty one may have no RestaurantId. Changing it
  requires confirmation. Different configurations are separate line items; the cart
  does not retain authoritative prices or reserve availability. Variant/option ownership
  and selection validity are checked by the service, not a cross-table CHECK.
- Checkout is transactional: it recalculates availability, option prices, cross-table
  totals, minimum amount, area/schedule/approval, and snapshots. A token with a different
  request hash is rejected; a unique token alone does not implement idempotent checkout.
  Snapshots are not synchronized from the catalog; no FK to CustomerAddress.
- Order: New → Accepted/Rejected by the restaurant; New → Cancelled by the customer;
  Accepted → Preparing → Ready by the restaurant; Ready → Completed only on successful
  delivery. Problem after pickup → RequiresResolution. Administrative
  resolution → Failed or Completed only with consistent delivery and payment.
  Enum/CHECK do not enforce these transitions or check who performs them.
- Delivery is created on order acceptance in a future transaction. Only an active,
  approved, free courier in the area is assigned. On concurrent acceptance, Delivery,
  assignment, and status histories are saved atomically. Pickup only at Order.Ready.
  Release before pickup → AwaitingCourier and CourierId=NULL, with closed
  assignment history. After pickup, a problem requires an administrator. Successful
  completion updates Delivery, Order, Payment, and histories in one transaction.
  Unique indexes are a protective mechanism, not implementation of the entire process.
- Payment is one record per order, CashOnDelivery. Amount and currency must
  match Order; collected money is not administratively erased. DeliveryFee
  is not a courier salary. Online payments/financial settlement are deferred.
- Review is created only by the owner of a Completed order. Author and restaurant
  are derived from Order; one official reply with verified staff permission.
- Support is accessible to the submitter and administrators; the order link and AssignedAdmin
  require service authorization. No attachments. Notification is in-site only.
- AuditLog and histories are added by future operations. No DB mechanism
  automatically populates them or prohibits every direct SQL edit. Passwords,
  tokens, or sensitive payloads are not recorded. CorrelationId is optional text.

## Seeding and verification

DatabaseSeeder is explicit, additive, and transactional (Serializable). It does not apply migrations.
Reference mode creates 4 roles, fictitious Демоград with 3 areas, 3 cuisines, and 14 allergens
with stable codes. Demo mode is permitted by Web only in Development/Testing and
only with Seed:DemoPassword. Without a password, only the reference part is executed.
Demo accounts have reserved IDs dishdrop-demo-* and example.com emails;
a conflict with another account is refused; existing passwords are not changed.
For an occupied demo slug, all matches are checked before demo changes.
The expected city, active Owner membership of the reserved
demo owner ID, expected Identity normalized email/user name, and initial
seed approval history from the reserved demo admin ID are all required. Another active Owner also
causes refusal. Slug, name, city, or demo membership alone are not
sufficient proof. With incomplete provenance, the operation throws a clear
exception; the outer Serializable transaction rolls back reference records as well.
Other owners' restaurants are not appropriated and content is not overwritten.
The check uses existing FK/history without new columns or a migration,
and accepts valid demo records from the previous seeder version.
There are customer, restaurant owner, employee, courier, and admin, two restaurants,
staff, schedule, covered area/fees, courier profile/area, menus, categories,
variants, options, and allergens. No demo orders. An existing demo catalog is not
overwritten; repeated seeding is not a tool for repairing manually changed data.

Tests use new DishDropTests_<guid> databases and delete only those
they created themselves. On Windows, LocalDB is used by default; another SQL Server is
configured with DISHDROP_TEST_SQL. The initial database in the connection string is replaced with master
and the new unique name. CREATE/DROP DATABASE permissions are needed on the test server.
If SQL Server is missing, tests fail explicitly rather than being skipped.
No EF InMemory substitute. Category=Database isolates DB tests; CI has a separate
job with a SQL Server 2022 container and a generated masked password.

SQL Server LocalDB 15.0.4382.1 was checked locally: migrations from an empty database,
legacy upgrade/duplicate diagnostics, uniqueness/PK/FK/checks, snapshots/restrict,
active courier/open assignment indexes, rowversion, repeat seeding, SQL script x2,
registration, and Identity pages. Detailed final counts are in README.
Docker daemon was unavailable, and the GitHub runner was not run locally.
Schema tests do not replace future service/authorization/workflow tests.

Official references for the EF capabilities used:
[indexes](https://learn.microsoft.com/en-us/ef/core/modeling/indexes),
[migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/managing),
[Visual Studio PMC](https://learn.microsoft.com/en-us/ef/core/cli/powershell).

## Verification of the organizational refactoring

Initial state: commit b5a455b, branch feature/database-foundation.
Before and after replacing Configuration classes, the design-time
relational model was exported without DB connection: 49 tables, 326 columns, and 44 CHECK constraints.
The deterministic comparison includes names/schema, types/nullability, defaults and
computed SQL, collation, PK/unique/FK with columns and delete behavior, indexes with filters,
clustered/include/direction settings, CHECK SQL, precision/scale/max lengths,
value generation/save behavior, converters, and concurrency/shadow properties.

Before/after exports are byte-for-byte identical, SHA-256:
556D060629C4631A726836BE6C7953A7A9D78C6B8DC29402E13890269475C987.
Generated CREATE SQL is also byte-for-byte identical, SHA-256:
7DB3B5973B8CC22A3DAE3D26B8729A44FBC70A54AEAD568E92ABACEB1E87D9F2.

EF has-pending-model-changes confirms a match with the preserved snapshot.
Existing migrations, snapshot, and supplied SQL script were not edited.
No new migration and no change to the application database or user-secrets.
SQL Server tests use only newly created disposable test databases.

## Traditional style and inverse navigation properties

Refactoring from commit 62aaf7f: block-scoped namespaces, traditional DbContext
constructor, DbSet get/set, attributes, and using static for DataConstants groups.
Fluent API is directly in OnModelCreating, with separate chained operations and
descriptive lambda names. Required string initializers are null!; SQL defaults,
nullable fields, EUR, and other existing initializers were not changed.

67 inverse domain navigation properties and 4 collections for existing
Identity relationships to ApplicationUser (UserClaims/UserLogins/UserTokens/UserRoles) were added.
Total: 68 initialized ICollection<T> and 3 nullable one-to-one references:
ApplicationUser.CourierProfile, Order.DeliveryAddress, and Review.Reply.
For multiple FK to a user, names are separate, for example
CreatedSupportTickets/AssignedSupportTickets and OrderStatusChanges/DeliveryStatusChanges.
Restaurant.Menus, Menu.Categories, Dish.Variants/OptionGroups, Cart.Items, and
other inverse relationships use existing FK and explicit join entities.

EF cardinality is preserved, including WithMany on Cart.User, Payment.Order,
Delivery.Order, and Review.Order, where SQL unique indexes restrict the count.
Therefore, their inverse properties are collections (Carts/Payments/Deliveries/Reviews).
Domain NO ACTION and standard Identity CASCADE are unchanged.

Before/after: the relational export is again byte-for-byte identical, SHA-256
556D060629C4631A726836BE6C7953A7A9D78C6B8DC29402E13890269475C987.
CREATE SQL export: SHA-256
7DB3B5973B8CC22A3DAE3D26B8729A44FBC70A54AEAD568E92ABACEB1E87D9F2.
49 model tables, 326 columns, 73 FK, and 44 CHECK constraints are preserved.
Navigation metadata is expanded; the relational schema is unchanged.
NavigationMappingTests checks correct inverse/FK pairs, different
user relationships, collection initialization, and Identity delete behavior,
without opening a DB connection.

## PR #2: seeder safety and precise negative checks

DemoSeedingSafetyTests adds eight SQL Server regression cases for both demo slugs,
matching/different city, incomplete provenance, another active Owner, and valid
repeat seeding after editing display fields. On refusal, hashes are compared
for all persisted rows in the 49 model tables, including rowversion:
other owners' records/relationships remain unchanged, and there is no partially saved seed data.

All 22 scenarios in DatabaseSchemaTests.SqlServer_RejectsInvalidData check
a specific SQL error number (547 for CHECK/FK, 2601 for unique index, 2627 for PK)
and the exact constraint/index name in the message. Names are checked against
AddInitialBusinessSchema and also against the actual EF design-time mapping.
An unknown scenario is refused explicitly. The test no longer accepts an arbitrary SqlException
as proof that the target constraint works.

Local verification: Release build with 0 warnings/errors; 48 successful integration
tests (42 SQL Server, 6 without a database), 0 skipped; no pending model changes.
Tests use only disposable databases through the existing SqlTestDatabase mechanism.
The application database, user-secrets, migrations, and snapshot were not changed.
