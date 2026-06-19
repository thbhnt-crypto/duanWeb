using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DuAnWeb.Data.Migrations
{
    public partial class AddDailyMenuStocks : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DefaultDailyQuantity",
                table: "menu_items",
                type: "int",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.CreateTable(
                name: "daily_menu_stocks",
                columns: table => new
                {
                    StockId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MenuItemId = table.Column<long>(type: "bigint", nullable: false),
                    StockDate = table.Column<DateTime>(type: "date", nullable: false),
                    OpeningQuantity = table.Column<int>(type: "int", nullable: false),
                    RemainingQuantity = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_daily_menu_stocks", x => x.StockId);
                    table.ForeignKey(
                        name: "FK_daily_menu_stocks_menu_items_MenuItemId",
                        column: x => x.MenuItemId,
                        principalTable: "menu_items",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_daily_menu_stocks_MenuItemId_StockDate",
                table: "daily_menu_stocks",
                columns: new[] { "MenuItemId", "StockDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_daily_menu_stocks_StockDate_RemainingQuantity",
                table: "daily_menu_stocks",
                columns: new[] { "StockDate", "RemainingQuantity" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "daily_menu_stocks");

            migrationBuilder.DropColumn(
                name: "DefaultDailyQuantity",
                table: "menu_items");
        }
    }
}
