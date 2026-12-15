using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marilog.LicenseServer.Migrations;

/// <inheritdoc />
public partial class _20261215124647_AddCompanyEdition : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Edition",
            table: "Companies",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Edition",
            table: "Companies");
    }
}
