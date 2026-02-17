using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Guinchei.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OfflinePaymentsProfessionalization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ride_payments_ride_id",
                table: "ride_payments");

            migrationBuilder.AlterColumn<string>(
                name: "method",
                table: "ride_payments",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.Sql(
                """
                UPDATE ride_payments
                   SET method = CASE method
                       WHEN '1' THEN 'pix'
                       WHEN '2' THEN 'cash'
                       WHEN '3' THEN 'card_external'
                       WHEN 'cash' THEN 'cash'
                       WHEN 'pix' THEN 'pix'
                       WHEN 'card_external' THEN 'card_external'
                       WHEN 'other' THEN 'other'
                       ELSE 'other'
                   END;
                """);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "confirmed_at",
                table: "ride_payments",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "confirmed_by_account_id",
                table: "ride_payments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "evidence_json",
                table: "ride_payments",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "notes",
                table: "ride_payments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "ride_payments",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "declared");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "ride_payments",
                type: "timestamptz",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.Sql("UPDATE ride_payments SET updated_at = created_at;");

            migrationBuilder.CreateIndex(
                name: "IX_ride_payments_confirmed_by_account_id",
                table: "ride_payments",
                column: "confirmed_by_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_ride_payments_ride_id",
                table: "ride_payments",
                column: "ride_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ride_payments_accounts_confirmed_by_account_id",
                table: "ride_payments",
                column: "confirmed_by_account_id",
                principalTable: "accounts",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ride_payments_accounts_confirmed_by_account_id",
                table: "ride_payments");

            migrationBuilder.DropIndex(
                name: "IX_ride_payments_confirmed_by_account_id",
                table: "ride_payments");

            migrationBuilder.DropIndex(
                name: "IX_ride_payments_ride_id",
                table: "ride_payments");

            migrationBuilder.DropColumn(
                name: "confirmed_at",
                table: "ride_payments");

            migrationBuilder.DropColumn(
                name: "confirmed_by_account_id",
                table: "ride_payments");

            migrationBuilder.DropColumn(
                name: "evidence_json",
                table: "ride_payments");

            migrationBuilder.DropColumn(
                name: "notes",
                table: "ride_payments");

            migrationBuilder.DropColumn(
                name: "status",
                table: "ride_payments");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "ride_payments");

            migrationBuilder.Sql(
                """
                UPDATE ride_payments
                   SET method = CASE method
                       WHEN 'cash' THEN '2'
                       WHEN 'pix' THEN '1'
                       WHEN 'card_external' THEN '3'
                       WHEN 'other' THEN '3'
                       WHEN '1' THEN '1'
                       WHEN '2' THEN '2'
                       WHEN '3' THEN '3'
                       ELSE '3'
                   END;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "method",
                table: "ride_payments",
                type: "integer",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32);

            migrationBuilder.CreateIndex(
                name: "IX_ride_payments_ride_id",
                table: "ride_payments",
                column: "ride_id");
        }
    }
}
