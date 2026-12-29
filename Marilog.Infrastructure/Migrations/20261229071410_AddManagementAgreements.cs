using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marilog.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261229071410_AddManagementAgreements : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ManagementAgreements",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                VesselId = table.Column<int>(type: "int", nullable: false),
                ManagerId = table.Column<int>(type: "int", nullable: false),
                FeeBasis = table.Column<int>(type: "int", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                CurrencyId = table.Column<int>(type: "int", nullable: true),
                FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                ToDate = table.Column<DateOnly>(type: "date", nullable: true),
                Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                Guid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ManagementAgreements", x => x.Id);
                table.ForeignKey(
                    name: "FK_ManagementAgreements_Companies_ManagerId",
                    column: x => x.ManagerId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ManagementAgreements_Currencies_CurrencyId",
                    column: x => x.CurrencyId,
                    principalTable: "Currencies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ManagementAgreements_Vessels_VesselId",
                    column: x => x.VesselId,
                    principalTable: "Vessels",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ManagementAgreements_CurrencyId",
            table: "ManagementAgreements",
            column: "CurrencyId");

        migrationBuilder.CreateIndex(
            name: "IX_ManagementAgreements_Guid",
            table: "ManagementAgreements",
            column: "Guid",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ManagementAgreements_ManagerId",
            table: "ManagementAgreements",
            column: "ManagerId");

        migrationBuilder.CreateIndex(
            name: "IX_ManagementAgreements_VesselId",
            table: "ManagementAgreements",
            column: "VesselId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ManagementAgreements");
    }
}
