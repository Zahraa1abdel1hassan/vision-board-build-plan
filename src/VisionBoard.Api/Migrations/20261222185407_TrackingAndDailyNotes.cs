using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VisionBoard.Api.Migrations
{
    /// <inheritdoc />
    public partial class TrackingAndDailyNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DurationMinutes",
                table: "Completions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "TaskTitle",
                table: "Completions",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            // Completions recorded before this migration get the task's current values.
            migrationBuilder.Sql("""
                UPDATE c SET TaskTitle = t.Title, DurationMinutes = t.DurationMinutes
                FROM Completions c INNER JOIN Tasks t ON t.Id = c.TaskId
                """);

            migrationBuilder.CreateTable(
                name: "DailyNotes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BoardId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserLocalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DailyNotes_Boards_BoardId",
                        column: x => x.BoardId,
                        principalTable: "Boards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DailyNotes_BoardId_UserLocalDate",
                table: "DailyNotes",
                columns: new[] { "BoardId", "UserLocalDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DailyNotes");

            migrationBuilder.DropColumn(
                name: "DurationMinutes",
                table: "Completions");

            migrationBuilder.DropColumn(
                name: "TaskTitle",
                table: "Completions");
        }
    }
}
