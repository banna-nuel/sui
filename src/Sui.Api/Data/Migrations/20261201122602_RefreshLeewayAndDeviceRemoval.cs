using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sui.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261201122602_RefreshLeewayAndDeviceRemoval : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "ReplacedByTokenId",
            table: "RefreshTokens",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "RevokedAt",
            table: "RefreshTokens",
            type: "TEXT",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ReplacedByTokenId",
            table: "RefreshTokens");

        migrationBuilder.DropColumn(
            name: "RevokedAt",
            table: "RefreshTokens");
    }
}
