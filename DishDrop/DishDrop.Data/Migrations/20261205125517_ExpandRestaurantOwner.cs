using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DishDrop.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpandRestaurantOwner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OwnerId",
                table: "Restaurant",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Restaurant_OwnerId",
                table: "Restaurant",
                column: "OwnerId")
                .Annotation("SqlServer:Clustered", false);

            migrationBuilder.AddForeignKey(
                name: "FK_Restaurant_AspNetUsers_OwnerId",
                table: "Restaurant",
                column: "OwnerId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Restaurant_AspNetUsers_OwnerId",
                table: "Restaurant");

            migrationBuilder.DropIndex(
                name: "IX_Restaurant_OwnerId",
                table: "Restaurant");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Restaurant");
        }
    }
}
