using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DishDrop.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpandDishPriceAndPortion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PortionText",
                table: "Dish",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Price",
                table: "Dish",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Dish_PortionText",
                table: "Dish",
                sql: "[PortionText] IS NULL OR LEN(LTRIM(RTRIM([PortionText]))) BETWEEN 1 AND 50");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Dish_Price",
                table: "Dish",
                sql: "[Price] IS NULL OR [Price] BETWEEN 0.01 AND 999.99");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Dish_PortionText",
                table: "Dish");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Dish_Price",
                table: "Dish");

            migrationBuilder.DropColumn(
                name: "PortionText",
                table: "Dish");

            migrationBuilder.DropColumn(
                name: "Price",
                table: "Dish");
        }
    }
}
