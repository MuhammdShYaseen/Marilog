using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marilog.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261213092921_AddReminders : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Reminders",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Repeat = table.Column<int>(type: "int", nullable: false),
                RepeatEvery = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                RepeatUntil = table.Column<DateOnly>(type: "date", nullable: true),
                NotifyDaysBefore = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                Guid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reminders", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Reminders_Guid",
            table: "Reminders",
            column: "Guid",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Reminders_UserId",
            table: "Reminders",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Reminders");
    }
}
