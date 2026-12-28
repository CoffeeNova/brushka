using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Brushka.Usage.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261227154402_AddUsageIntervals : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "usage");

        migrationBuilder.CreateTable(
            name: "daily_usage",
            schema: "usage",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                family_id = table.Column<Guid>(type: "uuid", nullable: false),
                device_id = table.Column<Guid>(type: "uuid", nullable: false),
                device_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                child_id = table.Column<Guid>(type: "uuid", nullable: false),
                date = table.Column<DateOnly>(type: "date", nullable: false),
                duration_milliseconds = table.Column<long>(type: "bigint", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_daily_usage", x => x.id);
            }
        );

        migrationBuilder.CreateTable(
            name: "usage_intervals",
            schema: "usage",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                family_id = table.Column<Guid>(type: "uuid", nullable: false),
                device_id = table.Column<Guid>(type: "uuid", nullable: false),
                device_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                child_id = table.Column<Guid>(type: "uuid", nullable: false),
                interval_id = table.Column<Guid>(type: "uuid", nullable: false),
                started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                duration_milliseconds = table.Column<long>(type: "bigint", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_usage_intervals", x => x.id);
            }
        );

        migrationBuilder.CreateIndex(
            name: "ix_daily_usage_child_id_date",
            schema: "usage",
            table: "daily_usage",
            columns: new[] { "child_id", "date" }
        );

        migrationBuilder.CreateIndex(
            name: "ix_daily_usage_device_account_id_child_id_date",
            schema: "usage",
            table: "daily_usage",
            columns: new[] { "device_account_id", "child_id", "date" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_usage_intervals_child_id_started_at",
            schema: "usage",
            table: "usage_intervals",
            columns: new[] { "child_id", "started_at" }
        );

        migrationBuilder.CreateIndex(
            name: "ix_usage_intervals_device_id_interval_id",
            schema: "usage",
            table: "usage_intervals",
            columns: new[] { "device_id", "interval_id" },
            unique: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "daily_usage", schema: "usage");

        migrationBuilder.DropTable(name: "usage_intervals", schema: "usage");
    }
}
