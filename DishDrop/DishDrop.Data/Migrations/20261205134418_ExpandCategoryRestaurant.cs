using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DishDrop.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpandCategoryRestaurant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RestaurantId",
                table: "MenuCategory",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuCategory_RestaurantId",
                table: "MenuCategory",
                column: "RestaurantId");

            migrationBuilder.AddForeignKey(
                name: "FK_MenuCategory_Restaurant_RestaurantId",
                table: "MenuCategory",
                column: "RestaurantId",
                principalTable: "Restaurant",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MenuCategory_Restaurant_RestaurantId",
                table: "MenuCategory");

            migrationBuilder.DropIndex(
                name: "IX_MenuCategory_RestaurantId",
                table: "MenuCategory");

            migrationBuilder.DropColumn(
                name: "RestaurantId",
                table: "MenuCategory");
        }
    }
}
