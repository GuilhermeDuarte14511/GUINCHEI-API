using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Guinchei.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DispatchIdempotencyHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ride_dispatch_targets_ride_dispatch_id_driver_account_id",
                table: "ride_dispatch_targets");

            migrationBuilder.AddColumn<Guid>(
                name: "ride_id",
                table: "ride_dispatch_targets",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE ride_dispatch_targets target
                   SET ride_id = dispatch.ride_id
                  FROM ride_dispatches dispatch
                 WHERE dispatch.id = target.ride_dispatch_id;
                """);

            migrationBuilder.Sql(
                """
                WITH ranked AS (
                    SELECT id,
                           ROW_NUMBER() OVER (
                               PARTITION BY ride_id, driver_account_id
                               ORDER BY created_at ASC, id ASC) AS row_number
                      FROM ride_dispatch_targets
                )
                DELETE FROM ride_dispatch_targets target
                 USING ranked
                 WHERE ranked.id = target.id
                   AND ranked.row_number > 1;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "ride_id",
                table: "ride_dispatch_targets",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ride_dispatch_targets_ride_dispatch_id",
                table: "ride_dispatch_targets",
                column: "ride_dispatch_id");

            migrationBuilder.CreateIndex(
                name: "IX_ride_dispatch_targets_ride_id_driver_account_id",
                table: "ride_dispatch_targets",
                columns: new[] { "ride_id", "driver_account_id" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ride_dispatch_targets_rides_ride_id",
                table: "ride_dispatch_targets",
                column: "ride_id",
                principalTable: "rides",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ride_dispatch_targets_rides_ride_id",
                table: "ride_dispatch_targets");

            migrationBuilder.DropIndex(
                name: "IX_ride_dispatch_targets_ride_dispatch_id",
                table: "ride_dispatch_targets");

            migrationBuilder.DropIndex(
                name: "IX_ride_dispatch_targets_ride_id_driver_account_id",
                table: "ride_dispatch_targets");

            migrationBuilder.DropColumn(
                name: "ride_id",
                table: "ride_dispatch_targets");

            migrationBuilder.CreateIndex(
                name: "IX_ride_dispatch_targets_ride_dispatch_id_driver_account_id",
                table: "ride_dispatch_targets",
                columns: new[] { "ride_dispatch_id", "driver_account_id" },
                unique: true);
        }
    }
}
