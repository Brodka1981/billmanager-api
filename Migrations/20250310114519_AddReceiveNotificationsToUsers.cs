using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillManagerApi.Migrations
{
    public partial class AddReceiveNotificationsToUsers : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ReceiveNotificationsExpiredBills",
                table: "Users",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReceiveNotificationsExpiredBills",
                table: "Users");
        }
    }
}
