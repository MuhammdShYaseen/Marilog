using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marilog.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261229074217_AddDistributions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Distributions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                Kind = table.Column<int>(type: "int", nullable: false),
                PeriodFrom = table.Column<DateOnly>(type: "date", nullable: true),
                PeriodTo = table.Column<DateOnly>(type: "date", nullable: true),
                RecordDate = table.Column<DateOnly>(type: "date", nullable: false),
                CurrencyId = table.Column<int>(type: "int", nullable: false),
                PeriodResult = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                RetainedBefore = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                ProposedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Guid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Distributions", x => x.Id);
                table.ForeignKey(
                    name: "FK_Distributions_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Distributions_Currencies_CurrencyId",
                    column: x => x.CurrencyId,
                    principalTable: "Currencies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "DistributionLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                DistributionId = table.Column<int>(type: "int", nullable: false),
                HolderId = table.Column<int>(type: "int", nullable: false),
                Percentage = table.Column<decimal>(type: "decimal(9,6)", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                DocumentId = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DistributionLines", x => x.Id);
                table.ForeignKey(
                    name: "FK_DistributionLines_Companies_HolderId",
                    column: x => x.HolderId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_DistributionLines_Distributions_DistributionId",
                    column: x => x.DistributionId,
                    principalTable: "Distributions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_DistributionLines_Documents_DocumentId",
                    column: x => x.DocumentId,
                    principalTable: "Documents",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_DistributionLines_DistributionId",
            table: "DistributionLines",
            column: "DistributionId");

        migrationBuilder.CreateIndex(
            name: "IX_DistributionLines_DocumentId",
            table: "DistributionLines",
            column: "DocumentId");

        migrationBuilder.CreateIndex(
            name: "IX_DistributionLines_HolderId",
            table: "DistributionLines",
            column: "HolderId");

        migrationBuilder.CreateIndex(
            name: "IX_Distributions_CompanyId",
            table: "Distributions",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_Distributions_CurrencyId",
            table: "Distributions",
            column: "CurrencyId");

        migrationBuilder.CreateIndex(
            name: "IX_Distributions_Guid",
            table: "Distributions",
            column: "Guid",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DistributionLines");

        migrationBuilder.DropTable(
            name: "Distributions");
    }
}
