using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marilog.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261212114143_AddPaymentSwiftAmount : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "SwiftAmount",
            table: "payments",
            type: "decimal(18,2)",
            nullable: true);

        // Existing SWIFT payments were all in the SWIFT's currency (the old rule enforced it),
        // so what they took from the SWIFT equals what they paid.
        migrationBuilder.Sql("UPDATE payments SET SwiftAmount = PaidAmount WHERE SwiftTransferId IS NOT NULL;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "SwiftAmount",
            table: "payments");
    }
}