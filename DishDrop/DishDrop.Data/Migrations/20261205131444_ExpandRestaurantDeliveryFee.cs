using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DishDrop.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpandRestaurantDeliveryFee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DeliveryFee",
                table: "Restaurant",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Restaurant_DeliveryFee",
                table: "Restaurant",
                sql: "[DeliveryFee] IS NULL OR [DeliveryFee] BETWEEN 0 AND 99.99");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Restaurant_DeliveryFee",
                table: "Restaurant");

            migrationBuilder.DropColumn(
                name: "DeliveryFee",
                table: "Restaurant");
        }
    }
}
