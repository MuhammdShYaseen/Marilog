using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marilog.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261213072648_AddDocumentGroups : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "DocumentGroupId",
            table: "Documents",
            type: "int",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "DocumentGroups",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Guid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DocumentGroups", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Documents_DocumentGroupId",
            table: "Documents",
            column: "DocumentGroupId");

        migrationBuilder.CreateIndex(
            name: "IX_DocumentGroups_Guid",
            table: "DocumentGroups",
            column: "Guid",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_DocumentGroups_Name",
            table: "DocumentGroups",
            column: "Name",
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Documents_DocumentGroups_DocumentGroupId",
            table: "Documents",
            column: "DocumentGroupId",
            principalTable: "DocumentGroups",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Documents_DocumentGroups_DocumentGroupId",
            table: "Documents");

        migrationBuilder.DropTable(
            name: "DocumentGroups");

        migrationBuilder.DropIndex(
            name: "IX_Documents_DocumentGroupId",
            table: "Documents");

        migrationBuilder.DropColumn(
            name: "DocumentGroupId",
            table: "Documents");
    }
}
