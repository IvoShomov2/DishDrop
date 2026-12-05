using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DishDrop.Data.Migrations
{
    /// <inheritdoc />
    public partial class SimplifyDatabaseContract : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // No business-data mapping/retention is approved. Acquire locks in a stable
            // order and retain them through this migration transaction to prevent a race.
            migrationBuilder.Sql("""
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
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_CartItem_DishVariant_DishVariantId",
                table: "CartItem");

            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryArea_City_CityId",
                table: "DeliveryArea");

            migrationBuilder.DropForeignKey(
                name: "FK_MenuCategory_Menu_MenuId",
                table: "MenuCategory");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderItem_DishVariant_DishVariantId",
                table: "OrderItem");

            migrationBuilder.DropForeignKey(
                name: "FK_Restaurant_City_CityId",
                table: "Restaurant");

            migrationBuilder.DropTable(
                name: "AuditLog");

            migrationBuilder.DropTable(
                name: "CartItemOption");

            migrationBuilder.DropTable(
                name: "City");

            migrationBuilder.DropTable(
                name: "DishAllergen");

            migrationBuilder.DropTable(
                name: "DishOptionAllergen");

            migrationBuilder.DropTable(
                name: "DishVariant");

            migrationBuilder.DropTable(
                name: "Menu");

            migrationBuilder.DropTable(
                name: "Notification");

            migrationBuilder.DropTable(
                name: "OrderItemOption");

            migrationBuilder.DropTable(
                name: "RestaurantCuisineType");

            migrationBuilder.DropTable(
                name: "RestaurantScheduleExceptionPeriod");

            migrationBuilder.DropTable(
                name: "RestaurantStaff");

            migrationBuilder.DropTable(
                name: "ReviewReply");

            migrationBuilder.DropTable(
                name: "SupportTicketMessage");

            migrationBuilder.DropTable(
                name: "Allergen");

            migrationBuilder.DropTable(
                name: "DishOption");

            migrationBuilder.DropTable(
                name: "CuisineType");

            migrationBuilder.DropTable(
                name: "RestaurantScheduleException");

            migrationBuilder.DropTable(
                name: "Review");

            migrationBuilder.DropTable(
                name: "SupportTicket");

            migrationBuilder.DropTable(
                name: "DishOptionGroup");

            migrationBuilder.DropIndex(
                name: "IX_RestaurantWorkingPeriod_RestaurantId_DayOfWeek",
                table: "RestaurantWorkingPeriod");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RestaurantWorkingPeriod_Period",
                table: "RestaurantWorkingPeriod");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RestaurantDeliveryArea_Fee",
                table: "RestaurantDeliveryArea");

            migrationBuilder.DropIndex(
                name: "IX_Restaurant_CityId",
                table: "Restaurant");

            migrationBuilder.DropIndex(
                name: "IX_Restaurant_OwnerId",
                table: "Restaurant");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Restaurant_DeliveryFee",
                table: "Restaurant");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Restaurant_MinimumOrder",
                table: "Restaurant");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Restaurant_Preparation",
                table: "Restaurant");

            migrationBuilder.DropIndex(
                name: "IX_OrderItem_DishVariantId",
                table: "OrderItem");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderItem_Amounts",
                table: "OrderItem");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderItem_UnitPrice",
                table: "OrderItem");

            migrationBuilder.DropIndex(
                name: "IX_MenuCategory_MenuId_NormalizedName",
                table: "MenuCategory");

            migrationBuilder.DropIndex(
                name: "IX_MenuCategory_RestaurantId",
                table: "MenuCategory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Dish_PortionText",
                table: "Dish");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Dish_Price",
                table: "Dish");

            migrationBuilder.DropIndex(
                name: "IX_DeliveryArea_CityId_NormalizedName",
                table: "DeliveryArea");

            migrationBuilder.DropIndex(
                name: "IX_CustomerAddress_UserId",
                table: "CustomerAddress");

            migrationBuilder.DropIndex(
                name: "IX_CartItem_DishVariantId",
                table: "CartItem");

            migrationBuilder.DropColumn(
                name: "ClosesNextDay",
                table: "RestaurantWorkingPeriod");

            migrationBuilder.DropColumn(
                name: "DeliveryFee",
                table: "RestaurantDeliveryArea");

            migrationBuilder.DropColumn(
                name: "CityId",
                table: "Restaurant");

            migrationBuilder.DropColumn(
                name: "EstimatedPreparationMinutes",
                table: "Restaurant");

            migrationBuilder.DropColumn(
                name: "MinimumOrderAmount",
                table: "Restaurant");

            migrationBuilder.DropColumn(
                name: "BaseUnitPrice",
                table: "OrderItem");

            migrationBuilder.DropColumn(
                name: "DishVariantId",
                table: "OrderItem");

            migrationBuilder.DropColumn(
                name: "OptionsUnitPrice",
                table: "OrderItem");

            migrationBuilder.DropColumn(
                name: "SpecialInstructions",
                table: "OrderItem");

            migrationBuilder.DropColumn(
                name: "VariantName",
                table: "OrderItem");

            migrationBuilder.DropColumn(
                name: "EstimatedReadyAtUtc",
                table: "Order");

            migrationBuilder.DropColumn(
                name: "MenuId",
                table: "MenuCategory");

            migrationBuilder.DropColumn(
                name: "CityId",
                table: "DeliveryArea");

            migrationBuilder.DropColumn(
                name: "Building",
                table: "CustomerAddress");

            migrationBuilder.DropColumn(
                name: "IsDefault",
                table: "CustomerAddress");

            migrationBuilder.DropColumn(
                name: "Label",
                table: "CustomerAddress");

            migrationBuilder.DropColumn(
                name: "DishVariantId",
                table: "CartItem");

            migrationBuilder.DropColumn(
                name: "SpecialInstructions",
                table: "CartItem");

            migrationBuilder.AlterColumn<string>(
                name: "OwnerId",
                table: "Restaurant",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Restaurant",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Restaurant",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000);

            migrationBuilder.AlterColumn<decimal>(
                name: "DeliveryFee",
                table: "Restaurant",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "DeliveryAreaId",
                table: "Restaurant",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                table: "OrderItem",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "DishId",
                table: "OrderItem",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "RestaurantId",
                table: "MenuCategory",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "NormalizedName",
                table: "MenuCategory",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "MenuCategory",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<decimal>(
                name: "Price",
                table: "Dish",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PortionText",
                table: "Dish",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Dish",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<string>(
                name: "ImagePath",
                table: "Dish",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Dish",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000);

            migrationBuilder.AlterColumn<string>(
                name: "StreetAddress",
                table: "CustomerAddress",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300);

            migrationBuilder.AlterColumn<string>(
                name: "Floor",
                table: "CustomerAddress",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Entrance",
                table: "CustomerAddress",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DeliveryInstructions",
                table: "CustomerAddress",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Apartment",
                table: "CustomerAddress",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                table: "CourierProfile",
                type: "bit",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "DishId",
                table: "CartItem",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                table: "AspNetUsers",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldDefaultValue: "");

            migrationBuilder.AlterColumn<bool>(
                name: "IsBlockPending",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "AspNetUsers",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldDefaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantWorkingPeriod_RestaurantId_DayOfWeek",
                table: "RestaurantWorkingPeriod",
                columns: new[] { "RestaurantId", "DayOfWeek" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_RestaurantWorkingPeriod_Period",
                table: "RestaurantWorkingPeriod",
                sql: "[ClosesAt] > [OpensAt]");

            migrationBuilder.CreateIndex(
                name: "IX_Restaurant_OwnerId",
                table: "Restaurant",
                column: "OwnerId",
                unique: true)
                .Annotation("SqlServer:Clustered", false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Restaurant_DeliveryFee",
                table: "Restaurant",
                sql: "[DeliveryFee] BETWEEN 0 AND 99.99");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderItem_Amounts",
                table: "OrderItem",
                sql: "[UnitPrice] > 0 AND [LineTotal] = [UnitPrice] * [Quantity]");

            migrationBuilder.CreateIndex(
                name: "IX_MenuCategory_RestaurantId_NormalizedName",
                table: "MenuCategory",
                columns: new[] { "RestaurantId", "NormalizedName" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Dish_PortionText",
                table: "Dish",
                sql: "LEN(LTRIM(RTRIM([PortionText]))) BETWEEN 1 AND 50");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Dish_Price",
                table: "Dish",
                sql: "[Price] BETWEEN 0.01 AND 999.99");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryArea_NormalizedName",
                table: "DeliveryArea",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAddress_UserId",
                table: "CustomerAddress",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Recreating legacy tables/columns cannot recover their former values.
            // Do not discard data written in the new format or pretend this is recovery.
            migrationBuilder.Sql("THROW 51021, N'Automatic reversal of SimplifyDatabaseContract is refused. A separately reviewed data-preserving reverse migration is required. No schema was changed.', 1;");
        }
    }
}
