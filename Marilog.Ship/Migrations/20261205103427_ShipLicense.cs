using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marilog.Ship.Migrations
{
    /// <inheritdoc />
    public partial class ShipLicense : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ShipKeyEncrypted",
                table: "ShipSetup");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastSeenUtc",
                table: "ShipSetup",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LicenseProtected",
                table: "ShipSetup",
                type: "TEXT",
                maxLength: 4000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastSeenUtc",
                table: "ShipSetup");

            migrationBuilder.DropColumn(
                name: "LicenseProtected",
                table: "ShipSetup");

            migrationBuilder.AddColumn<string>(
                name: "ShipKeyEncrypted",
                table: "ShipSetup",
                type: "TEXT",
                maxLength: 200,
                nullable: true);
        }
    }
}
