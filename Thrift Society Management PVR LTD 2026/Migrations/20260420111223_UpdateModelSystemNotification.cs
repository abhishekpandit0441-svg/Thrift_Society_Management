using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Thrift_Society_Management_PVR_LTD_2026.Migrations
{
    /// <inheritdoc />
    public partial class UpdateModelSystemNotification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "SystemNotifications",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "SystemNotifications",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "AdminAccounts",
                keyColumn: "Id",
                keyValue: 1,
                column: "Password",
                value: "$2a$11$3rQHDYXlC1N9Zdv0xFveB.pBzyluehiwyBQmIDRce0YkK3eY0J5Sy");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "SystemNotifications");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "SystemNotifications");

            migrationBuilder.UpdateData(
                table: "AdminAccounts",
                keyColumn: "Id",
                keyValue: 1,
                column: "Password",
                value: "$2a$11$ueuxbDPwe6cVVnJJnkXyIeGRAw6E.3W6Ut9pVjF8oamGA8if/1RuC");
        }
    }
}
