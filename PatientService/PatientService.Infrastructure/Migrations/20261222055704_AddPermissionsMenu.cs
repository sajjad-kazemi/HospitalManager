using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PatientService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPermissionsMenu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "MenuItems",
                columns: new[] { "Id", "Destination", "IsVisible", "SortOrder", "Title" },
                values: new object[] { "permissions", "permissions", true, 25, "مدیریت دسترسی‌ها" });

            migrationBuilder.InsertData(
                table: "MenuItemRoles",
                columns: new[] { "MenuItemId", "Role" },
                values: new object[] { "permissions", "Admin" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "permissions", "Admin" });

            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: "permissions");
        }
    }
}
