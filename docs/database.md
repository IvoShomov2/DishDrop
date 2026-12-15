# DishDrop database

> **Implemented repository model through PR #14: 21 business + 7 Identity tables.** The 12 migrations and snapshot describe the code schema, not the current contents or applied history of an individual local database. No application database is inspected in this documentation update. Earlier inventory and disposable-test results remain historical evidence only.

## Status and general decisions

The model follows [project-specification.md](project-specification.md), [database-target-model.md](database-target-model.md) and [database-change-plan.md](database-change-plan.md). The code model contains **28 application tables, 206 columns and 31 CHECKs**. `__EFMigrationsHistory` is additional. Unrelated `sysdiagrams` is neither mapped nor removed.

Web/Core/Data dependencies and the traditional style remain. Entities use attributes and DataConstants; relationships, defaults, indexes and CHECKs are in OnModelCreating after base.OnModelCreating. The schema itself does not implement workflows. Account, restaurant application/approval, owner/menu management and public catalog slices now exist in Web/Core; cart, order, payment and delivery workflows remain separate work.

Money is decimal(18,2); Identity keys remain nvarchar(450). DayOfWeek is Sunday=0 through Saturday=6; working times are local Europe/Sofia. UTC timestamps use datetime2. Domain enum values are stored as int. No geography is inferred from free text or coverage.

Restaurant has one required unique owner, a required physical DeliveryAreaId and a common DeliveryFee. Category belongs directly to Restaurant; Dish has one Price and PortionText; CartItem/OrderItem point directly to Dish. One working interval is permitted per restaurant/day. Live-price bounds are not applied to historical UnitPrice or other snapshots.

## Deletion and concurrency

All domain FKs use NO ACTION; standard internal Identity cascades are retained. Restaurant, CourierProfile, Dish, Cart, Order, Payment and Delivery keep generated rowversion concurrency tokens. Snapshot strings retain their historical widths. SQL amount/quantity/currency/hash constraints, checkout uniqueness, unique active courier (Status IN (1,2)) and unique open assignment (ReleasedAtUtc IS NULL) remain.

Only new authenticated operations, implemented separately in future services, can enforce actor eligibility, self-delivery exclusion and workflow transitions. The schema does not grant Admin delivered permissions or resolve the unaccepted New-order suspension/blocking case.

## Identity and migrations

All seven Identity tables, keys, password hashes, stamps, roles, claims, logins and tokens remain. FirstName/LastName storage is now nvarchar(50); historical empty-string defaults remain. Existing names over 50 characters stop contract with error 51022 instead of being truncated. New-input minimum lengths do not invalidate historical unknown names.

The explicitly approved account initialization updates **only NULL IsBlockPending to false**; existing true/false values and IsActive remain unchanged. New accounts default IsBlockPending=false; new courier profiles default IsActive=true. No account-state service, role reassignment, session invalidation or confirmation change is implemented. The optional block-state CHECK was not added because it could reject preserved legacy states. Stage 2 authentication sets RequireConfirmedAccount=false and keeps RequireUniqueEmail=true. Public registration atomically grants only Customer; existing account roles and confirmation values are not changed.

The preserved migration sequence is followed by:

- `00000000000000_CreateIdentitySchema`
- `20261114175432_AddInitialBusinessSchema`
- `20261205125517_ExpandRestaurantOwner`
- `20261205131444_ExpandRestaurantDeliveryFee`
- `20261205134418_ExpandCategoryRestaurant`
- `20261205134824_ExpandDishPriceAndPortion`
- `20261205134933_ExpandRestaurantPhysicalArea`
- `20261205135036_ExpandItemDishLinks`
- `20261205135124_ExpandAccountAndCourierState`
- `20261205135240_ExpandAssignmentActors`
- `20261205145924_AppendInDeliveryStatus`
- `20261205150248_SimplifyDatabaseContract`

AppendInDeliveryStatus appends InDelivery=9. New=0, Accepted=1, Preparing=2, Ready=3, Completed=4, Rejected=5, Cancelled=6, RequiresResolution=7 and Failed=8 retain their numbers and histories. Delivery and Payment enums are unchanged. No legacy status is reinterpreted as success. Enum Down refuses records/history using 9 (51019).

SimplifyDatabaseContract is deliberately limited to **empty business tables**. Before any destructive operation it checks all 42 legacy business tables under transaction-held table locks. Any records stop migration with error 51020 naming the table and requiring an approved mapping/retention strategy. It does not choose owners, variants, fees, areas, actors, retention or archival rules. This preserves even apparently demo or deferred data. No backup is created or required by this task, as explicitly requested.

Automatic contract Down always refuses with 51021: recreating legacy definitions cannot recover removed contents, and reversal must not discard new-format data. A separately reviewed data-preserving reverse migration is required. This is not a tested recovery claim.

