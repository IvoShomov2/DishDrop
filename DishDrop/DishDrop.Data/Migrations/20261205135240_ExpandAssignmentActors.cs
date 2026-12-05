using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DishDrop.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpandAssignmentActors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AssignedByUserId",
                table: "DeliveryAssignmentHistory",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReleasedByUserId",
                table: "DeliveryAssignmentHistory",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryAssignmentHistory_AssignedByUserId",
                table: "DeliveryAssignmentHistory",
                column: "AssignedByUserId")
                .Annotation("SqlServer:Clustered", false);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryAssignmentHistory_ReleasedByUserId",
                table: "DeliveryAssignmentHistory",
                column: "ReleasedByUserId")
                .Annotation("SqlServer:Clustered", false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_DeliveryAssignmentHistory_ReleaseActor",
                table: "DeliveryAssignmentHistory",
                sql: "[ReleasedByUserId] IS NULL OR [ReleasedAtUtc] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_DeliveryAssignmentHistory_AspNetUsers_AssignedByUserId",
                table: "DeliveryAssignmentHistory",
                column: "AssignedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DeliveryAssignmentHistory_AspNetUsers_ReleasedByUserId",
                table: "DeliveryAssignmentHistory",
                column: "ReleasedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryAssignmentHistory_AspNetUsers_AssignedByUserId",
                table: "DeliveryAssignmentHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryAssignmentHistory_AspNetUsers_ReleasedByUserId",
                table: "DeliveryAssignmentHistory");

            migrationBuilder.DropIndex(
                name: "IX_DeliveryAssignmentHistory_AssignedByUserId",
                table: "DeliveryAssignmentHistory");

            migrationBuilder.DropIndex(
                name: "IX_DeliveryAssignmentHistory_ReleasedByUserId",
                table: "DeliveryAssignmentHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DeliveryAssignmentHistory_ReleaseActor",
                table: "DeliveryAssignmentHistory");

            migrationBuilder.DropColumn(
                name: "AssignedByUserId",
                table: "DeliveryAssignmentHistory");

            migrationBuilder.DropColumn(
                name: "ReleasedByUserId",
                table: "DeliveryAssignmentHistory");
        }
    }
}
