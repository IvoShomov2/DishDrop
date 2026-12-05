IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(128) NOT NULL,
        [ProviderKey] nvarchar(128) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(128) NOT NULL,
        [Name] nvarchar(128) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'00000000000000_CreateIdentitySchema', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    IF EXISTS (
        SELECT [NormalizedEmail] FROM [AspNetUsers]
        WHERE [NormalizedEmail] IS NOT NULL AND [NormalizedEmail] <> N''
        GROUP BY [NormalizedEmail] HAVING COUNT(*) > 1
    )
        THROW 51000, 'Duplicate nonempty NormalizedEmail values in AspNetUsers. Resolve explicitly before migration; no users were merged or deleted.', 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    DROP INDEX [EmailIndex] ON [AspNetUsers];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME());
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [FirstName] nvarchar(100) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [LastName] nvarchar(100) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [Allergen] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(30) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        CONSTRAINT [PK_Allergen] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [AuditLog] (
        [Id] int NOT NULL IDENTITY,
        [ActorUserId] nvarchar(450) NULL,
        [Action] nvarchar(100) NOT NULL,
        [EntityType] nvarchar(100) NOT NULL,
        [EntityId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [Reason] nvarchar(1000) NULL,
        [CorrelationId] nvarchar(100) NULL,
        CONSTRAINT [PK_AuditLog] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AuditLog_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [City] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [NormalizedName] nvarchar(100) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_City] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [CourierProfile] (
        [UserId] nvarchar(450) NOT NULL,
        [ApprovalStatus] int NOT NULL,
        [VehicleType] int NOT NULL,
        [IsAvailable] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_CourierProfile] PRIMARY KEY ([UserId]),
        CONSTRAINT [CK_CourierProfile_ApprovalStatus] CHECK ([ApprovalStatus] BETWEEN 0 AND 2),
        CONSTRAINT [CK_CourierProfile_VehicleType] CHECK ([VehicleType] BETWEEN 0 AND 2),
        CONSTRAINT [FK_CourierProfile_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [CuisineType] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [NormalizedName] nvarchar(100) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_CuisineType] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [DeliveryArea] (
        [Id] int NOT NULL IDENTITY,
        [CityId] int NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [NormalizedName] nvarchar(100) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_DeliveryArea] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DeliveryArea_City_CityId] FOREIGN KEY ([CityId]) REFERENCES [City] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [Restaurant] (
        [Id] int NOT NULL IDENTITY,
        [CityId] int NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Slug] nvarchar(180) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [Address] nvarchar(300) NOT NULL,
        [PhoneNumber] nvarchar(30) NOT NULL,
        [ImagePath] nvarchar(500) NULL,
        [ApprovalStatus] int NOT NULL,
        [IsActive] bit NOT NULL,
        [IsAcceptingOrders] bit NOT NULL,
        [MinimumOrderAmount] decimal(18,2) NOT NULL,
        [EstimatedPreparationMinutes] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Restaurant] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Restaurant_ApprovalStatus] CHECK ([ApprovalStatus] BETWEEN 0 AND 2),
        CONSTRAINT [CK_Restaurant_MinimumOrder] CHECK ([MinimumOrderAmount] >= 0),
        CONSTRAINT [CK_Restaurant_Preparation] CHECK ([EstimatedPreparationMinutes] > 0),
        CONSTRAINT [FK_Restaurant_City_CityId] FOREIGN KEY ([CityId]) REFERENCES [City] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [CourierApprovalHistory] (
        [Id] int NOT NULL IDENTITY,
        [CourierId] nvarchar(450) NOT NULL,
        [FromStatus] int NULL,
        [ToStatus] int NOT NULL,
        [ChangedByUserId] nvarchar(450) NOT NULL,
        [ChangedAtUtc] datetime2 NOT NULL,
        [Reason] nvarchar(1000) NOT NULL,
        CONSTRAINT [PK_CourierApprovalHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CourierApprovalHistory_FromStatus] CHECK ([FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 2),
        CONSTRAINT [CK_CourierApprovalHistory_ToStatus] CHECK ([ToStatus] BETWEEN 0 AND 2),
        CONSTRAINT [FK_CourierApprovalHistory_AspNetUsers_ChangedByUserId] FOREIGN KEY ([ChangedByUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_CourierApprovalHistory_CourierProfile_CourierId] FOREIGN KEY ([CourierId]) REFERENCES [CourierProfile] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [CourierDeliveryArea] (
        [CourierId] nvarchar(450) NOT NULL,
        [DeliveryAreaId] int NOT NULL,
        CONSTRAINT [PK_CourierDeliveryArea] PRIMARY KEY NONCLUSTERED ([CourierId], [DeliveryAreaId]),
        CONSTRAINT [FK_CourierDeliveryArea_CourierProfile_CourierId] FOREIGN KEY ([CourierId]) REFERENCES [CourierProfile] ([UserId]),
        CONSTRAINT [FK_CourierDeliveryArea_DeliveryArea_DeliveryAreaId] FOREIGN KEY ([DeliveryAreaId]) REFERENCES [DeliveryArea] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [CustomerAddress] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [DeliveryAreaId] int NOT NULL,
        [Label] nvarchar(100) NOT NULL,
        [StreetAddress] nvarchar(300) NOT NULL,
        [Building] nvarchar(30) NULL,
        [Entrance] nvarchar(30) NULL,
        [Floor] nvarchar(30) NULL,
        [Apartment] nvarchar(30) NULL,
        [DeliveryInstructions] nvarchar(1000) NULL,
        [IsDefault] bit NOT NULL,
        CONSTRAINT [PK_CustomerAddress] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CustomerAddress_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_CustomerAddress_DeliveryArea_DeliveryAreaId] FOREIGN KEY ([DeliveryAreaId]) REFERENCES [DeliveryArea] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [Cart] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [RestaurantId] int NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Cart] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Cart_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_Cart_Restaurant_RestaurantId] FOREIGN KEY ([RestaurantId]) REFERENCES [Restaurant] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [Menu] (
        [Id] int NOT NULL IDENTITY,
        [RestaurantId] int NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_Menu] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Menu_Restaurant_RestaurantId] FOREIGN KEY ([RestaurantId]) REFERENCES [Restaurant] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [Order] (
        [Id] int NOT NULL IDENTITY,
        [OrderNumber] nvarchar(40) NOT NULL,
        [CustomerId] nvarchar(450) NOT NULL,
        [RestaurantId] int NOT NULL,
        [Status] int NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [DeliveryFee] decimal(18,2) NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [CustomerNote] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [EstimatedReadyAtUtc] datetime2 NULL,
        [CheckoutToken] uniqueidentifier NOT NULL,
        [CheckoutRequestHash] nvarchar(64) NOT NULL,
        [RestaurantNameSnapshot] nvarchar(150) NOT NULL,
        [PickupCitySnapshot] nvarchar(100) NOT NULL,
        [PickupAddressSnapshot] nvarchar(300) NOT NULL,
        [PickupPhoneSnapshot] nvarchar(30) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Order] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Order_Amounts] CHECK ([Subtotal] >= 0 AND [DeliveryFee] >= 0 AND [TotalAmount] = [Subtotal] + [DeliveryFee]),
        CONSTRAINT [CK_Order_Currency] CHECK (LEN([CurrencyCode]) = 3 AND [CurrencyCode] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^A-Z]%'),
        CONSTRAINT [CK_Order_Hash] CHECK (LEN([CheckoutRequestHash]) = 64 AND [CheckoutRequestHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-Fa-f]%'),
        CONSTRAINT [CK_Order_Status] CHECK ([Status] BETWEEN 0 AND 8),
        CONSTRAINT [FK_Order_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_Order_Restaurant_RestaurantId] FOREIGN KEY ([RestaurantId]) REFERENCES [Restaurant] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [RestaurantApprovalHistory] (
        [Id] int NOT NULL IDENTITY,
        [RestaurantId] int NOT NULL,
        [FromStatus] int NULL,
        [ToStatus] int NOT NULL,
        [ChangedByUserId] nvarchar(450) NOT NULL,
        [ChangedAtUtc] datetime2 NOT NULL,
        [Reason] nvarchar(1000) NOT NULL,
        CONSTRAINT [PK_RestaurantApprovalHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_RestaurantApprovalHistory_FromStatus] CHECK ([FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 2),
        CONSTRAINT [CK_RestaurantApprovalHistory_ToStatus] CHECK ([ToStatus] BETWEEN 0 AND 2),
        CONSTRAINT [FK_RestaurantApprovalHistory_AspNetUsers_ChangedByUserId] FOREIGN KEY ([ChangedByUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_RestaurantApprovalHistory_Restaurant_RestaurantId] FOREIGN KEY ([RestaurantId]) REFERENCES [Restaurant] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [RestaurantCuisineType] (
        [RestaurantId] int NOT NULL,
        [CuisineTypeId] int NOT NULL,
        CONSTRAINT [PK_RestaurantCuisineType] PRIMARY KEY ([RestaurantId], [CuisineTypeId]),
        CONSTRAINT [FK_RestaurantCuisineType_CuisineType_CuisineTypeId] FOREIGN KEY ([CuisineTypeId]) REFERENCES [CuisineType] ([Id]),
        CONSTRAINT [FK_RestaurantCuisineType_Restaurant_RestaurantId] FOREIGN KEY ([RestaurantId]) REFERENCES [Restaurant] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [RestaurantDeliveryArea] (
        [RestaurantId] int NOT NULL,
        [DeliveryAreaId] int NOT NULL,
        [DeliveryFee] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_RestaurantDeliveryArea] PRIMARY KEY ([RestaurantId], [DeliveryAreaId]),
        CONSTRAINT [CK_RestaurantDeliveryArea_Fee] CHECK ([DeliveryFee] >= 0),
        CONSTRAINT [FK_RestaurantDeliveryArea_DeliveryArea_DeliveryAreaId] FOREIGN KEY ([DeliveryAreaId]) REFERENCES [DeliveryArea] ([Id]),
        CONSTRAINT [FK_RestaurantDeliveryArea_Restaurant_RestaurantId] FOREIGN KEY ([RestaurantId]) REFERENCES [Restaurant] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [RestaurantScheduleException] (
        [Id] int NOT NULL IDENTITY,
        [RestaurantId] int NOT NULL,
        [Date] date NOT NULL,
        [IsClosed] bit NOT NULL,
        CONSTRAINT [PK_RestaurantScheduleException] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RestaurantScheduleException_Restaurant_RestaurantId] FOREIGN KEY ([RestaurantId]) REFERENCES [Restaurant] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [RestaurantStaff] (
        [RestaurantId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [StaffRole] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_RestaurantStaff] PRIMARY KEY NONCLUSTERED ([RestaurantId], [UserId]),
        CONSTRAINT [CK_RestaurantStaff_StaffRole] CHECK ([StaffRole] BETWEEN 0 AND 1),
        CONSTRAINT [FK_RestaurantStaff_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_RestaurantStaff_Restaurant_RestaurantId] FOREIGN KEY ([RestaurantId]) REFERENCES [Restaurant] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [RestaurantWorkingPeriod] (
        [Id] int NOT NULL IDENTITY,
        [RestaurantId] int NOT NULL,
        [DayOfWeek] int NOT NULL,
        [OpensAt] time NOT NULL,
        [ClosesAt] time NOT NULL,
        [ClosesNextDay] bit NOT NULL,
        CONSTRAINT [PK_RestaurantWorkingPeriod] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_RestaurantWorkingPeriod_DayOfWeek] CHECK ([DayOfWeek] BETWEEN 0 AND 6),
        CONSTRAINT [CK_RestaurantWorkingPeriod_Period] CHECK (([ClosesNextDay] = 0 AND [ClosesAt] > [OpensAt]) OR ([ClosesNextDay] = 1 AND [ClosesAt] < [OpensAt])),
        CONSTRAINT [FK_RestaurantWorkingPeriod_Restaurant_RestaurantId] FOREIGN KEY ([RestaurantId]) REFERENCES [Restaurant] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [MenuCategory] (
        [Id] int NOT NULL IDENTITY,
        [MenuId] int NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [NormalizedName] nvarchar(150) NOT NULL,
        [IsActive] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_MenuCategory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MenuCategory_Menu_MenuId] FOREIGN KEY ([MenuId]) REFERENCES [Menu] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [Delivery] (
        [Id] int NOT NULL IDENTITY,
        [OrderId] int NOT NULL,
        [CourierId] nvarchar(450) NULL,
        [DeliveryAreaId] int NOT NULL,
        [Status] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [AssignedAtUtc] datetime2 NULL,
        [PickedUpAtUtc] datetime2 NULL,
        [DeliveredAtUtc] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Delivery] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Delivery_Courier] CHECK (([Status] = 0 AND [CourierId] IS NULL) OR ([Status] IN (1, 2, 3, 4) AND [CourierId] IS NOT NULL) OR [Status] = 5),
        CONSTRAINT [CK_Delivery_Status] CHECK ([Status] BETWEEN 0 AND 5),
        CONSTRAINT [FK_Delivery_CourierProfile_CourierId] FOREIGN KEY ([CourierId]) REFERENCES [CourierProfile] ([UserId]),
        CONSTRAINT [FK_Delivery_DeliveryArea_DeliveryAreaId] FOREIGN KEY ([DeliveryAreaId]) REFERENCES [DeliveryArea] ([Id]),
        CONSTRAINT [FK_Delivery_Order_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Order] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [OrderDeliveryAddress] (
        [OrderId] int NOT NULL,
        [DeliveryAreaId] int NOT NULL,
        [RecipientName] nvarchar(200) NOT NULL,
        [PhoneNumber] nvarchar(30) NOT NULL,
        [CityName] nvarchar(100) NOT NULL,
        [AreaName] nvarchar(100) NOT NULL,
        [StreetAddress] nvarchar(300) NOT NULL,
        [Building] nvarchar(30) NULL,
        [Entrance] nvarchar(30) NULL,
        [Floor] nvarchar(30) NULL,
        [Apartment] nvarchar(30) NULL,
        [DeliveryInstructions] nvarchar(1000) NULL,
        CONSTRAINT [PK_OrderDeliveryAddress] PRIMARY KEY ([OrderId]),
        CONSTRAINT [FK_OrderDeliveryAddress_DeliveryArea_DeliveryAreaId] FOREIGN KEY ([DeliveryAreaId]) REFERENCES [DeliveryArea] ([Id]),
        CONSTRAINT [FK_OrderDeliveryAddress_Order_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Order] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [OrderStatusHistory] (
        [Id] int NOT NULL IDENTITY,
        [OrderId] int NOT NULL,
        [FromStatus] int NULL,
        [ToStatus] int NOT NULL,
        [ChangedByUserId] nvarchar(450) NULL,
        [ChangedAtUtc] datetime2 NOT NULL,
        [Reason] nvarchar(1000) NOT NULL,
        CONSTRAINT [PK_OrderStatusHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_OrderStatusHistory_FromStatus] CHECK ([FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 8),
        CONSTRAINT [CK_OrderStatusHistory_ToStatus] CHECK ([ToStatus] BETWEEN 0 AND 8),
        CONSTRAINT [FK_OrderStatusHistory_AspNetUsers_ChangedByUserId] FOREIGN KEY ([ChangedByUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_OrderStatusHistory_Order_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Order] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [Payment] (
        [Id] int NOT NULL IDENTITY,
        [OrderId] int NOT NULL,
        [Method] int NOT NULL,
        [Status] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [CollectedAtUtc] datetime2 NULL,
        [CollectedByUserId] nvarchar(450) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Payment] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Payment_Amount] CHECK ([Amount] >= 0),
        CONSTRAINT [CK_Payment_Currency] CHECK (LEN([CurrencyCode]) = 3 AND [CurrencyCode] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^A-Z]%'),
        CONSTRAINT [CK_Payment_Method] CHECK ([Method] BETWEEN 0 AND 0),
        CONSTRAINT [CK_Payment_Status] CHECK ([Status] BETWEEN 0 AND 3),
        CONSTRAINT [FK_Payment_AspNetUsers_CollectedByUserId] FOREIGN KEY ([CollectedByUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_Payment_Order_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Order] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [Review] (
        [Id] int NOT NULL IDENTITY,
        [OrderId] int NOT NULL,
        [RestaurantRating] int NOT NULL,
        [DeliveryRating] int NULL,
        [Comment] nvarchar(2000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [ModerationStatus] int NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Review] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Review_ModerationStatus] CHECK ([ModerationStatus] BETWEEN 0 AND 1),
        CONSTRAINT [CK_Review_Ratings] CHECK ([RestaurantRating] BETWEEN 1 AND 5 AND ([DeliveryRating] IS NULL OR [DeliveryRating] BETWEEN 1 AND 5)),
        CONSTRAINT [FK_Review_Order_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Order] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [SupportTicket] (
        [Id] int NOT NULL IDENTITY,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [OrderId] int NULL,
        [Category] int NOT NULL,
        [Subject] nvarchar(200) NOT NULL,
        [Status] int NOT NULL,
        [AssignedAdminId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SupportTicket] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SupportTicket_Category] CHECK ([Category] BETWEEN 0 AND 3),
        CONSTRAINT [CK_SupportTicket_Status] CHECK ([Status] BETWEEN 0 AND 3),
        CONSTRAINT [FK_SupportTicket_AspNetUsers_AssignedAdminId] FOREIGN KEY ([AssignedAdminId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_SupportTicket_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_SupportTicket_Order_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Order] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [RestaurantScheduleExceptionPeriod] (
        [Id] int NOT NULL IDENTITY,
        [RestaurantScheduleExceptionId] int NOT NULL,
        [OpensAt] time NOT NULL,
        [ClosesAt] time NOT NULL,
        [ClosesNextDay] bit NOT NULL,
        CONSTRAINT [PK_RestaurantScheduleExceptionPeriod] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_RestaurantScheduleExceptionPeriod_Period] CHECK (([ClosesNextDay] = 0 AND [ClosesAt] > [OpensAt]) OR ([ClosesNextDay] = 1 AND [ClosesAt] < [OpensAt])),
        CONSTRAINT [FK_RestaurantScheduleExceptionPeriod_RestaurantScheduleException_RestaurantScheduleExceptionId] FOREIGN KEY ([RestaurantScheduleExceptionId]) REFERENCES [RestaurantScheduleException] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [Dish] (
        [Id] int NOT NULL IDENTITY,
        [MenuCategoryId] int NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [ImagePath] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [IsAvailable] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Dish] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Dish_MenuCategory_MenuCategoryId] FOREIGN KEY ([MenuCategoryId]) REFERENCES [MenuCategory] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [DeliveryAssignmentHistory] (
        [Id] int NOT NULL IDENTITY,
        [DeliveryId] int NOT NULL,
        [CourierId] nvarchar(450) NOT NULL,
        [AssignedAtUtc] datetime2 NOT NULL,
        [ReleasedAtUtc] datetime2 NULL,
        [ReleaseReason] nvarchar(1000) NULL,
        CONSTRAINT [PK_DeliveryAssignmentHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DeliveryAssignmentHistory_Release] CHECK ([ReleasedAtUtc] IS NULL OR [ReleasedAtUtc] >= [AssignedAtUtc]),
        CONSTRAINT [FK_DeliveryAssignmentHistory_CourierProfile_CourierId] FOREIGN KEY ([CourierId]) REFERENCES [CourierProfile] ([UserId]),
        CONSTRAINT [FK_DeliveryAssignmentHistory_Delivery_DeliveryId] FOREIGN KEY ([DeliveryId]) REFERENCES [Delivery] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [DeliveryStatusHistory] (
        [Id] int NOT NULL IDENTITY,
        [DeliveryId] int NOT NULL,
        [FromStatus] int NULL,
        [ToStatus] int NOT NULL,
        [ChangedByUserId] nvarchar(450) NULL,
        [ChangedAtUtc] datetime2 NOT NULL,
        [Reason] nvarchar(1000) NOT NULL,
        CONSTRAINT [PK_DeliveryStatusHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DeliveryStatusHistory_FromStatus] CHECK ([FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 5),
        CONSTRAINT [CK_DeliveryStatusHistory_ToStatus] CHECK ([ToStatus] BETWEEN 0 AND 5),
        CONSTRAINT [FK_DeliveryStatusHistory_AspNetUsers_ChangedByUserId] FOREIGN KEY ([ChangedByUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_DeliveryStatusHistory_Delivery_DeliveryId] FOREIGN KEY ([DeliveryId]) REFERENCES [Delivery] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [ReviewReply] (
        [ReviewId] int NOT NULL,
        [AuthorUserId] nvarchar(450) NOT NULL,
        [Text] nvarchar(2000) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [ModerationStatus] int NOT NULL,
        CONSTRAINT [PK_ReviewReply] PRIMARY KEY ([ReviewId]),
        CONSTRAINT [CK_ReviewReply_ModerationStatus] CHECK ([ModerationStatus] BETWEEN 0 AND 1),
        CONSTRAINT [FK_ReviewReply_AspNetUsers_AuthorUserId] FOREIGN KEY ([AuthorUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_ReviewReply_Review_ReviewId] FOREIGN KEY ([ReviewId]) REFERENCES [Review] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [Notification] (
        [Id] int NOT NULL IDENTITY,
        [RecipientUserId] nvarchar(450) NOT NULL,
        [Type] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Message] nvarchar(2000) NOT NULL,
        [OrderId] int NULL,
        [SupportTicketId] int NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ReadAtUtc] datetime2 NULL,
        CONSTRAINT [PK_Notification] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Notification_Type] CHECK ([Type] BETWEEN 0 AND 4),
        CONSTRAINT [FK_Notification_AspNetUsers_RecipientUserId] FOREIGN KEY ([RecipientUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_Notification_Order_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Order] ([Id]),
        CONSTRAINT [FK_Notification_SupportTicket_SupportTicketId] FOREIGN KEY ([SupportTicketId]) REFERENCES [SupportTicket] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [SupportTicketMessage] (
        [Id] int NOT NULL IDENTITY,
        [SupportTicketId] int NOT NULL,
        [AuthorUserId] nvarchar(450) NOT NULL,
        [Text] nvarchar(4000) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_SupportTicketMessage] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SupportTicketMessage_AspNetUsers_AuthorUserId] FOREIGN KEY ([AuthorUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_SupportTicketMessage_SupportTicket_SupportTicketId] FOREIGN KEY ([SupportTicketId]) REFERENCES [SupportTicket] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [DishAllergen] (
        [DishId] int NOT NULL,
        [AllergenId] int NOT NULL,
        CONSTRAINT [PK_DishAllergen] PRIMARY KEY ([DishId], [AllergenId]),
        CONSTRAINT [FK_DishAllergen_Allergen_AllergenId] FOREIGN KEY ([AllergenId]) REFERENCES [Allergen] ([Id]),
        CONSTRAINT [FK_DishAllergen_Dish_DishId] FOREIGN KEY ([DishId]) REFERENCES [Dish] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [DishOptionGroup] (
        [Id] int NOT NULL IDENTITY,
        [DishId] int NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [MinSelections] int NOT NULL,
        [MaxSelections] int NOT NULL,
        [IsActive] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_DishOptionGroup] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DishOptionGroup_Selections] CHECK ([MinSelections] >= 0 AND [MinSelections] <= [MaxSelections] AND [MaxSelections] > 0),
        CONSTRAINT [FK_DishOptionGroup_Dish_DishId] FOREIGN KEY ([DishId]) REFERENCES [Dish] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [DishVariant] (
        [Id] int NOT NULL IDENTITY,
        [DishId] int NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [NormalizedName] nvarchar(100) NOT NULL,
        [Price] decimal(18,2) NOT NULL,
        [PortionQuantity] decimal(18,3) NULL,
        [PortionUnit] int NULL,
        [IsActive] bit NOT NULL,
        [IsAvailable] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_DishVariant] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DishVariant_Portion] CHECK (([PortionQuantity] IS NULL AND [PortionUnit] IS NULL) OR ([PortionQuantity] IS NOT NULL AND [PortionUnit] IS NOT NULL AND [PortionQuantity] > 0)),
        CONSTRAINT [CK_DishVariant_PortionUnit] CHECK ([PortionUnit] IS NULL OR [PortionUnit] BETWEEN 0 AND 2),
        CONSTRAINT [CK_DishVariant_Price] CHECK ([Price] > 0),
        CONSTRAINT [FK_DishVariant_Dish_DishId] FOREIGN KEY ([DishId]) REFERENCES [Dish] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [DishOption] (
        [Id] int NOT NULL IDENTITY,
        [DishOptionGroupId] int NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [AdditionalPrice] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [IsAvailable] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_DishOption] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DishOption_Price] CHECK ([AdditionalPrice] >= 0),
        CONSTRAINT [FK_DishOption_DishOptionGroup_DishOptionGroupId] FOREIGN KEY ([DishOptionGroupId]) REFERENCES [DishOptionGroup] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [CartItem] (
        [Id] int NOT NULL IDENTITY,
        [CartId] int NOT NULL,
        [DishVariantId] int NOT NULL,
        [Quantity] int NOT NULL,
        [SpecialInstructions] nvarchar(1000) NULL,
        CONSTRAINT [PK_CartItem] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CartItem_Quantity] CHECK ([Quantity] BETWEEN 1 AND 99),
        CONSTRAINT [FK_CartItem_Cart_CartId] FOREIGN KEY ([CartId]) REFERENCES [Cart] ([Id]),
        CONSTRAINT [FK_CartItem_DishVariant_DishVariantId] FOREIGN KEY ([DishVariantId]) REFERENCES [DishVariant] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [OrderItem] (
        [Id] int NOT NULL IDENTITY,
        [OrderId] int NOT NULL,
        [DishVariantId] int NOT NULL,
        [DishName] nvarchar(150) NOT NULL,
        [VariantName] nvarchar(100) NOT NULL,
        [BaseUnitPrice] decimal(18,2) NOT NULL,
        [OptionsUnitPrice] decimal(18,2) NOT NULL,
        [Quantity] int NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        [SpecialInstructions] nvarchar(1000) NULL,
        CONSTRAINT [PK_OrderItem] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_OrderItem_Amounts] CHECK ([BaseUnitPrice] > 0 AND [OptionsUnitPrice] >= 0 AND [LineTotal] = ([BaseUnitPrice] + [OptionsUnitPrice]) * [Quantity]),
        CONSTRAINT [CK_OrderItem_Quantity] CHECK ([Quantity] BETWEEN 1 AND 99),
        CONSTRAINT [FK_OrderItem_DishVariant_DishVariantId] FOREIGN KEY ([DishVariantId]) REFERENCES [DishVariant] ([Id]),
        CONSTRAINT [FK_OrderItem_Order_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Order] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [DishOptionAllergen] (
        [DishOptionId] int NOT NULL,
        [AllergenId] int NOT NULL,
        CONSTRAINT [PK_DishOptionAllergen] PRIMARY KEY ([DishOptionId], [AllergenId]),
        CONSTRAINT [FK_DishOptionAllergen_Allergen_AllergenId] FOREIGN KEY ([AllergenId]) REFERENCES [Allergen] ([Id]),
        CONSTRAINT [FK_DishOptionAllergen_DishOption_DishOptionId] FOREIGN KEY ([DishOptionId]) REFERENCES [DishOption] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [CartItemOption] (
        [CartItemId] int NOT NULL,
        [DishOptionId] int NOT NULL,
        CONSTRAINT [PK_CartItemOption] PRIMARY KEY ([CartItemId], [DishOptionId]),
        CONSTRAINT [FK_CartItemOption_CartItem_CartItemId] FOREIGN KEY ([CartItemId]) REFERENCES [CartItem] ([Id]),
        CONSTRAINT [FK_CartItemOption_DishOption_DishOptionId] FOREIGN KEY ([DishOptionId]) REFERENCES [DishOption] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE TABLE [OrderItemOption] (
        [Id] int NOT NULL IDENTITY,
        [OrderItemId] int NOT NULL,
        [DishOptionId] int NOT NULL,
        [NameSnapshot] nvarchar(150) NOT NULL,
        [AdditionalPrice] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_OrderItemOption] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_OrderItemOption_Price] CHECK ([AdditionalPrice] >= 0),
        CONSTRAINT [FK_OrderItemOption_DishOption_DishOptionId] FOREIGN KEY ([DishOptionId]) REFERENCES [DishOption] ([Id]),
        CONSTRAINT [FK_OrderItemOption_OrderItem_OrderItemId] FOREIGN KEY ([OrderItemId]) REFERENCES [OrderItem] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]) WHERE [NormalizedEmail] IS NOT NULL AND [NormalizedEmail] <> N''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Allergen_Code] ON [Allergen] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_AuditLog_ActorUserId_CreatedAtUtc] ON [AuditLog] ([ActorUserId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_AuditLog_EntityType_EntityId_CreatedAtUtc] ON [AuditLog] ([EntityType], [EntityId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_Cart_RestaurantId] ON [Cart] ([RestaurantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Cart_UserId] ON [Cart] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_CartItem_CartId] ON [CartItem] ([CartId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_CartItem_DishVariantId] ON [CartItem] ([DishVariantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_CartItemOption_DishOptionId] ON [CartItemOption] ([DishOptionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_City_NormalizedName] ON [City] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_CourierApprovalHistory_ChangedByUserId] ON [CourierApprovalHistory] ([ChangedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_CourierApprovalHistory_CourierId_ChangedAtUtc] ON [CourierApprovalHistory] ([CourierId], [ChangedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_CourierDeliveryArea_DeliveryAreaId] ON [CourierDeliveryArea] ([DeliveryAreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CuisineType_NormalizedName] ON [CuisineType] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_CustomerAddress_DeliveryAreaId] ON [CustomerAddress] ([DeliveryAreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CustomerAddress_UserId] ON [CustomerAddress] ([UserId]) WHERE [IsDefault] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Delivery_CourierId] ON [Delivery] ([CourierId]) WHERE [Status] IN (1, 2)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_Delivery_DeliveryAreaId] ON [Delivery] ([DeliveryAreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Delivery_OrderId] ON [Delivery] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DeliveryArea_CityId_NormalizedName] ON [DeliveryArea] ([CityId], [NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_DeliveryAssignmentHistory_CourierId] ON [DeliveryAssignmentHistory] ([CourierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_DeliveryAssignmentHistory_DeliveryId] ON [DeliveryAssignmentHistory] ([DeliveryId]) WHERE [ReleasedAtUtc] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_DeliveryStatusHistory_ChangedByUserId] ON [DeliveryStatusHistory] ([ChangedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_DeliveryStatusHistory_DeliveryId_ChangedAtUtc] ON [DeliveryStatusHistory] ([DeliveryId], [ChangedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_Dish_MenuCategoryId_DisplayOrder] ON [Dish] ([MenuCategoryId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_DishAllergen_AllergenId] ON [DishAllergen] ([AllergenId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_DishOption_DishOptionGroupId] ON [DishOption] ([DishOptionGroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_DishOptionAllergen_AllergenId] ON [DishOptionAllergen] ([AllergenId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_DishOptionGroup_DishId] ON [DishOptionGroup] ([DishId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DishVariant_DishId_NormalizedName] ON [DishVariant] ([DishId], [NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_Menu_RestaurantId_DisplayOrder] ON [Menu] ([RestaurantId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MenuCategory_MenuId_NormalizedName] ON [MenuCategory] ([MenuId], [NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_Notification_OrderId] ON [Notification] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_Notification_RecipientUserId_CreatedAtUtc] ON [Notification] ([RecipientUserId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_Notification_SupportTicketId] ON [Notification] ([SupportTicketId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Notification_Unread] ON [Notification] ([RecipientUserId], [CreatedAtUtc]) WHERE [ReadAtUtc] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Order_CheckoutToken] ON [Order] ([CheckoutToken]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_Order_CustomerId_CreatedAtUtc] ON [Order] ([CustomerId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Order_OrderNumber] ON [Order] ([OrderNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_Order_RestaurantId_Status_CreatedAtUtc] ON [Order] ([RestaurantId], [Status], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_OrderDeliveryAddress_DeliveryAreaId] ON [OrderDeliveryAddress] ([DeliveryAreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_OrderItem_DishVariantId] ON [OrderItem] ([DishVariantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_OrderItem_OrderId] ON [OrderItem] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_OrderItemOption_DishOptionId] ON [OrderItemOption] ([DishOptionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OrderItemOption_OrderItemId_DishOptionId] ON [OrderItemOption] ([OrderItemId], [DishOptionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_OrderStatusHistory_ChangedByUserId] ON [OrderStatusHistory] ([ChangedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_OrderStatusHistory_OrderId_ChangedAtUtc] ON [OrderStatusHistory] ([OrderId], [ChangedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_Payment_CollectedByUserId] ON [Payment] ([CollectedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Payment_OrderId] ON [Payment] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_Restaurant_CityId] ON [Restaurant] ([CityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Restaurant_Slug] ON [Restaurant] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_RestaurantApprovalHistory_ChangedByUserId] ON [RestaurantApprovalHistory] ([ChangedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_RestaurantApprovalHistory_RestaurantId_ChangedAtUtc] ON [RestaurantApprovalHistory] ([RestaurantId], [ChangedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_RestaurantCuisineType_CuisineTypeId] ON [RestaurantCuisineType] ([CuisineTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_RestaurantDeliveryArea_DeliveryAreaId] ON [RestaurantDeliveryArea] ([DeliveryAreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RestaurantScheduleException_RestaurantId_Date] ON [RestaurantScheduleException] ([RestaurantId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_RestaurantScheduleExceptionPeriod_RestaurantScheduleExceptionId] ON [RestaurantScheduleExceptionPeriod] ([RestaurantScheduleExceptionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_RestaurantStaff_UserId] ON [RestaurantStaff] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_RestaurantWorkingPeriod_RestaurantId_DayOfWeek] ON [RestaurantWorkingPeriod] ([RestaurantId], [DayOfWeek]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Review_OrderId] ON [Review] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_ReviewReply_AuthorUserId] ON [ReviewReply] ([AuthorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_SupportTicket_AssignedAdminId] ON [SupportTicket] ([AssignedAdminId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_SupportTicket_CreatedByUserId_CreatedAtUtc] ON [SupportTicket] ([CreatedByUserId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_SupportTicket_OrderId] ON [SupportTicket] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_SupportTicket_Status_UpdatedAtUtc] ON [SupportTicket] ([Status], [UpdatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_SupportTicketMessage_AuthorUserId] ON [SupportTicketMessage] ([AuthorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    CREATE INDEX [IX_SupportTicketMessage_SupportTicketId_CreatedAtUtc] ON [SupportTicketMessage] ([SupportTicketId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114175432_AddInitialBusinessSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261114175432_AddInitialBusinessSchema', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205125517_ExpandRestaurantOwner'
)
BEGIN
    ALTER TABLE [Restaurant] ADD [OwnerId] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205125517_ExpandRestaurantOwner'
)
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Restaurant_OwnerId] ON [Restaurant] ([OwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205125517_ExpandRestaurantOwner'
)
BEGIN
    ALTER TABLE [Restaurant] ADD CONSTRAINT [FK_Restaurant_AspNetUsers_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [AspNetUsers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205125517_ExpandRestaurantOwner'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205125517_ExpandRestaurantOwner', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205131444_ExpandRestaurantDeliveryFee'
)
BEGIN
    ALTER TABLE [Restaurant] ADD [DeliveryFee] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205131444_ExpandRestaurantDeliveryFee'
)
BEGIN
    EXEC(N'ALTER TABLE [Restaurant] ADD CONSTRAINT [CK_Restaurant_DeliveryFee] CHECK ([DeliveryFee] IS NULL OR [DeliveryFee] BETWEEN 0 AND 99.99)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205131444_ExpandRestaurantDeliveryFee'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205131444_ExpandRestaurantDeliveryFee', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134418_ExpandCategoryRestaurant'
)
BEGIN
    ALTER TABLE [MenuCategory] ADD [RestaurantId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134418_ExpandCategoryRestaurant'
)
BEGIN
    CREATE INDEX [IX_MenuCategory_RestaurantId] ON [MenuCategory] ([RestaurantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134418_ExpandCategoryRestaurant'
)
BEGIN
    ALTER TABLE [MenuCategory] ADD CONSTRAINT [FK_MenuCategory_Restaurant_RestaurantId] FOREIGN KEY ([RestaurantId]) REFERENCES [Restaurant] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134418_ExpandCategoryRestaurant'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205134418_ExpandCategoryRestaurant', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134824_ExpandDishPriceAndPortion'
)
BEGIN
    ALTER TABLE [Dish] ADD [PortionText] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134824_ExpandDishPriceAndPortion'
)
BEGIN
    ALTER TABLE [Dish] ADD [Price] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134824_ExpandDishPriceAndPortion'
)
BEGIN
    EXEC(N'ALTER TABLE [Dish] ADD CONSTRAINT [CK_Dish_PortionText] CHECK ([PortionText] IS NULL OR LEN(LTRIM(RTRIM([PortionText]))) BETWEEN 1 AND 50)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134824_ExpandDishPriceAndPortion'
)
BEGIN
    EXEC(N'ALTER TABLE [Dish] ADD CONSTRAINT [CK_Dish_Price] CHECK ([Price] IS NULL OR [Price] BETWEEN 0.01 AND 999.99)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134824_ExpandDishPriceAndPortion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205134824_ExpandDishPriceAndPortion', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134933_ExpandRestaurantPhysicalArea'
)
BEGIN
    ALTER TABLE [Restaurant] ADD [DeliveryAreaId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134933_ExpandRestaurantPhysicalArea'
)
BEGIN
    CREATE INDEX [IX_Restaurant_DeliveryAreaId] ON [Restaurant] ([DeliveryAreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134933_ExpandRestaurantPhysicalArea'
)
BEGIN
    ALTER TABLE [Restaurant] ADD CONSTRAINT [FK_Restaurant_DeliveryArea_DeliveryAreaId] FOREIGN KEY ([DeliveryAreaId]) REFERENCES [DeliveryArea] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205134933_ExpandRestaurantPhysicalArea'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205134933_ExpandRestaurantPhysicalArea', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135036_ExpandItemDishLinks'
)
BEGIN
    ALTER TABLE [OrderItem] ADD [DishId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135036_ExpandItemDishLinks'
)
BEGIN
    ALTER TABLE [OrderItem] ADD [UnitPrice] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135036_ExpandItemDishLinks'
)
BEGIN
    ALTER TABLE [CartItem] ADD [DishId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135036_ExpandItemDishLinks'
)
BEGIN
    CREATE INDEX [IX_OrderItem_DishId] ON [OrderItem] ([DishId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135036_ExpandItemDishLinks'
)
BEGIN
    EXEC(N'ALTER TABLE [OrderItem] ADD CONSTRAINT [CK_OrderItem_UnitPrice] CHECK ([UnitPrice] IS NULL OR [UnitPrice] > 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135036_ExpandItemDishLinks'
)
BEGIN
    CREATE INDEX [IX_CartItem_DishId] ON [CartItem] ([DishId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135036_ExpandItemDishLinks'
)
BEGIN
    ALTER TABLE [CartItem] ADD CONSTRAINT [FK_CartItem_Dish_DishId] FOREIGN KEY ([DishId]) REFERENCES [Dish] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135036_ExpandItemDishLinks'
)
BEGIN
    ALTER TABLE [OrderItem] ADD CONSTRAINT [FK_OrderItem_Dish_DishId] FOREIGN KEY ([DishId]) REFERENCES [Dish] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135036_ExpandItemDishLinks'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205135036_ExpandItemDishLinks', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135124_ExpandAccountAndCourierState'
)
BEGIN
    ALTER TABLE [CourierProfile] ADD [IsActive] bit NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135124_ExpandAccountAndCourierState'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [IsBlockPending] bit NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135124_ExpandAccountAndCourierState'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205135124_ExpandAccountAndCourierState', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135240_ExpandAssignmentActors'
)
BEGIN
    ALTER TABLE [DeliveryAssignmentHistory] ADD [AssignedByUserId] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135240_ExpandAssignmentActors'
)
BEGIN
    ALTER TABLE [DeliveryAssignmentHistory] ADD [ReleasedByUserId] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135240_ExpandAssignmentActors'
)
BEGIN
    CREATE NONCLUSTERED INDEX [IX_DeliveryAssignmentHistory_AssignedByUserId] ON [DeliveryAssignmentHistory] ([AssignedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135240_ExpandAssignmentActors'
)
BEGIN
    CREATE NONCLUSTERED INDEX [IX_DeliveryAssignmentHistory_ReleasedByUserId] ON [DeliveryAssignmentHistory] ([ReleasedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135240_ExpandAssignmentActors'
)
BEGIN
    EXEC(N'ALTER TABLE [DeliveryAssignmentHistory] ADD CONSTRAINT [CK_DeliveryAssignmentHistory_ReleaseActor] CHECK ([ReleasedByUserId] IS NULL OR [ReleasedAtUtc] IS NOT NULL)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135240_ExpandAssignmentActors'
)
BEGIN
    ALTER TABLE [DeliveryAssignmentHistory] ADD CONSTRAINT [FK_DeliveryAssignmentHistory_AspNetUsers_AssignedByUserId] FOREIGN KEY ([AssignedByUserId]) REFERENCES [AspNetUsers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135240_ExpandAssignmentActors'
)
BEGIN
    ALTER TABLE [DeliveryAssignmentHistory] ADD CONSTRAINT [FK_DeliveryAssignmentHistory_AspNetUsers_ReleasedByUserId] FOREIGN KEY ([ReleasedByUserId]) REFERENCES [AspNetUsers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205135240_ExpandAssignmentActors'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205135240_ExpandAssignmentActors', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205145924_AppendInDeliveryStatus'
)
BEGIN
    ALTER TABLE [OrderStatusHistory] DROP CONSTRAINT [CK_OrderStatusHistory_FromStatus];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205145924_AppendInDeliveryStatus'
)
BEGIN
    ALTER TABLE [OrderStatusHistory] DROP CONSTRAINT [CK_OrderStatusHistory_ToStatus];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205145924_AppendInDeliveryStatus'
)
BEGIN
    ALTER TABLE [Order] DROP CONSTRAINT [CK_Order_Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205145924_AppendInDeliveryStatus'
)
BEGIN
    EXEC(N'ALTER TABLE [OrderStatusHistory] ADD CONSTRAINT [CK_OrderStatusHistory_FromStatus] CHECK ([FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 9)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205145924_AppendInDeliveryStatus'
)
BEGIN
    EXEC(N'ALTER TABLE [OrderStatusHistory] ADD CONSTRAINT [CK_OrderStatusHistory_ToStatus] CHECK ([ToStatus] BETWEEN 0 AND 9)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205145924_AppendInDeliveryStatus'
)
BEGIN
    EXEC(N'ALTER TABLE [Order] ADD CONSTRAINT [CK_Order_Status] CHECK ([Status] BETWEEN 0 AND 9)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205145924_AppendInDeliveryStatus'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205145924_AppendInDeliveryStatus', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    IF EXISTS (SELECT 1 FROM [dbo].[Allergen] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [Allergen] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[AuditLog] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [AuditLog] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[Cart] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [Cart] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[CartItem] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [CartItem] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[CartItemOption] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [CartItemOption] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[City] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [City] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[CourierApprovalHistory] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [CourierApprovalHistory] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[CourierDeliveryArea] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [CourierDeliveryArea] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[CourierProfile] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [CourierProfile] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[CuisineType] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [CuisineType] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[CustomerAddress] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [CustomerAddress] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[Delivery] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [Delivery] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[DeliveryArea] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [DeliveryArea] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[DeliveryAssignmentHistory] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [DeliveryAssignmentHistory] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[DeliveryStatusHistory] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [DeliveryStatusHistory] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[Dish] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [Dish] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[DishAllergen] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [DishAllergen] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[DishOption] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [DishOption] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[DishOptionAllergen] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [DishOptionAllergen] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[DishOptionGroup] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [DishOptionGroup] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[DishVariant] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [DishVariant] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[Menu] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [Menu] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[MenuCategory] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [MenuCategory] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[Notification] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [Notification] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[Order] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [Order] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[OrderDeliveryAddress] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [OrderDeliveryAddress] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[OrderItem] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [OrderItem] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[OrderItemOption] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [OrderItemOption] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[OrderStatusHistory] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [OrderStatusHistory] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[Payment] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [Payment] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[Restaurant] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [Restaurant] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[RestaurantApprovalHistory] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [RestaurantApprovalHistory] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[RestaurantCuisineType] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [RestaurantCuisineType] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[RestaurantDeliveryArea] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [RestaurantDeliveryArea] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[RestaurantScheduleException] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [RestaurantScheduleException] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[RestaurantScheduleExceptionPeriod] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [RestaurantScheduleExceptionPeriod] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[RestaurantStaff] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [RestaurantStaff] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[RestaurantWorkingPeriod] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [RestaurantWorkingPeriod] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[Review] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [Review] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[ReviewReply] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [ReviewReply] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[SupportTicket] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [SupportTicket] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[SupportTicketMessage] WITH (TABLOCKX, HOLDLOCK))
        THROW 51020, N'Simplification refused: [SupportTicketMessage] contains business data. Approve a specific mapping/retention strategy before contract. No business data was removed.', 1;
    IF EXISTS (SELECT 1 FROM [dbo].[AspNetUsers] WITH (UPDLOCK, HOLDLOCK)
        WHERE DATALENGTH([FirstName]) > 100 OR DATALENGTH([LastName]) > 100)
        THROW 51022, N'Simplification refused: Identity names exceed the approved 50-character storage. Approve remediation; no account was truncated.', 1;
    -- Explicit user-approved initialization: preserve all existing non-NULL flags and IsActive.
    UPDATE [dbo].[AspNetUsers] SET [IsBlockPending] = 0 WHERE [IsBlockPending] IS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [CartItem] DROP CONSTRAINT [FK_CartItem_DishVariant_DishVariantId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [DeliveryArea] DROP CONSTRAINT [FK_DeliveryArea_City_CityId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [MenuCategory] DROP CONSTRAINT [FK_MenuCategory_Menu_MenuId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [OrderItem] DROP CONSTRAINT [FK_OrderItem_DishVariant_DishVariantId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [Restaurant] DROP CONSTRAINT [FK_Restaurant_City_CityId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [AuditLog];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [CartItemOption];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [City];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [DishAllergen];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [DishOptionAllergen];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [DishVariant];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [Menu];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [Notification];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [OrderItemOption];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [RestaurantCuisineType];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [RestaurantScheduleExceptionPeriod];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [RestaurantStaff];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [ReviewReply];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [SupportTicketMessage];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [Allergen];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [DishOption];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [CuisineType];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [RestaurantScheduleException];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [Review];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [SupportTicket];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP TABLE [DishOptionGroup];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP INDEX [IX_RestaurantWorkingPeriod_RestaurantId_DayOfWeek] ON [RestaurantWorkingPeriod];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [RestaurantWorkingPeriod] DROP CONSTRAINT [CK_RestaurantWorkingPeriod_Period];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [RestaurantDeliveryArea] DROP CONSTRAINT [CK_RestaurantDeliveryArea_Fee];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP INDEX [IX_Restaurant_CityId] ON [Restaurant];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP INDEX [IX_Restaurant_OwnerId] ON [Restaurant];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [Restaurant] DROP CONSTRAINT [CK_Restaurant_DeliveryFee];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [Restaurant] DROP CONSTRAINT [CK_Restaurant_MinimumOrder];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [Restaurant] DROP CONSTRAINT [CK_Restaurant_Preparation];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP INDEX [IX_OrderItem_DishVariantId] ON [OrderItem];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [OrderItem] DROP CONSTRAINT [CK_OrderItem_Amounts];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [OrderItem] DROP CONSTRAINT [CK_OrderItem_UnitPrice];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP INDEX [IX_MenuCategory_MenuId_NormalizedName] ON [MenuCategory];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP INDEX [IX_MenuCategory_RestaurantId] ON [MenuCategory];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [Dish] DROP CONSTRAINT [CK_Dish_PortionText];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    ALTER TABLE [Dish] DROP CONSTRAINT [CK_Dish_Price];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP INDEX [IX_DeliveryArea_CityId_NormalizedName] ON [DeliveryArea];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP INDEX [IX_CustomerAddress_UserId] ON [CustomerAddress];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP INDEX [IX_CartItem_DishVariantId] ON [CartItem];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RestaurantWorkingPeriod]') AND [c].[name] = N'ClosesNextDay');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [RestaurantWorkingPeriod] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [RestaurantWorkingPeriod] DROP COLUMN [ClosesNextDay];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RestaurantDeliveryArea]') AND [c].[name] = N'DeliveryFee');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [RestaurantDeliveryArea] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [RestaurantDeliveryArea] DROP COLUMN [DeliveryFee];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Restaurant]') AND [c].[name] = N'CityId');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [Restaurant] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [Restaurant] DROP COLUMN [CityId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Restaurant]') AND [c].[name] = N'EstimatedPreparationMinutes');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [Restaurant] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [Restaurant] DROP COLUMN [EstimatedPreparationMinutes];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Restaurant]') AND [c].[name] = N'MinimumOrderAmount');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [Restaurant] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [Restaurant] DROP COLUMN [MinimumOrderAmount];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[OrderItem]') AND [c].[name] = N'BaseUnitPrice');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [OrderItem] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [OrderItem] DROP COLUMN [BaseUnitPrice];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[OrderItem]') AND [c].[name] = N'DishVariantId');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [OrderItem] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [OrderItem] DROP COLUMN [DishVariantId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var7 nvarchar(max);
    SELECT @var7 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[OrderItem]') AND [c].[name] = N'OptionsUnitPrice');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [OrderItem] DROP CONSTRAINT ' + @var7 + ';');
    ALTER TABLE [OrderItem] DROP COLUMN [OptionsUnitPrice];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var8 nvarchar(max);
    SELECT @var8 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[OrderItem]') AND [c].[name] = N'SpecialInstructions');
    IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [OrderItem] DROP CONSTRAINT ' + @var8 + ';');
    ALTER TABLE [OrderItem] DROP COLUMN [SpecialInstructions];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var9 nvarchar(max);
    SELECT @var9 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[OrderItem]') AND [c].[name] = N'VariantName');
    IF @var9 IS NOT NULL EXEC(N'ALTER TABLE [OrderItem] DROP CONSTRAINT ' + @var9 + ';');
    ALTER TABLE [OrderItem] DROP COLUMN [VariantName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var10 nvarchar(max);
    SELECT @var10 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Order]') AND [c].[name] = N'EstimatedReadyAtUtc');
    IF @var10 IS NOT NULL EXEC(N'ALTER TABLE [Order] DROP CONSTRAINT ' + @var10 + ';');
    ALTER TABLE [Order] DROP COLUMN [EstimatedReadyAtUtc];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var11 nvarchar(max);
    SELECT @var11 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[MenuCategory]') AND [c].[name] = N'MenuId');
    IF @var11 IS NOT NULL EXEC(N'ALTER TABLE [MenuCategory] DROP CONSTRAINT ' + @var11 + ';');
    ALTER TABLE [MenuCategory] DROP COLUMN [MenuId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var12 nvarchar(max);
    SELECT @var12 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[DeliveryArea]') AND [c].[name] = N'CityId');
    IF @var12 IS NOT NULL EXEC(N'ALTER TABLE [DeliveryArea] DROP CONSTRAINT ' + @var12 + ';');
    ALTER TABLE [DeliveryArea] DROP COLUMN [CityId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var13 nvarchar(max);
    SELECT @var13 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CustomerAddress]') AND [c].[name] = N'Building');
    IF @var13 IS NOT NULL EXEC(N'ALTER TABLE [CustomerAddress] DROP CONSTRAINT ' + @var13 + ';');
    ALTER TABLE [CustomerAddress] DROP COLUMN [Building];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var14 nvarchar(max);
    SELECT @var14 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CustomerAddress]') AND [c].[name] = N'IsDefault');
    IF @var14 IS NOT NULL EXEC(N'ALTER TABLE [CustomerAddress] DROP CONSTRAINT ' + @var14 + ';');
    ALTER TABLE [CustomerAddress] DROP COLUMN [IsDefault];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var15 nvarchar(max);
    SELECT @var15 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CustomerAddress]') AND [c].[name] = N'Label');
    IF @var15 IS NOT NULL EXEC(N'ALTER TABLE [CustomerAddress] DROP CONSTRAINT ' + @var15 + ';');
    ALTER TABLE [CustomerAddress] DROP COLUMN [Label];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var16 nvarchar(max);
    SELECT @var16 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CartItem]') AND [c].[name] = N'DishVariantId');
    IF @var16 IS NOT NULL EXEC(N'ALTER TABLE [CartItem] DROP CONSTRAINT ' + @var16 + ';');
    ALTER TABLE [CartItem] DROP COLUMN [DishVariantId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var17 nvarchar(max);
    SELECT @var17 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CartItem]') AND [c].[name] = N'SpecialInstructions');
    IF @var17 IS NOT NULL EXEC(N'ALTER TABLE [CartItem] DROP CONSTRAINT ' + @var17 + ';');
    ALTER TABLE [CartItem] DROP COLUMN [SpecialInstructions];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var18 nvarchar(max);
    SELECT @var18 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Restaurant]') AND [c].[name] = N'OwnerId');
    IF @var18 IS NOT NULL EXEC(N'ALTER TABLE [Restaurant] DROP CONSTRAINT ' + @var18 + ';');
    ALTER TABLE [Restaurant] ALTER COLUMN [OwnerId] nvarchar(450) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var19 nvarchar(max);
    SELECT @var19 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Restaurant]') AND [c].[name] = N'Name');
    IF @var19 IS NOT NULL EXEC(N'ALTER TABLE [Restaurant] DROP CONSTRAINT ' + @var19 + ';');
    ALTER TABLE [Restaurant] ALTER COLUMN [Name] nvarchar(100) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var20 nvarchar(max);
    SELECT @var20 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Restaurant]') AND [c].[name] = N'Description');
    IF @var20 IS NOT NULL EXEC(N'ALTER TABLE [Restaurant] DROP CONSTRAINT ' + @var20 + ';');
    ALTER TABLE [Restaurant] ALTER COLUMN [Description] nvarchar(1000) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var21 nvarchar(max);
    SELECT @var21 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Restaurant]') AND [c].[name] = N'DeliveryFee');
    IF @var21 IS NOT NULL EXEC(N'ALTER TABLE [Restaurant] DROP CONSTRAINT ' + @var21 + ';');
    ALTER TABLE [Restaurant] ALTER COLUMN [DeliveryFee] decimal(18,2) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP INDEX [IX_Restaurant_DeliveryAreaId] ON [Restaurant];
    DECLARE @var22 nvarchar(max);
    SELECT @var22 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Restaurant]') AND [c].[name] = N'DeliveryAreaId');
    IF @var22 IS NOT NULL EXEC(N'ALTER TABLE [Restaurant] DROP CONSTRAINT ' + @var22 + ';');
    ALTER TABLE [Restaurant] ALTER COLUMN [DeliveryAreaId] int NOT NULL;
    CREATE INDEX [IX_Restaurant_DeliveryAreaId] ON [Restaurant] ([DeliveryAreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var23 nvarchar(max);
    SELECT @var23 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[OrderItem]') AND [c].[name] = N'UnitPrice');
    IF @var23 IS NOT NULL EXEC(N'ALTER TABLE [OrderItem] DROP CONSTRAINT ' + @var23 + ';');
    ALTER TABLE [OrderItem] ALTER COLUMN [UnitPrice] decimal(18,2) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP INDEX [IX_OrderItem_DishId] ON [OrderItem];
    DECLARE @var24 nvarchar(max);
    SELECT @var24 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[OrderItem]') AND [c].[name] = N'DishId');
    IF @var24 IS NOT NULL EXEC(N'ALTER TABLE [OrderItem] DROP CONSTRAINT ' + @var24 + ';');
    ALTER TABLE [OrderItem] ALTER COLUMN [DishId] int NOT NULL;
    CREATE INDEX [IX_OrderItem_DishId] ON [OrderItem] ([DishId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var25 nvarchar(max);
    SELECT @var25 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[MenuCategory]') AND [c].[name] = N'RestaurantId');
    IF @var25 IS NOT NULL EXEC(N'ALTER TABLE [MenuCategory] DROP CONSTRAINT ' + @var25 + ';');
    ALTER TABLE [MenuCategory] ALTER COLUMN [RestaurantId] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var26 nvarchar(max);
    SELECT @var26 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[MenuCategory]') AND [c].[name] = N'NormalizedName');
    IF @var26 IS NOT NULL EXEC(N'ALTER TABLE [MenuCategory] DROP CONSTRAINT ' + @var26 + ';');
    ALTER TABLE [MenuCategory] ALTER COLUMN [NormalizedName] nvarchar(50) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var27 nvarchar(max);
    SELECT @var27 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[MenuCategory]') AND [c].[name] = N'Name');
    IF @var27 IS NOT NULL EXEC(N'ALTER TABLE [MenuCategory] DROP CONSTRAINT ' + @var27 + ';');
    ALTER TABLE [MenuCategory] ALTER COLUMN [Name] nvarchar(50) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var28 nvarchar(max);
    SELECT @var28 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Dish]') AND [c].[name] = N'Price');
    IF @var28 IS NOT NULL EXEC(N'ALTER TABLE [Dish] DROP CONSTRAINT ' + @var28 + ';');
    ALTER TABLE [Dish] ALTER COLUMN [Price] decimal(18,2) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var29 nvarchar(max);
    SELECT @var29 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Dish]') AND [c].[name] = N'PortionText');
    IF @var29 IS NOT NULL EXEC(N'ALTER TABLE [Dish] DROP CONSTRAINT ' + @var29 + ';');
    ALTER TABLE [Dish] ALTER COLUMN [PortionText] nvarchar(50) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var30 nvarchar(max);
    SELECT @var30 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Dish]') AND [c].[name] = N'Name');
    IF @var30 IS NOT NULL EXEC(N'ALTER TABLE [Dish] DROP CONSTRAINT ' + @var30 + ';');
    ALTER TABLE [Dish] ALTER COLUMN [Name] nvarchar(100) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var31 nvarchar(max);
    SELECT @var31 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Dish]') AND [c].[name] = N'ImagePath');
    IF @var31 IS NOT NULL EXEC(N'ALTER TABLE [Dish] DROP CONSTRAINT ' + @var31 + ';');
    ALTER TABLE [Dish] ALTER COLUMN [ImagePath] nvarchar(2048) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var32 nvarchar(max);
    SELECT @var32 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Dish]') AND [c].[name] = N'Description');
    IF @var32 IS NOT NULL EXEC(N'ALTER TABLE [Dish] DROP CONSTRAINT ' + @var32 + ';');
    ALTER TABLE [Dish] ALTER COLUMN [Description] nvarchar(1000) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var33 nvarchar(max);
    SELECT @var33 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CustomerAddress]') AND [c].[name] = N'StreetAddress');
    IF @var33 IS NOT NULL EXEC(N'ALTER TABLE [CustomerAddress] DROP CONSTRAINT ' + @var33 + ';');
    ALTER TABLE [CustomerAddress] ALTER COLUMN [StreetAddress] nvarchar(200) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var34 nvarchar(max);
    SELECT @var34 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CustomerAddress]') AND [c].[name] = N'Floor');
    IF @var34 IS NOT NULL EXEC(N'ALTER TABLE [CustomerAddress] DROP CONSTRAINT ' + @var34 + ';');
    ALTER TABLE [CustomerAddress] ALTER COLUMN [Floor] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var35 nvarchar(max);
    SELECT @var35 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CustomerAddress]') AND [c].[name] = N'Entrance');
    IF @var35 IS NOT NULL EXEC(N'ALTER TABLE [CustomerAddress] DROP CONSTRAINT ' + @var35 + ';');
    ALTER TABLE [CustomerAddress] ALTER COLUMN [Entrance] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var36 nvarchar(max);
    SELECT @var36 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CustomerAddress]') AND [c].[name] = N'DeliveryInstructions');
    IF @var36 IS NOT NULL EXEC(N'ALTER TABLE [CustomerAddress] DROP CONSTRAINT ' + @var36 + ';');
    ALTER TABLE [CustomerAddress] ALTER COLUMN [DeliveryInstructions] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var37 nvarchar(max);
    SELECT @var37 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CustomerAddress]') AND [c].[name] = N'Apartment');
    IF @var37 IS NOT NULL EXEC(N'ALTER TABLE [CustomerAddress] DROP CONSTRAINT ' + @var37 + ';');
    ALTER TABLE [CustomerAddress] ALTER COLUMN [Apartment] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var38 nvarchar(max);
    SELECT @var38 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CourierProfile]') AND [c].[name] = N'IsActive');
    IF @var38 IS NOT NULL EXEC(N'ALTER TABLE [CourierProfile] DROP CONSTRAINT ' + @var38 + ';');
    EXEC(N'UPDATE [CourierProfile] SET [IsActive] = CAST(1 AS bit) WHERE [IsActive] IS NULL');
    ALTER TABLE [CourierProfile] ALTER COLUMN [IsActive] bit NOT NULL;
    ALTER TABLE [CourierProfile] ADD DEFAULT CAST(1 AS bit) FOR [IsActive];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DROP INDEX [IX_CartItem_DishId] ON [CartItem];
    DECLARE @var39 nvarchar(max);
    SELECT @var39 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CartItem]') AND [c].[name] = N'DishId');
    IF @var39 IS NOT NULL EXEC(N'ALTER TABLE [CartItem] DROP CONSTRAINT ' + @var39 + ';');
    ALTER TABLE [CartItem] ALTER COLUMN [DishId] int NOT NULL;
    CREATE INDEX [IX_CartItem_DishId] ON [CartItem] ([DishId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var40 nvarchar(max);
    SELECT @var40 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[AspNetUsers]') AND [c].[name] = N'LastName');
    IF @var40 IS NOT NULL EXEC(N'ALTER TABLE [AspNetUsers] DROP CONSTRAINT ' + @var40 + ';');
    ALTER TABLE [AspNetUsers] ALTER COLUMN [LastName] nvarchar(50) NOT NULL;
    ALTER TABLE [AspNetUsers] ADD DEFAULT N'' FOR [LastName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var41 nvarchar(max);
    SELECT @var41 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[AspNetUsers]') AND [c].[name] = N'IsBlockPending');
    IF @var41 IS NOT NULL EXEC(N'ALTER TABLE [AspNetUsers] DROP CONSTRAINT ' + @var41 + ';');
    EXEC(N'UPDATE [AspNetUsers] SET [IsBlockPending] = CAST(0 AS bit) WHERE [IsBlockPending] IS NULL');
    ALTER TABLE [AspNetUsers] ALTER COLUMN [IsBlockPending] bit NOT NULL;
    ALTER TABLE [AspNetUsers] ADD DEFAULT CAST(0 AS bit) FOR [IsBlockPending];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    DECLARE @var42 nvarchar(max);
    SELECT @var42 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[AspNetUsers]') AND [c].[name] = N'FirstName');
    IF @var42 IS NOT NULL EXEC(N'ALTER TABLE [AspNetUsers] DROP CONSTRAINT ' + @var42 + ';');
    ALTER TABLE [AspNetUsers] ALTER COLUMN [FirstName] nvarchar(50) NOT NULL;
    ALTER TABLE [AspNetUsers] ADD DEFAULT N'' FOR [FirstName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RestaurantWorkingPeriod_RestaurantId_DayOfWeek] ON [RestaurantWorkingPeriod] ([RestaurantId], [DayOfWeek]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    EXEC(N'ALTER TABLE [RestaurantWorkingPeriod] ADD CONSTRAINT [CK_RestaurantWorkingPeriod_Period] CHECK ([ClosesAt] > [OpensAt])');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Restaurant_OwnerId] ON [Restaurant] ([OwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    EXEC(N'ALTER TABLE [Restaurant] ADD CONSTRAINT [CK_Restaurant_DeliveryFee] CHECK ([DeliveryFee] BETWEEN 0 AND 99.99)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    EXEC(N'ALTER TABLE [OrderItem] ADD CONSTRAINT [CK_OrderItem_Amounts] CHECK ([UnitPrice] > 0 AND [LineTotal] = [UnitPrice] * [Quantity])');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MenuCategory_RestaurantId_NormalizedName] ON [MenuCategory] ([RestaurantId], [NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    EXEC(N'ALTER TABLE [Dish] ADD CONSTRAINT [CK_Dish_PortionText] CHECK (LEN(LTRIM(RTRIM([PortionText]))) BETWEEN 1 AND 50)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    EXEC(N'ALTER TABLE [Dish] ADD CONSTRAINT [CK_Dish_Price] CHECK ([Price] BETWEEN 0.01 AND 999.99)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DeliveryArea_NormalizedName] ON [DeliveryArea] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    CREATE INDEX [IX_CustomerAddress_UserId] ON [CustomerAddress] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205150248_SimplifyDatabaseContract'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205150248_SimplifyDatabaseContract', N'10.0.14');
END;

COMMIT;
GO
