using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProductSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryReservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "StockQuantity",
                table: "Products",
                newName: "available_quantity");

            migrationBuilder.AlterColumn<int>(
                name: "available_quantity",
                table: "Products",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<int>(
                name: "reserved_quantity",
                table: "Products",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "inventory_reservations",
                columns: table => new
                {
                    reservation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_reservations", x => x.reservation_id);
                    table.CheckConstraint("ck_inventory_reservations_quantity_positive", "quantity > 0");
                    table.CheckConstraint("ck_inventory_reservations_status_valid", "status IN ('Reserved', 'Committed', 'Released')");
                    table.ForeignKey(
                        name: "FK_inventory_reservations_Products_product_id",
                        column: x => x.product_id,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_products_available_quantity_nonnegative",
                table: "Products",
                sql: "\"available_quantity\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_products_reserved_quantity_nonnegative",
                table: "Products",
                sql: "\"reserved_quantity\" >= 0");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_reservations_order_id",
                table: "inventory_reservations",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "IX_inventory_reservations_product_id",
                table: "inventory_reservations",
                column: "product_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inventory_reservations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_products_available_quantity_nonnegative",
                table: "Products");

            migrationBuilder.DropCheckConstraint(
                name: "ck_products_reserved_quantity_nonnegative",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "reserved_quantity",
                table: "Products");

            migrationBuilder.RenameColumn(
                name: "available_quantity",
                table: "Products",
                newName: "StockQuantity");

            migrationBuilder.AlterColumn<int>(
                name: "StockQuantity",
                table: "Products",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 0);
        }
    }
}
