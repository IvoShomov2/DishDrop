using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DishDrop.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpandRestaurantPhysicalArea : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DeliveryAreaId",
                table: "Restaurant",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Restaurant_DeliveryAreaId",
                table: "Restaurant",
                column: "DeliveryAreaId");

            migrationBuilder.AddForeignKey(
                name: "FK_Restaurant_DeliveryArea_DeliveryAreaId",
                table: "Restaurant",
                column: "DeliveryAreaId",
                principalTable: "DeliveryArea",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Restaurant_DeliveryArea_DeliveryAreaId",
                table: "Restaurant");

            migrationBuilder.DropIndex(
                name: "IX_Restaurant_DeliveryAreaId",
                table: "Restaurant");

            migrationBuilder.DropColumn(
                name: "DeliveryAreaId",
                table: "Restaurant");
        }
    }
}
