using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarRental.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "rentals",
                columns: table => new
                {
                    booking_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    registration_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    customer_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    car_category = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    delivered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    delivery_odometer_km = table.Column<int>(type: "integer", nullable: false),
                    base_daily_rate = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: false),
                    base_km_price = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: false),
                    returned_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    return_odometer_km = table.Column<int>(type: "integer", nullable: true),
                    price = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rentals", x => x.booking_number);
                    table.CheckConstraint("ck_rentals_delivery_odometer", "delivery_odometer_km >= 0");
                    table.CheckConstraint("ck_rentals_rates", "base_daily_rate >= 0 AND base_km_price >= 0");
                    table.CheckConstraint("ck_rentals_return_odometer", "return_odometer_km IS NULL OR return_odometer_km >= delivery_odometer_km");
                    table.CheckConstraint("ck_rentals_return_time", "returned_at IS NULL OR returned_at >= delivered_at");
                });

            migrationBuilder.CreateIndex(
                name: "ix_rentals_delivered_at",
                table: "rentals",
                column: "delivered_at");

            migrationBuilder.CreateIndex(
                name: "ux_rentals_active_car",
                table: "rentals",
                column: "registration_number",
                unique: true,
                filter: "returned_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "rentals");
        }
    }
}
