using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marilog.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261229062715_AddCompanyLegalDetails : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "FoundedOrBornOn",
            table: "Companies",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "LegalForm",
            table: "Companies",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "OpeningRetainedBalance",
            table: "Companies",
            type: "decimal(18,2)",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "OpeningRetainedCurrencyId",
            table: "Companies",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<DateOnly>(
            name: "OpeningRetainedDate",
            table: "Companies",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "PartyKind",
            table: "Companies",
            type: "int",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.CreateIndex(
            name: "IX_Companies_OpeningRetainedCurrencyId",
            table: "Companies",
            column: "OpeningRetainedCurrencyId");

        migrationBuilder.AddForeignKey(
            name: "FK_Companies_Currencies_OpeningRetainedCurrencyId",
            table: "Companies",
            column: "OpeningRetainedCurrencyId",
            principalTable: "Currencies",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Companies_Currencies_OpeningRetainedCurrencyId",
            table: "Companies");

        migrationBuilder.DropIndex(
            name: "IX_Companies_OpeningRetainedCurrencyId",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "FoundedOrBornOn",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "LegalForm",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "OpeningRetainedBalance",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "OpeningRetainedCurrencyId",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "OpeningRetainedDate",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "PartyKind",
            table: "Companies");
    }
}
