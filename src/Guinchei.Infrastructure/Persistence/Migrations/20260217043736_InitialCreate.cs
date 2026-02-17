using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Guinchei.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:postgis", ",,");

            migrationBuilder.CreateTable(
                name: "accounts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    full_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    phone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    email = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accounts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "regions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_default = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_regions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tow_service_types",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    default_km_per_liter = table.Column<decimal>(type: "numeric(8,3)", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tow_service_types", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "account_roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_roles", x => x.id);
                    table.ForeignKey(
                        name: "FK_account_roles_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "devices",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    platform = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    push_token = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_devices", x => x.id);
                    table.ForeignKey(
                        name: "FK_devices_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "drivers",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approval_status = table.Column<int>(type: "integer", nullable: false),
                    is_online = table.Column<bool>(type: "boolean", nullable: false),
                    service_radius_km = table.Column<double>(type: "numeric(8,2)", nullable: false),
                    avg_rating = table.Column<decimal>(type: "numeric(4,2)", nullable: false),
                    rating_count = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_drivers", x => x.account_id);
                    table.ForeignKey(
                        name: "FK_drivers_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "fuel_prices",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    region_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fuel_type = table.Column<int>(type: "integer", nullable: false),
                    price_cents_per_liter = table.Column<long>(type: "bigint", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    effective_from = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    effective_to = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fuel_prices", x => x.id);
                    table.ForeignKey(
                        name: "FK_fuel_prices_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pricing_modifiers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    region_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    type = table.Column<int>(type: "integer", nullable: false),
                    amount_cents = table.Column<long>(type: "bigint", nullable: true),
                    percent = table.Column<decimal>(type: "numeric(8,3)", nullable: true),
                    priority = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    effective_from = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    effective_to = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pricing_modifiers", x => x.id);
                    table.ForeignKey(
                        name: "FK_pricing_modifiers_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "riders",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    default_region_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_riders", x => x.account_id);
                    table.ForeignKey(
                        name: "FK_riders_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_riders_regions_default_region_id",
                        column: x => x.default_region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "pricing_rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    region_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tow_service_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    strategy_type = table.Column<int>(type: "integer", nullable: false),
                    start_fee_cents = table.Column<long>(type: "bigint", nullable: false),
                    included_km = table.Column<decimal>(type: "numeric(8,2)", nullable: false),
                    km_per_liter = table.Column<decimal>(type: "numeric(8,3)", nullable: false),
                    operational_multiplier = table.Column<decimal>(type: "numeric(8,3)", nullable: false),
                    fixed_per_km_cents = table.Column<long>(type: "bigint", nullable: true),
                    min_total_cents = table.Column<long>(type: "bigint", nullable: true),
                    max_total_cents = table.Column<long>(type: "bigint", nullable: true),
                    surge_min = table.Column<decimal>(type: "numeric(8,3)", nullable: false),
                    surge_max = table.Column<decimal>(type: "numeric(8,3)", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    effective_from = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    effective_to = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pricing_rules", x => x.id);
                    table.ForeignKey(
                        name: "FK_pricing_rules_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_pricing_rules_tow_service_types_tow_service_type_id",
                        column: x => x.tow_service_type_id,
                        principalTable: "tow_service_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "driver_documents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    driver_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    is_verified = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_driver_documents", x => x.id);
                    table.ForeignKey(
                        name: "FK_driver_documents_drivers_driver_account_id",
                        column: x => x.driver_account_id,
                        principalTable: "drivers",
                        principalColumn: "account_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "driver_locations",
                columns: table => new
                {
                    driver_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    last_point = table.Column<Point>(type: "geography(point,4326)", nullable: false),
                    last_seen_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_driver_locations", x => x.driver_account_id);
                    table.ForeignKey(
                        name: "FK_driver_locations_drivers_driver_account_id",
                        column: x => x.driver_account_id,
                        principalTable: "drivers",
                        principalColumn: "account_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "driver_vehicles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    driver_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tow_service_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plate = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_driver_vehicles", x => x.id);
                    table.ForeignKey(
                        name: "FK_driver_vehicles_drivers_driver_account_id",
                        column: x => x.driver_account_id,
                        principalTable: "drivers",
                        principalColumn: "account_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_driver_vehicles_tow_service_types_tow_service_type_id",
                        column: x => x.tow_service_type_id,
                        principalTable: "tow_service_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rides",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    rider_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    driver_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tow_service_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    region_id = table.Column<Guid>(type: "uuid", nullable: true),
                    origin_point = table.Column<Point>(type: "geography(point,4326)", nullable: false),
                    destination_point = table.Column<Point>(type: "geography(point,4326)", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    estimated_distance_km = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    estimated_duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    estimated_price_cents = table.Column<long>(type: "bigint", nullable: false),
                    pricing_version = table.Column<int>(type: "integer", nullable: false),
                    pricing_breakdown = table.Column<string>(type: "jsonb", nullable: false),
                    final_price_cents = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    accepted_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    on_the_way_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    arrived_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    service_started_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    finished_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    canceled_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    expired_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    canceled_by_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cancellation_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rides", x => x.id);
                    table.ForeignKey(
                        name: "FK_rides_accounts_canceled_by_account_id",
                        column: x => x.canceled_by_account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_rides_drivers_driver_account_id",
                        column: x => x.driver_account_id,
                        principalTable: "drivers",
                        principalColumn: "account_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_rides_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_rides_riders_rider_account_id",
                        column: x => x.rider_account_id,
                        principalTable: "riders",
                        principalColumn: "account_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rides_tow_service_types_tow_service_type_id",
                        column: x => x.tow_service_type_id,
                        principalTable: "tow_service_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ratings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ride_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    to_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    score = table.Column<int>(type: "integer", nullable: false),
                    comment = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ratings", x => x.id);
                    table.ForeignKey(
                        name: "FK_ratings_accounts_from_account_id",
                        column: x => x.from_account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ratings_accounts_to_account_id",
                        column: x => x.to_account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ratings_rides_ride_id",
                        column: x => x.ride_id,
                        principalTable: "rides",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ride_dispatches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ride_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attempt_number = table.Column<int>(type: "integer", nullable: false),
                    radius_meters = table.Column<double>(type: "double precision", nullable: false),
                    is_completed = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ride_dispatches", x => x.id);
                    table.ForeignKey(
                        name: "FK_ride_dispatches_rides_ride_id",
                        column: x => x.ride_id,
                        principalTable: "rides",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ride_payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ride_id = table.Column<Guid>(type: "uuid", nullable: false),
                    method = table.Column<int>(type: "integer", nullable: false),
                    amount_cents = table.Column<long>(type: "bigint", nullable: false),
                    registered_by_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ride_payments", x => x.id);
                    table.ForeignKey(
                        name: "FK_ride_payments_accounts_registered_by_account_id",
                        column: x => x.registered_by_account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ride_payments_rides_ride_id",
                        column: x => x.ride_id,
                        principalTable: "rides",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ride_status_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ride_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    changed_by_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ride_status_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_ride_status_history_accounts_changed_by_account_id",
                        column: x => x.changed_by_account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ride_status_history_rides_ride_id",
                        column: x => x.ride_id,
                        principalTable: "rides",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ride_dispatch_targets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ride_dispatch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    driver_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    distance_meters = table.Column<double>(type: "double precision", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    responded_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ride_dispatch_targets", x => x.id);
                    table.ForeignKey(
                        name: "FK_ride_dispatch_targets_drivers_driver_account_id",
                        column: x => x.driver_account_id,
                        principalTable: "drivers",
                        principalColumn: "account_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ride_dispatch_targets_ride_dispatches_ride_dispatch_id",
                        column: x => x.ride_dispatch_id,
                        principalTable: "ride_dispatches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "accounts",
                columns: new[] { "id", "created_at", "email", "full_name", "phone", "status", "updated_at" },
                values: new object[,]
                {
                    { new Guid("33333333-3333-3333-3333-333333333331"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "rider@seed.local", "Rider Seed", "+5511999990001", 1, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) },
                    { new Guid("33333333-3333-3333-3333-333333333332"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "driver1@seed.local", "Driver One", "+5511999990002", 1, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) },
                    { new Guid("33333333-3333-3333-3333-333333333333"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "driver2@seed.local", "Driver Two", "+5511999990003", 1, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) },
                    { new Guid("33333333-3333-3333-3333-333333333334"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "admin@seed.local", "Admin", "+5511999990004", 1, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) }
                });

            migrationBuilder.InsertData(
                table: "regions",
                columns: new[] { "id", "code", "created_at", "is_default", "name" },
                values: new object[] { new Guid("11111111-1111-1111-1111-111111111111"), "SP_CAPITAL", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, "Sao Paulo Capital" });

            migrationBuilder.InsertData(
                table: "tow_service_types",
                columns: new[] { "id", "code", "created_at", "default_km_per_liter", "name" },
                values: new object[,]
                {
                    { new Guid("22222222-2222-2222-2222-222222222221"), "LEVE", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 5.8m, "Guincho Leve" },
                    { new Guid("22222222-2222-2222-2222-222222222222"), "SUV", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 5.1m, "Guincho SUV" },
                    { new Guid("22222222-2222-2222-2222-222222222223"), "PESADO", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 3.4m, "Guincho Pesado" },
                    { new Guid("22222222-2222-2222-2222-222222222224"), "MOTO", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 11.5m, "Guincho Moto" },
                    { new Guid("22222222-2222-2222-2222-222222222225"), "MUNCK", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2.7m, "Guincho Munck" }
                });

            migrationBuilder.InsertData(
                table: "account_roles",
                columns: new[] { "id", "account_id", "created_at", "role" },
                values: new object[,]
                {
                    { new Guid("77777777-7777-7777-7777-777777777771"), new Guid("33333333-3333-3333-3333-333333333331"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Rider" },
                    { new Guid("77777777-7777-7777-7777-777777777772"), new Guid("33333333-3333-3333-3333-333333333332"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Driver" },
                    { new Guid("77777777-7777-7777-7777-777777777773"), new Guid("33333333-3333-3333-3333-333333333333"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Driver" },
                    { new Guid("77777777-7777-7777-7777-777777777774"), new Guid("33333333-3333-3333-3333-333333333334"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Admin" }
                });

            migrationBuilder.InsertData(
                table: "drivers",
                columns: new[] { "account_id", "approval_status", "avg_rating", "created_at", "is_online", "rating_count", "service_radius_km", "updated_at" },
                values: new object[,]
                {
                    { new Guid("33333333-3333-3333-3333-333333333332"), 2, 4.8m, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, 35, 15.0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) },
                    { new Guid("33333333-3333-3333-3333-333333333333"), 2, 4.6m, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, 20, 20.0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) }
                });

            migrationBuilder.InsertData(
                table: "fuel_prices",
                columns: new[] { "id", "effective_from", "effective_to", "fuel_type", "is_active", "price_cents_per_liter", "region_id", "version" },
                values: new object[] { new Guid("44444444-4444-4444-4444-444444444441"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, 1, true, 620L, new Guid("11111111-1111-1111-1111-111111111111"), 1 });

            migrationBuilder.InsertData(
                table: "pricing_modifiers",
                columns: new[] { "id", "amount_cents", "code", "effective_from", "effective_to", "is_active", "percent", "priority", "region_id", "type" },
                values: new object[,]
                {
                    { new Guid("66666666-6666-6666-6666-666666666661"), null, "NIGHT", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, true, 15m, 10, new Guid("11111111-1111-1111-1111-111111111111"), 2 },
                    { new Guid("66666666-6666-6666-6666-666666666662"), null, "WEEKEND", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, true, 10m, 20, new Guid("11111111-1111-1111-1111-111111111111"), 2 }
                });

            migrationBuilder.InsertData(
                table: "pricing_rules",
                columns: new[] { "id", "effective_from", "effective_to", "fixed_per_km_cents", "included_km", "is_active", "km_per_liter", "max_total_cents", "min_total_cents", "operational_multiplier", "region_id", "start_fee_cents", "strategy_type", "surge_max", "surge_min", "tow_service_type_id", "version" },
                values: new object[,]
                {
                    { new Guid("55555555-5555-5555-5555-555555555551"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, 8.0m, true, 5.8m, 350000L, 25000L, 1.9m, new Guid("11111111-1111-1111-1111-111111111111"), 15000L, 1, 2.0m, 1.0m, new Guid("22222222-2222-2222-2222-222222222221"), 1 },
                    { new Guid("55555555-5555-5555-5555-555555555552"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, 8.0m, true, 5.1m, 390000L, 28000L, 2.0m, new Guid("11111111-1111-1111-1111-111111111111"), 17000L, 1, 2.0m, 1.0m, new Guid("22222222-2222-2222-2222-222222222222"), 1 },
                    { new Guid("55555555-5555-5555-5555-555555555553"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, 6.0m, true, 3.4m, 590000L, 35000L, 2.4m, new Guid("11111111-1111-1111-1111-111111111111"), 23000L, 1, 2.2m, 1.0m, new Guid("22222222-2222-2222-2222-222222222223"), 1 },
                    { new Guid("55555555-5555-5555-5555-555555555554"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, 10.0m, true, 11.5m, 190000L, 17000L, 1.6m, new Guid("11111111-1111-1111-1111-111111111111"), 10000L, 1, 1.8m, 1.0m, new Guid("22222222-2222-2222-2222-222222222224"), 1 },
                    { new Guid("55555555-5555-5555-5555-555555555555"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, 5.0m, true, 2.7m, 800000L, 50000L, 2.6m, new Guid("11111111-1111-1111-1111-111111111111"), 29000L, 1, 2.4m, 1.0m, new Guid("22222222-2222-2222-2222-222222222225"), 1 }
                });

            migrationBuilder.InsertData(
                table: "riders",
                columns: new[] { "account_id", "created_at", "default_region_id", "updated_at" },
                values: new object[] { new Guid("33333333-3333-3333-3333-333333333331"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("11111111-1111-1111-1111-111111111111"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });

            migrationBuilder.InsertData(
                table: "driver_locations",
                columns: new[] { "driver_account_id", "last_point", "last_seen_at", "updated_at" },
                values: new object[,]
                {
                    { new Guid("33333333-3333-3333-3333-333333333332"), (NetTopologySuite.Geometries.Point)new NetTopologySuite.IO.WKTReader().Read("SRID=4326;POINT (-46.633308 -23.55052)"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) },
                    { new Guid("33333333-3333-3333-3333-333333333333"), (NetTopologySuite.Geometries.Point)new NetTopologySuite.IO.WKTReader().Read("SRID=4326;POINT (-46.6501 -23.5628)"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) }
                });

            migrationBuilder.InsertData(
                table: "driver_vehicles",
                columns: new[] { "id", "created_at", "driver_account_id", "is_primary", "model", "plate", "tow_service_type_id" },
                values: new object[,]
                {
                    { new Guid("88888888-8888-8888-8888-888888888881"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("33333333-3333-3333-3333-333333333332"), true, "Iveco Daily Guincho", "ABC1D23", new Guid("22222222-2222-2222-2222-222222222221") },
                    { new Guid("88888888-8888-8888-8888-888888888882"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("33333333-3333-3333-3333-333333333333"), true, "Ford Ranger Guincho", "XYZ9K88", new Guid("22222222-2222-2222-2222-222222222222") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_account_roles_account_id_role",
                table: "account_roles",
                columns: new[] { "account_id", "role" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_accounts_email",
                table: "accounts",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_accounts_phone",
                table: "accounts",
                column: "phone",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_devices_account_id",
                table: "devices",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "IX_devices_push_token",
                table: "devices",
                column: "push_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_driver_documents_driver_account_id",
                table: "driver_documents",
                column: "driver_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_driver_locations_last_point",
                table: "driver_locations",
                column: "last_point")
                .Annotation("Npgsql:IndexMethod", "GIST");

            migrationBuilder.CreateIndex(
                name: "IX_driver_locations_last_seen_at",
                table: "driver_locations",
                column: "last_seen_at",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_driver_vehicles_driver_account_id_plate",
                table: "driver_vehicles",
                columns: new[] { "driver_account_id", "plate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_driver_vehicles_tow_service_type_id",
                table: "driver_vehicles",
                column: "tow_service_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_fuel_prices_region_id_fuel_type",
                table: "fuel_prices",
                columns: new[] { "region_id", "fuel_type" },
                unique: true,
                filter: "is_active = true");

            migrationBuilder.CreateIndex(
                name: "IX_pricing_modifiers_region_id_code_is_active",
                table: "pricing_modifiers",
                columns: new[] { "region_id", "code", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_pricing_rules_region_id_tow_service_type_id",
                table: "pricing_rules",
                columns: new[] { "region_id", "tow_service_type_id" },
                unique: true,
                filter: "is_active = true");

            migrationBuilder.CreateIndex(
                name: "IX_pricing_rules_tow_service_type_id",
                table: "pricing_rules",
                column: "tow_service_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_ratings_from_account_id",
                table: "ratings",
                column: "from_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_ratings_ride_id_from_account_id",
                table: "ratings",
                columns: new[] { "ride_id", "from_account_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ratings_to_account_id",
                table: "ratings",
                column: "to_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_regions_code",
                table: "regions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_regions_is_default",
                table: "regions",
                column: "is_default",
                unique: true,
                filter: "is_default = true");

            migrationBuilder.CreateIndex(
                name: "IX_ride_dispatch_targets_driver_account_id",
                table: "ride_dispatch_targets",
                column: "driver_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_ride_dispatch_targets_ride_dispatch_id_driver_account_id",
                table: "ride_dispatch_targets",
                columns: new[] { "ride_dispatch_id", "driver_account_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ride_dispatches_ride_id_attempt_number",
                table: "ride_dispatches",
                columns: new[] { "ride_id", "attempt_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ride_payments_registered_by_account_id",
                table: "ride_payments",
                column: "registered_by_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_ride_payments_ride_id",
                table: "ride_payments",
                column: "ride_id");

            migrationBuilder.CreateIndex(
                name: "IX_ride_status_history_changed_by_account_id",
                table: "ride_status_history",
                column: "changed_by_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_ride_status_history_ride_id_created_at",
                table: "ride_status_history",
                columns: new[] { "ride_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_riders_default_region_id",
                table: "riders",
                column: "default_region_id");

            migrationBuilder.CreateIndex(
                name: "IX_rides_canceled_by_account_id",
                table: "rides",
                column: "canceled_by_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_rides_driver_account_id",
                table: "rides",
                column: "driver_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_rides_origin_point",
                table: "rides",
                column: "origin_point")
                .Annotation("Npgsql:IndexMethod", "GIST");

            migrationBuilder.CreateIndex(
                name: "IX_rides_region_id",
                table: "rides",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_rides_rider_account_id",
                table: "rides",
                column: "rider_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_rides_status_created_at",
                table: "rides",
                columns: new[] { "status", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_rides_tow_service_type_id",
                table: "rides",
                column: "tow_service_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_tow_service_types_code",
                table: "tow_service_types",
                column: "code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_roles");

            migrationBuilder.DropTable(
                name: "devices");

            migrationBuilder.DropTable(
                name: "driver_documents");

            migrationBuilder.DropTable(
                name: "driver_locations");

            migrationBuilder.DropTable(
                name: "driver_vehicles");

            migrationBuilder.DropTable(
                name: "fuel_prices");

            migrationBuilder.DropTable(
                name: "pricing_modifiers");

            migrationBuilder.DropTable(
                name: "pricing_rules");

            migrationBuilder.DropTable(
                name: "ratings");

            migrationBuilder.DropTable(
                name: "ride_dispatch_targets");

            migrationBuilder.DropTable(
                name: "ride_payments");

            migrationBuilder.DropTable(
                name: "ride_status_history");

            migrationBuilder.DropTable(
                name: "ride_dispatches");

            migrationBuilder.DropTable(
                name: "rides");

            migrationBuilder.DropTable(
                name: "drivers");

            migrationBuilder.DropTable(
                name: "riders");

            migrationBuilder.DropTable(
                name: "tow_service_types");

            migrationBuilder.DropTable(
                name: "accounts");

            migrationBuilder.DropTable(
                name: "regions");
        }
    }
}
