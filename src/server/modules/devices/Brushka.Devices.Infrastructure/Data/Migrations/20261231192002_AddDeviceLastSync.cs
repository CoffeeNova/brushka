using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Brushka.Devices.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261231192002_AddDeviceLastSync : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "last_sync_at",
            schema: "devices",
            table: "devices",
            type: "timestamp with time zone",
            nullable: true
        );

        migrationBuilder.AddColumn<uint>(
            name: "xmin",
            schema: "devices",
            table: "devices",
            type: "xid",
            rowVersion: true,
            nullable: false,
            defaultValue: 0u
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "last_sync_at", schema: "devices", table: "devices");

        migrationBuilder.DropColumn(name: "xmin", schema: "devices", table: "devices");
    }
}
