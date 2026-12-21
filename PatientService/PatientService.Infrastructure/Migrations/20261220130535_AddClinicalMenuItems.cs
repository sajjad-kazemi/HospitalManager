using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PatientService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicalMenuItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "MenuItems",
                columns: new[] { "Id", "Destination", "IsVisible", "SortOrder", "Title" },
                values: new object[,]
                {
                    { "admissions", "admissions", true, 11, "پذیرش‌ها" },
                    { "departments", "departments", true, 14, "بخش‌های بیمارستان" },
                    { "discharges", "discharges", true, 13, "ترخیص‌ها" },
                    { "transfers", "transfers", true, 12, "انتقال‌ها" }
                });

            migrationBuilder.InsertData(
                table: "MenuItemRoles",
                columns: new[] { "MenuItemId", "Role" },
                values: new object[,]
                {
                    { "admissions", "Admin" },
                    { "admissions", "Doctor" },
                    { "admissions", "Nurse" },
                    { "admissions", "Receptionist" },
                    { "departments", "Admin" },
                    { "departments", "Doctor" },
                    { "departments", "Nurse" },
                    { "departments", "Receptionist" },
                    { "discharges", "Admin" },
                    { "discharges", "Doctor" },
                    { "discharges", "Nurse" },
                    { "discharges", "Receptionist" },
                    { "transfers", "Admin" },
                    { "transfers", "Doctor" },
                    { "transfers", "Nurse" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "admissions", "Admin" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "admissions", "Doctor" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "admissions", "Nurse" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "admissions", "Receptionist" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "departments", "Admin" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "departments", "Doctor" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "departments", "Nurse" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "departments", "Receptionist" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "discharges", "Admin" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "discharges", "Doctor" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "discharges", "Nurse" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "discharges", "Receptionist" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "transfers", "Admin" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "transfers", "Doctor" });

            migrationBuilder.DeleteData(
                table: "MenuItemRoles",
                keyColumns: new[] { "MenuItemId", "Role" },
                keyValues: new object[] { "transfers", "Nurse" });

            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: "admissions");

            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: "departments");

            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: "discharges");

            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: "transfers");
        }
    }
}
