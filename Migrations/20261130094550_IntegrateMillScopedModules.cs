using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace Molinex.Platform.Migrations
{
    /// <inheritdoc />
    public partial class IntegrateMillScopedModules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_production_batches_code",
                table: "production_batches");

            migrationBuilder.DropIndex(
                name: "ux_machines_code",
                table: "machines");

            migrationBuilder.AddColumn<long>(
                name: "mill_id",
                table: "waste_records",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<string>(
                name: "full_name",
                table: "users",
                type: "varchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "Administrator");

            migrationBuilder.AddColumn<string>(
                name: "job_title",
                table: "users",
                type: "varchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "mill_id",
                table: "users",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<string>(
                name: "phone_number",
                table: "users",
                type: "varchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "token_version",
                table: "users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "mill_id",
                table: "raw_material_receptions",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "mill_id",
                table: "quality_assessments",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "mill_id",
                table: "production_records",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "mill_id",
                table: "production_batches",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "mill_id",
                table: "maintenance_records",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "mill_id",
                table: "machines",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.CreateTable(
                name: "generated_reports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    from = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    to = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    summary_json = table.Column<string>(type: "longtext", nullable: false),
                    mill_id = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_generated_reports", x => x.id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "operational_readings",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    machine_id = table.Column<long>(type: "bigint", nullable: false),
                    metric = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    unit = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    recorded_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    anomalous = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    minimum = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    maximum = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    mill_id = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_operational_readings", x => x.id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "plan_purchases",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    email = table.Column<string>(type: "varchar(254)", maxLength: 254, nullable: false),
                    plan_code = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    token_hash = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    state = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    checkout_url = table.Column<string>(type: "varchar(2048)", maxLength: 2048, nullable: true),
                    checkout_id = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    subscription_id = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    mill_id = table.Column<long>(type: "bigint", nullable: true),
                    active_until = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_plan_purchases", x => x.id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "rice_mills",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false),
                    location = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rice_mills", x => x.id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "operational_alerts",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    reading_id = table.Column<long>(type: "bigint", nullable: false),
                    machine_id = table.Column<long>(type: "bigint", nullable: false),
                    message = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    status = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    notification_status = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    mill_id = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_operational_alerts", x => x.id);
                    table.ForeignKey(
                        name: "fk_operational_alerts_reading_id",
                        column: x => x.reading_id,
                        principalTable: "operational_readings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ux_production_batches_mill_id_code",
                table: "production_batches",
                columns: new[] { "mill_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_machines_mill_id_code",
                table: "machines",
                columns: new[] { "mill_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_generated_reports_mill_id_created_at",
                table: "generated_reports",
                columns: new[] { "mill_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_operational_alerts_mill_id_notification_status",
                table: "operational_alerts",
                columns: new[] { "mill_id", "notification_status" });

            migrationBuilder.CreateIndex(
                name: "ix_operational_alerts_reading_id",
                table: "operational_alerts",
                column: "reading_id");

            migrationBuilder.CreateIndex(
                name: "ix_operational_readings_mill_id_recorded_at",
                table: "operational_readings",
                columns: new[] { "mill_id", "recorded_at" });

            migrationBuilder.CreateIndex(
                name: "ix_plan_purchases_mill_id_state",
                table: "plan_purchases",
                columns: new[] { "mill_id", "state" });

            migrationBuilder.CreateIndex(
                name: "ix_plan_purchases_subscription_id",
                table: "plan_purchases",
                column: "subscription_id");

            migrationBuilder.CreateIndex(
                name: "ux_plan_purchases_checkout_id",
                table: "plan_purchases",
                column: "checkout_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "generated_reports");

            migrationBuilder.DropTable(
                name: "operational_alerts");

            migrationBuilder.DropTable(
                name: "plan_purchases");

            migrationBuilder.DropTable(
                name: "rice_mills");

            migrationBuilder.DropTable(
                name: "operational_readings");

            migrationBuilder.DropIndex(
                name: "ux_production_batches_mill_id_code",
                table: "production_batches");

            migrationBuilder.DropIndex(
                name: "ux_machines_mill_id_code",
                table: "machines");

            migrationBuilder.DropColumn(
                name: "mill_id",
                table: "waste_records");

            migrationBuilder.DropColumn(
                name: "full_name",
                table: "users");

            migrationBuilder.DropColumn(
                name: "job_title",
                table: "users");

            migrationBuilder.DropColumn(
                name: "mill_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "phone_number",
                table: "users");

            migrationBuilder.DropColumn(
                name: "token_version",
                table: "users");

            migrationBuilder.DropColumn(
                name: "mill_id",
                table: "raw_material_receptions");

            migrationBuilder.DropColumn(
                name: "mill_id",
                table: "quality_assessments");

            migrationBuilder.DropColumn(
                name: "mill_id",
                table: "production_records");

            migrationBuilder.DropColumn(
                name: "mill_id",
                table: "production_batches");

            migrationBuilder.DropColumn(
                name: "mill_id",
                table: "maintenance_records");

            migrationBuilder.DropColumn(
                name: "mill_id",
                table: "machines");

            migrationBuilder.CreateIndex(
                name: "ux_production_batches_code",
                table: "production_batches",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_machines_code",
                table: "machines",
                column: "code",
                unique: true);
        }
    }
}
