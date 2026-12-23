using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BugTracker.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectFixPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "FixPlanItems");

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId",
                table: "FixPlanItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FixPlans",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FixPlans", x => x.ProjectId);
                    table.ForeignKey(
                        name: "FK_FixPlans_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO "FixPlans" ("ProjectId")
                SELECT "Id" FROM "Projects";

                UPDATE "FixPlanItems" AS item
                SET "ProjectId" = ticket."ProjectId"
                FROM "Tickets" AS ticket
                WHERE item."TicketId" = ticket."Id";
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "ProjectId",
                table: "FixPlanItems",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FixPlanItems_ProjectId",
                table: "FixPlanItems",
                column: "ProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_FixPlanItems_FixPlans_ProjectId",
                table: "FixPlanItems",
                column: "ProjectId",
                principalTable: "FixPlans",
                principalColumn: "ProjectId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FixPlanItems_FixPlans_ProjectId",
                table: "FixPlanItems");

            migrationBuilder.DropTable(
                name: "FixPlans");

            migrationBuilder.DropIndex(
                name: "IX_FixPlanItems_ProjectId",
                table: "FixPlanItems");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                table: "FixPlanItems");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "FixPlanItems",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP");

        }
    }
}
