using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Molinex.Platform.Migrations
{
    /// <inheritdoc />
    public partial class CompletePurchaseLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "last_payment_event_at",
                table: "plan_purchases",
                type: "datetime(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "last_payment_event_at",
                table: "plan_purchases");
        }
    }
}
