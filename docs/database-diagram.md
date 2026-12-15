# ER diagrams

> **Implemented code model: 21 business + 7 Identity tables.** Applied migrations and data in an individual local database require a separate check; this documentation update does not connect to it. These are generated diagrams of the EF model, not screenshots or evidence of an applied application schema. See [database.md](database.md) for exact types, defaults, indexes, CHECKs, migration guards and reversal limitations.

Domain FKs are NO ACTION; standard Identity cascade relationships remain. Optional history actors acknowledge unknown legacy actors. One-to-one principal navigations may be empty; required FK means each dependent has its principal. The infrastructure migration-history table and unrelated sysdiagrams are excluded.

## Complete implemented model

```mermaid
erDiagram
    AspNetRoleClaims {
        string ClaimType
        string ClaimValue
        int Id PK
        string RoleId FK
    }
    AspNetRoles {
        string ConcurrencyStamp
        string Id PK
        string Name
        string NormalizedName
    }
    AspNetUserClaims {
        string ClaimType
        string ClaimValue
        int Id PK
        string UserId FK
    }
    AspNetUserLogins {
        string LoginProvider PK
        string ProviderDisplayName
        string ProviderKey PK
        string UserId FK
    }
    AspNetUserRoles {
        string RoleId PK,FK
        string UserId PK,FK
    }
    AspNetUserTokens {
        string LoginProvider PK
        string Name PK
        string UserId PK,FK
        string Value
    }
    AspNetUsers {
        int AccessFailedCount
        string ConcurrencyStamp
        datetime CreatedAtUtc
        string Email
        bool EmailConfirmed
        string FirstName
        string Id PK
        bool IsActive
        bool IsBlockPending
        string LastName
        bool LockoutEnabled
        datetimeoffset LockoutEnd
        string NormalizedEmail
        string NormalizedUserName
        string PasswordHash
        string PhoneNumber
        bool PhoneNumberConfirmed
        string SecurityStamp
        bool TwoFactorEnabled
        string UserName
    }
    Cart {
        int Id PK
        int RestaurantId FK
        bytes RowVersion
        datetime UpdatedAtUtc
        string UserId FK
    }
    CartItem {
        int CartId FK
        int DishId FK
        int Id PK
        int Quantity
    }
    CourierApprovalHistory {
        datetime ChangedAtUtc
        string ChangedByUserId FK
        string CourierId FK
        int FromStatus
        int Id PK
        string Reason
        int ToStatus
    }
    CourierDeliveryArea {
        string CourierId PK,FK
        int DeliveryAreaId PK,FK
    }
    CourierProfile {
        int ApprovalStatus
        datetime ApprovedAtUtc
        datetime CreatedAtUtc
        bool IsActive
        bool IsAvailable
        bytes RowVersion
        string UserId PK,FK
        int VehicleType
    }
    CustomerAddress {
        string Apartment
        int DeliveryAreaId FK
        string DeliveryInstructions
        string Entrance
        string Floor
        int Id PK
        string StreetAddress
        string UserId FK
    }
    Delivery {
        datetime AssignedAtUtc
        string CourierId FK
        datetime CreatedAtUtc
        datetime DeliveredAtUtc
        int DeliveryAreaId FK
        int Id PK
        int OrderId FK
        datetime PickedUpAtUtc
        bytes RowVersion
        int Status
    }
    DeliveryArea {
        int Id PK
        bool IsActive
        string Name
        string NormalizedName
    }
    DeliveryAssignmentHistory {
        datetime AssignedAtUtc
        string AssignedByUserId FK
        string CourierId FK
        int DeliveryId FK
        int Id PK
        string ReleaseReason
        datetime ReleasedAtUtc
        string ReleasedByUserId FK
    }
    DeliveryStatusHistory {
        datetime ChangedAtUtc
        string ChangedByUserId FK
        int DeliveryId FK
        int FromStatus
        int Id PK
        string Reason
        int ToStatus
    }
    Dish {
        datetime CreatedAtUtc
        string Description
        int DisplayOrder
        int Id PK
        string ImagePath
        bool IsActive
        bool IsAvailable
        int MenuCategoryId FK
        string Name
        string PortionText
        decimal Price
        bytes RowVersion
    }
    MenuCategory {
        int DisplayOrder
        int Id PK
        bool IsActive
        string Name
        string NormalizedName
        int RestaurantId FK
    }
    Order {
        string CheckoutRequestHash
        guid CheckoutToken
        datetime CreatedAtUtc
        string CurrencyCode
        string CustomerId FK
        string CustomerNote
        decimal DeliveryFee
        int Id PK
        string OrderNumber
        string PickupAddressSnapshot
        string PickupCitySnapshot
        string PickupPhoneSnapshot
        int RestaurantId FK
        string RestaurantNameSnapshot
        bytes RowVersion
        int Status
        decimal Subtotal
        decimal TotalAmount
    }
    OrderDeliveryAddress {
        string Apartment
        string AreaName
        string Building
        string CityName
        int DeliveryAreaId FK
        string DeliveryInstructions
        string Entrance
        string Floor
        int OrderId PK,FK
        string PhoneNumber
        string RecipientName
        string StreetAddress
    }
    OrderItem {
        int DishId FK
        string DishName
        int Id PK
        decimal LineTotal
        int OrderId FK
        int Quantity
        decimal UnitPrice
    }
    OrderStatusHistory {
        datetime ChangedAtUtc
        string ChangedByUserId FK
        int FromStatus
        int Id PK
        int OrderId FK
        string Reason
        int ToStatus
    }
    Payment {
        decimal Amount
        datetime CollectedAtUtc
        string CollectedByUserId FK
        string CurrencyCode
        int Id PK
        int Method
        int OrderId FK
        bytes RowVersion
        int Status
    }
    Restaurant {
        string Address
        int ApprovalStatus
        datetime CreatedAtUtc
        int DeliveryAreaId FK
        decimal DeliveryFee
        string Description
        int Id PK
        string ImagePath
        bool IsAcceptingOrders
        bool IsActive
        string Name
        string OwnerId FK
        string PhoneNumber
        bytes RowVersion
        string Slug
    }
    RestaurantApprovalHistory {
        datetime ChangedAtUtc
        string ChangedByUserId FK
        int FromStatus
        int Id PK
        string Reason
        int RestaurantId FK
        int ToStatus
    }
    RestaurantDeliveryArea {
        int DeliveryAreaId PK,FK
        bool IsActive
        int RestaurantId PK,FK
    }
    RestaurantWorkingPeriod {
        time ClosesAt
        int DayOfWeek
        int Id PK
        time OpensAt
        int RestaurantId FK
    }
    AspNetRoles ||--o{ AspNetRoleClaims : RoleId
    AspNetUsers ||--o{ AspNetUserClaims : UserId
    AspNetUsers ||--o{ AspNetUserLogins : UserId
    AspNetRoles ||--o{ AspNetUserRoles : RoleId
    AspNetUsers ||--o{ AspNetUserRoles : UserId
    AspNetUsers ||--o{ AspNetUserTokens : UserId
    AspNetUsers ||--o| Cart : UserId
    Restaurant |o--o{ Cart : RestaurantId
    Cart ||--o{ CartItem : CartId
    Dish ||--o{ CartItem : DishId
    AspNetUsers ||--o{ CourierApprovalHistory : ChangedByUserId
    CourierProfile ||--o{ CourierApprovalHistory : CourierId
    CourierProfile ||--o{ CourierDeliveryArea : CourierId
    DeliveryArea ||--o{ CourierDeliveryArea : DeliveryAreaId
    AspNetUsers ||--o| CourierProfile : UserId
    AspNetUsers ||--o{ CustomerAddress : UserId
    DeliveryArea ||--o{ CustomerAddress : DeliveryAreaId
    CourierProfile |o--o| Delivery : CourierId
    DeliveryArea ||--o{ Delivery : DeliveryAreaId
    Order ||--o| Delivery : OrderId
    AspNetUsers |o--o{ DeliveryAssignmentHistory : AssignedByUserId
    AspNetUsers |o--o{ DeliveryAssignmentHistory : ReleasedByUserId
    CourierProfile ||--o{ DeliveryAssignmentHistory : CourierId
    Delivery ||--o| DeliveryAssignmentHistory : DeliveryId
    AspNetUsers |o--o{ DeliveryStatusHistory : ChangedByUserId
    Delivery ||--o{ DeliveryStatusHistory : DeliveryId
    MenuCategory ||--o{ Dish : MenuCategoryId
    Restaurant ||--o{ MenuCategory : RestaurantId
    AspNetUsers ||--o{ Order : CustomerId
    Restaurant ||--o{ Order : RestaurantId
    DeliveryArea ||--o{ OrderDeliveryAddress : DeliveryAreaId
    Order ||--o| OrderDeliveryAddress : OrderId
    Dish ||--o{ OrderItem : DishId
    Order ||--o{ OrderItem : OrderId
    AspNetUsers |o--o{ OrderStatusHistory : ChangedByUserId
    Order ||--o{ OrderStatusHistory : OrderId
    AspNetUsers |o--o{ Payment : CollectedByUserId
    Order ||--o| Payment : OrderId
    AspNetUsers ||--o| Restaurant : OwnerId
    DeliveryArea ||--o{ Restaurant : DeliveryAreaId
    AspNetUsers ||--o{ RestaurantApprovalHistory : ChangedByUserId
    Restaurant ||--o{ RestaurantApprovalHistory : RestaurantId
    DeliveryArea ||--o{ RestaurantDeliveryArea : DeliveryAreaId
    Restaurant ||--o{ RestaurantDeliveryArea : RestaurantId
    Restaurant ||--o{ RestaurantWorkingPeriod : RestaurantId
```

## Compatibility and operational limits

OrderStatus retains values 0–8 and appends InDelivery=9; a relationship or enum does not implement transitions. The remaining unaccepted New-order suspension/blocking case is unresolved. Admin cannot mark delivered, and recorded payment collection is not erased. Required final fields do not authorize automatic legacy owner, district, price or actor selection. Populated legacy business tables stop the contract migration before destructive operations.
