using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marilog.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261227074038_AddVoyageStopTimes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "EstimatedArrival",
            table: "VoyageStops",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "OperationEnd",
            table: "VoyageStops",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "OperationStart",
            table: "VoyageStops",
            type: "datetime2",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "EstimatedArrival",
            table: "VoyageStops");

        migrationBuilder.DropColumn(
            name: "OperationEnd",
            table: "VoyageStops");

        migrationBuilder.DropColumn(
            name: "OperationStart",
            table: "VoyageStops");
    }
}
