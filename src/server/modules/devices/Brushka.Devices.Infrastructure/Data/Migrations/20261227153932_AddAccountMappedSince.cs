using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Brushka.Devices.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261227153932_AddAccountMappedSince : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "mapped_since",
            schema: "devices",
            table: "device_accounts",
            type: "timestamp with time zone",
            nullable: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "mapped_since", schema: "devices", table: "device_accounts");
    }
}
