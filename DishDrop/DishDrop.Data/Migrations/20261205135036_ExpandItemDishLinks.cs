using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DishDrop.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpandItemDishLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DishId",
                table: "OrderItem",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitPrice",
                table: "OrderItem",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DishId",
                table: "CartItem",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderItem_DishId",
                table: "OrderItem",
                column: "DishId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderItem_UnitPrice",
                table: "OrderItem",
                sql: "[UnitPrice] IS NULL OR [UnitPrice] > 0");

            migrationBuilder.CreateIndex(
                name: "IX_CartItem_DishId",
                table: "CartItem",
                column: "DishId");

            migrationBuilder.AddForeignKey(
                name: "FK_CartItem_Dish_DishId",
                table: "CartItem",
                column: "DishId",
                principalTable: "Dish",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderItem_Dish_DishId",
                table: "OrderItem",
                column: "DishId",
                principalTable: "Dish",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CartItem_Dish_DishId",
                table: "CartItem");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderItem_Dish_DishId",
                table: "OrderItem");

            migrationBuilder.DropIndex(
                name: "IX_OrderItem_DishId",
                table: "OrderItem");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderItem_UnitPrice",
                table: "OrderItem");

            migrationBuilder.DropIndex(
                name: "IX_CartItem_DishId",
                table: "CartItem");

            migrationBuilder.DropColumn(
                name: "DishId",
                table: "OrderItem");

            migrationBuilder.DropColumn(
                name: "UnitPrice",
                table: "OrderItem");

            migrationBuilder.DropColumn(
                name: "DishId",
                table: "CartItem");
        }
    }
}
