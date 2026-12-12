using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchiEShop.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAssistantUsage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssistantUsages",
                columns: table => new
                {
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    VisitorKey = table.Column<string>(type: "varchar(460)", unicode: false, maxLength: 460, nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssistantUsages", x => new { x.Day, x.VisitorKey });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssistantUsages");
        }
    }
}
