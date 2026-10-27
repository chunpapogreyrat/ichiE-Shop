using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchiEShop.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MicroserviceG3_StockReplica : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Microservice G3: tồn kho, lịch sử kho, nhà cung cấp chuyển sang Inventory service (CSDL IchiE_Inventory).
            // Bảng Suppliers và StockMovements KHÔNG bị xóa ở đây: chúng là nguồn để chép sang Inventory một lần
            // (scripts/microservice/migrate-inventory.sql), EF không còn dùng tới. Xóa hẳn sau khi đã chép và đối chiếu.
            migrationBuilder.DropForeignKey(
                name: "FK_Products_Suppliers_SupplierId",
                table: "Products");

            // Products.StockQuantity / ProductVariants.StockQuantity giờ là BẢN SAO tồn từ Inventory; phiên bản để bỏ qua
            // sự kiện ProductStockChanged cũ đến trễ.
            migrationBuilder.AddColumn<long>(
                name: "StockVersion",
                table: "Products",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StockVersion",
                table: "Products");

            // Bảng Suppliers vẫn còn (Up không xóa). Gắn lại khóa ngoại chỉ thành công khi mọi SupplierId còn trong bảng đó.
            migrationBuilder.AddForeignKey(
                name: "FK_Products_Suppliers_SupplierId",
                table: "Products",
                column: "SupplierId",
                principalTable: "Suppliers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