The [new versioned idempotent SQL script](sql/20261205-database-simplification.sql) supports fresh creation and upgrades from the original two-migration or merged TD1–TD3 baseline. It includes the same guards and transaction semantics. [The historical starting script](sql/initial-business-schema.sql) and all ten pre-existing migrations/designers remain unchanged. No script is permission to apply migrations to the application database.

## Table catalog

The following definitions are generated from the current EF relational model. No SQL default means callers must supply required business values. PK identity generation, SQL defaults and nullable flags are distinct.

### AspNetRoleClaims

Keys: `PK_AspNetRoleClaims` (Id).

Foreign keys:

- `FK_AspNetRoleClaims_AspNetRoles_RoleId`: (RoleId) → AspNetRoles (Id); CASCADE.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `ClaimType` | `nvarchar(max)` | Yes |  |
| `ClaimValue` | `nvarchar(max)` | Yes |  |
| `Id` | `int` | No | PK; IDENTITY |
| `RoleId` | `nvarchar(450)` | No | FK → AspNetRoles.Id |

Indexes:

- `IX_AspNetRoleClaims_RoleId`: (RoleId).

### AspNetRoles

Keys: `PK_AspNetRoles` (Id).

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `ConcurrencyStamp` | `nvarchar(max)` | Yes | concurrency token |
| `Id` | `nvarchar(450)` | No | PK |
| `Name` | `nvarchar(256)` | Yes |  |
| `NormalizedName` | `nvarchar(256)` | Yes |  |

Indexes:

- `RoleNameIndex`: UNIQUE (NormalizedName) WHERE `[NormalizedName] IS NOT NULL`.

### AspNetUserClaims

Keys: `PK_AspNetUserClaims` (Id).

Foreign keys:

- `FK_AspNetUserClaims_AspNetUsers_UserId`: (UserId) → AspNetUsers (Id); CASCADE.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `ClaimType` | `nvarchar(max)` | Yes |  |
| `ClaimValue` | `nvarchar(max)` | Yes |  |
| `Id` | `int` | No | PK; IDENTITY |
| `UserId` | `nvarchar(450)` | No | FK → AspNetUsers.Id |

Indexes:

- `IX_AspNetUserClaims_UserId`: (UserId).

### AspNetUserLogins

Keys: `PK_AspNetUserLogins` (LoginProvider, ProviderKey).

Foreign keys:

- `FK_AspNetUserLogins_AspNetUsers_UserId`: (UserId) → AspNetUsers (Id); CASCADE.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `LoginProvider` | `nvarchar(128)` | No | PK |
| `ProviderDisplayName` | `nvarchar(max)` | Yes |  |
| `ProviderKey` | `nvarchar(128)` | No | PK |
| `UserId` | `nvarchar(450)` | No | FK → AspNetUsers.Id |

Indexes:

- `IX_AspNetUserLogins_UserId`: (UserId).

### AspNetUserRoles

Keys: `PK_AspNetUserRoles` (UserId, RoleId).

Foreign keys:

- `FK_AspNetUserRoles_AspNetRoles_RoleId`: (RoleId) → AspNetRoles (Id); CASCADE.
- `FK_AspNetUserRoles_AspNetUsers_UserId`: (UserId) → AspNetUsers (Id); CASCADE.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `RoleId` | `nvarchar(450)` | No | PK; FK → AspNetRoles.Id |
| `UserId` | `nvarchar(450)` | No | PK; FK → AspNetUsers.Id |

Indexes:

- `IX_AspNetUserRoles_RoleId`: (RoleId).

### AspNetUserTokens

Keys: `PK_AspNetUserTokens` (UserId, LoginProvider, Name).

Foreign keys:

- `FK_AspNetUserTokens_AspNetUsers_UserId`: (UserId) → AspNetUsers (Id); CASCADE.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `LoginProvider` | `nvarchar(128)` | No | PK |
| `Name` | `nvarchar(128)` | No | PK |
| `UserId` | `nvarchar(450)` | No | PK; FK → AspNetUsers.Id |
| `Value` | `nvarchar(max)` | Yes |  |

### AspNetUsers

Keys: `PK_AspNetUsers` (Id).

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `AccessFailedCount` | `int` | No |  |
| `ConcurrencyStamp` | `nvarchar(max)` | Yes | concurrency token |
| `CreatedAtUtc` | `datetime2` | No | default `SYSUTCDATETIME()` |
| `Email` | `nvarchar(256)` | Yes |  |
| `EmailConfirmed` | `bit` | No |  |
| `FirstName` | `nvarchar(50)` | No | default empty string |
| `Id` | `nvarchar(450)` | No | PK |
| `IsActive` | `bit` | No | default true |
| `IsBlockPending` | `bit` | No | default false |
| `LastName` | `nvarchar(50)` | No | default empty string |
| `LockoutEnabled` | `bit` | No |  |
| `LockoutEnd` | `datetimeoffset` | Yes |  |
| `NormalizedEmail` | `nvarchar(256)` | Yes |  |
| `NormalizedUserName` | `nvarchar(256)` | Yes |  |
| `PasswordHash` | `nvarchar(max)` | Yes |  |
| `PhoneNumber` | `nvarchar(max)` | Yes |  |
| `PhoneNumberConfirmed` | `bit` | No |  |
| `SecurityStamp` | `nvarchar(max)` | Yes |  |
| `TwoFactorEnabled` | `bit` | No |  |
| `UserName` | `nvarchar(256)` | Yes |  |

