using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DishDrop.Data.Migrations
{
    /// <inheritdoc />
    public partial class AppendInDeliveryStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderStatusHistory_FromStatus",
                table: "OrderStatusHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderStatusHistory_ToStatus",
                table: "OrderStatusHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Order_Status",
                table: "Order");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderStatusHistory_FromStatus",
                table: "OrderStatusHistory",
                sql: "[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 9");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderStatusHistory_ToStatus",
                table: "OrderStatusHistory",
                sql: "[ToStatus] BETWEEN 0 AND 9");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Order_Status",
                table: "Order",
                sql: "[Status] BETWEEN 0 AND 9");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [Order] WHERE [Status] = 9)
                    OR EXISTS (SELECT 1 FROM [OrderStatusHistory] WHERE [FromStatus] = 9 OR [ToStatus] = 9)
                    THROW 51019, N'InDelivery records/history exist. Approve a compatibility strategy before reversing this enum expansion.', 1;
                """);
            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderStatusHistory_FromStatus",
                table: "OrderStatusHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderStatusHistory_ToStatus",
                table: "OrderStatusHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Order_Status",
                table: "Order");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderStatusHistory_FromStatus",
                table: "OrderStatusHistory",
                sql: "[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 8");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderStatusHistory_ToStatus",
                table: "OrderStatusHistory",
                sql: "[ToStatus] BETWEEN 0 AND 8");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Order_Status",
                table: "Order",
                sql: "[Status] BETWEEN 0 AND 8");
        }
    }
}
