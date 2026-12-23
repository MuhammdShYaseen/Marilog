using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marilog.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261223093642_LaytimeOnDemurrage : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<decimal>(
            name: "Factor",
            table: "SofEvents",
            type: "decimal(9,6)",
            precision: 9,
            scale: 6,
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "decimal(5,2)",
            oldPrecision: 5,
            oldScale: 2);

        migrationBuilder.AlterColumn<decimal>(
            name: "Factor",
            table: "LaytimeSegments",
            type: "decimal(9,6)",
            precision: 9,
            scale: 6,
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "decimal(5,2)",
            oldPrecision: 5,
            oldScale: 2);

        migrationBuilder.AlterColumn<decimal>(
            name: "Factor",
            table: "LaytimeExceptions",
            type: "decimal(9,6)",
            precision: 9,
            scale: 6,
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "decimal(5,2)",
            oldPrecision: 5,
            oldScale: 2);

        migrationBuilder.AddColumn<bool>(
            name: "AppliesOnDemurrage",
            table: "LaytimeExceptions",
            type: "bit",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AppliesOnDemurrage",
            table: "LaytimeExceptions");

        migrationBuilder.AlterColumn<decimal>(
            name: "Factor",
            table: "SofEvents",
            type: "decimal(5,2)",
            precision: 5,
            scale: 2,
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "decimal(9,6)",
            oldPrecision: 9,
            oldScale: 6);

        migrationBuilder.AlterColumn<decimal>(
            name: "Factor",
            table: "LaytimeSegments",
            type: "decimal(5,2)",
            precision: 5,
            scale: 2,
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "decimal(9,6)",
            oldPrecision: 9,
            oldScale: 6);

        migrationBuilder.AlterColumn<decimal>(
            name: "Factor",
            table: "LaytimeExceptions",
            type: "decimal(5,2)",
            precision: 5,
            scale: 2,
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "decimal(9,6)",
            oldPrecision: 9,
            oldScale: 6);
    }
}
