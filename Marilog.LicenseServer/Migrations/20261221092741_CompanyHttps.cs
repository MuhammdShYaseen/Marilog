using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marilog.LicenseServer.Migrations;

/// <inheritdoc />
public partial class _20261221092741_CompanyHttps : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "CertificateExpiresAtUtc",
            table: "Companies",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CertificateKeyPem",
            table: "Companies",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CertificatePem",
            table: "Companies",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "HostName",
            table: "Companies",
            type: "TEXT",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "LocalIp",
            table: "Companies",
            type: "TEXT",
            maxLength: 15,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Companies_HostName",
            table: "Companies",
            column: "HostName",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Companies_HostName",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "CertificateExpiresAtUtc",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "CertificateKeyPem",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "CertificatePem",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "HostName",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "LocalIp",
            table: "Companies");
    }
}