Indexes:

- `EmailIndex`: UNIQUE (NormalizedEmail) WHERE `[NormalizedEmail] IS NOT NULL AND [NormalizedEmail] <> N''`.
- `UserNameIndex`: UNIQUE (NormalizedUserName) WHERE `[NormalizedUserName] IS NOT NULL`.

### Cart

Keys: `PK_Cart` (Id).

Foreign keys:

- `FK_Cart_AspNetUsers_UserId`: (UserId) → AspNetUsers (Id); NO ACTION.
- `FK_Cart_Restaurant_RestaurantId`: (RestaurantId) → Restaurant (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `Id` | `int` | No | PK; IDENTITY |
| `RestaurantId` | `int` | Yes | FK → Restaurant.Id |
| `RowVersion` | `rowversion` | No | concurrency token |
| `UpdatedAtUtc` | `datetime2` | No |  |
| `UserId` | `nvarchar(450)` | No | FK → AspNetUsers.Id |

Indexes:

- `IX_Cart_RestaurantId`: (RestaurantId).
- `IX_Cart_UserId`: UNIQUE (UserId).

### CartItem

Keys: `PK_CartItem` (Id).

Foreign keys:

- `FK_CartItem_Cart_CartId`: (CartId) → Cart (Id); NO ACTION.
- `FK_CartItem_Dish_DishId`: (DishId) → Dish (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `CartId` | `int` | No | FK → Cart.Id |
| `DishId` | `int` | No | FK → Dish.Id |
| `Id` | `int` | No | PK; IDENTITY |
| `Quantity` | `int` | No |  |

Indexes:

- `IX_CartItem_CartId`: (CartId).
- `IX_CartItem_DishId`: (DishId).

CHECKs:

- `CK_CartItem_Quantity`: `[Quantity] BETWEEN 1 AND 99`.

### CourierApprovalHistory

Keys: `PK_CourierApprovalHistory` (Id).

Foreign keys:

- `FK_CourierApprovalHistory_AspNetUsers_ChangedByUserId`: (ChangedByUserId) → AspNetUsers (Id); NO ACTION.
- `FK_CourierApprovalHistory_CourierProfile_CourierId`: (CourierId) → CourierProfile (UserId); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `ChangedAtUtc` | `datetime2` | No |  |
| `ChangedByUserId` | `nvarchar(450)` | No | FK → AspNetUsers.Id |
| `CourierId` | `nvarchar(450)` | No | FK → CourierProfile.UserId |
| `FromStatus` | `int` | Yes |  |
| `Id` | `int` | No | PK; IDENTITY |
| `Reason` | `nvarchar(1000)` | No |  |
| `ToStatus` | `int` | No |  |

Indexes:

- `IX_CourierApprovalHistory_ChangedByUserId`: (ChangedByUserId).
- `IX_CourierApprovalHistory_CourierId_ChangedAtUtc`: (CourierId, ChangedAtUtc).

CHECKs:

- `CK_CourierApprovalHistory_FromStatus`: `[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 2`.
- `CK_CourierApprovalHistory_ToStatus`: `[ToStatus] BETWEEN 0 AND 2`.

### CourierDeliveryArea

Keys: `PK_CourierDeliveryArea` (CourierId, DeliveryAreaId) NONCLUSTERED.

Foreign keys:

- `FK_CourierDeliveryArea_CourierProfile_CourierId`: (CourierId) → CourierProfile (UserId); NO ACTION.
- `FK_CourierDeliveryArea_DeliveryArea_DeliveryAreaId`: (DeliveryAreaId) → DeliveryArea (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `CourierId` | `nvarchar(450)` | No | PK; FK → CourierProfile.UserId |
| `DeliveryAreaId` | `int` | No | PK; FK → DeliveryArea.Id |

Indexes:

- `IX_CourierDeliveryArea_DeliveryAreaId`: (DeliveryAreaId).

### CourierProfile

Keys: `PK_CourierProfile` (UserId).

Foreign keys:

- `FK_CourierProfile_AspNetUsers_UserId`: (UserId) → AspNetUsers (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `ApprovalStatus` | `int` | No |  |
| `ApprovedAtUtc` | `datetime2` | Yes |  |
| `CreatedAtUtc` | `datetime2` | No |  |
| `IsActive` | `bit` | No | default true |
| `IsAvailable` | `bit` | No |  |
| `RowVersion` | `rowversion` | No | concurrency token |
| `UserId` | `nvarchar(450)` | No | PK; FK → AspNetUsers.Id |
| `VehicleType` | `int` | No |  |

CHECKs:

- `CK_CourierProfile_ApprovalStatus`: `[ApprovalStatus] BETWEEN 0 AND 2`.
- `CK_CourierProfile_VehicleType`: `[VehicleType] BETWEEN 0 AND 2`.

### CustomerAddress

Keys: `PK_CustomerAddress` (Id).

Foreign keys:

- `FK_CustomerAddress_AspNetUsers_UserId`: (UserId) → AspNetUsers (Id); NO ACTION.
- `FK_CustomerAddress_DeliveryArea_DeliveryAreaId`: (DeliveryAreaId) → DeliveryArea (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `Apartment` | `nvarchar(20)` | Yes |  |
| `DeliveryAreaId` | `int` | No | FK → DeliveryArea.Id |
| `DeliveryInstructions` | `nvarchar(500)` | Yes |  |
| `Entrance` | `nvarchar(20)` | Yes |  |
| `Floor` | `nvarchar(20)` | Yes |  |
| `Id` | `int` | No | PK; IDENTITY |
| `StreetAddress` | `nvarchar(200)` | No |  |
| `UserId` | `nvarchar(450)` | No | FK → AspNetUsers.Id |

Indexes:

- `IX_CustomerAddress_DeliveryAreaId`: (DeliveryAreaId).
- `IX_CustomerAddress_UserId`: (UserId).

### Delivery

Keys: `PK_Delivery` (Id).

Foreign keys:

- `FK_Delivery_CourierProfile_CourierId`: (CourierId) → CourierProfile (UserId); NO ACTION.
- `FK_Delivery_DeliveryArea_DeliveryAreaId`: (DeliveryAreaId) → DeliveryArea (Id); NO ACTION.
- `FK_Delivery_Order_OrderId`: (OrderId) → Order (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `AssignedAtUtc` | `datetime2` | Yes |  |
| `CourierId` | `nvarchar(450)` | Yes | FK → CourierProfile.UserId |
| `CreatedAtUtc` | `datetime2` | No |  |
| `DeliveredAtUtc` | `datetime2` | Yes |  |
| `DeliveryAreaId` | `int` | No | FK → DeliveryArea.Id |
| `Id` | `int` | No | PK; IDENTITY |
| `OrderId` | `int` | No | FK → Order.Id |
| `PickedUpAtUtc` | `datetime2` | Yes |  |
| `RowVersion` | `rowversion` | No | concurrency token |
| `Status` | `int` | No |  |

Indexes:

- `IX_Delivery_CourierId`: UNIQUE (CourierId) WHERE `[Status] IN (1, 2)`.
- `IX_Delivery_DeliveryAreaId`: (DeliveryAreaId).
- `IX_Delivery_OrderId`: UNIQUE (OrderId).

CHECKs:

- `CK_Delivery_Courier`: `([Status] = 0 AND [CourierId] IS NULL) OR ([Status] IN (1, 2, 3, 4) AND [CourierId] IS NOT NULL) OR [Status] = 5`.
- `CK_Delivery_Status`: `[Status] BETWEEN 0 AND 5`.

### DeliveryArea

Keys: `PK_DeliveryArea` (Id).

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `Id` | `int` | No | PK; IDENTITY |
| `IsActive` | `bit` | No |  |
| `Name` | `nvarchar(100)` | No |  |
| `NormalizedName` | `nvarchar(100)` | No |  |

Indexes:

- `IX_DeliveryArea_NormalizedName`: UNIQUE (NormalizedName).

### DeliveryAssignmentHistory

Keys: `PK_DeliveryAssignmentHistory` (Id).

Foreign keys:

- `FK_DeliveryAssignmentHistory_AspNetUsers_AssignedByUserId`: (AssignedByUserId) → AspNetUsers (Id); NO ACTION.
- `FK_DeliveryAssignmentHistory_AspNetUsers_ReleasedByUserId`: (ReleasedByUserId) → AspNetUsers (Id); NO ACTION.
- `FK_DeliveryAssignmentHistory_CourierProfile_CourierId`: (CourierId) → CourierProfile (UserId); NO ACTION.
- `FK_DeliveryAssignmentHistory_Delivery_DeliveryId`: (DeliveryId) → Delivery (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `AssignedAtUtc` | `datetime2` | No |  |
| `AssignedByUserId` | `nvarchar(450)` | Yes | FK → AspNetUsers.Id |
| `CourierId` | `nvarchar(450)` | No | FK → CourierProfile.UserId |
| `DeliveryId` | `int` | No | FK → Delivery.Id |
| `Id` | `int` | No | PK; IDENTITY |
| `ReleaseReason` | `nvarchar(1000)` | Yes |  |
| `ReleasedAtUtc` | `datetime2` | Yes |  |
| `ReleasedByUserId` | `nvarchar(450)` | Yes | FK → AspNetUsers.Id |

Indexes:

- `IX_DeliveryAssignmentHistory_AssignedByUserId`: (AssignedByUserId); NONCLUSTERED.
- `IX_DeliveryAssignmentHistory_CourierId`: (CourierId).
- `IX_DeliveryAssignmentHistory_DeliveryId`: UNIQUE (DeliveryId) WHERE `[ReleasedAtUtc] IS NULL`.
- `IX_DeliveryAssignmentHistory_ReleasedByUserId`: (ReleasedByUserId); NONCLUSTERED.

CHECKs:

- `CK_DeliveryAssignmentHistory_Release`: `[ReleasedAtUtc] IS NULL OR [ReleasedAtUtc] >= [AssignedAtUtc]`.
- `CK_DeliveryAssignmentHistory_ReleaseActor`: `[ReleasedByUserId] IS NULL OR [ReleasedAtUtc] IS NOT NULL`.

### DeliveryStatusHistory

Keys: `PK_DeliveryStatusHistory` (Id).

Foreign keys:

- `FK_DeliveryStatusHistory_AspNetUsers_ChangedByUserId`: (ChangedByUserId) → AspNetUsers (Id); NO ACTION.
- `FK_DeliveryStatusHistory_Delivery_DeliveryId`: (DeliveryId) → Delivery (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `ChangedAtUtc` | `datetime2` | No |  |
| `ChangedByUserId` | `nvarchar(450)` | Yes | FK → AspNetUsers.Id |
| `DeliveryId` | `int` | No | FK → Delivery.Id |
| `FromStatus` | `int` | Yes |  |
| `Id` | `int` | No | PK; IDENTITY |
| `Reason` | `nvarchar(1000)` | No |  |
| `ToStatus` | `int` | No |  |

Indexes:

- `IX_DeliveryStatusHistory_ChangedByUserId`: (ChangedByUserId).
- `IX_DeliveryStatusHistory_DeliveryId_ChangedAtUtc`: (DeliveryId, ChangedAtUtc).

CHECKs:

- `CK_DeliveryStatusHistory_FromStatus`: `[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 5`.
- `CK_DeliveryStatusHistory_ToStatus`: `[ToStatus] BETWEEN 0 AND 5`.

### Dish

Keys: `PK_Dish` (Id).

Foreign keys:

- `FK_Dish_MenuCategory_MenuCategoryId`: (MenuCategoryId) → MenuCategory (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `CreatedAtUtc` | `datetime2` | No |  |
| `Description` | `nvarchar(1000)` | No |  |
| `DisplayOrder` | `int` | No |  |
| `Id` | `int` | No | PK; IDENTITY |
| `ImagePath` | `nvarchar(2048)` | Yes |  |
| `IsActive` | `bit` | No |  |
| `IsAvailable` | `bit` | No |  |
| `MenuCategoryId` | `int` | No | FK → MenuCategory.Id |
| `Name` | `nvarchar(100)` | No |  |
| `PortionText` | `nvarchar(50)` | No |  |
| `Price` | `decimal(18,2)` | No |  |
| `RowVersion` | `rowversion` | No | concurrency token |

Indexes:

- `IX_Dish_MenuCategoryId_DisplayOrder`: (MenuCategoryId, DisplayOrder).

CHECKs:

- `CK_Dish_PortionText`: `LEN(LTRIM(RTRIM([PortionText]))) BETWEEN 1 AND 50`.
- `CK_Dish_Price`: `[Price] BETWEEN 0.01 AND 999.99`.

### MenuCategory

Keys: `PK_MenuCategory` (Id).

Foreign keys:

- `FK_MenuCategory_Restaurant_RestaurantId`: (RestaurantId) → Restaurant (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `DisplayOrder` | `int` | No |  |
| `Id` | `int` | No | PK; IDENTITY |
| `IsActive` | `bit` | No |  |
| `Name` | `nvarchar(50)` | No |  |
| `NormalizedName` | `nvarchar(50)` | No |  |
| `RestaurantId` | `int` | No | FK → Restaurant.Id |

Indexes:

- `IX_MenuCategory_RestaurantId_NormalizedName`: UNIQUE (RestaurantId, NormalizedName).

### Order

Keys: `PK_Order` (Id).

Foreign keys:

- `FK_Order_AspNetUsers_CustomerId`: (CustomerId) → AspNetUsers (Id); NO ACTION.
- `FK_Order_Restaurant_RestaurantId`: (RestaurantId) → Restaurant (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `CheckoutRequestHash` | `nvarchar(64)` | No |  |
| `CheckoutToken` | `uniqueidentifier` | No |  |
| `CreatedAtUtc` | `datetime2` | No |  |
| `CurrencyCode` | `nvarchar(3)` | No |  |
| `CustomerId` | `nvarchar(450)` | No | FK → AspNetUsers.Id |
| `CustomerNote` | `nvarchar(1000)` | Yes |  |
| `DeliveryFee` | `decimal(18,2)` | No |  |
| `Id` | `int` | No | PK; IDENTITY |
| `OrderNumber` | `nvarchar(40)` | No |  |
| `PickupAddressSnapshot` | `nvarchar(300)` | No |  |
| `PickupCitySnapshot` | `nvarchar(100)` | No |  |
| `PickupPhoneSnapshot` | `nvarchar(30)` | No |  |
| `RestaurantId` | `int` | No | FK → Restaurant.Id |
| `RestaurantNameSnapshot` | `nvarchar(150)` | No |  |
| `RowVersion` | `rowversion` | No | concurrency token |
| `Status` | `int` | No |  |
| `Subtotal` | `decimal(18,2)` | No |  |
| `TotalAmount` | `decimal(18,2)` | No |  |

Indexes:

- `IX_Order_CheckoutToken`: UNIQUE (CheckoutToken).
- `IX_Order_CustomerId_CreatedAtUtc`: (CustomerId, CreatedAtUtc).
- `IX_Order_OrderNumber`: UNIQUE (OrderNumber).
- `IX_Order_RestaurantId_Status_CreatedAtUtc`: (RestaurantId, Status, CreatedAtUtc).

CHECKs:

- `CK_Order_Amounts`: `[Subtotal] >= 0 AND [DeliveryFee] >= 0 AND [TotalAmount] = [Subtotal] + [DeliveryFee]`.
- `CK_Order_Currency`: `LEN([CurrencyCode]) = 3 AND [CurrencyCode] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^A-Z]%'`.
- `CK_Order_Hash`: `LEN([CheckoutRequestHash]) = 64 AND [CheckoutRequestHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-Fa-f]%'`.
- `CK_Order_Status`: `[Status] BETWEEN 0 AND 9`.

### OrderDeliveryAddress

Keys: `PK_OrderDeliveryAddress` (OrderId).

Foreign keys:

- `FK_OrderDeliveryAddress_DeliveryArea_DeliveryAreaId`: (DeliveryAreaId) → DeliveryArea (Id); NO ACTION.
- `FK_OrderDeliveryAddress_Order_OrderId`: (OrderId) → Order (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `Apartment` | `nvarchar(30)` | Yes |  |
| `AreaName` | `nvarchar(100)` | No |  |
| `Building` | `nvarchar(30)` | Yes |  |
| `CityName` | `nvarchar(100)` | No |  |
| `DeliveryAreaId` | `int` | No | FK → DeliveryArea.Id |
| `DeliveryInstructions` | `nvarchar(1000)` | Yes |  |
| `Entrance` | `nvarchar(30)` | Yes |  |
| `Floor` | `nvarchar(30)` | Yes |  |
| `OrderId` | `int` | No | PK; FK → Order.Id |
| `PhoneNumber` | `nvarchar(30)` | No |  |
| `RecipientName` | `nvarchar(200)` | No |  |
| `StreetAddress` | `nvarchar(300)` | No |  |

Indexes:

- `IX_OrderDeliveryAddress_DeliveryAreaId`: (DeliveryAreaId).

### OrderItem

Keys: `PK_OrderItem` (Id).

Foreign keys:

- `FK_OrderItem_Dish_DishId`: (DishId) → Dish (Id); NO ACTION.
- `FK_OrderItem_Order_OrderId`: (OrderId) → Order (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `DishId` | `int` | No | FK → Dish.Id |
| `DishName` | `nvarchar(150)` | No |  |
| `Id` | `int` | No | PK; IDENTITY |
| `LineTotal` | `decimal(18,2)` | No |  |
| `OrderId` | `int` | No | FK → Order.Id |
| `Quantity` | `int` | No |  |
| `UnitPrice` | `decimal(18,2)` | No |  |

Indexes:

- `IX_OrderItem_DishId`: (DishId).
- `IX_OrderItem_OrderId`: (OrderId).

CHECKs:

- `CK_OrderItem_Amounts`: `[UnitPrice] > 0 AND [LineTotal] = [UnitPrice] * [Quantity]`.
- `CK_OrderItem_Quantity`: `[Quantity] BETWEEN 1 AND 99`.

### OrderStatusHistory

Keys: `PK_OrderStatusHistory` (Id).

Foreign keys:

- `FK_OrderStatusHistory_AspNetUsers_ChangedByUserId`: (ChangedByUserId) → AspNetUsers (Id); NO ACTION.
- `FK_OrderStatusHistory_Order_OrderId`: (OrderId) → Order (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `ChangedAtUtc` | `datetime2` | No |  |
| `ChangedByUserId` | `nvarchar(450)` | Yes | FK → AspNetUsers.Id |
| `FromStatus` | `int` | Yes |  |
| `Id` | `int` | No | PK; IDENTITY |
| `OrderId` | `int` | No | FK → Order.Id |
| `Reason` | `nvarchar(1000)` | No |  |
| `ToStatus` | `int` | No |  |

Indexes:

- `IX_OrderStatusHistory_ChangedByUserId`: (ChangedByUserId).
- `IX_OrderStatusHistory_OrderId_ChangedAtUtc`: (OrderId, ChangedAtUtc).

CHECKs:

- `CK_OrderStatusHistory_FromStatus`: `[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 9`.
- `CK_OrderStatusHistory_ToStatus`: `[ToStatus] BETWEEN 0 AND 9`.

### Payment

Keys: `PK_Payment` (Id).

Foreign keys:

- `FK_Payment_AspNetUsers_CollectedByUserId`: (CollectedByUserId) → AspNetUsers (Id); NO ACTION.
- `FK_Payment_Order_OrderId`: (OrderId) → Order (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `Amount` | `decimal(18,2)` | No |  |
| `CollectedAtUtc` | `datetime2` | Yes |  |
| `CollectedByUserId` | `nvarchar(450)` | Yes | FK → AspNetUsers.Id |
| `CurrencyCode` | `nvarchar(3)` | No |  |
| `Id` | `int` | No | PK; IDENTITY |
| `Method` | `int` | No |  |
| `OrderId` | `int` | No | FK → Order.Id |
| `RowVersion` | `rowversion` | No | concurrency token |
| `Status` | `int` | No |  |

Indexes:

- `IX_Payment_CollectedByUserId`: (CollectedByUserId).
- `IX_Payment_OrderId`: UNIQUE (OrderId).

CHECKs:

- `CK_Payment_Amount`: `[Amount] >= 0`.
- `CK_Payment_Currency`: `LEN([CurrencyCode]) = 3 AND [CurrencyCode] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^A-Z]%'`.
- `CK_Payment_Method`: `[Method] BETWEEN 0 AND 0`.
- `CK_Payment_Status`: `[Status] BETWEEN 0 AND 3`.

### Restaurant

Keys: `PK_Restaurant` (Id).

Foreign keys:

- `FK_Restaurant_AspNetUsers_OwnerId`: (OwnerId) → AspNetUsers (Id); NO ACTION.
- `FK_Restaurant_DeliveryArea_DeliveryAreaId`: (DeliveryAreaId) → DeliveryArea (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `Address` | `nvarchar(300)` | No |  |
| `ApprovalStatus` | `int` | No |  |
| `CreatedAtUtc` | `datetime2` | No |  |
| `DeliveryAreaId` | `int` | No | FK → DeliveryArea.Id |
| `DeliveryFee` | `decimal(18,2)` | No |  |
| `Description` | `nvarchar(1000)` | No |  |
| `Id` | `int` | No | PK; IDENTITY |
| `ImagePath` | `nvarchar(500)` | Yes |  |
| `IsAcceptingOrders` | `bit` | No |  |
| `IsActive` | `bit` | No |  |
| `Name` | `nvarchar(100)` | No |  |
| `OwnerId` | `nvarchar(450)` | No | FK → AspNetUsers.Id |
| `PhoneNumber` | `nvarchar(30)` | No |  |
| `RowVersion` | `rowversion` | No | concurrency token |
| `Slug` | `nvarchar(180)` | No |  |

Indexes:

- `IX_Restaurant_DeliveryAreaId`: (DeliveryAreaId).
- `IX_Restaurant_OwnerId`: UNIQUE (OwnerId); NONCLUSTERED.
- `IX_Restaurant_Slug`: UNIQUE (Slug).

CHECKs:

- `CK_Restaurant_ApprovalStatus`: `[ApprovalStatus] BETWEEN 0 AND 2`.
- `CK_Restaurant_DeliveryFee`: `[DeliveryFee] BETWEEN 0 AND 99.99`.

### RestaurantApprovalHistory

Keys: `PK_RestaurantApprovalHistory` (Id).

Foreign keys:

- `FK_RestaurantApprovalHistory_AspNetUsers_ChangedByUserId`: (ChangedByUserId) → AspNetUsers (Id); NO ACTION.
- `FK_RestaurantApprovalHistory_Restaurant_RestaurantId`: (RestaurantId) → Restaurant (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `ChangedAtUtc` | `datetime2` | No |  |
| `ChangedByUserId` | `nvarchar(450)` | No | FK → AspNetUsers.Id |
| `FromStatus` | `int` | Yes |  |
| `Id` | `int` | No | PK; IDENTITY |
| `Reason` | `nvarchar(1000)` | No |  |
| `RestaurantId` | `int` | No | FK → Restaurant.Id |
| `ToStatus` | `int` | No |  |

Indexes:

- `IX_RestaurantApprovalHistory_ChangedByUserId`: (ChangedByUserId).
- `IX_RestaurantApprovalHistory_RestaurantId_ChangedAtUtc`: (RestaurantId, ChangedAtUtc).

CHECKs:

- `CK_RestaurantApprovalHistory_FromStatus`: `[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 2`.
- `CK_RestaurantApprovalHistory_ToStatus`: `[ToStatus] BETWEEN 0 AND 2`.

### RestaurantDeliveryArea

Keys: `PK_RestaurantDeliveryArea` (RestaurantId, DeliveryAreaId).

Foreign keys:

- `FK_RestaurantDeliveryArea_DeliveryArea_DeliveryAreaId`: (DeliveryAreaId) → DeliveryArea (Id); NO ACTION.
- `FK_RestaurantDeliveryArea_Restaurant_RestaurantId`: (RestaurantId) → Restaurant (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `DeliveryAreaId` | `int` | No | PK; FK → DeliveryArea.Id |
| `IsActive` | `bit` | No |  |
| `RestaurantId` | `int` | No | PK; FK → Restaurant.Id |

Indexes:

- `IX_RestaurantDeliveryArea_DeliveryAreaId`: (DeliveryAreaId).

### RestaurantWorkingPeriod

Keys: `PK_RestaurantWorkingPeriod` (Id).

Foreign keys:

- `FK_RestaurantWorkingPeriod_Restaurant_RestaurantId`: (RestaurantId) → Restaurant (Id); NO ACTION.

| Column | SQL type | Nullable | Key / default / generation |
| --- | --- | --- | --- |
| `ClosesAt` | `time` | No |  |
| `DayOfWeek` | `int` | No |  |
| `Id` | `int` | No | PK; IDENTITY |
| `OpensAt` | `time` | No |  |
| `RestaurantId` | `int` | No | FK → Restaurant.Id |

Indexes:

- `IX_RestaurantWorkingPeriod_RestaurantId_DayOfWeek`: UNIQUE (RestaurantId, DayOfWeek).

CHECKs:

- `CK_RestaurantWorkingPeriod_DayOfWeek`: `[DayOfWeek] BETWEEN 0 AND 6`.
- `CK_RestaurantWorkingPeriod_Period`: `[ClosesAt] > [OpensAt]`.

## Seeding and verification

Reference seeding adds the 24 administrative districts from the [official Sofia Municipality directory](https://sopf.sofia.bg/bg/web/mayor-of-sofia/regions-in-sofia), verified on 2026-12-05, and the four existing roles. No City, cuisines or structured allergens are seeded. IDs are database-generated, not claimed to be official district IDs. Existing areas are not renamed or remapped.

The user approved distinct demo owners for demo-garden and demo-oven: each has Customer + Restaurant; the courier has Customer + Courier; Admin is standalone. There is no employee. New synthetic demo dishes use Price=9 and PortionText=“350 г”; the common restaurant fee is 2.5. These are fresh demo values, not conversions of old variants/fees. Passwords must be explicitly supplied by the existing caller; none is embedded or reset. Without a password, only reference seeding runs.

A restaurant slug is not proof of demo ownership. Reserved account identities, normalized email/name and creation-history provenance are required together. Account/role collisions and missing provenance stop the entire Serializable seed transaction. Repetition preserves verified demo catalog edits, password hashes and existing flags. Old demo business records are not automatically adopted through contract.

The current suite includes disposable SQL Server fresh/original/TD1–TD3 upgrades; Identity/tooling preservation; all-eight additive intermediate preservation; populated legacy refusal; exact negative constraints; snapshots, concurrency and 450-character keys; idempotent SQL repetition with populated target data; enum/unsafe-Down refusal; and seeder collision/rollback/idempotency checks. Actual run counts are reported with the task results rather than inferred from historical documentation. HTTP tests use only isolated Testing hosts and dummy/disposable connections. The application DB, backups and recovery are outside these tests.

## Historical removed-table reference

**The following sections describe the superseded broad model, not tables present in the current code model.** They are retained for the change plan's historical links and future approved retention/mapping work. Their definitions remain in the original business migration and historical script. The guarded contract does not permit deleting their populated contents.

### City

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| Name | s100 |  |
| NormalizedName | s100 |  |
| IsActive | bool |  |

Indexes: UNIQUE NormalizedName.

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

### RestaurantScheduleException

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| RestaurantId | int | Restaurant (Restaurant) |
| Date | DateOnly |  |
| IsClosed | bool |  |

Indexes: UNIQUE RestaurantId,Date.

### RestaurantCuisineType

PK: RestaurantId, CuisineTypeId.

| Field | Type | Relationship |
| --- | --- | --- |
| RestaurantId | int | Restaurant (Restaurant) |
| CuisineTypeId | int | CuisineType (CuisineType) |

### CuisineType

PK: Id.

| Field | Type | Relationship |
| --- | --- | --- |
| Id | int |  |
| Name | s100 |  |
| NormalizedName | s100 |  |
| IsActive | bool |  |

Indexes: UNIQUE NormalizedName.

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

### CartItemOption

PK: CartItemId, DishOptionId.

| Field | Type | Relationship |
| --- | --- | --- |
| CartItemId | int | CartItem (CartItem) |
| DishOptionId | int | DishOption (DishOption) |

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
