using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BugTracker.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameFixPlanProjectId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FixPlanItems_FixPlans_ProjectId",
                table: "FixPlanItems");

            migrationBuilder.RenameColumn(
                name: "ProjectId",
                table: "FixPlanItems",
                newName: "FixPlanId");

            migrationBuilder.RenameIndex(
                name: "IX_FixPlanItems_ProjectId",
                table: "FixPlanItems",
                newName: "IX_FixPlanItems_FixPlanId");

            migrationBuilder.AddForeignKey(
                name: "FK_FixPlanItems_FixPlans_FixPlanId",
                table: "FixPlanItems",
                column: "FixPlanId",
                principalTable: "FixPlans",
                principalColumn: "ProjectId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FixPlanItems_FixPlans_FixPlanId",
                table: "FixPlanItems");

            migrationBuilder.RenameColumn(
                name: "FixPlanId",
                table: "FixPlanItems",
                newName: "ProjectId");

            migrationBuilder.RenameIndex(
                name: "IX_FixPlanItems_FixPlanId",
                table: "FixPlanItems",
                newName: "IX_FixPlanItems_ProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_FixPlanItems_FixPlans_ProjectId",
                table: "FixPlanItems",
                column: "ProjectId",
                principalTable: "FixPlans",
                principalColumn: "ProjectId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
